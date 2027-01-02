using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>A place's colours (themes.json, written by tools/unity/export-themes.js), each as 0xRRGGBB.</summary>
    public sealed class Look
    {
        public string Id;
        public int SkyTop, SkyBot, Grass, Grass2, Cliff, Water, Rock, Trunk;
        public int[] Leaves;
        /// <summary>What lies round the islands of this world: 0 water; 3 lava, 4 clouds, 5 water with ice, 6 with stars mirrored in it, 7 with duckweed, 8 cream (the shader's _Pool).</summary>
        public int Bed => Id == "paper" ? 2 : Id == "desert" || Id == "reef" || Id == "dusk" || Id == "frost" || Id == "glacier" || Id == "volcano" ? 0 : 1; // bare ground: 0 sand, ash and snow that the wind ripples, 1 stone, sugar or trodden earth, 2 card with its flutes
        public int Sea => Id == "volcano" ? 3 : Id == "peaks" ? 4 : Id == "frost" || Id == "glacier" ? 5 : Id == "starfall" ? 6 : Id == "bog" ? 7 : Id == "candy" ? 8 : 0;

        public static Dictionary<string, Look> ReadAll(string json)
        {
            var all = new Dictionary<string, Look>();
            int C(object o) => int.Parse(((string)o).TrimStart('#'), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            foreach (var kv in (Dictionary<string, object>)((Dictionary<string, object>)MiniJson.Parse(json))["themes"])
            {
                var t = (Dictionary<string, object>)kv.Value;
                all[kv.Key] = new Look
                {
                    Id = kv.Key, SkyTop = C(t["skyTop"]), SkyBot = C(t["skyBot"]), Grass = C(t["grass"]), Grass2 = C(t["grass2"]), Cliff = C(t["cliff"]), Water = C(t["water"]), Rock = C(t["rock"]), Trunk = C(t["trunk"]),
                    Leaves = ((List<object>)t["leaves"]).Select(C).ToArray(),
                };
            }
            return all;
        }

        public static int Mix(int a, int b, double t)
        {
            t = Math.Max(0, Math.Min(1, t)); int f(int s) => (int)Math.Round((a >> s & 255) * (1 - t) + (b >> s & 255) * t);
            return f(16) << 16 | f(8) << 8 | f(0);
        }
        /// <summary>What the far distance fades into on this field, and from how far to how far away: thick and close in fog, dark in a storm.</summary>
        public (int rgb, double near, double far) Haze(Field f) => f.Fog ? (0xc9d3d6, 20, 70) : f.Blizzard ? (Mix(SkyBot, 0x93a4bb, .55), 45, 160) : f.Storm ? (Mix(SkyBot, 0x56607a, .7), 45, 160) : (SkyBot, 95, 210);
        /// <summary>The light on this field: what the sky's own colour is mixed with and how much of it, and how much of the sun comes through.</summary>
        public static (int rgb, double much, double sun) Cast(Field f) => f == null ? (0, 0, 1) : f.Storm ? (0x5c6a8c, .55, .5) : f.Blizzard ? (0x7f9ccc, .5, .5) : f.Fog ? (0xb4c2c8, .3, .7) : (0, 0, 1);
        /// <summary>What the weather of this field leaves on everything: how thick the snow lies on heads and shoulders, how wet all is, 0 to 1.</summary>
        public (double snow, double wet) Fallen(Field f) => f != null && f.Blizzard ? (.95, 0) : f != null && f.Storm ? (0, 1) : (Id == "frost" ? .62 : 0, 0);
        public static int Times(int c, double k) { int f(int s) => (int)Math.Max(0, Math.Min(255, Math.Round((c >> s & 255) * k))); return f(16) << 16 | f(8) << 8 | f(0); }

        /// <summary>What people build of in each world: hewn stone, boards, and the spires of rock (dark layers, light layers); -1: the usual grey stone, brown boards and red sandstone.</summary>
        static readonly Dictionary<string, (int Stone, int Wood, int Dark, int Light)> Builds = new Dictionary<string, (int, int, int, int)>
        {
            ["candy"] = (0xf6dcc8, 0x8a4c2c, 0x8a4a2c, 0xffb4cc), ["jelly"] = (0xc9a2e4, 0xe8689c, 0x8a4ac8, 0xff9ad0), ["crystal"] = (0xa696cc, 0x75608e, 0x6a4fb0, 0xd8c6ff), ["paper"] = (0xece4d4, 0xc99c62, 0xb89468, 0xf8f2e4),
            ["glacier"] = (0xa9c9de, 0x8d7c70, 0x6fa4cc, 0xeaf7ff), ["frost"] = (0xa2b2c6, 0x86705f, 0x7488a8, 0xe4edf5), ["volcano"] = (0x6a5f68, 0x5c463c, 0x352d36, 0x6c5f68), ["gloom"] = (0x807a90, 0x63524e, 0x4e485c, 0x9a94aa),
            ["desert"] = (0xd2ac78, 0xa97c4e, -1, -1), ["crags"] = (0xa97a62, 0x7c5842, -1, -1), ["dusk"] = (0xb98a70, 0x86583c, -1, -1), ["reef"] = (0xd6c8a8, 0xa8895e, 0xb89468, 0xf2e6c8), ["junk"] = (0x9a9082, 0xa0643c, 0x7a4a32, 0xb8a890), ["clockwork"] = (0xa8957c, 0x8c6034, 0x7c5a34, 0xd8b06a),
            ["starfall"] = (0x8886b4, 0x6c6690, 0x4c4a80, 0xb8b6e4), ["bog"] = (0x8a927a, 0x6f5a3e, 0x59604a, 0xa8b08c), ["peaks"] = (0xb6b2c4, 0x946a48, 0x8682a0, 0xdedaec), ["bloom"] = (0xaea4be, 0x94644c, 0x8c80a0, 0xd8cce4), ["fae"] = (0xa8b4c4, 0x8a6850, 0x6c8a94, 0xc8e4e0),
            ["giants"] = (0x9a9aa4, 0x9b6a43, 0x74747f, 0xc2c2cc), ["taiga"] = (0x8e928c, 0x86603e, 0x6a6c68, 0xb4b6ae), ["shrooms"] = (0x9a948e, 0x94684a, 0x6e6258, 0xbcae9c),
        };
        static double Light(int c) => .299 * (c >> 16 & 255) + .587 * (c >> 8 & 255) + .114 * (c & 255);
        static int Lit(int c, double k) => k <= 1 ? Times(c, k) : Mix(c, 0xffffff, Math.Min(.7, (k - 1) * .6));
        /// <summary>The colour of a thing people built, as it is in this world: grey stone becomes the stone of the place and brown wood its wood, each as light or dark as it was; paint, iron and gold stay.</summary>
        public int Fit(int rgb, double grey = .2)
        {
            if (!Builds.TryGetValue(Id, out var own)) return rgb; int r = rgb >> 16 & 255, g = rgb >> 8 & 255, b = rgb & 255, hi = Math.Max(r, Math.Max(g, b)), lo = Math.Min(r, Math.Min(g, b)); if (hi == 0) return rgb; double full = (hi - lo) / (double)hi, l = Light(rgb);
            if (full < grey) return l > 78 && l < 225 ? Lit(own.Stone, l / 150) : rgb; double warm = (g - b) / (double)(hi - lo); // 0 red, .5 orange, 1 yellow
            return r == hi && b == lo && warm > .22 && warm < .68 && full < .76 && l < 190 && l > 30 ? Lit(own.Wood, l / 115) : rgb;
        }
        /// <summary>Sand as it is in this world: sugar, snow, ash or the dust of the place where the ground is no meadow, and mixed with its stone where it is.</summary>
        public int Sand(int rgb) => (Grass >> 8 & 255) > Math.Max(Grass >> 16 & 255, Grass & 255) ? Mix(rgb, Rock, Id == "meadow" || Id == "bloom" ? .1 : .38) : Mix(rgb, Grass, .62);
        static readonly Dictionary<string, (int Deep, int Brow)> Mires = new Dictionary<string, (int, int)>
        {
            ["glacier"] = (0x4f84ac, 0xf4fbff), ["frost"] = (0x56789c, 0xf0f6fb), ["candy"] = (0x4a2212, 0xb8713f), ["jelly"] = (0x6a2ea0, 0xe4a8ff), ["volcano"] = (0x241e20, 0x8f807a), ["crystal"] = (0x4c3a86, 0xdccdff), ["bog"] = (0x2f3320, 0x8c8f58), ["gloom"] = (0x2c2832, 0x8a8290),
            ["starfall"] = (0x201e4e, 0xa4a6f2), ["fae"] = (0x1f5a5e, 0xa8f0dc), ["shrooms"] = (0x3a2a3e, 0xa58aa0), ["junk"] = (0x3a2c20, 0xa88a64), ["taiga"] = (0x34281c, 0x94805e),
        };
        /// <summary>What one sinks in here: quicksand, or slush, chocolate, jelly, ash and mud, as dark and as light as that sand is.</summary>
        public int Mire(int sand) => Mires.TryGetValue(Id, out var own) ? Mix(own.Deep, own.Brow, (Light(sand) - 92) / 135) : sand;
        /// <summary>What the floor of the arena is strewn with.</summary>
        public int Strewn => Id == "meadow" || Id == "autumn" || Id == "desert" ? 0xd9c18c : Times(Mix(Sand(0xd9c18c), (Grass >> 8 & 255) > Math.Max(Grass >> 16 & 255, Grass & 255) ? Rock : Grass, .45), .9);
        /// <summary>The same for a spire of layered rock.</summary>
        public int Layer(int rgb) => Builds.TryGetValue(Id, out var own) && own.Dark >= 0 ? Mix(own.Dark, own.Light, (Light(rgb) - 92) / 100) : rgb;
    }
}
