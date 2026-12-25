using System.Numerics;
using System.Text.RegularExpressions;
using Aizen.Core.Mind;

namespace Aizen.Spatial;

/// <summary>
/// A topic explained, over the whole desktop, in the style the owner picked in Settings:
/// <b>reel</b> (the default) puts each chapter on a picture card in a row that turns, <b>wall</b> sets every fact on a tilted wall of
/// numbered tiles drawn in light dots, and <b>file</b> opens it as a dossier with photographs and an index card per chapter.
/// What AIZEN is talking about is lit in all three; its spoken words stand beside the small eye in the corner.
/// </summary>
public sealed partial class GuidePanel(Engine e, Words w) : Panel(e, w)
{
    public override string Id => "guide"; public override string Name => "Explainer";
    public Guide G = new("", null, [], []); public int Tab, Card = -1; public float Room = 1000; public bool Talking;
    /// <summary>reel, wall or file.</summary>
    public string Style = "reel";
    /// <summary>The space it may fill, in screen pixels: the width of the screen and the height above the taskbar.</summary>
    public (float W, float H) Screen = (1920, 1020);
    public float Most => H;
    /// <summary>Called when what is lit has moved on the screen, so the pointer can follow it.</summary>
    public Action? Moved;

    Spring _pos = new(0, 9, 1), _lit = new(0, 12, .9f); float _since = -9, _clock = -1; int _from = -1; bool _placed; Vector2 _spot = new(960, 500); Matrix4x4 _base;
    protected override bool Live => Talking || !_pos.Still || !_lit.Still || Age - _since < 1.6f;
    protected override bool AlwaysClose => true; protected override (float X, float Y) CloseAt => (W - 64, 46);

    public override void Build()
    {
        Stage = true; Framed = false; Zoom = MathF.Max(.4f, MathF.Min(Screen.W / 1920f, Screen.H / 1020f)); W = Screen.W / Zoom; H = Screen.H / Zoom;
        Tab = Math.Clamp(Tab, 0, Math.Max(0, G.Tabs.Length - 1)); if (!_placed) { _placed = true; _pos.Jump(Tab); }
    }
    /// <summary>Where the pointer should rest: beside what is being talked about, never on its words.</summary>
    public (float X, float Y)? Spot() => (_spot.X * Zoom, _spot.Y * Zoom);
    public void Go(int tab, int card)
    {
        tab = Math.Clamp(tab, 0, Math.Max(0, G.Tabs.Length - 1)); if (tab != Tab) { _from = Tab; Tab = tab; _since = Age; }
        Card = card; _pos.To = Tab; _lit.Jump(0); _lit.To = 1;
    }

    // ---- what the three are made of ----
    static readonly Regex Year = new(@"\b(1[0-9]{3}|20[0-9]{2})\b");
    GuideCard[] CardsOf(int t) => t >= 0 && t < G.Tabs.Length ? G.Tabs[t].Cards : [];
    string TabName(int t) => t >= 0 && t < G.Tabs.Length ? G.Tabs[t].Name : G.Title;
    static bool Short(GuideCard c) => c.Label.Length > 0 && c.Text.Length <= 64;
    static string Said(GuideCard c) => Short(c) ? $"{c.Label}: {c.Text}" : c.Text;
    GuidePicture? PicOf(int i) => G.Pictures.Length == 0 ? null : G.Pictures[((i % G.Pictures.Length) + G.Pictures.Length) % G.Pictures.Length];
    Vector4 Lit => Vector4.Lerp(new(.62f, .87f, 1, 1), Tone.Lilac, E.Crimson);
    bool LitCard(int t, int c) => t == Tab && c == Card && Card >= 0;

    void At(Matrix4x4 local) => E.World = local * _base;
    static Matrix4x4 About(float cx, float cy, Matrix4x4 m) => Matrix4x4.CreateTranslation(-cx, -cy, 0) * m * Matrix4x4.CreateTranslation(cx, cy, 0);
    static Matrix4x4 Turn(float cx, float cy, float deg) => About(cx, cy, Matrix4x4.CreateRotationZ(deg * MathF.PI / 180));
    static float Seg(float a, float v0, float v1, float v2, float v3) => a <= 1 ? Mo.Mix(v0, v1, a) : a <= 2 ? Mo.Mix(v1, v2, a - 1) : Mo.Mix(v2, v3, MathF.Min(1, a - 2));

    /// <summary>A place that takes the pointer, found where it really lands on the screen after the plane it stands on has been turned.</summary>
    Touch Hit(string id, float x, float y, float w, float h, Matrix4x4 local)
    {
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue; var m = local * _base;
        foreach (var (px, py) in new[] { (x, y), (x + w, y), (x, y + h), (x + w, y + h) }) { var s = E.Project(Vector3.Transform(new Vector3(px, py, 0), m)); float u = (s.X - X.V) / Zoom, v = (s.Y - Y.V) / Zoom; x0 = MathF.Min(x0, u); y0 = MathF.Min(y0, v); x1 = MathF.Max(x1, u); y1 = MathF.Max(y1, v); }
        var t = new Touch(id, x0, y0, x1 - x0, y1 - y0); Touches.Add(t); return t;
    }
    bool Over(Touch t) => Hover && In(t.X, t.Y, t.W, t.H);
    Vector2 Mark(float x, float y, Matrix4x4 local) { var s = E.Project(Vector3.Transform(new Vector3(x, y, 0), local * _base)); return new((s.X - X.V) / Zoom, (s.Y - Y.V) / Zoom); }

    /// <summary>A rounded shape. mode 0 glass, 1 a flat colour (with <paramref name="sweep"/> toward the highlight from left to right).</summary>
    void Box(float x, float y, float w, float h, float r, Vector4 c, float mode = 1, float glow = 0, float dark = 0, float density = .92f, float hair = .22f, float top = .3f, float sweep = 0, float z = 0)
    { float m = glow > 0 ? 26 : 2; E.Quad(Fx.Card, x - m, y - m, w + 2 * m, h + 2 * m, c, new(0, density, hair, top), new(w, h, r, m), new(glow, dark, sweep, mode), z: z); }
    void Photo(string file, float x, float y, float w, float h, float r, float shade, float rim, float q, int pw, int ph, float bright = 1, float z = 0)
    { if (q > 0 && T.Picture(file, pw, ph, .2f) is { } v) E.Quad(Fx.Photo, x, y, w, h, Tone.Ice, new(q, bright, shade, rim), new(w, h, r, 0), tex: v, z: z); }
    void DotPhoto(string file, float x, float y, float w, float h, float q, float pitch, Vector4 c)
    { if (q > 0 && T.Picture(file, (int)w, (int)h, .2f) is { } v) E.Quad(Fx.Photo, x, y, w, h, c, new(q, 1.05f, 0, 0), new(w, h, 6, 1), new(pitch, 0, 0, 0), tex: v); }
    Block Dots(string s, Role role, float size, float x, float y, float width, Vector4 c, float pitch, float q, int lines = 0)
    { var b = T.Set(s, role, size, width, lines); if (q > 0) E.Quad(Fx.Photo, x - Words.Pad, y - Words.Pad, b.TexW, b.TexH, c, new(q, 0, 0, 0), new(b.TexW, b.TexH, 0, 3), new(pitch, 0, 0, 0), tex: b.View); return b; }
    void Veil(float a0, float a1, float spread, float cx, float cy, bool linear)
        => E.Quad(Fx.Photo, -60, -60, W + 120, H + 120, new(.006f, .010f, .020f, 1), new(a0, a1, spread, 0), new(W + 120, H + 120, 0, 4), new(0, cx, cy, linear ? 1 : 0));
    void Glow(GuidePicture? p, float al) { if (p != null && al > 0 && T.Picture(p.Image, 470, 620, .2f) is { } v) E.Quad(Fx.Photo, -60, -60, W + 120, H + 120, Tone.Ice, new(al, .60f, 0, 0), new(W + 120, H + 120, 0, 2), tex: v); }

    protected override void Paint()
    {
        _base = E.World; var dt = _clock < 0 ? .016f : Math.Clamp(E.Time - _clock, 0, .05f); _clock = E.Time; _pos.Step(dt); _lit.Step(dt);
        var was = _spot; switch (Style) { case "wall": Wall(); break; case "file": File(); break; default: Reel(); break; }
        if (Vector2.Distance(was, _spot) > 6) Moved?.Invoke();
        E.World = _base;
        var credit = PicOf(Tab)?.Credit; var src = string.Join(".  ", new[] { Source, credit }.Where(s => !string.IsNullOrWhiteSpace(s))); if (src.Length > 0) Text(src, Role.Body, 12, 60, H - 30, W * .6f, Tone.Faint.Al(.8f), .5f, 1);
    }

    // ================================================================================================= the reel
    const float CW = 470, CH = 620;
    void Reel()
    {
        float cx = W / 2, top = 58; int n = Math.Max(1, G.Tabs.Length);
        // the screen takes the colour of the chapter in front, and blends to the next one when the reel turns
        var turn = _from >= 0 ? Mo.Sat((Age - _since) / .7f) : 1; if (turn < 1) Glow(PicOf(_from), .94f * Show(-.4f, .6f)); Glow(PicOf(Tab), .94f * Show(-.4f, .6f) * Mo.Ease(turn)); Veil(.06f, .84f, .95f, .5f, .40f, false);
        foreach (var i in Enumerable.Range(0, n).Where(i => MathF.Abs(i - _pos.V) < 3.2f).OrderByDescending(i => MathF.Abs(i - _pos.V))) ReelCard(i, i - _pos.V, cx, top);
        At(Matrix4x4.Identity);

        // what this chapter says, as a subtitle: its first part bright, the rest quieter
        var cards = CardsOf(Tab); float sub = 44; var line = Card >= 0 && Card < cards.Length ? Said(cards[Card]) : cards.FirstOrDefault(c => !Short(c))?.Text ?? G.Line ?? ""; float sy = top + CH + 52, sq = Show(-.05f, .5f);
        if (line.Length > 0)
        {
            if (line.Length > 150) line = line[..(line.LastIndexOf(' ', 146) is > 40 and var cutAt ? cutAt : 146)] + "…";
            var cut = line.IndexOfAny([',', ';', '—', ':']); string a = cut > 8 && cut < line.Length - 8 ? line[..(cut + 1)] + " " : line, b = cut > 8 && cut < line.Length - 8 ? line[(cut + 1)..].TrimStart() : "";
            float wa = T.Set(a, Role.Body, 34, 4000, 1).W, wb = b.Length > 0 ? T.Set(b, Role.Body, 34, 4000, 1).W : 0;
            if (wa + wb < W - 380) { float x0 = cx - (wa + wb) / 2; Text(a, Role.Body, 34, x0, sy, wa + 4, Tone.Ice, -.05f, 1, -2); if (b.Length > 0) Text(b, Role.Body, 34, x0 + wa, sy, wb + 4, new(.52f, .58f, .66f, 1), .05f, 1, -2); }
            else sub = Text(line, Role.Body, 29, 190, sy - 6, W - 380, Tone.Ice, -.05f, 2, -2, center: true).H;
        }
        _spot = new(cx - CW / 2 - 34, top + CH - 70);   // beside the card in front, never on the words

        // the key facts in a row of glass
        var facts = cards.Select((c, j) => (T: Tab, C: j, c)).Where(f => Short(f.c)).ToList(); if (facts.Count < 3) facts = [.. facts, .. G.Tabs.SelectMany((t, ti) => t.Cards.Select((c, j) => (T: ti, C: j, c))).Where(f => Short(f.c) && f.T != Tab)];
        var row = facts.Take(5).Select(f => (f, Wd: MathF.Max(T.Set(f.c.Label.ToUpperInvariant(), Role.Label, 12.5f, 400, 1).W, T.Set(f.c.Text, Role.Body, 18, 330, 1).W) + 44)).ToList();
        float all = row.Sum(r => r.Wd) + MathF.Max(0, row.Count - 1) * 16, fx = cx - all / 2, fy = sy + MathF.Max(76, sub + 30);
        for (int j = 0; j < row.Count; j++)
        {
            var ((t, c, card), wd) = row[j]; var lit = LitCard(t, c) ? _lit.V : 0; var q = Show(.05f + j * .06f, .45f); if (q <= 0) { fx += wd + 16; continue; } var k = E.Alpha; E.Alpha *= q; var h = Hit($"at.{t}.{c}", fx, fy, wd, 70, Matrix4x4.Identity); var hot = Over(h) ? 1 : 0;
            Box(fx, fy + (1 - Mo.Out(q)) * 12, wd, 70, 16, Vector4.Lerp(new(.75f, .82f, .9f, 1), Accent, lit), 0, glow: .55f * lit, dark: .55f, density: .55f + .15f * hot, hair: .20f + .5f * lit);
            Text(card.Label.ToUpperInvariant(), Role.Label, 12.5f, fx + 22, fy + 12, wd - 30, lit > .5f ? Lit : new(.62f, .69f, .78f, 1), .1f + j * .06f, 1, -3); Text(card.Text, Role.Body, 18, fx + 22, fy + 35, wd - 30, Tone.Ice, .14f + j * .06f, 1, -3);
            if (lit > .5f) _spot = new(fx + wd + 18, fy + 35); E.Alpha = k; fx += wd + 16;
        }

        // the chapters, with the one in front marked
        if (G.Tabs.Length > 1)
        {
            float bw = MathF.Min(760, 150 * G.Tabs.Length), sw = (bw - (G.Tabs.Length - 1) * 10) / G.Tabs.Length, bx = cx - bw / 2, by = fy + (row.Count > 0 ? 108 : 20);
            for (int i = 0; i < G.Tabs.Length; i++)
            {
                float x = bx + i * (sw + 10); var h = Hit($"tab.{i}", x, by - 12, sw, 46, Matrix4x4.Identity); var hot = Over(h); var on = i == Tab; var q = Show(.15f + i * .05f, .4f);
                var c = on ? Tone.Ice : i < Tab ? new Vector4(.66f, .73f, .80f, 1) : hot ? new Vector4(.78f, .84f, .9f, 1) : new Vector4(.44f, .50f, .57f, 1);
                Line(x, by, x + sw, by, 3, (on ? Accent : i < Tab ? Accent.Al(.45f) : new Vector4(1, 1, 1, .16f)).Al(q), on ? .5f : 0, q);
                Text($"{i + 1:00} {G.Tabs[i].Name.ToUpperInvariant()}", Role.Label, 12, x, by + 12, sw, c, .2f + i * .05f, 1);
            }
        }
    }
    void ReelCard(int i, float f, float cx, float top)
    {
        float a = MathF.Abs(f), sg = MathF.Sign(f), off = Seg(a, 0, 470, 860, 1190), dz = Seg(a, 0, 180, 420, 720), rot = Seg(a, 0, 24, 34, 40) * MathF.PI / 180, al = a < 2 ? 1 : Seg(a, 1, 1, 1, 0), dim = Seg(a, 1, .78f, .52f, .3f), sc = Mo.Mix(1, 420f / 470, MathF.Min(1, a));
        var q = Show(-.25f + MathF.Min(a, 2) * .10f, .6f); al *= q; if (al < .01f) return; bool mid = a < .5f;
        var m = Matrix4x4.CreateTranslation(-CW / 2, -CH / 2, 0) * Matrix4x4.CreateScale(sc) * Matrix4x4.CreateRotationY(sg * rot) * Matrix4x4.CreateTranslation(cx + sg * off, top + CH / 2 + MathF.Min(a, 1) * 22 + (1 - Mo.Out(q)) * 46, dz);
        At(m); var k = E.Alpha; E.Alpha *= al;
        if (PicOf(i) is { } p) Photo(p.Image, 0, 0, CW, CH, 30, .92f, mid ? .34f : .20f, 1, (int)CW, (int)CH, dim);
        else { Box(0, 0, CW, CH, 30, Accent, 0, dark: .7f, density: .94f); Dots($"{i + 1:00}", Role.Display, 200, 60, 120, CW - 120, Accent.Al(.7f), 7, 1, 1); }
        if (!mid) { var h = Hit($"tab.{i}", 0, 0, CW, CH, m); if (Over(h)) Box(0, 0, CW, CH, 30, Tone.Ice, 1, density: 0, hair: .6f); }
        // its number, its year, its name
        E.Alpha *= Mo.Mix(.55f, 1, dim); Box(27, 27, 38, 38, 19, Vector4.Lerp(new(.10f, .47f, .98f, 1), new(.48f, .25f, .92f, 1), E.Crimson), glow: .25f); Text($"{i + 1:00}", Role.Label, 13, 27, 37, 38, Tone.Ice, -.1f, 1, -3, center: true);
        var year = CardsOf(i).Select(c => Year.Match(c.Text)).FirstOrDefault(x => x.Success)?.Value; if (year != null) { var ys = mid ? 40 : 28; var yw = T.Set(year, Role.Numeral, ys, 200, 1).W; Box(CW - 30 - yw - 14, 22, yw + 28, ys * 1.25f + 10, 14, new(.02f, .04f, .08f, .42f)); Text(year, Role.Numeral, ys, CW - 230, 24, 200, Tone.Ice.Al(.95f), -.05f, 1, -3, right: true); }
        var title = i == 0 && G.Title.Length > 0 ? G.Title : TabName(i); float ts = mid ? (title.Length > 22 ? 36 : 46) : 27; var pills = new List<string>();
        if (mid) { if (i == 0 && G.Tabs.Length > 0) pills.Add(TabName(0)); else if (CardsOf(i).FirstOrDefault(Short) is { } c0) pills.Add($"{c0.Label} · {c0.Text}"); if (G.Tabs.Length > 1) pills.Add($"{G.Tabs.Length} chapters"); }
        else if (CardsOf(i).FirstOrDefault(Short) is { } c1) pills.Add($"{c1.Label} · {c1.Text}");
        var tb = T.Set(title, Role.Display, ts, CW - 60, 2); float ty = CH - 28 - (pills.Count > 0 ? 44 : 0) - tb.H; Text(title, Role.Display, ts, 30, ty, CW - 60, Tone.Ice, -.1f, 2, -3);
        float px = 30; foreach (var s in pills) { var t = s.Length > 34 ? s[..32] + "…" : s; var pw = T.Set(t, Role.Body, 14, 400, 1).W + 24; if (px + pw > CW - 24) break; Box(px, CH - 66, pw, 32, 10, new(1, 1, 1, .15f), 1); Text(t, Role.Body, 14, px + 12, CH - 60, pw, new(.92f, .95f, .98f, 1), -.05f, 1, -4); px += pw + 8; }
        E.Alpha = k;
    }

    // ================================================================================================= the wall
    sealed record Tile(int Kind, int T, int C, GuidePicture? Pic, string Head, GuideCard? Card);
    List<Tile> Tiles()
    {
        List<Tile> From(int start)
        {
            var l = new List<Tile>(); int pi = 0, made = 0; if (G.Pictures.Length > 0) l.Add(new(1, -1, -1, G.Pictures[pi++], start == 0 ? "PORTRAIT" : "PICTURE", null));
            for (int t = start; t < G.Tabs.Length && l.Count < 8; t++) for (int c = 0; c < G.Tabs[t].Cards.Length && l.Count < 8; c++)
            {
                var card = G.Tabs[t].Cards[c]; l.Add(new(0, t, c, null, (card.Label.Length > 0 ? card.Label : G.Tabs[t].Name).ToUpperInvariant(), card));
                if (++made % 3 == 2 && pi < G.Pictures.Length && l.Count < 8) l.Add(new(1, -1, -1, G.Pictures[pi++], "PICTURE", null));
            }
            l.Add(new(2, -1, -1, null, "", null)); return l;
        }
        var all = From(0); return G.Tabs.Length == 0 || all.Any(x => x.T == Tab) ? all : From(Tab);
    }
    void Wall()
    {
        Veil(.94f, .52f, 0, 0, 0, true); var tiles = Tiles(); float hx = 96;
        Text($"AIZEN · EXPLAINS · {tiles.Count:00} TILES", Role.Label, 14, hx, 150, 600, new(.45f, .52f, .60f, 1), -.2f, 1);
        var name = G.Title.ToUpperInvariant(); var longest = name.Split(' ').OrderByDescending(x => x.Length).FirstOrDefault() ?? name; var lw = T.Set(longest, Role.Display, 112, 4000, 1).W; var size = MathF.Max(48, MathF.Floor(MathF.Min(112, 112 * 600 / MathF.Max(1, lw)) / 8) * 8);
        var nb = Dots(name, Role.Display, size, hx, 190, 640, Tone.Ice, size >= 80 ? 5 : 4, Show(-.25f, 1.3f), 3); float y = 190 + nb.H + 36;
        if (!string.IsNullOrWhiteSpace(G.Line)) y += Text(G.Line!, Role.Body, 21, hx, y, 600, new(.62f, .69f, .77f, 1), -.05f, 4).H + 28;
        var now = tiles.FindIndex(t => LitCard(t.T, t.C)); var state = now >= 0 ? $"READING TILE {now + 1:00} · {tiles[now].Head}" : Talking ? "SPEAKING" : $"{G.Tabs.Length} CHAPTERS · CLICK A TILE";
        Dot(hx + 4, y + 10, 4.5f, Accent, .7f, -2); Text(state, Role.Label, 15, hx + 20, y, 620, new(.81f, .91f, 1, 1), .1f, 1);

        // the wall itself: three across, leaning away to the right
        const float TW = 317, TH = 246, Gp = 24; int rows = (tiles.Count + 2) / 3; float x0 = 790, wy = (H - (rows * TH + (rows - 1) * Gp)) / 2 - 8;
        var lean = About(x0 + 3 * TW + 2 * Gp, H / 2, Matrix4x4.CreateRotationY(-13 * MathF.PI / 180) * Matrix4x4.CreateRotationX(4 * MathF.PI / 180));
        for (int j = 0; j < tiles.Count; j++)
        {
            var tl = tiles[j]; float x = x0 + j % 3 * (TW + Gp), ty = wy + j / 3 * (TH + Gp); var q = Show(-.15f + j * .06f, .5f); if (q <= 0) continue; var lit = LitCard(tl.T, tl.C) ? _lit.V : 0;
            At(lean * Matrix4x4.CreateTranslation(0, (1 - Mo.Out(q)) * 34, (1 - Mo.Out(q)) * 60)); var k = E.Alpha; E.Alpha *= Mo.Out(q); var hot = tl.Kind == 0 && Over(Hit($"at.{tl.T}.{tl.C}", x, ty, TW, TH, lean));
            Box(x, ty, TW, TH, 26, lit > 0 ? Accent : new(.7f, .76f, .84f, 1), 0, glow: .9f * lit, dark: 1, density: .95f, hair: .10f + .12f * (hot ? 1 : 0) + .6f * lit, top: .16f);
            Text($"{j + 1:00}", Role.Label, 13, x + 24, ty + 20, 40, new(.48f, .54f, .62f, 1), -.1f + j * .06f, 1, -2); Text(tl.Kind == 2 ? Talking ? "NOW SPEAKING" : "AIZEN" : tl.Head, Role.Label, 13.5f, x + 58, ty + 20, TW - 90, new(.87f, .91f, .95f, 1), -.08f + j * .06f, 1, -2);
            var foot = new Vector4(.50f, .57f, .65f, 1); var dq = Mo.Sat((Age - Cue.Glass - j * .06f + .1f) / .9f);
            if (tl.Kind == 1 && tl.Pic != null)
            {
                DotPhoto(tl.Pic.Image, x + 24, ty + 54, TW - 48, TH - 108, dq, 4.2f, Tone.Ice); var cap = tl.Pic.Line.Length > 0 ? tl.Pic.Line : tl.Pic.Credit;
                Text(cap.ToUpperInvariant(), Role.Label, 12, x + 24, ty + TH - 36, TW - 48, foot, .1f, 1, -2);
            }
            else if (tl.Kind == 2)
            {
                E.Quad(Fx.Photo, x + 24, ty + 66, TW - 48, 104, Accent, new(Talking ? 1 : .35f, 0, 0, 0), new(TW - 48, 104, 0, 6), new(6, 0, 0, 0));
                Text("AIZEN", Role.Label, 12.5f, x + 24, ty + TH - 36, 120, foot, .1f, 1, -2); if (Talking) { Dot(x + TW - 86, ty + TH - 28, 3, Accent, .4f, -2); Text("LIVE", Role.Label, 12.5f, x + TW - 76, ty + TH - 36, 60, Accent, .1f, 1, -2); }
            }
            else if (tl.Card is { } c)
            {
                var vc = Vector4.Lerp(Tone.Ice, Lit, lit);
                if (Short(c) && c.Text.Length <= 9) Dots(c.Text, Role.Display, c.Text.Length <= 6 ? 64 : 52, x + 24, ty + 62, TW - 40, vc, 4, dq, 1);
                else if (Short(c)) Text(c.Text, Role.Title, 22, x + 24, ty + 60, TW - 48, vc, j * .06f, 4, -2);
                else Text(c.Text, Role.Body, 15.5f, x + 24, ty + 56, TW - 48, vc.Al(.9f), j * .06f, 7, -2);
                Text(TabName(tl.T).ToUpperInvariant(), Role.Label, 12, x + 24, ty + TH - 36, TW - 120, foot, .1f, 1, -2); Text($"{tl.C + 1} / {CardsOf(tl.T).Length}", Role.Label, 12.5f, x + TW - 104, ty + TH - 36, 80, Accent, .12f, 1, -2, right: true);
                if (lit > .5f) _spot = Mark(x + TW + 14, ty + TH * .45f, lean);
            }
            E.Alpha = k;
        }
        At(Matrix4x4.Identity);
    }

    // ================================================================================================= the case file
    void File()
    {
        Veil(.88f, .40f, 0, 0, 0, true); float fx = 150, fy = 230, FW = 860, FH = 640; var folder = Turn(fx + FW / 2, fy + FH / 2, -2.2f); var q0 = Show(-.3f, .6f);
        At(folder * Matrix4x4.CreateTranslation(0, (1 - Mo.Out(q0)) * 40, 0)); var back = new Vector4(.125f, .141f, .169f, 1);
        Box(fx, fy + 60, FW, FH - 60, 34, back); Box(fx, fy, 352, 110, 30, back); Text("FILE · " + G.Title.ToUpperInvariant(), Role.Label, 14, fx + 38, fy + 22, 300, new(.60f, .65f, .71f, 1), -.2f, 1);
        At(Turn(fx + 670, fy + 200, 5) * folder); Box(fx + 520, fy + 92, 300, 220, 8, new(.97f, .97f, .96f, 1));
        (float X, float Y, float W, float H, float D)[] spots = [(120, 62, 240, 300, -7), (345, 48, 220, 280, 3), (555, 72, 220, 270, 9)];
        for (int j = 0; j < Math.Min(3, G.Pictures.Length); j++)
        {
            var (px, py, pw, ph, d) = spots[j]; px += fx; py += fy; var q = Show(-.15f + j * .1f, .55f); if (q <= 0) continue; var lift = (1 - Mo.Out(q)) * 60;
            At(Turn(px + pw / 2, py + ph / 2, d) * Matrix4x4.CreateTranslation(0, lift, 0) * folder); var p = G.Pictures[j];
            Box(px, py, pw, ph, 4, new(.95f, .94f, .91f, 1)); Photo(p.Image, px + 12, py + 12, pw - 24, ph - 58, 2, 0, 0, 1, (int)(pw - 24), (int)(ph - 58));
            var cap = (p.Line.Length > 0 ? p.Line : p.Credit).ToUpperInvariant(); Text(cap, Role.Label, 11.5f, px + 14, py + ph - 36, pw - 28, new(.24f, .24f, .25f, 1), .05f + j * .1f, 1, -2);
        }
        // the front of the folder
        At(folder); var tab0 = CardsOf(0); var shorts = tab0.Where(Short).ToList(); float ff = fy + 230;
        Box(fx, ff, FW, FH - 230, 32, new(.55f, .62f, .72f, 1), 0, dark: .80f, density: .99f, hair: .26f, top: .4f);
        if (shorts.Count > 0) { var s0 = $"{shorts[0].Label} {shorts[0].Text}"; if (s0.Length > 40) s0 = s0[..38] + "…"; var dw = T.Set(s0, Role.Body, 17, 500, 1).W + 44; Box(fx + FW - 36 - dw, ff - 26, dw, 50, 25, new(.23f, .25f, .29f, 1), glow: .2f); Text(s0, Role.Body, 17, fx + FW - 36 - dw + 22, ff - 14, dw, Tone.Ice, .05f, 1, -3); }
        float ty = ff + 40; ty += Text(G.Title, Role.Display, G.Title.Length > 20 ? 46 : 60, fx + 46, ty, FW - 100, Tone.Ice, -.05f, 1, -2).H + 2;
        if (!string.IsNullOrWhiteSpace(G.Line)) ty += Text(G.Line!, Role.Body, 19, fx + 48, ty, FW - 100, new(.66f, .71f, .77f, 1), 0, 1, -2).H;
        float cxo = fx + 48; ty += 26; var firstCol = true; foreach (var c in shorts.Skip(1).Take(3))
        {
            var v = c.Text.Length > 22 ? c.Text[..20] + "…" : c.Text; var cw = MathF.Max(T.Set(c.Label, Role.Body, 15, 300, 1).W, T.Set(v, Role.Title, 21, 400, 1).W); if (cxo + cw > fx + FW - 40) break;
            Text(c.Label, Role.Body, 15, cxo, ty, cw + 4, new(.56f, .61f, .68f, 1), .05f, 1, -2); Text(v, Role.Title, 21, cxo, ty + 22, cw + 4, Tone.Ice, .08f, 1, -2); if (!firstCol) Line(cxo - 19, ty + 2, cxo - 19, ty + 52, 1, new(.30f, .34f, .40f, 1)); firstCol = false; cxo += cw + 38;
        }
        if (tab0.FirstOrDefault(c => !Short(c)) is { } para) Text(para.Text, Role.Body, 17.5f, fx + 48, ty + 80, FW - 110, new(.60f, .66f, .73f, 1), .12f, 3, -2);

        // the index card for this chapter, with the ones before it behind
        if (G.Tabs.Length == 0) { At(Matrix4x4.Identity); return; }
        var cards = CardsOf(Tab); var shown = cards.Take(5).ToArray(); float ix = 1130, iy = 300, IW = 600; var hs = shown.Select(c => T.Set(Said(c), Role.Body, 18.5f, 460, 3).H).ToArray(); float IH = MathF.Max(430, 156 + hs.Sum(h => h + 34) + 20);
        var ink = new Vector4(.063f, .075f, .090f, 1); var sl = _from >= 0 ? Mo.Out((Age - _since) / .5f) : 1; var qi = Show(-.1f, .55f);
        At(Turn(ix + IW / 2, iy + IH / 2, 4) * Matrix4x4.CreateTranslation(70, -60, 0)); Box(ix, iy + 62, IW, IH - 62, 34, ink.Al(.45f * qi)); At(Turn(ix + IW / 2, iy + IH / 2, 2) * Matrix4x4.CreateTranslation(36, -30, 0)); Box(ix, iy + 62, IW, IH - 62, 34, ink.Al(.7f * qi));
        var front = Matrix4x4.CreateTranslation((1 - sl) * 110 + (1 - Mo.Out(qi)) * 60, 0, 0); At(front); var k = E.Alpha; E.Alpha *= sl * qi;
        Box(ix, iy + 62, IW, IH - 62, 34, ink); Box(ix, iy, 434, 124, 34, ink);
        var pill = TabName(Tab).ToUpperInvariant(); var plw = T.Set(pill, Role.Label, 14.5f, 300, 1).W + 56; Box(ix + IW - plw + 10, iy - 4, plw, 48, 24, new(.114f, .129f, .157f, 1)); Box(ix + IW - plw + 32, iy + 15, 10, 10, 3, Accent, glow: .5f); Text(pill, Role.Label, 14.5f, ix + IW - plw + 52, iy + 8, plw - 50, Tone.Ice, 0, 1, -3);
        Text($"Index card {Tab + 1} of {G.Tabs.Length}", Role.Body, 15, ix + 38, iy + 38, 360, new(.49f, .54f, .60f, 1), 0, 1, -2); Text(TabName(Tab), Role.Display, 34, ix + 38, iy + 64, 400, Tone.Ice, .02f, 1, -2);
        float ry = iy + 140; for (int c = 0; c < shown.Length; c++)
        {
            var lit = LitCard(Tab, c) ? _lit.V : 0; var h = Hit($"at.{Tab}.{c}", ix + 20, ry - 10, IW - 40, hs[c] + 30, front); var hot = Over(h);
            Text($"{c + 1}", Role.Numeral, 32, ix + 38, ry - 8, 40, Vector4.Lerp(Accent, Lit, lit), .05f + c * .05f, 1, -2); Text(Said(shown[c]), Role.Body, 18.5f, ix + 88, ry, 460, Tone.Ice.Al(lit > .5f || hot ? 1 : .84f), .08f + c * .05f, 3, -2);
            if (c < shown.Length - 1 || lit > 0) Line(ix + 38, ry + hs[c] + 18, ix + IW - 38, ry + hs[c] + 18, 1, Vector4.Lerp(new(1, 1, 1, .08f), Accent.Al(.7f), lit), .4f * lit);
            if (lit > .5f) _spot = Mark(ix + IW + 16, ry + hs[c] / 2, front); ry += hs[c] + 34;
        }
        E.Alpha = k; At(Matrix4x4.Identity);
        // one bright way on, and a quiet way back
        float by = iy + IH + 44; var qb = Show(.2f, .45f); if (qb <= 0) return; var kb = E.Alpha; E.Alpha *= qb;
        int nx = Tab + 1 < G.Tabs.Length ? Tab + 1 : 0; var label = nx == 0 ? "Back to the start ↺" : $"Next: {TabName(nx)} →"; if (label.Length > 30) label = label[..28] + "…"; var bw = T.Set(label, Role.Title, 19, 400, 1).W + 72; var bh = Hit($"tab.{nx}", ix + 110, by, bw, 62, Matrix4x4.Identity);
        Box(ix + 110, by, bw, 62, 31, new(.25f, .69f, 1, 1), 1, glow: Over(bh) ? 1.1f : .75f, sweep: 1); Text(label, Role.Title, 19, ix + 146, by + 17, bw, new(.01f, .07f, .11f, 1), .25f, 1, -3);
        if (Tab > 0) { var gw = T.Set("← Previous", Role.Title, 17, 300, 1).W + 64; var gh = Hit($"tab.{Tab - 1}", ix + 130 + bw, by + 1, gw, 60, Matrix4x4.Identity); Box(ix + 130 + bw, by + 1, gw, 60, 30, new(.5f, .6f, .72f, 1), 0, dark: .9f, density: .8f, hair: Over(gh) ? .6f : .3f); Text("← Previous", Role.Title, 17, ix + 162 + bw, by + 19, gw, new(.84f, .89f, .94f, 1), .3f, 1, -3); }
        E.Alpha = kb;
    }
}
