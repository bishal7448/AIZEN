using System.Net;
using System.Text;
using Aizen.Core;
using Aizen.Service;

namespace Aizen.Tests;

/// <summary>GitHub's device sign-in, answered by a stand-in for github.com, and the fingerprint check updates rely on.</summary>
public class SignInUpdateTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "aizen-gh-" + Guid.NewGuid().ToString("n")); readonly HttpListener _l = new(); readonly string _url; readonly Kernel k; int _polls; public string Answer = "token";
    public SignInUpdateTests()
    {
        var p = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0); p.Start(); var port = ((IPEndPoint)p.LocalEndpoint).Port; p.Stop(); _url = $"http://localhost:{port}"; _l.Prefixes.Add(_url + "/"); _l.Start(); _ = Task.Run(Run);
        var d = new DateTime(2026, 12, 25, 12, 0, 0); k = new(_dir, new FakeClock(new(d, TimeZoneInfo.Local.GetUtcOffset(d))), _ => [new Scripted("local")]);
    }
    async Task Run()
    {
        while (_l.IsListening)
        {
            HttpListenerContext c; try { c = await _l.GetContextAsync(); } catch { return; }
            var body = await new StreamReader(c.Request.InputStream).ReadToEndAsync(); var path = c.Request.Url!.AbsolutePath; object o = new { };
            if (path == "/login/device/code") o = body.Contains("client_id=app") ? new { device_code = "dev", user_code = "WDJB-MJHT", verification_uri = "https://github.com/login/device", expires_in = 900, interval = 0 } : new { };
            else if (path == "/login/oauth/access_token") o = ++_polls < 3 ? new { error = "authorization_pending" } : Answer == "token" ? new { access_token = "gho_x", token_type = "bearer", scope = "repo,read:user" } : (object)new { error = Answer };
            else if (path == "/user") o = c.Request.Headers["Authorization"] == "Bearer gho_x" ? new { login = "maker" } : new { };
            var b = Encoding.UTF8.GetBytes(Json.Write(o)); c.Response.ContentType = "application/json"; c.Response.OutputStream.Write(b); c.Response.Close();
        }
    }
    public void Dispose() { k.Dispose(); _l.Close(); try { Directory.Delete(_dir, true); } catch (IOException) { } }

    [Fact] public async Task Signing_in_with_GitHub_keeps_the_token_once_the_owner_authorizes()
    {
        var gh = new GitHubSignIn(k, _url, "app"); Assert.True(gh.Ready);
        var s = Json.Element(await gh.Start(default)); Assert.Equal("WDJB-MJHT", s.Str("code")); Assert.False(k.Secrets.Has("github"));
        var who = Json.Element(await gh.Wait(s.Str("id")!, default)); Assert.Equal("maker", who.Str("login"));
        Assert.Equal("gho_x", k.Secrets.Get("github")); Assert.Equal("maker", k.Settings.Get("github.login", "")); Assert.Equal(3, _polls);
        gh.SignOut(); Assert.False(k.Secrets.Has("github")); Assert.Equal("", k.Settings.Get("github.login", ""));
    }

    [Fact] public async Task A_refused_GitHub_sign_in_keeps_nothing()
    {
        Answer = "access_denied"; var gh = new GitHubSignIn(k, _url, "app"); var s = Json.Element(await gh.Start(default));
        var e = await Assert.ThrowsAsync<Refused>(() => gh.Wait(s.Str("id")!, default)); Assert.Contains("cancelled", e.Message); Assert.False(k.Secrets.Has("github"));
    }

    [Fact] public async Task GitHub_sign_in_says_so_when_this_copy_has_no_app_of_its_own()
    {
        var gh = new GitHubSignIn(k, _url, null); if (gh.Ready) return;   // a build with a shipped ID has nothing to refuse
        await Assert.ThrowsAsync<Refused>(() => gh.Start(default));
    }

    [Theory]
    [InlineData("826f4c95a1ac7fb0f0b0bc7bceb97f28005b9129f4114513bee7abdc81a702c3  AIZEN-Setup-1.3.0.exe", "AIZEN-Setup-1.3.0.exe", "826f4c95a1ac7fb0f0b0bc7bceb97f28005b9129f4114513bee7abdc81a702c3")]
    [InlineData("aa  other.zip\r\n826F4C95A1AC7FB0F0B0BC7BCEB97F28005B9129F4114513BEE7ABDC81A702C3 *AIZEN-Setup-1.3.0.exe\r\n", "AIZEN-Setup-1.3.0.exe", "826F4C95A1AC7FB0F0B0BC7BCEB97F28005B9129F4114513BEE7ABDC81A702C3")]
    [InlineData("826f4c95a1ac7fb0f0b0bc7bceb97f28005b9129f4114513bee7abdc81a702c3  AIZEN-Setup-1.3.0.exe.bak", "AIZEN-Setup-1.3.0.exe", null)]
    [InlineData("not a hash  AIZEN-Setup-1.3.0.exe", "AIZEN-Setup-1.3.0.exe", null)]
    public void The_installer_is_only_trusted_with_its_own_line_in_SHA256_txt(string sums, string name, string? want) => Assert.Equal(want, Releases.Expect(sums, name));
}
