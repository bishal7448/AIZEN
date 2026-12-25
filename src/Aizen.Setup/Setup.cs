// The installer and the uninstaller. One file, compiled with the C# compiler that is part of Windows (C# 5, .NET Framework 4.8),
// so it runs on any Windows 10 or 11 PC without anything else. The installer carries the program as a zip inside itself.
// It needs no administrator rights: everything goes to the user's own account, and it removes only files it wrote itself.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("AIZEN Setup")]
[assembly: AssemblyProduct("AIZEN")]
[assembly: AssemblyVersion("2.0.2.0")]
[assembly: AssemblyFileVersion("2.0.2.0")]

static class Setup
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AIZEN"; const string List = "installed.txt";
    public static string Version { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }
    public static string Home { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AizenAssistant"); } }
    static string Menu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "AIZEN.lnk"); } }
    static string Desk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "AIZEN.lnk"); } }
    static string Boot { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "AIZEN.lnk"); } }

    [DllImport("ntdll.dll")] static extern int RtlGetVersion(ref OS v);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct OS { public int Size, Major, Minor, Build, Platform; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Pack; }
    static int Build() { var v = new OS(); v.Size = Marshal.SizeOf(v); return RtlGetVersion(ref v) == 0 ? v.Build : 0; }
    static Stream Payload() { return Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"); }
    /// <summary>A personal build carries the owner's eye picture in "wallpaper"; the public one does not.</summary>
    public static bool HasPaper() { using (var s = Payload()) { if (s == null) return false; using (var z = new ZipArchive(s)) return z.Entries.Any(e => e.FullName.Replace('\\', '/') == "wallpaper/wallpaper.json"); } }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(int a, int n, string s, int f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SystemParametersInfoW")] static extern bool DesktopPicture(int a, int n, StringBuilder s, int f);
    /// <summary>Keeps a copy of the wallpaper the owner had, as wallpaper\before.*, the first time AIZEN's picture replaces it, so Settings, Looks, Off can put it back.</summary>
    static string Before(string dir)
    {
        var folder = Path.Combine(dir, "wallpaper"); if (!Directory.Exists(folder) || Directory.GetFiles(folder, "before.*").Length > 0) return null;
        var b = new StringBuilder(520); if (!DesktopPicture(0x73, 520, b, 0)) return null; var now = b.ToString();
        if (now.Length == 0 || !File.Exists(now) || Path.GetFullPath(now).StartsWith(Path.GetFullPath(folder), StringComparison.OrdinalIgnoreCase)) return null;
        var ext = Path.GetExtension(now); if (ext.Length == 0 || ext.Length > 5) ext = ".jpg";
        try { File.Copy(now, Path.Combine(folder, "before" + ext), true); return "wallpaper\\before" + ext; } catch (IOException) { return null; } catch (UnauthorizedAccessException) { return null; }
    }
    /// <summary>
    /// A public installer carries where the eyes are (wallpaper.json) but not the picture, which is not the project's to publish. It downloads the picture
    /// from the link in wallpaper.json ("download") and keeps it only if its SHA-256 matches the one written there ("sha256"), so a changed file is never used.
    /// A copy already here with that fingerprint, under any name, is used instead of downloading. Returns the picture's place in the list of installed files,
    /// and whether it is new to this PC; null when there is none (no link, no internet, or a file that doesn't match). AIZEN works without it.
    /// </summary>
    static string Fetch(string dir, out bool fresh)
    {
        fresh = false; var folder = Path.Combine(dir, "wallpaper"); var json = Path.Combine(folder, "wallpaper.json"); if (!File.Exists(json)) return null; var text = File.ReadAllText(json);
        var name = Field(text, "image"); var want = (Field(text, "sha256") ?? "").ToLowerInvariant(); var url = Field(text, "download");
        if (name == null || want.Length != 64 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return null; var pic = Path.Combine(folder, name); var entry = "wallpaper\\" + name;
        if (File.Exists(pic) && Hash(pic) == want) return entry;
        foreach (var f in Directory.GetFiles(folder)) if (!f.Equals(pic, StringComparison.OrdinalIgnoreCase) && new FileInfo(f).Length < 100000000 && Hash(f) == want) { File.Copy(f, pic, true); fresh = true; return entry; }
        if (url == null || !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return null; var part = pic + ".part";
        try
        {
            System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12;
            using (var w = new System.Net.WebClient()) { w.Headers[System.Net.HttpRequestHeader.UserAgent] = "AIZEN-Setup"; w.DownloadFile(Direct(url), part); }
            if (Hash(part) != want) { File.Delete(part); return null; }
            if (File.Exists(pic)) File.Delete(pic); File.Move(part, pic); fresh = true; return entry;
        }
        catch (Exception) { try { File.Delete(part); } catch (IOException) { } return null; }
    }
    /// <summary>A Google Drive sharing link, made into the address that gives the file itself. Other addresses are used as they are.</summary>
    public static string Direct(string url)
    {
        var m = System.Text.RegularExpressions.Regex.Match(url, @"drive\.google\.com/(?:file/d/|open\?id=|uc\?(?:[^#]*&)?id=)([\w-]{10,})");
        return m.Success ? "https://drive.usercontent.google.com/download?id=" + m.Groups[1].Value + "&export=download&confirm=t" : url;
    }
    static string Field(string json, string key) { var m = System.Text.RegularExpressions.Regex.Match(json, "\"" + key + "\"\\s*:\\s*\"([^\"]*)\""); return m.Success ? m.Groups[1].Value : null; }
    static string Hash(string file) { using (var h = System.Security.Cryptography.SHA256.Create()) using (var f = File.OpenRead(file)) return BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant(); }
    /// <summary>Puts the picture on the desktop, filling the screen, as the eyes expect.</summary>
    static void Paper(string dir)
    {
        var json = Path.Combine(dir, "wallpaper", "wallpaper.json"); if (!File.Exists(json)) return; var m = System.Text.RegularExpressions.Regex.Match(File.ReadAllText(json), "\"image\"\\s*:\\s*\"([^\"]+)\""); if (!m.Success) return;
        var pic = Path.Combine(dir, "wallpaper", m.Groups[1].Value); if (!File.Exists(pic)) return;
        using (var k = Registry.CurrentUser.CreateSubKey(@"Control Panel\Desktop")) { k.SetValue("WallpaperStyle", "10"); k.SetValue("TileWallpaper", "0"); }
        SystemParametersInfo(0x14, 0, pic, 3);
    }

    // AIZEN-Setup.exe                        the normal window
    // AIZEN-Setup.exe /S [/D=folder] [/N]    without a window; /N leaves shortcuts and Windows' list of apps alone
    // AIZEN-Setup.exe /UPDATE                 what Settings' Update runs: over the installed copy, keeping its shortcuts as they are, then opens AIZEN
    // Uninstall.exe [/S] [/ALL]               /ALL also deletes the memory, keys and downloaded models
    [STAThread] static int Main(string[] a)
    {
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        var silent = a.Contains("/S"); var plain = a.Contains("/N"); var at = a.Where(x => x.StartsWith("/D=")).Select(x => x.Substring(3)).FirstOrDefault(); bool remove; using (var p = Payload()) remove = p == null;
        try
        {
            if (remove)
            {
                var here = a.Where(x => x.StartsWith("/FROM=")).Select(x => x.Substring(6)).FirstOrDefault();
                // A program can't delete itself while it runs, so a copy in the temporary folder does the work.
                if (here == null)
                {
                    here = Path.GetDirectoryName(Application.ExecutablePath); if (!File.Exists(Path.Combine(here, List))) throw new InvalidOperationException("This isn't an installed copy of AIZEN.");
                    var copy = Path.Combine(Path.GetTempPath(), "AIZEN-Uninstall-" + Guid.NewGuid().ToString("n").Substring(0, 8) + ".exe"); File.Copy(Application.ExecutablePath, copy);
                    Process.Start(new ProcessStartInfo(copy, "\"/FROM=" + here + "\" " + string.Join(" ", a)) { UseShellExecute = false, WorkingDirectory = Path.GetTempPath() }); return 0; // and this one ends at once, or its own file could not go
                }
                if (silent) { Remove(here, a.Contains("/ALL"), plain); return 0; } Application.Run(new Window(true, here)); return 0;
            }
            if (!Environment.Is64BitOperatingSystem || Build() < 19041) throw new InvalidOperationException("AIZEN needs 64-bit Windows 11, or Windows 10 version 2004 or newer.");
            if (a.Contains("/UPDATE"))
            {
                var dir = at ?? Default(); Install(dir, true, File.Exists(Desk), File.Exists(Boot), false, delegate { });
                Process.Start(new ProcessStartInfo(Path.Combine(dir, "app", "AizenSpatial.exe")) { UseShellExecute = false, WorkingDirectory = Path.Combine(dir, "app") }); return 0;
            }
            if (silent) { Install(at ?? Default(), !plain, !plain, false, !plain, delegate { }); return 0; } Application.Run(new Window(false, at ?? Default())); return 0;
        }
        catch (Exception e) { if (silent) { Console.Error.WriteLine(e.Message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "AIZEN-setup-error.txt"), e.ToString()); } else MessageBox.Show(e.Message, "AIZEN", MessageBoxButtons.OK, MessageBoxIcon.Warning); return 1; }
    }

    public static string Default()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(Key)) { var was = k == null ? null : k.GetValue("InstallLocation") as string; if (!string.IsNullOrEmpty(was) && File.Exists(Path.Combine(was, List))) return was; }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "AIZEN");
    }
    /// <summary>Never mixes itself into a folder that already holds someone else's files.</summary>
    public static string Proper(string dir)
    {
        dir = Path.GetFullPath(dir.Trim()); if (File.Exists(Path.Combine(dir, List)) || !Directory.Exists(dir) || !Directory.EnumerateFileSystemEntries(dir).Any()) return dir;
        var own = Path.Combine(dir, "AIZEN"); if (File.Exists(Path.Combine(own, List)) || !Directory.Exists(own) || !Directory.EnumerateFileSystemEntries(own).Any()) return own; throw new InvalidOperationException("That folder already has other files in it. Choose an empty one.");
    }

    /// <summary>Asks a running copy to close, and only then ends what is left of it. Only programs from this very folder are touched.</summary>
    static void Quit(string dir)
    {
        var cli = Path.Combine(dir, "app", "aizen-cli.exe"); Func<List<Process>> mine = () => Process.GetProcesses().Where(p => { try { return p.MainModule.FileName.StartsWith(dir.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase) && p.Id != Process.GetCurrentProcess().Id; } catch { return false; } }).ToList();
        if (mine().Count == 0) return; if (File.Exists(cli)) try { using (var q = Process.Start(new ProcessStartInfo(cli, "quit") { UseShellExecute = false, CreateNoWindow = true })) q.WaitForExit(6000); } catch (System.ComponentModel.Win32Exception) { }
        for (int i = 0; i < 25 && mine().Count > 0; i++) Thread.Sleep(200); foreach (var p in mine()) try { p.Kill(); p.WaitForExit(4000); } catch (Exception e) { if (!(e is InvalidOperationException || e is System.ComponentModel.Win32Exception)) throw; }
    }

    public static void Install(string dir, bool menu, bool desktop, bool startup, bool paper, Action<int> step)
    {
        dir = Proper(dir); var need = 0L; using (var s = Payload()) using (var z = new ZipArchive(s)) need = z.Entries.Sum(e => e.Length);
        var drive = new DriveInfo(Path.GetPathRoot(dir)); if (drive.AvailableFreeSpace < need + 200000000) throw new InvalidOperationException("There isn't enough room on " + drive.Name + " AIZEN needs about " + (need / 1000000 + 200) + " MB.");
        var list = Path.Combine(dir, List); var before = File.Exists(list) ? File.ReadAllLines(list) : new string[0]; if (before.Length > 0) Quit(dir); Directory.CreateDirectory(dir); var root = dir.TrimEnd('\\') + "\\"; var now = new List<string>(); var done = 0L;
        // Written before the files, so that even an interrupted installation can be removed completely.
        using (var s = Payload()) using (var z = new ZipArchive(s))
        {
            foreach (var e in z.Entries) if (e.Name.Length > 0) now.Add(e.FullName.Replace('/', '\\'));
            // A public build carries no eye picture. One already here, from a personal build, stays, and is still removed on uninstall.
            if (!now.Any(x => x.StartsWith("wallpaper\\", StringComparison.OrdinalIgnoreCase))) now.AddRange(before.Where(x => x.StartsWith("wallpaper\\", StringComparison.OrdinalIgnoreCase) && File.Exists(Path.Combine(dir, x))));
            File.WriteAllLines(list, before.Union(now).ToArray());
            foreach (var e in z.Entries)
            {
                if (e.Name.Length == 0) continue; var to = Path.GetFullPath(Path.Combine(dir, e.FullName.Replace('/', '\\'))); if (!to.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("The installer is damaged. Download it again.");
                Directory.CreateDirectory(Path.GetDirectoryName(to)); e.ExtractToFile(to, true); done += e.Length; step((int)(done * 100 / need));
            }
        }
        // The picture arrives last, so a slow connection doesn't hold up the program. The first time it arrives it becomes the desktop picture, updates included.
        bool fresh; var got = Fetch(dir, out fresh); if (got != null && !now.Contains(got, StringComparer.OrdinalIgnoreCase)) now.Add(got);
        // The owner's earlier wallpaper, saved once, stays through updates; it is saved now if AIZEN's picture is about to replace it.
        now.AddRange(before.Where(x => x.StartsWith("wallpaper\\before.", StringComparison.OrdinalIgnoreCase) && File.Exists(Path.Combine(dir, x)) && !now.Contains(x, StringComparer.OrdinalIgnoreCase)).ToList());
        if (menu && (paper || fresh)) { var was = Before(dir); if (was != null && !now.Contains(was, StringComparer.OrdinalIgnoreCase)) now.Add(was); }
        foreach (var old in before.Except(now, StringComparer.OrdinalIgnoreCase)) Delete(root, old); File.WriteAllLines(list, now.ToArray()); var exe = Path.Combine(dir, "app", "AizenSpatial.exe"); if (menu && (paper || fresh)) Paper(dir);   // /N touches nothing outside the folder, the desktop picture included
        if (!menu) return; Link(Menu, exe, ""); if (desktop) Link(Desk, exe, ""); if (startup) Link(Boot, exe, "--quiet-start --rest"); Fresh(exe);
        using (var k = Registry.CurrentUser.CreateSubKey(Key))
        {
            var un = Path.Combine(dir, "Uninstall.exe"); k.SetValue("DisplayName", "AIZEN"); k.SetValue("DisplayVersion", Version); k.SetValue("DisplayIcon", exe); k.SetValue("InstallLocation", dir); k.SetValue("UninstallString", "\"" + un + "\""); k.SetValue("QuietUninstallString", "\"" + un + "\" /S"); k.SetValue("EstimatedSize", (int)(need / 1024), RegistryValueKind.DWord); k.SetValue("NoModify", 1, RegistryValueKind.DWord); k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
    }

    static void Link(string at, string exe, string args)
    {
        var t = Type.GetTypeFromProgID("WScript.Shell"); var shell = Activator.CreateInstance(t); var l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { at }); Action<string, string> set = (n, v) => l.GetType().InvokeMember(n, BindingFlags.SetProperty, null, l, new object[] { v });
        set("TargetPath", exe); set("Arguments", args); set("WorkingDirectory", Path.GetDirectoryName(exe)); set("Description", "AIZEN"); var ico = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(exe)), "assets", "aizen.ico"); set("IconLocation", (File.Exists(ico) ? ico : exe) + ",0");   // the logo file itself: Windows had kept the old logo for the program l.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, l, null);
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern void SHChangeNotify(int e, int f, string a, IntPtr b);
    [DllImport("shell32.dll")] static extern void SHChangeNotify(int e, int f, IntPtr a, IntPtr b);
    /// <summary>
    /// Windows keeps its own copy of every program's icon and doesn't notice when an update brings a new one, so the shortcuts went on
    /// showing the old logo. It is told the program and its shortcuts changed, and its icon store is refreshed.
    /// </summary>
    static void Fresh(string exe)
    {
        foreach (var f in new[] { exe, Menu, Desk }) if (File.Exists(f)) SHChangeNotify(0x2000, 0x0005, f, IntPtr.Zero);   // this item changed
        SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);   // icons changed
        try { var ie = Path.Combine(Environment.SystemDirectory, "ie4uinit.exe"); if (File.Exists(ie)) using (var p = Process.Start(new ProcessStartInfo(ie, "-show") { UseShellExecute = false, CreateNoWindow = true })) p.WaitForExit(10000); }
        catch (System.ComponentModel.Win32Exception) { }
    }
    /// <summary>A shortcut is ours only if it leads into this folder.</summary>
    static void Unlink(string at, string dir)
    {
        if (!File.Exists(at)) return; var t = Type.GetTypeFromProgID("WScript.Shell"); var shell = Activator.CreateInstance(t); var l = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { at }); var to = l.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, l, null) as string ?? "";
        if (to.StartsWith(dir.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase)) File.Delete(at);
    }

    static void Delete(string root, string f)
    {
        var p = Path.GetFullPath(Path.Combine(root, f)); if (!p.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return; for (int i = 0; File.Exists(p); i++) try { File.SetAttributes(p, FileAttributes.Normal); File.Delete(p); } catch (Exception e) { if (i > 15 || !(e is IOException || e is UnauthorizedAccessException)) throw; Thread.Sleep(200); }
        for (var d = Path.GetDirectoryName(p); d.Length >= root.Length && Directory.Exists(d) && !Directory.EnumerateFileSystemEntries(d).Any(); d = Path.GetDirectoryName(d)) Directory.Delete(d);
    }

    public static void Remove(string dir, bool all, bool plain)
    {
        var list = Path.Combine(dir, List); if (!File.Exists(list)) throw new InvalidOperationException("This isn't an installed copy of AIZEN."); var root = Path.GetFullPath(dir).TrimEnd('\\') + "\\"; Quit(dir);
        foreach (var f in File.ReadAllLines(list).Where(x => x.Length > 0)) Delete(root, f); foreach (var log in new[] { "app\\spatial.log", "app\\shell.log" }) Delete(root, log); Delete(root, List); if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        if (!plain) { Unlink(Menu, dir); Unlink(Desk, dir); Unlink(Boot, dir); Registry.CurrentUser.DeleteSubKeyTree(Key, false); }
        if (all && !plain) foreach (var d in new[] { "data", "models" }) { var p = Path.Combine(Home, d); if (Directory.Exists(p)) Directory.Delete(p, true); }
    }
}

sealed class Window : Form
{
    static readonly Color Ground = Color.FromArgb(10, 13, 18), Ice = Color.FromArgb(241, 246, 249), Mist = Color.FromArgb(169, 176, 181), Blue = Color.FromArgb(90, 190, 255);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    readonly Label _say; readonly Button _go; readonly TextBox _dir; readonly CheckBox _a, _b, _c, _d; readonly Panel _bar, _fill; readonly bool _remove; bool _busy, _done; string _at;

    public Window(bool remove, string dir)
    {
        _remove = remove; _at = dir; var paper = !remove && Setup.HasPaper(); Text = remove ? "Remove AIZEN" : "AIZEN Setup"; AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi; ClientSize = new Size(600, remove ? 300 : paper ? 462 : 430); BackColor = Ground; ForeColor = Ice; Font = new Font("Segoe UI", 10.5f); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Say("AIZEN", 40, 26, 24, Ice); Say(remove ? "Remove it from this PC?" : "Version " + Setup.Version + ". A personal assistant for Windows.", 42, 78, 10.5f, Mist);
        if (!remove)
        {
            Say("Install in", 42, 124, 10.5f, Mist); _dir = new TextBox { Text = dir, Left = 44, Top = 152, Width = 410, BackColor = Color.FromArgb(22, 28, 36), ForeColor = Ice, BorderStyle = BorderStyle.FixedSingle, AccessibleName = "Install in" }; Controls.Add(_dir);
            var other = Press("Change", 466, 148, 92, false); other.Click += delegate { using (var d = new FolderBrowserDialog { Description = "Where should AIZEN be installed?" }) if (d.ShowDialog(this) == DialogResult.OK) try { _dir.Text = Setup.Proper(d.SelectedPath); } catch (Exception e) { _say.Text = e.Message; } };
            _a = Tick("Shortcut on the desktop", 198, true); _b = Tick("Start with Windows", 230, false); _c = Tick("Open AIZEN when this is done", 262, true); if (paper) _d = Tick("Set my eye wallpaper (AIZEN and EREN live in its eyes)", 294, true);
        }
        else { _a = Tick("Also delete my memory, saved keys and downloaded models", 124, false); }
        _bar = new Panel { Left = 44, Top = ClientSize.Height - 122, Width = 512, Height = 4, BackColor = Color.FromArgb(30, 38, 48), Visible = false }; _fill = new Panel { Left = 0, Top = 0, Width = 0, Height = 4, BackColor = Blue }; _bar.Controls.Add(_fill); Controls.Add(_bar);
        _say = Say(remove ? "Files you made yourself are never touched." : "No administrator rights needed. Nothing is sent anywhere.", 42, ClientSize.Height - 104, 10, Mist); _say.AutoSize = false; _say.Size = new Size(516, 44); _go = Press(remove ? "Remove" : "Install", 418, ClientSize.Height - 54, 140, true); _go.Click += async delegate { await Go(); }; AcceptButton = _go;
        HandleCreated += delegate { int on = 1, ground = 0x120D0A; DwmSetWindowAttribute(Handle, 20, ref on, 4); DwmSetWindowAttribute(Handle, 35, ref ground, 4); }; FormClosing += (s, e) => { if (_busy) e.Cancel = true; };
    }
    Label Say(string t, int x, int y, float size, Color c) { var l = new Label { Text = t, Left = x, Top = y, AutoSize = true, ForeColor = c, Font = new Font("Segoe UI", size) }; Controls.Add(l); return l; }
    CheckBox Tick(string t, int y, bool on) { var c = new CheckBox { Text = t, Left = 44, Top = y, AutoSize = true, Checked = on, ForeColor = Ice }; Controls.Add(c); return c; }
    Button Press(string t, int x, int y, int w, bool main) { var b = new Button { Text = t, Left = x, Top = y, Width = w, Height = 34, FlatStyle = FlatStyle.Flat, ForeColor = main ? Ground : Ice, BackColor = main ? Blue : Ground }; b.FlatAppearance.BorderColor = main ? Blue : Color.FromArgb(60, 72, 86); Controls.Add(b); return b; }

    async Task Go()
    {
        if (_done) { Close(); return; } _busy = true; foreach (Control c in Controls) if (c is Button || c is CheckBox || c is TextBox) c.Enabled = false; _bar.Visible = !_remove; _say.ForeColor = Mist; _say.Text = _remove ? "Removing." : "Installing."; Exception bad = null;
        try
        {
            if (_remove) { var all = _a.Checked; await Task.Run(() => Setup.Remove(_at, all, false)); _say.Text = all ? "AIZEN and its data are gone." : "AIZEN is removed. Your data is still in " + Setup.Home; }
            else
            {
                _at = Setup.Proper(_dir.Text); _dir.Text = _at; bool desk = _a.Checked, boot = _b.Checked, wall = _d != null && _d.Checked; var last = -1; Action<int> step = n => { if (n == last) return; last = n; BeginInvoke((Action)(() => _fill.Width = _bar.Width * n / 100)); };
                await Task.Run(() => Setup.Install(_at, true, desk, boot, wall, step)); _say.Text = "AIZEN is installed. Find it in the Start menu."; if (_c.Checked) Process.Start(new ProcessStartInfo(Path.Combine(_at, "app", "AizenSpatial.exe")) { UseShellExecute = false, WorkingDirectory = Path.Combine(_at, "app") });
            }
            _done = true; _go.Text = "Close";
        }
        catch (Exception e) { bad = e; }
        if (bad != null) { _say.ForeColor = Color.FromArgb(245, 184, 92); _say.Text = bad.Message; foreach (Control c in Controls) c.Enabled = true; }
        _busy = false; _go.Enabled = true;
    }
}
