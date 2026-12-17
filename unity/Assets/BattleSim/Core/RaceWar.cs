using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>
    /// «Битва рас» (the prototype's RaceWar, v130–v134): an army of one race against an army of another. The player picks their race,
    /// the foe's (or the dice, or a tournament against every race in a row) and a difficulty. The foe's army is one of its race's battle
    /// plans on the fight's own seeded dice, worth about its gold, on a map drawn from the same seed. Ported number for number
    /// (checked against racewar-reference.json); what it is made from comes from racewar.json.
    /// </summary>
    public sealed class RaceWar
    {
        public sealed class Diff { public string Name, Icon, Note; public double K; }
        sealed class Plan { public string Name; public List<(string t, double share)> Parts; }

        public const int MaxUnits = 56;
        public readonly int Budget;
        /// <summary>The races in the prototype's order (people first).</summary>
        public readonly IReadOnlyList<string> List;
        public readonly IReadOnlyList<Diff> Diffs;
        public readonly IReadOnlyList<string> MapPool;
        readonly Dictionary<string, double> power;
        readonly Dictionary<string, Dictionary<string, double>> pair = new Dictionary<string, Dictionary<string, double>>();
        readonly Dictionary<string, string> home;
        readonly List<Plan> rival = new List<Plan>();
        readonly GameData data; readonly Daily daily;

        public RaceWar(string json, GameData data, Daily daily)
        {
            this.data = data; this.daily = daily;
            var r = (Dictionary<string, object>)MiniJson.Parse(json);
            List = ((List<object>)r["list"]).Cast<string>().ToList();
            Budget = (int)(double)r["budget"];
            power = ((Dictionary<string, object>)r["power"]).ToDictionary(kv => kv.Key, kv => (double)kv.Value);
            foreach (var kv in (Dictionary<string, object>)r["pair"]) pair[kv.Key] = ((Dictionary<string, object>)kv.Value).ToDictionary(x => x.Key, x => (double)x.Value);
            home = ((Dictionary<string, object>)r["home"]).ToDictionary(kv => kv.Key, kv => (string)kv.Value);
            MapPool = ((List<object>)r["mapPool"]).Cast<string>().ToList();
            Diffs = ((List<object>)r["diff"]).Cast<Dictionary<string, object>>().Select(d => new Diff { Name = (string)d["name"], Icon = (string)d["icon"], Note = (string)d["note"], K = (double)d["k"] }).ToList();
            foreach (Dictionary<string, object> p in (List<object>)r["rival"])
                rival.Add(new Plan { Name = (string)p["name"], Parts = ((List<object>)p["parts"]).Cast<List<object>>().Select(x => ((string)x[0], (double)x[1])).ToList() });
        }

        static double JsRound(double v) => Math.Floor(v + .5);
        static int R10(double v) => (int)(JsRound(v / 10) * 10);
        string RaceOf(string t) => data.Units.TryGetValue(t, out var u) ? u.Race ?? "people" : null;

        public RaceDef Race(string r) => data.Race(r);
        public string NameOf(string r) => Race(r).Name;
        public string ChipOf(string r) => Race(r).Chip ?? Race(r).Name;
        public string ManyOf(string r) => Race(r).Many;
        public string HomeOf(string r) => home.TryGetValue(r, out var h) ? h : "meadow";
        /// <summary>The race's own fighters, in card order: the cards of a race battle.</summary>
        public string[] TypesOf(string r) => data.Order.Where(k => RaceOf(k) == r).ToArray();

        /// <summary>The foe's gold: the budget by difficulty, weighed by how strong each race is for its gold and the hard counters.</summary>
        public int ValueOf(string me, string foe, int k = 1)
        {
            double pk = pair.TryGetValue(me, out var pm) && pm.TryGetValue(foe, out var v) ? v : 1;
            double x = JsRound(Budget * (k >= 0 && k < Diffs.Count ? Diffs[k] : Diffs[1]).K * (power.TryGetValue(me, out var a) ? a : 1) / (power.TryGetValue(foe, out var b) ? b : 1) * pk / 10) * 10;
            return (int)Math.Max(400, Math.Min(3000, x));
        }

        /// <summary>The foe's army (the prototype's RaceWar.army): one of its race's battle plans, its shares shaken, worth about value.</summary>
        public (List<Placement> foes, int value, string name) Army(string foe, uint seed, string map, int value)
        {
            var R = Rush.Rng(unchecked((uint)(((int)seed ^ 0x5bd1e995) * 31 + 17)));
            double Span(double a, double b) => a + R() * (b - a);
            var own = rival.Where(a => a.Parts.All(p => RaceOf(p.t) == foe)).ToList();
            List<Plan> pool;
            if (foe == "people")
            {
                pool = daily.Archetypes.Where(a => !a.Name.StartsWith("Без") && !a.Name.StartsWith("Только")).Select(ToPlan).ToList();
                pool.Add(ToPlan(daily.Raid)); pool.AddRange(own);
            }
            else pool = own.Count > 0 ? own : new List<Plan> { new Plan { Name = NameOf(foe), Parts = TypesOf(foe).Select(t => (t, 1.0 / TypesOf(foe).Length)).ToList() } };
            var arch = pool[(int)Math.Floor(R() * pool.Count)];
            var ts = arch.Parts.Select(p => p.t).Where(data.Units.ContainsKey).ToList(); var c = new Dictionary<string, int>();
            int N(string t) => c.TryGetValue(t, out var n) ? n : 0;
            int Cost(string t) => data.Unit(t).Cost;
            foreach (var (t, share) in arch.Parts) if (data.Units.ContainsKey(t)) c[t] = (int)Math.Max(0, JsRound(value * share * Span(.75, 1.25) / Cost(t)));
            int Val() => ts.Sum(t => N(t) * Cost(t)); int Cnt() => ts.Sum(N);
            while (Cnt() > MaxUnits) { var t = ts.OrderByDescending(N).First(); c[t]--; } // thin the biggest crowd (stable sorts, as in the prototype)
            while (Val() > value * 1.04) { var t = ts.Where(x => N(x) > 0).OrderByDescending(x => N(x) * Cost(x)).First(); c[t]--; }
            for (int k = 0; k < 40 && Val() < value * .96 && Cnt() < MaxUnits; k++) { var t = ts[(int)Math.Floor(R() * ts.Count)]; if (Val() + Cost(t) <= value * 1.04) c[t] = N(t) + 1; }
            if (!ts.Any(t => N(t) > 0)) c[ts[0]] = (int)Math.Max(1, Math.Floor((double)value / Cost(ts[0])));
            var spots = daily.Layout(data.Order.Where(t => N(t) > 0).Select(t => (t, N(t))).ToList(), map, 1);
            return (spots.Select(a => new Placement(a.type, 1, a.x, a.z)).ToList(), spots.Sum(a => Cost(a.type)), arch.Name);
        }

        static Plan ToPlan(Daily.Arch a) => new Plan { Name = a.Name, Parts = a.Parts.Select(p => (p.t, p.share)).ToList() };

        public string MapOf(uint seed) => MapPool[(int)((seed >> 3) % (uint)MapPool.Count)];

        /// <summary>A fight: who against whom, its seed and difficulty, and whether it is a tournament stage.</summary>
        public sealed class Fight { public string Me, Foe; public uint Seed; public int Diff = 1; public bool Cup; }
        /// <summary>A tournament in progress: every other race in a shuffled order, the stage reached and the replays.</summary>
        public sealed class Cup { public string Me; public int Diff, I, Lost; public uint Seed; public List<string> Order; }

        /// <summary>What is kept between visits (the prototype's 'isl-race').</summary>
        public sealed class Record
        {
            public string Me = "people", Foe = "any"; public int Diff = 1, Wins;
            public Fight Fight; public Cup Cup;
            /// <summary>For each race: the races it beat, with the hardest difficulty (1 to 3); and the tournaments won, by difficulty.</summary>
            public readonly Dictionary<string, Dictionary<string, int>> Won = new Dictionary<string, Dictionary<string, int>>();
            public readonly Dictionary<string, int> Cups = new Dictionary<string, int>();

            public int Beaten(string me) => Won.TryGetValue(me, out var o) ? o.Count : 0;

            public string Save()
            {
                var inv = CultureInfo.InvariantCulture;
                string f = Fight == null ? "" : $"{Fight.Me},{Fight.Foe},{Fight.Seed.ToString(inv)},{Fight.Diff},{(Fight.Cup ? 1 : 0)}";
                string c = Cup == null ? "" : $"{Cup.Me},{Cup.Diff},{Cup.I},{Cup.Lost},{Cup.Seed.ToString(inv)},{string.Join(".", Cup.Order)}";
                string w = string.Join(";", Won.Select(kv => kv.Key + ":" + string.Join(".", kv.Value.Select(x => x.Key + "=" + x.Value))));
                return string.Join("|", Me, Foe, Diff, Wins, f, c, w, string.Join(".", Cups.Select(kv => kv.Key + "=" + kv.Value)));
            }

            public static Record Load(string s, IReadOnlyList<string> list)
            {
                var r = new Record(); if (string.IsNullOrEmpty(s)) return r;
                var inv = CultureInfo.InvariantCulture;
                try
                {
                    var p = s.Split('|'); if (p.Length < 8) return r;
                    if (list.Contains(p[0])) r.Me = p[0];
                    if (p[1] == "any" || p[1] == "cup" || list.Contains(p[1])) r.Foe = p[1];
                    int d = int.Parse(p[2], inv); if (d >= 0 && d <= 2) r.Diff = d;
                    r.Wins = int.Parse(p[3], inv);
                    if (p[4] != "") { var q = p[4].Split(','); if (list.Contains(q[0]) && list.Contains(q[1])) r.Fight = new Fight { Me = q[0], Foe = q[1], Seed = uint.Parse(q[2], inv), Diff = int.Parse(q[3], inv), Cup = q[4] == "1" }; }
                    if (p[5] != "")
                    {
                        var q = p[5].Split(','); var order = q[5].Split('.').Where(x => list.Contains(x) && x != q[0]).Distinct().ToList();
                        order.AddRange(list.Where(x => x != q[0] && !order.Contains(x))); // newcomers go last
                        var cup = new Cup { Me = q[0], Diff = int.Parse(q[1], inv), I = int.Parse(q[2], inv), Lost = int.Parse(q[3], inv), Seed = uint.Parse(q[4], inv), Order = order };
                        if (list.Contains(cup.Me) && cup.I >= 0 && cup.I < order.Count) r.Cup = cup;
                    }
                    foreach (var e in p[6].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        var q = e.Split(':'); var o = new Dictionary<string, int>();
                        foreach (var x in q[1].Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries)) { var y = x.Split('='); if (list.Contains(y[0])) o[y[0]] = int.Parse(y[1], inv); }
                        if (list.Contains(q[0]) && o.Count > 0) r.Won[q[0]] = o;
                    }
                    foreach (var x in p[7].Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries)) { var y = x.Split('='); if (list.Contains(y[0])) r.Cups[y[0]] = int.Parse(y[1], inv); }
                }
                catch (FormatException) { }
                catch (OverflowException) { }
                catch (IndexOutOfRangeException) { }
                return r;
            }
        }

        /// <summary>A new fight from the picker's choices (the dice pick the foe for «Любая»).</summary>
        public Fight Fresh(Record d, Random rnd)
        {
            var others = List.Where(x => x != d.Me).ToList();
            return new Fight { Me = d.Me, Foe = d.Foe == "any" ? others[rnd.Next(others.Count)] : d.Foe, Seed = (uint)rnd.Next() ^ (uint)rnd.Next() << 16, Diff = d.Diff };
        }

        public Cup NewCup(Record d, Random rnd)
        {
            var order = List.Where(x => x != d.Me).ToList();
            for (int i = order.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            return new Cup { Me = d.Me, Diff = d.Diff, Order = order, Seed = (uint)rnd.Next() ^ (uint)rnd.Next() << 16 };
        }

        public static Fight CupFight(Cup c) => new Fight { Me = c.Me, Foe = c.Order[c.I], Seed = unchecked(c.Seed + (uint)(c.I * 7919)), Diff = c.Diff, Cup = true };
        /// <summary>The picker's race and difficulty continue the tournament in progress.</summary>
        public static bool CupFits(Record d) => d.Cup != null && d.Cup.Me == d.Me && d.Cup.Diff == d.Diff;

        /// <summary>«В бой!»: the next fight from the picker (a tournament stage when the foe is «Турнир»).</summary>
        public void Go(Record d, Random rnd)
        {
            if (d.Foe == "cup") { if (!CupFits(d)) d.Cup = NewCup(d, rnd); d.Fight = CupFight(d.Cup); }
            else d.Fight = Fresh(d, rnd);
        }

        /// <summary>The fight as a level: the foe's homeland look, the map from the seed, the player's race's own cards.</summary>
        public Level Level(Fight f, out string arch, out int value)
        {
            string map = MapOf(f.Seed); var (foes, v, name) = Army(f.Foe, f.Seed, map, ValueOf(f.Me, f.Foe, f.Diff));
            arch = name; value = v; var D = Diffs[f.Diff];
            return new Level
            {
                Name = $"{ChipOf(f.Me)} ⚔️ {ChipOf(f.Foe)}", Hint = $"{NameOf(f.Foe)}, «{name}». {D.Icon} {D.Name}", Map = map, Theme = HomeOf(f.Foe), Color = Race(f.Foe).Color,
                Budget = Budget, Stars = new[] { R10(Budget * .85), R10(Budget * .7) }, Unlock = TypesOf(f.Me), Enemy = foes,
            };
        }

        /// <summary>The end of a race battle (the prototype's RaceWar.result): wins, the races beaten, the tournament. Returns the result lines.</summary>
        public List<string> Result(Record d, Fight f, bool win)
        {
            var lines = new List<string>();
            if (win)
            {
                d.Wins++; if (!d.Won.TryGetValue(f.Me, out var o)) d.Won[f.Me] = o = new Dictionary<string, int>();
                int was = o.TryGetValue(f.Foe, out var w) ? w : 0; o[f.Foe] = Math.Max(was, f.Diff + 1);
                lines.Add($"⚔️ Армия {ManyOf(f.Foe)} разбита! {ChipOf(f.Me)}: побеждено рас {d.Beaten(f.Me)} из {List.Count}");
                if (was > 0 && f.Diff + 1 > was) lines.Add($"{Diffs[f.Diff].Icon} Теперь твоя лучшая победа над этой расой на уровне «{Diffs[f.Diff].Name}»");
            }
            else if (!f.Cup) lines.Add($"⚔️ Армия {ManyOf(f.Foe)} оказалась сильнее. Переставь бойцов или начни новую битву.");
            var c = d.Cup;
            if (f.Cup && c != null && c.Me == f.Me && c.Order[c.I] == f.Foe) // a tournament stage
            {
                if (win)
                {
                    c.I++;
                    if (c.I >= c.Order.Count)
                    {
                        d.Cups[f.Me] = Math.Max(d.Cups.TryGetValue(f.Me, out var was) ? was : 0, c.Diff + 1); d.Cup = null;
                        lines.Add($"🏆 Турнир выигран! {NameOf(f.Me)}: все {c.Order.Count} рас побеждены подряд{(c.Lost > 0 ? $", переигровок {c.Lost}" : " без единой переигровки")}");
                    }
                    else lines.Add($"🏆 Этап {c.I} из {c.Order.Count} пройден. Дальше: {NameOf(c.Order[c.I])}");
                }
                else { c.Lost++; lines.Add("🏆 Турнир не окончен: переставь армию и пройди этот этап снова."); }
            }
            return lines;
        }
    }
}
