using System.Globalization;
using System.Text.Json;
using Aizen.Core;
using Aizen.Core.Planning;

namespace Aizen.Service;

/// <summary>
/// What the glass side panels show beyond this PC's own readings: weather, markets, crypto, headlines, tasks, what is coming up and
/// the week's finished work. The web sources need no key or account. Only a city name, ticker symbols and coin names are sent, and
/// each answer is kept for a while so the panels never wait and the sources are asked rarely. A source that fails is left out,
/// and the panel says so instead of showing anything made up.
/// </summary>
public sealed class PanelFeeds(Kernel k)
{
    sealed record Kept(object? Value, DateTimeOffset At, string Sig);
    readonly Dictionary<string, Kept> _kept = []; readonly SemaphoreSlim _one = new(1, 1);
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    public static readonly string StocksDefault = "^NSEI,RELIANCE.NS,TCS.NS,INFY.NS", CoinsDefault = "bitcoin,ethereum,solana", NewsDefault = "https://feeds.bbci.co.uk/news/technology/rss.xml";

    /// <summary>The parts asked for, by panel id. Web parts come from what was kept when they are fresh enough, and are fetched again otherwise.</summary>
    public async Task<Dictionary<string, object?>> Get(IEnumerable<string> want, CancellationToken c)
    {
        var o = new Dictionary<string, object?>(); var w = want.ToHashSet();
        async Task Web(string id, TimeSpan fresh, Func<Task<object?>> f)
        {
            if (!w.Contains(id)) return; var sig = k.Settings.Get(id switch { "weather" => "city", "stocks" => "panels.stocks", "crypto" => "panels.coins", _ => "panels.news" }) ?? "";   // a changed setting is fetched at once
            lock (_kept) if (_kept.TryGetValue(id, out var h) && h.Sig == sig && DateTimeOffset.Now - h.At < fresh) { o[id] = h.Value; return; }
            try { var v = await f(); lock (_kept) _kept[id] = new(v, DateTimeOffset.Now, sig); o[id] = v; }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or System.Xml.XmlException or KeyNotFoundException or InvalidOperationException or FormatException)
            { Log.Info($"feeds: {id}: {e.Message}"); lock (_kept) o[id] = _kept.TryGetValue(id, out var old) ? old.Value : null; }
        }
        await _one.WaitAsync(c);
        try
        {
            await Task.WhenAll(
                Web("weather", TimeSpan.FromMinutes(15), Weather),
                Web("stocks", TimeSpan.FromMinutes(3), () => Stocks(c)),
                Web("crypto", TimeSpan.FromMinutes(3), () => Coins(c)),
                Web("news", TimeSpan.FromMinutes(20), () => News(c)));
        }
        finally { _one.Release(); }
        if (w.Contains("tasks")) o["tasks"] = Tasks(); if (w.Contains("events")) o["events"] = Events(); if (w.Contains("week")) o["week"] = Week();
        return o;
        async Task<object?> Weather() => k.Settings.Get("city") is { Length: > 0 } city && await Sky.Look(city, c) is { } n
            ? new { place = n.Place, temp = n.Temp, feels = n.Feels, humidity = n.Humidity, code = n.Code, words = Sky.Words(n.Code), days = n.Days.Select(d => new { max = d.Max, min = d.Min, rain = d.Rain, code = d.Code }) }
            : new { none = "Say “my city is…” and I'll show its weather." };
    }

    /// <summary>The watch list from Yahoo Finance's public chart data: price, change since the last close, and today's line.</summary>
    async Task<object?> Stocks(CancellationToken c)
    {
        var list = (k.Settings.Get("panels.stocks") is { Length: > 0 } s ? s : StocksDefault).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(6);
        var got = await Task.WhenAll(list.Select(async sym =>
        {
            try
            {
                var j = Json.Read<JsonElement>(await Aizen.Service.Web.Text($"https://query1.finance.yahoo.com/v8/finance/chart/{Uri.EscapeDataString(sym)}?range=1d&interval=15m", 400_000, c)).GetProperty("chart").GetProperty("result")[0];
                var m = j.GetProperty("meta"); double price = m.Num("regularMarketPrice") ?? 0, prev = m.Num("previousClose") ?? m.Num("chartPreviousClose") ?? price;
                var line = j.TryGetProperty("indicators", out var ind) && ind.GetProperty("quote")[0].TryGetProperty("close", out var cl) ? cl.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Number).Select(x => x.GetDouble()).ToArray() : [];
                var name = sym switch { "^NSEI" => "NIFTY 50", "^BSESN" => "SENSEX", "^NSEBANK" => "BANK NIFTY", _ => sym.Split('.')[0].TrimStart('^') };
                return new { symbol = sym, name, price, change = m.Num("regularMarketChangePercent") ?? (prev > 0 ? (price - prev) / prev * 100 : 0), currency = m.Str("currency") ?? "", line };
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or KeyNotFoundException or IndexOutOfRangeException or InvalidOperationException) { Log.Info($"feeds: stock {sym}: {e.Message}"); return null; }
        }));
        var ok = got.Where(x => x != null).ToArray(); if (ok.Length == 0) throw new HttpRequestException("No prices came back."); return ok;
    }

    /// <summary>Coins from CoinGecko's public market list: price in dollars, change over a day, the week's line.</summary>
    async Task<object?> Coins(CancellationToken c)
    {
        var ids = string.Join(",", (k.Settings.Get("panels.coins") is { Length: > 0 } s ? s : CoinsDefault).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(4).Select(Uri.EscapeDataString));
        var j = Json.Read<JsonElement>(await Aizen.Service.Web.Text($"https://api.coingecko.com/api/v3/coins/markets?vs_currency=usd&ids={ids}&sparkline=true&price_change_percentage=24h", 600_000, c));
        return j.EnumerateArray().Select(x => new
        {
            symbol = (x.Str("symbol") ?? "").ToUpperInvariant(), name = x.Str("name") ?? "", price = x.Num("current_price") ?? 0, change = x.Num("price_change_percentage_24h") ?? 0,
            line = x.TryGetProperty("sparkline_in_7d", out var sp) && sp.TryGetProperty("price", out var pr) ? pr.EnumerateArray().Where((_, i) => i % 6 == 0).Select(v => v.GetDouble()).ToArray() : [],
        }).ToArray();
    }

    /// <summary>Headlines from the owner's feed (RSS or Atom). Titles are text from strangers: shown, never acted on.</summary>
    async Task<object?> News(CancellationToken c)
    {
        var url = k.Settings.Get("panels.news") is { Length: > 0 } s ? s : NewsDefault; var d = System.Xml.Linq.XDocument.Parse(await Aizen.Service.Web.Text(url, 2_000_000, c));
        System.Xml.Linq.XNamespace a = "http://www.w3.org/2005/Atom"; var source = d.Root?.Element("channel")?.Element("title")?.Value ?? d.Root?.Element(a + "title")?.Value ?? "";
        var items = d.Descendants("item").Select(i => (Title: i.Element("title")?.Value, At: i.Element("pubDate")?.Value))
            .Concat(d.Descendants(a + "entry").Select(i => (Title: i.Element(a + "title")?.Value, At: i.Element(a + "updated")?.Value ?? i.Element(a + "published")?.Value)))
            .Where(i => !string.IsNullOrWhiteSpace(i.Title)).Take(4)
            .Select(i => new { title = System.Net.WebUtility.HtmlDecode(i.Title!.Trim()), at = DateTimeOffset.TryParse(i.At, C, DateTimeStyles.AllowWhiteSpaces, out var t) || DateTimeOffset.TryParse(i.At?.Replace(" GMT", " +0000"), C, DateTimeStyles.AllowWhiteSpaces, out t) ? t.ToUnixTimeSeconds() : 0 }).ToArray();
        return new { source = source.Split(" - ")[0].Trim(), items };
    }

    object Tasks()
    {
        var open = k.Work.All(true); var today = DateTimeOffset.Now.Date;
        return new { open = open.Count, done = k.Work.All(false).Count(t => t.Done?.LocalDateTime.Date == today), items = open.Take(4).Select(t => new { title = t.Title, due = t.Due?.ToUnixTimeSeconds(), doing = t.Status == Status.Doing }) };
    }

    /// <summary>What is coming up: reminders still waiting and tasks with a time, soonest first.</summary>
    object Events()
    {
        var now = DateTimeOffset.Now;
        return k.Reminders.Waiting().Where(r => r.At >= now.AddHours(-1)).Select(r => (At: r.At, Title: r.Text, Kind: "reminder"))
            .Concat(k.Work.All(true).Where(t => t.Due is { } d && d >= now.AddHours(-1)).Select(t => (At: t.Due!.Value, Title: t.Title, Kind: "task")))
            .OrderBy(e => e.At).Take(4).Select(e => new { at = e.At.ToUnixTimeSeconds(), title = e.Title, kind = e.Kind }).ToArray();
    }

    /// <summary>Tasks finished on each of the last seven days, oldest first.</summary>
    object Week()
    {
        var done = k.Work.All(false).Where(t => t.Done != null).Select(t => t.Done!.Value.LocalDateTime.Date).ToList(); var today = DateTime.Today;
        return Enumerable.Range(0, 7).Select(i => today.AddDays(i - 6)).Select(d => new { day = d.ToString("ddd", C), done = done.Count(x => x == d) }).ToArray();
    }
}
