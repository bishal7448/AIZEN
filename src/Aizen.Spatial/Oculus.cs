using System.Numerics;
using Aizen.Core;
using Aizen.Shell;
using Vortice.Direct3D11;

namespace Aizen.Spatial;

public enum State { Ambient, Listening, Thinking, Speaking }

/// <summary>
/// The eye, in two identities drawn for this project: AIZEN, blue, calm and slow, and EREN, violet, sharper and quicker. EREN takes over only
/// while long reasoning is really running or while the owner has asked for it. When AIZEN called it in, the two stand side by side and the one
/// doing the talking or the thinking is lit. It is small while you work and turns to you when you speak. It never decides any of that itself.
/// </summary>
public sealed class Oculus(Engine e)
{
    static readonly (float A, float B)[] Parts = [(-20, 88), (100, 172), (184, 328)]; static readonly float[] DeepTurn = [38, -318, 41];
    public Spring X = new(0, 7.5f, .92f), Y = new(0, 7.5f, .92f), R = new(26, 8.5f, .9f); Spring _pupil = new(.36f, 13, .7f), _voice = new(0, 10, .9f), _ign = new(0, 9, 1), _work = new(0, 5, 1), _look = new(0, 5, .9f), _lookY = new(0, 5, .9f);
    Spring _grey = new(0, 5, 1), _duo = new(0, 6, .92f), _lead = new(1, 7, 1), _tight = new(0, 9, .9f);
    public State State { get; private set; } = State.Ambient; public bool Deep { get; private set; } public bool Built { get; private set; } public bool Still, Parked;   // Parked: nothing is happening, so the changed eye holds still too
    float _boot = -1, _deep = -1, _relax = -1, _turn, _run, _spin, _breath, _drift, _rip = -1; public float Level; public bool Mine;   // Mine: the level is the assistant's voice rather than the owner's
    /// <summary>Off: the core isn't connected, so the eye is grey and still. Duo: a change now brings EREN in beside AIZEN rather than in its place.</summary>
    public bool Off, Duo;
    /// <summary>Only the idle breath needs new frames, so they may come slower.</summary>
    public bool Breathing => !Off && !Parked;
    /// <summary>Set by whoever plays the sound; motion takes its time from what has been heard.</summary>
    public Func<double>? BootClock, DeepClock; public event Action<string>? Reached; readonly HashSet<string> _sent = [];
    void Fire(string s) { if (_sent.Add(s)) Reached?.Invoke(s); }
    void Ripple() { if (!Still && !Off) _rip = 0; }

    public void Boot(Func<double>? clock) { BootClock = clock; _boot = 0; Built = false; Deep = false; _deep = _relax = -1; _sent.Clear(); _ign.Jump(0); if (Still) { _boot = -1; Built = true; _ign.Jump(1); Fire("ignite"); Fire("travel"); Fire("ready"); } }
    public void Skip() { if (_boot >= 0) { _boot = -1; Built = true; _ign.Jump(1); Fire("ignite"); Fire("travel"); Fire("ready"); } }
    public void Set(State s) { if (s != State.Ambient && State == State.Ambient) Ripple(); State = s; _pupil.To = s switch { State.Listening => .44f, State.Thinking => .28f, State.Speaking => .34f, _ => .36f }; _voice.To = s is State.Listening or State.Speaking ? 1 : 0; _work.To = s == State.Thinking ? 1 : 0; Mine = s == State.Speaking; _lead.To = s is State.Listening or State.Speaking ? 0 : 1; _tight.To = s == State.Listening ? 1 : 0; }
    public void Deepen(Func<double>? clock) { if (Deep) return; Skip(); Deep = true; DeepClock = clock; _deep = Still ? Cue.DeepEnd : 0; _relax = -1; _sent.Remove("deep"); _sent.Remove("set"); Ripple(); }
    public void Relax() { if (!Deep) return; Deep = false; _deep = -1; _relax = Still ? Cue.RelaxEnd : 0; }
    public bool Hud; public void Look(float x, float y) { _look.To = Math.Clamp(x, -1, 1); _lookY.To = Math.Clamp(y, -1, 1); }
    public bool Booting => _boot >= 0; public bool Changing => Deep && _deep < Cue.DeepEnd; public float Flash { get; private set; } public float Red { get; private set; }
    /// <summary>The name of the identity in front, for every place the screen names the assistant.</summary>
    public string Name => e.Crimson > .5f ? "EREN" : "AIZEN";

    /// <returns>True while anything here is still moving. The idle breath alone is reported by <see cref="Breathing"/> instead.</returns>
    public bool Step(float dt)
    {
        X.Step(dt); Y.Step(dt); R.Step(dt); _pupil.Step(dt); _voice.Step(dt); _ign.Step(dt); _work.Step(dt); _look.Step(dt); _lookY.Step(dt);
        _grey.To = Off ? 1 : 0; _duo.To = Deep && Duo ? 1 : 0; _grey.Step(dt); _duo.Step(dt); _lead.Step(dt); _tight.Step(dt);
        if (_boot >= 0) { _boot = (float)(BootClock?.Invoke() ?? _boot + dt); if (_boot >= Cue.Ignite) { _ign.To = 1; Fire("ignite"); } if (_boot >= Cue.Travel) Fire("travel"); if (_boot >= Cue.Dock) { _boot = -1; Built = true; Fire("ready"); } }
        if (_deep >= 0) { _deep = (float)(DeepClock?.Invoke() ?? _deep + dt); if (_deep >= Cue.Peak) Fire("deep"); if (_deep >= Cue.DeepEnd) { _deep = Cue.DeepEnd; DeepClock = null; Fire("set"); } }
        if (_relax >= 0 && (_relax += dt) > Cue.RelaxEnd) _relax = -1;
        var live = !Off && (State != State.Ambient || Deep && !Parked || Hud); if (!Still && live) { _turn += dt * (Deep ? .16f : .05f + .25f * _work.V); _run += dt * (.35f + .25f * _work.V); }
        // AIZEN breathes once in four seconds and its arcs go round in twenty-four; EREN is quicker. Thinking spins the arcs 2.5 times as fast.
        var eren = Red * (1 - _duo.V); if (!Off) { _breath = (_breath + dt / Mo.Mix(4f, 2.8f, eren)) % 1; if (!Still) { _spin = (_spin + dt * MathF.Tau / 24 * (State == State.Thinking ? 2.5f : 1) * (1 + .6f * eren)) % (5 * MathF.Tau); _drift += dt; } }
        if (_rip >= 0 && (_rip += dt) > .6f) _rip = -1;
        return _boot >= 0 || Changing || _relax >= 0 || _rip >= 0 || live || !(X.Still && Y.Still && R.Still && _pupil.Still && _voice.Still && _ign.Still && _work.Still && _look.Still && _lookY.Still && _grey.Still && _duo.Still && _lead.Still && _tight.Still);
    }

    public (float X, float Y) Gaze => (_look.V * .36f, _lookY.V * .30f); public float Turn => _turn;
    static Vtx[] Unit() => [new(new(0, -.5f, 0), -Vector3.UnitZ, new(0, 0)), new(new(1, -.5f, 0), -Vector3.UnitZ, new(1, 0)), new(new(0, .5f, 0), -Vector3.UnitZ, new(0, 1)), new(new(0, .5f, 0), -Vector3.UnitZ, new(0, 1)), new(new(1, -.5f, 0), -Vector3.UnitZ, new(1, 0)), new(new(1, .5f, 0), -Vector3.UnitZ, new(1, 1))];
    static float Hash(float x) { var v = MathF.Sin(x * 12.9898f) * 43758.547f; return v - MathF.Floor(v); }

    public void Draw()
    {
        if (_boot >= 0 && _boot < .02f) return;
        float back = _relax < 0 ? 0 : 1 - Mo.Ease(_relax / Cue.RelaxLock), flood = _deep >= 0 ? Mo.Sat((_deep - Cue.Unlock) / .62f) : Mo.Sat(back * 1.6f), duo = _duo.V;
        e.Sweep = 9; e.Crimson = Red = flood * Mo.Mix(1, _lead.V, duo);
        if (Wall is { } w) { if (!Below) OnWall(w); if (Hud) return; }   // outside the cockpit the two on the picture run beside the small eye
        if (duo < .005f) { One(flood, 1, true, back); return; }
        // Side by side: AIZEN on the left, EREN on the right. The one speaking or thinking is lit; the other dims to 40 %.
        var keep = e.World; var ka = e.Alpha; float sc = 1 - .50f * duo, off = R.V * .80f * duo;
        Matrix4x4 At(float dx) => Matrix4x4.CreateTranslation(-X.V, -Y.V, 0) * Matrix4x4.CreateScale(sc) * Matrix4x4.CreateTranslation(X.V + dx, Y.V, 0) * keep;
        e.World = At(-off); One(0, Mo.Mix(1, .4f, _lead.V * flood), false, 0);
        e.World = At(off); e.Alpha = ka * Mo.Sat(flood * 1.5f); One(1, Mo.Mix(.4f, 1, _lead.V), true, back);
        e.World = keep; e.Alpha = ka;
    }

    /// <param name="id">0 AIZEN, 1 EREN.</param><param name="k">How strongly it is lit.</param><param name="deep">Whether the change itself is drawn on this eye.</param>
    void One(float id, float k, bool deep, float back)
    {
        float r = R.V, t = _boot, d = deep ? _deep : -1; if (!deep) back = 0; bool boot = t >= 0, small = r < 40; float s = r / 100;
        // Where the change has got to. Going back is the same path, faster.
        float open = d >= 0 ? Mo.Out((d - Cue.Unlock) / .5f) : back, run = Mo.Sat((d - Cue.Spin) / (Cue.Peak - Cue.Spin)), turn = d >= 0 ? 2 * MathF.Pow(run, 2.2f) : 1 - back;
        float flash = d >= Cue.Peak ? MathF.Exp(-(d - Cue.Peak) / .22f) : d > Cue.Spin ? .30f * run * run : 0; if (d >= 0) foreach (var c in Cue.DeepCage) if (d > c) flash = MathF.Max(flash, .28f * MathF.Exp(-(d - c) / .10f)); if (boot && t >= Cue.Ignite) flash = MathF.Max(flash, MathF.Exp(-(t - Cue.Ignite) / .16f)); if (deep) Flash = flash;
        float knock = 0; if (boot) foreach (var (c, i) in Cue.Cage.Concat(Cue.Gimbal).Append(Cue.Lens).Select((c, i) => (c, i))) knock += Mo.Knock(t, c) * (i % 2 == 0 ? 1 : -1);
        if (d >= 0) { foreach (var c in Cue.DeepCage.Append(Cue.Unlock)) knock += Mo.Knock(d, c) * .7f; knock += Mo.Knock(d, Cue.Peak) * 1.8f; } if (_relax >= 0 && deep) knock += Mo.Knock(_relax, Cue.RelaxLock); if (Still) knock = 0;

        float g = _grey.V, br = .5f - .5f * MathF.Cos(_breath * MathF.Tau), pulse = Level * _voice.V, tg = 1 - .05f * _tight.V; if (Still) br = .5f + (br - .5f) * .6f;
        Vector4 Grey(Vector4 c) => Vector4.Lerp(c, new(.56f, .60f, .66f, c.W), g);
        var tone = Grey(Vector4.Lerp(Tone.Cyan, Tone.Crimson, id)).Al(k); var pale = Grey(Vector4.Lerp(Tone.Ink, Tone.Lilac, id)).Al(k);
        var sway = Still ? 0 : MathF.Sin(_turn * 2.2f) * .07f * (State != State.Ambient || Deep ? 1 : 0);
        float gx = _look.V * .36f + sway * .5f, gy = _lookY.V * .30f; var pose = Matrix4x4.CreateScale(s) * Matrix4x4.CreateRotationY(-gx * .85f + knock * .05f) * Matrix4x4.CreateRotationX(gy * .85f + knock * .035f) * Matrix4x4.CreateTranslation(X.V + knock * 1.2f * s * 2, Y.V, knock * 14 * s);
        e.Layer(); float lit = _ign.V * (1 - .45f * g), presence = boot ? Mo.Sat(t / .35f) : 1;
        // Something for light to sit against when the desktop behind is white: deep navy for AIZEN, deep violet for EREN.
        e.Quad(Fx.Disc, X.V - r * 2.1f, Y.V - r * 2.1f, r * 4.2f, r * 4.2f, Vector4.Lerp(Vector4.Lerp(Hud ? new(.012f, .058f, .125f, 1) : Tone.Black, new(.040f, .018f, .090f, 1), id), new(.035f, .037f, .042f, 1), g).Al((small ? .85f : .96f) * presence), new(r * 2.05f, 1, 0, 0), new(r * 4.2f, 0, 0, 0));
        e.Quad(Fx.Glow, X.V - r * 2.6f, Y.V - r * 2.6f, r * 5.2f, r * 5.2f, tone.Al((.10f + .10f * br) * lit * presence + .10f * id * (1 - g) + .24f * pulse));
        if (flash > .004f) e.Quad(Fx.Glow, X.V - r * 4.2f, Y.V - r * 4.2f, r * 8.4f, r * 8.4f, tone.Al(flash * .55f));

        void Ring(float rad, float w, float start, float sweepT, Vector4 c, float glow, float z, Matrix4x4 m, float tail = 0, float ticks = 0) { if (c.W < .003f) return; rad *= tg; float q = (rad + w + 12) * 2; e.Put(Fx.Arc, e.Shape("unit", () => [new(new(-.5f, -.5f, 0), -Vector3.UnitZ, new(0, 0)), new(new(.5f, -.5f, 0), -Vector3.UnitZ, new(1, 0)), new(new(-.5f, .5f, 0), -Vector3.UnitZ, new(0, 1)), new(new(-.5f, .5f, 0), -Vector3.UnitZ, new(0, 1)), new(new(.5f, -.5f, 0), -Vector3.UnitZ, new(1, 0)), new(new(.5f, .5f, 0), -Vector3.UnitZ, new(1, 1))]), Matrix4x4.CreateScale(q, q, 1) * Matrix4x4.CreateTranslation(0, 0, z) * m * pose, c, new(rad, w, start, sweepT), new(q, glow, tail, 0), new(ticks, 0, 0, 0)); }
        void Seg(float x0, float y0, float x1, float y1, float th, Vector4 c) { float dx = x1 - x0, dy = y1 - y0, len = MathF.Sqrt(dx * dx + dy * dy), h = th + 14; e.Put(Fx.Line, e.Shape("line", Unit), Matrix4x4.CreateScale(len, h, 1) * Matrix4x4.CreateRotationZ(MathF.Atan2(dy, dx)) * Matrix4x4.CreateTranslation(x0, y0, -12) * pose, c, new(1, .25f, 0, 0), new(len, h, th, 0)); }
        Matrix4x4 I = Matrix4x4.Identity; float thin = small ? 3.2f : MathF.Max(1.1f, 1.25f / s), drift = _turn * .10f;
        void Solid(string key, Func<Vtx[]> make, Matrix4x4 m, float al = 1, float glow = 0) { if (al > .01f) e.Put(Fx.Metal, e.Shape(key, make), m * pose, Vector4.Lerp(Vector4.Lerp(new(.030f, .066f, .120f, 1), new(.066f, .036f, .120f, 1), id), new(.060f, .062f, .068f, 1), g).Al(al), new(1, .62f, glow, 0)); }

        // A faint field of points drifting slowly round the eye.
        if (!small) for (int j = 0; j < 28; j++)
        {
            float h1 = Hash(j * 3.1f + 1), h2 = Hash(j * 7.7f + 2), h3 = Hash(j * 1.3f + 5), ang = h1 * MathF.Tau + _drift * (h3 - .5f) * .14f * (1 + .6f * id), rad = (118 + 80 * h2 + 5 * MathF.Sin(_drift * .4f + j)) * s, pr = (.8f + 1.1f * h3) * MathF.Max(1, s);
            float px = X.V + MathF.Sin(ang) * rad, py = Y.V - MathF.Cos(ang) * rad; e.Quad(Fx.Disc, px - pr - 2, py - pr - 2, pr * 2 + 4, pr * 2 + 4, pale.Al((.16f + .32f * h2) * (.7f + .3f * br) * lit * presence), new(pr, 0, 0, 0), new(pr * 2 + 4, 0, 0, 0), z: 4);
        }

        // A plain seat round the lens, then a broad band in three unequal pieces. Each piece arrives from its own depth and is heard when it seats.
        float ga = boot ? Mo.Seat(t, Cue.Gimbal[0], .36f) : 1, gb = boot ? Mo.Seat(t, Cue.Gimbal[1], .36f) : 1;
        if (!small && ga > 0) { var m = Matrix4x4.CreateRotationZ((1 - ga) * 2) * Matrix4x4.CreateTranslation(0, 0, (1 - ga) * 500 - 6 * ga); Solid("seat", () => Forge.Arc(68, 76, -9, 14, 0, 360, 2.4f), m, ga); Ring(72, 1.2f, 0, 1, pale.Al(.55f * ga), 0, -9.6f, m); Ring(68.4f, thin, 0, 1, pale.Al(.9f * ga), .30f + .35f * flash, -8, m); }
        for (int i = 0; i < 3; i++)
        {
            var (a0, a1) = Parts[i]; float q = boot ? Mo.Seat(t, Cue.Cage[i], .40f) : 1; if (q <= 0) continue; float away = 1 - q, st = (a0 + 5) / 360, sw = (a1 - a0 - 10) / 360;
            var hot = boot && t > Cue.Cage[i] ? MathF.Exp(-(t - Cue.Cage[i]) / .16f) : 0; if (d > Cue.DeepCage[i]) hot = MathF.Max(hot, MathF.Exp(-(d - Cue.DeepCage[i]) / .16f));
            var m = Matrix4x4.CreateRotationY(away * (i % 2 == 0 ? 1.9f : -1.9f)) * Matrix4x4.CreateTranslation(0, 0, away * (i == 1 ? 900 : -760)) * Matrix4x4.CreateRotationZ((open * DeepTurn[i] + away * 60) * MathF.PI / 180 + drift * MathF.Tau * (i == 1 ? -1 : 1) * .5f); float rad = 86;
            if (small) Ring(rad, 11, st, sw, tone.Al(q * .85f), .1f + .9f * hot, -2, m); else { Solid("seg" + i, () => Forge.Arc(81, 94, -5, 8, a0 + 5, a1 - 5, 2.2f), Matrix4x4.CreateScale(rad * tg / 86, rad * tg / 86, 1) * Matrix4x4.CreateTranslation(0, 0, 10 + i * 8 + open * (i - 1) * 16) * m, q, .25f * hot); float zz = 4.4f + i * 8 + open * (i - 1) * 16; Ring(rad + 2, 3.4f, st + .012f, sw - .024f, tone.Al(q * (.85f + .15f * hot)), .45f + .9f * hot, zz, m); Ring(rad - 4, thin, st + .012f, sw - .024f, pale.Al(q * .7f), 0, zz, m); }
        }
        // The ball itself faces you; only what is inside it turns.
        float lens = boot ? Mo.Seat(t, Cue.Lens, .34f) : 1;
        if (lens > 0)
        {
            e.Layer(); var pupil = _pupil.V * Mo.Mix(1, .84f, id) + pulse * .05f - (d >= 0 ? .06f * Mo.Ease(d / .5f) : 0); float er = r * .70f * (1 + (1 - lens) * 2.2f);
            e.Quad(Fx.Iris, X.V - er + knock * 1.6f * s, Y.V - er, er * 2, er * 2, new((turn * MathF.Tau + _spin) % (5 * MathF.Tau), gx, gy, lens), new(lit, pupil, id, pulse), new(_turn, flash, lens, br), new(g, _tight.V, k, 0));
        }
        if (small) { if (_work.V > .01f) Ring(86, 6, _run % 1, -.2f, Tone.Ice.Al(_work.V * k), .9f, -4, I, 1); return; }
        // Outside: one full hairline with three short marks on it, and two lights that travel only while something is happening.
        if (gb > 0)
        {
            var m = Matrix4x4.CreateRotationX((1 - gb) * 2) * Matrix4x4.CreateTranslation(0, 0, (1 - gb) * 500); float o = 0; Ring(101 + o, thin * .8f, 0, 1, tone.Al(.50f * gb), 0, 2, m); Ring(105.5f + o, 3, .06f + drift, .045f, pale.Al(.95f * gb), .35f, 2, m); Ring(105.5f + o, 3, .62f + drift, .045f, pale.Al(.95f * gb), .35f, 2, m); Ring(105.5f + o, 3, .68f + drift, .015f, pale.Al(.95f * gb), .35f, 2, m);
            // four thin corner brackets, as on a sight
            var bc = pale.Al(.80f * gb); float B = 128 + o, A = 24, bt = MathF.Max(1.2f, 1.5f / s); foreach (var (sx, sy) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) }) { Seg(sx * B * tg, sy * B * tg, sx * (B - A) * tg, sy * B * tg, bt, bc); Seg(sx * B * tg, sy * B * tg, sx * B * tg, sy * (B - A) * tg, bt, bc); }
        }
        if (_work.V > .01f) { Ring(101, 2.6f, _run % 1, -.24f, pale.Al(_work.V), .9f, -7, I, 1); Ring(101, 2.6f, (_run + .5f) % 1, -.14f, pale.Al(_work.V * .8f), .9f, -7, I, 1); }
        // Waking: two or three rings run outward and fade in about 600 ms.
        if (_rip >= 0 && k > .5f) for (int j = 0; j < 3; j++) { var u = (_rip - j * .07f) / .46f; if (u is > 0 and < 1) Ring(104 + 72 * Mo.Out(u), 2.6f * (1 - u) + .5f, 0, 1, Vector4.Lerp(tone, pale, .4f).Al((1 - u) * (1 - u) * .9f), .45f, -6, I); }
        if (d > Cue.Peak && d < Cue.Peak + .7f && !Still) { var u = (d - Cue.Peak) / .7f; Ring(112 + 130 * Mo.Out(u), 3 * (1 - u) + .6f, 0, 1, tone.Al((1 - u) * (1 - u)), .5f, -10, I); }
        // Light leaves the eye in a streak when a piece seats and when the change completes.
        if (id > .2f && d >= 0) { float st = MathF.Max(flash, .13f * id); e.Quad(Fx.Flare, X.V - r * 3.6f, Y.V - r * .62f, r * 7.2f, r * .9f, tone.Al(Mo.Sat(st * 1.1f)), new(.16f + .22f * flash, -.9f, 0, 0), z: -30 * s); }
        if (_voice.V > .01f && k > .5f) { float sz = r * 4.4f; e.Quad(Fx.Voice, X.V - sz / 2, Y.V - sz / 2, sz, sz, Tone.Ice, new(r * 1.15f, r * .62f, Mine ? 0 : 1, _voice.V), new(sz, 0, 0, 0), z: 8 * s); }
    }

    /// <summary>Set while the desktop shows the owner's eye picture: AIZEN then lives in one of its eyes and EREN in the other. In the cockpit they are the only eye; elsewhere the small eye stays too.</summary>
    /// <summary>Set when the two on the picture are drawn first, under AIZEN's windows, by <see cref="Under"/>.</summary>
    public bool Below; public void Under() { if (Wall is { } w) OnWall(w); }
    public Paper? Wall; public float LitA { get; private set; } = 1; public float LitE { get; private set; } = .4f;
    /// <summary>Where each wall eye's frame opens (turns, clockwise from up), worked out from where the eye sits, for the readouts drawn by the app.</summary>
    public (float F0, float F1, float Tight) Frame(int i) => i == 0 ? _fa : _fb;
    (float, float, float) _fa, _fb;

    void OnWall(Paper w)
    {
        e.Layer(); float g = _grey.V, br = .5f - .5f * MathF.Cos(_breath * MathF.Tau), pulse = Level * _voice.V, tg = 1 - .06f * _tight.V, eren = Red; if (Still) br = .5f + (br - .5f) * .6f;
        LitA = Mo.Mix(1, .4f, eren); LitE = Mo.Mix(.4f, 1, eren); float lit = _ign.V * (1 - .45f * g), sweep = _rip >= 0 ? MathF.Max(.001f, _rip / .6f) : 0;
        float code = Off ? 0 : State switch { State.Listening => 1, State.Thinking => 2, State.Speaking => 3, _ => 0 };
        Vector4 Grey(Vector4 c) => Vector4.Lerp(c, new(.56f, .60f, .66f, c.W), g);
        void Seg(float x0, float y0, float x1, float y1, float th, Vector4 c) { float dx = x1 - x0, dy = y1 - y0, len = MathF.Sqrt(dx * dx + dy * dy), h = th + 14; e.Put(Fx.Line, e.Shape("line", Unit), Matrix4x4.CreateScale(len, h, 1) * Matrix4x4.CreateRotationZ(MathF.Atan2(dy, dx)) * Matrix4x4.CreateTranslation(x0, y0, -12), c, new(1, .25f, 0, 0), new(len, h, th, 0)); }
        void Ring(float x, float y, float rad, float wd, Vector4 c) { if (c.W < .003f) return; float q = (rad + wd + 12) * 2; e.Put(Fx.Arc, e.Shape("unit", () => [new(new(-.5f, -.5f, 0), -Vector3.UnitZ, new(0, 0)), new(new(.5f, -.5f, 0), -Vector3.UnitZ, new(1, 0)), new(new(-.5f, .5f, 0), -Vector3.UnitZ, new(0, 1)), new(new(-.5f, .5f, 0), -Vector3.UnitZ, new(0, 1)), new(new(.5f, -.5f, 0), -Vector3.UnitZ, new(1, 0)), new(new(.5f, .5f, 0), -Vector3.UnitZ, new(1, 1))]), Matrix4x4.CreateScale(q, q, 1) * Matrix4x4.CreateTranslation(x, y, -6), c, new(rad, wd, 0, 1), new(q, .45f, 0, 0), default); }
        // The frames open away from the nearer side edge of the screen, where the side panels are.
        (float, float, float) Opens(Vector3 at) => at.X < e.W / 2f ? (.083f, .656f, tg) : (.528f, .078f, tg); _fa = Opens(w.A); _fb = Opens(w.B);
        // A dotted thread from one eye to the other; while one thinks or speaks, light runs along it, from the thinker to the speaker.
        { var (ax, ay, ar) = (w.A.X, w.A.Y, w.A.Z); var (bx, by, bz) = (w.B.X, w.B.Y, w.B.Z); float dx = bx - ax, dy = by - ay, L = MathF.Sqrt(dx * dx + dy * dy), ux = dx / L, uy = dy / L, s0 = ar * 2.4f, s1 = L - bz * 2.4f;
          var tc = Grey(new Vector4(.70f, .78f, .94f, 1)).Al(.30f * lit); for (float u = s0; u < s1; u += 9) Seg(ax + ux * u, ay + uy * u, ax + ux * (u + 2.5f), ay + uy * (u + 2.5f), 1.1f, tc);
          if (!Still && !Off && (State is State.Thinking or State.Speaking || Deep)) for (int j = 0; j < 4; j++) { float u = (_drift * .6f + j / 4f) % 1, d = s0 + (s1 - s0) * (eren > .5f ? 1 - u : u), px = ax + ux * d, py = ay + uy * d; Seg(px - ux * 3, py - uy * 3, px + ux * 3, py + uy * 3, 2.4f, Tone.Ice.Al(MathF.Sin(u * MathF.PI) * .9f)); } }
        foreach (var (id, at, pf, k, f) in new[] { (0f, w.A, w.PA, LitA, _fa), (1f, w.B, w.PB, LitE, _fb) })
        {
            float x = at.X, y = at.Y, r = at.Z, E = 2.5f; var tone = Grey(Vector4.Lerp(Tone.Cyan, Tone.Crimson, id)).Al(k); var pale = Grey(Vector4.Lerp(Tone.Ink, Tone.Lilac, id)).Al(k);
            e.Quad(Fx.Glow, x - r * 2.2f, y - r * 2.2f, r * 4.4f, r * 4.4f, tone.Al((.07f + .08f * br) * lit + .22f * pulse * k));
            e.Quad(Fx.Wall, x - r * E, y - r * E, r * E * 2, r * E * 2, new(f.Item1, f.Item2, code, 1), new(lit, pf, id, k > .6f ? pulse : pulse * .3f), new(_drift, sweep, 1, br), new(g, _tight.V, k, _spin), tex: w.View);
            // waking: three rings run outward and fade in about 600 ms
            if (_rip >= 0 && k > .5f) for (int j = 0; j < 3; j++) { var u = (_rip - j * .07f) / .46f; if (u is > 0 and < 1) Ring(x, y, r * (1.1f + 1.2f * Mo.Out(u)), 3f * (1 - u) + .5f, Vector4.Lerp(tone, pale, .4f).Al((1 - u) * (1 - u) * .95f)); }
            if (_voice.V > .01f && k > .6f) { float sz = r * 5.2f; e.Quad(Fx.Voice, x - sz / 2, y - sz / 2, sz, sz, Tone.Ice, new(r * 1.98f, r * .32f, Mine ? 0 : 1, _voice.V), new(sz, 0, 0, 0), z: 8); }
        }
    }
}

/// <summary>The owner's eye picture: where its two eyes sit on this screen, and the picture itself, laid out as Windows lays out the desktop.</summary>
public sealed record Paper(ID3D11ShaderResourceView View, Vector3 A, Vector3 B, float PA, float PB)
{
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern bool SystemParametersInfoW(uint a, uint n, System.Text.StringBuilder s, uint f);
    /// <summary>The desktop's own picture, as Windows reports it.</summary>
    public static string Desktop() { if (Environment.GetEnvironmentVariable("AIZEN_BACKDROP") is { Length: > 0 } b) return b; var s = new System.Text.StringBuilder(520); return SystemParametersInfoW(0x73, 520, s, 0) ? s.ToString() : ""; }   // AIZEN_BACKDROP: a picture to stand in for the desktop's, for screenshots

    /// <summary>Whether the desktop shows this picture: the same file, or a copy of it set from somewhere else, such as the Photos app's "Set as background".</summary>
    public static bool Same(string desktop, string pic)
    {
        if (desktop.Length == 0 || !File.Exists(desktop)) return false; if (string.Equals(Path.GetFullPath(desktop), Path.GetFullPath(pic), StringComparison.OrdinalIgnoreCase)) return true;
        try { var a = new FileInfo(desktop); var b = new FileInfo(pic); if (a.Length != b.Length) return false; using var x = File.OpenRead(desktop); using var y = File.OpenRead(pic); return System.Security.Cryptography.SHA256.HashData(x).AsSpan().SequenceEqual(System.Security.Cryptography.SHA256.HashData(y)); }
        catch (IOException) { return false; } catch (UnauthorizedAccessException) { return false; }
    }
    /// <summary>How Windows places a picture of iw by ih on a w by h screen, from the owner's own "Choose a fit": scale across and down, and where its corner lands.</summary>
    public static (float Kx, float Ky, float Ox, float Oy) Fit(float iw, float ih, float w, float h)
    {
        string style = "10", tile = "0"; try { using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop"); style = k?.GetValue("WallpaperStyle") as string ?? "10"; tile = k?.GetValue("TileWallpaper") as string ?? "0"; } catch (System.Security.SecurityException) { }
        float fill = MathF.Max(w / iw, h / ih), fit = MathF.Min(w / iw, h / ih);
        return (style, tile) switch
        {
            ("6", _) => (fit, fit, (w - iw * fit) / 2, (h - ih * fit) / 2),          // Fit
            ("2", _) => (w / iw, h / ih, 0, 0),                                     // Stretch
            ("0", "1") => (1, 1, 0, 0),                                             // Tile: the first tile is the one at the corner
            ("0", _) => (1, 1, (w - iw) / 2, (h - ih) / 2),                         // Centre
            _ => (fill, fill, (w - iw * fill) / 2, (h - ih * fill) / 2),            // Fill, and Span on one screen
        };
    }

    /// <summary>Moves each given eye centre onto the darkest round spot the size of its pupil nearby, so a rough wallpaper.json still lines up exactly.</summary>
    static unsafe (float X, float Y)[] Snap(string pic, (float X, float Y, float R, float P)[] eyes)
    {
        var done = eyes.Select(q => (q.X, q.Y)).ToArray();
        try
        {
            using var wic = new Vortice.WIC.IWICImagingFactory(); using var dec = wic.CreateDecoderFromFileName(pic); using var frame = dec.GetFrame(0); frame.GetSize(out uint iw, out uint ih);
            const int S = 2; uint w = Math.Max(1, iw / S), h = Math.Max(1, ih / S); using var sc = wic.CreateBitmapScaler(); sc.Initialize(frame, w, h, Vortice.WIC.BitmapInterpolationMode.Fant);
            using var cv = wic.CreateFormatConverter(); cv.Initialize(sc, Vortice.WIC.PixelFormat.Format32bppBGRA, Vortice.WIC.BitmapDitherType.None, null, 0, Vortice.WIC.BitmapPaletteType.Custom);
            var px = new byte[w * h * 4]; fixed (byte* b = px) cv.CopyPixels(new Vortice.Mathematics.RectI(0, 0, (int)w, (int)h), w * 4, (uint)px.Length, (nint)b);
            var sum = new double[(w + 1) * (h + 1)]; for (int y = 0; y < h; y++) { double row = 0; for (int x = 0; x < w; x++) { int o = (int)((y * w + x) * 4); row += px[o] * .11 + px[o + 1] * .59 + px[o + 2] * .30; sum[(y + 1) * (w + 1) + x + 1] = sum[y * (w + 1) + x + 1] + row; } }
            double Box(int cx, int cy, int r) { int x0 = Math.Clamp(cx - r, 0, (int)w), x1 = Math.Clamp(cx + r + 1, 0, (int)w), y0 = Math.Clamp(cy - r, 0, (int)h), y1 = Math.Clamp(cy + r + 1, 0, (int)h); var n = (x1 - x0) * (y1 - y0); return n <= 0 ? 255 : (sum[y1 * (w + 1) + x1] - sum[y0 * (w + 1) + x1] - sum[y1 * (w + 1) + x0] + sum[y0 * (w + 1) + x0]) / n; }
            for (int i = 0; i < eyes.Length; i++)
            {
                var (ex, ey, er, ep) = eyes[i]; int cx = (int)(ex / S), cy = (int)(ey / S), half = Math.Max(2, (int)(er * ep / S * .6f)), reach = Math.Max(3, (int)(er / S * .3f));
                (double V, int X, int Y) best = (double.MaxValue, cx, cy); for (int y = cy - reach; y <= cy + reach; y++) for (int x = cx - reach; x <= cx + reach; x++) { var v = Box(x, y, half); if (v < best.V) best = (v, x, y); }
                var around = (Box(best.X, best.Y, half * 3) * 49 - best.V * 9) / 40;   // the ring round the spot
                if (around - best.V <= 25) continue;   // no clear pupil: keep what the file says
                // then fit a circle to the pupil's edge: along rays from the centre, the first pixel clearly lighter than the inside
                double Lum(double lx, double ly) { int x = Math.Clamp((int)lx, 0, (int)w - 1), y = Math.Clamp((int)ly, 0, (int)h - 1), o = (y * (int)w + x) * 4; return px[o] * .11 + px[o + 1] * .59 + px[o + 2] * .30; }
                double fx = best.X + .5, fy_ = best.Y + .5, fr = 0; int reachE = half * 4;
                for (int pass = 0; pass < 3; pass++)
                {
                    var pts = new List<(double X, double Y)>(); for (int j = 0; j < 120; j++)
                    {
                        double an = j * Math.Tau / 120, ca = Math.Cos(an), sa = Math.Sin(an); var inner = new List<double>(); for (double q = 0; q < half * .8; q += .5) inner.Add(Lum(fx + ca * q, fy_ + sa * q)); inner.Sort(); var bar = inner[inner.Count / 2] + 45;
                        for (double q = 1; q < reachE; q += .5) if (Lum(fx + ca * q, fy_ + sa * q) > bar) { pts.Add((fx + ca * q, fy_ + sa * q)); break; }
                    }
                    for (int trim = 0; trim < 2 && pts.Count >= 12; trim++)
                    {
                        // least squares: x^2 + y^2 = 2ax + 2by + c
                        double sxx = 0, sxy = 0, syy = 0, sx1 = 0, sy1 = 0, n = pts.Count, sxz = 0, syz = 0, sz = 0;
                        foreach (var (X, Y) in pts) { double z = X * X + Y * Y; sxx += X * X; sxy += X * Y; syy += Y * Y; sx1 += X; sy1 += Y; sxz += X * z; syz += Y * z; sz += z; }
                        var m = new[,] { { 2 * sxx, 2 * sxy, sx1 }, { 2 * sxy, 2 * syy, sy1 }, { 2 * sx1, 2 * sy1, n } }; var v = new[] { sxz, syz, sz };
                        double D(double[,] k) => k[0, 0] * (k[1, 1] * k[2, 2] - k[1, 2] * k[2, 1]) - k[0, 1] * (k[1, 0] * k[2, 2] - k[1, 2] * k[2, 0]) + k[0, 2] * (k[1, 0] * k[2, 1] - k[1, 1] * k[2, 0]);
                        double det = D(m); if (Math.Abs(det) < 1e-9) break; double[] sol = new double[3]; for (int c = 0; c < 3; c++) { var k = (double[,])m.Clone(); for (int r = 0; r < 3; r++) k[r, c] = v[r]; sol[c] = D(k) / det; }
                        fx = sol[0]; fy_ = sol[1]; fr = Math.Sqrt(Math.Max(0, sol[2] + fx * fx + fy_ * fy_));
                        var res = pts.Select(p => Math.Abs(Math.Sqrt((p.X - fx) * (p.X - fx) + (p.Y - fy_) * (p.Y - fy_)) - fr)).OrderBy(e => e).ToList(); var keep = res[(int)(res.Count * .7)];
                        pts = pts.Where(p => Math.Abs(Math.Sqrt((p.X - fx) * (p.X - fx) + (p.Y - fy_) * (p.Y - fy_)) - fr) <= keep).ToList();
                    }
                }
                // trust the fit only when it found a round pupil about the size the file says
                if (fr > half * .8 && fr < half * 4 && Math.Abs(fx - (best.X + .5)) < half * 2 && Math.Abs(fy_ - (best.Y + .5)) < half * 2) done[i] = ((float)fx * S, (float)fy_ * S);
                else done[i] = (best.X * S + S / 2f, best.Y * S + S / 2f);
            }
        }
        catch (Exception x) { Log.Error("wallpaper snap", x); }
        return done;
    }

    /// <summary>wallpaper.json, in the data folder's "wallpaper" or beside the program's folder: the picture's name, its size in pixels, and for each eye
    /// the centre of its pupil, the radius that clears its whole iris, and its pupil (as a share of that radius). Null when there is none, or when the
    /// desktop shows some other picture (unless <paramref name="any"/>). Works for any screen size and any of Windows' fits.</summary>
    public static Paper? Find(Words t, int w, int h, bool any)
    {
        foreach (var dir in new[] { Path.Combine(Paths.Data, "wallpaper"), Path.Combine(AppContext.BaseDirectory, "..", "wallpaper") })
        {
            var json = Path.Combine(dir, "wallpaper.json"); if (!File.Exists(json)) continue;
            try
            {
                using var d = System.Text.Json.JsonDocument.Parse(File.ReadAllText(json)); var r = d.RootElement; var pic = Path.GetFullPath(Path.Combine(dir, r.GetProperty("image").GetString()!));
                if (!File.Exists(pic) || !any && !Same(Desktop(), pic)) continue;
                float iw = r.GetProperty("width").GetSingle(), ih = r.GetProperty("height").GetSingle(); var eyes = r.GetProperty("eyes");
                var raw = Enumerable.Range(0, 2).Select(i => (eyes[i].GetProperty("x").GetSingle(), eyes[i].GetProperty("y").GetSingle(), eyes[i].GetProperty("r").GetSingle(), eyes[i].GetProperty("pupil").GetSingle())).ToArray();
                var at = Snap(pic, raw); var (kx, ky, ox, oy) = Fit(iw, ih, w, h); float kr = MathF.Sqrt(kx * ky);
                Vector3 On(int i) => new(ox + at[i].X * kx, oy + at[i].Y * ky, raw[i].Item3 * kr);
                if (t.Desktop(pic, w, h, ox, oy, iw * kx, ih * ky) is not { } view) continue; return new(view, On(0), On(1), raw[0].Item4, raw[1].Item4);
            }
            catch (Exception x) { Log.Error("wallpaper", x); }
        }
        return null;
    }
}
