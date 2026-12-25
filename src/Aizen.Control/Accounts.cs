using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Aizen.Core;
using Aizen.Core.Wire;
using static Aizen.Control.Kit;

namespace Aizen.Control;

/// <summary>Sign-in the way other apps do it: one button for Google, one for GitHub, and AIZEN keeps itself up to date from GitHub.</summary>
sealed partial class Window_
{
    /// <summary>A real button: glass, the bright one for the main step, or Google's white and GitHub's dark for their own sign-in.</summary>
    static Button Btn(string word, Func<Task> act, string kind = "plain", string? mark = null)
    {
        var (bg, fg, edge) = kind switch
        {
            "go" => ((Brush)new LinearGradientBrush(Color.FromRgb(0x96, 0xE1, 0xFF), Color.FromRgb(0x3C, 0xB4, 0xFF), 90), (Brush)A(0xFF, 0x04, 0x26, 0x3D), (Brush)Brushes.Transparent),
            "white" => (Brushes.White, (Brush)A(0xFF, 0x1F, 0x1F, 0x1F), (Brush)Brushes.Transparent),
            "dark" => (A(0xFF, 0x24, 0x29, 0x2F), (Brush)Brushes.White, (Brush)A(0x40, 0xFF, 0xFF, 0xFF)),
            _ => (A(0x1A, 0xFF, 0xFF, 0xFF), (Brush)Ice, (Brush)A(0x33, 0xFF, 0xFF, 0xFF)),
        };
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        if (mark != null) row.Children.Add(new TextBlock { Text = mark, FontFamily = new FontFamily("Arial"), FontWeight = FontWeights.Bold, FontSize = 17, Foreground = A(0xFF, 0x42, 0x85, 0xF4), Margin = new(0, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(new TextBlock { Text = word, FontSize = 15.5, Foreground = fg, FontWeight = kind is "plain" ? FontWeights.Normal : FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        var box = new Border { Child = row, Background = bg, BorderBrush = edge, BorderThickness = new(1), CornerRadius = new(Look == "file" ? 18 : 12), Padding = new(17, 9, 17, 10) };
        if (kind == "go") box.Effect = new DropShadowEffect { Color = Color.FromRgb(0x4F, 0xC3, 0xFF), BlurRadius = 22, ShadowDepth = 0, Opacity = .5 };
        var b = new Button { Content = box, Template = Plain, Cursor = Cursors.Hand, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center }; AutomationProperties.SetName(b, word);
        b.MouseEnter += (_, _) => box.Opacity = .86; b.MouseLeave += (_, _) => box.Opacity = 1;
        b.Click += async (_, _) => { b.IsEnabled = false; box.Opacity = .6; try { await act(); } catch (Exception e) { Say?.Invoke(e.Message); } finally { b.IsEnabled = true; box.Opacity = 1; } }; return b;
    }
    static Border Logo(string t, Brush bg, Brush fg, string font = "Arial") => new() { Width = 42, Height = 42, CornerRadius = new(12), Background = bg, Margin = new(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Top, Child = new TextBlock { Text = t, FontFamily = new FontFamily(font), FontWeight = FontWeights.Bold, FontSize = 19, Foreground = fg, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
    static Border Chip_(string name, string word, Brush ink) => new() { Background = A(0x12, 0xFF, 0xFF, 0xFF), BorderBrush = A(0x20, 0xFF, 0xFF, 0xFF), BorderThickness = new(1), CornerRadius = new(10), Padding = new(10, 3, 10, 4), Margin = new(0, 0, 6, 6), Child = new TextBlock { FontSize = 13, Foreground = Mist, Inlines = { new System.Windows.Documents.Run(name + " "), new System.Windows.Documents.Run(word) { Foreground = ink } } } };

    /// <summary>One account: its mark, its name and state, what it gives, and the one button that matters now. Below, whatever goes with it.</summary>
    static Border Card(Border logo, string name, string? state, Brush ink, string about, UIElement? right, StackPanel below, bool lit = false)
    {
        var g = new Grid(); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); g.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); g.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); g.Children.Add(logo);
        var head = new TextBlock { FontSize = 17.5, Foreground = Ice, TextWrapping = TextWrapping.Wrap }; head.Inlines.Add(name); if (state is { Length: > 0 }) head.Inlines.Add(new System.Windows.Documents.Run("  ·  " + state) { FontSize = 14, Foreground = ink });
        var mid = Stack(head, Text(about, 14.5, B2).Gap(t: 2)); mid.Margin = new(0, 0, 16, 0); Grid.SetColumn(mid, 1); g.Children.Add(mid); if (right != null) { Grid.SetColumn(right, 2); g.Children.Add(right); }
        var all = Stack(g, below); var b = new Border { Child = all, Background = A(0x12, 0xFF, 0xFF, 0xFF), BorderBrush = lit ? A(0x90, 0x80, 0xDB, 0xED) : A(0x22, 0xFF, 0xFF, 0xFF), BorderThickness = new(1), CornerRadius = new(Look == "wall" ? 12 : 18), Padding = new(18, 15, 18, 15), Margin = new(0, 0, 0, 12) };
        if (lit) b.Effect = new DropShadowEffect { Color = Color.FromRgb(0x4F, 0xC3, 0xFF), BlurRadius = 22, ShadowDepth = 0, Opacity = .25 }; return b;
    }
    static readonly Brush B2 = A(0xFF, 0xB9, 0xC2, 0xCA);
    static TextBlock Kicker(string s) => Text(s.ToUpperInvariant(), 12.5, A(0xFF, 0x9F, 0xB2, 0xC5), FontWeights.Medium).Gap(t: 18, b: 10);

    async Task Accounts()
    {
        var list = await Call("connectors"); var si = await Call("signin"); var st = list.EnumerateArray().ToDictionary(c => c.Str("id") ?? "", c => (State: c.Str("state") ?? "setup", Name: c.Str("name") ?? ""));
        (string, Brush) Word(string s) => s switch { "connected" => ("Connected", Good), "broken" => ("Not working", Amber), "waiting" => ("Not checked yet", Mist), "limited" => ("Limited", Mist), "unsupported" => ("Not available", Faint), _ => ("Not connected", Faint) };
        string[] g = ["gmail", "calendar", "drive", "sheets", "youtube"]; var googleIn = g.Any(x => st.TryGetValue(x, out var v) && v.State != "setup"); var githubIn = st.TryGetValue("github", out var gh) && gh.State != "setup";
        bool canGoogle = si.Bool("google") == true, canGitHub = si.Bool("github") == true; var email = si.Str("email") ?? ""; var login = si.Str("login") ?? "";
        Put(Text("Sign in once and AIZEN does the rest. It only reads, apart from Gmail drafts if you allow them, and it can't send mail.", 15, Mist).Gap(b: 4), Kicker("Accounts"));

        var gb = new StackPanel(); var gLogo = Logo("G", Brushes.White, A(0xFF, 0x42, 0x85, 0xF4));
        if (googleIn)
        {
            var chips = new WrapPanel { Margin = new(56, 12, 0, 0) }; foreach (var x in g) if (st.TryGetValue(x, out var v)) { var (w, ink) = Word(v.State); chips.Children.Add(Chip_(v.Name.Replace("Google ", ""), w, ink)); } gb.Children.Add(chips);
            var sw = Stack(Row("Allow reply drafts in Gmail", "AIZEN can write drafts. It has no way to send mail.", Switch("Allow reply drafts in Gmail", On("google.drafts"), Keep("google.drafts"))), Row("Keep a sponsorship sheet", "One spreadsheet that AIZEN creates. It can't see your others.", Switch("Keep a sponsorship sheet", On("sheets.sponsorships"), Keep("sheets.sponsorships")))); sw.Margin = new(56, 4, 0, 0); gb.Children.Add(sw);
            Put(Card(gLogo, "Google", email.Length > 0 ? $"Signed in as {email}" : "Signed in", Good, "Gmail, Calendar, Drive, Sheets and YouTube. Read-only unless you allow drafts.", Btn("Sign out", async () => { await Call("google.signout"); Say?.Invoke("Signed out of Google, and its permission withdrawn."); await Go("Connections"); }), gb));
        }
        else if (canGoogle)
            Put(Card(gLogo, "Google", null, Mist, "Gmail, Calendar, Drive, Sheets and YouTube. Your password stays with Google.", Btn("Sign in with Google", async () => { Say?.Invoke("Finish signing in in your browser."); await Call("google.signin"); Say?.Invoke("Signed in to Google."); await Go("Connections"); }, "white", "G"), gb));
        else Put(Card(gLogo, "Google", "Not set up in this copy", Faint, "This copy of AIZEN has no Google sign-in of its own. Use your own client under Advanced, below.", null, gb));

        var hb = new StackPanel(); var hLogo = Logo("</>", A(0xFF, 0x24, 0x29, 0x2F), Brushes.White, "Consolas"); ((TextBlock)hLogo.Child).FontSize = 14;
        if (githubIn) Put(Card(hLogo, "GitHub", login.Length > 0 ? $"Signed in as {login}" : "Signed in", Good, "Issues and pull requests assigned to you. AIZEN only reads them.", Btn("Sign out", async () => { await Call("github.signout"); Say?.Invoke("Signed out of GitHub. You can also remove AIZEN on github.com, Settings, Applications."); await Go("Connections"); }), hb));
        else if (canGitHub)
        {
            Border card = null!; var at = _page.Children.Count;
            async Task Begin()
            {
                var r = await Call("github.start"); var id = r.Str("id")!; var code = r.Str("code") ?? ""; Clipboard.SetText(code); Web(r.Str("url") ?? "https://github.com/login/device");
                var big = new Border { Child = new TextBlock { Text = code, FontFamily = new FontFamily("Consolas"), FontSize = 32, FontWeight = FontWeights.Bold, Foreground = Ice }, Padding = new(18, 6, 18, 8), CornerRadius = new(14), Background = A(0x40, 0, 0, 0), BorderBrush = A(0x90, 0x80, 0xDB, 0xED), BorderThickness = new(1), Margin = new(0, 0, 16, 0) };
                var g2 = new Grid { Margin = new(56, 14, 0, 0) }; g2.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); g2.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); g2.ColumnDefinitions.Add(new() { Width = GridLength.Auto }); g2.Children.Add(big);
                var tell = Text("GitHub opened in your browser and the code is copied. Paste it there and press Authorize; this page updates by itself.", 14, Ice); tell.VerticalAlignment = VerticalAlignment.Center; tell.Margin = new(0, 0, 14, 0); Grid.SetColumn(tell, 1); g2.Children.Add(tell);
                var copy = Btn("Copy code", () => { Clipboard.SetText(code); Say?.Invoke("Copied."); return Task.CompletedTask; }); Grid.SetColumn(copy, 2); g2.Children.Add(copy);
                var wait = new StackPanel(); wait.Children.Add(g2); var i = _page.Children.IndexOf(card);
                var now = Card(Logo("</>", A(0xFF, 0x24, 0x29, 0x2F), Brushes.White, "Consolas"), "GitHub", "Waiting for you on github.com", Signal, "Issues and pull requests assigned to you. AIZEN only reads them.", Btn("Cancel", async () => { await Call("github.cancel", new { id }); }), wait, true);
                if (i >= 0) { _page.Children.RemoveAt(i); _page.Children.Insert(i, now); }
                try { var who = await Call("github.wait", new { id }); Say?.Invoke($"Signed in to GitHub{(who.Str("login") is { Length: > 0 } l ? " as " + l : "")}."); } finally { await Go("Connections"); }
            }
            card = Card(hLogo, "GitHub", null, Mist, "Issues and pull requests assigned to you. Your password stays with GitHub.", Btn("Sign in with GitHub", Begin, "dark"), hb); Put(card);
        }
        else Put(Card(hLogo, "GitHub", "Not set up in this copy", Faint, "This copy of AIZEN has no GitHub sign-in of its own. Paste a token under Advanced, below.", null, hb));

        var pb = new StackPanel { Visibility = Visibility.Collapsed, Margin = new(56, 10, 0, 0) }; var code_ = new StackPanel();
        pb.Children.Add(Text("Your phone page runs on your own free Cloudflare account, which only ever holds encrypted text.", 14.5, Mist)); pb.Children.Add(Do("Open the steps", () => { Guide("INTEGRATIONS.md"); return Task.CompletedTask; }).Gap(t: 4));
        pb.Children.Add(Row("Address of your node", "Enter it to make new keys and a pairing code. A phone paired earlier stops working.", Field("Address of your node", V("phone.url", ""), async u => { if (u.Length == 0) { await Call("phone.unpair"); await Go("Connections"); return; } var r = await Call("phone.pair", new { url = u }); ShowPairing(code_, r); }, 300))); pb.Children.Add(code_);
        var (pw, pink) = st.TryGetValue("phone", out var ph) ? Word(ph.State) : ("Not connected", Faint); var phoneIn = ph.State is "connected" or "waiting";
        Put(Card(Logo("▯", A(0x22, 0xFF, 0xFF, 0xFF), Brushes.White, "Segoe UI"), "Phone", pw, pink, "Talk to AIZEN from your phone, through your own free Cloudflare node.", Btn(phoneIn ? "Pair again" : "Set up phone", () => { pb.Visibility = pb.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; return Task.CompletedTask; }, phoneIn ? "plain" : "go"), pb));

        var adv = new StackPanel { Visibility = Visibility.Collapsed }; Put(Do("Advanced: use my own Google client or GitHub token ›", () => { adv.Visibility = adv.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible; return Task.CompletedTask; }, Signal, 15).Gap(t: 2, b: 6), adv);
        adv.Children.Add(Text("Your own Google client replaces the one AIZEN ships, for every Google service. Values are encrypted for your Windows account and never shown again.", 14.5, Mist).Gap(t: 4)); adv.Children.Add(Do("Open the guide", () => { Guide("INTEGRATIONS.md"); return Task.CompletedTask; }).Gap(t: 4));
        foreach (var x in new[] { Row("Google client ID", "Press Enter to save. Then press Sign in with Google.", Secret("google.client", () => Go("Connections"))), Row("Google client secret", null, Secret("google.secret")), Row("GitHub token", "Instead of signing in: a fine-grained token with read-only access.", Secret("github", () => Go("Connections"))) }) adv.Children.Add(x);
    }

    // ---- keeping AIZEN up to date ----
    async Task Update(StackPanel at)
    {
        at.Children.Clear(); at.Children.Add(Card(Logo("↻", A(0x22, 0xFF, 0xFF, 0xFF), Ice, "Segoe UI Symbol"), "Looking for a newer AIZEN", null, Mist, $"You have {Releases.Current}. Asking github.com/{Releases.Repo}.", null, new StackPanel()));
        Releases.Release? r; try { r = await Releases.Latest(); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException) { at.Children.Clear(); at.Children.Add(Card(Logo("↻", A(0x22, 0xFF, 0xFF, 0xFF), Ice, "Segoe UI Symbol"), "Couldn't reach GitHub", null, Amber, "Check the internet connection, then try again.", Btn("Try again", () => Update(at)), new StackPanel())); return; }
        at.Children.Clear();
        if (r == null || !Releases.Newer(r)) { at.Children.Add(Card(Logo("✓", A(0x22, 0xFF, 0xFF, 0xFF), Good, "Segoe UI Symbol"), $"AIZEN {Releases.Current} is up to date", null, Mist, r == null ? "There is no public release yet." : $"The newest on GitHub is {r.Version}.", Btn("Check again", () => Update(at)), new StackPanel())); return; }
        var news = r.Notes.Split('\n').Select(l => l.Trim().TrimStart('-', '*', ' ')).Where(l => l.Length > 0 && !l.StartsWith('#')).Take(3).Select(l => l.Length > 110 ? l[..107] + "…" : l).ToList();
        var below = new StackPanel { Margin = new(56, 10, 0, 0) }; if (news.Count > 0) below.Children.Add(Text("What's new: " + string.Join("  ·  ", news), 14.5, Ice)); below.Children.Add(Link("See the full list on GitHub ›", r.Page).Gap(t: 4));
        at.Children.Add(Card(Logo("↑", Lit, Brushes.White, "Segoe UI Symbol"), $"AIZEN {r.Version} is out", $"you have {Releases.Current}", Mist, $"From github.com/{Releases.Repo}, released {r.At.LocalDateTime:d MMMM}. Your memory, keys, settings and eye wallpaper are kept.", Btn("Update now", () => Install(at, r), "go"), below, true));
    }

    async Task Install(StackPanel at, Releases.Release r)
    {
        using var stop = new CancellationTokenSource(); var bar = new Border { Height = 8, CornerRadius = new(4), Background = new LinearGradientBrush(Color.FromRgb(0x2C, 0x8D, 0xFF), Color.FromRgb(0x8F, 0xE0, 0xFF), 0), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
        var track = new Border { Height = 8, CornerRadius = new(4), Background = A(0x1A, 0xFF, 0xFF, 0xFF), Child = bar, Margin = new(0, 12, 0, 6) }; var size = Text("", 13, Faint); var steps = new StackPanel { Margin = new(0, 10, 0, 0) };
        string[] words = ["Found the new version on GitHub", "Downloading the installer", "Checking it matches the release's fingerprint (SHA256)", "Installing; AIZEN closes and opens again by itself"];
        void Mark(int now) { steps.Children.Clear(); for (int i = 0; i < words.Length; i++) { var t = Text((i < now ? "✓   " : i == now ? "●   " : "○   ") + words[i], 14.5, i < now ? Good : i == now ? Ice : Faint); steps.Children.Add(t); } }
        var body = new StackPanel(); body.Children.Add(track); body.Children.Add(size); body.Children.Add(steps); var cancel = Btn("Cancel", () => { stop.Cancel(); return Task.CompletedTask; }); body.Children.Add(cancel.Gap(t: 12)); Mark(1);
        at.Children.Clear(); at.Children.Add(Card(Logo("↑", Lit, Brushes.White, "Segoe UI Symbol"), $"Updating to {r.Version}", null, Mist, "You can keep using AIZEN until it closes to install.", null, body, true));
        string file;
        try { file = await Releases.Fetch(r, new Progress<(long Done, long All)>(p => { var w = track.ActualWidth; bar.Width = p.All > 0 ? w * p.Done / p.All : 0; size.Text = $"{p.Done / 1_000_000} MB of {Math.Max(1, p.All / 1_000_000)} MB"; if (p.All > 0 && p.Done >= p.All) Mark(2); }), stop.Token); }
        catch (OperationCanceledException) { Say?.Invoke("Update cancelled. Nothing was installed."); await Update(at); return; }
        catch (Exception e) when (e is HttpRequestException or InvalidOperationException or IOException) { Say?.Invoke(e.Message); await Update(at); return; }
        Mark(3); cancel.Visibility = Visibility.Collapsed; Say?.Invoke("Installing. AIZEN will close and open again by itself.");
        Process.Start(new ProcessStartInfo(file, "/UPDATE") { UseShellExecute = true })?.Dispose(); await Task.Delay(1500); Application.Current.Shutdown();
    }
}
