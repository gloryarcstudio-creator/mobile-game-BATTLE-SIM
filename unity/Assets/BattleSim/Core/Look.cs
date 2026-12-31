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
        public (int rgb, double near, double far) Haze(Field f) => f.Fog ? (0xc9d3d6, 26, 105) : f.Blizzard ? (Mix(SkyBot, 0x93a4bb, .55), 45, 160) : f.Storm ? (Mix(SkyBot, 0x56607a, .7), 45, 160) : (SkyBot, 95, 210);
        public static int Times(int c, double k) { int f(int s) => (int)Math.Max(0, Math.Min(255, Math.Round((c >> s & 255) * k))); return f(16) << 16 | f(8) << 8 | f(0); }
    }
}
