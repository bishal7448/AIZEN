using System.Runtime.InteropServices;
using Aizen.Service;

namespace Aizen.Voice;

/// <summary>Just enough of the Windows audio interfaces to capture and play without another dependency.</summary>
static class Wasapi
{
    [StructLayout(LayoutKind.Sequential, Pack = 2)] public struct Format { public ushort Tag, Channels; public uint Rate, Bytes; public ushort Align, Bits, Extra; }
    public static Format Pcm16(int rate) => new() { Tag = 1, Channels = 1, Rate = (uint)rate, Bytes = (uint)rate * 2, Align = 2, Bits = 16 };
    [StructLayout(LayoutKind.Sequential)] public struct Props { public uint Size; public int Offload, Category; public int Options; }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator;
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnumerator { void EnumEndpoints(); [PreserveSig] int GetDefault(int flow, int role, out IDevice d); [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, nint p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenStore(int mode, out IStore s); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); [PreserveSig] int GetState(out int state); }
    [StructLayout(LayoutKind.Sequential)] public struct Key { public Guid Fmt; public int Pid; }
    [StructLayout(LayoutKind.Sequential)] public struct Variant { public ushort Vt, R1, R2, R3; public nint P, Q; }
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IStore { void Count(); void At(); [PreserveSig] int Get(ref Key k, out Variant v); }
    [ComImport, Guid("726778CD-F60A-4EDA-82DE-E47610CD78AA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IClient
    {
        [PreserveSig] int Initialize(int share, uint flags, long buffer, long period, ref Format f, nint session); [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetLatency(out long l); [PreserveSig] int GetPadding(out uint n); [PreserveSig] int IsSupported(int share, ref Format f, out nint closest); [PreserveSig] int GetMix(out nint f); [PreserveSig] int GetPeriod(out long d, out long m);
        [PreserveSig] int Start(); [PreserveSig] int Stop(); [PreserveSig] int Reset(); [PreserveSig] int SetEvent(nint h); [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        [PreserveSig] int IsOffload(int cat, out int b); [PreserveSig] int SetProps(ref Props p); [PreserveSig] int GetSizeLimits(ref Format f, int e, out long a, out long b);
    }
    [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface ICapture { [PreserveSig] int Get(out nint data, out uint frames, out uint flags, out ulong pos, out ulong qpc); [PreserveSig] int Release(uint n); [PreserveSig] int Next(out uint n); }
    [ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IRender { [PreserveSig] int Get(uint n, out nint data); [PreserveSig] int Release(uint n, uint flags); }
    [StructLayout(LayoutKind.Sequential)] struct Effect { public Guid Id; public int CanSet, State; }
    [ComImport, Guid("4460B3AE-4B44-4527-8676-7548A8ACD260"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEffects { void Reg(); void Unreg(); [PreserveSig] int Get(out nint e, out uint n); }

    public const uint Event = 0x40000, Convert = 0x80000000 | 0x08000000, Loopback = 0x20000;
    static IDevice Device(int flow, string? id) { var e = (IEnumerator)new Enumerator(); IDevice d; var r = id is { Length: > 0 } ? e.GetDevice(id, out d) : e.GetDefault(flow, 2, out d); if (id is { Length: > 0 } && (r != 0 || d.GetState(out var st) != 0 || st != 1)) r = e.GetDefault(flow, 2, out d); /* the chosen one is unplugged */ if (r != 0) throw new InvalidOperationException(flow == 1 ? "No microphone is available." : "No speakers are available."); return d; }

    public static (IClient Client, string Name) Open(int flow, int rate, int ms, string? id = null, uint extra = 0)
    {
        var d = Device(flow, id); var iid = typeof(IClient).GUID; Marshal.ThrowExceptionForHR(d.Activate(ref iid, 23, 0, out var o)); var c = (IClient)o;
        // The communications category is what makes Windows run echo cancellation and noise removal on this stream.
        if (extra == 0) { var p = new Props { Size = (uint)Marshal.SizeOf<Props>(), Category = 3 }; c.SetProps(ref p); }
        var f = Pcm16(rate); var h = c.Initialize(0, Event * (extra == 0 ? 1u : 0u) | Convert | extra, ms * 10_000L, 0, ref f, 0); if (h == unchecked((int)0x80070005)) throw new UnauthorizedAccessException("Windows is blocking the microphone. Allow desktop apps in Settings, Privacy, Microphone."); Marshal.ThrowExceptionForHR(h); return (c, Name(d));
    }
    static string Name(IDevice d) { if (d.OpenStore(0, out var s) != 0) return "unknown"; var k = new Key { Fmt = new("a45c254e-df1c-4efd-8020-67d146a850e0"), Pid = 14 }; return s.Get(ref k, out var v) == 0 && v.Vt == 31 ? Marshal.PtrToStringUni(v.P) ?? "unknown" : "unknown"; }
    public static T Service<T>(IClient c) { var iid = typeof(T).GUID; Marshal.ThrowExceptionForHR(c.GetService(ref iid, out var o)); return (T)o; }

    /// <summary>Asks Windows which effects are really running on a capture stream, instead of assuming.</summary>
    public static (bool Echo, bool Noise) Effects(IClient c)
    {
        try
        {
            var m = Service<IEffects>(c); if (m.Get(out var p, out var n) != 0) return (false, false); bool echo = false, noise = false;
            for (int i = 0; i < n; i++) { var e = Marshal.PtrToStructure<Effect>(p + i * Marshal.SizeOf<Effect>()); if (e.State == 1 && e.Id == new Guid("6f64adbe-8211-11e2-8c70-2c27d7f001fa")) echo = true; if (e.State == 1 && (e.Id == new Guid("6f64adbf-8211-11e2-8c70-2c27d7f001fa") || e.Id == new Guid("6f64adcf-8211-11e2-8c70-2c27d7f001fa"))) noise = true; }
            Marshal.FreeCoTaskMem(p); return (echo, noise);
        }
        catch (Exception e) when (e is COMException or InvalidCastException) { return (false, false); }
    }
}

/// <summary>The microphones and speakers Windows knows, for the settings window.</summary>
public static class Devices
{
    public static async Task<object> List()
    {
        async Task<object[]> Of(Windows.Devices.Enumeration.DeviceClass k) => [.. (await Windows.Devices.Enumeration.DeviceInformation.FindAllAsync(k)).Where(d => d.IsEnabled).Select(d => (Id: System.Text.RegularExpressions.Regex.Match(d.Id, @"\{0\.0\.[01]\.\d+\}\.\{[0-9a-fA-F\-]+\}").Value, d.Name)).Where(d => d.Id.Length > 0).Select(d => new { id = d.Id, name = d.Name })];
        return new { microphones = await Of(Windows.Devices.Enumeration.DeviceClass.AudioCapture), speakers = await Of(Windows.Devices.Enumeration.DeviceClass.AudioRender) };
    }
}

public interface IMic : IDisposable { event Action<float[]>? Heard; void Start(); void Stop(); bool Running { get; } bool Echo { get; } string Name { get; } }

/// <summary>The microphone at 16 kHz in 32 ms frames. Open only while listening is on, so Windows' own indicator tells the truth.</summary>
public sealed class Mic(Func<string?> device) : IMic
{
    public const int Rate = 16000, Frame = 512; Thread? _t; volatile bool _run; public event Action<float[]>? Heard; public bool Running => _run; public bool Echo { get; private set; } public bool Noise { get; private set; } public string Name { get; private set; } = "";
    public void Start()
    {
        if (_run) return; var ready = new TaskCompletionSource(); _run = true;
        _t = new Thread(() =>
        {
            try
            {
                var (c, name) = Wasapi.Open(1, Rate, 100, device()); Name = name; using var ev = new AutoResetEvent(false); c.SetEvent(ev.SafeWaitHandle.DangerousGetHandle()); var cap = Wasapi.Service<Wasapi.ICapture>(c); Marshal.ThrowExceptionForHR(c.Start()); (Echo, Noise) = Wasapi.Effects(c); ready.TrySetResult();
                var f = new float[Frame]; int n = 0; var raw = new short[8192];
                while (_run)
                {
                    ev.WaitOne(200);
                    while (_run && cap.Next(out var left) == 0 && left > 0)
                    {
                        if (cap.Get(out var p, out var k, out var flags, out _, out _) != 0) break; if (raw.Length < k) raw = new short[k]; if ((flags & 2) != 0) Array.Clear(raw, 0, (int)k); else Marshal.Copy(p, raw, 0, (int)k); cap.Release(k);
                        for (int i = 0; i < k; i++) { f[n++] = raw[i] / 32768f; if (n == Frame) { n = 0; Heard?.Invoke((float[])f.Clone()); } }
                    }
                    if (cap.Next(out _) is var h && h < 0) throw new COMException("The microphone went away.", h);
                }
                c.Stop();
            }
            catch (Exception e) { _run = false; if (!ready.TrySetException(e)) Log.Error("microphone", e); }
        }) { IsBackground = true, Priority = ThreadPriority.AboveNormal, Name = "microphone" }; _t.SetApartmentState(ApartmentState.MTA); _t.Start(); ready.Task.GetAwaiter().GetResult();
    }
    public void Stop() { _run = false; _t?.Join(600); }
    public void Dispose() => Stop();
}

public interface ISpeaker : IDisposable { void Play(float[] samples); void Cut(); Task Drained(); bool Playing { get; } float Level { get; }
    /// <summary>Seconds of speech still waiting to be heard.</summary>
    double Queued => 0;
    /// <summary>Nothing more is coming for this reply, so whatever is left is played now, without waiting for more.</summary>
    void End() { } }

/// <summary>
/// Keeps speech from breaking up when it arrives in bursts, as it does over the internet. A reply is held back until some of it is
/// stored (the owner's head start, 1.2 s unless they chose otherwise), so a late piece finds something still playing. If the store
/// still runs dry, the pause is put at a quiet point between words rather than mid-word and lasts only until 0.6 s is stored again,
/// and the next reply gets a longer head start, up to the most the owner allowed; replies that play cleanly bring it back down.
/// A reply that is marked finished plays to its end without waiting. Not thread-safe: the speaker locks round it.
/// </summary>
public sealed class Smoother(int rate, Func<double> most, Func<double>? first = null)
{
    float[] _b = new float[rate * 6]; int _head, _count, _playable = -1, _fadeIn; bool _ended = true, _holding, _stalled, _rough; double _target, _holdAt, _gapAt, _learned;
    public double First { get => _first ?? first?.Invoke() ?? 1.2; set => _first = value; } double? _first; public double Low = .12, Refill = .6;
    /// <summary>A pause the listener heard in the middle of a reply, in milliseconds.</summary>
    public event Action<double>? Gap;
    public int Count => _count; public bool Holding => _holding && !_ended; public bool Ended => _ended; public double Target => _target; public double Learned => _learned;

    public void Push(ReadOnlySpan<float> s, double now)
    {
        if (s.Length == 0) return;
        if (_ended && _count == 0) { if (!_rough) _learned = Math.Max(0, _learned - .1); _rough = false; _holding = true; _holdAt = now; _stalled = false; _target = Math.Clamp(Math.Max(First, _learned), .05, Math.Max(.05, most())); }
        _ended = false;
        if (_count + s.Length > _b.Length) { var n = new float[Math.Max(_b.Length * 2, _count + s.Length)]; for (int i = 0; i < _count; i++) n[i] = _b[(_head + i) % _b.Length]; _b = n; _head = 0; }
        for (int i = 0; i < s.Length; i++) _b[(_head + _count + i) % _b.Length] = s[i]; _count += s.Length;
    }
    public void End() => _ended = true;
    /// <summary>Drops everything, keeping 10 ms that fade out so it doesn't click.</summary>
    public void Cut() { var keep = Math.Min(_count, rate / 100); for (int i = 0; i < keep; i++) _b[(_head + i) % _b.Length] *= 1 - i / (float)keep; _count = keep; _ended = true; _holding = _stalled = false; _playable = -1; }

    /// <summary>Fills o with what should be heard now and returns how many samples it wrote; the rest is silence.</summary>
    public int Pull(Span<float> o, double now)
    {
        if (_holding)
        {
            var late = now - _holdAt > _target + 1.5;
            if (!(_ended || _count >= _target * rate || late)) return 0;
            if (late && _count == 0) _ended = true;   // nothing came at all: the reply is over
            _holding = false; _playable = -1; _fadeIn = rate / 200; if (_stalled) { _stalled = false; Gap?.Invoke((now - _gapAt) * 1000); }
        }
        if (_count == 0) { if (!_ended) Stall(now); return 0; }
        int low = (int)(Low * rate);
        if (!_ended && _count < o.Length + low) { if (_playable < 0) _playable = Quiet(); } else _playable = -1;
        int n = Math.Min(o.Length, _count); if (_playable >= 0) n = Math.Min(n, _playable);
        for (int i = 0; i < n; i++) { var x = _b[(_head + i) % _b.Length]; if (_fadeIn > 0) { x *= 1 - _fadeIn / (float)(rate / 200); _fadeIn--; } o[i] = x; }
        _head = (_head + n) % _b.Length; _count -= n;
        if (_playable >= 0) { _playable -= n; if (_playable <= 0) Stall(now); }
        return n;
    }
    void Stall(double now) { _holding = _stalled = _rough = true; _holdAt = _gapAt = now; _playable = -1; _learned = Math.Min(Math.Max(.05, most()), Math.Max(_learned, First) * 1.4 + .2); _target = Math.Min(Refill, Math.Max(.05, most())); }
    /// <summary>How far to play before pausing: up to the last quiet moment in what is stored. Where there is none, the end fades out.</summary>
    int Quiet()
    {
        int w = rate / 100;
        for (int s = _count - w; s >= 0; s -= w / 2) { double e = 0; for (int i = 0; i < w; i++) e += Math.Abs(_b[(_head + s + i) % _b.Length]); if (e / w < .008) return s + w / 2; }
        var f = Math.Min(_count, rate / 200); for (int i = 0; i < f; i++) _b[(_head + _count - f + i) % _b.Length] *= 1 - i / (float)f; return _count;
    }
}

/// <summary>Speech output at 24 kHz with 60 ms of device buffering, so an interruption is silent almost at once, behind a <see cref="Smoother"/> so it doesn't break up.</summary>
public sealed class Speaker(Func<string?> device, Func<double> volume, Func<double>? head = null) : ISpeaker
{
    public const int Rate = 24000; readonly object _gate = new(); Thread? _t; volatile bool _run; TaskCompletionSource _drained = Done(); readonly Smoother _s = new(Rate, () => Math.Clamp(Math.Max(2.5, (head?.Invoke() ?? 1.2) * 2), .3, 5), head); static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();
    static TaskCompletionSource Done() { var t = new TaskCompletionSource(); t.SetResult(); return t; }
    static double Now => Clock.Elapsed.TotalSeconds;
    public bool Playing { get { lock (_gate) return _s.Count > 0 || _s.Holding || !_drained.Task.IsCompleted; } } public float Level { get; private set; } public event Action<float>? Levelled; public bool Duck { get; set; }
    public event Action<double>? Gap { add { lock (_gate) _s.Gap += value; } remove { lock (_gate) _s.Gap -= value; } }
    public Task Drained() { lock (_gate) return _drained.Task; }
    public double Queued { get { lock (_gate) return _s.Count / (double)Rate; } }
    public void Play(float[] s)
    {
        lock (_gate) { if (_drained.Task.IsCompleted) _drained = new(TaskCreationOptions.RunContinuationsAsynchronously); _s.Push(s, Now); if (_run) return; _run = true; }
        _t = new Thread(Loop) { IsBackground = true, Priority = ThreadPriority.AboveNormal, Name = "speaker" }; _t.SetApartmentState(ApartmentState.MTA); _t.Start();
    }
    public void End() { lock (_gate) _s.End(); }
    /// <summary>Drops everything queued, with a very short fade so it doesn't click.</summary>
    public void Cut() { lock (_gate) _s.Cut(); }

    void Loop()
    {
        try
        {
            var (c, _) = Wasapi.Open(0, Rate, 60, device()); using var ev = new AutoResetEvent(false); c.SetEvent(ev.SafeWaitHandle.DangerousGetHandle()); c.GetBufferSize(out var size); var r = Wasapi.Service<Wasapi.IRender>(c); Marshal.ThrowExceptionForHR(c.Start()); var quiet = 0; var buf = new short[size]; var f = new float[size]; float duck = 1;
            while (true)
            {
                ev.WaitOne(100); c.GetPadding(out var used); var n = (int)(size - used); if (n <= 0) continue; double e = 0; int got; var v = (float)Math.Clamp(volume(), 0, 1);
                lock (_gate) { got = _s.Pull(f.AsSpan(0, n), Now); if (got == 0 && quiet >= size && !_s.Holding && _s.Count == 0 && !_drained.Task.IsCompleted) _drained.TrySetResult(); }
                for (int i = 0; i < got; i++) { duck += ((Duck ? .25f : 1) - duck) * .002f; var x = f[i] * v * duck; e += x * x; buf[i] = (short)(Math.Clamp(x, -1, 1) * 32767); }
                Array.Clear(buf, got, n - got); if (r.Get((uint)n, out var p) != 0) throw new COMException("The speakers went away."); Marshal.Copy(buf, 0, p, n); r.Release((uint)n, 0);
                Level = got > 0 ? (float)Math.Sqrt(e / got) : 0; Levelled?.Invoke(Level); quiet = got > 0 ? 0 : quiet + n;
                if (quiet > Rate * 4) { lock (_gate) if (_s.Count == 0 && !_s.Holding) { _run = false; break; } } // no silent stream is left open
            }
            c.Stop();
        }
        catch (Exception e) { Log.Error("speaker", e); lock (_gate) { _run = false; _s.Cut(); _drained.TrySetResult(); } Level = 0; }
    }
    public void Dispose() => Cut();
}
