using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>
    /// «Натиск» (the prototype's Rush, v16–v55): endless waves on the island. Survivors of a won wave come back to the places they
    /// started from at full health and a step more seasoned; the fallen are lost. Unspent gold and a reward carry on, and from the
    /// second wave the player takes one of three gifts. A lost wave ends the run. Enemy waves come from the daily's battle plans and
    /// layout on their own seeded dice, number for number as in the prototype (checked against rush-reference.json).
    /// </summary>
    public sealed class Rush
    {
        public const double VetStep = .1; public const int VetMax = 3;
        public const int Start = 600, V0 = 340, MaxUnits = 56; public const double Grow = 1.22, Reward = .55;
        static readonly string[] Heavy = { "beast", "catapult", "rider", "hammer" };
        static readonly string[] Fort = { "shield", "archer", "catapult", "healer", "drummer", "bomber", "hammer" };
        /// <summary>The look of the island changes every three waves.</summary>
        public static readonly string[] ThemeRot = { "meadow", "autumn", "frost", "dusk", "bloom" };

        /// <summary>A gift: gold and drill act at once; the others stack for the run, for the blue side only.</summary>
        public sealed class Boon
        {
            public string Id, Icon, Name, Desc; public string[] Types;
            public double Dmg, Hp, Heal, Dur, Aura;
        }
        /// <summary>The gifts in the prototype's order (the offer draws from this order).</summary>
        public static readonly Boon[] Boons =
        {
            new Boon { Id = "gold", Icon = "💰", Name = "Казна" },
            new Boon { Id = "drill", Icon = "🎖️", Name = "Учения", Desc = "Все бойцы в строю становятся опытнее на ступень: больше здоровья (до трёх ступеней)." },
            new Boon { Id = "arrows", Icon = "🏹", Name = "Калёные стрелы", Types = new[] { "archer", "steppe", "ballista" }, Dmg = .2, Desc = "Лучники, степняки и баллисты: урон +20%." },
            new Boon { Id = "blades", Icon = "⚔️", Name = "Точёные клинки", Types = new[] { "brawler", "spear", "hammer" }, Dmg = .2, Desc = "Рубаки, копейщики и молотобойцы: урон +20%." },
            new Boon { Id = "shields", Icon = "🛡️", Name = "Окованные щиты", Types = new[] { "shield" }, Hp = .25, Desc = "Щитоносцы: здоровье +25%." },
            new Boon { Id = "herbs", Icon = "🌿", Name = "Целебный сбор", Types = new[] { "healer" }, Heal = .4, Desc = "Травницы лечат на 40% сильнее." },
            new Boon { Id = "powder", Icon = "💥", Name = "Порох", Types = new[] { "bomber", "catapult" }, Dmg = .25, Desc = "Бочкари и катапульты: урон +25%." },
            new Boon { Id = "horns", Icon = "🐂", Name = "Боевые рога", Types = new[] { "rider", "beast" }, Dmg = .2, Desc = "Всадники и Рогачи: урон +20%." },
            new Boon { Id = "honey", Icon = "🍯", Name = "Медовые соты", Types = new[] { "bee" }, Dmg = .3, Desc = "Пасечники: рой жалит на 30% сильнее." },
            new Boon { Id = "nets", Icon = "🪢", Name = "Крепкие сети", Types = new[] { "netter" }, Dur = .35, Desc = "Ловчие: сеть держит на 35% дольше." },
            new Boon { Id = "hooks", Icon = "🪝", Name = "Острые крюки", Types = new[] { "hooker" }, Dmg = .3, Desc = "Крюкари: урон крюка +30%." },
            new Boon { Id = "drums", Icon = "🥁", Name = "Звонкие барабаны", Types = new[] { "drummer" }, Aura = .3, Desc = "Барабанщицы: круг ускорения шире на 30%." },
            new Boon { Id = "flags", Icon = "🎌", Name = "Шёлковые стяги", Types = new[] { "banner" }, Aura = .3, Desc = "Знаменосцы: круг защиты шире на 30%." },
        };
        public static Boon BoonOf(string id) => Boons.FirstOrDefault(b => b.Id == id);

        public static double VetBoost(int v) => 1 + VetStep * Math.Min(v, VetMax);
        public static int VetOf(double m) => (int)Math.Max(0, Math.Min(VetMax, JsRound(((m <= 0 ? 1 : m) - 1) / VetStep)));
        public static int BossOf(int n) => n % 5 != 0 ? 0 : Math.Min(3, n / 5);
        public static int GoldOf(int n) => R10(V0 * Math.Pow(Grow, n - 1) * .4);

        static double JsRound(double v) => Math.Floor(v + .5);
        static int R10(double v) => (int)(JsRound(v / 10) * 10);

        /// <summary>The prototype's mulberry32 stream from a 32-bit seed.</summary>
        public static Func<double> Rng(uint seed)
        {
            uint a = seed;
            return () =>
            {
                a += 0x6D2B79F5;
                uint t = (a ^ a >> 15) * (1 | a);
                t = (t + (t ^ t >> 7) * (61 | t)) ^ t;
                return (t ^ t >> 14) / 4294967296.0;
            };
        }

        /// <summary>One enemy wave: who stands where, its worth, the health multiplier of a hardened wave, its chiefs and whether it is an outpost.</summary>
        public sealed class Wave
        {
            public List<Placement> Foes; public int Value, Boss; public double Boost; public bool Fort; public string Title, Hint;
        }

        readonly GameData data; readonly Daily daily;
        public Rush(GameData data, Daily daily) { this.data = data; this.daily = daily; }

        /// <summary>Wave n of the run with this seed (the prototype's Rush.army).</summary>
        public Wave Army(int n, uint seed)
        {
            var R = Rng(unchecked((uint)((int)seed * 31 + n * 7919)));
            double Span(double a, double b) => a + R() * (b - a);
            T Pick<T>(IReadOnlyList<T> a) => a[(int)Math.Floor(R() * a.Count)];
            double V = V0 * Math.Pow(Grow, n - 1);
            var pool = daily.Archetypes.Where(a => n >= 3 || (a.Id != "zoo" && a.Id != "arty")).ToList(); if (n >= 4) pool.Add(daily.Raid);
            var arch = Pick(pool); int boss = BossOf(n); double Va = V - boss * data.Unit("chief").Cost;
            var keys = new List<string>(); var c = new Dictionary<string, int>(); // in the prototype's insertion order
            void Set(string t, int v) { if (!c.ContainsKey(t)) keys.Add(t); c[t] = v; }
            int N(string t) => c.TryGetValue(t, out var v) ? v : 0;
            foreach (var (t, share, _, _) in arch.Parts) Set(t, (int)Math.Max(0, JsRound(Va * share * Span(.8, 1.2) / data.Unit(t).Cost)));
            if (!c.Values.Any(v => v > 0)) Set("brawler", (int)Math.Max(3, JsRound(V / data.Unit("brawler").Cost / 2)));
            if (boss > 0) Set("chief", boss);
            int total = c.Values.Sum();
            while (total > MaxUnits) { var t = keys.OrderByDescending(k => c[k]).First(); c[t]--; total--; } // thin the biggest crowd (a stable sort)
            double value = keys.Sum(t => (double)c[t] * data.Unit(t).Cost);
            for (int k = 0; k < 8 && value < V * .9; k++) { var t = Pick(Heavy); Set(t, N(t) + 1); value += data.Unit(t).Cost; } // late waves grow in weight
            var spots = daily.Layout(data.Order.Where(t => N(t) > 0 && t != "spear" && t != "steppe").Select(t => (t, N(t))).ToList(), "island", 1);
            int val = spots.Sum(a => data.Unit(a.type).Cost);
            double boost = V > val * 1.15 ? Math.Min(5, JsRound(V / val * 20) / 20) : 1; // the crowd is full: veterans carry the rest
            bool fort = boss == 0 && n >= 3 && n % 4 == 3; // an outpost: its line and shooters hold their ground
            var foes = spots.Select(a =>
            {
                bool hold = fort && Fort.Contains(a.type);
                return new Placement(a.type, 1, a.x, a.z, hold, boost > 1 ? boost : 1);
            }).ToList();
            fort = fort && foes.Any(f => f.Hold);
            var w = new Wave { Foes = foes, Value = val, Boost = boost, Boss = boss, Fort = fort, Title = arch.Name, Hint = arch.Hint };
            if (boss > 0) { w.Title = $"👑 {(boss > 1 ? "Вожди ведут" : "Вождь ведёт")}: {arch.Name}"; w.Hint = arch.Hint + " Вождь рёвом раскидывает толпу: бей его издалека."; }
            else if (fort) { w.Title = $"🚩 Застава: {arch.Name}"; w.Hint = arch.Hint + " Застава ждёт на месте: подходи под прикрытием щитов или бей издалека."; }
            return w;
        }

        /// <summary>The three gifts offered before wave n (drill only while someone can still grow; a gift only if a card it helps is open).</summary>
        public static List<string> OfferFor(uint seed, int n, int kept, IReadOnlyCollection<string> have)
        {
            var R = Rng(unchecked((uint)((int)seed * 17 ^ n * 104729)));
            var pool = Boons.Where(b => (b.Id != "drill" || kept > 0) && (b.Types == null || b.Types.Any(have.Contains))).Select(b => b.Id).ToList();
            var o = new List<string>();
            while (o.Count < 3 && pool.Count > 0) { int i = (int)Math.Floor(R() * pool.Count); o.Add(pool[i]); pool.RemoveAt(i); }
            return o;
        }

        public static string BoonDesc(string id, int n) => id == "gold" ? $"+{GoldOf(n)} золота на эту волну." : BoonOf(id).Desc;

        /// <summary>The run's gifts on the blue side, once everyone stands (the prototype's applyBoons in beginBattle).</summary>
        public static void ApplyBoons(Battle b, IReadOnlyDictionary<string, int> boons)
        {
            if (boons == null || boons.Count == 0) return;
            foreach (var u in b.Fighters)
            {
                if (u.Team != 0) continue;
                double dm = 1, hm = 1, he = 1, du = 1, au = 1;
                foreach (var B in Boons)
                {
                    if (!boons.TryGetValue(B.Id, out var c) || c == 0 || B.Types == null || !B.Types.Contains(u.Def.Id)) continue;
                    dm += B.Dmg * c; hm += B.Hp * c; he += B.Heal * c; du += B.Dur * c; au += B.Aura * c;
                }
                if (dm != 1 || he != 1 || du != 1 || au != 1)
                {
                    var nd = u.Def.Clone();
                    if (nd.Damage != 0) nd.Damage *= dm;
                    foreach (var (k, m) in new[] { ("heal", he), ("dur", du), ("aura", au) }) if (nd.Stat(k) != 0) nd.Stats[k] *= m;
                    u.Def = nd;
                }
                if (hm != 1) { u.MaxHp *= hm; u.Hp = u.MaxHp; }
            }
        }

        public static string BoonLine(IReadOnlyDictionary<string, int> b) =>
            string.Join(" ", Boons.Where(B => b.TryGetValue(B.Id, out var c) && c > 0).Select(B => B.Icon + (b[B.Id] > 1 ? "×" + b[B.Id] : "")));

        /// <summary>A run in progress: the wave to fight, the gold for it, the veterans [type, x, z, waves survived], the gifts.</summary>
        public sealed class Run
        {
            public int Wave = 1, Budget = Start, Kills, Lost;
            public uint Seed;
            public List<(string type, double x, double z, int vet)> Army = new List<(string, double, double, int)>();
            public Dictionary<string, int> Boons = new Dictionary<string, int>();
            public List<string> Offer;
        }

        /// <summary>What is kept between visits (the prototype's 'isl-rush'): the best wave reached and the run in progress.</summary>
        public sealed class Record
        {
            public int Best; public Run Run;

            public string Save()
            {
                var inv = CultureInfo.InvariantCulture;
                if (Run == null) return Best.ToString(inv);
                var r = Run;
                return string.Join("|", Best.ToString(inv), r.Wave.ToString(inv), r.Budget.ToString(inv), r.Seed.ToString(inv), r.Kills.ToString(inv), r.Lost.ToString(inv),
                    string.Join(";", r.Army.Select(a => $"{a.type},{a.x.ToString("R", inv)},{a.z.ToString("R", inv)},{a.vet}")),
                    string.Join(";", r.Boons.Select(kv => kv.Key + ":" + kv.Value)), r.Offer == null ? "" : string.Join(",", r.Offer));
            }

            public static Record Load(string s)
            {
                var rec = new Record(); if (string.IsNullOrEmpty(s)) return rec;
                var inv = CultureInfo.InvariantCulture;
                try
                {
                    var p = s.Split('|'); rec.Best = int.Parse(p[0], inv);
                    if (p.Length < 9) return rec;
                    var r = new Run { Wave = int.Parse(p[1], inv), Budget = int.Parse(p[2], inv), Seed = uint.Parse(p[3], inv), Kills = int.Parse(p[4], inv), Lost = int.Parse(p[5], inv) };
                    foreach (var a in p[6].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                    { var q = a.Split(','); r.Army.Add((q[0], double.Parse(q[1], inv), double.Parse(q[2], inv), int.Parse(q[3], inv))); }
                    foreach (var a in p[7].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
                    { var q = a.Split(':'); r.Boons[q[0]] = int.Parse(q[1], inv); }
                    r.Offer = p[8].Length > 0 ? p[8].Split(',').ToList() : null;
                    if (r.Wave >= 1) rec.Run = r;
                }
                catch (FormatException) { }
                catch (OverflowException) { }
                catch (IndexOutOfRangeException) { }
                return rec;
            }
        }

        /// <summary>The run's wave as a level: the island, the run's gold, the cards the campaign has opened, the veterans on their spots.</summary>
        public Level Level(Run run, string[] cards, out Wave w)
        {
            int n = run.Wave; w = Army(n, run.Seed);
            return new Level
            {
                Name = $"Натиск · волна {n}", Hint = w.Title + ". " + w.Hint, Map = "island", Theme = ThemeRot[(n - 1) / 3 % ThemeRot.Length], Color = "#2f8fd8",
                Budget = run.Budget, Stars = new[] { 0, 0 }, Unlock = cards, Enemy = w.Foes,
                Mine = run.Army.Select(a => new Placement(a.type, 0, a.x, a.z, false, a.vet > 0 ? VetBoost(a.vet) : 1)).ToList(),
            };
        }

        /// <summary>A new run with a fresh seed.</summary>
        public static Run NewRun(uint seed) => new Run { Seed = seed };

        /// <summary>Takes gift k of the offer.</summary>
        public static bool Pick(Run run, string k)
        {
            if (run?.Offer == null || !run.Offer.Contains(k)) return false;
            if (k == "gold") run.Budget += GoldOf(run.Wave);
            else if (k == "drill") for (int i = 0; i < run.Army.Count; i++) { var a = run.Army[i]; a.vet = Math.Min(VetMax, a.vet + 1); run.Army[i] = a; }
            else run.Boons[k] = (run.Boons.TryGetValue(k, out var c) ? c : 0) + 1;
            run.Offer = null; return true;
        }

        /// <summary>
        /// The end of a wave (the prototype's Rush.result). setup is what stood at the start (the player's in their order),
        /// b the battle after it ended. A win carries the survivors and the gold on; a loss ends the run. Returns the lines for the result screen.
        /// </summary>
        public List<string> Result(Record rec, bool win, IReadOnlyList<Placement> setup, Battle b, int spent, int waveValue, IReadOnlyCollection<string> have)
        {
            var run = rec.Run; int n = run.Wave; var lines = new List<string>();
            var mine = b.Fighters.Take(setup.Count).Where(u => u.Team == 0).ToList();
            int kills = run.Kills + mine.Sum(u => u.Kills), lost = run.Lost + mine.Count(u => u.Dead && !u.Def.Has("pet"));
            if (win)
            {
                var keep = new List<(string, double, double, int)>();
                for (int i = 0; i < setup.Count; i++)
                {
                    var s = setup[i]; var u = b.Fighters[i];
                    if (s.Team == 0 && !u.Dead) keep.Add((s.Type, JsRound(s.X * 100) / 100, JsRound(s.Z * 100) / 100, Math.Min(VetMax, VetOf(s.Boost) + 1)));
                }
                int kept = keep.Sum(a => data.Unit(a.Item1).Cost), reward = R10(waveValue * Reward);
                rec.Best = Math.Max(rec.Best, n);
                rec.Run = new Run
                {
                    Wave = n + 1, Budget = kept + Math.Max(0, run.Budget - spent) + reward, Army = keep, Seed = run.Seed, Kills = kills, Lost = lost,
                    Boons = run.Boons, Offer = OfferFor(run.Seed, n + 1, keep.Count(a => a.Item4 < VetMax), have),
                };
                var nx = Army(n + 1, run.Seed);
                lines.Add($"🌊 Награда: +{reward} 💰. В строю {keep.Count}: они вернутся на свои места и станут опытнее.");
                lines.Add($"Следующая волна: {nx.Title}{(nx.Boost > 1 ? $" · закалка ❤×{nx.Boost.ToString(CultureInfo.InvariantCulture)}" : "")}. Перед ней выберешь 🎁 дар.");
            }
            else
            {
                bool best = n - 1 > rec.Best && n > 1; rec.Best = Math.Max(rec.Best, n - 1); rec.Run = null;
                lines.Add($"🌊 Пройдено волн: {n - 1}. {(best ? "Новый рекорд!" : rec.Best > 0 ? "Рекорд: " + rec.Best : "")}");
                lines.Add($"За весь натиск: побеждено врагов {kills}, павших своих {lost}");
            }
            return lines;
        }
    }
}
