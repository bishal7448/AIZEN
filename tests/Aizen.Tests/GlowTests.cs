using Aizen.Core;

namespace Aizen.Tests;

public class GlowTests
{
    static byte[] Picture(int w, int h, Func<int, int, byte> grey)
    {
        var p = new byte[w * h * 4];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { var v = grey(x, y); int i = (y * w + x) * 4; p[i] = p[i + 1] = p[i + 2] = v; p[i + 3] = 255; }
        return p;
    }

    [Fact]
    public void A_blur_keeps_an_even_picture_even_and_keeps_all_the_light()
    {
        int w = 64, h = 48; var flat = Enumerable.Repeat(.4f, w * h).ToArray();
        Assert.All(Glow.Blur(flat, w, h, 6), v => Assert.Equal(.4f, v, 3));
        var dot = new float[w * h]; dot[24 * w + 32] = 1; var b = Glow.Blur(dot, w, h, 3);
        Assert.Equal(1, b.Sum(), 2); Assert.True(b[24 * w + 32] < .2f); Assert.True(b[24 * w + 35] > 0);
        Assert.Equal(b[24 * w + 30], b[24 * w + 34], 3);   // spreads evenly to both sides
    }

    [Fact]
    public void Edges_light_up_where_the_picture_changes()
    {
        int w = 80, h = 40; var lum = new float[w * h]; for (int i = 0; i < lum.Length; i++) lum[i] = i % w < 40 ? .1f : .9f;
        var e = Glow.Edges(lum, w, h); int row = 20 * w;
        Assert.True(e[row + 40] > .9f); Assert.True(e[row + 10] < .01f); Assert.True(e[row + 70] < .01f);
    }

    [Theory] [InlineData("neon")] [InlineData("hologram")] [InlineData("night")]
    public void Every_look_draws_the_lines_and_leaves_plain_areas_dark(string look)
    {
        int w = 120, h = 60; var p = Picture(w, h, (x, y) => (byte)(x is > 40 and < 80 && y is > 15 and < 45 ? 230 : 20));
        var o = Glow.Draw(p, w, h, look);
        Assert.Equal(p.Length, o.Length); Assert.All(Enumerable.Range(0, w * h), i => Assert.Equal(255, o[i * 4 + 3]));
        int Bright(int x, int y) { int i = (y * w + x) * 4; return o[i] + o[i + 1] + o[i + 2]; }
        Assert.True(Bright(41, 30) > Bright(5, 5) + 120, $"{look}: edge {Bright(41, 30)}, corner {Bright(5, 5)}");
    }

    [Fact]
    public void Neon_is_blue_on_AIZENs_side_and_violet_on_ERENs()
    {
        int w = 200, h = 40; var p = Picture(w, h, (x, y) => (byte)(x % 20 < 10 ? 220 : 30));
        var o = Glow.Draw(p, w, h, "neon", aizenX: .25f, erenX: .75f);
        // Averaged over each side: right on a line the glow is white.
        double RedOverGreen(int x0, int x1) { double d = 0; for (int x = x0; x < x1; x++) { int i = (20 * w + x) * 4; d += o[i + 2] - o[i + 1]; } return d / (x1 - x0); }
        Assert.True(RedOverGreen(0, 50) < -10, "AIZEN's side is blue"); Assert.True(RedOverGreen(150, 200) > 10, "EREN's side is violet");
    }

    [Fact] public void An_unknown_look_is_refused() => Assert.Throws<ArgumentException>(() => Glow.Draw(new byte[16], 2, 2, "sepia"));
}
