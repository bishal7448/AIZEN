using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Aizen.Core;
using Microsoft.Win32;

namespace Aizen.Control;

/// <summary>
/// The eye wallpaper and its looks. The installer brings AIZEN's picture (in the install folder's "wallpaper", with where its eyes are) and sets it.
/// Here the owner can keep it, have it redrawn in light (<see cref="Glow"/>), or put back the wallpaper they had before. A redrawn picture is made once,
/// on this PC, and kept in the data folder's "wallpaper" with a wallpaper.json that AIZEN finds first, so AIZEN and EREN stay on its eyes.
/// </summary>
static class Wallpaper
{
    public static readonly (string Value, string Word)[] Looks = [("original", "Original"), ("neon", "Neon lines"), ("hologram", "Hologram"), ("night", "Night glow"), ("off", "Off")];
    /// <summary>Marks a wallpaper.json this class wrote, so one the owner wrote by hand is never replaced.</summary>
    const string Mark = "AIZEN Settings";
    static string Installed => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "wallpaper"));
    static string Mine => Path.Combine(Paths.Data, "wallpaper");

    /// <summary>Whether AIZEN's picture is here: the installer downloads it, so a copy built from source, or an install without internet, has none.</summary>
    public static bool Ready => Source() != null;
    /// <summary>Whether the data folder holds a wallpaper.json the owner made, which AIZEN uses before any look chosen here.</summary>
    public static bool OwnerMade => File.Exists(Path.Combine(Mine, "wallpaper.json")) && !Ours(Path.Combine(Mine, "wallpaper.json"));

    /// <summary>Puts the chosen look on the desktop. Returns what to tell the owner.</summary>
    public static async Task<string> Apply(string look)
    {
        if (OwnerMade) return "Your own wallpaper.json in AIZEN's data folder comes first, so the look stays as it is.";
        if (look == "off")
        {
            Forget();
            var before = Directory.Exists(Installed) ? Directory.GetFiles(Installed, "before.*").FirstOrDefault() : null;
            if (before == null) return "Your earlier wallpaper wasn't saved, so the picture stays. Choose another in Windows' own settings.";
            Set(before); return "Your earlier wallpaper is back. AIZEN keeps to the small eye in the corner.";
        }
        if (Source() is not { } src) return "AIZEN's picture isn't here yet. Reinstalling AIZEN with the internet on brings it.";
        if (look == "original") { Forget(); Set(src.Picture); return "AIZEN's picture is on the desktop, with AIZEN and EREN in its eyes."; }
        var made = Path.Combine(Mine, $"aizen-eye-wallpaper-{look}.jpg");
        if (!File.Exists(made) || File.GetLastWriteTimeUtc(made) < File.GetLastWriteTimeUtc(src.Picture)) await Task.Run(() => Convert(src.Picture, made, look, src.Json));
        Set(made); return "Redrawn in light and put on the desktop. AIZEN and EREN are in its eyes.";
    }

    /// <summary>Redraws a picture in one of the looks. With the picture's wallpaper.json, writes one beside the result, the eyes moved with any change of size.</summary>
    public static void Convert(string from, string to, string look, string? json = null)
    {
        var frame = BitmapDecoder.Create(new Uri(Path.GetFullPath(from)), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0];
        // Big enough for a 4K screen; larger only costs memory and time.
        BitmapSource bmp = frame; double k = Math.Min(1, 3840.0 / frame.PixelWidth); if (k < 1) bmp = new TransformedBitmap(frame, new ScaleTransform(k, k));
        bmp = new FormatConvertedBitmap(bmp, PixelFormats.Bgra32, null, 0); int w = bmp.PixelWidth, h = bmp.PixelHeight; var px = new byte[w * h * 4]; bmp.CopyPixels(px, w * 4, 0);
        JsonNode? map = json != null ? JsonNode.Parse(File.ReadAllText(json)) : null; float ax = .30f, ex = .68f;
        if (map?["eyes"] is JsonArray eyes && eyes.Count >= 2 && map["width"]?.GetValue<float>() is > 0 and var mw) { ax = eyes[0]!["x"]!.GetValue<float>() / mw; ex = eyes[1]!["x"]!.GetValue<float>() / mw; }
        var o = Glow.Draw(px, w, h, look, ax, ex);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(to))!);
        var enc = new JpegBitmapEncoder { QualityLevel = 92 }; enc.Frames.Add(BitmapFrame.Create(BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgra32, null, o, w * 4)));
        var part = to + ".part"; using (var f = File.Create(part)) enc.Save(f); File.Move(part, to, true);
        if (map == null) return;
        float sx = (float)w / map["width"]!.GetValue<float>(), sy = (float)h / map["height"]!.GetValue<float>();
        var outMap = new JsonObject { ["image"] = Path.GetFileName(to), ["width"] = w, ["height"] = h, ["by"] = Mark, ["look"] = look, ["eyes"] = new JsonArray() };
        foreach (var e in (JsonArray)map["eyes"]!) ((JsonArray)outMap["eyes"]!).Add(new JsonObject { ["name"] = e!["name"]?.GetValue<string>(), ["x"] = e["x"]!.GetValue<float>() * sx, ["y"] = e["y"]!.GetValue<float>() * sy, ["r"] = e["r"]!.GetValue<float>() * MathF.Sqrt(sx * sy), ["pupil"] = e["pupil"]!.GetValue<float>() });
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(to))!, "wallpaper.json"), outMap.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>AIZEN's own picture, as the installer left it: the file and its wallpaper.json.</summary>
    static (string Picture, string Json)? Source()
    {
        var json = Path.Combine(Installed, "wallpaper.json"); if (!File.Exists(json)) return null;
        try { var name = JsonNode.Parse(File.ReadAllText(json))?["image"]?.GetValue<string>(); var pic = name == null ? null : Path.Combine(Installed, name); return pic != null && File.Exists(pic) ? (pic, json) : null; }
        catch (JsonException) { return null; }
    }
    static bool Ours(string json) { try { return JsonNode.Parse(File.ReadAllText(json))?["by"]?.GetValue<string>() == Mark; } catch (Exception e) when (e is JsonException or IOException or InvalidOperationException) { return false; } }
    /// <summary>Removes the redrawn look, so AIZEN goes back to the installed picture's eyes. Only what this class wrote.</summary>
    static void Forget() { var json = Path.Combine(Mine, "wallpaper.json"); if (File.Exists(json) && Ours(json)) File.Delete(json); }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool SystemParametersInfo(int action, int param, string value, int flags);
    /// <summary>The desktop picture, filling the screen as the eyes expect.</summary>
    static void Set(string file)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(@"Control Panel\Desktop")) { k.SetValue("WallpaperStyle", "10"); k.SetValue("TileWallpaper", "0"); }
        if (!SystemParametersInfo(0x14, 0, file, 3)) throw new IOException("Windows didn't take the picture as the wallpaper.");
    }
}
