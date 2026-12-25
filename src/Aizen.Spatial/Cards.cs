using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Aizen.Core;
using Aizen.Shell;

namespace Aizen.Spatial;

/// <summary>Every panel the cockpit can show at its sides. The owner picks six: the first three stand at the left, the next three at the right.</summary>
public static class Catalog
{
    public sealed record Kind(string Id, string Name, string Icon, string Tag, string What);
    public static readonly Kind[] All =
    [
        new("status", "System status", "\uE9D9", "live", "Processor, memory, graphics, network"), new("cores", "Processor cores", "\uE950", "live", "Every core, live"),
        new("storage", "Storage", "\uEDA2", "live", "Every drive and its free space"), new("today", "Today", "\uE787", "live", "What is still to do today"),
        new("voice", "Voice assistant", "\uE720", "live", "Listening state and level"), new("accounts", "Accounts", "\uE71B", "live", "Gmail, Calendar, GitHub and more"),
        new("greet", "Greeting", "\uE823", "local", "Hello, the date, the last minute"), new("weather", "Weather", "\uE753", "net", "Now, and the next three days"),
        new("stocks", "Markets", "\uE9D2", "net", "Your watch list with prices"), new("crypto", "Crypto", "\uE8C7", "net", "Bitcoin, Ethereum and others"),
        new("news", "Headlines", "\uE7BC", "net", "The newest stories from your feed"), new("network", "Network", "\uE701", "local", "Speed down and up, live"),
        new("battery", "Battery", "\uE83F", "local", "Charge and power"), new("music", "Now playing", "\uE8D6", "local", "Whatever Windows is playing"),
        new("focus", "Focus timer", "\uE916", "local", "25 minutes of work, then a break"), new("tasks", "Tasks", "\uE73A", "local", "Open, and finished today"),
        new("week", "This week", "\uE9F9", "local", "Tasks finished each day"), new("events", "Coming up", "\uEA8F", "local", "Reminders and tasks with a time"),
        new("shortcuts", "Shortcuts", "\uE8A9", "local", "Talk, type, files, settings"),
    ];
    public static readonly string[] Standard = ["status", "cores", "voice", "today", "storage", "accounts"];
    public static Kind? Of(string id) => All.FirstOrDefault(k => k.Id == id);
    static string File => Path.Combine(Paths.Data, "panels.json");
    sealed record Saved(string[]? Show, bool Dark);
    /// <summary>The owner's six and the glass they chose, from panels.json in the data folder; the standard six when there is none.</summary>
    public static (string[] Show, bool Dark) Load()
    {
        try { if (System.IO.File.Exists(File) && JsonSerializer.Deserialize<Saved>(System.IO.File.ReadAllText(File), Opts) is { } s) return (Clean(s.Show ?? Standard), s.Dark); }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { Log.Error("panels", e); }
        return (Standard, false);
    }
    public static void Save(string[] show, bool dark) { try { Directory.CreateDirectory(Paths.Data); System.IO.File.WriteAllText(File, JsonSerializer.Serialize(new Saved(show, dark), Opts)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Log.Error("panels", e); } }
    public static string[] Clean(IEnumerable<string> ids) => [.. ids.Where(i => Of(i) != null).Distinct().Take(6)];
    static readonly JsonSerializerOptions Opts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, WriteIndented = true };
}

/// <summary>What the side panels read besides this PC's own readings: the core's answer for the web and planning parts, what Windows is playing, and the focus timer.</summary>
public sealed class Side
{
    public JsonElement Feeds; public bool Got; public double Asked = -999, MediaAsked = -999;
    public string? Song, Artist, Player; public bool Playing; public double Pos, Len;
    public string NetName = ""; public readonly List<float> Down = [], Cpu = []; public int Beat = -1;
    public bool FocusRun, FocusBreak; public double FocusLeft = 25 * 60, FocusAt;
    public (string Id, string State)[] Links = []; public string VoiceState = "Ready", VoiceNote = "", Address = "sir"; public bool Mic;
    public double Spot = -1; public string? SpotId; public bool Dark;
    /// <summary>The look chosen for results, which the cockpit wears too: reel, wall or file. Count is how many panels are shown.</summary>
    public string Style = "reel"; public int Count = 6;
    public JsonElement? Part(string name) => Got && Feeds.ValueKind == JsonValueKind.Object && Feeds.TryGetProperty(name, out var v) && v.ValueKind != JsonValueKind.Null ? v : null;
}

/// <summary>One glass card at the side of the cockpit: rounded, denser at the top-left where the light enters, a hairline round it and one soft glow.</summary>
public sealed class Card(Engine e, Words w, string kind, Readings r, Side s, Func<double> now) : Panel(e, w)
{
    public readonly string Kind = kind; public int Number = 1; public override string Id => "card." + Kind; public override string Name => Catalog.Of(Kind)?.Name ?? Kind;
    public override void Build() { W = 340; H = 232; Framed = false; }
    protected override (float X, float Y) CloseAt => (-900, -900);
    protected override bool Live => true;
    static readonly Vector4 Mut = new(.56f, .65f, .73f, 1), Head_ = new(.81f, .886f, .953f, 1), Ok = new(.365f, .792f, .647f, 1), Bad = new(.94f, .47f, .47f, 1), Warm = new(.98f, .70f, .36f, 1), White = new(1, 1, 1, 1);
    static readonly CultureInfo C = CultureInfo.InvariantCulture;

    // ---- the shapes a card is made of ----
    void Box(float x, float y, float w, float h, float rad, Vector4 col, float mode = 1, float grad = 0, float glow = 0, float z = -1)
    { float m = glow > 0 ? 12 : 1; E.Quad(Fx.Card, x - m, y - m, w + 2 * m, h + 2 * m, col, default, new(w, h, rad, m), new(glow, s.Dark ? 1 : 0, grad, mode), z: z); }
    void Track(float x, float y, float w, float v, Vector4? c = null) { Box(x, y, w, 6, 3, White.Al(.08f)); if (v > .005f) Box(x, y, MathF.Max(6, w * Math.Clamp(v, 0, 1)), 6, 3, c ?? Accent, 1, 1, .5f, -2); }
    void Ring(float cx, float cy, float rad, float th, float v, Vector4? c = null) { Arc(cx, cy, rad, th, 0, 1, White.Al(.08f)); if (v > .002f) Arc(cx, cy, rad, th, 0, Math.Clamp(v, .002f, .999f), c ?? Ink, .7f); }
    Block Say(string t, Role role, float size, float x, float y, float width, Vector4 c, bool right = false, bool center = false, int lines = 1) => Text(t, role, size, x, y, width, c, 0, lines, -3, center, right, hot: 0);
    void Spark(float x, float y, float w, float h, IReadOnlyList<double> v, Vector4? c = null)
    {
        if (v.Count < 2) return; double lo = v.Min(), hi = v.Max(), span = hi - lo < 1e-9 ? 1 : hi - lo; float st = w / (v.Count - 1); var col = c ?? Ink;
        float Y(int i) => y + h - 3 - (float)((v[i] - lo) / span) * (h - 6);
        for (int i = 0; i < v.Count; i++) Line(x + i * st, Y(i) + 2, x + i * st, y + h, st + .6f, Accent.Al(.10f * (.3f + .7f * (1 - (y + h - Y(i)) / h * .0f))), 0, z: -1);
        for (int i = 1; i < v.Count; i++) Line(x + (i - 1) * st, Y(i - 1), x + i * st, Y(i), 2, col, .45f, z: -2);
        Dot(x + w, Y(v.Count - 1), 3.5f, White, .6f, z: -3);
    }
    float Chip(float right, float y, string t, bool up)
    { var b = T.Set(t, Role.Body, 11.5f, 200, 1); float wd = b.W + 16; Box(right - wd, y, wd, 20, 10, (up ? Ok : Bad).Al(.16f)); Say(t, Role.Body, 11.5f, right - wd + 8, y + 2.5f, wd, up ? Ok : Bad); return wd; }
    void Tile(float x, float y, float w, float h) => Box(x, y, w, h, 12, White.Al(.05f));
    bool Pad(string id, float x, float y, float w, float h) { Touches.Add(new(id, x, y, w, h)); var hot = Hover && In(x, y, w, h); Box(x, y, w, h, 12, (hot ? Accent : White).Al(hot ? .22f : .05f)); return hot; }
    /// <summary>The result screens' own shapes: mode 0 glass, 1 a flat colour.</summary>
    void Shape(float x, float y, float w, float h, float r, Vector4 c, float mode = 1, float glow = 0, float dark = 0, float density = .92f, float hair = .22f, float top = .3f, float z = 0, float tint = 0)
    { float m = glow > 0 ? 26 : 2; E.Quad(Fx.Card, x - m, y - m, w + 2 * m, h + 2 * m, c, new(tint, density, hair, top), new(w, h, r, m), new(glow, dark, 0, mode), z: z); }
    /// <summary>A sheet of frosted glass: the desktop's picture blurred behind it, tinted by c as much as tint says.</summary>
    void Frost(float x, float y, float w, float h, float r, Vector4 c, float tint = 0, float density = 1, float hair = .20f, float top = .55f, float glow = 0, float z = 0) => Shape(x, y, w, h, r, c, 3, glow, s.Dark ? 1 : 0, density, hair, top, z, tint);
    /// <summary>Words drawn in points of light, as the Dot-Matrix Wall draws its values.</summary>
    Block Dots(string t, float size, float x, float y, float width, Vector4 c, float pitch, float q)
    { var b = T.Set(t, Role.Numeral, size, width, 1); if (q > 0) E.Quad(Fx.Photo, x - Words.Pad, y - Words.Pad, b.TexW, b.TexH, c, new(q, 0, 0, 0), new(b.TexW, b.TexH, 0, 3), new(pitch, 0, 0, 0), tex: b.View); return b; }
    float Pill(float x, float y, string t, bool right = false)
    { var b = T.Set(t, Role.Body, 12, 220, 1); float wd = b.W + 20, x0 = right ? x - wd : x; Shape(x0, y, wd, 24, 10, new(1, 1, 1, .12f)); Say(t, Role.Body, 12, x0 + 10, y + 4, wd, new(.86f, .92f, .97f, 1)); return wd; }
    /// <summary>The one value a panel is about, for the Dot-Matrix Wall: what it says, the line under it, and the word at its foot.</summary>
    (string Big, string Line, string Foot)? Hero()
    {
        switch (Kind)
        {
            case "weather" when s.Part("weather") is { } wx && !wx.TryGetProperty("none", out _):
            { var d = wx.GetProperty("days").EnumerateArray().FirstOrDefault(); var hl = d.ValueKind == JsonValueKind.Object ? $" · H {d.GetProperty("max").GetDouble():0}° L {d.GetProperty("min").GetDouble():0}°" : ""; return ($"{wx.GetProperty("temp").GetDouble():0}°", Cap(wx.GetProperty("words").GetString()) + hl, (wx.GetProperty("place").GetString() ?? "").ToUpperInvariant()); }
            case "status": return ($"{(r.Cpu + r.Ram + r.Gpu) / 3 * 100:0}%", $"Processor {r.Cpu * 100:0}% · Memory {r.Ram * 100:0}% · {Readings.Rate(r.Down)}", "LIVE");
            case "stocks" when s.Part("stocks") is { ValueKind: JsonValueKind.Array } st && st.GetArrayLength() > 0:
            { var a = st.EnumerateArray().ToArray(); var f = a[0]; var rest = string.Join(" · ", a.Skip(1).Take(2).Select(x => $"{x.GetProperty("name").GetString()} {Money(x.GetProperty("price").GetDouble(), x.GetProperty("currency").GetString() ?? "")}")); return (f.GetProperty("price").GetDouble().ToString("#,0", C), Pct(f.GetProperty("change").GetDouble()) + (rest.Length > 0 ? " · " + rest : ""), (f.GetProperty("name").GetString() ?? "MARKETS").ToUpperInvariant()); }
            case "crypto" when s.Part("crypto") is { ValueKind: JsonValueKind.Array } cr && cr.GetArrayLength() > 0:
            { var a = cr.EnumerateArray().ToArray(); var f = a[0]; var rest = string.Join(" · ", a.Skip(1).Take(2).Select(x => $"{x.GetProperty("symbol").GetString()} {Money(x.GetProperty("price").GetDouble())}")); return (f.GetProperty("price").GetDouble().ToString(f.GetProperty("price").GetDouble() >= 1000 ? "#,0" : "#,0.00", C), Pct(f.GetProperty("change").GetDouble()) + (rest.Length > 0 ? " · " + rest : ""), (f.GetProperty("name").GetString() ?? "CRYPTO").ToUpperInvariant()); }
            case "battery" when r.Battery >= 0: return ($"{r.Battery}%", r.Charging ? "Charging, connected to power" : r.Battery < 20 ? "Low, plug in soon" : "Running on battery", r.Charging ? "PLUGGED IN" : "ON BATTERY");
            case "network": return (Readings.Rate(r.Down), $"Up {Readings.Rate(r.Up)}", (s.NetName.Length > 0 ? s.NetName : "NETWORK").ToUpperInvariant());
            default: return null;
        }
    }
    static string Ago(long unix) { if (unix <= 0) return ""; var m = (DateTimeOffset.Now - DateTimeOffset.FromUnixTimeSeconds(unix)).TotalMinutes; return m < 1 ? "just now" : m < 60 ? $"{m:0} min ago" : m < 60 * 24 ? $"{m / 60:0} h ago" : $"{m / 1440:0} d ago"; }
    static string When(long unix) { var t = DateTimeOffset.FromUnixTimeSeconds(unix).ToLocalTime(); var d = (t.Date - DateTime.Today).Days; return (d == 0 ? "" : d == 1 ? "Tomorrow " : t.ToString("ddd ", C)) + t.ToString("h:mm tt", C).ToLowerInvariant(); }
    static string Money(double v, string cur = "") { var sym = cur switch { "INR" => "₹", "USD" or "" => "$", "EUR" => "€", "GBP" => "£", _ => "" }; return sym + (v >= 1000 ? v.ToString("#,0", C) : v >= 1 ? v.ToString("#,0.00", C) : v.ToString("0.0000", C)); }
    static string Pct(double v) => (v >= 0 ? "▲ " : "▼ ") + Math.Abs(v).ToString("0.00", C) + "%";

    protected override void Paint()
    {
        var k = Catalog.Of(Kind)!; float q = Show(-.2f, .45f); var spot = s.SpotId == Kind && now() < s.Spot ? (float)Math.Clamp((s.Spot - now()) / 2.5, 0, 1) : 0;
        var look = s.Style; var keep = E.Alpha; E.Alpha *= Mo.Out(q); float rise = (1 - Mo.Out(q)) * 14; var lit = Math.Max(spot, Hover ? .6f : 0);
        if (look == "file")
        {
            // the left three are papers in one folder, the right three index cards with two more behind each
            var slate = new Vector4(.55f, .66f, .80f, 1);
            if (!Right) { Frost(-18, -12 + rise, W + 36, H + 28, 22, slate, .30f, .92f, .14f, z: 8); if (Number == 1) { Frost(-18, -46 + rise, 206, 40, 16, slate, .30f, .92f, .14f, z: 8); Say("FILE · TODAY", Role.Title, 12, 0, -36 + rise, 190, Head_); } }
            else { Frost(12, -10 + rise, W, H, 20, slate, .2f, .55f, .12f, z: 8); Frost(6, -5 + rise, W, H, 20, slate, .2f, .75f, .14f, z: 6); }
            Frost(0, rise, W, H, 18, White, 0, 1, .16f + .5f * lit, glow: .35f * lit, z: 2);
        }
        else if (look == "wall") Frost(0, rise, W, H, 22, White, 0, 1, .18f + .55f * lit, glow: .3f * lit, z: 2);
        else Frost(0, rise, W, H, 26, Accent, .18f, 1, .22f + .5f * lit, .7f, glow: .35f * lit, z: 2);
        E.Alpha = keep; if (q < .05f) return;
        string? meta = null; var x = 20f; var wd = W - 40; var hero = look == "wall" ? Hero() : null;
        if (hero is { } hv)
        {
            Say($"{Number:00}", Role.Title, 13, 20, 22, 30, Mut.Al(.7f)); Say(k.Name.ToUpperInvariant(), Role.Title, 13, 52, 22, 200, Head_);
            var big = hv.Big.Length > 7 ? 44 : 56; Dots(hv.Big, big, 20, 56, wd, new(.92f, .96f, 1, 1), big > 50 ? 5.2f : 4.6f, Mo.Out(q)); Say(hv.Line, Role.Body, 12.5f, 20, 138, wd, Head_, lines: 2);
            Say(hv.Foot, Role.Title, 11, 20, H - 30, wd - 60, Mut); Say($"{Number} / {s.Count}", Role.Title, 11, 20, H - 30, wd, Accent, right: true);
            return;
        }
        switch (Kind)
        {
            case "status":
            {
                float load = (r.Cpu + r.Ram + r.Gpu) / 3; meta = r.Heat != "–" ? r.Heat : "Live"; Ring(66, 132, 44, 8, load); Say($"{load * 100:0}%", Role.Title, 22, 22, 116, 88, Tone.Ice, center: true); Say("Load", Role.Body, 11, 22, 142, 88, Mut, center: true);
                (string N, float V, string T)[] a = [("Processor", r.Cpu, $"{r.Cpu * 100:0}%"), ("Memory", r.Ram, $"{r.Ram * 100:0}%"), ("Graphics", r.Gpu, $"{r.Gpu * 100:0}%"), ("Network", (float)Math.Clamp(Math.Log10(1 + r.Down / 1e4) / 3, 0, 1), Readings.Rate(r.Down))];
                for (int i = 0; i < 4; i++) { float y = 66 + i * 38; Say(a[i].N, Role.Body, 12, 132, y, 120, Mut); Say(a[i].T, Role.Body, 12, 200, y, 120, Tone.Ice, right: true); Track(132, y + 20, 188, a[i].V, a[i].V > .9f ? Warm : null); }
                break;
            }
            case "cores":
            {
                var c = r.Cores; if (c.Length == 0) { Say("Reading the processor…", Role.Body, 13, x, 70, wd, Mut); break; } meta = c.Length + " threads"; int n = Math.Min(16, c.Length), per = (int)Math.Ceiling(c.Length / (float)n);
                float[] v = [.. Enumerable.Range(0, n).Select(i => c.Skip(i * per).Take(per).DefaultIfEmpty(0).Average())]; float bw = (wd - (n - 1) * 6) / n;
                for (int i = 0; i < n; i++) { float h = 6 + 112 * Math.Clamp(v[i], 0, 1); Box(x + i * (bw + 6), 186 - h, bw, h, MathF.Min(5, bw / 2), Accent, 2, 0, v[i] > .5f ? .4f : 0); }
                int top = Array.IndexOf(c, c.Max()); Say($"Busiest: core {top + 1} at {c[top] * 100:0}%", Role.Body, 12.5f, x, 198, wd, Mut);
                break;
            }
            case "storage":
            {
                var d = r.Drives; if (d.Length == 0) { Say("Reading the drives…", Role.Body, 13, x, 70, wd, Mut); break; } meta = Readings.Size(d.Sum(v => v.Free)) + " free";
                for (int i = 0; i < Math.Min(3, d.Length); i++) { float y = 64 + i * 52; Tile(x, y, 38, 38); Say(d[i].Letter, Role.Title, 16, x, y + 9, 38, Ink, center: true); Say(d[i].Letter == "C" ? "Windows" : "Drive " + d[i].Letter, Role.Body, 13, x + 50, y + 1, 120, Tone.Ice); Say($"{Readings.Size(d[i].Free)} free of {Readings.Size(d[i].Total)}", Role.Body, 11.5f, x + 100, y + 2, wd - 100, Mut, right: true); Track(x + 50, y + 26, wd - 50, d[i].Full, d[i].Full > .93f ? Warm : null); }
                break;
            }
            case "today" or "events":
            {
                meta = Kind == "today" ? DateTime.Now.ToString("ddd d", C) : null; var list = s.Part("events") is { ValueKind: JsonValueKind.Array } ev ? ev.EnumerateArray().Select(v => (At: v.GetProperty("at").GetInt64(), Title: v.GetProperty("title").GetString() ?? "", Kind: v.GetProperty("kind").GetString() ?? "")).ToList() : [];
                if (Kind == "today") { list = [.. list.Where(v => DateTimeOffset.FromUnixTimeSeconds(v.At).LocalDateTime.Date == DateTime.Today)]; if (list.Count < 3 && s.Part("tasks") is { } t && t.TryGetProperty("items", out var it)) list.AddRange(it.EnumerateArray().Where(v => v.GetProperty("due").ValueKind != JsonValueKind.Number).Take(3 - list.Count).Select(v => (0L, v.GetProperty("title").GetString() ?? "", "task"))); }
                if (list.Count == 0) { Say(s.Got ? (Kind == "today" ? "Nothing left for today." : "Nothing coming up.") : "Waiting for the core…", Role.Title, 15, x, 74, wd, Tone.Ice); Say("Say “remind me at 5 to…” or “add a task…”.", Role.Body, 12.5f, x, 100, wd, Mut, lines: 2); break; }
                for (int i = 0; i < Math.Min(3, list.Count); i++)
                {
                    var (at, title, kd) = list[i]; float y = 64 + i * 52; var c = kd == "reminder" ? Warm : i == 0 ? Ok : Accent;
                    Say(at > 0 ? DateTimeOffset.FromUnixTimeSeconds(at).ToLocalTime().ToString("h:mm", C) : "—", Role.Title, 12.5f, x, y + 2, 44, Head_); Box(x + 46, y + 2, 3, 36, 1.5f, c);
                    Say(title, Role.Body, 13.5f, x + 58, y, wd - 58, Tone.Ice); Say(kd == "reminder" ? "Reminder" + (at > 0 && Kind == "events" ? " · " + When(at) : "") : at > 0 ? "Due " + When(at) : "Task", Role.Body, 11.5f, x + 58, y + 20, wd - 58, Mut);
                }
                break;
            }
            case "voice":
            {
                meta = "Ctrl+Alt+V"; float cy = 100; Box(x, cy - 32, 64, 64, 32, Accent.Al(.30f + .25f * E.Levels[0]), 1, 0, .6f + E.Levels[0]); Say("\uE720", Role.Icon, 24, x, cy - 13, 64, s.Mic ? Tone.Ice : Ink, center: true);
                int n = 34; float bx = x + 78, bw = (wd - 78 - (n - 1) * 3) / n; for (int i = 0; i < n; i++) { var lv = E.Levels[Math.Min(95, Math.Abs(i - n / 2) * 3)]; float h = 4 + lv * 54; Box(bx + i * (bw + 3), cy - h / 2, bw, h, bw / 2, Ink.Al(.85f)); }
                Say(s.VoiceState, Role.Title, 17, x, 150, wd, Tone.Ice); Say(s.VoiceNote.Length > 0 ? s.VoiceNote : "Say “Aizen”, or press Ctrl+Alt+V", Role.Body, 12.5f, x, 176, wd, Mut);
                break;
            }
            case "accounts":
            {
                var l = s.Links; if (l.Length == 0) { Say("The core hasn't reported yet.", Role.Body, 13, x, 70, wd, Mut); break; } int on = l.Count(i => i.State is "ready" or "connected" or "ok"); meta = $"{on} of {l.Length}";
                for (int i = 0; i < Math.Min(6, l.Length); i++) { float cw = (wd - 8) / 2, tx = x + i % 2 * (cw + 8), ty = 64 + i / 2 * 46; bool ok = l[i].State is "ready" or "connected" or "ok"; Tile(tx, ty, cw, 38); Dot(tx + 14, ty + 19, 4, ok ? Ok : White.Al(.25f), ok ? .5f : 0); Say(Look(l[i].Id), Role.Body, 13, tx + 26, ty + 10, cw - 70, Tone.Ice); Say(ok ? "On" : "Set up", Role.Body, 11, tx, ty + 11, cw - 10, Mut, right: true); }
                break;
            }
            case "greet":
            {
                var h = DateTime.Now.Hour; meta = DateTime.Now.ToString("h:mm tt", C); Say((h < 5 ? "Good night" : h < 12 ? "Good morning" : h < 17 ? "Good afternoon" : "Good evening") + ", " + s.Address, Role.Title, 22, x, 64, wd, Tone.Ice);
                Say(DateTime.Now.ToString("dddd, d MMMM", C), Role.Body, 13, x, 96, wd, Mut); Say("Processor, last minute", Role.Body, 11, x, 200, wd, Mut.Al(.8f)); Spark(x, 122, wd, 70, s.Cpu.Select(v => (double)v).ToList());
                break;
            }
            case "weather":
            {
                if (s.Part("weather") is not { } wx) { Say(s.Got ? "The weather service didn't answer." : "Asking the weather…", Role.Body, 13, x, 70, wd, Mut); break; }
                if (wx.TryGetProperty("none", out var none)) { Say("Which city?", Role.Title, 16, x, 70, wd, Tone.Ice); Say(none.GetString() ?? "", Role.Body, 12.5f, x, 96, wd, Mut, lines: 3); break; }
                int code = wx.GetProperty("code").GetInt32(); meta = wx.GetProperty("place").GetString(); var days = wx.GetProperty("days").EnumerateArray().ToArray();
                bool sun = code <= 1, part = code == 2; Say(sun ? "\uE706" : "\uE753", Role.Icon, 42, x, 66, 60, sun ? Warm : Tone.Ice); if (part) Say("\uE706", Role.Icon, 22, x - 6, 62, 30, Warm);
                var tb = Say($"{wx.GetProperty("temp").GetDouble():0}", Role.Title, 40, x + 72, 60, 120, Tone.Ice); Say("°C", Role.Body, 17, x + 76 + tb.W, 66, 40, Mut);
                if (days.Length > 0) Say($"{Cap(wx.GetProperty("words").GetString())} · H {days[0].GetProperty("max").GetDouble():0}° L {days[0].GetProperty("min").GetDouble():0}°", Role.Body, 12.5f, x + 72, 110, wd - 72, Mut);
                for (int i = 0; i < Math.Min(3, days.Length); i++) { float tw = (wd - 16) / 3, tx = x + i * (tw + 8); Tile(tx, 144, tw, 62); Say(i == 0 ? "Today" : DateTime.Today.AddDays(i).ToString("ddd", C), Role.Body, 11, tx, 150, tw, Mut, center: true); Say($"{days[i].GetProperty("max").GetDouble():0}° / {days[i].GetProperty("min").GetDouble():0}°", Role.Title, 14, tx, 166, tw, Tone.Ice, center: true); Say($"{days[i].GetProperty("rain").GetInt32()}% rain", Role.Body, 10.5f, tx, 186, tw, Mut, center: true); }
                break;
            }
            case "stocks":
            {
                if (s.Part("stocks") is not { ValueKind: JsonValueKind.Array } st || st.GetArrayLength() == 0) { Say(s.Got ? "The market service didn't answer." : "Asking the markets…", Role.Body, 13, x, 70, wd, Mut); break; }
                var a = st.EnumerateArray().ToArray(); var f = a[0]; meta = f.GetProperty("name").GetString(); Say(Money(f.GetProperty("price").GetDouble(), f.GetProperty("currency").GetString() ?? ""), Role.Title, 30, x, 60, 220, Tone.Ice); var ch = f.GetProperty("change").GetDouble(); Chip(x + wd, 70, Pct(ch), ch >= 0);
                Spark(x, 102, wd, 40, f.GetProperty("line").EnumerateArray().Select(v => v.GetDouble()).ToList(), ch >= 0 ? Ink : Bad);
                for (int i = 1; i < Math.Min(4, a.Length); i++) { float y = 150 + (i - 1) * 24; var c2 = a[i].GetProperty("change").GetDouble(); Say(a[i].GetProperty("name").GetString() ?? "", Role.Title, 12, x, y + 2, 110, Tone.Ice); Say(Money(a[i].GetProperty("price").GetDouble(), a[i].GetProperty("currency").GetString() ?? ""), Role.Body, 12.5f, x + 112, y + 2, 110, Head_); Chip(x + wd, y, Pct(c2), c2 >= 0); }
                break;
            }
            case "crypto":
            {
                if (s.Part("crypto") is not { ValueKind: JsonValueKind.Array } cr || cr.GetArrayLength() == 0) { Say(s.Got ? "The crypto service didn't answer." : "Asking the prices…", Role.Body, 13, x, 70, wd, Mut); break; } meta = "24 h";
                int i = 0; foreach (var c in cr.EnumerateArray().Take(3)) { float y = 64 + i++ * 50; var ch = c.GetProperty("change").GetDouble(); Tile(x, y, 38, 38); Say(c.GetProperty("symbol").GetString() ?? "", Role.Title, 10.5f, x, y + 12, 38, Ink, center: true); Say(c.GetProperty("name").GetString() ?? "", Role.Body, 13.5f, x + 48, y, 110, Tone.Ice); Say(Money(c.GetProperty("price").GetDouble()), Role.Body, 12, x + 48, y + 20, 110, Mut); Spark(x + 150, y + 6, 64, 26, c.GetProperty("line").EnumerateArray().Select(v => v.GetDouble()).ToList(), ch >= 0 ? Ink : Bad); Chip(x + wd, y + 9, Pct(ch), ch >= 0); }
                break;
            }
            case "news":
            {
                if (s.Part("news") is not { } nw || !nw.TryGetProperty("items", out var it) || it.GetArrayLength() == 0) { Say(s.Got ? "The news feed didn't answer." : "Reading the feed…", Role.Body, 13, x, 70, wd, Mut); break; } meta = nw.GetProperty("source").GetString();
                int i = 0; foreach (var n in it.EnumerateArray().Take(3)) { float y = 60 + i++ * 54; Say(n.GetProperty("title").GetString() ?? "", Role.Body, 13, x, y, wd, Tone.Ice, lines: 2); Say(Ago(n.GetProperty("at").GetInt64()), Role.Body, 11, x, y + 36, wd, Mut); if (i < 3) Line(x, y + 52, x + wd, y + 52, 1, White.Al(.06f)); }
                break;
            }
            case "network":
            {
                meta = s.NetName.Length > 0 ? s.NetName : "Network"; Say("Down", Role.Body, 12, x, 62, 140, Mut); Say(Readings.Rate(r.Down), Role.Title, 26, x, 80, 150, Tone.Ice); Say("Up", Role.Body, 12, x + 160, 62, 140, Mut); Say(Readings.Rate(r.Up), Role.Title, 26, x + 160, 80, 150, Tone.Ice);
                Spark(x, 132, wd, 70, s.Down.Select(v => (double)v).ToList()); break;
            }
            case "battery":
            {
                if (r.Battery < 0) { meta = "Mains"; Say("No battery", Role.Title, 16, x, 74, wd, Tone.Ice); Say("This PC runs on mains power.", Role.Body, 12.5f, x, 100, wd, Mut); break; }
                meta = r.Charging ? "Plugged in" : "On battery"; Ring(66, 132, 44, 8, r.Battery / 100f, r.Battery < 20 && !r.Charging ? Warm : null); Say($"{r.Battery}%", Role.Title, 22, 22, 120, 88, Tone.Ice, center: true);
                Say(r.Charging ? "Charging" : r.Battery < 20 ? "Low, plug in soon" : "Running on battery", Role.Title, 15, 132, 106, 190, Tone.Ice); Say(r.Charging ? "Connected to power" : "Unplugged", Role.Body, 12.5f, 132, 130, 190, Mut);
                break;
            }
            case "music":
            {
                if (s.Song is null) { Say("Nothing is playing.", Role.Title, 15, x, 74, wd, Tone.Ice); Say("Play something in any app and it shows here.", Role.Body, 12.5f, x, 100, wd, Mut, lines: 2); break; }
                meta = s.Player; Box(x, 62, 64, 64, 14, Accent, 1, 1, .4f); Say("\uE8D6", Role.Icon, 24, x, 82, 64, Tone.Ice.Al(.9f), center: true); Say(s.Song, Role.Title, 15, x + 78, 70, wd - 78, Tone.Ice); Say(s.Artist ?? "", Role.Body, 12.5f, x + 78, 96, wd - 78, Mut);
                Track(x, 142, wd, s.Len > 0 ? (float)(s.Pos / s.Len) : 0); float bx = x + wd / 2 - 87;
                foreach (var (id, ic, i) in new[] { ("music.prev", "\uE892", 0), ("music.play", s.Playing ? "\uE769" : "\uE768", 1), ("music.next", "\uE893", 2) }) { float px = bx + i * 62; Pad(id, px, 160, 50, 40); Say(ic, Role.Icon, 16, px, 171, 50, Tone.Ice, center: true); }
                break;
            }
            case "focus":
            {
                double total = s.FocusBreak ? 5 * 60 : 25 * 60, left = s.FocusRun ? Math.Max(0, s.FocusAt - now()) : s.FocusLeft; meta = s.FocusBreak ? "Break" : "Focus";
                Ring(66, 132, 44, 8, (float)(left / total), s.FocusBreak ? Ok : null); Say($"{(int)left / 60:00}:{(int)left % 60:00}", Role.Title, 19, 22, 122, 88, Tone.Ice, center: true);
                Say(s.FocusRun ? (s.FocusBreak ? "Rest your eyes" : "Stay on one thing") : left < total ? "Paused" : "Ready when you are", Role.Title, 14, 132, 84, 190, Tone.Ice);
                if (Pad("focus.go", 132, 116, 92, 38)) { } Say(s.FocusRun ? "Pause" : "Start", Role.Title, 13, 132, 127, 92, Tone.Ice, center: true); Pad("focus.reset", 232, 116, 88, 38); Say("Reset", Role.Title, 13, 232, 127, 88, Head_, center: true);
                break;
            }
            case "tasks":
            {
                if (s.Part("tasks") is not { } t) { Say(s.Got ? "No tasks yet." : "Waiting for the core…", Role.Body, 13, x, 70, wd, Mut); break; } meta = $"{t.GetProperty("open").GetInt32()} open · {t.GetProperty("done").GetInt32()} done today";
                var items = t.GetProperty("items").EnumerateArray().Take(4).ToArray(); if (items.Length == 0) { Say("All clear.", Role.Title, 15, x, 74, wd, Tone.Ice); Say("Say “add a task…” to plan something.", Role.Body, 12.5f, x, 100, wd, Mut); break; }
                for (int i = 0; i < items.Length; i++) { float y = 64 + i * 38; bool doing = items[i].GetProperty("doing").GetBoolean(); Box(x, y + 2, 18, 18, 6, doing ? Accent : White.Al(.10f), 1, 0, doing ? .4f : 0); Say(items[i].GetProperty("title").GetString() ?? "", Role.Body, 13, x + 30, y, wd - 30, Tone.Ice); if (items[i].GetProperty("due") is { ValueKind: JsonValueKind.Number } du) Say("Due " + When(du.GetInt64()), Role.Body, 11, x + 30, y + 18, wd - 30, Mut); }
                break;
            }
            case "week":
            {
                if (s.Part("week") is not { ValueKind: JsonValueKind.Array } wk) { Say(s.Got ? "No finished tasks yet." : "Waiting for the core…", Role.Body, 13, x, 70, wd, Mut); break; }
                var d = wk.EnumerateArray().ToArray(); int max = Math.Max(1, d.Max(v => v.GetProperty("done").GetInt32())), sum = d.Sum(v => v.GetProperty("done").GetInt32()); meta = $"{sum} done";
                float cw = wd / d.Length; for (int i = 0; i < d.Length; i++) { int n = d[i].GetProperty("done").GetInt32(); float h = 4 + 104 * n / (float)max, cx = x + (i + .5f) * cw; bool today = i == d.Length - 1; Box(cx - 6, 176 - h, 12, h, 6, Accent.Al(today ? 1 : .7f), 2, 0, today ? .6f : 0); Say(d[i].GetProperty("day").GetString() ?? "", Role.Body, 11, cx - cw / 2, 184, cw, today ? Tone.Ice : Mut, center: true); if (n > 0) Say(n.ToString(C), Role.Body, 10.5f, cx - cw / 2, 158 - h, cw, Mut, center: true); }
                break;
            }
            case "shortcuts":
            {
                (string Id, string Icon, string Name)[] a = [("talk", "\uE720", "Talk"), ("type", "\uE765", "Type"), ("show.today", "\uE787", "Today"), ("deep", "\uE7B3", "EREN"), ("open.files", "\uE8B7", "Files"), ("open.settings", "\uE713", "Settings")];
                for (int i = 0; i < 6; i++) { float tw = (wd - 16) / 3, tx = x + i % 3 * (tw + 8), ty = 62 + i / 3 * 72; var hot = Pad(a[i].Id, tx, ty, tw, 64); Say(a[i].Icon, Role.Icon, 18, tx, ty + 12, tw, hot ? Tone.Ice : Ink, center: true); Say(a[i].Name, Role.Body, 12, tx, ty + 38, tw, hot ? Tone.Ice : Head_, center: true); }
                break;
            }
        }
        switch (look)
        {
            case "wall": Say($"{Number:00}", Role.Title, 13, 20, 22, 30, Mut.Al(.7f)); Say(k.Name.ToUpperInvariant(), Role.Title, 13, 52, 22, 200, Head_); Say(meta != null ? $"{meta} · {Number} / {s.Count}" : $"{Number} / {s.Count}", Role.Title, 11, 150, 24, W - 170, Accent, right: true); break;
            case "file": Say(k.Name.ToUpperInvariant(), Role.Title, 11.5f, 20, 24, 200, Mut); if (meta != null) Pill(W - 18, 18, meta, true); break;
            default:
                Shape(18, 16, 32, 32, 16, Vector4.Lerp(new(.10f, .47f, .98f, 1), new(.48f, .25f, .92f, 1), E.Crimson), glow: .25f); Say($"{Number:00}", Role.Label, 12, 18, 25, 32, Tone.Ice, center: true);
                Say(k.Name, Role.Title, 16, 60, 22, 170, Tone.Ice); if (meta != null) Pill(W - 18, 19, meta, true); break;
        }
    }
    static string Cap(string? t) => string.IsNullOrEmpty(t) ? "" : char.ToUpperInvariant(t[0]) + t[1..];
    static string Look(string id) => id switch { "calendar" => "Calendar", "drive" => "Drive", "github" => "GitHub", "gmail" => "Gmail", "phone" => "Phone", "sheets" => "Sheets", "youtube" => "YouTube", "slack" => "Slack", "notion" => "Notion", _ => id.Length > 0 ? char.ToUpperInvariant(id[0]) + id[1..] : id };
}

/// <summary>The capsule at the left edge: the six chosen panels as icons, and the way to choose others.</summary>
public sealed class Rail(Engine e, Words w, Side s, Func<string[]> show, Func<double> now) : Panel(e, w)
{
    public override string Id => "rail"; protected override (float X, float Y) CloseAt => (-900, -900); protected override bool Live => true;
    public override void Build() { W = 58; H = 20 + 6 * 50 + 12 + 50; Framed = false; }
    protected override void Paint()
    {
        float q = Show(-.2f, .45f); var ids = show(); H = 20 + ids.Length * 50 + 12 + 50;
        if (Glassy) E.Quad(Fx.Card, -20, -20, W + 40, H + 40, Accent.Al(q), new(.12f, 1, .22f, .55f), new(W, H, 29, 20), new(.25f, s.Dark ? 1 : 0, 0, 3), z: 2);
        else E.Quad(Fx.Card, -20, -20, W + 40, H + 40, Vector4.Lerp(Accent, Tone.Ice, .35f).Al(q), new(.28f, .72f, .18f, .30f), new(W, H, 29, 20), new(.35f, s.Dark ? 1 : 0, 0, 0), z: 2);
        for (int i = 0; i < ids.Length; i++)
        {
            var k = Catalog.Of(ids[i])!; float cy = 10 + i * 50; Touches.Add(new("spot." + k.Id, 9, cy, 40, 40)); bool hot = Hover && In(9, cy, 40, 40), on = s.SpotId == k.Id && now() < s.Spot;
            if (hot || on) E.Quad(Fx.Card, 8, cy - 1, 42, 42, (s.Dark ? Tone.Ice : new Vector4(1, 1, 1, 1)).Al(on ? .26f : .16f), default, new(40, 40, 20, 1), new(0, 0, 0, 1), z: -1);
            Text(k.Icon, Role.Icon, 16, 9, cy + 11, 40, Tone.Ice, 0, 1, -3, center: true, hot: 0);
        }
        float hy = 10 + ids.Length * 50 + 4; Line(16, hy, 42, hy, 1, Tone.Ice.Al(.18f)); float gy = hy + 10; Touches.Add(new("pick", 9, gy, 40, 40));
        E.Quad(Fx.Card, 8, gy - 1, 42, 42, Tone.Ice.Al(Hover && In(9, gy, 40, 40) ? .26f : .14f), default, new(40, 40, 20, 1), new(0, 0, 0, 1), z: -1); Text("\uF0E2", Role.Icon, 16, 9, gy + 11, 40, Tone.Ice, 0, 1, -3, center: true, hot: 0);
    }
}

/// <summary>The sheet the owner picks the six from. Picking fills the next free place; a place that is full is emptied by clicking it.</summary>
public sealed class Picker(Engine e, Words w, Side s) : Panel(e, w)
{
    public override string Id => "picker"; public readonly List<string> Chosen = []; protected override (float X, float Y) CloseAt => (W - 44, 26); protected override bool AlwaysClose => true; protected override bool Live => true;
    public override void Build() { W = 1240; H = 612; Framed = false; }
    static readonly Vector4 Mut = new(.56f, .65f, .73f, 1);
    protected override void Paint()
    {
        float q = Show(-.2f, .4f); var A = Accent;
        if (Glassy) E.Quad(Fx.Card, -30, -30 + (1 - Mo.Out(q)) * 18, W + 60, H + 60, A.Al(q), new(.10f, 1, .22f, .55f), new(W, H, 28, 30), new(.35f, s.Dark ? 1 : 0, 0, 3), z: 2);
        else { E.Quad(Fx.Card, -30, -30 + (1 - Mo.Out(q)) * 18, W + 60, H + 60, A.Al(q), new(.10f, 1, .14f, .16f), new(W, H, 28, 30), new(.5f, s.Dark ? 1 : 0, 0, 0), z: 2); E.Quad(Fx.Card, -30, -30, W + 60, H + 60, new Vector4(.008f, .022f, .045f, .55f * q), new(0, 1, 0, 0), new(W, H, 28, 30), new(0, 1, 0, 0), z: 3); } if (q < .05f) return;
        Text("Choose your side panels", Role.Title, 24, 30, 26, 700, Tone.Ice, 0, 1, -3, hot: 0);
        Text("Six fit beside the eyes: the first three stand at the left, the next three at the right. Click a panel to add it; click a place above to empty it.", Role.Body, 13.5f, 30, 62, 1100, Mut, 0, 1, -3, hot: 0);
        float sw = (W - 60 - 50) / 6f;
        for (int i = 0; i < 6; i++)
        {
            float sx = 30 + i * (sw + 10), sy = 96; bool full = i < Chosen.Count; Touches.Add(new("slot." + i, sx, sy, sw, 54)); bool hot = Hover && In(sx, sy, sw, 54);
            E.Quad(Fx.Card, sx - 1, sy - 1, sw + 2, 56, (full ? A : Tone.Ice).Al(full ? (hot ? .26f : .16f) : .05f), default, new(sw, 54, 14, 1), new(0, 0, 0, 1), z: -1);
            Text((i < 3 ? "LEFT " : "RIGHT ") + (i % 3 + 1), Role.Title, 10.5f, sx + 12, sy + 8, 100, full ? Ink : Mut, 0, 1, -3, hot: 0);
            Text(full ? Catalog.Of(Chosen[i])!.Name : "Empty", Role.Body, 13, sx + 12, sy + 26, sw - 24, full ? Tone.Ice : Mut, 0, 1, -3, hot: 0);
        }
        float gw = (W - 60 - 40) / 5f;
        for (int i = 0; i < Catalog.All.Length; i++)
        {
            var k = Catalog.All[i]; float gx = 30 + i % 5 * (gw + 10), gy = 170 + i / 5 * 92; int at = Chosen.IndexOf(k.Id); bool sel = at >= 0, off = !sel && Chosen.Count >= 6, hot = Hover && In(gx, gy, gw, 82) && !off;
            Touches.Add(new("opt." + k.Id, gx, gy, gw, 82)); var a = off ? (Glassy ? .66f : .45f) : 1; var mut = Glassy ? new Vector4(.74f, .81f, .88f, 1) : Mut;
            E.Quad(Fx.Card, gx - 1, gy - 1, gw + 2, 84, (sel ? A : Tone.Ice).Al((sel ? .18f : hot ? .09f : .04f) * a), default, new(gw, 82, 16, 1), new(0, 0, 0, 1), z: -1);
            if (sel || hot) E.Quad(Fx.Card, gx - 1, gy - 1, gw + 2, 84, Ink.Al(sel ? .7f : .4f), new(0, 0, 1, 0), new(gw, 82, 16, 1), new(0, 0, 0, 0), z: -2);
            Text(k.Icon, Role.Icon, 16, gx + 14, gy + 12, 24, Ink.Al(a), 0, 1, -3, hot: 0); Text(k.Name, Role.Title, 13.5f, gx + 44, gy + 11, gw - 80, Tone.Ice.Al(a), 0, 1, -3, hot: 0);
            Text(k.What, Role.Body, 11.5f, gx + 14, gy + 36, gw - 28, mut.Al(a), 0, 1, -3, hot: 0);
            var (tn, tc) = k.Tag switch { "live" => ("Live", new Vector4(.365f, .792f, .647f, 1)), "net" => ("Internet", new Vector4(.98f, .70f, .36f, 1)), _ => ("On this PC", Ink) }; var tb = T.Set(tn, Role.Body, 10.5f, 200, 1);
            E.Quad(Fx.Card, gx + 13, gy + 57, tb.W + 16, 20, tc.Al(.16f * a), default, new(tb.W + 14, 18, 9, 1), new(0, 0, 0, 1), z: -1); Text(tn, Role.Body, 10.5f, gx + 21, gy + 59, 200, tc.Al(a), 0, 1, -3, hot: 0);
            if (sel) { E.Quad(Fx.Card, gx + gw - 36, gy + 10, 24, 24, Ink, default, new(22, 22, 11, 1), new(0, 0, 0, 1), z: -3); Text((at + 1).ToString(CultureInfo.InvariantCulture), Role.Title, 12, gx + gw - 35, gy + 13, 22, Tone.Black, 0, 1, -4, center: true, hot: 0); }
        }
        float fy = H - 58; Text(Chosen.Count < 6 ? $"{6 - Chosen.Count} place{(Chosen.Count == 5 ? "" : "s")} still free." : "All six places are filled.", Role.Body, 12.5f, 30, fy + 12, 500, Mut, 0, 1, -3, hot: 0);
        foreach (var (id, label, x0, wd, main) in new[] { ("glass", s.Dark ? "Glass: dark" : "Glass: frosted", W - 470f, 150f, false), ("reset", "Standard six", W - 310f, 140f, false), ("done", "Done", W - 160f, 130f, true) })
        {
            Touches.Add(new(id, x0, fy, wd, 42)); bool hot = Hover && In(x0, fy, wd, 42);
            E.Quad(Fx.Card, x0 - 1, fy - 1, wd + 2, 44, main ? Ink.Al(hot ? 1 : .9f) : Tone.Ice.Al(hot ? .14f : .07f), default, new(wd, 42, 14, 1), new(0, 0, 0, 1), z: -1);
            Text(label, Role.Title, 13.5f, x0, fy + 11, wd, main ? Tone.Black : Tone.Ice, 0, 1, -3, center: true, hot: 0);
        }
    }
}
