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
// how hard the wind blows across the field now, a minus: to the left (Core/Fixtures.cs); set by Materials.Gale
float _BsGale;
// what the weather leaves on everything: how thick the snow lies on what faces up, how wet it is, 0 to 1 each (Look.Fallen); set by Materials.Fallen
float4 _BsFallen;
// what the battle leaves on the ground (Core/Meadow.cs), and how to find a place on that map: one over its width, 1 where there is one, how far from the middle nothing is seen through; set by Materials.Worn
Texture2D _BsWorn;
SamplerState sampler_BsWorn;
float4 _BsWornAt;
// 1 on a slow phone: turf without strokes, no shadows of clouds; set by Materials.Plain
float _BsPlain;

// A fighter's skin and hair (kind + 10, + 20: FighterModels.Build) wear a tint of his own; kind goes on without it, skin as 0.4, for light goes a little way into it, hair as 0.1, for it shines in a band (BsLook). + 30 is a film, 0.47: the skin of a wing, thin enough for the sun to come through.
float3 BsKin(inout float kind, float3 skin, float3 hair) { float who = floor(kind * 0.1 + 0.05); kind -= who * 10.0; if (who > 2.5) { kind = 0.47; return float3(1, 1, 1); } if (abs(who - 1.0) < 0.5 && kind < 0.5) kind = 0.4; else if (who > 1.5 && kind < 0.5) kind = 0.1; return who < 0.5 ? float3(1, 1, 1) : who < 1.5 ? skin : hair; }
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
// what the battle has done to the ground here: trodden, burnt, rimed, 0 to 1 each; none far above it, in the crowns of trees
float3 BsWorn(float3 world) { return _BsWorn.SampleLevel(sampler_BsWorn, world.xz * _BsWornAt.x + 0.5, 0).rgb * (_BsWornAt.y * saturate(3.2 - world.y)); }
// trodden grass lies every way, burnt grass is short; it lies still
float3 BsLie(float3 world, inout float bend)
{
    float3 worn = BsWorn(world); float lie = saturate(max(worn.r, worn.g * 0.7)), a = BsNoise(world.xz * 0.9) * 12.0, tall = bend * 0.8;
    bend *= 1.0 - 0.75 * lie; return world + float3(cos(a) * 0.5, -0.74, sin(a) * 0.5) * (tall * lie);
}
// the colour of what grows there, linear: black where it burnt, white with rime
float3 BsSered(float3 c, float3 world, float bend)
{
    if (bend <= 0.0) return c;
    float3 worn = BsWorn(world); c *= 1.0 - 0.14 * worn.r; c = lerp(c, c * 0.05 + float3(0.016, 0.012, 0.01), worn.g * 0.94); return lerp(c, float3(0.68, 0.84, 0.95), worn.b * 0.8);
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
    bend = max(0.0, bend - 0.0667) * 1.0714; // the smallest bend only says that it is grass (Shape.Rooted)
    world = BsLie(world, bend); world = BsTread(world, bend);
    float gust = 0.5 + 0.5 * sin(world.x * 0.21 + world.z * 0.13 - t * 1.15 + sin(world.z * 0.17 + t * 0.21) * 1.3), way = 0.06 + 0.2 * gust * gust + 0.045 * sin(t * 3.1 + world.x * 1.7 + world.z * 1.1);
    float gale = saturate(abs(_BsGale)), to = _BsGale < 0.0 ? -1.0 : 1.0; way = lerp(way, 0.62 + 0.14 * sin(t * 9.0 - world.x * 0.8 * to + world.z * 0.5) + 0.03 * sin(t * 23.0 + world.x * 3.1), gale);
    return world + lerp(float3(0.9, -0.22, 0.44), float3(1.1 * to, -0.4, 0.12), gale) * (way * bend);
}
// one painted blade of grass in each square of this size: lighter than the ground (above 0) or darker; px: how wide a pixel is there, in metres
float BsDab(float2 p, float size, float px, float seed)
{
    float2 i = floor(p / size), q = p - (i + 0.5) * size; float h = BsHash(i + seed), g = frac(h * 57.31), k = frac(h * 213.7); q -= (float2(h, g) - 0.5) * size * 0.34;
    float t = 1.1 + 1.3 * sin(i.x * size * 0.9 + i.y * size * 0.5 + seed) + (k - 0.5) * 1.5, c = cos(t), d = sin(t), u = q.x * c + q.y * d, v = q.y * c - q.x * d, l = size * (0.26 + 0.14 * k); // neighbours lie much the same way
    v += (g - 0.5) * 3.0 * u * u / size; float w = size * 0.085 * min(1.0, (u + l) / (l * 0.5)) * (l - u) / (l * 1.3); // bent a little, and pointed
    return saturate((w - abs(v)) / px + 0.5) * step(abs(u), l) * (g > 0.42 ? 1.0 : -1.0) * step(h, 0.8);
}
// what is painted on the ground near by, told from its colour alone: blades where it is grass, ripples and pebbles on sand, soft drifts and bright flakes on snow, gravel on ash
float3 BsGrain(float3 a, float2 p, float eye, float px, float wide)
{
    float near = 1.0 - smoothstep(20.0, 42.0, eye); if (_BsPlain > 0.5) return a; px = px * 0.6 + 0.0001;
    float hi = max(a.r, max(a.g, a.b)), sat = 1.0 - min(a.r, min(a.g, a.b)) / max(hi, 0.001), sward = max(smoothstep(0.71, 0.77, sat) * step(a.b, a.g), step(max(a.r, a.b) * 1.04, a.g) * smoothstep(0.25, 0.4, sat));
    float pale = 1.0 - smoothstep(0.2, 0.42, sat), snow = pale * smoothstep(0.4, 0.6, hi), ash = pale - snow;
    float m = BsDab(p, 0.36, px, 3.0) * smoothstep(0.25, 0.6, wide) + BsDab(float2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8), 0.25, px, 31.0) * 0.7; a *= 1.0 + sward * near * m * float3(0.24, 0.2, 0.1);
    float r = sin((p.x * 0.5 + p.y * 0.86) * 15.0 + sin(p.x * 1.7 - p.y * 0.6) * 1.6 + wide * 7.0), e = smoothstep(0.42, 0.62, wide) * (1.0 - snow * 0.55) * (1.0 - ash) * (1.0 - saturate(_BsFallen.z));
    if (_BsFallen.z > 1.5) { r = sin((p.x * 0.97 + p.y * 0.24) * 24.0); e = 0.45; } // the flutes of card
    a *= 1.0 + (1.0 - sward) * near * e * (smoothstep(0.55, 1.0, r) * 0.09 - smoothstep(0.5, 1.0, -r) * 0.12);
    float2 i = floor(p * 5.5), q = p * 5.5 - i - 0.5; float h = BsHash(i + 7.0), g = frac(h * 91.7); q -= (float2(g, frac(h * 33.1)) - 0.5) * 0.6;
    float z = 0.05 + 0.1 * g + ash * 0.2 * g * g, s = saturate((z - length(q * float2(1, 1.25))) / (px * 5.5) + 0.5) * step(h, 0.16 + 0.14 * snow + 0.34 * ash); // lit from the side of the sun
    return lerp(a, a * lerp(0.72 + 0.4 * step(0.0, q.y - q.x), 1.35, snow), s * near * (1.0 - sward));
}
// a blizzard whitens the ground in patches that lie along the wind: thin at their edges, where the grass still stands out, and trodden or melted away where many have been. wide: BsNoise(p * 0.85 + 3.7)
float3 BsSnowed(float3 a, float2 p, float wide, float3 worn)
{
    float fell = smoothstep(0.7, 0.9, _BsFallen.x); if (fell <= 0.0) return a;
    float2 q = float2(p.x * 0.93 + p.y * 0.36, p.y * 0.93 - p.x * 0.36); float fine = BsNoise(q * float2(2.6, 5.2) + 13.0), high = BsNoise(q * float2(0.2, 0.42) + 31.0) * 0.56 + wide * 0.26 + fine * 0.18 - worn.r * 0.3 - worn.g * 0.6;
    float3 snow = float3(0.66, 0.76, 0.90) * (0.86 + 0.2 * smoothstep(0.36, 0.62, high) + 0.08 * (fine - 0.5));
    return lerp(a, snow, fell * (0.3 * smoothstep(0.24, 0.4, high) + 0.62 * smoothstep(0.4, 0.47, high)));
}
// turf seen near by: short strokes of lighter and darker green, a little earth showing. a: its colour, linear; eye: how far off it is; px: how wide a pixel is there
float3 BsTurf(float3 a, float2 p, float eye, float px)
{
    float2 p0 = p; float3 a0 = a; float near = 1.0 - saturate((eye - 22.0) / 50.0), wide = BsNoise(p * 0.85 + 3.7), fine = 0.5, low = 0.5;
    if (_BsPlain < 0.5)
    {
        p += float2(sin(p.y * 1.9 + wide * 5.0), sin(p.x * 1.6 - wide * 4.0)) * 0.1; // no straight rows
        fine = BsNoise(float2(p.x * 0.8 + p.y * 0.6, (p.y * 0.8 - p.x * 0.6) * 0.42) * 6.3); low = BsNoise(float2((p.x * 0.45 - p.y * 0.89) * 0.45, p.x * 0.89 + p.y * 0.45) * 5.7 + 9.0);
    }
    a *= 1.0 + (wide - 0.5) * 0.18 + (smoothstep(0.5, 0.85, fine) * 0.12 - smoothstep(0.5, 0.85, low) * 0.1) * near;
    float3 worn = BsWorn(float3(p.x, 0, p.y)); float green = saturate((a.g - max(a.r, a.b)) * 6.0), bare = smoothstep(0.35, 0.85, worn.r + (fine - 0.5) * 0.5), black = smoothstep(0.15, 0.95, worn.g + (fine - 0.5) * 0.6 * worn.g);
    a = lerp(a, a * float3(1.12, 1.02, 0.7), smoothstep(0.62, 0.85, wide) * 0.5 * green); a *= BsGrain(a0, p0, eye, px, wide) / max(a0, 0.001); // drier here and there, where it is grass; and what is painted on it
    a = lerp(a, a * lerp(float3(0.9, 0.88, 0.86), float3(1.06, 0.64, 0.56), green), bare * 0.9); // earth where many have trodden
    a = lerp(a, dot(a, float3(0.3, 0.5, 0.2)) * float3(0.42, 0.33, 0.27), black * 0.72); // and ash where it burnt
    return BsSnowed(a, p0, wide, worn);
}
// the shadows of clouds that drift over the field: how much of the sun is left
float BsClouds(float2 p, float t) { if (_BsPlain > 0.5) return 1.0; float2 q = p * 0.05 + float2(t * 0.022, t * 0.009); return 1.0 - 0.5 * smoothstep(0.5, 0.72, BsNoise(q) * 0.7 + BsNoise(q * 2.3 + 5.0) * 0.3); }

// the lower a place on a wall, a leg or a stone, the less of the sky it sees; flat tops see all of it, and so do the cliffs below the ground. Multiplies ao
float BsFoot(float3 world, float3 n, float kind) { return lerp(1.0, lerp(0.08, 1.0, max(smoothstep(-0.1, 1.05, world.y), 1.0 - smoothstep(-0.6, -0.1, world.y))), step(kind, 1.5) * saturate(1.0 - n.y)); }
// the brink of a body, where it turns away from the eye, is darker, most of all below: so it stands out from the ground. Not far away
float BsBrink(float3 world, float3 n, float3 v, float kind, float eye) { return 1.0 - step(kind, 1.5) * 0.72 * smoothstep(0.55, 0.92, 1.0 - abs(dot(n, v))) * (0.75 - 0.25 * n.y) * (1.0 - smoothstep(30.0, 55.0, eye)); }

// a: the colour, linear; ao: how much of the sky the place sees; kind: 0 cloth or skin, 1 metal, 2 glowing, 3 the sky (drawn as it is), 4 turf and grass (laid by BsTurf; grass is lit as the ground it grows from, whichever way a blade faces), 5 jelly, 6 ice and crystal: light goes through both; n, v, l: unit, away from the surface; sh: 1 in the sun, 0 in shadow
// a face seen from behind, like the inside of a robe, is lit as if it were the front. The face itself is asked, not its smoothed normal: that leans away at the rim of every round thing, and the rim went dark.
float3 BsTurn(float3 n, float3 v, float3 world)
{
    float3 g = cross(ddx(world), ddy(world));
    return dot(g, n) * dot(g, v) < 0.0 ? -n : n;
}

// how much of the snow stays: on boards, steps and slabs at the height of the ground feet have trodden it down to patches
float BsTrodden(float3 world, float3 n)
{
    if (_BsFallen.x <= 0.0) return 1.0;
    return lerp(1.0, smoothstep(0.44, 0.66, BsNoise(world.xz * float2(0.8, 1.7) + 5.0) * 0.7 + BsNoise(world.xz * 3.1) * 0.3) * 0.9, step(abs(world.y), 0.13) * smoothstep(0.9, 0.97, n.y));
}

// what holds him fast. Turned to stone (the coat that is 0.94 thick, see Materials.Body): blotches of darker and lighter rock, cracks that run over him, lichen and dust on what looks up. He does not stir, so the pattern may hang on the world.
float4 BsHeld(float4 coat, float3 w, float3 n, float3 v) // and the coat's colour made linear
{
    coat.rgb = BsProp(coat.rgb);
    if (abs(coat.a - 0.84) < 0.015) // in ice (the coat that is 0.84 thick): his own colours show through it, blue, and hoar lies on what looks up and round his edges
    {
        float hoar = smoothstep(0.42, 0.78, n.y * 0.42 + 0.3 + 0.5 * (BsNoise(n.xz * 4.0 + n.y * 3.0 + 11.0) - 0.4) + 0.3 * (1.0 - abs(dot(n, v))));
        return float4(lerp(coat.rgb * float3(0.62, 0.88, 1.0), float3(0.95, 1.0, 1.04), hoar), lerp(0.56, 0.93, hoar));
    }
    if (abs(coat.a - 0.74) < 0.015) // chilled (0.74): hoar in patches, thickest on head and shoulders, the rest of him as he was
        return float4(coat.rgb, 0.85 * smoothstep(0.72, 0.9, n.y * 0.42 + 0.2 + 0.62 * BsNoise(n.xz * 3.3 + n.y * 2.7 + 23.0) + 0.22 * (1.0 - abs(dot(n, v)))));
    if (abs(coat.a - 0.94) > 0.02) return coat;
    float blot = BsNoise(w.xy * 3.1 + w.z * 2.3) * 0.6 + BsNoise(w.zy * 8.0 + w.x * 5.0 + 9.0) * 0.4, vein = abs(BsNoise(w.xy * float2(4.2, 3.0) + w.z * 3.3 + 3.0) + 0.25 * BsNoise(w.zy * 13.0 + w.x * 9.0) - 0.62), up = smoothstep(0.25, 0.8, n.y);
    float3 c = coat.rgb * lerp(float3(0.58, 0.60, 0.60), float3(1.16, 1.18, 1.12), smoothstep(0.22, 0.78, blot));
    c = lerp(c, float3(0.20, 0.23, 0.10), up * smoothstep(0.56, 0.66, BsNoise(w.xz * 9.0 + 4.0)) * 0.65);
    c *= 1.0 + 0.22 * smoothstep(0.022, 0.04, vein) * (1.0 - smoothstep(0.04, 0.08, vein)); // the lip of a crack catches the light
    return float4(c * lerp(0.34, 1.0, smoothstep(0.006, 0.026, vein)), coat.a);
}

float3 BsLook(float3 a, float ao, float kind, float3 n, float3 v, float3 l, float sh, float4 coat, float stone, float flash, float lie)
{
    if (abs(kind - 3.0) < 0.5) return a;
    float metal = step(0.5, kind) * step(kind, 1.5) * (1.0 - stone), glow = step(1.5, kind) * step(kind, 2.5) * (1.0 - coat.a), clear = step(4.5, kind) * (1.0 - coat.a);
    a = lerp(a * (1.0 - 0.16 * metal), coat.rgb * (0.55 + 0.45 * dot(a, float3(0.3, 0.5, 0.2)) + 0.1), coat.a); // ice, stone, ash: over his own colours, their light and dark still showing
    float solid = step(kind, 1.5) * (1.0 - step(0.2, kind) * step(kind, 0.3)), wet = _BsFallen.y * solid; // cloth, skin, wood, metal
    a = lerp(a, float3(0.78, 0.85, 0.94), solid * lie * saturate(_BsFallen.x * 3.0) * smoothstep(0.0, 0.32, n.y + (BsNoise(n.xz * 5.0 + 7.0) - 0.5) * 0.4 - lerp(1.0, 0.42, _BsFallen.x)) * (1.0 - 0.5 * metal)); a *= 1.0 - 0.24 * wet; // snow on heads and shoulders; what is wet is darker
    float3 skyC = lerp(float3(0.52, 0.62, 0.78), BsLinear(_BsSky.rgb), _BsLookOn), groundC = lerp(float3(0.30, 0.26, 0.24), BsLinear(_BsGround.rgb), _BsLookOn), sunC = lerp(float3(1.11, 1.02, 0.86), BsLinear(_BsSun.rgb) * 1.25, _BsLookOn);
    float up = n.y * 0.5 + 0.5, lam = smoothstep(-0.35, 0.95, dot(n, l)) * lerp(0.35, 1.0, sh);
    float flesh = step(0.35, kind) * step(kind, 0.45) * (1.0 - coat.a) * smoothstep(0.28, 0.5, 1.0 - min(a.r, min(a.g, a.b)) / max(max(a.r, max(a.g, a.b)), 0.001)), nl = dot(n, l); float3 about = lerp(groundC, skyC, up);
    about = lerp(about, dot(about, float3(0.3, 0.5, 0.2)) * float3(1.36, 1.1, 0.98), flesh * 0.7); // skin is warm in the shade, not the colour of the grass below it; bone and paper, which are pale, are not
    float3 c = a * (about * lerp(0.35, 1.0, ao) + sunC * lam * lerp(0.6, 1.0, ao));
    c += a * sunC * float3(0.35, 0.11, 0.06) * (flesh * smoothstep(-0.65, 0.0, nl) * (1.0 - smoothstep(0.1, 0.75, nl)) * lerp(0.35, 1.0, sh)); // and light comes through it where the sun's side ends
    float film = step(0.455, kind) * step(kind, 0.49) * (1.0 - coat.a) * smoothstep(-0.15, 0.75, -nl); // a wing against the sun lights up in its own colour
    c += film * sunC * a * lerp(a / max(max(a.r, max(a.g, a.b)), 0.02), float3(1, 1, 1), 0.35) * 0.95 * lerp(0.55, 1.0, sh);
    float rim = pow(1.0 - saturate(dot(n, v)), 3.0) * (0.35 + 0.65 * up);
    c += rim * 0.22 * lerp(a, float3(0.75, 0.88, 1.0), 0.55) * ao;
    float ry = 2.0 * dot(n, v) * n.y - v.y; // metal mirrors what is about it: the ground from below, a bright band over the horizon, a deeper sky above
    float3 mirrored = lerp(groundC * 0.7, skyC * lerp(1.8, 0.75, smoothstep(0.08, 0.85, ry)), smoothstep(-0.06, 0.08, ry));
    c = lerp(c, c * 0.45 + a * mirrored * lerp(0.5, 1.0, ao) * lerp(0.7, 1.0, sh), metal);
    float hl = saturate(dot(n, normalize(l + v)));
    c += metal * (pow(hl, 38.0) * float3(1.0, 0.96, 0.86) * 0.9 * sh) + (1.0 - metal) * pow(hl, 14.0) * 0.06;
    float locks = step(0.05, kind) * step(kind, 0.15) * (1.0 - coat.a); float3 fall = float3(0, 1, 0) - n * n.y; float along = dot(fall / max(length(fall), 0.05), normalize(l + v)); // hair falls from the crown: a band of light lies across it
    c += locks * sunC * lerp(a, float3(1, 1, 1), 0.18) * (pow(saturate(1.0 - along * along), 46.0) * smoothstep(0.0, 0.6, lam) * 1.0 * lerp(0.3, 1.0, sh) * ao);
    c += wet * (pow(hl, 42.0) * 0.5 * (0.3 + 0.7 * sh) + rim * 0.35 * up) * lerp(skyC, float3(1, 1, 1), 0.4); // and shines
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
    n = normalize(n + float3(0, 0.75, 0)); thick = 0.94; kind = 0.25 + 1.75 * step(8.5, kind); return seen; // 0.25: neither snow nor rain settles on it
}

// puddles where rain has gathered on flat ground: the sky in them, rings where drops fall
float3 BsPuddles(float3 c, float3 world, float3 n, float3 v, float t)
{
    float2 p = world.xz; float high = BsNoise(p * 0.42 + 21.0) * 0.72 + BsNoise(p * 1.5 + 4.0) * 0.28, flat_ = step(world.y, 0.08) * smoothstep(0.96, 0.99, n.y) * _BsFallen.y, deep = smoothstep(0.645, 0.675, high) * flat_, rim = smoothstep(0.55, 0.66, high) * flat_;
    float ring = 0.0;
    for (int i = 0; i < 2; i++)
    {
        float2 q = p * (1.7 - 0.4 * i) + i * 5.3, cell = floor(q); float h = BsHash(cell + i * 17.0), at = t * 1.3 + h * 7.0, age = frac(at); float2 o = 0.3 + 0.4 * float2(BsHash(cell + floor(at) + 3.0), BsHash(cell - floor(at) + 8.0));
        ring += saturate(1.0 - abs(length(q - cell - o) - age * 0.3) * 26.0) * (1.0 - age) * (1.0 - age);
    }
    float look = pow(1.0 - saturate(v.y), 2.0); float3 sky = lerp(BsLinear(_BsHaze.rgb), float3(0.3, 0.5, 0.74), 0.55);
    c *= 1.0 - 0.34 * rim; return lerp(c, c * 0.25 + sky * (0.42 + 0.6 * look + 0.16 * BsNoise(p * 1.1 + t * 0.35)) + sky * ring * 0.8, deep * 0.9);
}

float3 BsFar(float3 c, float3 world, float3 eye) { return lerp(c, BsLinear(_BsHaze.rgb), saturate((distance(world, eye) - _BsSpan.x) * _BsSpan.y)); }

float BsRipple(float2 p, float t) { return sin(p.x * 0.8 + t * 0.9 + sin(p.y * 0.5 + t * 0.3) * 1.6) * 0.5 + sin(p.y * 1.1 - t * 0.7 + sin(p.x * 0.6 - t * 0.4) * 1.4) * 0.5; }

// crooked plates: how far q is from the crack between the two nearest ones; tint: a number of its own for each plate
float BsPlates(float2 q, out float tint)
{
    float2 cell = floor(q - 0.5); float near = 9.0, next = 9.0; tint = 0.0;
    for (int i = 0; i < 4; i++)
    {
        float2 o = cell + float2(i & 1, i >> 1); float h = frac(sin(dot(o, float2(12.9898, 78.233))) * 43758.5), g = frac(h * 57.3), d = length(o + 0.5 + (float2(h, g) - 0.5) * 0.7 - q);
        next = min(next, max(d, near)); tint = d < near ? h : tint; near = min(near, d);
    }
    return next - near;
}

// heaped cloud: round tops, small ones on the big, 0 to 1
float BsHeap(float2 q)
{
    float h = 0.0, k = 0.6;
    for (int n = 0; n < 2; n++)
    {
        float2 cell = floor(q - 0.5); float near = 9.0; for (int i = 0; i < 4; i++) { float2 o = cell + float2(i & 1, i >> 1); float r = frac(sin(dot(o, float2(12.9898, 78.233))) * 43758.5), g = frac(r * 57.3); float2 e = o + 0.5 + (float2(r, g) - 0.5) * 0.6 - q; near = min(near, dot(e, e) * (0.8 + 0.7 * g)); }
        h += k * smoothstep(0.0, 0.9, 1.0 - near * 1.15); q = q * 2.7 + 3.1; k = 0.4;
    }
    return h;
}

// a sea of clouds; d: how far the nearest island is
float3 BsCloudSea(float2 p, float2 sun, float d, float t)
{
    float2 q = p * 0.115 + float2(t * 0.03, sin(p.x * 0.05 + t * 0.03) * 0.5); float h = BsHeap(q), up = h - BsHeap(q + sun * 0.14), wide = 0.5 + 0.5 * sin(p.x * 0.07 + sin(p.y * 0.09)) * sin(p.y * 0.08 - t * 0.02);
    float3 c = lerp(float3(0.42, 0.53, 0.76), float3(0.97, 0.97, 1.0), saturate(h * 0.85 + up * 1.1 + wide * 0.55 - 0.32));
    return c * lerp(0.7, 1.0, smoothstep(-1.0, 5.0, d + h * 3.0));
}

// what floats on the sea of this world. kind: 5 ice, 6 mirrored stars, 7 duckweed, 8 cream; a, b: the ripples here
float3 BsAfloat(float3 c, float2 p, float kind, float d, float a, float b, float t)
{
    float tint, away = smoothstep(0.8, 1.6, d);
    if (kind < 5.5)
    {
        float2 q = p * 0.15 + float2(t * 0.012, t * 0.005) + float2(b, a) * 0.012; float gap = BsPlates(q, tint), on = step(0.38, tint) * away, small; float gap2 = BsPlates(q * 2.6 + 4.0, small), on2 = step(0.55, small) * away * (1.0 - on);
        float body = max(on * smoothstep(0.10, 0.12, gap), on2 * smoothstep(0.14, 0.18, gap2)), top = max(on * smoothstep(0.15, 0.18, gap), on2 * smoothstep(0.24, 0.30, gap2));
        c *= 1.0 - 0.35 * max(on * smoothstep(0.02, 0.10, gap), 0.6 * on2 * smoothstep(0.04, 0.14, gap2)); // it darkens the water round it
        return lerp(lerp(c, float3(0.22, 0.50, 0.66), body), float3(0.74, 0.86, 0.93) * (0.9 + 0.16 * tint), top);
    }
    if (kind < 6.5)
    {
        for (int i = 0; i < 2; i++)
        {
            float2 q = p * (i == 0 ? 0.32 : 0.75) + float2(b, a) * 0.05 + float(i) * 7.3, o = floor(q); float h = frac(sin(dot(o, float2(12.9898, 78.233))) * 43758.5), g = frac(h * 57.3); float2 e = abs(q - o - 0.5 - (float2(h, g) - 0.5) * 0.6);
            float lit = step(0.58, h) * (0.55 + 0.45 * sin(t * (0.8 + g) + h * 40.0)); c += lit * (exp(-dot(e, e) * 160.0) + 0.6 * exp(-e.x * 60.0 - e.y * 9.0) + 0.6 * exp(-e.y * 60.0 - e.x * 9.0)) * lerp(float3(0.65, 0.8, 1.3), float3(1.2, 1.0, 0.7), g); // a star with four points
        }
        return c + float3(0.10, 0.05, 0.22) * smoothstep(-0.2, 1.1, sin(p.x * 0.09 + p.y * 0.13 + a * 0.4) + 0.4 * b);
    }
    if (kind < 7.5)
    {
        float m = BsRipple(p * 0.33 + 2.0, t * 0.06) * 0.6 + BsRipple(p * 1.1 + 5.0, t * 0.04) * 0.25 + 0.12 * sin(p.x * 5.0 + b) * sin(p.y * 5.3 - a), leaf = smoothstep(0.02, 0.2, BsPlates(p * 1.5, tint));
        c *= 1.0 - 0.35 * smoothstep(0.02, 0.2, m); return lerp(c, float3(0.13, 0.27, 0.035) * (0.45 + 0.5 * leaf + 0.45 * tint), smoothstep(0.20, 0.25, m));
    }
    float s = abs(sin(p.x * 0.13 + p.y * 0.09 + a * 1.1 + 0.7 * sin(p.y * 0.17)));
    return lerp(c, float3(1.0, 0.80, 0.84), (1.0 - smoothstep(0.06, 0.42, s)) * 0.75);
}

// water seen from above: ripples, the sky in it, paler shallows and foam where it meets an island. deep: its colour, linear; pool: 1 for a small one inland
// molten rock: glowing cells that drift along x and pour down over the edge, dark crust floating on them
// cold: how much more of it is crusted over
float3 BsLava(float3 world, float t, float cold)
{
    float2 p = float2((world.x - world.y * 2.4) * 0.55 - t * 0.55, world.z * 0.9);
    float a = BsRipple(p * 1.3 + float2(0, t * 0.1), 0), b = BsRipple(p * 2.9 + 5.0, 0), cells = sin(p.x * 2.1 + a * 1.7) * sin(p.y * 2.6 + b * 1.5 + a);
    float hot = smoothstep(-0.55, 0.85, a * 0.55 + b * 0.35 + cells * 0.5), skin = sin(p.x * 1.7 + b * 0.8 + 2.0) * sin(p.y * 1.9 - a * 1.2) + 0.18 * b + cold + 0.05 * sin(p.x * 11.0 + p.y * 4.0) * sin(p.y * 13.0 - p.x * 3.0), crust = smoothstep(0.47, 0.53, skin);
    float tint, gap = BsPlates(p * float2(1.9, 2.1) + float2(b, a) * 0.12, tint), crack = 1.0 - smoothstep(0.02, 0.12, gap);
    float3 c = lerp(float3(0.86, 0.10, 0.012), float3(1.25, 0.46, 0.05), hot); c = lerp(c, float3(1.5, 1.05, 0.32), smoothstep(0.72, 1.0, hot));
    c = lerp(c, float3(1.45, 0.80, 0.16), smoothstep(0.30, 0.48, skin) * 0.8); // white-hot where it gapes round a floe
    float3 plate = float3(0.075, 0.040, 0.038) * (0.75 + 0.8 * tint) * (0.75 + 0.5 * smoothstep(0.12, 0.5, gap));
    return lerp(c, lerp(plate, float3(1.0, 0.24, 0.03), crack * (1.0 - 0.75 * smoothstep(0.62, 1.0, skin))), crust);
}

// pool: 0 the open sea, 1 a pool inland, 2 lava; a sea of its own: 3 lava, 4 clouds, 5 ice, 6 stars, 7 duckweed, 8 cream; rim: how far a pool's shore is, 1 from 2.5 m on
float3 BsWater(float3 deep, float3 world, float3 v, float3 l, float t, float pool, float rim)
{
    if (pool > 1.5 && pool < 2.5) return BsLava(world, t, 0.0);
    float kind = pool; pool = step(0.5, pool) * step(pool, 1.5); float2 p = world.xz * (1.0 + 1.4 * pool); float d = 1000.0;
    for (int i = 0; i < 16; i++) d = min(d, i < (int)_BsIsleCount ? length(world.xz - _BsIsles[i].xy) - _BsIsles[i].z : 1000.0);
    d = lerp(d, 1000.0, pool); if (kind > 3.5 && kind < 4.5) return BsCloudSea(p, l.xz, d, t);
    float a = BsRipple(p, t), b = BsRipple(p * 2.3 + 7.0, t);
    if (kind > 2.5 && kind < 3.5) return lerp(BsLava(float3(p.x * 0.4, 0.0, p.y * 0.4), t * 0.3, 0.42) * 0.62, float3(1.4, 0.75, 0.16), (1.0 - smoothstep(0.1, 1.9, d + a * 0.35 + b * 0.2)) * 0.8);
    float3 n = normalize(float3(-(BsRipple(p + float2(0.3, 0), t) - a) * 0.22 - (BsRipple((p + float2(0.13, 0)) * 2.3 + 7.0, t) - b) * 0.16, 1.0, -(BsRipple(p + float2(0, 0.3), t) - a) * 0.22 - (BsRipple((p + float2(0, 0.13)) * 2.3 + 7.0, t) - b) * 0.16));
    float3 skyC = lerp(float3(0.52, 0.62, 0.78), BsLinear(_BsSky.rgb), _BsLookOn);
    float shallow = 1.0 - smoothstep(0.0, 11.0, d);
    float3 c = deep * lerp(0.62, 0.9, smoothstep(-1.0, 1.0, a * 0.6 + b * 0.4)) * (0.55 + 0.5 * saturate(dot(n, l)));
    c = lerp(c, deep * 0.7 + float3(0.10, 0.24, 0.20), max(shallow * 0.75, pool * 0.2));
    c += smoothstep(0.62, 0.80, sin(p.x * 0.55 + b * 1.1 + t * 0.25) * sin(p.y * 0.62 + a * 1.3 - t * 0.2)) * 0.065 * (skyC + 0.2) * (1.0 - shallow * 0.5);
    if (kind > 4.5) c = BsAfloat(c, p, kind, d, a, b, t);
    float w = d + a * 0.35 + b * 0.2, ring = frac((w - t * 0.55) / 3.4), ends = smoothstep(-0.5, 0.5, a + b * 0.2);
    float foam = max(1.0 - smoothstep(0.35, 0.6, w), smoothstep(0.0, 0.05, ring) * (1.0 - smoothstep(0.11 * ends, 0.05 + 0.11 * ends, ring)) * (1.0 - smoothstep(2.0, 8.5, d)) * smoothstep(0.0, 0.25, ends) * 0.7);
    float lap = rim * 2.5 + a * 0.07 + b * 0.05 + 0.07 * sin(t * 0.9), wave = frac(rim * 1.9 + t * 0.16 + a * 0.05), thin = smoothstep(-0.25, 0.75, a + b * 0.15); // a pool's edge: foam that comes and goes, faint rings running in, each thinning out to its ends
    foam = max(foam, pool * max(1.0 - smoothstep(0.10, 0.17, lap), smoothstep(0.0, 0.03, wave) * (1.0 - smoothstep(0.08 * thin, 0.03 + 0.08 * thin, wave)) * (1.0 - smoothstep(0.35, 0.8, rim)) * smoothstep(0.0, 0.25, thin) * 0.4));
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
// how much is left of what stands between the eye and a fighter: the look goes on through this place down to the height of his chest, and the map says if somebody is there
float BsVeil(float3 world, float3 eye)
{
    float3 way = world - eye; float on = (0.9 - eye.y) / min(way.y, -0.001); float2 at = eye.xz + way.xz * on;
    float who = _BsWorn.SampleLevel(sampler_BsWorn, at * _BsWornAt.x + 0.5, 0).a * _BsWornAt.y * step(_BsWornAt.z, length(world.xz));
    return 1.0 - 0.62 * smoothstep(0.15, 0.6, who) * smoothstep(0.9, 1.9, (on - 1.0) * length(way));
}
#endif
