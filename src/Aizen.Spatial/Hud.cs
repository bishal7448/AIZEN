using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using Aizen.Shell;

namespace Aizen.Spatial;

/// <summary>Everything the cockpit shows about this PC, read from Windows and never invented. Written by the sensor thread, read when drawing.</summary>
public sealed class Readings
{
    public sealed record Drive(string Letter, double Used, double Total) { public float Full => (float)(Used / Total); public double Free => Total - Used; }
    public float Cpu, Ram, Gpu; public string Heat = "–", RamText = ""; public double Down, Up; public float[] Cores = []; public Drive[] Drives = []; public int Battery = -1; public bool Charging; public int Beat;
    public static string Rate(double b) => b >= 1e6 ? $"{b / 1e6:0.0} MB/s" : b >= 1e3 ? $"{b / 1e3:0} KB/s" : "0 KB/s";
    public static string Size(double b) => b >= 1e12 ? $"{b / 1e12:0.0} TB" : $"{b / 1e9:0} GB";
}

/// <summary>
/// The cockpit around the screen: edge structure, clock, and the dial the eye sits in. It is only drawn, never touched, so every
/// click on it goes to the application underneath. It exists while the owner has it open and is gone otherwise.
/// </summary>
public sealed class Cockpit(Engine e, Words w) : Panel(e, w)
{
    public override string Id => "cockpit"; public float B, Cx; public bool Online, Mic; public string VoiceState = "Voice off"; public Readings R = new(); public Spring In = new(0, 7, 1);
    public override void Build() { } protected override void Paint() { }
    static Vector2 V(float x, float y) => new(x, y);
    void Plate(string key, Vector2[] p, float z = 0) { if (In.V > .02f) E.Put(Fx.Metal, E.Shape("hud." + key, () => Forge.Plate(p, 16, 2.6f)), Matrix4x4.CreateTranslation(0, 0, z), Vector4.Lerp(new(.030f, .072f, .135f, 1), new(.062f, .034f, .118f, 1), E.Crimson).Al(In.V), new(1, .62f, 0, 0)); }
    /// <summary>Both sides of the screen are the same part, mirrored.</summary>
    static Vector2[] Mirror(Vector2[] p, float w) => [.. p.Reverse().Select(q => new Vector2(w - q.X, q.Y))];

    public bool Dim = true, Bare; public Vector2 Lean;
    /// <summary>The look chosen for results, which the cockpit wears too: reel, wall or file. Tiles is how many side panels are shown.</summary>
    public string Style = "reel"; public int Tiles = 6;   // Bare: the owner's eye picture is behind, so no visor darkens it
    static readonly (float T, float Z)[] Cut = [(0, 26), (.05f, -14), (.16f, -18), (.20f, -2), (.34f, 2), (.38f, -26), (.62f, -32), (.70f, -8), (1, 4)];
    public void Render()
    {
        if (In.V < .004f) return; float W0 = E.W, q = In.V; W = W0; H = B; E.World = Matrix4x4.Identity; E.Alpha = 1; E.Layer(); var c = Edge(Accent); var pale = Edge(Ink); Age = 9; float cx = W0 / 2;
        if (Dim && !Bare) E.Quad(Fx.Visor, 0, 0, W0, E.H, Vector4.Lerp(new(.003f, .014f, .032f, 1), new(.014f, .006f, .034f, 1), E.Crimson).Al(q), new(.58f, .955f, 0, 0));
        else { void Shade(float x, float y, float w, float h, int side) => E.Quad(Fx.Shade, x, y, w, h, Vector4.Lerp(new(.004f, .030f, .080f, 1), new(.040f, .018f, .080f, 1), E.Crimson).Al(.90f * q), new(side, 0, 0, 0)); Shade(0, 0, W0, 70, 0); Shade(0, B - 130, W0, 130, 1); Shade(0, 0, 70, B, 2); Shade(W0 - 70, 0, 70, B, 3); }

        if (Style is "reel" or "wall" or "file") { Top(q); E.World = Matrix4x4.Identity; E.Alpha = 1; return; }
        // The frame is the nearest thing to you, so it moves most when you look around. It comes in from outside the screen.
        float o = (1 - Mo.Out(q)) * 90; var near = new Vector2(-Lean.X * 9, -Lean.Y * 6);
        // Level along the top and the bottom, with one clean cut at each corner.
        Vector2[] inn = [V(cx - 196, 30), V(cx - 226, 21), V(82, 21), V(20, 83), V(16, 300), V(16, B - 300), V(20, B - 134), V(122, B - 32), V(cx, B - 32)];
        Vector2[] ext = [V(cx - 180, -16), V(cx - 226, -16), V(12, -16), V(-18, 14), V(-18, 300), V(-18, B - 300), V(-18, B - 14), V(12, B + 16), V(cx, B + 16)];
        for (int s = 0; s < 2; s++)
        {
            var m = s == 1; Vector2[] P(Vector2[] p) => m ? Mirror(p, W0) : p; var move = new Vector2((m ? o : -o) + near.X, near.Y + o * .3f); E.World = Matrix4x4.CreateTranslation(move.X, move.Y, 0);
            E.Put(Fx.Metal, E.Shape(m ? "rim.r" : "rim.l", () => Forge.Rim(P(inn), P(ext), Cut)), Matrix4x4.Identity, Vector4.Lerp(new(.012f, .022f, .040f, 1), new(.024f, .014f, .048f, 1), E.Crimson).Al(q), new(1, .85f, 0, 0), new(1, 0, 0, 0));
            void L(float x0, float y0, float x1, float y1, float th, Vector4 cc, float glow = 0, float dash = 0) { if (m) { x0 = W0 - x0; x1 = W0 - x1; } Line(x0, y0, x1, y1, th, cc.Al(q), glow, Mo.Sat(q * 1.2f), dash, z: -36); }
            // A lamp is a white core, its colour around it, and the light it throws on the metal.
            void Lamp(float x0, float y0, float x1, float y1, float th, float spill) { if (m) { x0 = W0 - x0; x1 = W0 - x1; } float mx = (x0 + x1) / 2, my = (y0 + y1) / 2, len = Vector2.Distance(new(x0, y0), new(x1, y1)), r = len * .5f + spill; E.Quad(Fx.Glow, mx - r, my - r, r * 2, r * 2, Accent.Al(.42f * q), z: -35); Line(x0, y0, x1, y1, th + 2.4f, Accent.Al(.95f * q), .7f, z: -36); Line(x0, y0, x1, y1, th * .45f, Vector4.Lerp(Ink, Tone.Ice, .35f).Al(q), .35f, z: -37); }
            Lamp(28, B - 86, 86, B - 28, 5, 60); L(16, B - 62, 60, B - 18, 2, c.Al(.8f), .3f); Lamp(cx, B - 22, cx - 118, B - 22, 4, 50); Lamp(210, B - 22, 390, B - 22, 3, 30); L(404, B - 22, 440, B - 22, 2.4f, pale, .4f); L(454, B - 22, 470, B - 22, 2.4f, pale, .3f);
            Lamp(110, 16, 270, 16, 2.6f, 26); L(284, 16, 322, 16, 2.4f, pale, .4f); L(7, 110, 7, 170, 2.4f, pale, .5f); L(6, 460, 6, 580, 2.6f, pale, .6f);
            // one hairline follows the inside of the frame, with brighter lengths where it turns
            for (int i = 0; i + 1 < inn.Length; i++) { Vector2 In_(Vector2 p) { var to = Vector2.Normalize(new Vector2(cx, B * .5f) - p); return p + to * 9; } var a = In_(inn[i]); var b = In_(inn[i + 1]); bool turn = i is 2 or 6; L(a.X, a.Y, b.X, b.Y, turn ? 2 : 1.1f, (turn ? pale : c).Al(turn ? .95f : .55f), turn ? .35f : 0); }
            E.World = Matrix4x4.CreateTranslation(Lean.X * -4, Lean.Y * -3, 0);
            // fine work in the open space: scales beside the columns and a level line through the dial
            L(33, 250, 33, 350, 5, c.Al(.55f), 0, 6); L(33, B - 470, 33, B - 370, 5, c.Al(.55f), 0, 6); float my2 = B * .455f; L(446, my2, 560, my2, 1, c.Al(.35f)); L(446, my2 - 5, 446, my2 + 5, 1.6f, c.Al(.7f)); L(470, 172, 640, 172, 1, c.Al(.22f)); L(640, 172, 676, 208, 1, c.Al(.22f)); L(470, B - 236, 640, B - 236, 1, c.Al(.22f)); L(640, B - 236, 676, B - 272, 1, c.Al(.22f)); L(470, 169, 500, 169, 2.4f, c.Al(.55f)); L(470, B - 233, 500, B - 233, 2.4f, c.Al(.55f));
        }
        Clock(q, c, pale); Corners(q);
        E.World = Matrix4x4.Identity; E.Alpha = 1;
    }

    void Clock(float q, Vector4 c, Vector4 pale)
    {
        float cx = E.W / 2f, y = -(1 - Mo.Out(q)) * 90; E.World = Matrix4x4.CreateTranslation(-Lean.X * 6, y - Lean.Y * 4, 0); E.Layer(); E.Alpha = q;
        Plate("crown", [V(cx - 214, 0), V(cx + 214, 0), V(cx + 180, 27), V(cx - 180, 27)]); E.Quad(Fx.Glass, cx - 150, 30, 300, 92, Tone.Ice, new(1, 2, Dense, 22), new(300, 92, .8f, 0));
        var name = T.Set(E.Crimson > .5f ? "EREN" : "AIZEN", Role.Title, 16, 300, 1, center: true); E.Quad(Fx.Text, cx - 150 - Words.Pad, 3 - Words.Pad, name.TexW, name.TexH, Tone.Ice, new(1, .3f, 0, 0), new(name.TexW, name.TexH, 0, 0), tex: name.View, z: -3);
        Line(cx - 168, 13.5f, cx - 60, 13.5f, 2.4f, pale, .6f, z: -4); Line(cx + 60, 13.5f, cx + 168, 13.5f, 2.4f, pale, .6f, z: -4); Line(cx - 166, 34, cx - 166, 108, 1.6f, c, .2f); Line(cx + 166, 34, cx + 166, 108, 1.6f, c, .2f); Line(cx - 166, 108, cx - 152, 122, 1.6f, c, .2f); Line(cx + 166, 108, cx + 152, 122, 1.6f, c, .2f);
        var n = DateTime.Now; Text(n.ToString("h:mm", CultureInfo.InvariantCulture) + " " + n.ToString("tt", CultureInfo.InvariantCulture), Role.Numeral, 42, cx - 150, 34, 300, Tone.Ice, center: true, lines: 1, hot: 0); Text(n.ToString("dddd, d MMMM", CultureInfo.InvariantCulture), Role.Label, 16, cx - 150, 88, 300, Ink, center: true, lines: 1, hot: 0); E.Alpha = 1; E.World = Matrix4x4.Identity;
    }

    void Shape(float x, float y, float w, float h, float r, Vector4 c, float mode = 1, float glow = 0, float dark = 0, float density = .92f, float hair = .22f, float z = 0, float tint = 0)
    { float m = glow > 0 ? 26 : 2; E.Quad(Fx.Card, x - m, y - m, w + 2 * m, h + 2 * m, c, new(tint, density, hair, mode > 2.5f ? .55f : .3f), new(w, h, r, m), new(glow, dark, 0, mode), z: z); }
    Block Words_(string t, Role role, float size, float x, float y, float width, Vector4 c, bool center = false) => Text(t, role, size, x, y, width, c, center: center, lines: 1, hot: 0, z: -3);
    /// <summary>
    /// The top of the cockpit in the look of the results: the time as a subtitle with glass facts under it (reel), the time in points of light
    /// (wall), or the time over a date tag (file). Every fact is true: the voice state, and the battery or whether the core answers.
    /// </summary>
    void Top(float q)
    {
        float cx = E.W / 2f; E.World = Matrix4x4.CreateTranslation(-Lean.X * 6, -(1 - Mo.Out(q)) * 60 - Lean.Y * 4, 0); E.Layer(); E.Alpha = q;
        var n = DateTime.Now; var ci = CultureInfo.InvariantCulture; string time = n.ToString("h:mm tt", ci), date = n.ToString("dddd, d MMMM", ci), who = E.Crimson > .5f ? "EREN" : "AIZEN";
        string voice = Mic ? "Microphone open" : VoiceState; string power = R.Battery >= 0 ? $"Battery {R.Battery}%" : Online ? "Core connected" : "Core not running";
        var mist = new Vector4(.56f, .64f, .72f, 1);
        switch (Style)
        {
            case "wall":
            {
                Words_($"{who} · TODAY · {Tiles:00} TILES", Role.Title, 13, cx - 400, 24, 800, mist, true);
                var b = T.Set(time, Role.Numeral, 86, 900, 1, center: true); E.Quad(Fx.Photo, cx - 450 - Words.Pad, 48 - Words.Pad, b.TexW, b.TexH, Tone.Ice, new(q, 0, 0, 0), new(b.TexW, b.TexH, 0, 3), new(6.2f, 0, 0, 0), tex: b.View);
                var line = $"{date}   ·   {voice}   ·   {power}"; var lb = T.Set(line, Role.Body, 17, 900, 1); float lx = cx - lb.W / 2; Shape(lx - 40, 152, lb.W + 62, 34, 17, new(1, 1, 1, 1), 3, hair: .18f); Words_(line, Role.Body, 17, lx, 158, 900, new(.86f, .91f, .96f, 1));
                Dot(lx - 22, 169, 4, Mic ? Tone.Good : Accent, .25f, z: -3); break;
            }
            case "file":
            {
                Words_(time, Role.Numeral, 52, cx - 300, 24, 600, Tone.Ice, true);
                var line = $"{date} · {voice} · {power}"; var lb = T.Set(line, Role.Body, 16, 900, 1); float w = lb.W + 36; Shape(cx - w / 2, 96, w, 34, 14, new(.55f, .66f, .80f, 1), 3, hair: .2f, tint: .3f); Words_(line, Role.Body, 16, cx - w / 2 + 18, 103, w, new(.86f, .91f, .96f, 1)); break;
            }
            default:
            {
                Words_(who, Role.Title, 13, cx - 200, 20, 400, mist, true);
                string t1 = time + ", "; var a = T.Set(t1, Role.Body, 44, 700, 1); var b = T.Set(date, Role.Body, 44, 700, 1); float x0 = cx - (a.W + b.W) / 2; Words_(t1, Role.Body, 44, x0, 40, 700, Tone.Ice); Words_(date, Role.Body, 44, x0 + a.W, 40, 700, mist);
                (string L, string V, bool On)[] chips = [("VOICE", voice, Mic), (R.Battery >= 0 ? "BATTERY" : "CORE", R.Battery >= 0 ? $"{R.Battery}%" : Online ? "Connected" : "Not running", false)];
                float[] ws = [.. chips.Select(c => MathF.Max(130, MathF.Max(T.Set(c.L, Role.Label, 11, 300, 1).W, T.Set(c.V, Role.Body, 17, 300, 1).W) + 36))]; float all = ws.Sum() + 14 * (ws.Length - 1), x = cx - all / 2;
                for (int i = 0; i < chips.Length; i++) { Shape(x, 110, ws[i], 58, 16, Accent, 3, glow: chips[i].On ? .3f : 0, hair: chips[i].On ? .6f : .22f, tint: chips[i].On ? .45f : .12f); Words_(chips[i].L, Role.Label, 11, x + 18, 120, ws[i], mist); Words_(chips[i].V, Role.Body, 17, x + 18, 137, ws[i], Tone.Ice); x += ws[i] + 14; }
                break;
            }
        }
    }

    /// <summary>Small true facts beside the clock: whether the core answers, whether the microphone is open, and the battery.</summary>
    void Corners(float q)
    {
        E.Layer(); E.Alpha = q; float y = 38; E.World = Matrix4x4.CreateTranslation(-Lean.X * 6, -Lean.Y * 4, 0); void Tag(float x, string icon, string s, Vector4 c, bool right) { var b = T.Set(s, Role.Label, 14.5f, 260, 1); float w = b.W + 46, x0 = right ? x - w : x; E.Quad(Fx.Glass, x0, y, w, 30, Tone.Ice, new(1, right ? 1 : 0, Dense, 9), new(w, 30, 1, 0)); Text(icon, Role.Icon, 15, x0 + 12, y + 7, 30, c, lines: 1, hot: 0, z: -2); Text(s, Role.Label, 14.5f, x0 + 34, y + 5, 260, Tone.Ice, lines: 1, hot: 0, z: -2); }
        Tag(262, "\uE720", Mic ? "Microphone open" : VoiceState, Mic ? Tone.Good : Ink, false); if (R.Battery >= 0) Tag(E.W - 262, R.Charging ? "\uE83E" : "\uE83F", $"Battery {R.Battery}%", R.Battery < 20 && !R.Charging ? Tone.Amber : Ink, true);
        else Tag(E.W - 262, Online ? "\uE701" : "\uEB55", Online ? "Core connected" : "Core not running", Online ? Ink : Tone.Amber, true); E.Alpha = 1;
    }

    /// <summary>The dial round the eye. Its outer scale is the twelve hours and its inner one the sixty minutes, so it tells the real time.</summary>
    public static float Size(float r) => Math.Min(r / 120, 1.34f);
    public void Dial(float x, float y, float r, float gx, float gy, float turn)
    {
        if (In.V < .01f) return; float q = Mo.Out(In.V), s = Size(r); var c = Edge(Accent); var pale = Edge(Ink); E.Layer(); E.Alpha = In.V; var lean = Matrix4x4.CreateRotationY(-gx * .55f) * Matrix4x4.CreateRotationX(gy * .55f);
        void At(float z, float spin = 0) => E.World = Matrix4x4.CreateRotationZ(spin) * Matrix4x4.CreateScale(s * (1 + (1 - q) * .5f)) * Matrix4x4.CreateTranslation(0, 0, z * s) * lean * Matrix4x4.CreateTranslation(x, y, 0); var n = DateTime.Now; float min = (n.Minute + n.Second / 60f) / 60, hr = (n.Hour % 12 + min) / 12;
        At(70); E.Quad(Fx.Disc, -262, -262, 524, 524, Vector4.Lerp(new(.004f, .085f, .230f, 1), new(.080f, .036f, .170f, 1), E.Crimson).Al((Dim ? .16f : .46f) * Mo.Sat(Dense * 1.1f)), new(256, 1, 0, 0), new(524, 0, 0, 0), z: 2);
        Arc(0, 0, 238, 1.2f, 0, 1, c.Al(.75f), .1f); Arc(0, 0, 231, 9, 0, 1, c.Al(.55f), 0, ticks: 144); Arc(0, 0, 231, 11, 0, 1, pale.Al(.95f), 0, ticks: 12);
        At(45); Arc(0, 0, 206, 1.1f, 0, 1, c.Al(.45f)); Arc(0, 0, 206, 3.2f, 0, min, pale.Al(.85f), .15f); Arc(0, 0, 198, 5, 0, 1, c.Al(.50f), 0, ticks: 60);
        At(45, hr * MathF.Tau); Line(0, -222, 0, -246, 4, Edge(Tone.Ice), .5f); At(45, min * MathF.Tau); Line(0, -196, 0, -212, 3, Edge(Tone.Ice), .5f);
        At(20, turn * .5f); for (int i = 0; i < 3; i++) Arc(0, 0, 176, 2.4f, i / 3f + .03f, .17f, c.Al(.9f), .35f); At(10, -turn * .35f); Arc(0, 0, 162, 1, 0, 1, c.Al(.35f)); Arc(0, 0, 162, 4, .05f, .12f, pale.Al(.85f), .25f); Arc(0, 0, 162, 4, .55f, .12f, pale.Al(.85f), .25f);
        At(70); foreach (var a in new[] { 0f, .25f, .5f, .75f }) { float sn = MathF.Sin(a * MathF.Tau), cs = -MathF.Cos(a * MathF.Tau); Line(sn * 246, cs * 246, sn * 286, cs * 286, 1.4f, c.Al(.85f), .1f); Dot(sn * 292, cs * 292, 2.6f, pale, 0); }
        At(90); foreach (var (sx, sy) in new[] { (1, 1), (-1, 1), (1, -1), (-1, -1) }) { Line(sx * 214, sy * 252, sx * 252, sy * 252, 2.2f, pale.Al(.9f), .2f); Line(sx * 252, sy * 252, sx * 252, sy * 214, 2.2f, pale.Al(.9f), .2f); }
        E.World = Matrix4x4.Identity; E.Alpha = 1;
    }
}

/// <summary>The row of controls along the bottom. Every one does something real; a lit one is open or on.</summary>
public sealed partial class Dock(Engine e, Words w, Func<string, bool> on) : Panel(e, w)
{
    public override string Id => "dock"; protected override bool AlwaysClose => false; float _hot; int _over = -1;
    static readonly (string Id, string Icon, string Name)[] Items = [("talk", "\uE720", "Talk"), ("type", "\uE765", "Type"), ("show.today", "\uE787", "Today"), ("show.vitals", "\uE9D9", "System"), ("show.drives", "\uEDA2", "Storage"), ("show.links", "\uE71B", "Accounts"), ("deep", "\uE7B3", "EREN"), ("review", "\uE713", "Controls"), ("hud", "\uE711", "Close")];
    /// <summary>reel, wall or file: the dock wears the look of the results. Classic is the round buttons.</summary>
    public string Style = "reel"; float[] _px = [], _pw = [];
    /// <summary>The Case File puts the way out first and the main control in the middle.</summary>
    static readonly string[] FileOrder = ["hud", "type", "show.today", "show.vitals", "talk", "show.drives", "show.links", "deep", "review"];
    (string Id, string Icon, string Name)[] Row => Style == "file" ? [.. FileOrder.Select(id => Items.First(i => i.Id == id))] : Items;
    static string Label(string id, string name, string style) => style == "file" ? id switch { "talk" => "Talk to AIZEN", "hud" => "← Close", _ => name } : name;
    public override void Build()
    {
        Framed = false;
        switch (Style)
        {
            case "reel": W = 9 * 132 + 8 * 12; H = 56; break;
            case "wall": W = 9 * 92 + 8 * 10; H = 82; break;
            case "file":
            {
                var row = Row; _pw = [.. row.Select(r => T.Set(Label(r.Id, r.Name, Style), Role.Body, 16, 400, 1).W + (r.Id == "talk" ? 68 : 40))]; _px = new float[row.Length]; float x = 0; for (int i = 0; i < row.Length; i++) { _px[i] = x; x += _pw[i] + 12; } W = x - 12; H = 64; break;
            }
            default: W = 792; H = 92; break;
        }
    }
    protected override (float X, float Y) CloseAt => (-900, -900);
    protected override void Paint()
    {
        if (Style is "reel" or "wall" or "file") { Styled(); return; }
        var q = Show(-.3f, .4f); E.Quad(Fx.Glass, 0, 6, W, H - 14, Tone.Ice, new(Mo.Out(q), 2, Dense, 24), new(W, H - 14, .9f, 1 - q), z: 4); var c = Edge(Accent); float cw = (W - 32) / Items.Length; Line(-10, 24, -10, H - 22, 3, Edge(Ink).Al(q), .5f); Line(W + 10, 24, W + 10, H - 22, 3, Edge(Ink).Al(q), .5f);
        int over = -1; for (int i = 0; i < Items.Length; i++) if (Hover && In(16 + i * cw, 0, cw, H)) over = i; if (over != _over) { _over = over; _hot = 0; } _hot = Math.Min(1, _hot + .08f);
        for (int i = 0; i < Items.Length; i++)
        {
            var (id, icon, name) = Items[i]; float x = 16 + i * cw, cx = x + cw / 2, d = -.2f + i * .05f, s = Show(d, .35f); Touches.Add(new(id, x, 4, cw, H - 8)); var lit = on(id); var hot = i == over; float up = hot ? Mo.Out(_hot) : 0, z = -8 - 26 * up; if (s <= 0) continue;
            E.Quad(Fx.Disc, cx - 23, 14, 46, 46, Vector4.Lerp(new(.010f, .080f, .190f, 1), new(.090f, .040f, .190f, 1), E.Crimson).Al(.9f * s), new(21, 0, 0, 0), new(46, 0, 0, 0), z: z); Arc(cx, 37, 21, lit || hot ? 2.2f : 1.2f, 0, Mo.Out(s), (lit ? Ink : Accent).Al(lit || hot ? s : .6f * s), .08f + .25f * up, z: z); if (lit) Line(cx - 13, 85, cx + 13, 85, 2.4f, Ink.Al(s), .4f, z: -5); if (hot) Arc(cx, 37, 25.5f, 3, _hot * .25f, .6f, Ink.Al(up), .3f, z: z);
            Text(icon, Role.Icon, 20, cx - 30, 27, 60, lit || hot ? Tone.Ice : Ink, d, 1, z - 3, center: true, hot: 0); Text(name, Role.Label, 13.5f, cx - 50, 63, 100, lit || hot ? Tone.Ice : Tone.Mist, d + .05f, 1, -4, center: true, hot: 0);
        }
    }
}

public sealed partial class Dock
{
    void Shape(float x, float y, float w, float h, float r, Vector4 c, float mode = 1, float glow = 0, float dark = 0, float density = .92f, float hair = .22f, float z = 0, float tint = 0)
    { float m = glow > 0 ? 26 : 2; E.Quad(Fx.Card, x - m, y - m, w + 2 * m, h + 2 * m, c, new(tint, density, hair, mode > 2.5f ? .55f : .3f), new(w, h, r, m), new(glow, dark, 0, mode), z: z); }
    void Styled()
    {
        var row = Row; var mist = new Vector4(.56f, .64f, .72f, 1); var dim = new Vector4(.36f, .43f, .50f, 1);
        float Cell(int i) => Style == "reel" ? i * 144 : Style == "wall" ? i * 102 : _px.Length > i ? _px[i] : 0; float Wide(int i) => Style == "reel" ? 132 : Style == "wall" ? 92 : _pw.Length > i ? _pw[i] : 80;
        int over = -1; for (int i = 0; i < row.Length; i++) if (Hover && In(Cell(i), 0, Wide(i), H)) over = i; if (over != _over) { _over = over; _hot = 0; } _hot = Math.Min(1, _hot + .08f);
        for (int i = 0; i < row.Length; i++)
        {
            var (id, _, name) = row[i]; float x = Cell(i), w = Wide(i), sq = Show(-.2f + i * .04f, .35f); if (sq <= 0) continue; var lit = on(id); var hot = i == over; float up = hot ? Mo.Out(_hot) : 0; var keep = E.Alpha; E.Alpha *= sq; Touches.Add(new(id, x, 0, w, H));
            switch (Style)
            {
                case "reel":
                    Line(x, 8, x + w, 8, 3, lit || hot ? Ink : new Vector4(.80f, .88f, .96f, .30f), lit ? .7f : .4f * up, z: -4);
                    Text($"{i + 1:00} {name.ToUpperInvariant()}", Role.Label, 14, x, 22, w + 10, lit || hot ? Tone.Ice : mist, 0, 1, -4, hot: 0); break;
                case "wall":
                    Shape(x, 2 - 4 * up, w, 76, 16, lit ? Accent : new(1, 1, 1, 1), 3, hair: lit ? .7f : .18f + .4f * up, glow: lit ? .3f : .2f * up, z: -2, tint: lit ? .4f : 0);
                    Text($"{i + 1:00}", Role.Label, 11.5f, x + 12, 12 - 4 * up, 40, lit || hot ? Ink : new Vector4(.66f, .75f, .85f, 1), 0, 1, -4, hot: 0); Text(name.ToUpperInvariant(), Role.Label, 12, x + 12, 52 - 4 * up, w - 14, lit || hot ? Tone.Ice : new Vector4(.80f, .86f, .92f, 1), 0, 1, -4, hot: 0); break;
                default:
                {
                    bool main = id == "talk"; float h = main ? 56 : 46, y = (H - h) / 2 - 2 * up; var label = Label(id, name, Style);
                    if (main) Shape(x, y, w, h, h / 2, Vector4.Lerp(new(.40f, .80f, 1, 1), new(.70f, .55f, 1, 1), E.Crimson), glow: .55f + .3f * up);
                    else Shape(x, y, w, h, h / 2, lit ? Accent : new(1, 1, 1, 1), 3, hair: lit ? .6f : .2f + .4f * up, glow: lit ? .25f : 0, tint: lit ? .4f : 0);
                    Text(label, Role.Body, 16, x, y + (h - 22) / 2, w, main ? new Vector4(.02f, .14f, .24f, 1) : lit || hot ? Tone.Ice : new Vector4(.80f, .86f, .92f, 1), 0, 1, -4, center: true, hot: 0); break;
                }
            }
            E.Alpha = keep;
        }
    }
}

/// <summary>Live readings from this PC, one bar each.</summary>
public sealed class VitalsPanel(Engine e, Words w, Readings r) : Panel(e, w)
{
    public override string Id => "vitals"; public override string Name => "System"; readonly Spring[] _v = [new(0, 5, 1), new(0, 5, 1), new(0, 5, 1), new(0, 5, 1)]; protected override bool Live => _v.Any(x => !x.Still); public bool Turning = true;
    public override void Build() { W = 360; H = 262; }
    protected override void Paint()
    {
        Head("SYSTEM STATUS"); var c = r.Drives.FirstOrDefault(d => d.Letter == "C"); (string Icon, string N, float V, string X)[] a = [("\uE950", "Processor", r.Cpu, $"{r.Cpu * 100:0}%"), ("\uEEA0", "Memory", r.Ram, $"{r.Ram * 100:0}%"), ("\uE7F4", "Graphics", r.Gpu, r.Heat == "–" ? $"{r.Gpu * 100:0}%" : $"{r.Gpu * 100:0}%  {r.Heat}C"), ("\uEDA2", "Drive C", c?.Full ?? 0, c == null ? "–" : $"{Readings.Size(c.Free)} free")]; float x = 20, wd = W - 40;
        for (int i = 0; i < 4; i++)
        {
            _v[i].To = a[i].V; if (Turning) _v[i].Step(.01f); else _v[i].Jump(a[i].V); float y = 54 + i * 41, d = .05f + i * .07f, q = Show(d, .6f); var hot = _v[i].V > .9f ? Tone.Amber : Accent; Text(a[i].Icon, Role.Icon, 15, x, y + 4, 24, Ink, d, 1, hot: 0); Text(a[i].N, Role.Label, 15, x + 28, y, 130, Tone.Ice, d, 1, hot: 0); Text(a[i].X, Role.Numeral, 15.5f, x + 130, y, wd - 130, i < 3 || _v[i].V <= .9f ? Tone.Ice : Tone.Amber, d, 1, -6, right: true, hot: 0);
            E.Quad(Fx.Meter, x, y + 24, wd, 9, hot, new(_v[i].V * Mo.Out(q), 34, q, 0), new(wd, 9, 0, 0), z: -5);
        }
        var dn = Show(.4f, .4f); Line(x, 222, W - 20, 222, 1, Accent.Al(.35f * dn)); Text("\uE968", Role.Icon, 15, x, 233, 24, Ink, .4f, 1, hot: 0); Text("Down " + Readings.Rate(r.Down), Role.Numeral, 14.5f, x + 28, 230, 140, Tone.Ice, .4f, 1, hot: 0); Text("Up " + Readings.Rate(r.Up), Role.Numeral, 14.5f, x + 160, 230, wd - 160, Tone.Ice, .45f, 1, right: true, hot: 0);
    }
}

/// <summary>Every processor core as a hologram: across are the cores, height is how hard each is working, and depth is the last few seconds.</summary>
public sealed class CoresPanel(Engine e, Words w, Readings r) : Panel(e, w)
{
    public override string Id => "cores"; const int Deep = 15; readonly List<float[]> _past = []; int _beat = -1; float _slide = 1, _spin; protected override bool Live => _slide < 1; public bool Turning;
    public override void Build() { W = 360; H = 306; }
    protected override void Paint()
    {
        Head("PROCESSOR CORES", r.Cores.Length > 0 ? r.Cores.Length + " threads" : null); if (r.Cores.Length == 0) return; if (r.Beat != _beat) { _beat = r.Beat; _past.Insert(0, r.Cores); if (_past.Count > Deep + 1) _past.RemoveAt(Deep + 1); _slide = Still || !Turning ? 1 : 0; }
        _slide = Math.Min(1, _slide + .022f); if (Turning) _spin += .004f; int n = r.Cores.Length; float s = Mo.Ease(_slide), q = Show(.1f, .9f), cell = 216f / Math.Max(n, 8), dz = 9.6f; var keep = E.World;
        E.World = Matrix4x4.CreateRotationY(-.52f + (Still ? 0 : .16f * MathF.Sin(_spin))) * Matrix4x4.CreateRotationX(.46f) * Matrix4x4.CreateTranslation(W / 2 + 2, 200, 40) * keep;
        float wx = n * cell, wz = Deep * dz; E.Put(Fx.Holo, E.Shape("holo.floor", Forge.Floor), Matrix4x4.CreateScale(wx + 26, 1, wz + 26), Accent.Al(q), new(1, n + 2, Deep + 1, 0)); var box = E.Shape("holo.box", Forge.Cube);
        for (int k = _past.Count - 1; k >= 0; k--)
        {
            float z = -wz / 2 + (k + s - .5f) * dz, fade = k == 0 ? s : k == Deep ? 1 - s : 1; if (k > Deep) continue; fade *= 1 - .050f * k; for (int i = 0; i < n; i++) { if (i >= _past[k].Length) continue; var v = _past[k][i]; float h = (3 + 132 * v) * Mo.Out(Mo.Sat(q * 1.6f - i * .03f)); var c = v > .9f ? Tone.Amber : Vector4.Lerp(Accent, Ink, .7f * v); E.Put(Fx.Holo, box, Matrix4x4.CreateScale(cell * .66f, h, 5.5f) * Matrix4x4.CreateTranslation((i + .5f) * cell - wx / 2, 0, z), c.Al(fade * q), new(0, .20f + .55f * v, 0, 0)); }
        }
        E.World = keep; Text("Height is load, depth is the last seconds", Role.Label, 12, 20, H - 28, W - 40, Tone.Faint, .5f, 1, hot: 0);
    }
}

/// <summary>The drives as glass columns, filled to how full they really are.</summary>
public sealed class DrivesPanel(Engine e, Words w, Readings r) : Panel(e, w)
{
    public override string Id => "drives"; public override string Name => "Storage"; float _spin; public bool Turning;
    public override void Build() { W = 440; H = 236; }
    protected override void Paint()
    {
        Head("STORAGE", r.Drives.Length > 0 ? Readings.Size(r.Drives.Sum(d => d.Free)) + " free" : null); if (r.Drives.Length == 0) return; if (Turning) _spin += .004f; int n = Math.Min(8, r.Drives.Length); float cw = (W - 36) / n, q = Show(.1f, .9f), hh = 92; var keep = E.World; var box = E.Shape("holo.box", Forge.Cube); var sway = -.42f + (Still ? 0 : .18f * MathF.Sin(_spin));
        for (int i = 0; i < n; i++)
        {
            var d = r.Drives[i]; float cx = 18 + (i + .5f) * cw, s = Mo.Out(Mo.Sat(q * 1.5f - i * .07f)), side = Math.Min(27, cw * .56f); var c = d.Full > .93f ? Tone.Amber : Accent; E.World = Matrix4x4.CreateRotationY(sway) * Matrix4x4.CreateRotationX(.30f) * Matrix4x4.CreateTranslation(cx, 164, 0) * keep;
            E.Put(Fx.Holo, E.Shape("holo.floor", Forge.Floor), Matrix4x4.CreateScale(side * 1.7f, 1, side * 1.7f), c.Al(.8f * s), new(1, 2, 2, 0)); E.Put(Fx.Holo, box, Matrix4x4.CreateScale(side * .74f, hh * d.Full * s, side * .74f), Vector4.Lerp(c, Tone.Ice, .12f).Al(s), new(0, .85f, 0, 0)); E.Put(Fx.Holo, box, Matrix4x4.CreateScale(side, hh, side), Ink.Al(.62f * s), new(0, .05f, 0, 0)); E.World = keep;
            Text(d.Letter, Role.Title, 17, cx - cw / 2, 178, cw, Tone.Ice, .2f + i * .05f, 1, -6, center: true, hot: 0); Text(Readings.Size(d.Free), Role.Numeral, 12.5f, cx - cw / 2 - 6, 202, cw + 12, d.Full > .93f ? Tone.Amber : Tone.Mist, .25f + i * .05f, 1, -6, center: true, hot: 0);
        }
    }
}

/// <summary>The voice as it really is: the line moves only with sound that was actually heard or spoken.</summary>
public sealed class VoicePanel(Engine e, Words w) : Panel(e, w)
{
    public override string Id => "voice"; public override string Name => "Voice"; public string State_ = "Ready", Note = ""; public bool Open_, Active; protected override bool Live => Active;
    public override void Build() { W = 360; H = 168; }
    protected override void Paint()
    {
        Head("VOICE ASSISTANT"); float cx = 48, cy = 84, q = Show(.1f, .5f); Arc(cx, cy, 25, 2, 0, Mo.Out(q), Accent.Al(q), .5f); Arc(cx, cy, 20, 4, 0, 1, Accent.Al(.5f * q), 0, ticks: 36); Text("\uE720", Role.Icon, 19, cx - 20, cy - 10, 40, Open_ ? Tone.Good : Tone.Ice, .1f, 1, -6, center: true, hot: 0);
        float x0 = 92, x1 = W - 22; int n = 56; float st = (x1 - x0) / n; for (int i = 0; i < n; i++) { var lv = E.Levels[Math.Min(95, Math.Abs(i - n / 2) * 2)]; float h = 1.4f + lv * 27, x = x0 + (i + .5f) * st; Line(x, cy - h, x, cy + h, 2, Vector4.Lerp(Accent, Ink, lv).Al(q * (.45f + .55f * Mo.Sat(lv * 3))), .3f * lv, z: -4); }
        Text(State_, Role.Title, 16, 20, 118, W - 40, Tone.Ice, .2f, 1, hot: 0); Text(Note, Role.Body, 13.5f, 20, 140, W - 40, Tone.Mist, .25f, 1, hot: 0);
    }
}

/// <summary>Which of the owner's accounts are really connected. Nothing here pretends to be live.</summary>
public sealed class LinksPanel(Engine e, Words w) : Panel(e, w)
{
    public override string Id => "links"; public override string Name => "Accounts"; public (string Id, string State)[] Items = [];
    static (string Icon, string Name) Look(string id) => id switch { "calendar" => ("\uE787", "Calendar"), "drive" => ("\uE753", "Drive"), "github" => ("\uE943", "GitHub"), "gmail" => ("\uE715", "Gmail"), "phone" => ("\uE8EA", "Phone"), "sheets" => ("\uE80A", "Sheets"), "youtube" => ("\uE714", "YouTube"), _ => ("\uE71B", id.Length > 0 ? char.ToUpperInvariant(id[0]) + id[1..] : id) };
    public override void Build() { W = 440; H = 56 + Math.Max(1, (Items.Length + 1) / 2) * 44 + 10; }
    protected override void Paint()
    {
        int on = Items.Count(i => i.State is "ready" or "connected" or "ok"); Head("ACCOUNTS", Items.Length > 0 ? $"{on} of {Items.Length} connected" : null); if (Items.Length == 0) { Text("The core hasn't reported yet.", Role.Body, 15, 22, 58, W - 44, Tone.Mist, .1f, 1); return; }
        for (int i = 0; i < Items.Length; i++)
        {
            var (id, st) = Items[i]; var (ic, n) = Look(id); bool ok = st is "ready" or "connected" or "ok"; float cw = (W - 44) / 2, x = 20 + i % 2 * (cw + 4), y = 54 + i / 2 * 44, d = .1f + i * .05f, q = Show(d, .4f); Arc(x + 16, y + 17, 15, 1.3f, 0, Mo.Out(q), (ok ? Tone.Good : Accent).Al(q), ok ? .4f : .1f); Text(ic, Role.Icon, 14, x + 1, y + 10, 30, ok ? Tone.Good : Ink, d, 1, -4, center: true, hot: 0);
            Text(n, Role.Label, 14.5f, x + 40, y - 1, cw - 42, Tone.Ice, d, 1, hot: 0); Text(ok ? "Connected" : st == "setup" ? "Not set up" : st, Role.Body, 12.5f, x + 40, y + 17, cw - 42, ok ? Tone.Good : Tone.Faint, d + .05f, 1, hot: 0);
        }
    }
}

public sealed partial class App
{
    readonly Readings _read = new(); Cockpit _pit = null!; bool _hud; (string, string)[] _links = []; double _hudSince; readonly Side _side = new(); string[] _show = Catalog.Standard;
    string[] LeftSide => [.. _show.Take(3).Select(k => "card." + k)]; string[] RightSide => [.. _show.Skip(3).Select(k => "card." + k)];
    static bool Fixed(string id) => id is "dock" or "rail" or "picker" || id.StartsWith("card.");
    string Key(string id) => _hud && Fixed(id) ? "hud:" + id : id;

    void Hud(bool on)
    {
        if (_hud == on) return; _hud = on; _hudSince = _now; _eye.Hud = on; if (on) _paper = Wall(); _pit.In.To = on ? 1 : 0; if (_still) _pit.In.Jump(on ? 1 : 0);
        if (on) { foreach (var p in _panels) if (p is not Approval) p.Dismiss(); _s.Play("activate", .8f); Open(new Dock(_e, _t, Lit) { Style = _results }); (_show, _side.Dark) = Catalog.Load(); Open(new Rail(_e, _t, _side, () => _show, () => _now)); foreach (var k in _show) Open(new Card(_e, _t, k, _read, _side, () => _now)); _side.Asked = -999; _ = Links(); if (_live && !_online) _askBy = _now + 25; }
        else { foreach (var p in _panels) if (p.Leaving < 0) p.Dismiss(); _s.Play("dismiss"); }
        Rects(); Home(); Corner();
    }
    string _paperKey = "";
    /// <summary>The two eyes on the picture, found once and kept: the cockpit now comes and goes with the owner's windows, and finding them reads the whole picture.
    /// Found again if the picture, its fit or the screen changes, so both stay on their pupils.</summary>
    Paper? Wall()
    {
        var pic = Paper.Desktop(); string style = ""; try { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"); style = $"{k?.GetValue("WallpaperStyle")}{k?.GetValue("TileWallpaper")}"; } catch (System.Security.SecurityException) { }
        var map = Path.Combine(Aizen.Core.Paths.Data, "wallpaper", "wallpaper.json"); var key = $"{pic}|{(File.Exists(pic) ? File.GetLastWriteTimeUtc(pic).Ticks : 0)}|{(File.Exists(map) ? File.GetLastWriteTimeUtc(map).Ticks : 0)}|{style}|{_w}x{_h}";
        _frost = _t.Frost(pic, _w, _h); if (_paper != null && key == _paperKey) return _paper; _paperKey = key; return Paper.Find(_t, _w, _h, _unseen);
    }
    bool Lit(string id) => id switch { "deep" => _eye.Deep, "type" => _typing, "talk" => _mic || _eye.State == State.Listening && !_preview, "review" => Of("review") is { Leaving: < 0 }, "hud" => false, _ when id.StartsWith("show.") => Of(id[5..]) is { Leaving: < 0 }, _ => false };
    bool Widget(string id)
    {
        Panel? p = id switch { "vitals" => new VitalsPanel(_e, _t, _read), "cores" => new CoresPanel(_e, _t, _read), "drives" => new DrivesPanel(_e, _t, _read), "voice" => new VoicePanel(_e, _t), "links" => new LinksPanel(_e, _t) { Items = _links }, _ => null };
        if (p == null) return false; Open(p); if (id == "links") _ = Links(); return true;
    }
    async Task Links()
    {
        if (!_online) return;
        try { var s = await _core.Call("status"); if (!s.TryGetProperty("connectors", out var c)) return; var l = c.EnumerateArray().Select(x => (x.GetProperty("id").GetString() ?? "", x.GetProperty("state").GetString() ?? "")).ToArray(); Draw(() => { _links = l; if (Of("links") is LinksPanel { Leaving: < 0 } p && p.Items.Length != l.Length) { p.Items = l; p.Build(); Touch(p); Flow(); } else if (Of("links") is LinksPanel q) q.Items = l; }); }
        catch (Exception e) { Log.Error("links", e); }
    }

    /// <summary>How large the side panels are drawn on this screen: as designed on a 1920 by 1080 screen, smaller on a small one, larger on a large one,
    /// and smaller again when the eyes in the picture would otherwise sit under them.</summary>
    float SideZoom()
    {
        float z = MathF.Min(_w / 1920f, (Bottom - 130) / 840f);
        if (_eye.Wall is { } w) { var (l, r) = w.A.X < w.B.X ? (w.A, w.B) : (w.B, w.A); z = MathF.Min(z, MathF.Max((l.X - 1.2f * l.Z) / 432f, (_w - r.X - 1.2f * r.Z) / 370f)); }
        return Math.Clamp(z, .7f, 2.5f);
    }
    /// <summary>Puts the six glass cards in their places, three at each side, the rail at the left edge and the picker in the middle. Any the owner has moved stays where it was put.</summary>
    void Flow()
    {
        if (!_hud) return; float z = SideZoom();
        void Place(Panel p, float x, float y, bool right) { p.Zoom = z; if (p.Kept || _kept.ContainsKey(Key(p.Id))) return; var fresh = p.Age <= 0; p.X.To = x; p.Y.To = y; if (fresh || _still) { p.X.Jump(x); p.Y.Jump(y); } p.Right = right; Touch(p); }
        if (Of("rail") is { Leaving: < 0 } rail) Place(rail, 18 * z, 236 * z, false);
        for (int i = 0; i < _show.Length; i++) if (Of("card." + _show[i]) is { Leaving: < 0 } c) { if (c is Card cd) cd.Number = i + 1; Place(c, i < 3 ? 92 * z : _w - 370 * z, ((_results == "classic" ? 112 : 150) + i % 3 * 252) * z, i >= 3); }
        if (Of("picker") is { Leaving: < 0 } pk) { var pz = MathF.Min(1.4f, MathF.Min((_w - 60) / pk.W, (Bottom - 40) / pk.H)); pk.Zoom = pz; pk.X.To = (_w - pk.W * pz) / 2; pk.Y.To = MathF.Max(20, (Bottom - pk.H * pz) / 2); if (pk.Age <= 0 || _still) { pk.X.Jump(pk.X.To); pk.Y.Jump(pk.Y.To); } Touch(pk); }
        Rects();
    }
    /// <summary>Opens the cards the owner now wants and closes the rest, then keeps the choice.</summary>
    void Choose(string[] show, bool save = true)
    {
        _show = Catalog.Clean(show); if (save) Catalog.Save(_show, _side.Dark); if (!_hud) return;
        foreach (var p in _panels.ToArray()) if (p is Card c && c.Leaving < 0 && !_show.Contains(c.Kind)) p.Dismiss();
        foreach (var k in _show) if (Of("card." + k) is not { Leaving: < 0 }) Open(new Card(_e, _t, k, _read, _side, () => _now));
        _side.Asked = -999; Flow();
    }
    /// <summary>A touch on a card, the rail or the picker. True when it was one of theirs.</summary>
    bool SideAct(string from, string id)
    {
        if (from == "rail" && id.StartsWith("spot.")) { _side.SpotId = id[5..]; _side.Spot = _now + 2.5; return true; }
        if (id == "pick" || id == "panels.pick") { if (Of("picker") is { Leaving: < 0 } o) { o.Dismiss(); Rects(); return true; } var pk = new Picker(_e, _t, _side); pk.Chosen.AddRange(_show); Open(pk); return true; }
        if (id.StartsWith("panels.set ")) { Choose(id[11..].Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)); return true; }
        if (id == "panels.dark") { _side.Dark = !_side.Dark; Catalog.Save(_show, _side.Dark); return true; }
        if (from == "picker" && Of("picker") is Picker p)
        {
            if (id.StartsWith("opt.")) { var k = id[4..]; if (p.Chosen.Contains(k)) p.Chosen.Remove(k); else if (p.Chosen.Count < 6) p.Chosen.Add(k); }
            else if (id.StartsWith("slot.") && int.TryParse(id[5..], out var n) && n < p.Chosen.Count) p.Chosen.RemoveAt(n);
            else if (id == "reset") { p.Chosen.Clear(); p.Chosen.AddRange(Catalog.Standard); }
            else if (id == "glass") { _side.Dark = !_side.Dark; Catalog.Save(_show, _side.Dark); }
            else if (id == "done") { p.Dismiss(); Choose([.. p.Chosen]); _s.Play("activate", .5f); }
            else return false;
            return true;
        }
        if (from.StartsWith("card."))
        {
            switch (id)
            {
                case "focus.go": if (_side.FocusRun) { _side.FocusLeft = Math.Max(0, _side.FocusAt - _now); _side.FocusRun = false; } else { _side.FocusAt = _now + _side.FocusLeft; _side.FocusRun = true; } return true;
                case "focus.reset": _side.FocusRun = false; _side.FocusBreak = false; _side.FocusLeft = 25 * 60; return true;
                case "music.prev" or "music.play" or "music.next": _ = Media(id[6..]); return true;
                case "open.files": Process.Start(new ProcessStartInfo("explorer.exe") { UseShellExecute = true }); return true;
                case "open.settings": { var exe = Path.Combine(AppContext.BaseDirectory, "AizenSettings.exe"); if (File.Exists(exe)) Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = AppContext.BaseDirectory }); return true; }
            }
        }
        // the dock's System, Storage and Accounts now point at their cards
        if (_hud && id is "show.vitals" or "show.drives" or "show.links") { var k = id switch { "show.vitals" => "status", "show.drives" => "storage", _ => "accounts" }; if (_show.Contains(k)) { _side.SpotId = k; _side.Spot = _now + 2.5; } else SideAct("dock", "pick"); return true; }
        return false;
    }
    /// <summary>What Windows is playing, from its media controls, or a press on them.</summary>
    async Task Media(string? press = null)
    {
        try
        {
            var m = await Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager.RequestAsync(); var c = m.GetCurrentSession();
            if (c == null) { Draw(() => _side.Song = null); return; }
            if (press == "play") await c.TryTogglePlayPauseAsync(); else if (press == "next") await c.TrySkipNextAsync(); else if (press == "prev") await c.TrySkipPreviousAsync();
            var p = await c.TryGetMediaPropertiesAsync(); var t = c.GetTimelineProperties(); var st = c.GetPlaybackInfo(); var app = c.SourceAppUserModelId ?? "";
            var player = app.Contains("Spotify", StringComparison.OrdinalIgnoreCase) ? "Spotify" : app.Contains("chrome", StringComparison.OrdinalIgnoreCase) ? "Chrome" : app.Contains("msedge", StringComparison.OrdinalIgnoreCase) ? "Edge" : app.Contains("ZuneMusic", StringComparison.OrdinalIgnoreCase) ? "Media Player" : app.Contains("firefox", StringComparison.OrdinalIgnoreCase) ? "Firefox" : Path.GetFileNameWithoutExtension(app.Split('!')[0]);
            string? song = string.IsNullOrWhiteSpace(p.Title) ? null : p.Title; string artist = p.Artist; bool playing = st.PlaybackStatus == Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing; double pos = t.Position.TotalSeconds, len = (t.EndTime - t.StartTime).TotalSeconds;
            Draw(() => { _side.Song = song; _side.Artist = artist; _side.Player = player; _side.Playing = playing; _side.Pos = pos; _side.Len = len; });
        }
        catch (Exception e) { Log.Error("media", e); }
    }
    /// <summary>The web and planning parts of the cards, from the core, about once a minute while the cockpit is open.</summary>
    async Task Feeds()
    {
        try { var f = await _core.Call("feeds", new { want = _show }, 30_000); var keep = f.Clone(); Draw(() => { _side.Feeds = keep; _side.Got = true; }); }
        catch (Exception e) { Log.Error("feeds", e); }
    }
    /// <summary>Keeps the cards' own readings: the last minute of processor and download, the network's name, the focus timer, and asks for the rest when it is due.</summary>
    void StepSide()
    {
        if (!_hud) return;
        if (_read.Beat != _side.Beat) { _side.Beat = _read.Beat; _side.Cpu.Add(_read.Cpu); _side.Down.Add((float)_read.Down); if (_side.Cpu.Count > 60) _side.Cpu.RemoveAt(0); if (_side.Down.Count > 60) _side.Down.RemoveAt(0); }
        if (_side.FocusRun && _now >= _side.FocusAt) { _side.FocusBreak = !_side.FocusBreak; _side.FocusLeft = _side.FocusBreak ? 5 * 60 : 25 * 60; _side.FocusAt = _now + _side.FocusLeft; _s.Play("activate", .6f); }
        _side.Links = _links; _side.Mic = _mic; _side.VoiceState = _eye.Off ? "Offline" : _eye.State switch { State.Listening => "Listening…", State.Thinking => "Thinking…", State.Speaking => "Speaking", _ => _online ? "Ready" : "Core not running" }; _side.VoiceNote = _wakeOn ? "Say “Aizen”, or just talk" : "Ctrl+Alt+V to talk, Ctrl+Alt+Space to type";
        if (_online && _now - _side.Asked > 60) { _side.Asked = _now; _ = Feeds(); }
        if (_show.Contains("music") && _now - _side.MediaAsked > 2) { _side.MediaAsked = _now; _ = Media(); }
        if (_show.Contains("network") && _side.NetName.Length == 0) { _side.NetName = " "; Task.Run(() => { var n = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(i => i.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up && i.NetworkInterfaceType != System.Net.NetworkInformation.NetworkInterfaceType.Loopback && i.GetIPProperties().GatewayAddresses.Count > 0).Select(i => i.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211 ? "Wi-Fi" : i.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Ethernet ? "Ethernet" : i.Name).FirstOrDefault() ?? "Offline"; Draw(() => _side.NetName = n); }); }
    }
    /// <summary>The window being read while the cockpit is open; the eye moves aside for it.</summary>
    Panel? Reading => _hud ? _panels.LastOrDefault(p => p.Leaving < 0 && !Fixed(p.Id)) : null;
    (float X, float Y, float R) HudFront
    {
        get
        {
            float l = 54 + 360 + 20, r = _w - 54 - 440 - 20, y = Bottom * .455f; if (Reading is { } p) { var room = p.X.To - 20 - l; if (room > 250) return (l + room / 2, y, Math.Min(104, room / 2 / 2.45f)); return ((l + r) / 2, Bottom - 240, 44); }
            return (_w / 2f, y, 122); /* AIZEN and EREN take the same place and size */
        }
    }
    void StepHud(float dt)
    {
        // Left alone for half a minute the cockpit stops moving and only its readings change, so it costs next to nothing to leave open.
        if (_hud && (_eye.State != State.Ambient || _eye.Deep && !_held || _panels.Any(p => p.Hover || p.Held))) _hudSince = _now; _eye.Hud = _hud && _now - _hudSince < 30;
        _pit.In.Step(dt); _pit.B = _work.Bottom; _pit.Online = _online; _pit.Mic = _mic; _pit.R = _read; _pit.VoiceState = _wakeOn ? (_mic ? "Say “Aizen”" : "Listening paused") : "Microphone closed"; _pit.SettleDense(dt); var (lx, ly) = _eye.Gaze; _pit.Lean = _still ? default : new(lx / .36f, ly / .30f); if (_pit.Dim) _pit.Luma = 0; foreach (var p in _panels) p.Drift = _hud ? _pit.Lean * (p.Id == "dock" ? new Vector2(-5, -3) : Fixed(p.Id) ? new Vector2(-7, -5) : new Vector2(-12, -7)) : default;
        // Every window turns toward the viewer from where it stands, so one the owner moves stays part of the same curve.
        _pit.Style = _results; _pit.Tiles = _show.Length; _side.Style = _results; _side.Count = _show.Length;
        // The look of the results is the cockpit's too: changing it in Settings changes the dock and the panels at once.
        if (Of("dock") is Dock { Leaving: < 0 } dk && dk.Style != _results) { dk.Style = _results; dk.Build(); var a = Slot(dk); dk.X.To = a.X; dk.Y.To = a.Y; Touch(dk); }
        if (_hud) foreach (var p in _panels) if (p is Card cd) { cd.Yaw = 0; cd.Pitch = 0; }   // the side cards stand straight in every look
        StepSide(); if (_hud) foreach (var p in _panels) if (p is not (Card or Rail or Picker) && p.Id != "dock" && Fixed(p.Id)) { p.Yaw = Math.Clamp((p.X.V + p.W / 2 - _w / 2f) / _w * .80f, -.32f, .32f); p.Pitch = (p.Y.V + p.H / 2 - Bottom * .47f) / Bottom * .42f; }
        if (Of("voice") is VoicePanel v) { v.Open_ = _mic; v.Active = _eye.State is State.Listening or State.Speaking; v.State_ = _eye.State switch { State.Listening => "Listening", State.Thinking => "Thinking", State.Speaking => "Speaking", _ => _online ? "Ready" : "Core not running" }; v.Note = _preview && v.Active ? "Preview, not real sound" : _wakeOn ? "Say “Aizen”, or press Ctrl+Alt+V" : "Ctrl+Alt+V to talk, " + (_typeKey == "Type" ? "or press Type" : _typeKey + " to type"); }
        var turning = _eye.Hud && !_still; if (Of("cores") is CoresPanel c) c.Turning = turning; if (Of("vitals") is VitalsPanel g) g.Turning = turning; if (Of("drives") is DrivesPanel d) d.Turning = turning;
    }
}
