// The look of everything in the battle, for both pipelines: soft wrapped light, a sky from above and grass from below, baked soft
// shadows, a bright rim, a glint on metal. Colours come in as they are written (sRGB) and are worked on in linear light.
#ifndef BATTLESIM_LOOK
#define BATTLESIM_LOOK

// set for the whole scene by Materials.Light, as sRGB numbers (_BsLookOn is 1 then); without it the meadow's own
float4 _BsSky, _BsGround, _BsSun;
float _BsLookOn;
// distance paled into the sky: its colour (sRGB), where it begins and one over how far it takes; set by Materials.Haze, none without it
float4 _BsHaze, _BsSpan;
// the islands in the sea, for the foam: x, z, how wide at the water; set by Materials.Shores
float4 _BsIsles[16];
float _BsIsleCount;
// where feet press the grass: x, the ground's height, z, how wide (see Core/Tread.cs); set by Materials.Feet
float4 _BsFeet[24];
float _BsFeetCount;

// A fighter's skin and hair (kind + 10, + 20: FighterModels.Build) wear a tint of his own; kind goes on without it.
float3 BsKin(inout float kind, float3 skin, float3 hair) { float who = floor(kind * 0.1 + 0.05); kind -= who * 10.0; return who < 0.5 ? float3(1, 1, 1) : who < 1.5 ? skin : hair; }
float3 BsLinear(float3 c) { return c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878); }
float3 BsOut(float3 c)
{
    c /= 1.0 + max(max(c.r, c.g), c.b) * 0.12; // the brightest places do not burn out
#ifdef UNITY_COLORSPACE_GAMMA
    return pow(max(c, 0.0001), 1.0 / 2.2);
#else
    return c;
#endif
}
// the sky's own colours, neither lit nor paled, but through the same curve as the haze that meets them at the horizon
float3 BsSky(float3 c) { return BsOut(c); }
// a colour set on a material: Unity has already made it linear, but not in a project in gamma space
float3 BsProp(float3 c)
{
#ifdef UNITY_COLORSPACE_GAMMA
    return BsLinear(c);
#else
    return c;
#endif
}

// one soft random number for each place, and soft noise made of them
float BsHash(float2 p) { float3 q = frac(float3(p.x, p.y, p.x) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float BsNoise(float2 p)
{
    float2 i = floor(p), u = p - i; u = u * u * (3.0 - 2.0 * u);
    return lerp(lerp(BsHash(i), BsHash(i + float2(1, 0)), u.x), lerp(BsHash(i + float2(0, 1)), BsHash(i + float2(1, 1)), u.x), u.y);
}
// grass parts before feet: a place that bends goes aside and down, the more the nearer it stands
float3 BsTread(float3 world, float bend)
{
    float2 aside = float2(0, 0); float down = 0.0;
    for (int i = 0; i < 24; i++)
    {
        if (i >= (int)_BsFeetCount) break;
        float2 d = world.xz - _BsFeet[i].xz; float far = length(d), k = saturate(1.35 - far / _BsFeet[i].w) * step(abs(world.y - _BsFeet[i].y - 0.4), 0.6);
        aside += d / max(far, 0.05) * k; down = max(down, k * (world.y - _BsFeet[i].y));
    }
    return world + float3(aside.x * 0.34, -0.8 * down, aside.y * 0.34) * saturate(bend * 1.6);
}
// where the wind carries a place that bends (0 to 1): gusts run over the field, the grass shivers in them
float3 BsWind(float3 world, float bend, float t)
{
    if (bend <= 0.0) return world;
    world = BsTread(world, bend);
    float gust = 0.5 + 0.5 * sin(world.x * 0.21 + world.z * 0.13 - t * 1.15 + sin(world.z * 0.17 + t * 0.21) * 1.3), way = 0.06 + 0.2 * gust * gust + 0.045 * sin(t * 3.1 + world.x * 1.7 + world.z * 1.1);
    return world + float3(0.9, -0.22, 0.44) * (way * bend);
}
// turf seen near by: short strokes of lighter and darker green, a little earth showing. a: its colour, linear; eye: how far off it is
float3 BsTurf(float3 a, float2 p, float eye)
{
    float near = 1.0 - saturate((eye - 22.0) / 50.0), wide = BsNoise(p * 0.85 + 3.7);
    p += float2(sin(p.y * 1.9 + wide * 5.0), sin(p.x * 1.6 - wide * 4.0)) * 0.1; // no straight rows
    float fine = BsNoise(float2(p.x * 0.8 + p.y * 0.6, (p.y * 0.8 - p.x * 0.6) * 0.42) * 6.3), low = BsNoise(float2((p.x * 0.45 - p.y * 0.89) * 0.45, p.x * 0.89 + p.y * 0.45) * 5.7 + 9.0);
    a *= 1.0 + (wide - 0.5) * 0.18 + (smoothstep(0.5, 0.85, fine) * 0.12 - smoothstep(0.5, 0.85, low) * 0.1) * near;
    return lerp(a, a * float3(1.12, 1.02, 0.7), smoothstep(0.62, 0.85, wide) * 0.5 * saturate((a.g - max(a.r, a.b)) * 6.0)); // drier here and there, where it is grass
}
// the shadows of clouds that drift over the field: how much of the sun is left
float BsClouds(float2 p, float t) { float2 q = p * 0.05 + float2(t * 0.022, t * 0.009); return 1.0 - 0.5 * smoothstep(0.5, 0.72, BsNoise(q) * 0.7 + BsNoise(q * 2.3 + 5.0) * 0.3); }

// a: the colour, linear; ao: how much of the sky the place sees; kind: 0 cloth or skin, 1 metal, 2 glowing, 3 the sky (drawn as it is), 4 turf (laid by BsTurf), 5 jelly, 6 ice and crystal: light goes through both; n, v, l: unit, away from the surface; sh: 1 in the sun, 0 in shadow
// a face seen from behind, like the inside of a robe, is lit as if it were the front. The face itself is asked, not its smoothed normal: that leans away at the rim of every round thing, and the rim went dark.
float3 BsTurn(float3 n, float3 v, float3 world)
{
    float3 g = cross(ddx(world), ddy(world));
    return dot(g, n) * dot(g, v) < 0.0 ? -n : n;
}

float3 BsLook(float3 a, float ao, float kind, float3 n, float3 v, float3 l, float sh, float4 coat, float flash)
{
    if (abs(kind - 3.0) < 0.5) return a;
    float metal = step(0.5, kind) * step(kind, 1.5), glow = step(1.5, kind) * step(kind, 2.5) * (1.0 - coat.a), clear = step(4.5, kind) * (1.0 - coat.a);
    a = lerp(a * (1.0 - 0.16 * metal), BsProp(coat.rgb) * (0.55 + 0.45 * dot(a, float3(0.3, 0.5, 0.2)) + 0.1), coat.a); // ice, stone, ash: over his own colours, their light and dark still showing
    float3 skyC = lerp(float3(0.52, 0.62, 0.78), BsLinear(_BsSky.rgb), _BsLookOn), groundC = lerp(float3(0.30, 0.26, 0.24), BsLinear(_BsGround.rgb), _BsLookOn), sunC = lerp(float3(1.11, 1.02, 0.86), BsLinear(_BsSun.rgb) * 1.25, _BsLookOn);
    float up = n.y * 0.5 + 0.5, lam = smoothstep(-0.35, 0.95, dot(n, l)) * lerp(0.35, 1.0, sh);
    float3 c = a * (lerp(groundC, skyC, up) * lerp(0.35, 1.0, ao) + sunC * lam * lerp(0.6, 1.0, ao));
    float rim = pow(1.0 - saturate(dot(n, v)), 3.0) * (0.35 + 0.65 * up);
    c += rim * 0.22 * lerp(a, float3(0.75, 0.88, 1.0), 0.55) * ao;
    float hl = saturate(dot(n, normalize(l + v)));
    c += metal * (pow(hl, 38.0) * float3(1.0, 0.96, 0.86) * 0.9 * sh + a * 0.25 * up * up) + (1.0 - metal) * pow(hl, 14.0) * 0.06;
    c = lerp(c, a * 1.5, glow * 0.85);
    float edge = 1.0 - saturate(abs(dot(n, v))), far = saturate(0.5 - 0.5 * dot(n, l)); // clear: deep in the middle, light at the thin edges and on the side away from the sun, where it comes out again; a wet glint
    float cut = step(5.5, kind), spark = 0.5 + 0.5 * sin(dot(n, v) * 13.0 + dot(n, float3(7.0, 11.0, 5.0))); // each face of a crystal shines in its own way and changes as he turns
    float3 thin = a + (1.0 - a) * (0.2 + 0.15 * cut), through = c * (0.74 + 0.3 * edge) + thin * (edge * edge * 0.8 + far * far * 0.75 * (0.4 + 0.6 * sh)) + smoothstep(0.988, 0.996, hl) * float3(1.0, 0.98, 0.92) * 0.7 * sh * (1.0 - cut);
    c = lerp(c, through * (1.0 + cut * (spark - 0.6) * 0.42) + cut * thin * spark * spark * 0.22, clear);
    return c * (1 + flash * 0.55) + float3(0.2, 0.18, 0.13) * flash; // brighter, but of his own colour
}

// dust and smoke (kind 7): how much of a puff is seen here. It thins out towards its edges and where it meets the ground, so no corner shows; its far side is left out. Kind 8, a stain on the ground, is as thick as it says; 9 is fire within the smoke. Its light comes from above, whichever way it faces.
float BsMist(inout float3 n, inout float thick, inout float kind, float3 v, float high)
{
    float seen = thick * lerp(smoothstep(0.02, 0.8, dot(n, v)) * saturate(abs(high) * 7.0 + 0.15), 1.0, step(7.5, kind) * step(kind, 8.5));
    n = normalize(n + float3(0, 0.75, 0)); thick = 0.94; kind = 2.0 * step(8.5, kind); return seen;
}

float3 BsFar(float3 c, float3 world, float3 eye) { return lerp(c, BsLinear(_BsHaze.rgb), saturate((distance(world, eye) - _BsSpan.x) * _BsSpan.y)); }

float BsRipple(float2 p, float t) { return sin(p.x * 0.8 + t * 0.9 + sin(p.y * 0.5 + t * 0.3) * 1.6) * 0.5 + sin(p.y * 1.1 - t * 0.7 + sin(p.x * 0.6 - t * 0.4) * 1.4) * 0.5; }

// water seen from above: ripples, the sky in it, paler shallows and foam where it meets an island. deep: its colour, linear; pool: 1 for a small one inland
// molten rock: glowing cells that drift along x and pour down over the edge, dark crust floating on them
float3 BsLava(float3 world, float t)
{
    float2 p = float2((world.x - world.y * 2.4) * 0.55 - t * 0.55, world.z * 0.9);
    float a = BsRipple(p * 1.3 + float2(0, t * 0.1), 0), b = BsRipple(p * 2.9 + 5.0, 0), cells = sin(p.x * 2.1 + a * 1.7) * sin(p.y * 2.6 + b * 1.5 + a);
    float hot = smoothstep(-0.55, 0.85, a * 0.55 + b * 0.35 + cells * 0.5), skin = sin(p.x * 1.7 + b * 0.8 + 2.0) * sin(p.y * 1.9 - a * 1.2) + 0.18 * b + 0.05 * sin(p.x * 11.0 + p.y * 4.0) * sin(p.y * 13.0 - p.x * 3.0), crust = smoothstep(0.47, 0.53, skin);
    float2 q = p * float2(1.9, 2.1) + float2(b, a) * 0.12, cell = floor(q - 0.5); float near = 9.0, next = 9.0, tint = 0.0; // the crust is broken into crooked plates; the fire shows between them
    for (int i = 0; i < 4; i++)
    {
        float2 o = cell + float2(i & 1, i >> 1); float h = frac(sin(dot(o, float2(12.9898, 78.233))) * 43758.5), g = frac(h * 57.3); float2 to = o + 0.5 + (float2(h, g) - 0.5) * 0.7 - q; float d = length(to);
        next = min(next, max(d, near)); tint = d < near ? h : tint; near = min(near, d);
    }
    float gap = next - near, crack = 1.0 - smoothstep(0.02, 0.12, gap);
    float3 c = lerp(float3(0.86, 0.10, 0.012), float3(1.25, 0.46, 0.05), hot); c = lerp(c, float3(1.5, 1.05, 0.32), smoothstep(0.72, 1.0, hot));
    c = lerp(c, float3(1.45, 0.80, 0.16), smoothstep(0.30, 0.48, skin) * 0.8); // white-hot where it gapes round a floe
    float3 plate = float3(0.075, 0.040, 0.038) * (0.75 + 0.8 * tint) * (0.75 + 0.5 * smoothstep(0.12, 0.5, gap));
    return lerp(c, lerp(plate, float3(1.0, 0.24, 0.03), crack * (1.0 - 0.75 * smoothstep(0.62, 1.0, skin))), crust);
}

// pool: 0 the open sea, 1 a pool inland, 2 lava; rim: how far a pool's shore is, 1 from 2.5 m on
float3 BsWater(float3 deep, float3 world, float3 v, float3 l, float t, float pool, float rim)
{
    if (pool > 1.5) return BsLava(world, t);
    float2 p = world.xz * (1.0 + 1.4 * pool); float d = 1000.0;
    for (int i = 0; i < 16; i++) d = min(d, i < (int)_BsIsleCount ? length(world.xz - _BsIsles[i].xy) - _BsIsles[i].z : 1000.0);
    d = lerp(d, 1000.0, pool);
    float a = BsRipple(p, t), b = BsRipple(p * 2.3 + 7.0, t);
    float3 n = normalize(float3(-(BsRipple(p + float2(0.3, 0), t) - a) * 0.22 - (BsRipple((p + float2(0.13, 0)) * 2.3 + 7.0, t) - b) * 0.16, 1.0, -(BsRipple(p + float2(0, 0.3), t) - a) * 0.22 - (BsRipple((p + float2(0, 0.13)) * 2.3 + 7.0, t) - b) * 0.16));
    float3 skyC = lerp(float3(0.52, 0.62, 0.78), BsLinear(_BsSky.rgb), _BsLookOn);
    float shallow = 1.0 - smoothstep(0.0, 11.0, d);
    float3 c = deep * lerp(0.62, 0.9, smoothstep(-1.0, 1.0, a * 0.6 + b * 0.4)) * (0.55 + 0.5 * saturate(dot(n, l)));
    c = lerp(c, deep * 0.7 + float3(0.10, 0.24, 0.20), max(shallow * 0.75, pool * 0.2));
    c += smoothstep(0.62, 0.80, sin(p.x * 0.55 + b * 1.1 + t * 0.25) * sin(p.y * 0.62 + a * 1.3 - t * 0.2)) * 0.065 * (skyC + 0.2) * (1.0 - shallow * 0.5);
    float w = d + a * 0.35 + b * 0.2, ring = frac((w - t * 0.55) / 3.4);
    float foam = max(1.0 - smoothstep(0.35, 0.6, w), smoothstep(0.0, 0.05, ring) * (1.0 - smoothstep(0.10, 0.16, ring)) * (1.0 - smoothstep(2.0, 8.5, d)) * step(-0.35, b + a * 0.4) * 0.7);
    float lap = rim * 2.5 + a * 0.07 + b * 0.05 + 0.07 * sin(t * 0.9), wave = frac(rim * 1.9 + t * 0.16 + a * 0.05); // a pool's edge: foam that comes and goes, faint rings running in
    foam = max(foam, pool * max(1.0 - smoothstep(0.10, 0.17, lap), smoothstep(0.0, 0.03, wave) * (1.0 - smoothstep(0.07, 0.11, wave)) * (1.0 - smoothstep(0.35, 0.8, rim)) * step(-0.25, b + a * 0.5) * 0.4));
    c = lerp(c, skyC * 1.05, pow(1.0 - saturate(dot(n, v)), 4.0) * 0.65);
    c += pow(saturate(dot(n, normalize(l + v))), 180.0) * float3(1.0, 0.95, 0.85) * 0.9;
    return lerp(c, float3(0.86, 0.93, 0.95), foam * 0.88);
}

// a see-through look without sorting: some of the dots are left out
float BsDots(float2 px)
{
    float2 p = floor(fmod(px, 4.0)); float4x4 m = float4x4(1, 9, 3, 11, 13, 5, 15, 7, 4, 12, 2, 10, 16, 8, 14, 6);
    return m[(int)p.y][(int)p.x] / 17.0;
}
#endif
