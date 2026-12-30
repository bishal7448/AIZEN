using System.Numerics;
using System.Threading.Tasks;

namespace Aizen.Core;

/// <summary>
/// Redraws a wallpaper in light, on this PC: every line of the picture is found and made to glow, blue on AIZEN's side shading to violet on EREN's.
/// Three looks: Neon lines (black, only the glowing lines), Hologram (a blue see-through picture with scan lines) and Night glow (the picture's own
/// colours turned down, with glowing outlines). Pixels are 32-bit BGRA, top row first. Nothing here is learned or downloaded: edges, blur and blending.
/// </summary>
public static class Glow
{
    public static readonly string[] Styles = ["neon", "hologram", "night"];
    /// <summary>The width the looks were tuned at; glow sizes scale with the picture so any size looks the same.</summary>
    const float Tuned = 2132;
    static readonly float[] Blue = [.34f, .68f, .93f], Violet = [.66f, .47f, .94f], Ice = [.80f, .93f, 1f];

    /// <summary>The redrawn picture, the same size as the one given. <paramref name="aizenX"/> and <paramref name="erenX"/> are the eyes' places across, as shares of the width.</summary>
    public static byte[] Draw(byte[] bgra, int w, int h, string style, float aizenX = .30f, float erenX = .68f)
    {
        if (bgra.Length < w * h * 4) throw new System.ArgumentException("The picture is smaller than its size says.");
        int n = w * h; float k = w / Tuned;
        var lum = new float[n];
        Parallel.For(0, h, y => { for (int x = 0, i = y * w; x < w; x++, i++) lum[i] = (bgra[i * 4 + 2] * .299f + bgra[i * 4 + 1] * .587f + bgra[i * 4] * .114f) / 255f; });
        // Each horizontal pass overwrites the whole scratch image. Reuse it across all glows.
        var scratch = GC.AllocateUninitializedArray<float>(n);
        var e = Edges(lum, w, h, k, scratch);
        float[] Spread(float[] pixels, float radius) => Blur(pixels, w, h, radius * k, scratch);
        // Blue on AIZEN's side, violet on EREN's, shading between the two eyes.
        float a0 = System.Math.Min(aizenX, erenX), a1 = System.Math.Max(aizenX, erenX); bool flip = aizenX > erenX; if (a1 - a0 < .1f) (a0, a1) = (.35f, .65f);
        var side = new float[w]; for (int x = 0; x < w; x++) { var t = System.Math.Clamp(((float)x / w - a0) / (a1 - a0), 0, 1); side[x] = flip ? 1 - t : t; }
        var o = new byte[n * 4];
        switch (style)
        {
            case "neon":
            {
                var g6 = Spread(e, 6); var g18 = Spread(e, 18);
                Parallel.For(0, h, y => { for (int x = 0, i = y * w; x < w; x++, i++) { float s = side[x], ee = e[i], gl = g6[i] * 1.6f + g18[i] * 1.2f;
                    for (int c = 0; c < 3; c++) { float tint = Blue[c] * (1 - s) + Violet[c] * s; Put(o, i, c, Screen(ee * tint * 1.5f, gl * tint, ee * ee * Ice[c] * .8f)); } o[i * 4 + 3] = 255; } });
                break;
            }
            case "hologram":
            {
                var g10 = Spread(e, 10); var g26 = Spread(e, 26); float line = 2f * System.MathF.Max(1, k);
                Parallel.For(0, h, y => { float scan = .82f + .18f * System.MathF.Sin(y * System.MathF.PI / line); for (int x = 0, i = y * w; x < w; x++, i++) { float d = System.MathF.Pow(lum[i], 1.3f) * scan, ee = e[i];
                    for (int c = 0; c < 3; c++) Put(o, i, c, Screen(d * Blue[c] * .55f, ee * Ice[c] * .9f, g10[i] * Blue[c] * 1.4f, g26[i] * Blue[c] * .8f)); o[i * 4 + 3] = 255; } });
                break;
            }
            case "night":
            {
                // The outlines glow in the picture's own colours, so its blur needs all three of them.
                var own = new float[3][]; var ch = new float[n];
                for (int c = 0; c < 3; c++) { int b = 2 - c; Parallel.For(0, h, y => { for (int x = 0, i = y * w; x < w; x++, i++) ch[i] = e[i] * Own(bgra[i * 4 + b]); }); own[c] = Spread(ch, 7); }
                var g22 = Spread(e, 22);
                Parallel.For(0, h, y => { for (int x = 0, i = y * w; x < w; x++, i++) { float s = side[x], ee = e[i];
                    for (int c = 0; c < 3; c++) { float v = bgra[i * 4 + 2 - c] / 255f, tint = Blue[c] * (1 - s) + Violet[c] * s; Put(o, i, c, Screen(v * .26f, ee * Own(bgra[i * 4 + 2 - c]) * 1.1f, own[c][i] * 1.3f, g22[i] * tint * .9f)); } o[i * 4 + 3] = 255; } });
                break;
            }
            default: throw new System.ArgumentException("There is no look called " + style + ".");
        }
        return o;
    }
    static float Own(byte v) => System.Math.Clamp(v / 255f * 1.4f + .15f, 0, 1);
    static void Put(byte[] o, int i, int c, float v) => o[i * 4 + 2 - c] = (byte)(System.Math.Clamp(v, 0, 1) * 255 + .5f);
    static float Screen(float a, float b, float c, float d = 0) => 1 - (1 - System.Math.Clamp(a, 0, 1)) * (1 - System.Math.Clamp(b, 0, 1)) * (1 - System.Math.Clamp(c, 0, 1)) * (1 - System.Math.Clamp(d, 0, 1));

    /// <summary>How strongly each pixel is part of a line: the brightness slope, scaled so the strongest one in 125 counts as fully lit.</summary>
    public static float[] Edges(float[] lum, int w, int h, float k = 1)
        => Edges(lum, w, h, k, GC.AllocateUninitializedArray<float>(w * h));

    static float[] Edges(float[] lum, int w, int h, float k, float[] scratch)
    {
        var s = Blur(lum, w, h, 1.2f * System.MathF.Max(1, k), scratch); var e = new float[w * h];
        Parallel.For(1, h - 1, y =>
        {
            // Leave the outermost pixels dark. Each vector reads the four neighbours
            // of its pixels without crossing the left or right edge of the image.
            int i = y * w + 1, end = (y + 1) * w - 1;
            if (Vector.IsHardwareAccelerated)
            {
                for (; i <= end - Vector<float>.Count; i += Vector<float>.Count)
                {
                    var gx = new Vector<float>(s, i + 1) - new Vector<float>(s, i - 1);
                    var gy = new Vector<float>(s, i + w) - new Vector<float>(s, i - w);
                    Vector.SquareRoot(gx * gx + gy * gy).CopyTo(e, i);
                }
            }
            for (; i < end; i++)
            {
                float gx = s[i + 1] - s[i - 1], gy = s[i + w] - s[i - w];
                e[i] = MathF.Sqrt(gx * gx + gy * gy);
            }
        });
        var sample = new float[(w * h + 15) / 16]; for (int i = 0, j = 0; i < e.Length && j < sample.Length; i += 16, j++) sample[j] = e[i];
        System.Array.Sort(sample); var top = System.MathF.Max(1e-4f, sample[(int)(sample.Length * .992f)]);
        Parallel.For(0, h, y => { for (int x = 0, i = y * w; x < w; x++, i++) e[i] = System.MathF.Pow(System.Math.Clamp(e[i] / top, 0, 1), .8f); });
        return e;
    }

    /// <summary>A Gaussian blur of about the given standard deviation, as three box blurs across and three down; each costs the same at any size.
    /// Each box is a running sum over the window x-r..x+r, with the picture's edge pixels repeated beyond it.</summary>
    public static float[] Blur(float[] src, int w, int h, float sigma)
        => Blur(src, w, h, sigma, null);

    static float[] Blur(float[] src, int w, int h, float sigma, float[]? scratch)
    {
        if (sigma < .5f) return (float[])src.Clone();
        // Three boxes whose widths together give the wanted spread (Wells, 1986).
        var ideal = System.MathF.Sqrt(12 * sigma * sigma / 3 + 1); int lo = (int)ideal; if (lo % 2 == 0) lo--; int hi = lo + 2;
        var m = (int)System.MathF.Round((12 * sigma * sigma - 3 * lo * lo - 12 * lo - 9) / (-4 * lo - 4));
        scratch ??= GC.AllocateUninitializedArray<float>(w * h);
        var result = src.Length == w * h ? GC.AllocateUninitializedArray<float>(src.Length) : (float[])src.Clone();
        for (int p = 0; p < 3; p++)
        {
            int r = ((p < m ? lo : hi) - 1) / 2;
            Across(p == 0 ? src : result, scratch, w, h, r);
            Down(scratch, result, w, h, r);
        }
        return result;
    }
    static void Across(float[] s, float[] d, int w, int h, int r) => Parallel.For(0, h, y =>
    {
        int row = y * w; float inv = 1f / (r + r + 1), acc = s[row] * (r + 1);
        for (int x = 0; x < r; x++) acc += s[row + System.Math.Min(x, w - 1)];
        // Only the ends of the scanline need to repeat the boundary pixel.
        int i = 0;
        for (; i <= r && i < w; i++) { acc += s[row + Math.Min(i + r, w - 1)] - s[row]; d[row + i] = acc * inv; }
        for (; i < w - r; i++) { acc += s[row + i + r] - s[row + i - r - 1]; d[row + i] = acc * inv; }
        for (; i < w; i++) { acc += s[row + w - 1] - s[row + i - r - 1]; d[row + i] = acc * inv; }
    });

    static void Down(float[] s, float[] d, int w, int h, int r)
    {
        // Each lane carries one column's running sum, in the same order as the scalar blur.
        // Walk short contiguous strips so nearby columns share cache lines and a worker.
        const int strip = 128;
        int lanes = Vector<float>.Count;
        float inv = 1f / (r + r + 1);
        Parallel.For(0, (w + strip - 1) / strip, block =>
        {
            int start = block * strip, end = Math.Min(start + strip, w);
            int count = Vector.IsHardwareAccelerated ? (end - start) / lanes : 0;
            if (count > 0)
            {
                Span<Vector<float>> sums = stackalloc Vector<float>[count];
                for (int i = 0; i < count; i++)
                    sums[i] = new Vector<float>(s, start + i * lanes) * (r + 1);
                for (int y = 0; y < r; y++)
                {
                    int row = Math.Min(y, h - 1) * w + start;
                    for (int i = 0; i < count; i++) sums[i] += new Vector<float>(s, row + i * lanes);
                }
                for (int y = 0; y < h; y++)
                {
                    int add = Math.Min(y + r, h - 1) * w + start, remove = Math.Max(y - r - 1, 0) * w + start;
                    for (int i = 0; i < count; i++)
                    {
                        int offset = i * lanes;
                        sums[i] += new Vector<float>(s, add + offset) - new Vector<float>(s, remove + offset);
                        (sums[i] * inv).CopyTo(d, y * w + start + offset);
                    }
                }
            }
            // Partial vectors at the right edge, or the entire strip without hardware SIMD.
            for (int x = start + count * lanes; x < end; x++)
            {
                float acc = s[x] * (r + 1);
                for (int y = 0; y < r; y++) acc += s[Math.Min(y, h - 1) * w + x];
                for (int y = 0; y < h; y++) { acc += s[Math.Min(y + r, h - 1) * w + x] - s[Math.Max(y - r - 1, 0) * w + x]; d[y * w + x] = acc * inv; }
            }
        });
    }
}
