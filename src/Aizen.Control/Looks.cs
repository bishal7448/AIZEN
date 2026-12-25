using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using static Aizen.Control.Kit;

namespace Aizen.Control;

/// <summary>How the window wears the look chosen for results: frosted glass over the desktop, and the navigation and rows of
/// Cinema Reel (numbered badges), Dot-Matrix Wall (numbered tiles) or Case File (folder tabs over one paper).</summary>
sealed partial class Window_
{
    [StructLayout(LayoutKind.Sequential)] struct Margins { public int L, R, T, B; }
    [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(nint h, ref Margins m);
    readonly List<(string Name, Border Box, TextBlock Word, Border? Badge, TextBlock? No)> _items = [];

    /// <summary>Windows 11's acrylic behind the whole window, so the desktop shows through frosted; on older Windows, the plain dark ground.</summary>
    void Frost()
    {
        var h = new WindowInteropHelper(this).Handle; int on = 1, acrylic = 3; DwmSetWindowAttribute(h, 20, ref on, 4);
        if (Environment.OSVersion.Version.Build >= 22621 && DwmSetWindowAttribute(h, 38, ref acrylic, 4) == 0)
        { var m = new Margins { L = -1, R = -1, T = -1, B = -1 }; DwmExtendFrameIntoClientArea(h, ref m); if (HwndSource.FromHwnd(h)?.CompositionTarget is { } t) t.BackgroundColor = Colors.Transparent; Background = A(0x8C, 0x0A, 0x0D, 0x12); }
        else { int ground = 0x110F0D; DwmSetWindowAttribute(h, 35, ref ground, 4); DwmSetWindowAttribute(h, 34, ref ground, 4); }
    }

    void Layout()
    {
        if (_scroll.Parent is Border old) old.Child = null; if (_say.Parent is Panel sp) sp.Children.Remove(_say); _items.Clear();
        var file = Look == "file"; var root = new Grid { Margin = file ? new(34, 22, 32, 16) : new(40, 30, 32, 18) };
        var sheet = new Border { Child = _scroll, Background = Sheet(file ? (byte)0x1C : (byte)0x18, file ? (byte)0x10 : (byte)0x08), BorderBrush = Rim, BorderThickness = new(1), Padding = new(30, 22, 18, 12), CornerRadius = file ? new(0, 16, 16, 16) : new(Look == "wall" ? 16 : 22) };
        if (file)
        {
            var tabs = new WrapPanel(); _nav = tabs; root.RowDefinitions.Add(new() { Height = GridLength.Auto }); root.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) }); root.RowDefinitions.Add(new() { Height = GridLength.Auto });
            root.Children.Add(tabs); Grid.SetRow(sheet, 1); root.Children.Add(sheet); Grid.SetRow(_say, 2); Grid.SetColumn(_say, 0);
        }
        else
        {
            var nav = new StackPanel(); _nav = nav; root.ColumnDefinitions.Add(new() { Width = new(200) }); root.ColumnDefinitions.Add(new() { Width = new(1, GridUnitType.Star) }); root.RowDefinitions.Add(new() { Height = new(1, GridUnitType.Star) }); root.RowDefinitions.Add(new() { Height = GridLength.Auto });
            root.Children.Add(new ScrollViewer { Content = nav, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false }); Grid.SetColumn(sheet, 1); root.Children.Add(sheet); Grid.SetRow(_say, 1); Grid.SetColumn(_say, 1);
        }
        _say.Margin = new(file ? 4 : 6, 10, 0, 0); root.Children.Add(_say);
        for (int i = 0; i < _pages.Length; i++) _nav.Children.Add(Item(_pages[i].Name, i + 1));
        Content = root; Mark();
    }

    Button Item(string name, int no)
    {
        Border box; TextBlock word; Border? badge = null; TextBlock? num = null;
        switch (Look)
        {
            case "file":
                word = Text(name.ToUpperInvariant(), 13, Mist); box = new Border { Child = word, CornerRadius = new(12, 12, 0, 0), Padding = new(15, 8, 15, 8), Margin = new(0, 0, 4, 0) }; break;
            case "wall":
                num = Text($"{no:00}", 11, Faint); word = Text(name.ToUpperInvariant(), 13.5, Mist); num.Width = 28; num.VerticalAlignment = VerticalAlignment.Center; word.VerticalAlignment = VerticalAlignment.Center; box = new Border { Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { num, word } }, CornerRadius = new(11), BorderThickness = new(1), Padding = new(13, 7, 12, 7), Margin = new(0, 0, 14, 6) }; break;
            default:
                num = Text($"{no:00}", 11.5, Mist); num.HorizontalAlignment = HorizontalAlignment.Center; num.VerticalAlignment = VerticalAlignment.Center; num.TextAlignment = TextAlignment.Center; num.LineHeight = double.NaN;
                badge = new Border { Width = 30, Height = 30, CornerRadius = new(15), Child = num, Margin = new(0, 0, 12, 0) }; word = Text(name, 17, Mist); word.VerticalAlignment = VerticalAlignment.Center;
                box = new Border { Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { badge, word } }, Padding = new(2, 4, 2, 4), Margin = new(0, 0, 0, 4) }; break;
        }
        var b = new Button { Content = box, Template = Plain, Cursor = System.Windows.Input.Cursors.Hand, Focusable = true }; AutomationProperties.SetName(b, name); b.Click += async (_, _) => { try { await Go(name); } catch (Exception e) { Say?.Invoke(e.Message); } };
        b.MouseEnter += (_, _) => { if (name != _at) word.Foreground = Ice; }; b.MouseLeave += (_, _) => Mark(); _items.Add((name, box, word, badge, num)); return b;
    }

    static readonly Brush Lit = new LinearGradientBrush(Color.FromRgb(0x59, 0xB8, 0xFF), Color.FromRgb(0x1E, 0x7F, 0xFF), 45);
    /// <summary>Lights the page that is open.</summary>
    void Mark()
    {
        foreach (var (name, box, word, badge, num) in _items)
        {
            bool on = name == _at; word.Foreground = on ? Ice : Mist;
            switch (Look)
            {
                case "file": box.Background = on ? Sheet(0x1C, 0x1C) : A(0x10, 0xFF, 0xFF, 0xFF); break;
                case "wall": box.Background = on ? A(0x24, 0x80, 0xDB, 0xED) : A(0x0E, 0xFF, 0xFF, 0xFF); box.BorderBrush = on ? A(0xC0, 0x80, 0xDB, 0xED) : A(0x22, 0xFF, 0xFF, 0xFF); box.Effect = on ? new DropShadowEffect { Color = Color.FromRgb(0x4F, 0xC3, 0xFF), BlurRadius = 18, ShadowDepth = 0, Opacity = .5 } : null; if (num != null) num.Foreground = on ? Signal : Faint; break;
                default: if (badge != null) { badge.Background = on ? Lit : A(0x16, 0xFF, 0xFF, 0xFF); badge.Effect = on ? new DropShadowEffect { Color = Color.FromRgb(0x1E, 0x8F, 0xFF), BlurRadius = 16, ShadowDepth = 0, Opacity = .7 } : null; } if (num != null) num.Foreground = on ? Ice : Mist; break;
            }
        }
    }

    Task Looks()
    {
        Put(Text("How AIZEN draws itself. The cockpit, every window and this one wear the look you choose for results, and change the moment you pick another.", 15, Mist).Gap(b: 12));
        Put(Row("How results are shown", "Cinema Reel puts each chapter on a picture card. Dot-Matrix Wall sets every fact on a wall of tiles in light dots. Case File opens a dossier with photographs and index cards.", Pick("Result screen", [("reel", "Cinema Reel"), ("wall", "Dot-Matrix Wall"), ("file", "Case File")], V("ui.results", "reel"), async v => { await Keep("ui.results")(v); await Go(_at); })),
            Row("The eye when I think deeply", "Both show EREN, in violet. EREN says “EREN mode” when it switches on; Original says “Deep focus”.", Pick("The eye when I think deeply", [("eren", "EREN"), ("original", "Original")], V("eye", "eren"), Keep("eye"))),
            Row("Less motion", "Replaces movement with fades. Windows' own setting is followed too.", Switch("Less motion", On("motion.reduced"), Keep("motion.reduced"))));
        Put(Row("Eye wallpaper", "AIZEN's picture on the desktop, with AIZEN and EREN in its eyes. Neon lines, Hologram and Night glow redraw it in light, here on this PC; Off puts back the wallpaper you had before.",
            Pick("Eye wallpaper", Wallpaper.Looks, V("wallpaper.look", "original"), async v =>
            {
                if (v is "neon" or "hologram" or "night") Say?.Invoke("Redrawing the wallpaper in light…");
                string said; try { said = await Wallpaper.Apply(v); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or InvalidOperationException) { Say?.Invoke("That didn't work: " + e.Message); return; }
                await Keep("wallpaper.look")(v); Say?.Invoke(said);
            })));
        Put(Text("The glass of the side panels, frosted or dark, is chosen in the cockpit's panel chooser.", 14.5, Faint).Gap(t: 8));
        return Task.CompletedTask;
    }
}
