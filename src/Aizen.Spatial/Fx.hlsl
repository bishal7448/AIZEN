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
// The picture's iris takes the identity's colour where it is coloured (lids and lashes stay as they are), its pupil turns void-black
// with a white-blue rim, crystal sparks twinkle in it, and the instrument stands round it: a dashed ring, turning arcs, 120 ticks.
// The quad reaches 1.62 iris radii.  a: ignition, pupil (in iris radii), identity, voice level    b: clock, flash, presence, breath
// c: grey, tighten, strength, arc angle    tex: the wallpaper exactly as the desktop shows it
float4 ps_wall(I i) : SV_Target
{
    const float E = 1.62; float2 p = (i.t * 2 - 1) * E; float q = length(p), w = max(fwidth(q), .004), th = atan2(p.x, -p.y), tq = th / TAU, ph = c.w / TAU;
    float id = a.z, lv = a.w, k = c.z * (.30 + .70 * a.x), br = b.w, tg = 1 - .06 * c.y, clk = b.x; float3 G = lerp(CYAN, CRIM, id), Hi = lerp(AZ_HI, ER_HI, id);
    float3 src = tex.Sample(lin, i.h.xy / scr.xy).rgb; float L = dot(src, float3(.30, .59, .11)), mx = max(src.r, max(src.g, src.b)), sat = mx > .001 ? (mx - min(src.r, min(src.g, src.b))) / mx : 0;
    float inIris = smoothstep(1.04 + w, 1.0 - w, q), m = inIris * smoothstep(.10, .28, sat) * step(src.r, src.b);
    float3 rc = G * L / max(dot(G, float3(.30, .59, .11)), .05); rc = lerp(rc, lerp(Hi, 1, .5), smoothstep(.62, 1, L)); rc = lerp(rc, L * float3(.82, .86, .92), c.x);
    float pup = a.y * (1 + .15 * lv), pm = smoothstep(pup + w, pup - w, q); float3 em = 0;
    // crystal sparks
    float2 cell = float2(tq * 64, q * 9), ci = floor(cell), cf = frac(cell) - .5; float h = hash(ci + id * 17), tw = pow(saturate(sin(clk * (1.6 + 1.2 * id) + h * 40) * .5 + .5), 6) * step(.55, h);
    em += Hi * tw * smoothstep(.45, .05, abs(cf.x) + abs(cf.y)) * smoothstep(pup, pup + .15, q) * inIris * 1.4;
    // radial light streaks
    float2 c1 = float2(cos(th), sin(th)); em += Hi * saturate(noise(c1 * 60 + 3) * 1.2 - .45) * smoothstep(pup, pup + .1, q) * smoothstep(1, .6, q) * .35 * (.6 + .4 * sin(clk * .8 + th * 3));
    // the pupil's rim light, and a halo breathing round the iris
    em += lerp(Hi, 1, .6) * exp(-pow((q - pup) / .03, 2)) * .9 + Hi * exp(-pow((q - pup) / .09, 2)) * .25 + G * exp(-pow(max(q - 1, 0) / .18, 2)) * .22 * (.55 + .45 * br);
    // the instrument: dashed ring, arcs (three soft for AIZEN, two sharp for EREN), 120 ticks with a long one every tenth, a hairline
    em += lerp(G, Hi, .3) * ring_(q, 1.10 * tg, .008, w) * step(.45, frac(tq * 56 - ph * .3)) * .9;
    float aa = w / (TAU * max(q, .05)), m3 = 0, m2 = 0;
    [unroll] for (int j = 0; j < 3; j++) m3 = max(m3, smoothstep(.085 + aa, .085 - aa, abs(frac(tq - ph - j / 3.0 + .5) - .5)));
    [unroll] for (int j2 = 0; j2 < 2; j2++) m2 = max(m2, smoothstep(.115 + aa, .115 - aa, abs(frac(tq + ph * 1.6 - j2 * .5 + .5) - .5)));
    em += lerp(G, Hi, .2 + .4 * id) * lerp(m3 * ring_(q, 1.25 * tg, .022, w), m2 * ring_(q, 1.25 * tg, .010, w), id) * 1.1 + G * exp(-pow((q - 1.25 * tg) / .06, 2)) * lerp(m3, m2, id) * .3;
    float ti = (tq + ph * .25) * 120, ix = floor(ti + .5), lg = step(fmod(ix + 1200, 10), .5), dp = abs(ti - ix) / 120 * TAU * q, i0 = lerp(1.38, 1.34, lg) * tg, i1 = lerp(1.44, 1.50, lg) * tg;
    em += lerp(G, Hi, .2 + .6 * lg) * smoothstep(.006 + w * .6, .006 - w * .6, dp) * smoothstep(i0 - w, i0 + w, q) * smoothstep(i1 + w, i1 - w, q) * lerp(.6, 1.1, lg);
    em += G * ring_(q, 1.56 * tg, .004, w) * .5 + Hi * b.y * exp(-q * q * 2) * .8;
    em *= k * (1.0 + .45 * br) * (1 + .5 * lv); em = lerp(em, dot(em, float3(.30, .59, .11)) * float3(.82, .86, .92), c.x);
    float4 o = lerp(float4(rc * m, m), float4(.004, .006, .010, 1), pm); o.rgb += em; return o * col.a * b.z;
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
