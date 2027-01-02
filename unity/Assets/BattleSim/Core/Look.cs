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
    }
}
