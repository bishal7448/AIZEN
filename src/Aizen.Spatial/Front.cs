using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Aizen.Shell;
using Aizen.Shell.Interop;
using Aizen.Shell.Render;

namespace Aizen.Spatial;

/// <summary>What the owner is looking at: the desktop, an app, or an app filling the whole screen.</summary>
public enum Seen { Desktop, App, Full }

/// <summary>
/// Keeps AIZEN out of the owner's way. The cockpit, with the two eyes on the picture, is only ever drawn over the desktop itself:
/// as soon as any app comes forward it fades away and only the small eye stays in the corner; over a full-screen app nothing is drawn.
/// Back on the desktop it returns if it is wanted: during a conversation, or after the owner opened it.
/// </summary>
public sealed partial class App
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(nint h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] static extern nint GetAncestor(nint h, uint flags);
    [DllImport("user32.dll")] static extern int GetWindowTextLengthW(nint h);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, nint l); delegate bool EnumProc(nint h, nint l);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint h, int a, out int v, int n);
    [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(nint h, out uint key, out byte alpha, out uint flags);

    // ---- read away from the drawing thread ----
    static readonly HashSet<string> Desk = ["Progman", "WorkerW"];
    // The taskbar, Start, search, Alt+Tab, menus and pop-ups: passing through them changes nothing.
    static readonly HashSet<string> Passing = ["Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "MultitaskingViewFrame", "ForegroundStaging", "TaskListThumbnailWnd",
        "NotifyIconOverflowWindow", "TopLevelWindowForOverflowXamlIsland", "Xaml_WindowedPopupClass", "#32768", "tooltips_class32", "SysShadow", "DropDown", "Shell_InputSwitchTopLevelWindow", "LauncherTipWnd"];
    static string ClassOf(nint h) { var s = new StringBuilder(128); GetClassNameW(h, s, s.Capacity); return s.ToString(); }
    static bool Cloaked(nint h) => DwmGetWindowAttribute(h, 14, out var c, 4) == 0 && c != 0;

    /// <summary>Null when nothing should change: the foreground is AIZEN's own, a shell surface, or the moment is in between.</summary>
    Seen? Look()
    {
        var f = Native.GetForegroundWindow(); if (f == 0) return null; f = GetAncestor(f, 2) is var root and not 0 ? root : f;
        Native.GetWindowThreadProcessId(f, out var pid); if (pid == Environment.ProcessId) return null;
        var cls = ClassOf(f);
        if (Desk.Contains(cls)) return Seen.Desktop;
        if (Passing.Contains(cls)) return AnyOpen() ? null : Seen.Desktop; // everything minimised leaves the taskbar in front
        _who = $"{Owner(pid)}, {cls}";
        // A window no one can see or use (no title, tiny, off screen, see-through or click-through) is not an app in front: some programs take the focus with one when the desktop is shown.
        if (!Real(f)) return AnyOpen() ? null : Seen.Desktop;
        return Covers(f) ? Seen.Full : Seen.App;
    }
    volatile string _who = "";
    static string Owner(uint pid) { try { using var p = System.Diagnostics.Process.GetProcessById((int)pid); return p.ProcessName; } catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return "?"; } }
    /// <summary>A window a person can see and use: shown, not minimised or hidden away, with a title, a real size on screen, and not a see-through overlay.</summary>
    static bool Real(nint h)
    {
        if (!IsWindowVisible(h) || IsIconic(h) || Cloaked(h) || GetWindowTextLengthW(h) == 0) return false;
        var ex = Native.GetWindowLongPtr(h, Native.GWL_EXSTYLE); if ((ex & Native.WS_EX_TOOLWINDOW) != 0 || (ex & Native.WS_EX_TRANSPARENT) != 0) return false;
        if ((ex & Native.WS_EX_LAYERED) != 0 && GetLayeredWindowAttributes(h, out _, out var alpha, out var flags) && (flags & 2) != 0 && alpha < 16) return false;
        if (!Native.GetWindowRect(h, out var r) || r.Right - r.Left < 120 || r.Bottom - r.Top < 80) return false;
        var m = Native.MonitorFromWindow(h, 0); var i = new Native.MONITORINFO { Size = Marshal.SizeOf<Native.MONITORINFO>() };
        return m != 0 && Native.GetMonitorInfo(m, ref i) && Math.Min(r.Right, i.Monitor.Right) - Math.Max(r.Left, i.Monitor.Left) >= 60 && Math.Min(r.Bottom, i.Monitor.Bottom) - Math.Max(r.Top, i.Monitor.Top) >= 40;
    }
    /// <summary>A window filling its whole screen, taskbar included: a game, a video, a slideshow.</summary>
    static bool Covers(nint h)
    {
        if (!Native.GetWindowRect(h, out var r)) return false; var m = Native.MonitorFromWindow(h, 2); var i = new Native.MONITORINFO { Size = Marshal.SizeOf<Native.MONITORINFO>() };
        return Native.GetMonitorInfo(m, ref i) && r.Left <= i.Monitor.Left && r.Top <= i.Monitor.Top && r.Right >= i.Monitor.Right && r.Bottom >= i.Monitor.Bottom;
    }
    /// <summary>Whether any app window is open on screen, not minimised and not hidden away.</summary>
    static bool AnyOpen()
    {
        var any = false; var me = (uint)Environment.ProcessId;
        EnumWindows((h, _) =>
        {
            if (!Real(h)) return true;
            Native.GetWindowThreadProcessId(h, out var pid); if (pid == me) return true; var c = ClassOf(h); if (Desk.Contains(c) || Passing.Contains(c)) return true;
            any = true; return false;
        }, 0);
        return any;
    }
    async Task Watch()
    {
        Seen last = Seen.Desktop; var first = true;
        while (!_stop)
        {
            await Task.Delay(150);
            try { var seen = Look() ?? (first ? AnyOpen() ? Seen.App : Seen.Desktop : (Seen?)null); /* at the start, an open app counts as being in front */ if (seen is { } s && (s != last || first)) { last = s; first = false; Draw(() => Saw(s)); } }
            catch (Exception e) { Log.Error("front", e); await Task.Delay(2000); }
        }
    }

    // ---- the drawing thread ----
    Seen _seen = Seen.Desktop; bool _want, _auto, _aside; double _hudOffAt;
    /// <summary>An app is in front, so AIZEN keeps to its corner.</summary>
    bool Behind => _seen != Seen.Desktop;
    bool Covered => _seen == Seen.Full;
    /// <summary>Something is being shown, so the eye keeps to its corner and its words stand beside it.</summary>
    bool Showing => !_hud && _panels.Any(p => p.Leaving < 0 && !Fixed(p.Id));
    /// <summary>Over an app the eyes of the picture are never drawn. What was asked for while the app was in front shows over it; what was
    /// already showing on the desktop waits there when you switch to an app. A question that needs a yes always shows.</summary>
    bool Drawn(Panel p) => !Behind || _hud || p is Approval || p.Over;
    /// <summary>The desktop itself is in view, so AIZEN and EREN run on the eyes of the picture. Under an app they are not drawn: the app covers the wallpaper.</summary>
    bool OnDesk => !_hud && _seen == Seen.Desktop && !_hidden && _exitAt == 0; bool _paperTried;

    void Saw(Seen s)
    {
        if (s == _seen) return; var was = _seen; _seen = s; Log.Info(s == Seen.Desktop ? "in front: Desktop" : $"in front: {s} ({_who})");
        if (s != Seen.Desktop && _hud) Hud(false); if (s == Seen.Desktop) _paper = Wall(); if (was == Seen.Desktop && s != Seen.Desktop) foreach (var p in _panels) p.Over = false; Fit(); Home(); Corner(); foreach (var p in _panels) if (p.Leaving < 0) Touch(p);
        if (was == Seen.Full && s != Seen.Full) _wake.Set();
    }
    /// <summary>The cockpit shows when it is wanted and the desktop is in view, and at no other time.</summary>
    void Fit() { var show = _want && !_aside && _seen == Seen.Desktop && !_hidden && _exitAt == 0; if (show != _hud) Hud(show); }
    /// <summary>The owner opened or closed the cockpit themselves.</summary>
    void Want(bool on) { _want = on; _auto = false; _hudOffAt = 0; if (on) { _aside = false; if (Behind) { Hud(true); return; } } Fit(); if (!on && _hud) Hud(false); }

    /// <summary>A conversation started, changed state, or ended. It brings the cockpit for its length, unless the owner sent it to the background.</summary>
    void Talking(bool on)
    {
        // the cockpit no longer comes with a conversation: AIZEN talks from the eyes on the picture and the small eye
        if (on) { _hudOffAt = 0; return; }
        // a few seconds after the last word, so the answer can still be read
        if (_auto) _hudOffAt = _now + 4; else if (_aside) { _aside = false; Home(); }
    }
    void StepFront()
    {
        if (_hudOffAt > 0 && _now > _hudOffAt) { _hudOffAt = 0; if (_auto && _eye.State == State.Ambient) { _want = _auto = _aside = false; Fit(); } }
    }

    // ---- a click on the small eye opens the cockpit ----
    OverlayWindow? _dot; bool _dotShown;
    void Corner()
    {
        if (_unseen) return; var show = !_hud && !Covered && !_hidden && !_typing; var (x, y, r) = Rest; int s = (int)(r * 2.6f), px = (int)(x - s / 2f), py = (int)(y - s / 2f);
        if (show == _dotShown && _dot != null) return; _dotShown = show;
        Ui(() =>
        {
            if (_dot == null)
            {
                _dot = new OverlayWindow(_gpu, "AIZEN eye", px, py, s, s, false); var c = _gpu.Compositor; var f = c.CreateSpriteVisual(); f.RelativeSizeAdjustment = System.Numerics.Vector2.One; f.Brush = c.CreateColorBrush(Windows.UI.Color.FromArgb(2, 255, 255, 255)); _dot.Root.Children.InsertAtTop(f);
                _dot.OnMessage = (m, _, _) => { if (m == Native.WM_SETCURSOR) { Native.SetCursor(Native.LoadCursor(0, 32649)); return 1; } if (m == Native.WM_LBUTTONUP) { Draw(() => { if (!_hud) Want(true); }); return 0; } return null; };
                _dot.Show();
            }
            if (show) _dot.Move(px, py, s, s); else _dot.Move(-400, -400, s, s);
        });
    }
}
