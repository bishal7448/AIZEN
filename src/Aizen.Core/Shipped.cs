using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Aizen.Core;

/// <summary>The sign-in IDs this copy of AIZEN ships, from assets\signin.json beside the program. Empty or missing means "not set up":
/// sign-in then needs the owner's own Google client or GitHub token.</summary>
public static class Shipped
{
    static readonly Lazy<(string? G, string? GS, string? H)> _ids = new(Read);
    public static string? Google => _ids.Value.G; public static string? GoogleSecret => _ids.Value.GS; public static string? GitHub => _ids.Value.H;
    static (string?, string?, string?) Read()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
        {
            var f = Path.Combine(d.FullName, "assets", "signin.json"); if (!File.Exists(f)) continue;
            try
            {
                using var j = JsonDocument.Parse(File.ReadAllText(f)); var r = j.RootElement;
                static string? S(JsonElement e, string a, string b) => e.TryGetProperty(a, out var x) && x.TryGetProperty(b, out var y) && y.GetString() is { Length: > 0 } s ? s.Trim() : null;
                return (S(r, "google", "client"), S(r, "google", "secret"), S(r, "github", "client"));
            }
            catch (JsonException) { return (null, null, null); }
        }
        return (null, null, null);
    }
}

/// <summary>New versions of AIZEN, from the public releases on GitHub. Each installer is checked against the SHA256.txt published with it.</summary>
public static class Releases
{
    public const string Repo = "bishal7448/AIZEN";
    public sealed record Release(Version Version, string Tag, string Notes, string Page, string Setup, string SetupName, long Size, string? Sums, DateTimeOffset At);
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(10), DefaultRequestHeaders = { { "User-Agent", "AIZEN-updater" }, { "Accept", "application/vnd.github+json" } } };
    public static Version Current => Three(typeof(Releases).Assembly.GetName().Version ?? new(0, 0, 0));
    static Version Three(Version v) => new(v.Major, Math.Max(0, v.Minor), Math.Max(0, v.Build));

    /// <summary>The newest public release, or null when there is none or it carries no installer.</summary>
    public static async Task<Release?> Latest(CancellationToken c = default)
    {
        using var r = await Http.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest", c); if (r.StatusCode == System.Net.HttpStatusCode.NotFound) return null; r.EnsureSuccessStatusCode();
        using var j = JsonDocument.Parse(await r.Content.ReadAsStringAsync(c)); var e = j.RootElement; var tag = e.GetProperty("tag_name").GetString() ?? "";
        if (!Version.TryParse(tag.TrimStart('v', 'V'), out var v)) return null; string? setup = null, name = null, sums = null; long size = 0;
        foreach (var a in e.GetProperty("assets").EnumerateArray())
        {
            var n = a.GetProperty("name").GetString() ?? ""; var u = a.GetProperty("browser_download_url").GetString() ?? "";
            if (Regex.IsMatch(n, @"^AIZEN-Setup-[\d.]+\.exe$")) { setup = u; name = n; size = a.GetProperty("size").GetInt64(); } else if (n == "SHA256.txt") sums = u;
        }
        if (setup == null) return null;
        return new(Three(v), tag, e.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "", e.GetProperty("html_url").GetString() ?? "", setup, name!, size, sums, e.TryGetProperty("published_at", out var p) && p.TryGetDateTimeOffset(out var at) ? at : DateTimeOffset.Now);
    }
    public static bool Newer(Release r) => r.Version > Current;

    /// <summary>Downloads the installer to the temporary folder and checks it against the release's SHA256.txt; returns its path.</summary>
    public static async Task<string> Fetch(Release r, IProgress<(long Done, long All)>? p, CancellationToken c = default)
    {
        if (r.Sums == null) throw new InvalidOperationException("This release has no SHA256.txt to check the installer against, so it won't be installed.");
        var want = Expect(await Http.GetStringAsync(r.Sums, c), r.SetupName) ?? throw new InvalidOperationException($"SHA256.txt doesn't list {r.SetupName}, so it won't be installed.");
        var dir = Path.Combine(Path.GetTempPath(), "AIZEN-update"); Directory.CreateDirectory(dir); var to = Path.Combine(dir, r.SetupName); var part = to + ".part";
        using (var res = await Http.GetAsync(r.Setup, HttpCompletionOption.ResponseHeadersRead, c))
        {
            res.EnsureSuccessStatusCode(); long all = res.Content.Headers.ContentLength ?? r.Size, done = 0; using var src = await res.Content.ReadAsStreamAsync(c); using var dst = File.Create(part); var buf = new byte[1 << 16];
            for (int n; (n = await src.ReadAsync(buf, c)) > 0;) { await dst.WriteAsync(buf.AsMemory(0, n), c); done += n; p?.Report((done, all)); }
        }
        string got; using (var f = File.OpenRead(part)) got = Convert.ToHexString(await SHA256.HashDataAsync(f, c));
        if (!got.Equals(want, StringComparison.OrdinalIgnoreCase)) { File.Delete(part); throw new InvalidOperationException("The download doesn't match the release's fingerprint, so it was deleted and nothing was installed. Try again later."); }
        File.Move(part, to, true); return to;
    }
    /// <summary>The fingerprint SHA256.txt gives a file, in "hash  name" or "hash *name" lines.</summary>
    public static string? Expect(string sums, string name)
    {
        foreach (var l in sums.Split('\n')) { var m = Regex.Match(l.Trim(), @"^([0-9a-fA-F]{64})\s+\*?(.+)$"); if (m.Success && m.Groups[2].Value.Trim() == name) return m.Groups[1].Value; }
        return null;
    }
}
