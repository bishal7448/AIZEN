using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text.Json;
using Aizen.Core;
using Aizen.Core.Guardian;

namespace Aizen.Service;

/// <summary>
/// Sign-in with GitHub the way desktop apps do it (the OAuth device flow): GitHub gives a short code, the owner enters it on github.com
/// in their own browser and presses Authorize, and the token comes back here. AIZEN never sees a password, and only reads with it.
/// </summary>
public sealed class GitHubSignIn(Kernel k, string? test = null, string? client = null)
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(25), DefaultRequestHeaders = { { "User-Agent", "AIZEN" }, { "Accept", "application/json" } } };
    readonly ConcurrentDictionary<string, (string Device, int Every, DateTimeOffset Until)> _open = new();
    string Site => test ?? "https://github.com"; string Api => test ?? "https://api.github.com";
    string? Id => client ?? Shipped.GitHub; public bool Ready => Id != null;

    async Task<JsonElement> Post(string path, Dictionary<string, string> f, CancellationToken c)
    {
        using var r = await Http.PostAsync(Site + path, new FormUrlEncodedContent(f), c); var s = await r.Content.ReadAsStringAsync(c);
        if (!r.IsSuccessStatusCode) throw new Refused($"GitHub said no ({(int)r.StatusCode}). Try again in a minute.", false);
        return JsonDocument.Parse(s).RootElement.Clone();
    }

    /// <summary>Asks GitHub for a code for the owner to enter. Returns the code, the page to enter it on, and a key to wait with.</summary>
    public async Task<object> Start(CancellationToken c)
    {
        var id = Id ?? throw new Refused("Sign-in with GitHub isn't set up in this copy of AIZEN. Paste a token under Advanced instead.", true);
        var d = await Post("/login/device/code", new() { ["client_id"] = id, ["scope"] = "repo read:user" }, c);
        if (d.Str("device_code") is not { } device) throw new Refused("GitHub didn't give a sign-in code. Device sign-in may be off for this app.", true);
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(8)); var secs = (int)(d.Num("expires_in") ?? 900);
        _open[key] = (device, (int)(d.Num("interval") ?? 5), k.Clock.Now.AddSeconds(secs));
        return new { id = key, code = d.Str("user_code"), url = d.Str("verification_uri") ?? "https://github.com/login/device", seconds = secs };
    }

    /// <summary>Waits until the owner has pressed Authorize on GitHub, then keeps the token and returns who signed in.</summary>
    public async Task<object> Wait(string key, CancellationToken c)
    {
        var id = Id!;
        while (_open.TryGetValue(key, out var w))
        {
            if (k.Clock.Now > w.Until) { _open.TryRemove(key, out _); throw new Refused("The code ran out. Press Sign in with GitHub again.", true); }
            await Task.Delay(TimeSpan.FromSeconds(w.Every), c); if (!_open.ContainsKey(key)) break;
            var d = await Post("/login/oauth/access_token", new() { ["client_id"] = id, ["device_code"] = w.Device, ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code" }, c);
            switch (d.Str("error"))
            {
                case "authorization_pending": continue;
                case "slow_down": _open[key] = w with { Every = w.Every + 5 }; continue;
                case "access_denied": _open.TryRemove(key, out _); throw new Refused("GitHub sign-in was cancelled.", true);
                case "expired_token": _open.TryRemove(key, out _); throw new Refused("The code ran out. Press Sign in with GitHub again.", true);
                case { } other: _open.TryRemove(key, out _); throw new Refused($"GitHub sign-in failed: {d.Str("error_description") ?? other}.", true);
            }
            if (d.Str("access_token") is not { } token) continue;
            _open.TryRemove(key, out _); k.Secrets.Set("github", token);
            using var q = new HttpRequestMessage(HttpMethod.Get, Api + "/user"); q.Headers.Authorization = new("Bearer", token); q.Headers.Accept.ParseAdd("application/vnd.github+json");
            string login = ""; try { using var r = await Http.SendAsync(q, c); if (r.IsSuccessStatusCode) login = JsonDocument.Parse(await r.Content.ReadAsStringAsync(c)).RootElement.Str("login") ?? ""; } catch (HttpRequestException) { }
            k.Settings.Set("github.login", login, Origin.Owner); k.Events.Publish("secret.changed", new { name = "github" }, Origin.Owner, "github"); return new { login };
        }
        throw new Refused("GitHub sign-in was cancelled.", true);
    }
    public void Cancel(string key) => _open.TryRemove(key, out _);

    /// <summary>Forgets the token here. GitHub keeps the app listed under Settings, Applications, where it can be revoked too.</summary>
    public void SignOut() { k.Secrets.Remove("github"); k.Settings.Set("github.login", "", Origin.Owner); k.Events.Publish("secret.changed", new { name = "github" }, Origin.Owner, "github"); }
}
