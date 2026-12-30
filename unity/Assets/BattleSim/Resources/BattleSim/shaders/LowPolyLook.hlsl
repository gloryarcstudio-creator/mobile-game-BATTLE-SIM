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

// a: the colour, linear; ao: how much of the sky the place sees; kind: 0 cloth or skin, 1 metal, 2 glowing, 3 the sky (drawn as it is); n, v, l: unit, away from the surface; sh: 1 in the sun, 0 in shadow
float3 BsLook(float3 a, float ao, float kind, float3 n, float3 v, float3 l, float sh, float4 coat, float flash)
{
    if (kind > 2.5) return a;
    if (dot(n, v) < -0.2) n = -n; // the inside of a robe
    float metal = step(0.5, kind) * step(kind, 1.5), glow = step(1.5, kind) * (1.0 - coat.a);
    a = lerp(a * (1.0 - 0.16 * metal), BsProp(coat.rgb) * (0.55 + 0.45 * dot(a, float3(0.3, 0.5, 0.2)) + 0.1), coat.a); // ice, stone, ash: over his own colours, their light and dark still showing
    float3 skyC = lerp(float3(0.52, 0.62, 0.78), BsLinear(_BsSky.rgb), _BsLookOn), groundC = lerp(float3(0.30, 0.26, 0.24), BsLinear(_BsGround.rgb), _BsLookOn), sunC = lerp(float3(1.11, 1.02, 0.86), BsLinear(_BsSun.rgb) * 1.25, _BsLookOn);
    float up = n.y * 0.5 + 0.5, lam = smoothstep(-0.35, 0.95, dot(n, l)) * lerp(0.35, 1.0, sh);
    float3 c = a * (lerp(groundC, skyC, up) * lerp(0.35, 1.0, ao) + sunC * lam * lerp(0.6, 1.0, ao));
    float rim = pow(1.0 - saturate(dot(n, v)), 3.0) * (0.35 + 0.65 * up);
    c += rim * 0.22 * lerp(a, float3(0.75, 0.88, 1.0), 0.55) * ao;
    float hl = saturate(dot(n, normalize(l + v)));
    c += metal * (pow(hl, 38.0) * float3(1.0, 0.96, 0.86) * 0.9 * sh + a * 0.25 * up * up) + (1.0 - metal) * pow(hl, 14.0) * 0.06;
    c = lerp(c, a * 1.5, glow * 0.85);
    return c * (1 + flash * 0.55) + float3(0.2, 0.18, 0.13) * flash; // brighter, but of his own colour
}

float3 BsFar(float3 c, float3 world, float3 eye) { return lerp(c, BsLinear(_BsHaze.rgb), saturate((distance(world, eye) - _BsSpan.x) * _BsSpan.y)); }

float BsRipple(float2 p, float t) { return sin(p.x * 0.8 + t * 0.9 + sin(p.y * 0.5 + t * 0.3) * 1.6) * 0.5 + sin(p.y * 1.1 - t * 0.7 + sin(p.x * 0.6 - t * 0.4) * 1.4) * 0.5; }

// water seen from above: ripples, the sky in it, paler shallows and foam where it meets an island. deep: its colour, linear; pool: 1 for a small one inland
// molten rock: glowing cells that drift along x and pour down over the edge, dark crust floating on them
float3 BsLava(float3 world, float t)
{
    float2 p = float2((world.x - world.y * 2.4) * 0.55 - t * 0.55, world.z * 0.9);
    float a = BsRipple(p * 1.3 + float2(0, t * 0.1), 0), b = BsRipple(p * 2.9 + 5.0, 0), cells = sin(p.x * 2.1 + a * 1.7) * sin(p.y * 2.6 + b * 1.5 + a);
    float hot = smoothstep(-0.55, 0.85, a * 0.55 + b * 0.35 + cells * 0.5), crust = smoothstep(0.45, 0.62, sin(p.x * 1.7 + b * 0.8 + 2.0) * sin(p.y * 1.9 - a * 1.2) + 0.18 * b);
    float3 c = lerp(float3(0.86, 0.10, 0.012), float3(1.25, 0.46, 0.05), hot); c = lerp(c, float3(1.5, 1.05, 0.32), smoothstep(0.72, 1.0, hot));
    return lerp(c, float3(0.13, 0.045, 0.03), crust * 0.9);
}

// pool: 0 the open sea, 1 a pool inland, 2 lava
float3 BsWater(float3 deep, float3 world, float3 v, float3 l, float t, float pool)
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
