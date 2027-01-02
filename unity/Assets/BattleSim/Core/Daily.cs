using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace BattleSim.Core
{
    /// <summary>
    /// The daily challenge (the prototype's Daily): every calendar day the same seeded dice build one enemy army from a set of archetypes,
    /// a field, a budget, the cards allowed and maybe a modifier. Ported number for number from Daily.gen, so a day gives the same
    /// challenge as in the prototype (checked against daily-reference.json). What it is made from comes from daily.json.
    /// </summary>
    public sealed class Daily
    {
        /// <summary>One day's challenge.</summary>
        public sealed class Day
        {
            public string Date, Theme, Map, Arch, Title, Hint, Mod;
            public string[] Cards;
            public List<(string type, double x, double z)> Army;
            public int Value, Budget;
            public int[] Stars;

            /// <summary>The challenge as a level to set up and fight: the enemy is the red side.</summary>
            public Level ToLevel() => new Level
            {
                Name = "Испытание дня", Hint = Title + ". " + Hint, Map = Map, Theme = Theme, Color = "#e0a21f", Budget = Budget, Stars = Stars,
                Unlock = Cards, Enemy = Army.Select(a => new Placement(a.type, 1, a.x, a.z)).ToList(),
            };
        }

        /// <summary>One of the enemy armies' battle plans (the prototype's Daily.ARCH and RAID): the share of the gold each type gets.</summary>
        public sealed class Arch { public string Id, Name, Hint; public double Bf; public List<(string t, double share, int lo, int hi)> Parts; public string[] Counters; }
        sealed class Mod { public string Name; public string[] Ban = new string[0]; public int Keep; }

        const string NewFrom = "2026-11-21", VolcFrom = "2026-11-24", FordFrom = "2026-11-23", SwampFrom = "2026-11-28", LakeFrom = "2026-11-25";
        const double ExtraP = .8, LateFloor = 1.03; const int ExtraTypes = 7, MaxUnits = 50;
        static readonly Dictionary<string, double> LateCut = new Dictionary<string, double> { ["wall"] = .12, ["swarm"] = .08, ["arty"] = .14, ["zoo"] = .03, ["rear"] = .1, ["raid"] = .2 };
        static readonly Dictionary<string, double> LateMap = new Dictionary<string, double> { ["island"] = .06, ["bridge"] = -.1, ["archipelago"] = 0, ["lanes"] = 0, ["ford"] = 0, ["lake"] = .06, ["swamp"] = .06 };

        readonly GameData data;
        readonly IReadOnlyDictionary<string, Field> fields;
        readonly List<Arch> arch = new List<Arch>();
        readonly Arch raid;
        readonly List<Mod> mods = new List<Mod>();
        readonly Dictionary<string, List<(string t, int lo, int hi)>> extraNew = new Dictionary<string, List<(string, int, int)>>();
        readonly Dictionary<string, double> front, sp, cols;
        readonly string[] pool, spice, dOrder;
        readonly List<(string id, bool noDaily)> themes = new List<(string, bool)>();

        public Daily(string json, GameData data, IReadOnlyDictionary<string, Field> fields)
        {
            this.data = data; this.fields = fields;
            var r = (Dictionary<string, object>)MiniJson.Parse(json);
            static string[] Strs(object o) => ((List<object>)o).Cast<string>().ToArray();
            static Dictionary<string, double> Nums(object o) => ((Dictionary<string, object>)o).ToDictionary(kv => kv.Key, kv => (double)kv.Value);
            static Arch A(object o)
            {
                var m = (Dictionary<string, object>)o;
                return new Arch
                {
                    Id = (string)m["id"], Name = (string)m["name"], Hint = (string)m["hint"], Bf = (double)m["bf"], Counters = Strs(m["counters"]),
                    Parts = ((List<object>)m["parts"]).Cast<List<object>>().Select(p => ((string)p[0], (double)p[1], (int)(double)p[2], (int)(double)p[3])).ToList(),
                };
            }
            foreach (var a in (List<object>)r["arch"]) arch.Add(A(a));
            raid = A(r["raid"]);
            foreach (Dictionary<string, object> m in (List<object>)r["mods"])
                mods.Add(new Mod { Name = (string)m["name"], Ban = m.TryGetValue("ban", out var b) ? Strs(b) : new string[0], Keep = m.TryGetValue("keep", out var k) ? (int)(double)k : 0 });
            foreach (var kv in (Dictionary<string, object>)r["extraNew"])
                extraNew[kv.Key] = ((List<object>)kv.Value).Cast<List<object>>().Select(p => ((string)p[0], (int)(double)p[1], (int)(double)p[2])).ToList();
            front = Nums(r["front"]); sp = Nums(r["sp"]); cols = Nums(r["cols"]);
            pool = Strs(r["pool"]); spice = Strs(r["spice"]);
            var outs = new HashSet<string>(Strs(r["dailyOut"]));
            dOrder = data.Order.Where(t => !outs.Contains(t)).ToArray();
            foreach (Dictionary<string, object> t in (List<object>)r["themes"]) themes.Add(((string)t["id"], (bool)t["noDaily"]));
        }

        /// <summary>The battle plans in the prototype's order (Daily.ARCH), and the raid (Daily.RAID); the rush draws its waves from them.</summary>
        public IReadOnlyList<Arch> Archetypes => arch;
        public Arch Raid => raid;

        /// <summary>The types the daily keeps (the eleven it was tuned on), in card order.</summary>
        public IReadOnlyList<string> Order => dOrder;

        /// <summary>The prototype's prng: an FNV-1a hash of the text seeds a mulberry32 stream.</summary>
        public static Func<double> Prng(string str)
        {
            uint h = 2166136261;
            foreach (char c in str) { h ^= c; h *= 16777619; }
            uint a = h;
            return () =>
            {
                a += 0x6D2B79F5;
                uint t = (a ^ a >> 15) * (1 | a);
                t = (t + (t ^ t >> 7) * (61 | t)) ^ t;
                return (t ^ t >> 14) / 4294967296.0;
            };
        }

        static double JsRound(double v) => Math.Floor(v + .5);
        static int R10(double v) => (int)(JsRound(v / 10) * 10);
        static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));

        /// <summary>JavaScript's +x.toFixed(d): the nearest d-decimal number by x's exact value, the larger magnitude on a tie.</summary>
        public static double Fixed(double x, int d)
        {
            if (x == 0 || double.IsNaN(x) || double.IsInfinity(x)) return x;
            double ax = Math.Abs(x), k = Math.Pow(10, d);
            long bits = BitConverter.DoubleToInt64Bits(ax); int exp = (int)((bits >> 52) & 0x7FF); long man = bits & 0xFFFFFFFFFFFFFL;
            if (exp == 0) exp++; else man |= 1L << 52;
            exp -= 1075; // ax = man * 2^exp
            BigInteger num = man, den = BigInteger.One;
            if (exp > 0) num <<= exp; else den <<= -exp;
            num *= (BigInteger)k; // ax * 10^d = num / den
            BigInteger n = BigInteger.Divide(num, den), rem = num - n * den;
            if (rem * 2 >= den) n += 1; // the larger n on a tie
            return Math.Sign(x) * (double)n / k;
        }

        /// <summary>Rows of each type, front to back, centred in the team's zone; squeezed, then widened, until the army fits the zone's depth.</summary>
        public List<(string type, double x, double z)> Layout(List<(string type, int n)> groups, string mapKey, int team, bool wide = false)
        {
            var zn = fields[mapKey].Zones[team]; int dir = team != 0 ? -1 : 1;
            double cx = (zn.X0 + zn.X1) / 2, width = zn.X1 - zn.X0 - 1.4, room = zn.Z1 - zn.Z0 - .8;
            var gs = groups.Where(g => g.n > 0).OrderBy(g => front[g.type]).ToList(); // a stable sort, like the prototype's
            var plan = new List<(string type, int n, double sp, int cols, double rs, double z)>();
            for (int pass = 0; pass < 8; pass++)
            {
                double k = Math.Pow(.88, pass % 4); bool free = wide || pass >= 4; double depth = 0; plan.Clear();
                foreach (var (type, n) in gs)
                {
                    double r = data.Unit(type).Radius, min = r * 2 + .3, s = Math.Max(min, sp[type] * k);
                    int c = (int)Math.Max(1, Math.Min(Math.Min(n, Math.Floor(width / s) + 1), free ? 99 : cols[type])), rows = (n + c - 1) / c;
                    double rs = (min + s) / 2;
                    plan.Add((type, n, s, c, rs, depth + r)); depth += r * 2 + (rows - 1) * rs + .35;
                }
                if (depth - .35 <= room) break;
            }
            double front0 = team != 0 ? zn.Z1 - .4 : zn.Z0 + .4;
            var o = new List<(string, double, double)>();
            foreach (var g in plan)
                for (int i = 0; i < g.n; i++)
                {
                    int row = i / g.cols, inRow = Math.Min(g.cols, g.n - row * g.cols), c = i % g.cols;
                    o.Add((g.type, Fixed(cx + (c - (inRow - 1) / 2.0) * g.sp, 2), Fixed(Clamp(front0 + dir * (g.z + row * g.rs), zn.Z0 + .3, zn.Z1 - .3), 2)));
                }
            return o;
        }

        /// <summary>The challenge of a day ("yyyy-mm-dd").</summary>
        public Day Gen(string day)
        {
            var R = Prng("isl-daily/" + day);
            T Pick<T>(IReadOnlyList<T> a) => a[(int)Math.Floor(R() * a.Count)];
            double Span(double a, double b) => a + R() * (b - a);
            bool late = string.CompareOrdinal(day, NewFrom) >= 0;
            string theme0 = Pick(themes.Where(t => (late || t.id != "bloom") && t.id != "volcano" && !t.noDaily).Select(t => t.id).ToList());
            string map0 = Pick(late ? new[] { "island", "island", "bridge", "archipelago", "lanes" } : new[] { "island", "island", "bridge", "archipelago" });
            var arch0 = Pick(arch);
            string theme1 = string.CompareOrdinal(day, VolcFrom) >= 0 && Prng("isl-daily/volc/" + day)() < .18 ? "volcano" : theme0;
            string map1 = string.CompareOrdinal(day, FordFrom) >= 0 && map0 != "island" && Prng("isl-daily/ford/" + day)() < .3 ? "ford" : map0;
            string mapL = string.CompareOrdinal(day, LakeFrom) >= 0 && map1 == "island" && Prng("isl-daily/lake/" + day)() < .4 ? "lake" : map1;
            string map = string.CompareOrdinal(day, SwampFrom) >= 0 && mapL == "island" && Prng("isl-daily/swamp/" + day)() < .35 ? "swamp" : mapL;
            string theme = map == "swamp" && !(theme1 == "meadow" || theme1 == "bloom" || theme1 == "autumn") ? "meadow" : theme1;
            var R3 = Prng("isl-daily/v6/" + day);
            var a = late && R3() < 1.0 / 5 && map0 != "island" ? raid : arch0;
            double V = Span(700, 1400);
            // the army's counts, in the order the prototype's object got its keys (it counts the keys, zeros too)
            var keys = new List<string>(); var n = new Dictionary<string, int>();
            void Set(string t, int v) { if (!n.ContainsKey(t)) keys.Add(t); n[t] = v; }
            int N(string t) => n.TryGetValue(t, out var v) ? v : 0;
            foreach (var (type, share, lo, hi) in a.Parts) Set(type, (int)Clamp(JsRound(V * share * Span(.75, 1.25) / data.Unit(type).Cost), lo, hi));
            if (R() < .35) { var extra = spice.Where(t => N(t) == 0).ToList(); if (extra.Count > 0) { var t = Pick(extra); Set(t, 1 + (int)Math.Floor(R() * 3)); } }
            if (late && a != raid)
                foreach (var (t, lo, hi) in extraNew[a.Id])
                    if (R3() < ExtraP && (N(t) != 0 || keys.Count < ExtraTypes)) Set(t, Math.Max(N(t), lo + (int)Math.Floor(R3() * (hi - lo + 1))));
            if (map == "lake") { var RL = Prng("isl-daily/lake-riders/" + day); if (N("rider") != 0 || keys.Count < ExtraTypes) Set("rider", Math.Max(N("rider"), 2 + (int)Math.Floor(RL() * 3))); }
            int total = keys.Sum(N);
            while (total > MaxUnits) { var t = keys.OrderByDescending(N).First(); n[t]--; total--; } // thin the biggest crowd
            var army = Layout(dOrder.Where(t => N(t) > 0).Select(t => (t, N(t))).ToList(), map, 1);
            int value = army.Sum(x => data.Unit(x.type).Cost);
            Mod mod = R() < .5 ? Pick(mods) : null; string modName = mod?.Name;
            var cards = (late ? dOrder : pool).ToList();
            if (mod != null && mod.Keep > 0)
            {
                List<string> Shuf(IEnumerable<string> src) { var l = src.ToList(); for (int i = l.Count - 1; i > 0; i--) { int j = (int)Math.Floor(R() * (i + 1)); (l[i], l[j]) = (l[j], l[i]); } return l; }
                var keep = Shuf(a.Counters).Take(2).ToList(); string line = Pick(new[] { "brawler", "shield" });
                if (!keep.Contains("brawler") && !keep.Contains("shield")) keep.Add(line);
                int fixedN = keep.Count;
                foreach (var t in Shuf(pool)) if (keep.Count < mod.Keep && !keep.Contains(t)) keep.Add(t);
                var R2 = Prng("isl-daily/new/" + day);
                if (late)
                    foreach (var t in dOrder)
                        if (!pool.Contains(t) && !keep.Contains(t) && R2() < (double)(mod.Keep - fixedN) / (dOrder.Length - fixedN))
                        {
                            var slots = keep.Select((k, i) => i).Where(i => i >= fixedN && pool.Contains(keep[i])).ToList();
                            if (slots.Count > 0) keep[slots[(int)Math.Floor(R2() * slots.Count)]] = t;
                        }
                cards = dOrder.Where(keep.Contains).ToList();
            }
            else if (mod != null)
            {
                if (a.Counters.Count(t => !mod.Ban.Contains(t)) < 2) { mod = null; modName = null; }
                else cards = (late ? dOrder : pool).Where(t => !mod.Ban.Contains(t)).ToList();
            }
            if (late && map == "lanes" && cards.Contains("rider")) // «Три моста»: no riders (they flank over the side bridges)
            {
                if (mod != null && mod.Keep > 0) { var alt = pool.Where(t => !cards.Contains(t)).ToList(); var sub = alt[(int)Math.Floor(R3() * alt.Count)]; var c0 = cards; cards = dOrder.Where(t => t != "rider" && (c0.Contains(t) || t == sub)).ToList(); }
                else { modName = mod != null ? mod.Name + " и всадников" : "Без всадников"; cards = cards.Where(t => t != "rider").ToList(); }
            }
            int budget = R10(value * Clamp(a.Bf + (map == "bridge" ? .06 : 0) + R() * .08 - (late ? LateCut[a.Id] + LateMap[map] : 0), late ? LateFloor : 1.1, 1.3));
            return new Day
            {
                Date = day, Theme = theme, Map = map, Arch = a.Id, Title = a.Name, Hint = a.Hint, Mod = modName ?? "", Cards = cards.ToArray(), Army = army,
                Value = value, Budget = budget, Stars = new[] { R10(value), R10(value * .85) },
            };
        }

        /// <summary>The prototype's dayKey: the local calendar day as "yyyy-mm-dd".</summary>
        public static string DayKey(DateTime d) => d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
    }
}
