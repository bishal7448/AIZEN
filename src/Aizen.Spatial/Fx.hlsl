// Everything V2 draws. Colours are display-referred and premultiplied, because that is how the desktop compositor blends.
// Units are pixels: x right, y down, z away from the viewer. z = 0 lands exactly on the pixel grid.
cbuffer F : register(b0) { row_major float4x4 vp; float4 scr; float4 mood; };          // scr: w, h, time, scale   mood: advanced, sweep, original eye, eye distance
cbuffer O : register(b1) { row_major float4x4 world; float4 col, a, b, c; };
cbuffer H : register(b2) { float4 hist[24]; };                                          // the last 96 real sound levels, newest first
Texture2D tex : register(t0); Texture2D tex2 : register(t1); SamplerState lin : register(s0);
static const float PI = 3.14159265, TAU = 6.2831853;
// AIZEN: glow #57ADED, highlight #96D7FF, ground #04101E.  EREN: glow #A878F0, highlight #CDAFFF. CYAN and CRIM keep their old names in code.
static const float3 ICE = float3(.93, .97, 1), CYAN = float3(.341, .678, .929), CRIM = float3(.659, .471, .941), NAVY = float3(.016, .063, .118), AZ_HI = float3(.588, .843, 1), ER_HI = float3(.804, .686, 1);

struct V { float3 p : POSITION; float3 n : NORMAL; float2 t : TEXCOORD; };
struct I { float4 h : SV_Position; float3 w : W; float3 n : N; float2 t : T; };
I vs(V v) { I o; float4 w = mul(float4(v.p, 1), world); o.h = mul(w, vp); o.w = w.xyz; o.n = mul(v.n, (float3x3)world); o.t = v.t; return o; }

float hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float noise(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y); }
float ease(float t) { t = saturate(t); return t * t * (3 - 2 * t); }
float3 accent() { return lerp(CYAN, CRIM, mood.x); }

// ---- Machined titanium under two studio softboxes ----------------------------------------------------------------------
float3 env(float3 r)
{
    float up = -r.y * .5 + .5; float3 e = lerp(float3(.015, .020, .026), float3(.11, .135, .155), up * up);
    float key = smoothstep(.78, .93, dot(r, normalize(float3(-.52, -.70, -.49)))); e += key * float3(.95, 1.0, 1.04) * 1.25;
    float rim = smoothstep(.10, 0, abs(r.x - .62)) * smoothstep(-.7, .1, -r.y); e += rim * accent() * .38;
    float run = smoothstep(.16, 0, abs(r.x * .8 + r.y * .6 - mood.y)); e += run * float3(1, 1, 1) * .9;                 // a highlight that travels while parts move
    return e;
}
float4 ps_metal(I i) : SV_Target
{
    float3 n = normalize(i.n), v = normalize(i.w - float3(scr.x * .5, scr.y * .5, -mood.w)); if (dot(n, v) > 0) n = -n;
    float grain = (noise(float2(i.t.x * 3, i.t.y * 240)) - .5) * .06 * a.w; float3 r = reflect(v, normalize(n + float3(grain, grain * .5, 0)));
    float f = .42 + .58 * pow(1 - saturate(-dot(n, v)), 4); float3 k = col.rgb * (.30 + .5 * saturate(dot(n, normalize(float3(-.4, -.75, -.5))))) + env(r) * f * a.y;
    if (b.x > 0)
    {   // the visor frame: near-black, worn, catching a little cold light from above, warm light from below and the glow of its own lamps
        float2 q = i.w.xy; float worn = noise(q * float2(.9, .9)) * .5 + noise(q * .055) * .8 + noise(q * float2(.012, .31)) * .5; float f2 = pow(1 - saturate(-dot(n, v)), 2); float side = sign(q.x - scr.x * .5);
        float cold = pow(saturate(dot(r, normalize(float3(-.15 * side, -.80, -.58)))), 5), warm = pow(saturate(dot(r, normalize(float3(.25 * side, .74, -.62)))), 7), blue = pow(saturate(dot(r, normalize(float3(-.80 * side, .05, -.60)))), 4);
        k = col.rgb * (.35 + .5 * worn) + (float3(.17, .22, .29) * cold + lerp(float3(.21, .150, .105), float3(.15, .10, .24), mood.x) * warm + accent() * .24 * blue) * (.35 + .75 * worn) + accent() * .05 * f2;
        float2 sx = abs(frac(q / float2(157, 211) + .13) - .5); k *= 1 - .55 * smoothstep(.0045, .002, min(sx.x, sx.y * .74));                  // seams between its plates
    }
    k += accent() * a.z; float al = a.x * col.a; return float4(k * al, al);
}

// ---- Holographic glass: a sheet of blue light, denser where the desktop behind is bright or busy ------------------------
// a: reveal, growth direction (0 left, 1 right, 2 down, 3 up), density, chamfer     b: w, h, thinning toward the far edge, front light     c: fill, outline
float4 ps_glass(I i) : SV_Target
{
    float2 s = b.xy, p = i.t * s; float u = a.y < .5 ? i.t.x : a.y < 1.5 ? 1 - i.t.x : a.y < 2.5 ? i.t.y : 1 - i.t.y; float len = a.y < 1.5 ? s.x : s.y;
    float2 q = abs(p - s * .5) - s * .5; float d = max(q.x, q.y); float2 far_ = a.y < .5 ? float2(s.x, s.y) : a.y < 1.5 ? float2(0, s.y) : a.y < 2.5 ? float2(s.x, s.y) : float2(s.x, 0);
    float cut = (a.w - (abs(p.x - far_.x) + abs(p.y - far_.y))) * .7071; d = max(d, cut);                                  // one corner is taken off, always the one farthest from the rail
    if (s.y > 60) { float2 m = s * .5 - abs(p - s * .5); d = max(max(q.x, q.y), (a.w - (m.x + m.y)) * .7071); }           // larger sheets lose all four corners
    float w = max(fwidth(d), .7), in_ = smoothstep(w * .5, -w * .5, d); float front = (a.x * 1.02 - u) * len; in_ *= smoothstep(0, 1.2, front);
    float thin = lerp(1, lerp(b.z, 1, saturate((a.z - .70) / .2) * .8), ease((u - .35) / .65)); float dens = a.z * thin; float2 g = p / s;
    float3 tint = (s.y > 60 ? lerp(float3(.003, .022, .046), float3(.026, .010, .058), mood.x) : lerp(float3(.006, .046, .100), float3(.060, .026, .128), mood.x)) * lerp(1.30, .80, g.y);             // lit from above
    float4 o = float4(tint * dens, dens); float3 li = lerp(accent(), ICE, .45);
    o.rgb += accent() * (exp(min(d, 0) / 9) * .13 + exp(min(d, 0) / 46) * .075) * saturate(len / 120);                                                  // light gathers in the edge of the sheet
    o = lerp(o, float4(accent() * .62, .94), c.x);
    float2 cn = s * .5 - abs(p - s * .5); float hot = s.y > 60 ? smoothstep(64, 20, cn.x + cn.y) + smoothstep(3, 0, p.y) * smoothstep(6, 0, abs(p.x - s.x * .30) - s.x * .09) * .8 + smoothstep(3, 0, s.y - p.y) * smoothstep(6, 0, abs(p.x - s.x * .74) - s.x * .07) * .8 : 0;
    float edge = smoothstep(w * 1.2, 0, abs(d + .9)) * (c.y > 0 ? c.y : s.y > 60 ? .46 + .54 * saturate(hot) : .72 * lerp(1, .62, g.y)); li *= 1 + .9 * saturate(hot); o.rgb = lerp(o.rgb, li, edge); o.a = saturate(o.a + edge * .8);
    if (b.y > 100) { float2 c2 = abs(frac(p / 9) - .5); o.rgb += li * smoothstep(.40, .50, min(c2.x, c2.y)) * .030 * lerp(1, .25, g.y); o.rgb += accent() * exp(-g.y * 6) * .050; }   // a fine grid of points, strongest where the light enters
    float sheen = smoothstep(.30, 0, abs(g.x * .75 + g.y * .5 - .34 - mood.y * .05)) * .035; o.rgb += li * sheen * thin;
    o.rgb += accent() * (smoothstep(34, 0, front) * .45 + smoothstep(2.5, 0, front) * 1.6) * b.w * step(0, front);         // the advancing edge is hot, then cools
    return o * in_ * col.a;
}

// ---- Words -------------------------------------------------------------------------------------------------------------
// a: reveal, shadow, split, hot front     b: w, h in pixels
float4 ps_text(I i) : SV_Target
{
    float2 t = i.t; float f = a.x * 1.35 - t.x; float on = saturate(f / .22); float lag = (1 - on) * (1 - on);
    if (a.z > 0) { float band = floor(t.y * 14); float k = (hash(float2(band, floor(scr.z * 24))) - .5) * a.z; t.x += k * .10; }   // optical split, our own, on our own letters
    float4 x = tex.SampleBias(lin, t + float2(0, lag * .10), -.6); if (a.z > 0) { x.r = tex.Sample(lin, t + float2(.006 * a.z, 0)).r; x.b = tex.Sample(lin, t - float2(.006 * a.z, 0)).b; }
    float sh = max(tex.SampleLevel(lin, t, 3.2).a, tex.SampleLevel(lin, t, 4.2).a * .9) * a.y;
    float3 hue = lerp(col.rgb, float3(.90, .86, 1), mood.x * saturate((col.b - col.g) * 12));                                 // quiet blue words turn lilac with the rest of the interface
    float4 o = x * float4(hue, 1); o.rgb += x.a * accent() * smoothstep(.16, 0, abs(f - .06)) * a.w * 1.6;
    sh = saturate(sh * 1.1); o = o + float4(NAVY * sh, sh) * (1 - o.a); return o * on * col.a;
}

// ---- Pictures: slices slide together, then the picture is whole --------------------------------------------------------
// a: reveal, feather bottom, dim, slices    b: w, h, chamfer, -
float4 ps_image(I i) : SV_Target
{
    float2 t = i.t, s = b.xy; float n = a.w, k = floor(t.y * n); float on = ease((a.x * 1.6 - k / n * .6)); float side = fmod(k, 2) * 2 - 1;
    t.x += side * pow(1 - on, 3) * .35; float in_ = step(0, t.x) * step(t.x, 1) * on;
    float2 p = i.t * s; float2 q = abs(p - s * .5) - s * .5; float d = max(q.x, q.y); d = max(d, (b.z - (p.x + p.y)) * .7071); in_ *= smoothstep(.8, -.8, d);
    float3 x = tex.Sample(lin, t).rgb; float g = dot(x, float3(.30, .59, .11)); x = lerp(x, g * float3(.74, .96, 1.22), .42); x = x * a.z;
    float al = in_ * smoothstep(0, a.y, 1 - i.t.y) * col.a; float seam = smoothstep(1.2, 0, abs(frac(t.y * n) - .5 - .5) * s.y / n) * (1 - on);
    return float4(x + accent() * seam, 1) * al;
}

// ---- Precision lines and arcs. Light with substance: they cover what is behind them, so they also read on white --------
// line  a: draw 0..1, glow, dash, taper    b: w, h
float4 ps_line(I i) : SV_Target
{
    float2 s = b.xy, p = i.t * s; float y = abs(p.y - s.y * .5), th = b.z * .5; float w = max(fwidth(p.y), .6);
    float l = smoothstep(th + w * .5, th - w * .5, y) * step(i.t.x, a.x); if (a.z > 0) l *= step(frac(p.x / a.z), .5); l *= lerp(1, 1 - i.t.x, a.w);
    float g = exp(-y * y / (s.y * s.y * .045)) * a.y * step(i.t.x, a.x) * lerp(1, 1 - i.t.x, a.w); float al = l * col.a; return float4(col.rgb * (al + g * col.a), saturate(al + g * .25 * col.a));
}
// arc   a: radius, width, start, sweep (turns)    b: size, glow, tail, round    c.x: ticks
float4 ps_arc(I i) : SV_Target
{
    float2 p = (i.t - .5) * b.x; float r = length(p), th = atan2(p.x, -p.y) / TAU; float k = frac(th - a.z); if (a.w < 0) k = frac(-(th - a.z)); float sw = abs(a.w);
    float w = max(fwidth(r), .6), ring = smoothstep(a.y * .5 + w * .5, a.y * .5 - w * .5, abs(r - a.x)); float edge = w / (TAU * max(r, 1));
    float on = sw >= 1 ? 1 : smoothstep(sw + edge, sw - edge, k) * smoothstep(0, edge, k + edge * .5); if (c.x > 0) { float q = abs(frac(th * c.x) - .5) / c.x * TAU * r; on *= smoothstep(.5 + w, .5 - w * .2, (.5 / c.x * TAU * r) - q); }
    on *= lerp(1, saturate(k / max(sw, .001)), b.z); float past = sw >= 1 ? 0 : max(0, min(k - sw, 1 - k)) * TAU * r; float fall = a.y * 1.1 + 2.5; float g = exp(-(pow(r - a.x, 2) + past * past) / (fall * fall)) * b.y * (sw >= 1 ? on : lerp(1, saturate(k > sw + (1 - sw) * .5 ? 0 : k / max(sw, .001)), b.z)) * ease((abs(r - a.x) < fall * 3) ? 1 : 0); float al = ring * on * col.a; return float4(col.rgb * (al + g * col.a), saturate(al + g * .22 * col.a));
}
float4 ps_glow(I i) : SV_Target { float2 p = i.t * 2 - 1; float r = dot(p, p); float g = exp(-r * 5) * saturate(1 - r); return float4(col.rgb * g * col.a, g * col.a * a.x); }
float4 ps_disc(I i) : SV_Target { float2 p = (i.t - .5) * b.x; float r = length(p); float w = max(fwidth(r), .6); float m = smoothstep(a.x + w * .5, a.x - w * .5, r) * col.a; m *= lerp(1, smoothstep(a.x, a.x * .2, r), a.y); return float4(col.rgb * m, m); }

// ---- The eye: "infinite blue", drawn for this project ------------------------------------------------------------------
// From the middle out: a void-black pupil with a soft white-blue light on its rim, fine radial fibres, a dashed ring, arcs that
// turn (three soft ones for AIZEN, two sharp ones for EREN) and a scale of 120 ticks with a longer one every tenth, under one clear dome.
// a: ignition, pupil, identity (0 AIZEN, 1 EREN), voice level    b: fibre turn, flash, presence, breath    c: grey, tighten, strength    col: arc angle, look x, look y
float ring_(float r, float at, float half_, float w) { return smoothstep(half_ + w, half_ - w, abs(r - at)); }
float4 ps_iris(I i) : SV_Target
{
    float2 p = (i.t * 2 - 1) * 1.05; float r0 = length(p), w = max(fwidth(r0), .003); if (r0 > 1 + w) discard;
    float id = a.z, lv = a.w, lit = (.30 + .70 * a.x) * c.z, glow = lit * (.72 + .38 * b.w) * (1 + .55 * lv), detail = saturate((1 / w - 26) / 40);
    float3 G = lerp(CYAN, CRIM, id), Hi = lerp(AZ_HI, ER_HI, id), N = float3(p, sqrt(saturate(1 - r0 * r0)));
    float2 e = p - float2(col.g, col.b) * .10 * N.z; float r = length(e), th = atan2(e.x, -e.y), tq = th / TAU, ph = col.r / TAU;   // the iris sits under the glass, so a look moves it a little
    float tg = 1 - .06 * c.y, pup = a.y * (1 + .10 * lv), R1 = .60 * tg, R2 = .68 * tg, R3 = .78 * tg, R4 = .89 * tg;
    float3 k = NAVY * (.55 + .7 * smoothstep(1, .25, r)), em = 0;
    // fine radial fibres between the pupil and the edge of the iris
    float u = saturate((r - pup) / max(R1 - pup, .01)); float2 c1 = float2(cos(th + b.x), sin(th + b.x));
    float f1 = noise(c1 * 23 + u * 1.3 + 3), f2 = noise(c1 * 57 + u * 2.6 + 9), f3 = noise(c1 * 121 + u * 3.4 + 21); float fib = saturate(f1 * .45 + f2 * .38 + f3 * .32 - .25); fib = fib * fib * 2.2;
    float iris = smoothstep(pup - w, pup + w, r) * smoothstep(R1 + w, R1 - 2 * w, r); em += lerp(G * .14, lerp(G, Hi, .45), fib) * iris * (1 - .62 * u);
    // the pupil: void black, and a soft white-blue light round its rim
    k = lerp(k, float3(.002, .003, .006), smoothstep(pup + w, pup - w, r)); em += Hi * exp(-pow((r - pup) / .032, 2)) * .50 + lerp(Hi, 1, .65) * exp(-pow((r - pup) / .010, 2)) * .45;
    // a dashed ring
    em += lerp(G, Hi, .3) * ring_(r, R2, .0055, w) * step(.42, frac(tq * 48 - b.x * .5)) * lerp(.35, .85, detail);
    // the arcs that turn
    float aa = w / (TAU * max(r, .05)), m3 = 0, m2 = 0;
    [unroll] for (int j = 0; j < 3; j++) m3 = max(m3, smoothstep(.085 + aa, .085 - aa, abs(frac(tq - ph - j / 3.0 + .5) - .5)));
    [unroll] for (int j2 = 0; j2 < 2; j2++) m2 = max(m2, smoothstep(.12 + aa, .12 - aa, abs(frac(tq + ph * 1.6 - j2 * .5 + .5) - .5)));
    em += lerp(G, Hi, .25 + .35 * id) * lerp(m3 * ring_(r, R3, .016, w), m2 * ring_(r, R3, .0075, w), id) * 1.05 + G * exp(-pow((r - R3) / .05, 2)) * lerp(m3, m2, id) * .22;
    // 120 ticks, a longer one every tenth, turning slowly the other way
    float ti = (tq + ph * .25) * 120, ix = floor(ti + .5), lg = step(fmod(ix + 1200, 10), .5), dp = abs(ti - ix) / 120 * TAU * r, i0 = R4 - lerp(.020, .050, lg), i1 = R4 + lerp(.008, .020, lg);
    em += lerp(G, Hi, .2 + .5 * lg) * smoothstep(.0055 + w * .6, .0055 - w * .6, dp) * smoothstep(i0 - w, i0 + w, r) * smoothstep(i1 + w, i1 - w, r) * lerp(.75, 1.1, lg) * lerp(lg, 1, detail);
    // the seat of the dome, and light from inside on activation
    em += G * ring_(r0, .968, .004, w) * .65 + G * exp(-pow((r0 - .99) / .02, 2)) * .25 + Hi * b.y * exp(-r * r * 3.2) * .8;
    k += em * glow;
    // the dome: one clear surface whose reflection stays put while the eye turns under it
    float2 hl = float2((p.x + .36) * .88 + (p.y + .43) * -.47, (p.y + .43) * .88 + (p.x + .36) * .47); k += float3(1, .99, .98) * smoothstep(1.10, .80, length(hl / float2(.200, .065))) * .50 * lit;
    k += lerp(G, 1, .3) * pow(1 - N.z, 3) * .50 * lit;
    float l = dot(k, float3(.30, .59, .11)); k = lerp(k, l * float3(.80, .84, .90), c.x);                 // off: grey
    float al = smoothstep(1 + w, 1 - w, r0) * col.a * saturate(.25 + a.x * 2) * b.z; return float4(k, .985) * al;
}
// ---- An eye on the desktop's own picture --------------------------------------------------------------------------------
// Anime crystal eye meets instrument. The picture's iris takes the identity's colour pixel by pixel (lids, lashes and skin stay
// as they are), its pupil turns void-black with a white rim, facets catch the light in turn and rays burst from the pupil. Round it:
// hairlines, a segmented data band, a fine band, a few warm arcs, 120 ticks, a crosshair, a dark notched frame on the open side
// with small instruments, and a loose field of points. The quad reaches 2.5 radii; every length below is in radii, every width in pixels.
// a: ignition, pupil (in radii), identity, voice level     b: clock, wake sweep (0..1, 0 = none), presence, breath
// c: grey, tighten, strength, spin                         col: frame start and end (turns, clockwise from up), state (0 idle 1 listen 2 think 3 speak), alpha
float sectorOn(float tq, float s0, float s1) { float span = frac(s1 - s0 + 1); return step(frac(tq - s0 + 1), span); }
float4 ps_wall(I i) : SV_Target
{
    const float E = 2.5; float2 p = (i.t * 2 - 1) * E; float q = length(p), px = max(fwidth(q), .002), th = atan2(p.x, -p.y), tq = frac(th / TAU + 1), sp = c.w;
    float id = a.z, lv = a.w, k = c.z * (.30 + .70 * a.x), br = b.w, tg = 1 - .06 * c.y, clk = b.x, st = col.z; bool think = st > 1.5 && st < 2.5, listen = st > .5 && st < 1.5;
    float3 G = lerp(CYAN, CRIM, id), Hi = lerp(AZ_HI, ER_HI, id), Wm = lerp(float3(1, .71, .43), float3(1, .47, .69), id), Wh = float3(.92, .96, 1);
    // 1. the picture's iris, recoloured exactly where it is blue
    float3 src = tex.Sample(lin, i.h.xy / scr.xy).rgb; float L = dot(src, float3(.30, .59, .11));
    float m = smoothstep(1.17, 1.12, q) * smoothstep(.07, .17, src.b - src.r) * smoothstep(.2, .3, src.b);
    float3 rc = G * L / max(dot(G, float3(.30, .59, .11)), .05); rc = lerp(rc, lerp(Hi, 1, .35), smoothstep(.72, 1, L)) * .92; rc = lerp(rc, L * float3(.82, .86, .92), c.x);
    float pup = a.y * (1 + .16 * lv) * (think ? .86 : 1), pm = smoothstep(pup + px, pup - px, q); float3 em = 0;
    float inner = smoothstep(pup, pup + .08, q) * smoothstep(1.02, .92, q);
    // 2. crystal facets: staggered polar cells, each a small diamond that catches the light in its own time
    { float row = floor((q - pup) * 11), off = fmod(row, 2) * .5; float2 cl = float2(tq * 64 + off, (q - pup) * 11); float2 ci = floor(cl), cf = frac(cl) - .5; float h = hash(ci + id * 13.7);
      float tw = .5 + .5 * sin(clk * (1 + 1.6 * hash(ci + 3.1)) * (think ? 2 : 1) + h * 40); float u = saturate((q - pup) / (1 - pup));
      em += lerp(Wh, Hi, saturate(u * 2.2)) * smoothstep(.5, .1, abs(cf.x) * 1.2 + abs(cf.y)) * (.06 + .55 * tw * tw) * (1 - .45 * u) * inner * (1 + .6 * lv) * step(.18, h); }
    // 3. rays from the pupil; one in seven is long and reaches past the iris
    { float n = 96, ri = floor(tq * n + .5), h = hash(float2(ri, 7 + id)), ang = abs(frac(tq * n + .5) - .5) / n * TAU * q; bool lng = h > .86;
      float f = .55 + .45 * sin(clk * 1.7 + h * 50), len = lng ? 1.18 + .45 * f + .3 * lv : .7 + .3 * h; len *= 1 + .15 * lv;
      float ray = smoothstep((lng ? 1.6 : .9) * px, 0, ang) * smoothstep(pup * 1.1, pup * 1.4, q) * smoothstep(len, len * .55, q);
      em += lerp(Wh, Hi, saturate(q / len)) * ray * (lng ? .65 : .3) * f; }
    // 4. the pupil's white rim, a thin ring of colour outside it, and part of a second one that turns
    em += lerp(Wh, Hi, .2) * ring_(q, pup + 1.5 * px, .9 * px, px) * 1.3 + Hi * exp(-pow((q - pup) / .05, 2)) * .3;
    em += Hi * ring_(q, pup * 1.42, .5 * px, px) * .7 + Hi * ring_(q, pup * 1.42 + 3 * px, .3 * px, px) * sectorOn(tq, frac(sp * .08), frac(sp * .08) + .62) * .35;
    // 5. glints: a soft crescent and a slow four-point star
    { float2 g0 = p - float2(-.34, -.42); g0 = float2(g0.x * .8 + g0.y * .6, -g0.x * .6 + g0.y * .8); em += Wh * smoothstep(1, .2, length(g0 / float2(.16, .05))) * .35;
      float2 s0 = p - float2(.5, -.46); float ca = cos(clk * .3), sa = sin(clk * .3); s0 = float2(s0.x * ca - s0.y * sa, s0.x * sa + s0.y * ca); float sr = .2, tw = .6 + .4 * sin(clk * 2.4 + id * 3);
      float star = saturate(1 - abs(s0.x) / sr - abs(s0.y) / (sr * .12)) + saturate(1 - abs(s0.y) / sr - abs(s0.x) / (sr * .12)); em += Wh * star * star * .9 * tw; }
    // 6. hairlines
    em += Hi * (ring_(q, 1.09 * tg, .4 * px, px) * .5 + ring_(q, 1.18 * tg, .4 * px, px) * .28 + ring_(q, 1.68 * tg, .4 * px, px) * .22 + ring_(q, 1.96 * tg, .4 * px, px) * .14);
    // 7. the data band: 84 blocks, some missing, the lit ones flicker (with the voice while listening, fast while thinking)
    { float n = 84, t1 = frac(tq - sp * .55 / TAU + 2) * n, bi = floor(t1), f = frac(t1), on = step(.22, hash(float2(bi, 1 + id))), wd = .45 + .45 * hash(float2(bi, 2 + id));
      float hot = step(.55 - (listen ? lv * 1.2 : 0), sin(clk * (think ? 9 : 3) + hash(float2(bi, 3)) * 40)); float band = smoothstep(1.24 * tg - px, 1.24 * tg, q) * smoothstep(1.33 * tg + px, 1.33 * tg, q);
      em += lerp(G * .38, Hi * .95, hot) * band * on * step(f, wd); }
    { float n = 220, t1 = frac(tq + sp * .32 / TAU + 2) * n, bi = floor(t1), f = frac(t1), h = hash(float2(bi, 9 + id)), band = smoothstep(1.38 * tg - px, 1.38 * tg, q) * smoothstep(1.43 * tg + px, 1.43 * tg, q);
      em += lerp(G * .45, Wh * .9, step(.9, h)) * band * step(.35, hash(float2(bi, 5 + id))) * step(f, .55); }
    // 8. three warm arcs, longer while thinking
    [unroll] for (int j = 0; j < 3; j++) { float s0 = hash(float2(j, 21 + id)) + sp * (.9 + j * .3) / TAU, len = (.18 + .3 * hash(float2(j, 22 + id))) / TAU * (think ? 1.8 : 1);
      em += Wm * ring_(q, (1.355 - j * .012) * tg, 1.2 * px, px) * sectorOn(tq, frac(s0), frac(s0) + len) * .9; }
    // 9. 120 ticks, a long one every tenth
    { float ti = (tq + sp * .22 / TAU) * 120, ix = floor(ti + .5), lg = step(fmod(ix + 1200, 10), .5), dp = abs(ti - ix) / 120 * TAU * q, i0 = lerp(1.53, 1.5, lg) * tg, i1 = lerp(1.58, 1.62, lg) * tg;
      em += lerp(G * .5, Hi, lg) * smoothstep(lerp(.4, .8, lg) * px + px * .5, lerp(.4, .8, lg) * px - px * .5, dp) * smoothstep(i0 - px, i0, q) * smoothstep(i1 + px, i1, q); }
    // 10. a crosshair broken where the eye is, and four small crosses
    { float2 ap = abs(p); float lx = smoothstep(.6 * px, 0, ap.y) * step(1.72, ap.x) * step(ap.x, 2.3), ly = smoothstep(.6 * px, 0, ap.x) * step(1.72, ap.y) * step(ap.y, 2.3);
      float2 dq = ap - 1.86 * .7071; float cr = (smoothstep(.6 * px, 0, abs(dq.y)) * step(abs(dq.x), 4 * px) + smoothstep(.6 * px, 0, abs(dq.x)) * step(abs(dq.y), 4 * px));
      em += Hi * saturate(lx + ly + cr) * .35; }
    // 11. the field of points: loose clusters of dots and a few squares, drifting
    { float n = 160, a1 = frac(tq + (clk * .02) / TAU * lerp(1, 1.6, id)) * n, ai = floor(a1), af = frac(a1) - .5, rr = (q - 1.9) * 14, ri = floor(rr), rf = frac(rr) - .5;
      float h = hash(float2(ai, ri + 31 * id)), cl = step(.45, noise(float2(ai / n * 9 + id * 5, 1.3))), dsz = .18 + .22 * hash(float2(ai, ri + 7)), sq = step(.8, hash(float2(ai, ri + 3)));
      float2 d2 = float2(af * TAU * q / n * 14, rf); float dot_ = lerp(smoothstep(dsz, dsz * .6, length(d2)), step(max(abs(d2.x), abs(d2.y)), dsz * .8), sq);
      em += lerp(Hi, Wm, sq * step(.9, h)) * dot_ * step(.78, h) * cl * step(1.9, q) * step(q, 2.45) * (.25 + .6 * (.5 + .5 * sin(clk * 2 + h * 30))); }
    em *= k * (1.0 + .35 * br) * (1 + .5 * lv);
    // 12. the dark notched frame on the open side, with a barcode, three dials and a level trace on it
    float4 o = float4(rc * m, m); o = lerp(o, float4(.004, .006, .010, 1), pm);
    { float span = frac(col.y - col.x + 1), u = frac(tq - col.x + 1) / span, inside = step(frac(tq - col.x + 1), span); float part = floor(u * 5), pu = frac(u * 5), gapw = .03 / (span * TAU) * 5;
      float r0 = 1.72 * tg, r1 = (fmod(part, 2) > .5 ? 1.86 : 1.86 + 6 * px / 1) * tg, body = inside * step(gapw, pu) * step(pu, 1 - gapw) * smoothstep(r0 - px, r0, q) * smoothstep(r1 + px, r1, q);
      float edge = body * (1 - smoothstep(0, 1.2 * px, min(q - r0, r1 - q)));
      float ang = (u * span) * TAU * q;   // arc length from the frame's start, in radii
      float bc = step(.12, u) * step(u, .12 + 14 * .012 / (span * TAU)) * step(.5, hash(float2(floor((u - .12) * span * TAU / .012), floor(clk * 6) + id))) * step(abs(frac((u - .12) * span * TAU / .012) - .5), .25) * step(r0 + 3 * px, q) * step(q, r1 - 3 * px);
      float dials = 0; [unroll] for (int j = 0; j < 3; j++) { float da = col.x + span * (.44 + j * .07), cx = sin(da * TAU), cy = -cos(da * TAU); float2 dc = p - float2(cx, cy) * (r0 + r1) * .5; float dr = length(dc), dth = frac(atan2(dc.x, -dc.y) / TAU + 1), v = frac(.82 - j * .18 + .06 * sin(clk + j));
        dials += ring_(dr, 4.2 * px, .8 * px, px) * (.25 + .75 * step(dth, v)); }
      float tr = 0; { float tu = (u - .74) * span * TAU / .011; float hgt = (r1 - r0 - 6 * px) * (.5 + .5 * sin(floor(tu) * .9 + clk * 4) * (.3 + lv)); tr = step(0, tu) * step(tu, 24) * step(abs(frac(tu) - .5), .3) * step(r0 + 3 * px, q) * step(q, r0 + 3 * px + hgt); }
      o = lerp(o, float4(.012, .03, .07, 1) * (.62 * k + .1) / max(.62 * k + .1, .001), body * (.62 * k + .1));
      em += Hi * (edge * .55 + bc * .9 + tr * .9) * k + lerp(Hi, Wm, .5) * dials * .9 * k; }
    // 13. waking: a scan line sweeps once round
    if (b.y > 0) { float d = frac(tq - b.y + 1); em += Hi * smoothstep(.095, 0, d) * step(q, 1.9) * step(.3, q) * .35 * (1 - b.y) * k + Hi * smoothstep(1.5 * px, 0, abs(d - .0005) * TAU * q) * step(q, 1.9) * .6 * k; }
    em = lerp(em, dot(em, float3(.30, .59, .11)) * float3(.82, .86, .92), c.x);
    o.rgb += em; return o * col.a * b.z;
}
// The dark rim the cockpit's light sits on. a.x: which edge of the screen (0 top, 1 bottom, 2 left, 3 right)
float4 ps_shade(I i) : SV_Target { float u = a.x < .5 ? i.t.y : a.x < 1.5 ? 1 - i.t.y : a.x < 2.5 ? i.t.x : 1 - i.t.x; float k = 1 - u; k = k * k * (3 - 2 * k) * col.a; return float4(col.rgb * k, k); }

// The world outside the visor: clear enough to work through in the middle, dark toward the rim, so light reads as light. a: centre, rim
float4 ps_visor(I i) : SV_Target { float2 p = (i.t * 2 - 1) * float2(1, .96); float d = length(p); float k = lerp(a.x, a.y, smoothstep(.22, 1.12, d)) * col.a; float3 t = col.rgb * (1 - .6 * smoothstep(.3, 1.1, d)); return float4(t * k, k); }

// A reading in cells of light. a: value, cells, presence     b: w, h
float4 ps_meter(I i) : SV_Target
{
    float x = i.t.x * a.y, f = abs(frac(x) - .5), w = max(fwidth(x), .001); float cell = smoothstep(.39 + w * .5, .39 - w * .5, f) * smoothstep(.5, .5 - 2 / b.y, abs(i.t.y - .5)); float lit = step(floor(x) + .5, a.x * a.y); float tip = exp(-abs(i.t.x - a.x) * 16) * lit;
    float3 k = lerp(col.rgb * .55, lerp(col.rgb, ICE, .35 + .5 * tip) * (1 + tip * .5), lit); float al = cell * lerp(.30, 1, lit) * a.z * col.a; return float4(k * al, al);
}

// Holograms: faces of thin light with bright edges, so the far side shows through.  a: 0 box / 1 floor grid, fill or columns, rows
float4 ps_holo(I i) : SV_Target
{
    float2 fw = max(fwidth(i.t), 1e-4);
    if (a.x > .5) { float2 g = i.t * a.yz, gw = max(fwidth(g), 1e-4); float2 d = abs(frac(g - .5) - .5) / gw; float l = saturate(1.2 - min(d.x, d.y)); float2 c = abs(i.t - .5) * 2; float fade = 1 - .6 * ease(max(c.x, c.y)); float al = (l * .60 + .07) * fade * col.a; return float4(lerp(col.rgb, ICE, .15) * al, al); }
    float2 d = min(i.t, 1 - i.t) / fw; float e = saturate(1.5 - min(d.x, d.y)); float3 n = normalize(i.n); float up = saturate(-n.y), lit = .55 + .45 * abs(n.z) + .5 * up; float rise = lerp(.35, 1, i.t.y); if (up > .5) rise = 1.15;
    float scan = .86 + .14 * step(.5, frac(i.h.y * .25)); float f = a.y * rise * scan; float al = saturate(f + e * .85) * col.a; float3 k = col.rgb * f * lit + lerp(col.rgb, ICE, .50) * e * .95; return float4(k * col.a, al);
}

// A streak of light across the eye. a: core thickness 0..1, skew
float4 ps_flare(I i) : SV_Target { float2 p = i.t * 2 - 1; p.y += p.x * p.x * a.y; float x = abs(p.x), th = a.x * pow(saturate(1 - x), 1.6) + .001; float g = exp(-p.y * p.y / (th * th)) * saturate(1 - x), h = exp(-p.y * p.y / (th * th * .05)) * saturate(1 - x * 1.15); float3 k = col.rgb * g * .55 + lerp(col.rgb, 1, .7) * h; return float4(k * col.a, saturate(g * .5 + h) * col.a); }

// The voice: every bar is a moment of real sound, newest at the bottom, rising up both sides as it ages.
// a: inner radius, reach, owner(1)/AIZEN(0), presence    b.x: size
float4 ps_voice(I i) : SV_Target
{
    float2 p = (i.t - .5) * b.x; float r = length(p), th = atan2(p.x, p.y); float N = 96; float s = (th / TAU + .5) * N * 2 / 2; float id = floor(s), fr = abs(frac(s) - .5); float age = abs(id + .5 - N * .5);
    int n = (int)min(95, age * 1.9); float lv = hist[n / 4][n % 4]; float len = 1.5 + lv * a.y; float w = max(fwidth(r), .6);
    float arc = TAU * r / N; float bar = smoothstep(1.25 + w * .5, 1.25 - w * .5, fr * arc) * smoothstep(a.x - w, a.x, r) * smoothstep(a.x + len + w, a.x + len, r); float fade = 1 - age / (N * .5);
    float3 k = lerp(ICE, accent(), .25 + .6 * a.z); float al = bar * (.20 + .80 * fade) * a.w; return float4(k * al * (1 + lv * .7), al);
}

// ---- Lens: bloom and the final write -----------------------------------------------------------------------------------
struct P { float4 h : SV_Position; float2 t : T; };
P vs_full(uint i : SV_VertexID) { P o; o.t = float2(i == 1 ? 2 : 0, i == 2 ? 2 : 0); o.h = float4(o.t.x * 2 - 1, 1 - o.t.y * 2, 0, 1); return o; }
float4 ps_bright(P i) : SV_Target { float4 x = tex.Sample(lin, i.t); float m = max(x.r, max(x.g, x.b)); return float4(x.rgb * saturate((m - .72) / .5), 0); }
float4 ps_down(P i) : SV_Target { float2 d = b.xy; float4 s = tex.Sample(lin, i.t) * 4; s += tex.Sample(lin, i.t + d * float2(-1, -1)) + tex.Sample(lin, i.t + d * float2(1, -1)) + tex.Sample(lin, i.t + d * float2(-1, 1)) + tex.Sample(lin, i.t + d); return s / 8; }
float4 ps_up(P i) : SV_Target { float2 d = b.xy; float4 s = 0; [unroll] for (int y = -1; y <= 1; y++) [unroll] for (int x = -1; x <= 1; x++) s += tex.Sample(lin, i.t + d * float2(x, y)) * (2 - abs(x)) * (2 - abs(y)); return s / 16 * a.x; }
float4 ps_final(P i) : SV_Target
{
    float4 x = tex.Load(int3(i.h.xy, 0)); float3 g = tex2.Sample(lin, i.t).rgb; x.rgb += g * a.x; float3 over_ = max(x.rgb - .82, 0); x.rgb = min(x.rgb, .82) + .18 * (1 - exp(-over_ / .18));
    float dither = (hash(i.h.xy + frac(scr.z)) - .5) / 255; x.rgb += dither * step(.004, x.a); x.a = saturate(x.a); return x;
}

// ---- The glass card of the side panels, and the small rounded shapes inside them ------------------------------------------
// A rounded sheet, tinted with the identity's light at its top-left and deepening to navy below, a hairline of white round it, a
// brighter line along its top edge and one soft glow outside. The desktop can't be blurred through an overlay, so the sheet is
// denser than the frosted glass it is drawn after. The quad is the shape grown by b.w on every side, to leave room for the glow.
// col: colour, alpha     a: tint at the top-left, body density, hairline, top light     b: width, height, corner radius, margin
// c: outer glow, dark glass (0..1), gradient toward the highlight, mode (0 card, 1 flat fill with a sideways gradient, 2 an upright bar, 3 frosted glass)
// Frosted glass (mode 3) shows the desktop's own picture behind it, blurred (t1, bound for every frame the desktop is in view; scr.w says whether it is),
// lightened, with a soft shine from the top-left and a bright top edge. Over an app there is no picture to blur, so the sheet is a translucent tint.
// For it, a.x is how much of the colour tints the glass (a lit or chosen piece), a.y its density.
float4 ps_card(I i) : SV_Target
{
    float m = b.w; float2 s = b.xy, p = i.t * (s + 2 * m) - m; float r = min(b.z, min(s.x, s.y) * .5);
    float2 q = abs(p - s * .5) - (s * .5 - r); float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - r;
    float w = max(fwidth(d), .5), in_ = smoothstep(w * .5, -w * .5, d); float2 g = saturate(p / s); float3 A = col.rgb, Hi = lerp(A, ICE, .45);
    float4 o = 0;
    if (c.w < .5)
    {
        float t = saturate(g.x * .34 + g.y * .94);
        float3 deep = lerp(float3(.024, .063, .125), float3(.016, .047, .102), t), base = lerp(A * .55, deep, smoothstep(0, .42, t) * (1 - a.x) + a.x * .0);
        base = lerp(base, lerp(float3(.075, .082, .11), float3(.024, .031, .055), t), c.y);
        float al = lerp(a.y * .9, a.y, t); o = float4(base * al, al) * in_;
        float rim = smoothstep(w * 1.3, 0, abs(d + .6)) * in_;
        float top = smoothstep(s.y * .35, 0, p.y) * smoothstep(0, r * 1.2, min(p.x, s.x - p.x) + r * .6);
        o.rgb += lerp(float3(1, 1, 1), Hi, .3) * rim * (a.z + a.w * top); o.a = saturate(o.a + rim * (a.z + a.w * top) * .9);
        float gl = exp(-max(d, 0) / max(m * .32, 1)) * (1 - in_) * c.x; o += float4(A * gl, gl * .55);
    }
    else if (c.w > 2.5)
    {
        float t = saturate(g.x * .34 + g.y * .94), fr = scr.w; float3 bg = tex2.Sample(lin, i.h.xy / scr.xy).rgb * fr;
        float3 tint = lerp(float3(.105, .125, .165), float3(.050, .060, .085), t);
        float3 body = bg * lerp(.52, .32, c.y) + tint * lerp(lerp(.55, 1.25, 1 - fr), .55, c.y);
        body = lerp(body, A * .42 + bg * .22, a.x * .55);
        float sh = saturate(1 - length(g * float2(1, 1.6)) * 1.05); body += lerp(float3(1, 1, 1), Hi, .25) * sh * sh * .085;
        float al = lerp(lerp(.80, .88, c.y), .97, fr) * a.y; o = float4(body * al, al) * in_;
        float rim = smoothstep(w * 1.3, 0, abs(d + .6)) * in_;
        float top = smoothstep(s.y * .30, 0, p.y) * smoothstep(0, r * 1.2, min(p.x, s.x - p.x) + r * .6);
        float3 rc = lerp(float3(1, 1, 1), Hi, .35 + .4 * a.x); o.rgb += rc * rim * (a.z + a.w * top); o.a = saturate(o.a + rim * (a.z + a.w * top) * .9);
        float gl = exp(-max(d, 0) / max(m * .32, 1)) * (1 - in_) * c.x; o += float4(A * gl, gl * .55);
    }
    else if (c.w < 1.5) { float3 f = lerp(A, Hi, g.x * c.z); o = float4(f, 1) * in_; float gl = exp(-max(d, 0) / max(m * .4, 1)) * (1 - in_) * c.x; o += float4(A * gl, gl * .6); }
    else { float3 f = lerp(Hi, A * .8, g.y); float al = lerp(1, .55, g.y); o = float4(f * al, al) * in_; float gl = exp(-max(d, 0) / max(m * .4, 1)) * (1 - in_) * c.x; o += float4(A * gl, gl * .6); }
    return o * col.a;
}

// ---- The result screens: photographs, boards of light dots, and the glow a picture throws round itself ------------------
// b: w, h, corner radius, mode     a: reveal, brightness, bottom shade (or veil spread), hairline     c: dot pitch, centre x, centre y, linear veil
// modes  0 a photograph on a rounded card   1 a photograph drawn in light dots   2 the picture's own colour, blurred, filling the screen
//        3 words drawn in light dots        4 a veil that darkens the desktop     5 a spectrum in dots                 6 the voice in dots
float rbox(float2 p, float2 s, float r) { float2 q = abs(p - s * .5) - (s * .5 - r); return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
float4 ps_photo(I i) : SV_Target
{
    float2 s = b.xy, p = i.t * s; float m = b.w, r = min(b.z, min(s.x, s.y) * .5); float d = rbox(p, s, r), w = max(fwidth(d), .6), in_ = smoothstep(w * .5, -w * .5, d);
    float pitch = max(c.x, 2); float2 cell = (frac(p / pitch) - .5) * pitch, cc = (floor(p / pitch) + .5) * pitch / s; float pw = max(fwidth(p.x), .4);
    float dt = smoothstep(pitch * .36 + pw * .5, pitch * .36 - pw * .5, length(cell));
    if (m < .5)
    {
        float3 x = tex.Sample(lin, i.t).rgb * a.y; x *= 1 - a.z * smoothstep(.38, 1, i.t.y) * .9;
        float rim = smoothstep(w * 1.5, 0, abs(d + .8)) * a.w; float al = in_ * a.x * col.a; return float4(lerp(x, ICE, rim * .7) * al, al);
    }
    if (m < 1.5)
    {
        float3 x = tex.SampleLevel(lin, cc, 1).rgb; float g = dot(x, float3(.30, .59, .11)); g = saturate((g - .32) * 1.9 + .50) * a.y;
        float rev = step(hash(floor(p / pitch)) * .55 + i.t.y * .45, a.x * 1.15); float al = dt * (.10 + .90 * g) * in_ * rev * col.a; return float4(col.rgb * al, al);
    }
    if (m < 2.5)
    {
        float3 x = tex.SampleLevel(lin, i.t, 6).rgb; float g = dot(x, float3(.30, .59, .11)); x = max(lerp(g.xxx, x, 1.7), 0) * a.y;
        float vig = 1 - smoothstep(.10, .78, length((i.t - .5) * float2(1.15, 1.35))); float al = a.x * col.a; return float4(x * vig * al, al);
    }
    if (m < 3.5)
    {
        float k = tex.SampleLevel(lin, cc, 0).a; float rev = step(hash(floor(p / pitch)) * .5 + i.t.x * .5, a.x * 1.2);
        float al = dt * (step(.40, k) * rev + a.w * .9) * col.a; return float4(col.rgb * al, al);
    }
    if (m < 4.5)
    {
        float t = c.w > .5 ? smoothstep(0, 1, i.t.x) : smoothstep(0, a.z, length((i.t - c.yz) * float2(s.x / s.y, 1)));
        float al = lerp(a.x, a.y, t) * col.a; return float4(col.rgb * al, al);
    }
    if (m < 5.5)
    {
        float3 h = saturate(abs(frac(cc.x * .80 + float3(0, .6667, .3333)) * 6 - 3) - 1); h = lerp(h, float3(1, 1, 1), .12);
        float rev = step(cc.x, a.x * 1.1); float al = dt * in_ * rev * col.a; return float4(h * al, al);
    }
    int k = min(95, (int)(floor(cc.x * 48))); float lv = hist[k >> 2][k & 3]; float yy = abs(cc.y - .5) * 2;
    float on = step(yy, saturate(lv * 1.7) * .92 + .07); float al = dt * (on + .10) * in_ * a.x * col.a; return float4(col.rgb * al, al);
}
