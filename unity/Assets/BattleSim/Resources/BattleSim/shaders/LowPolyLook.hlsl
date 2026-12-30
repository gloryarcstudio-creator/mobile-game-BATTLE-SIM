// The look of everything in the battle, for both pipelines: soft wrapped light, a sky from above and grass from below, baked soft
// shadows, a bright rim, a glint on metal. Colours come in as they are written (sRGB) and are worked on in linear light.
#ifndef BATTLESIM_LOOK
#define BATTLESIM_LOOK

// set for the whole scene by Materials.Light, as sRGB numbers (_BsLookOn is 1 then); without it the meadow's own
float4 _BsSky, _BsGround, _BsSun;
float _BsLookOn;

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
// a colour set on a material: Unity has already made it linear, but not in a project in gamma space
float3 BsProp(float3 c)
{
#ifdef UNITY_COLORSPACE_GAMMA
    return BsLinear(c);
#else
    return c;
#endif
}

// a: the colour, linear; ao: how much of the sky the place sees; kind: 0 cloth or skin, 1 metal, 2 glowing; n, v, l: unit, away from the surface; sh: 1 in the sun, 0 in shadow
float3 BsLook(float3 a, float ao, float kind, float3 n, float3 v, float3 l, float sh, float4 coat, float flash)
{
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
    return lerp(c, float3(1.3, 1.2, 1.1), flash * 0.55);
}

// a see-through look without sorting: some of the dots are left out
float BsDots(float2 px)
{
    float2 p = floor(fmod(px, 4.0)); float4x4 m = float4x4(1, 9, 3, 11, 13, 5, 15, 7, 4, 12, 2, 10, 16, 8, 14, 6);
    return m[(int)p.y][(int)p.x] / 17.0;
}
#endif
