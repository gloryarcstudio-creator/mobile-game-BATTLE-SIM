using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>How one joins a battle that has begun: up from where a body lay, out of a grave, from an egg, split off a slime, sprung up like a mushroom, shimmering out of hot air, cut out of paper.</summary>
    public enum Coming { None, Body, Grave, Egg, Blob, Sprout, Mirage, Paper }

    /// <summary>One placed fighter before the battle: type, side (0 blue, 1 red) and spot on the field.</summary>
    public readonly struct Placement
    {
        public readonly string Type;
        public readonly int Team;
        public readonly double X, Z;
        /// <summary>The order «Стоять»: waits where it was put until a foe comes close or hits it.</summary>
        public readonly bool Hold;
        /// <summary>A health multiplier above 1: the rush's veterans and its hardened waves (the prototype's u.boost).</summary>
        public readonly double Boost;
        public Placement(string type, int team, double x, double z, bool hold = false, double boost = 1) { Type = type; Team = team; X = x; Z = z; Hold = hold; Boost = boost; }
    }

    /// <summary>
    /// What a battle's records count for the result lines and the medals (the prototype's stats): fallen into the sea per side,
    /// the blue side's best bolt, net and swarm, what its banners spared, foes off the ford into the waterfall, falcon dazes.
    /// </summary>
    public sealed class BattleTally
    {
        public readonly int[] Rings = new int[2];
        public int Pierce, Net, Sting, Fall, Lake, Blind;
        public double Saved;
    }

    /// <summary>What a battle ended with (the prototype's simulate() result).</summary>
    public sealed class BattleResult
    {
        /// <summary>0 blue, 1 red, -1 nobody (time ran out with both sides still armed).</summary>
        public int Winner;
        public double Time;
        public int BlueLeft, RedLeft;
    }

    /// <summary>
    /// The battle itself, ported from the prototype (Unit.update, pickTarget, attack, hurt, separate, step, simulate).
    /// u2 covers what the first fighters of the people need: walking, turning, crowding, knock-back, falling off the island,
    /// melee blows, arrow volleys (with pinning) and healing. Fighters with special skills are added step by step;
    /// <see cref="IsSupported"/> tells which ones already fight as in the prototype.
    /// Runs on a fixed step of 1/60 s, with all chance from one <see cref="BattleDice"/>, so a seed replays the same battle.
    /// </summary>
    public sealed class Battle
    {
        public const double Step = 1.0 / 60;
        /// <summary>The «Остров» field: one round island of this radius around the centre.</summary>
        /// <summary>Height of the sea below the island (the prototype's WATER_Y).</summary>
        public const double WaterY = -14;

        public readonly GameData Data;
        public readonly BattleDice Dice;
        public readonly List<Fighter> Fighters = new List<Fighter>();
        public readonly List<Arrow> Arrows = new List<Arrow>();
        public readonly List<Bolt> Bolts = new List<Bolt>();
        public readonly List<Hook> Hooks = new List<Hook>();
        public double Time { get; private set; }

        bool flip;
        readonly List<Fighter>[] alive = { new List<Fighter>(), new List<Fighter>() };

        public Battle(GameData data, uint seed)
        {
            Data = data;
            Dice = new BattleDice(seed);
            Loose = new Random((int)seed);
            Blockers.AddRange(Map.RuinBlockers()); // the field's colonnades are solid
            Blockers.AddRange(Map.TowerBlockers()); // and its towers
            Blockers.AddRange(Map.LairBlockers()); // and the dragon's rock
            towers = Map.Towers.Select((t, i) => new Tower { X = t.x, Z = t.z, Team = t.team, Cd = Field.WtCd * (.5 + .1 * i) }).ToArray();
            FieldClock = 0; ThinHoles = Map.Thin ? new HashSet<int>() : null; DrawOpen = false;
            if (Map.Altar) Blockers.Add((0, 0)); // the altar stone is solid
            Blockers.AddRange(Map.PropBlockers()); // braziers, hives, spires, cages
            if (Map.Cannon) foreach (var (x, z) in Field.CnP) cannons.Add(new Gun { X = x, Z = z, Next = Field.CnT0, Aim = Math.Atan2(-z, -x) });
            Blockers.AddRange(Map.PropBlockers2()); // the turnstile's hub, the hourglass, the flytraps, the cannons
            kegs = Map.Kegs.Select(k => new Keg { X = k.x, Z = k.z, T = -1 }).ToArray(); // every stack whole, every pit covered, every crystal there
            pits = Map.Traps.Select(p => new Pit { X = p.x, Z = p.z }).ToArray();
            crys = Map.Crys.Select(c => new Crystal { X = c.x, Z = c.z }).ToArray();
        }

        /// <summary>Choices the prototype makes with Math.random (not its battle dice), such as which way a firetail darts round a foe.</summary>
        internal readonly Random Loose;

        /// <summary>
        /// Fighters already ported, by id. Their stats come from game-data.json; their skills are coded here,
        /// so a fighter joins this list only once everything it does in the prototype is ported and checked.
        /// </summary>
        public static readonly HashSet<string> Ported = new HashSet<string>
        {
            "brawler", "shield", "archer", "healer",       // u2
            "catapult", "bomber", "drummer", "banner",      // u5
            "beast", "spear", "hammer", "ballista",         // u6
            "hooker", "steppe", "chief", "rider",           // u7
            "bee", "netter", "falcon", "houndsman", "hound", // u8
            "brute", "shaman", "axer", "headsman", "heaver", "duelist", // u9 orcs
            "imp", "spitter", "devourer", "kindler", "changeling", "lender", // u10 demons
            "ranger", "dancer", "treant", "dawn", "hawkeye", "harpist", // u11 elves
            "skeleton", "necro", "ghost", "blackknight", "reaper", "plague", "bones", // u12 undead
            "thunder", "miner", "iron", "smith", "warden", "winch",
            "darter", "chameleon", "basilisk", "varan", "snaketooth", "boa", // u14 lizards
            "siren", "triton", "kraken", "turtle", "tidepriest", "remora", // u15 sea folk
            "harpy", "storm", "griffin", "cloudmaid", "gustlash", "zarnica", // u16 sky folk
            "goblin", "trapper", "walker", "headhunter", "huckster", "sharper", // u17 goblins
            "troll", "hurler", "bouncer", "avenger", "colossus", "lumber", // u18 giants // u13 dwarves
            "beetle", "wasp", "queen", "ant", "cicada", "mosquito", "sprayer", // u19 insects
            "amanita", "puffball", "bolete", "sprout", "deathcap", "dizzycap", "tinder", // u20 mushroom folk
            "icewitch", "icegolem", "mammoth", "skater", "frostmason", "angler", // u21 ice folk
            "weaver", "mirage", "whirl", "sandworm", "genie", "duster", "sunpriest", // u22 sand folk
            "were", "werewolf", "alpha", "owl", "bear", "skunk", "wolverine", // u23 wild folk
            "scale", "drakeling", "dragon", "spike", "flamepriest", "firetail", // u24 dragonkin
            "knight", "comet", "titan", "stargazer", "luna", "starspin", // u25 star folk
            "windup", "clock", "chimer", "alarm", "pendulum", "secondhand", // u26 clockwork folk
            "sunflower", "gardener", "thorn", "bamboo", "burdock", "nettle", // u27 flower folk
            "shard", "tuner", "druse", "prism", "spire", "diamond", // u28 crystal folk
            "pixie", "enchant", "stag", "shrinker", "gatekeeper", "whisper", // u29 fairy folk
            "slime", "slimelet", "slinger", "jking", "droplet", "mimic", "studen", // u30 jelly folk
            "snipper", "planer", "pdragon", "teller", "screener", "clerk", // u31 paper folk
            "gummer", "toffee", "ginger", "pinata", "zefir", "tort", // u32 candy folk
        };

        public static bool IsSupported(UnitDef d) => Ported.Contains(d.Id);

        internal double Rand(double a, double b) => a + (b - a) * Dice.Next();

        public Fighter Add(Placement p)
        {
            var def = Data.Unit(p.Type);
            if (!IsSupported(def)) throw new NotSupportedException($"fighter '{def.Id}' ({def.Name}) is not ported yet");
            var f = new Fighter(this, def, p.Team, p.X, p.Z);
            if (p.Boost > 1) { f.Hp = f.MaxHp = def.Hp * p.Boost; f.Boost = p.Boost; }
            if (p.Hold) { f.Hold = true; f.Held0 = true; }
            f.Blows = Roster.Count % 2; f.Seed = Kin.Seed(p.X, p.Z, p.Team); Fighters.Add(f); Roster.Add(f);
            return f;
        }

        public IReadOnlyList<Fighter> Alive(int team) => alive[team];

        /// <summary>The field being fought on (the prototype's MAP). Set it before a battle is made.</summary>
        public static Field Map = Field.Island;
        /// <summary>The records for the result lines and the medals.</summary>
        public readonly BattleTally Tally = new BattleTally();
        /// <summary>
        /// Everyone who ever stood in this battle, in the order added (the prototype's roster): the setup first, then summons.
        /// Unlike Fighters, the fallen into the sea stay in it.
        /// </summary>
        public readonly List<Fighter> Roster = new List<Fighter>();
        /// <summary>The battle clock as the field sees it (crumbling rings); -1 while placing, when the field is whole.</summary>
        public static double FieldClock = -1;
        /// <summary>The broken floes of «Хрупкий лёд» in the battle under way (null off it), and whether the drawbridge of «Цепной мост» is down.</summary>
        public static HashSet<int> ThinHoles;
        public static bool DrawOpen;
        public static bool OnGround(double x, double z) => Map.OnGround(x, z);
        /// <summary>How far this one would strike from there: less in the fog, more from a hill (as Fighter.FogR has it in the battle).</summary>
        public static double Reach(UnitDef d, double x, double z)
        {
            double r = Map.Fog && d.Range > 3 ? Math.Min(d.Range, Field.FogSee) : d.Range; if (d.Range <= 3 || d.Has("fly")) return r;
            foreach (var q in Map.Hills) if (Sq(x - q.x, z - q.z) < (q.rm + .05) * (q.rm + .05)) return r * Field.HillK; return r;
        }
        /// <summary>How deep the water is at a place now, and how high its face: for the drawing.</summary>
        internal double WaterAt(double x, double z, out double top) => Map.Water(x, z, Time, out top);

        const double NavCrowdK = .35, NavCrowdMax = 4.5, NavStick = 1.5, NavTurn = 7;
        int[][] navCrowd; double navCrowdAt = -1;

        /// <summary>Teammates on bridge i or at its mouths, counted once per step, as extra walking length (the prototype's navCrowd).</summary>
        double NavCrowd(int team, int i)
        {
            if (navCrowd == null || navCrowdAt != Time)
            {
                navCrowdAt = Time; var bs = Map.Bridges;
                navCrowd = new[] { new int[bs.Length], new int[bs.Length] };
                foreach (var v in Fighters)
                {
                    if (v.Dead || v.Removed) continue;
                    for (int k = 0; k < bs.Length; k++) { var q = bs[k]; if (v.X > q.X0 - .5 && v.X < q.X1 + .5 && v.Z > q.Z0 - 2.5 && v.Z < q.Z1 + 2.5) navCrowd[v.Team][k]++; }
                }
            }
            return Math.Min(NavCrowdMax, navCrowd[team][i] * NavCrowdK);
        }

        static double NavTo(int r, (double x, double z, int b, int land) p, double x, double z) =>
            r < 0 ? (p.b == -1 - r ? Math.Abs(z - p.z) : -1) : p.land == r ? Hypot(x - p.x, z - p.z) : -1;

        /// <summary>
        /// The shortest walk from (ax, az) to (bx, bz) on a lanes field (the prototype's navWalk): first is the first portal to make for
        /// (-1: straight there), ra the walker's region. With u (pick), entering a bridge costs its crowd, the bridge u chose before is
        /// a little cheaper, and once on a bridge turning back costs a lot. No dice are drawn.
        /// </summary>
        public double NavWalk(Fighter u, double ax, double az, double bx, double bz, bool pick, out int first, out int ra)
        {
            var N = Map.Nav; var P = N.P; int k = P.Length;
            ra = Map.RegionAt(ax, az); int rb = Map.RegionAt(bx, bz);
            first = -1;
            if (ra == rb) return Hypot(bx - ax, bz - az);
            var toB = new double[k];
            for (int i = 0; i < k; i++) toB[i] = NavTo(rb, P[i], bx, bz);
            var rest = new double[k]; // from land: into the bridge by end i and across it; from a bridge: off by end i, then on
            for (int i = 0; i < k; i++)
            {
                int o = i ^ 1; double cross = Math.Abs(P[i].z - P[o].z), a = toB[i] >= 0 ? toB[i] : 1e9, c = 1e9;
                for (int j = 0; j < k; j++) if (toB[j] >= 0) { if (cross + N.D[o, j] + toB[j] < a) a = cross + N.D[o, j] + toB[j]; if (N.D[i, j] + toB[j] < c) c = N.D[i, j] + toB[j]; }
                rest[i] = ra < 0 ? c : a;
            }
            int ahead = pick && ra < 0 && u.NavIn >= 0 && P[u.NavIn].b == -1 - ra ? u.NavIn ^ 1 : -1; // on the bridge it chose: the far end
            double best = 1e9;
            for (int i = 0; i < k; i++)
            {
                double c = NavTo(ra, P[i], ax, az); if (c < 0) continue;
                if (pick) { if (ra >= 0) c += NavCrowd(u.Team, P[i].b) - (i == u.NavIn ? NavStick : 0); else if (ahead >= 0 && i != ahead) c += NavTurn; }
                if (c + rest[i] < best) { best = c + rest[i]; first = i; }
            }
            return best;
        }

        /// <summary>Healers, drummers and banners alone cannot hurt anyone: a side with only them has lost.</summary>
        bool Armed(int team) => deep[team] > 0 || alive[team].Any(u => u.Def.Kind != "heal" && u.Def.Kind != "decoy" && (u.Def.Kind != "aura" || u.Def.Stats.ContainsKey("brood")));

        /// <summary>Fighters out of sight underground, per side: not in Alive, but the side still stands.</summary>
        readonly int[] deep = new int[2];

        /// <summary>
        /// What is to be heard: names of sounds (sounds.json), in the order they happened. Null, and nothing is noted (simulated battles);
        /// whoever plays the sounds puts a list here and empties it every frame. The battle itself never reads it, and noting a sound throws no dice.
        /// </summary>
        public List<string> Cues;
        internal void Cue(string sound) { if (Cues != null && Cues.Count < 48) Cues.Add(sound); }
        /// <summary>What is to be seen of someone's art or of a burst: what, where, how wide, which way.</summary>
        public readonly struct Flare { public readonly string What; public readonly double X, Y, Z, R, Face, Head; /// <summary>Whose doing it is, where that is known.</summary>
            public readonly Fighter By; public Flare(string what, double x, double y, double z, double r, double face, double head, Fighter by = null) { By = by; What = what; X = x; Y = y; Z = z; R = r; Face = face; Head = head; } }
        /// <summary>The same for the eye (Effects): null and silent unless someone draws the battle, emptied by him, never read by the rules.</summary>
        public List<Flare> Flares;
        internal void Show(string what, double x, double y, double z, double r = 0, double face = 0, double head = 1.6, Fighter by = null) { if (Flares != null && Flares.Count < 64) Flares.Add(new Flare(what, x, y, z, r, face, head, by)); }
        /// <summary>r: how far it reaches; 0: about himself.</summary>
        internal void Show(string what, Fighter u, double r = 0, double face = 0) { if (Flares != null) Show(what, u.X, u.Y, u.Z, r > 0 ? r : u.R, face != 0 ? face : u.Face, Fighter.HeadH(u), u); }
        int seldom;
        /// <summary>For what happens at every shot: heard one time in three.</summary>
        internal void CueSeldom(string sound) { if (Cues != null && seldom++ % 3 == 0) Cue(sound); }

        /// <summary>
        /// The bright moments, to be written over the field (Herald): like Cues, null and silent unless someone reads it, and never read by the battle.
        /// </summary>
        public List<Shout> Shouts;
        /// <summary>Both sides are the player's (the sandbox): the lines speak of blue and red, not of friend and foe.</summary>
        public bool BothMine;
        internal void Say(string text, int team, double weight) { if (Shouts != null && Shouts.Count < 16) Shouts.Add(new Shout(text, team, weight)); }
        /// <summary>Of one of the great ones his name is told, and it matters more.</summary>
        static bool Great(Fighter u) { switch (u.Def.Id) { case "beast": case "chief": case "rider": case "steppe": case "catapult": case "ballista": case "hammer": return true; default: return false; } }
        void SayOf(Fighter u, string great, string plain, int team, double more, double less) { if (Shouts == null) return; if (Great(u)) Say(u.Def.Name + great, team, more); else Say(plain, team, less); }
        internal bool blooded; bool iceSaid; readonly bool[] lastSaid = new bool[2];
        /// <summary>One side of at least five is down to its last.</summary>
        void SayLast()
        {
            for (int t = 0; t < 2; t++) if (!lastSaid[t] && alive[t].Count == 1 && alive[1 - t].Count > 1 && Roster.Count(u => u.Team == t) >= 5) { lastSaid[t] = true; Say(BothMine ? t == 1 ? "Остался один красный!" : "Остался один синий!" : t == 1 ? "Последний враг!" : "Остался один боец!", 1 - t, 3); }
        }

        /// <summary>The sounds of the fields that follow the clock alone: the tide coming in, the arcs of the crumbling land.</summary>
        void FieldCues()
        {
            double t0 = Time - Step;
            if (Map.Tide && Field.TideLv(Time) > 0 && Field.TideLv(t0) <= 0) Cue("surf");
            foreach (var g in Map.Rings) for (int k = 0; k < Field.CrN; k++) { double t = g.t + k * Field.CrStep; if (Time >= t && t0 < t) Cue("crumble"); }
        }

        /// <summary>One fixed step of the whole battle (the prototype's step()).</summary>
        public void Tick()
        {
            const double dt = Step;
            // a wrecked walker bursts and its driver jumps out
            foreach (var u in Fighters.Where(u => u.Dead && u.Def.Texts.ContainsKey("pilot") && !u.Ejected && !u.Removed).ToList()) u.Eject();
            // a fallen bolete breaks up into mushroomlings
            foreach (var u in Fighters.Where(u => u.Dead && u.Def.Stats.ContainsKey("spawnN") && !u.Sprouted && !u.Removed).ToList()) Sprout(u);
            // a wounded slime splits
            foreach (var u in Fighters.Where(u => !u.Dead && u.Def.Stats.ContainsKey("split") && !u.Budded && !u.Removed && u.Hp < u.MaxHp * u.Def.Stat("split") && u.Y > -.2 && OnGround(u.X, u.Z)).ToList()) Bud(u);
            // a charm wears off, or ends with the siren, or when its own side has no other fighter left
            if (Fighters.Any(u => u.Team0 != null))
                foreach (var u in Fighters.ToList())
                {
                    if (u.Team0 == null) continue;
                    u.CharmT -= dt;
                    if (u.CharmT <= 0 || u.Dead || u.Removed || u.CharmBy == null || u.CharmBy.Dead ||
                        !Fighters.Any(f => f.Team == u.Team0 && !f.Dead && !f.Removed && (f.Under || (f.Def.Kind != "heal" && f.Def.Kind != "aura" && f.Def.Kind != "decoy")))) Uncharm(u);
                }
            alive[0].Clear(); alive[1].Clear(); deep[0] = deep[1] = 0;
            foreach (var u in Fighters) if (!u.Dead && !u.Removed) { if (u.Under) deep[u.Team]++; else alive[u.Team].Add(u); }
            Regs.Clear(); for (int t = 0; t < 2; t++) foreach (var u in alive[t]) if (u.Def.Stats.ContainsKey("regR")) Regs.Add(u); // the registrars on the field
            Time += dt; FieldClock = Time; if (Cues != null) FieldCues(); if (Shouts != null && !Over) SayLast();
            if (Walls.Count > 0) TickWalls(dt);
            if (Floes.Count > 0) TickFloes(dt);
            if (Map.Geysers.Length > 0) TickGeysers(dt);
            if (Map.Wind) TickWind(dt);
            if (Map.Lava.Length > 0) TickLava(dt);
            if (Map.Springs.Length > 0) TickSpring(dt);
            if (Map.Pads.Length > 0 && !Peace) TickPads(dt); // when all is decided no trap of the field catches a victor any more
            if (Map.Meteor) TickStars(dt);
            if (Map.Twister) TickTwisters(dt);
            if (kegs.Length > 0) TickKegs(dt);
            if (pits.Length > 0 && !Peace) TickPits();
            if (crys.Length > 0) TickCrys();
            if (towers.Length > 0) TickTowers(dt);
            if (Map.Blizzard) TickBlizzard(dt);
            if (Map.Storm) TickStorm(dt);
            if (Map.Poppies.Length > 0) TickPoppy(dt);
            if (Map.Grave) TickGrave();
            if (Map.Lair) TickDragon(dt);
            if (Map.Quake) TickQuake();
            if (Map.Rocks) TickRocks(dt);
            if (Map.Draw) TickDraw();
            if (Map.Thin) TickThin(dt);
            if (Map.Altar) TickAltar(dt);
            if (Map.Hives) TickHives(dt);
            if (Map.Cages) TickCages(dt);
            if (Map.Turn) TickTurn(dt);
            if (Map.Whirl) TickWhirl(dt);
            if (Map.Portals && !Peace) TickPortals();
            if (Map.Flytrap && !Peace) TickFlytrap(dt);
            if (Map.Cannon) TickCannon();
            TickThreads(dt);
            if (Past.Count > 0) TickPast(dt);
            Auras_(dt);
            Revives(dt);
            // fallen skeletons stand up again as bones; necromancers raise bodies near them
            foreach (var u in Fighters.Where(u => u.Dead && u.Def.Stats.ContainsKey("rise") && !u.Rose && !u.Removed && u.DeadT >= u.Def.Stat("rise")).ToList()) RiseBones(u);
            foreach (var nc in Fighters.Where(u => u.Def.Id == "necro" && !u.Dead && !u.Removed).ToList()) Raise(nc, dt);
            ReleasePacks();
            // a snipper cuts out the fallen in paper
            foreach (var c in Fighters.Where(u => u.Dead && !u.Removed && !u.Copied && u.LastBy != null && u.LastBy.Def.Stats.ContainsKey("copyMax") && u.DeadT >= .35 && u.DeadT < 2).ToList()) CutCopy(c.LastBy, c);
            foreach (var w in Fighters.Where(u => u.Def.Has("mirage") && !u.Dead && !u.Removed).ToList()) Weave(w, dt);
            foreach (var q in Fighters.Where(u => u.Def.Stats.ContainsKey("brood") && !u.Dead && !u.Removed).ToList()) Brood(q, dt);
            // every other step the fighters move in reverse order, so neither side always acts first (the prototype's flip)
            flip = !flip;
            int n = Fighters.Count;
            for (int i = 0; i < n; i++) { var u = Fighters[flip ? n - 1 - i : i]; if (!u.Removed) u.Update(dt); }
            Separate();
            UpdateArrows(dt);
            UpdateRolls(dt);
            UpdateShots(dt);
            UpdateBolts(dt);
            UpdateHooks(dt);
            UpdatePlanes(dt);
            UpdateGumBubbles(dt);
            UpdateFalcons(dt);
            UpdateCandies(dt);
            UpdateSwarms(dt);
            UpdateClouds(dt);
            UpdateFlames(dt);
            UpdateComets(dt);
            UpdateWards(dt);
            UpdateAlarms(dt);
            UpdateBeds(dt);
            foreach (var u in Fighters) if (u.Dead && u.GumT > 0) u.GumT = 0; // a bubble is gone once its foe dies
            UpdateShards(dt);
            UpdateLinks(dt);
            UpdateFences(dt);
            UpdateTraps();
            foreach (var z in Zaps) z.T += dt;
            Zaps.RemoveAll(z => z.T > .3);
            foreach (var w in Waves) w.T += dt;
            Waves.RemoveAll(w => w.T > .6);
            Fighters.RemoveAll(u => u.Removed);
        }

        /// <summary>
        /// Before the fighters move: a drummer hastes every friend within her aura (blows 30% and steps 15% faster),
        /// a banner guards every friend within his (a quarter less harm, pushed and thrown 40% less).
        /// </summary>
        void Auras_(double dt)
        {
            foreach (var u in Fighters) { u.Haste = false; u.Guard = 0; u.Lust = null; u.Hot = null; }
            if (tortAny) foreach (var u in Fighters) if (!u.Dead && !u.Under && u.TortRu > Time) u.Haste = true; // out of a cake in a sugar rush
            // who stands in a sun priest's heat
            foreach (var sp in Fighters)
            {
                var hd = sp.Def;
                if (!hd.Stats.ContainsKey("heat") || sp.Removed) continue;
                if (sp.Dead || sp.Under || sp.SleepT > 0 || sp.FrogT > 0 || sp.IceT > 0 || sp.StoneT > 0 || sp.SunT > 0 || sp.PlgT > 0 || sp.Net > 0) continue;
                double R2 = hd.Stat("heatR") * hd.Stat("heatR");
                foreach (var f in alive[1 - sp.Team]) { if (Sq(f.X - sp.X, f.Z - sp.Z) >= R2 || Fighter.NoHeat(f)) continue; f.Hot = sp; }
            }
            // a shaman's bloodlust (the first shaman in the list wins an overlap)
            foreach (var u in Fighters) { if (!(u.RhT > 0)) continue; u.RhT -= dt; if (u.RhT <= 0 || u.Dead) u.RhT = 0; } // the nettles' rash runs down
            foreach (var sh in Fighters)
            {
                if (sh.Dead || sh.Removed || sh.Def.Id != "shaman" || sh.SleepT > 0 || sh.FrogT > 0 || sh.IceT > 0 || sh.SilT > 0) continue;
                double A2 = sh.Def.Stat("aura") * sh.Def.Stat("aura");
                foreach (var a in alive[sh.Team]) if (a != sh && a.Lust == null && Sq(a.X - sh.X, a.Z - sh.Z) < A2) a.Lust = sh;
                if ((sh.Beat -= dt) <= 0) { sh.Beat = 1.6; sh.Attacking = .3; }
            }
            foreach (var dr in Fighters)
            {
                if (dr.Dead || dr.Removed || dr.Def.Id != "drummer" || dr.SleepT > 0 || dr.FrogT > 0 || dr.IceT > 0 || dr.SilT > 0) continue;
                double A2 = dr.Def.Stat("aura") * dr.Def.Stat("aura");
                foreach (var a in alive[dr.Team]) if (a != dr && Sq(a.X - dr.X, a.Z - dr.Z) < A2) a.Haste = true;
                if ((dr.Beat -= dt) <= 0) { Cue("drum"); dr.Beat = 1.2; dr.Attacking = .3; }
            }
            if (alOwn >= 0) foreach (var a in alive[alOwn]) a.Haste = true; // the altar's side is hasted
            foreach (var bn in Fighters)
            {
                if (bn.Dead || bn.Removed || bn.Def.Id != "banner" || bn.SleepT > 0 || bn.FrogT > 0 || bn.IceT > 0 || bn.SilT > 0) continue;
                double A2 = bn.Def.Stat("aura") * bn.Def.Stat("aura");
                foreach (var a in alive[bn.Team]) if (a != bn && Sq(a.X - bn.X, a.Z - bn.Z) < A2) a.Guard = Math.Max(a.Guard, bn.Def.Stat("guard"));
            }
            // every half second each one's health is noted, for the clockmaker
            if ((hpTick -= dt) <= 0) { hpTick += .5; foreach (var u in Fighters) if (!u.Dead) { u.HpH.Add(u.Hp); if (u.HpH.Count > 7) u.HpH.RemoveAt(0); } }
            foreach (var ck in Fighters)
            {
                // the clockmaker turns time back
                if (!ck.Def.Stats.ContainsKey("turn") || ck.Dead || ck.Removed || ck.SleepT > 0 || ck.FrogT > 0 || ck.IceT > 0 || ck.StoneT > 0 || ck.SilT > 0 || ck.Net > 0) continue;
                ck.turnT = (ck.turnT ?? 2) - dt;
                if (ck.turnT <= 0) ck.turnT = TurnBack(ck) ? ck.Def.Stat("turn") : .4;
            }
            foreach (var gd in Fighters)
            {
                // the gardener plants her beds
                if (!gd.Def.Stats.ContainsKey("bed") || gd.Dead || gd.Removed || gd.Under || gd.Inside != null || gd.SleepT > 0 || gd.FrogT > 0 || gd.IceT > 0 || gd.StoneT > 0 || gd.SilT > 0 || gd.Net > 0) continue;
                gd.bdT = (gd.bdT ?? 1.5) - dt;
                if (gd.bdT <= 0) gd.bdT = PlantBed(gd) ? gd.Def.Stat("bed") : .4;
            }
            foreach (var tn in Fighters)
            {
                // the resonator links his friends
                if (!tn.Def.Stats.ContainsKey("link") || tn.Dead || tn.Removed || tn.Under || tn.Inside != null || tn.SleepT > 0 || tn.FrogT > 0 || tn.IceT > 0 || tn.StoneT > 0 || tn.SilT > 0 || tn.Net > 0) continue;
                tn.lkT = (tn.lkT ?? 1.5) - dt;
                if (tn.lkT <= 0) tn.lkT = LinkUp(tn) ? tn.Def.Stat("link") : .4;
            }
        }

        double hpTick;
        internal bool rashBusy;

        /// <summary>Foes with crystal shards stuck in them (they melt shardDur s after the last one struck).</summary>
        public readonly List<Fighter> Shards = new List<Fighter>();

        internal void StickShard(Fighter u, Fighter src)
        {
            // one more shard sticks in u; the shardN-th shatters them all
            var D = Data.Unit("shard");
            u.ShN++; u.ShT = D.Stat("shardDur");
            if (u.ShN >= D.Stat("shardN")) { u.ShN = 0; Shatter(u, src); return; }
            if (!Shards.Contains(u)) Shards.Add(u);
        }

        void Shatter(Fighter u, Fighter src)
        {
            // the shards burst: shBurst to him, half of it to his friends within shBurstR; a blow from within (no armour dulls it)
            Cue("shatter"); var D = Data.Unit("shard"); double x = u.X, z = u.Z, R0 = D.Stat("shBurstR"); Show("shards", u, R0);
            var near = alive[u.Team].Where(v => v != u && !v.Dead && !v.Under && v.Inside == null && !v.Def.Has("ethereal") && Sq(v.X - x, v.Z - z) < (R0 + v.R) * (R0 + v.R)).ToList();
            u.Hurt(D.Stat("shBurst") * Rand(.9, 1.1), .01, 0, .6, 0, false, src);
            foreach (var v in near) if (!v.Dead) { double dx = v.X - x; v.Hurt(D.Stat("shBurst") * .5 * Rand(.9, 1.1), dx != 0 ? dx : .01, v.Z - z, .8, 0, false, src); }
        }

        void UpdateShards(double dt)
        {
            for (int i = 0; i < Shards.Count; i++)
            {
                var u = Shards[i];
                if (u.Dead || u.Removed || u.Under || u.Inside != null || !(u.ShN > 0) || (u.ShT -= dt) <= 0) { u.ShN = 0; Shards.RemoveAt(i--); }
            }
        }

        /// <summary>A resonator's link: harm to one of the linked is shared out among them all, and dulled.</summary>
        public sealed class Link { public List<Fighter> M; public double T, Total, Fx; public Fighter Src; public int Team; public bool On = true; }
        public readonly List<Link> Links = new List<Link>();
        internal bool linkSharing, refracting, screening, boinging, tortAny;

        /// <summary>A gum bubble floating to its foe.</summary>
        public sealed class Gum { public int Team; public Fighter Src, Tgt; public double X, Y, Z, T, Dmg; }
        public readonly List<Gum> Gums = new List<Gum>();
        internal void BlowGum(Fighter from, Fighter t)
        {
            Cue("boink"); double s0 = Math.Sin(from.Face), c0 = Math.Cos(from.Face);
            Gums.Add(new Gum { Team = from.Team, Src = from, Tgt = t, X = from.X + s0 * .55, Y = Fighter.HeadH(from) - .2, Z = from.Z + c0 * .55, Dmg = from.Def.Damage });
        }
        /// <summary>A foe a gum bubble can lift: on foot, light enough, not already afloat (nor, unless this is that bubble, one with a bubble on its way).</summary>
        internal bool Gumable(Fighter f, UnitDef d, bool flying) => !f.Dead && !f.Removed && !f.Def.Has("fly") && !f.Def.Has("ethereal") && !f.Def.Has("decoy") && !f.Under && f.Inside == null && f.Def.Mass <= d.Stat("gumMass") && !(f.GumT > 0) && f.Y < .3 && !(f.StoneT > 0) && !(f.IceT > 0) && !(f.FrogT > 0)
            && (flying || !Gums.Any(p => p.Tgt == f));
        void UpdateGumBubbles(double dt)
        {
            for (int i = Gums.Count - 1; i >= 0; i--)
            {
                var p = Gums[i]; var t = p.Tgt; p.T += dt;
                if (t.Dead || t.Removed || t.Under || p.T > 3) { Gums.RemoveAt(i); continue; }
                double ty = t.Y + Fighter.HeadH(t) * .55, dx = t.X - p.X, dy = ty - p.Y, dz = t.Z - p.Z, L = Math.Sqrt(dx * dx + dy * dy + dz * dz), st = 8.5 * dt; if (L == 0) L = .001;
                if (L <= st + t.R * .6)
                {
                    Gums.RemoveAt(i);
                    if (!t.Dodged()) { double ux = dx / L; t.Hurt(p.Dmg * Rand(.9, 1.1), ux != 0 ? ux : .01, dz / L, 0, 0, true, p.Src); if (!t.Dead && Gumable(t, p.Src.Def, true)) t.FloatUp(p.Src); }
                    continue;
                }
                p.X += dx / L * st; p.Y += dy / L * st; p.Z += dz / L * st;
            }
        }

        /// <summary>A wrapped candy out of a pinata: it flies out for .4 s, then rolls to the nearest wounded friend within candyRoll m; one that touches it eats it.</summary>
        public sealed class Candy { public int Team; public Fighter Src; public double X0, Z0, X, Z, T; }
        public readonly List<Candy> Candies = new List<Candy>();
        internal void DropCandy(Fighter u)
        {
            Cue("candy"); Show("confetti", u); double x = u.X, z = u.Z;
            for (int k = 0; k < 4; k++) { double a = Rand(0, Math.PI * 2), r = Rand(1, 2.2), cx = u.X + Math.Sin(a) * r, cz = u.Z + Math.Cos(a) * r; if (OnGround(cx, cz)) { x = cx; z = cz; break; } }
            Candies.Add(new Candy { Team = u.Team, Src = u, X0 = u.X, Z0 = u.Z, X = x, Z = z });
        }
        void UpdateCandies(double dt)
        {
            for (int i = Candies.Count - 1; i >= 0; i--)
            {
                var c = Candies[i]; var d = c.Src.Def; c.T += dt;
                if (c.T > d.Stat("candyT")) { Candies.RemoveAt(i); continue; }
                if (c.T < .4) continue;
                Fighter best = null; double bd = d.Stat("candyRoll") * d.Stat("candyRoll");
                foreach (var v in alive[c.Team]) { if (v == c.Src || v.Dead || v.Removed || v.Under || v.Inside != null || v.Def.Has("decoy") || v.Y > .6 || v.Hp >= v.MaxHp) continue; double q = Sq(v.X - c.X, v.Z - c.Z); if (q < bd) { bd = q; best = v; } }
                if (best == null) continue;
                double L = Math.Sqrt(bd);
                if (L <= .35 + best.R) { double h = Math.Min(best.MaxHp - best.Hp, d.Stat("candyHeal")); best.Hp += h; Candies.RemoveAt(i); continue; }
                double st = Math.Min(L, d.Stat("candyV") * dt); c.X += (best.X - c.X) / L * st; c.Z += (best.Z - c.Z) / L * st;
            }
        }

        bool LinkUp(Fighter tn)
        {
            // links up to linkN of his friends standing by the one of them nearest the foe (that one within linkR of him); at least linkMin, none linked already, one link of his at a time
            var d = tn.Def; if (Links.Any(k => k.Src == tn)) return false;
            Fighter front = null; double fd = 64, lr = d.Stat("linkR");
            foreach (var a in alive[tn.Team])
            {
                if (a == tn || a.Dead || a.Under || a.Inside != null || a.Def.Has("decoy") || a.Lnk != null || Sq(a.X - tn.X, a.Z - tn.Z) > lr * lr) continue;
                foreach (var f in alive[1 - tn.Team]) { if (f.Dead || f.Under || f.Def.Has("decoy")) continue; double q = Sq(f.X - a.X, f.Z - a.Z); if (q < fd) { fd = q; front = a; } }
            }
            if (front == null) return false;
            var ms = alive[tn.Team].Where(a => a != tn && !a.Dead && !a.Under && a.Inside == null && !a.Def.Has("decoy") && a.Lnk == null && Sq(a.X - front.X, a.Z - front.Z) < 16)
                .OrderBy(a => Sq(a.X - front.X, a.Z - front.Z)).Take((int)d.Stat("linkN")).ToList();
            if (ms.Count < d.Stat("linkMin")) return false;
            var k = new Link { M = ms, T = d.Stat("linkDur"), Total = d.Stat("linkDur"), Src = tn, Team = tn.Team };
            Links.Add(k); foreach (var u in ms) u.Lnk = k;
            tn.Attacking = .3;
            Cue("link"); return true;
        }

        void UpdateLinks(double dt)
        {
            // a link holds linkDur s (and while two of the linked stand)
            for (int i = 0; i < Links.Count; i++)
            {
                var k = Links[i]; k.T -= dt;
                int n = k.M.Count(u => !u.Dead && !u.Removed && u.Lnk == k);
                if (k.T <= 0 || n < 2) { foreach (var u in k.M) if (u.Lnk == k) u.Lnk = null; k.On = false; k.Src = null; Links.RemoveAt(i--); continue; }
                if (k.Fx > 0) k.Fx -= dt;
            }
        }

        void DruseBurst(Fighter u)
        {
            Cue("shatter"); Show("shards", u, u.Def.Stat("growR")); // the druse's crystals burst: growDmg and a hard shove to every foe within growR; he is bare again
            var d = u.Def; double R0 = d.Stat("growR"); u.gN = 0; u.Attacking = .3;
            foreach (var f in alive[1 - u.Team].ToList())
            {
                if (f.Dead || f.Under || f.Inside != null || f.Def.Has("ethereal") || f.Y > 1.5) continue;
                double dx = f.X - u.X, dz = f.Z - u.Z; if (dx * dx + dz * dz > (R0 + f.R) * (R0 + f.R)) continue;
                f.Hurt(d.Stat("growDmg") * Rand(.9, 1.1), dx != 0 ? dx : .01, dz, 4, 1.2, false, u);
            }
        }
        internal void DruseTick(Fighter u, double dt)
        {
            u.age += dt;
            if (u.gW > 0 && (u.gW -= dt) <= 0) { u.gW = 0; DruseBurst(u); }
        }

        internal double RefractHit(Fighter u, double amount, Fighter src)
        {
            // refract of the blow goes as a ray into the nearest other foe within refractR of the prism; she keeps the rest (all of it with no one to send it to)
            var d = u.Def; Fighter best = null; double bd = d.Stat("refractR") * d.Stat("refractR");
            foreach (var v in alive[1 - u.Team]) { if (v == src || v.Dead || v.Removed || v.Under || v.Inside != null || v.Def.Has("decoy")) continue; double q = Sq(v.X - u.X, v.Z - u.Z); if (q < bd) { bd = q; best = v; } }
            if (best == null) return amount; Cue("shard");
            double k = amount * d.Stat("refract"), L = Math.Sqrt(bd); if (L == 0) L = 1;
            refracting = true; try { best.Hurt(k, (best.X - u.X) / L, (best.Z - u.Z) / L, .3, 0, false, u); } finally { refracting = false; }
            return amount - k;
        }

        internal void SpireHit(Fighter u, Fighter t, double dmg)
        {
            // the lancer's thrust goes through t: each other foe in the line up to spireL m behind t takes spireK of the blow
            var d = u.Def; double ax = t.X - u.X, az = t.Z - u.Z, L = Hypot(ax, az); if (L == 0) L = 1; double ux = ax / L, uz = az / L;
            foreach (var v in alive[1 - u.Team].ToList())
            {
                if (v == t || v.Dead || v.Removed || v.Under || v.Inside != null || v.Def.Has("decoy")) continue;
                double rx = v.X - t.X, rz = v.Z - t.Z, along = rx * ux + rz * uz; if (along <= 0 || along > d.Stat("spireL") + v.R) continue;
                double side = Math.Abs(rx * uz - rz * ux); if (side > .45 + v.R) continue; Cue("shard");
                v.Hurt(dmg * d.Stat("spireK"), ux, uz, d.Stat("knock") * .6, 0, false, u);
            }
        }

        /// <summary>A gardener's healing bed: her side's fighters standing in it heal every half second.</summary>
        public sealed class Bed { public int Team; public Fighter Src; public double X, Z, R, T, Total, Heal, Tick; }
        public readonly List<Bed> Beds = new List<Bed>();

        /// <summary>A healing bed where her hurt friends stand thickest, within 9 m of her and on land; not on one of her side's beds; at most bedN of hers at once.</summary>
        bool PlantBed(Fighter gd)
        {
            var d = gd.Def; double R0 = d.Stat("bedR");
            if (Beds.Count(q => q.Src == gd) >= d.Stat("bedN")) return false;
            Fighter best = null; double bs = d.Stat("bedMin");
            foreach (var a in alive[gd.Team])
            {
                if (a.Dead || a.Under || a.Inside != null || a.Def.Has("decoy") || Sq(a.X - gd.X, a.Z - gd.Z) > 81 || !OnGround(a.X, a.Z)) continue;
                if (Beds.Any(q => q.Team == gd.Team && Sq(q.X - a.X, q.Z - a.Z) < R0 * 1.2 * R0 * 1.2)) continue;
                double sc = 0;
                foreach (var o in alive[gd.Team]) if (!o.Dead && !o.Def.Has("decoy") && !(o.Slow > 0) && !(o.VenomT > 0) && Sq(o.X - a.X, o.Z - a.Z) < R0 * R0) sc += o.MaxHp - o.Hp;
                if (sc > bs) { bs = sc; best = a; }
            }
            if (best == null) return false;
            Beds.Add(new Bed { Team = gd.Team, Src = gd, X = best.X, Z = best.Z, R = R0, T = 0, Total = d.Stat("bedDur"), Heal = d.Stat("bedHeal") });
            gd.Attacking = .5;
            Cue("bed"); return true;
        }

        void UpdateBeds(double dt)
        {
            for (int i = Beds.Count - 1; i >= 0; i--)
            {
                var q = Beds[i];
                q.T += dt;
                if (q.T >= q.Total) { Beds.RemoveAt(i); continue; }
                if ((q.Tick += dt) < .5) continue;
                q.Tick -= .5;
                foreach (var u in alive[q.Team])
                {
                    if (u.Dead || u.Under || u.Inside != null || u.Def.Has("decoy") || u.Hp >= u.MaxHp || u.Slow > 0 || u.VenomT > 0 || Sq(u.X - q.X, u.Z - q.Z) > (q.R + u.R * .5) * (q.R + u.R * .5)) continue;
                    double h0 = u.Hp; u.Hp = Math.Min(u.MaxHp, u.Hp + q.Heal * .5); if (q.Src != null) q.Src.Healed += u.Hp - h0;
                }
            }
        }

        /// <summary>The friend within turnR who lost the most (at least turnMin) since turnBack s ago gets that health back; fire, venom and poison are gone.</summary>
        bool TurnBack(Fighter ck)
        {
            var d = ck.Def; double R2 = d.Stat("turnR") * d.Stat("turnR"), bl = d.Stat("turnMin");
            int back = (int)Math.Floor(d.Stat("turnBack") / .5 + .5);
            Fighter best = null;
            foreach (var a in alive[ck.Team])
            {
                if (a == ck || a.Dead || a.Under || a.Inside != null || a.Def.Has("decoy") || a.HpH.Count == 0 || Sq(a.X - ck.X, a.Z - ck.Z) > R2) continue;
                double h0 = a.HpH[Math.Max(0, a.HpH.Count - 1 - back)], loss = Math.Min(a.MaxHp, h0) - a.Hp;
                if (loss > bl) { bl = loss; best = a; }
            }
            if (best == null) return false;
            double h = Math.Min(best.MaxHp, best.HpH[Math.Max(0, best.HpH.Count - 1 - back)]);
            ck.Healed += h - best.Hp; best.Hp = h; best.HpH.Clear(); best.HpH.Add(h); best.BurnT = 0; best.VenomT = 0; best.DoomD = 0; ck.Attacking = .5;
            Cue("tick"); return true;
        }

        /// <summary>A second hand's thrust, to be struck again by her shadow from the past.</summary>
        public sealed class PastThrust { public Fighter U; public int Team; public double X, Z, PX, PZ, W; }
        public readonly List<PastThrust> Past = new List<PastThrust>();

        void TickPast(double dt)
        {
            foreach (var e in Past.ToList())
            {
                if (!(e.W > 0)) continue;
                e.W -= dt;
                if (e.W > 0) continue;
                var d = e.U.Def; Fighter best = null; double bd = 1e9;
                foreach (var f in alive[1 - e.Team])
                {
                    if (!ThreadOk(f)) continue;
                    double w = d.Stat("pastR") + f.R, q = Sq(f.X - e.X, f.Z - e.Z);
                    if (q < w * w && q < bd) { bd = q; best = f; }
                }
                if (best != null && !best.Dodged())
                {
                    Cue("tick"); double L = Hypot(best.X - e.PX, best.Z - e.PZ); if (L == 0) L = 1;
                    best.Hurt(d.Damage * d.Stat("pastK"), (best.X - e.PX) / L, (best.Z - e.PZ) / L, d.Stat("knock") * .6, .3, false, e.U);
                }
            }
            Past.RemoveAll(e => !(e.W > 0));
        }

        /// <summary>A ticking alarm clock wound onto a foe; it rings where its carrier is.</summary>
        public sealed class Alarm { public Fighter V, By; public double X, Z, T, Total; }
        public readonly List<Alarm> Alarms = new List<Alarm>();

        void UpdateAlarms(double dt)
        {
            if (Alarms.Count == 0) return;
            bool rung = false;
            foreach (var a in Alarms.ToList())
            {
                var v = a.V;
                if (!v.Dead && !v.Removed && !v.Under && v.Inside == null) { a.X = v.X; a.Z = v.Z; }
                a.T -= dt;
                if (a.T <= 0) { RingAlarm(a); rung = true; }
            }
            if (rung) Alarms.RemoveAll(a => a.T <= 0);
        }

        /// <summary>The clock rings: every foe of its maker within alarmR of it is struck and thrown out.</summary>
        void RingAlarm(Alarm a)
        {
            Cue("bell"); if (a.V.Dead || a.V.Removed) Show("chime", a.X, .6, a.Z, a.By.Def.Stat("alarmR")); else Show("chime", a.V, a.By.Def.Stat("alarmR")); var d = a.By.Def; double R0 = d.Stat("alarmR");
            if (a.V.AlarmA == a) a.V.AlarmA = null;
            foreach (var v in alive[1 - a.By.Team].ToList())
            {
                if (v.Dead || v.Removed || v.Under || v.Inside != null || v.Def.Has("decoy")) continue;
                double dx = v.X - a.X, dz = v.Z - a.Z, q = dx * dx + dz * dz, RR = R0 + v.R;
                if (q >= RR * RR) continue;
                double L = Math.Sqrt(q), ux = L > .01 ? dx / L : 1, uz = L > .01 ? dz / L : 0;
                v.Hurt(d.Stat("alarmDmg") * Rand(.9, 1.1), ux, uz, d.Stat("alarmKnock"), .2, false, a.By);
            }
        }

        /// <summary>
        /// Every revive s a dawn-maiden wakes up to reviveN friends fallen within reviveR m (dead .5 to 10 s, costing at most reviveMax,
        /// not woken before), the dearest first: each stands up where it lay with reviveK of its health.
        /// </summary>
        void Revives(double dt)
        {
            if (!Fighters.Exists(u => u.Def.Stats.ContainsKey("revive"))) return;
            foreach (var rv in Fighters.ToList())
            {
                if (!rv.Def.Stats.ContainsKey("revive") || rv.Dead || rv.Removed || rv.SleepT > 0 || rv.FrogT > 0 || rv.IceT > 0 || rv.StoneT > 0 || rv.SilT > 0 || rv.Net > 0 || rv.Team0 != null) continue;
                rv.RvT = (rv.RvT ?? 1.5) - dt;
                if (rv.RvT <= 0) rv.RvT = ReviveOne(rv) ? rv.Def.Stat("revive") : .4;
            }
        }

        bool ReviveOne(Fighter rv)
        {
            var d = rv.Def;
            double R2 = d.Stat("reviveR") * d.Stat("reviveR");
            var cs = new List<(double score, Fighter c)>();
            foreach (var c in Fighters)
            {
                if (!c.Dead || c.Removed || c.Team != rv.Team || c.Raised || c.Revived || c.Master != null || c.Def.Has("pet") || (c.Def.Stats.ContainsKey("rise") && !c.Rose) || c.Def.Cost > d.Stat("reviveMax") ||
                    c.Def.Stats.ContainsKey("revive") || c.Def.Stats.ContainsKey("segN") || c.DeadT < .5 || c.DeadT > 10 || c.Y < -.2 || c.Y > .5 || !OnGround(c.X, c.Z)) continue;
                double dd = Sq(c.X - rv.X, c.Z - rv.Z);
                if (dd <= R2) cs.Add((c.Def.Cost - dd * .1, c));
            }
            if (cs.Count == 0) return false;
            foreach (var (_, c) in cs.OrderByDescending(e => e.score).Take((int)d.Stat("reviveN")).ToList())
            {
                var n = Add(new Placement(c.Def.Id, c.Team, c.X, c.Z));
                n.Hp = Math.Max(1, Math.Round(n.MaxHp * d.Stat("reviveK"), MidpointRounding.AwayFromZero)); n.Revived = true; n.Comes = Coming.Body; n.Face = c.Face; n.Seed = c.Seed; n.Wake = Math.Max(n.Wake, .6);
                c.Raised = true; c.Removed = true;
            }
            rv.Attacking = .8;
            Cue("chime"); Show("bless", rv); return true;
        }

        /// <summary>A skeleton's bones stand up where it fell (once): not from the sea, nor when a hammer or a stomp crushed them.</summary>
        void RiseBones(Fighter u)
        {
            u.Rose = true;
            var by = u.LastBy?.Def.Kind;
            if (u.Y < -.2 || !OnGround(u.X, u.Z) || by == "smash" || by == "stomp") return;
            var b = Add(new Placement("bones", u.Team, u.X, u.Z));
            b.Face = u.Face; b.From = u; b.Comes = Coming.Body;
            u.Removed = true; Cue("whoosh");
        }

        /// <summary>Fighters with a human build (the prototype's rigOf(type) === 'human'): only they can be raised as bones.</summary>
        internal static bool HumanRig(string id) => !NotHuman.Contains(id);
        static readonly HashSet<string> NotHuman = new HashSet<string>
        {
            "catapult", "beast", "rider", "steppe", "ballista", "mammoth", "sandworm", "hound", "basilisk", "kraken", "griffin", "beetle", "wasp", "ant", "queen",
            "cicada", "mosquito", "sprayer", "drakeling", "dragon", "stag", "slime", "slimelet", "jking", "droplet", "mimic", "studen", "pdragon",
        };

        /// <summary>Every raiseCd s a necromancer raises the nearest body (friend or foe, on foot, on land) within aura m as bones of his side, while fewer than raiseMax stand.</summary>
        void Raise(Fighter nc, double dt)
        {
            if (nc.SleepT > 0 || nc.FrogT > 0 || nc.IceT > 0 || nc.SilT > 0) return;
            nc.RaiseT = (nc.RaiseT ?? 1.5) - dt;
            if (nc.RaiseT > 0) return;
            nc.RaiseT = .3;
            if (Fighters.Count(f => f.Master == nc && f.Def.Id == "bones" && !f.Dead && !f.Removed) >= nc.Def.Stat("raiseMax")) return;
            double bd = nc.Def.Stat("aura") * nc.Def.Stat("aura");
            Fighter best = null;
            foreach (var c in Fighters)
            {
                if (!c.Dead || c.Removed || c.Raised || c.Def.Has("pet") || (c.Def.Stats.ContainsKey("rise") && !c.Rose) || !HumanRig(c.Def.Id) || c.Def.Radius > .9 ||
                    c.DeadT < .4 || c.Y < -.2 || !OnGround(c.X, c.Z)) continue;
                double dd = Sq(c.X - nc.X, c.Z - nc.Z);
                if (dd < bd) { bd = dd; best = c; }
            }
            if (best == null) return;
            best.Raised = true;
            var b = Add(new Placement("bones", nc.Team, best.X, best.Z));
            b.Master = nc; b.Face = nc.Face; b.Comes = Coming.Body;
            best.Removed = true;
            nc.Attacking = .8; Cue("whoosh");
            nc.RaiseT = nc.Def.Stat("raiseCd");
        }

        /// <summary>A foe's death within soul m of a living reaper gives a soul to the nearest one not yet full.</summary>
        internal void SoulFeed(Fighter c)
        {
            Fighter best = null; double bd = 1e9;
            foreach (var u in Fighters)
            {
                if (!u.Def.Stats.ContainsKey("soul") || u.Dead || u.Removed || u == c || u.HomeTeam == c.HomeTeam || u.Souls >= u.Def.Stat("soulN")) continue;
                double dd = Sq(u.X - c.X, u.Z - c.Z), R0 = u.Def.Stat("soul");
                if (dd <= R0 * R0 && dd < bd) { bd = dd; best = u; }
            }
            if (best != null) best.Souls++;
        }

        static readonly Dictionary<string, double> DigPrey = new Dictionary<string, double>
            { ["arrow"] = 4, ["heal"] = 4, ["aura"] = 3, ["boulder"] = 5, ["bolt"] = 5, ["shot"] = 4, ["fire"] = 3, ["axe"] = 3, ["net"] = 3, ["hive"] = 3, ["falcon"] = 3 };

        /// <summary>A miner's mark: the foe furthest back, shooters, healers and engines first; only one on land.</summary>
        internal Fighter PickDig(Fighter u)
        {
            Fighter best = null; double bs = -1e9;
            foreach (var f in alive[1 - u.Team])
            {
                if (f.Dead || !OnGround(f.X, f.Z)) continue;
                double sc = (u.Team != 0 ? f.Z : -f.Z) + (DigPrey.TryGetValue(f.Def.Kind, out var v) ? v : 0);
                if (sc > bs) { bs = sc; best = f; }
            }
            return best;
        }

        internal static double Sq(double x, double z) => x * x + z * z;

        public bool Over => !(alive[0].Count + deep[0] > 0 && alive[1].Count + deep[1] > 0 && Armed(0) && Armed(1));

        /// <summary>No battle goes on for longer, seconds.</summary>
        public const double Longest = 150;
        /// <summary>One side is down, or cannot hurt anyone any more, or the time is up.</summary>
        public bool Finished => Time > .1 && (Over || Time > Longest);
        /// <summary>Those of a side who still stand (one underground too, a mirage never), and what they are worth: their price by the health left to them.</summary>
        public (int n, double worth) Standing(int team)
        {
            int n = 0; double w = 0; foreach (var u in Fighters) if (u.Team == team && !u.Dead && !u.Removed && !u.Def.Has("decoy")) { n++; w += u.Def.Cost * (u.Boost > 0 ? u.Boost : 1) * u.Hp / u.MaxHp; }
            return (n, w);
        }
        /// <summary>Whose battle it is once Finished: 0 blue, 1 red, -1 nobody's. When the time is up, whoever has clearly more left.</summary>
        public int Verdict()
        {
            int n0 = alive[0].Count + deep[0], n1 = alive[1].Count + deep[1]; if (n0 == 0 && n1 == 0) return -1; if (n1 == 0) return 0; if (n0 == 0) return 1;
            bool a0 = Armed(0), a1 = Armed(1); if (a0 != a1) return a0 ? 0 : 1; double w0 = Standing(0).worth, w1 = Standing(1).worth; return w0 > w1 * 1.05 ? 0 : w1 > w0 * 1.05 ? 1 : -1;
        }
        /// <summary>The battle is decided: whoever was charmed is himself again, and cheers with his own side.</summary>
        public void Decide() { foreach (var u in Fighters.ToList()) if (u.Team0 != null) Uncharm(u); }
        /// <summary>After the battle: what flies lands, the fallen come to rest, but nobody walks, strikes or is hurt any more.</summary>
        public bool Peace;
        /// <summary>Where someone fell last: the end of the battle is watched from there.</summary>
        public (double x, double z)? LastFall { get; internal set; }
        /// <summary>For how long the picture holds its breath after a heavy blow, seconds; whoever shows the battle takes it and puts it back to nought. The rules never read it.</summary>
        public double Halt; internal void HoldBreath(int hits, int least, double seconds) { if (hits >= least && seconds > Halt) Halt = seconds; }

        /// <summary>A whole battle without drawing (the prototype's simulate(setup, maxT)).</summary>
        public static BattleResult Simulate(GameData data, IEnumerable<Placement> setup, uint seed, double maxT = 150, Field field = null, Action<Battle> prep = null)
        {
            var prev = Map; var prevClock = FieldClock; var prevHoles = ThinHoles; var prevOpen = DrawOpen; Map = field ?? Field.Island; // the island unless a field is named; the field in use before comes back after
            try
            {
                var b = new Battle(data, seed);
                foreach (var p in setup) b.Add(p);
                prep?.Invoke(b); // e.g. the rush's gifts, once everyone stands
                b.Tick();
                double t = 0;
                while (t < maxT)
                {
                    b.Tick(); t += Step;
                    if (b.Over) break;
                }
                int n0 = b.alive[0].Count + b.deep[0], n1 = b.alive[1].Count + b.deep[1];
                bool a0 = b.Armed(0), a1 = b.Armed(1);
                int w = n1 == 0 && n0 > 0 ? 0 : n0 == 0 && n1 > 0 ? 1 : a0 && !a1 ? 0 : a1 && !a0 ? 1 : -1;
                return new BattleResult { Winner = w, Time = Math.Round(t, 1), BlueLeft = n0, RedLeft = n1 };
            }
            finally { Map = prev; FieldClock = prevClock; ThinHoles = prevHoles; DrawOpen = prevOpen; }
        }

        /// <summary>Fighters push each other apart, the heavier one moving less (the prototype's separate()).</summary>
        void Separate()
        {
            var list = Fighters;
            for (int i = 0; i < list.Count; i++)
            {
                var a = list[i];
                if (a.Dead || a.Removed || a.Y > .3 || a.Y < -.1) continue;
                for (int j = i + 1; j < list.Count; j++)
                {
                    var b = list[j];
                    if (b.Dead || b.Removed || b.Y > .3 || b.Y < -.1) continue;
                    double dx = b.X - a.X, dz = b.Z - a.Z, rr = a.R + b.R;
                    if (Math.Abs(dx) >= rr || Math.Abs(dz) >= rr) continue;
                    double d2 = dx * dx + dz * dz;
                    if (d2 >= rr * rr || d2 < 1e-8) continue;
                    double d = Math.Sqrt(d2), o = (rr - d) / d, wa = b.Mass / (a.Mass + b.Mass), wb = 1 - wa;
                    MoveIfGround(a, -dx * o * wa, -dz * o * wa);
                    MoveIfGround(b, dx * o * wb, dz * o * wb);
                }
            }
            if (Blockers.Count > 0)
                foreach (var u in list)
                {
                    // ice walls (and ruins) are solid: ease fighters out of them
                    if (u.Dead || u.Removed || u.Y > .3 || u.Y < -.1 || u.Def.Has("fly")) continue;
                    foreach (var (bx, bz) in Blockers)
                    {
                        double dx = u.X - bx, dz = u.Z - bz, rr = u.R + .7, d2 = dx * dx + dz * dz;
                        if (d2 < rr * rr && d2 > 1e-8) { double d = Math.Sqrt(d2), o = Math.Min(rr - d, .2) / d; MoveIfGround(u, dx * o, dz * o); }
                    }
                }
        }

        /// <summary>Solid circles (x, z) of radius .7: ice walls for now.</summary>
        public readonly List<(double x, double z)> Blockers = new List<(double x, double z)>();

        /// <summary>An ice mason's ring of blocks round a knot of foes, for T s.</summary>
        public sealed class Wall { public List<(double x, double z)> B; public double CX, CZ, T, Total; public Fighter By; public int Team; }
        public readonly List<Wall> Walls = new List<Wall>();

        /// <summary>A disc of thin ice an ice fisher cracked under a foe; it gives way under foes who weigh thinHold together.</summary>
        public sealed class Floe { public double X, Z, R, T, Total, Load; public Fighter By; public int Team; public bool Broke; }
        public readonly List<Floe> Floes = new List<Floe>();

        void TickWalls(double dt)
        {
            for (int i = Walls.Count - 1; i >= 0; i--)
            {
                var w = Walls[i];
                w.T -= dt;
                foreach (var v in alive[1 - w.Team].ToList())
                {
                    // the cold of it: a foe against the wall is frosted once every wallFr s
                    if (v.Dead || v.Under || v.Def.Has("fly") || v.wallFz > Time || !w.B.Any(p => Sq(v.X - p.x, v.Z - p.z) < (v.R + .95) * (v.R + .95))) continue;
                    v.wallFz = Time + w.By.Def.Stat("wallFr"); v.Frost(w.By);
                }
                if (w.T <= 0) { foreach (var p in w.B) Blockers.Remove(p); Walls.RemoveAt(i); }
            }
        }

        internal static bool OnIce(Fighter v) => !v.Dead && !v.Removed && !v.Under && !v.Def.Has("fly") && !v.Def.Has("ethereal") && !v.Def.Has("decoy") && !v.Def.Stats.ContainsKey("segN") && !(v.PlgT > 0) && !(v.IceT > 0) && !(v.StoneT > 0) && !(v.GumT > 0) && v.ClingTo == null && v.RideH == null && v.Y < .3 && v.Y > -.1;

        static bool OnGeyser((double x, double z, double r, double ph) g, Fighter u) =>
            !u.Dead && !u.Removed && !u.Under && u.Inside == null && !u.Def.Has("fly") && u.Y < .6 && Sq(u.X - g.x, u.Z - g.z) < g.r * g.r;

        /// <summary>Each geyser blows in its turn: whoever stands in it on the ground is hurt, thrown up and a little out.</summary>
        void TickGeysers(double dt)
        {
            double t = Time, t0 = t - dt;
            foreach (var g in Map.Geysers)
            {
                if (Math.Floor((t - g.ph) / Field.GeyserT) == Math.Floor((t0 - g.ph) / Field.GeyserT) || t < Field.GeyserT0) continue; Cue("steam");
                foreach (var u in Fighters.ToList()) if (OnGeyser(g, u)) { double dx = u.X - g.x, dz = u.Z - g.z; u.Hurt(Field.GeyserDmg, dx != 0 ? dx : .01, dz, Field.GeyserKnock, Field.GeyserLift, false, null); }
            }
        }

        /// <summary>The gust drives every fighter on foot sideways, a light one much further than a heavy one.</summary>
        void TickWind(double dt)
        {
            var (dir, s) = Field.WindAt(Time);
            if (Time >= Field.WindT0 && Math.Floor((Time - Field.WindT0) / Field.WindT) != Math.Floor((Time - dt - Field.WindT0) / Field.WindT)) Cue("gust");
            if (s == 0) return;
            foreach (var u in Fighters)
                if (!u.Dead && !u.Removed && !u.Under && u.Inside == null && u.TortBy == null && u.Arc == null && u.ClingTo == null && !u.Def.Has("fly") && !(u.StoneT > 0))
                    u.KX += dir * Field.WindA * s * dt / u.Mass * (u.Rooted ? .15 : 1);
        }

        /// <summary>The lava burns whoever wades it on foot (not a flyer, not one of the dragonkin), in half-second ticks; it melts ice.</summary>
        void TickLava(double dt)
        {
            foreach (var u in Fighters.ToList())
            {
                if (u.Dead || u.Removed || u.Under || u.Inside != null || u.Def.Has("fly") || u.Y > .6 || u.Def.Race == "drake" || u.Arc != null || u.ClingTo != null || !Map.InLava(u.X, u.Z)) continue;
                if (u.IceT > 0) u.IceT = 0;
                if (u.LavaK == 0) Cue("sizzle");
                u.LavaK += dt;
                if (u.LavaK >= .5) { u.LavaK -= .5; u.Hurt(Field.LavaD * .5 * (u.Def.Has("wood") ? 2 : u.Def.Stat("melt", 1)), .01, 0, 0, 0, false, null); }
            }
        }

        /// <summary>
        /// The living spring heals, a half-second at a time, the side with more fighters standing in its water.
        /// Like the prototype (v367) it counts the half-second in SprK, the same field a clockwork fighter's spring sets as its
        /// cooldown rate: so while a fighter of the side holding the spring stands in it, his blows come slower (rate SprK, 0..0.5).
        /// Kept for parity; to be fixed in both together.
        /// </summary>
        void TickSpring(double dt)
        {
            var n = new int[2]; var inW = new List<Fighter>();
            foreach (var u in Fighters)
            {
                if (!u.Dead && !u.Removed && !u.Under && u.Inside == null && !u.Def.Has("fly") && !(u.Y > .6) && u.Arc == null && u.ClingTo == null && Map.InSpring(u.X, u.Z)) { n[u.Team]++; inW.Add(u); }
                else u.SprK = 0;
            }
            int own = n[0] > n[1] ? 0 : n[1] > n[0] ? 1 : -1;
            if (own < 0) return;
            foreach (var u in inW)
            {
                if (u.Team != own) { u.SprK = 0; continue; }
                u.SprK += dt;
                if (u.SprK < .5) continue;
                u.SprK -= .5;
                if (u.Hp < u.MaxHp && !(u.BurnT > 0) && !(u.VenomT > 0)) u.Hp = Math.Min(u.MaxHp, u.Hp + Field.SpringH * .5);
            }
        }

        /// <summary>Whoever steps on a mushroom flies PadD m on, toward his foe, else toward the foe's side.</summary>
        void TickPads(double dt)
        {
            foreach (var u in Fighters) if (u.PadC > 0) u.PadC -= dt;
            foreach (var p in Map.Pads)
                foreach (var u in Fighters)
                {
                    if (Sq(u.X - p.X, u.Z - p.Z) > p.R * p.R) continue;
                    if (u.Dead || u.Removed || u.Under || u.Inside != null || u.Def.Has("fly") || u.Def.Has("decoy") || u.Def.Stats.ContainsKey("segN") || u.Arc != null || u.ClingTo != null || u.RideH != null || u.Rooted || u.Hidden || u.Y > .3 || u.PadC > 0) continue;
                    var tg = u.Target != null && !u.Target.Dead && !u.Target.Removed ? u.Target : null;
                    double dir = tg != null && Math.Abs(tg.Z - u.Z) > .5 ? Math.Sign(tg.Z - u.Z) : u.Team == 0 ? -1 : 1, L = Field.PadD;
                    u.Arc = new HeaveArc { X0 = u.X, Z0 = u.Z, Y0 = u.Y, X1 = u.X, Z1 = u.Z + dir * L, T = .55 + L * .045, H = 2 + L * .18, Pad = true };
                    u.VY = 0; u.KX = u.KZ = 0; u.Target = null; u.PadC = Field.PadCd; Cue("bounce");
                }
        }

        /// <summary>A star aimed and not fallen yet.</summary>
        internal sealed class Star { public double X, Z, Th; }
        internal readonly List<Star> stars = new List<Star>();
        static bool StarHits(Fighter v) => !v.Dead && !v.Removed && !v.Under && v.Inside == null && !v.Def.Has("decoy");

        /// <summary>
        /// Every StarEvery s a star is aimed at the fighter with the most fighters, friend or foe, within StarR m (a tie goes to blue
        /// and red by turns); StarWarn s later it strikes everyone there.
        /// </summary>
        void TickStars(double dt)
        {
            double t = Time, t0 = t - dt;
            double k1 = Math.Floor((t - Field.StarT0) / Field.StarEvery), k0 = Math.Floor((t0 - Field.StarT0) / Field.StarEvery);
            if (t >= Field.StarT0 && k1 != k0)
            {
                Fighter best = null; double bs = -1, R2 = Field.StarR * Field.StarR;
                foreach (var u in Fighters)
                {
                    if (!StarHits(u)) continue;
                    int n = 0; foreach (var v in Fighters) if (StarHits(v) && Sq(v.X - u.X, v.Z - u.Z) < R2) n++;
                    double sc = n * 2 + (u.Team == ((long)k1 & 1) ? 1 : 0); if (sc > bs) { bs = sc; best = u; }
                }
                if (best != null) stars.Add(new Star { X = best.X, Z = best.Z, Th = t + Field.StarWarn });
            }
            foreach (var s in stars) if (s.Th - t <= .38 && s.Th - t0 > .38) Cue("star"); // it whistles down, then strikes
            while (stars.Count > 0 && stars[0].Th <= t)
            {
                var s = stars[0]; stars.RemoveAt(0);
                foreach (var v in Fighters.ToList())
                {
                    if (!StarHits(v)) continue;
                    double dx = v.X - s.X, dz = v.Z - s.Z; if (dx * dx + dz * dz > (Field.StarR + v.R) * (Field.StarR + v.R)) continue;
                    v.Hurt(Field.StarDmg, dx != 0 ? dx : .01, dz, Field.StarKnock, Field.StarLift, false, null);
                }
            }
        }
        /// <summary>Stars aimed and not fallen yet: where, and when they strike (for drawing the warning).</summary>
        public IEnumerable<(double x, double z, double t)> StarsFalling => stars.Select(s => (s.X, s.Z, s.Th));

        static bool Footloose(Fighter u) => !u.Dead && !u.Removed && !u.Under && u.Inside == null && !u.Def.Has("decoy") && !u.Def.Stats.ContainsKey("segN") && u.Arc == null && u.ClingTo == null && u.RideH == null && !u.Hidden && !(u.Y > .3);

        /// <summary>A whirlwind throws a light fighter it touches TwL m outward and round; a heavy one (or one rooted) is shoved.</summary>
        void TickTwisters(double dt)
        {
            foreach (var u in Fighters) if (u.TwC > 0) u.TwC -= dt;
            for (int k = 0; k < 2; k++)
            {
                var (px, pz) = Field.TwPos(k, Time);
                foreach (var u in Fighters.ToList())
                {
                    double dx = u.X - px, dz = u.Z - pz, d = Hypot(dx, dz); if (d > Field.TwR + u.R || !Footloose(u) || u.TwC > 0) continue;
                    double ox = d > .01 ? dx / d : (k != 0 ? -1 : 1), oz = d > .01 ? dz / d : 0, a = .9, cx = ox * Math.Cos(a) - oz * Math.Sin(a), cz = ox * Math.Sin(a) + oz * Math.Cos(a);
                    u.TwC = Field.TwCd;
                    if ((u.Def.Mass != 0 ? u.Def.Mass : 1) >= Field.TwHeavy || u.Rooted) { u.Hurt(Field.TwDmg * .5, cx, cz, 3, .2, false, null); continue; }
                    u.Arc = new HeaveArc { X0 = u.X, Z0 = u.Z, Y0 = u.Y, X1 = u.X + cx * Field.TwL, Z1 = u.Z + cz * Field.TwL, T = .95, H = 3.4, Tw = true };
                    u.VY = 0; u.KX = u.KZ = 0; u.Target = null; Cue("whoosh");
                }
            }
        }

        sealed class Keg { public double X, Z, T; public bool Gone; }
        sealed class Pit { public double X, Z; public bool Open; }
        sealed class Crystal { public double X, Z; public Fighter By; }
        Keg[] kegs = new Keg[0]; Pit[] pits = new Pit[0]; Crystal[] crys = new Crystal[0];
        /// <summary>For drawing: the keg stacks (gone once blown, lit while T &gt;= 0), the pits (open once stepped on), the crystals (taken).</summary>
        public IEnumerable<(double x, double z, bool lit, bool gone)> KegStacks => kegs.Select(k => (k.X, k.Z, k.T >= 0, k.Gone));
        public IEnumerable<(double x, double z, bool open)> PitCovers => pits.Select(p => (p.X, p.Z, p.Open));
        public IEnumerable<(double x, double z, Fighter by)> Crystals => crys.Select(c => (c.X, c.Z, c.By));

        /// <summary>Light the stacks someone on foot walks up to; blow those whose fuse is out.</summary>
        void TickKegs(double dt)
        {
            foreach (var k in kegs)
            {
                if (k.Gone) continue;
                if (k.T < 0) { foreach (var u in Fighters) if (Footloose(u) && !u.Def.Has("fly") && Sq(u.X - k.X, u.Z - k.Z) < (Field.KegTouch + u.R) * (Field.KegTouch + u.R)) { Cue("fuse"); k.T = Field.KegFuse; break; } }
                else if ((k.T -= dt) <= 0) KegBlast(k);
            }
        }

        /// <summary>A stack blows: everyone on the ground near it loses a share of his full health and is thrown; the next stacks catch.</summary>
        void KegBlast(Keg k)
        {
            Cue("boom"); k.Gone = true;
            foreach (var v in Fighters.ToList())
            {
                if (v.Dead || v.Removed || v.Under || v.Inside != null || v.Def.Has("fly") || v.Hidden) continue;
                double dx = v.X - k.X, dz = v.Z - k.Z, dd = Hypot(dx, dz), R = Field.KegR + v.R; if (dd > R) continue;
                double f = 1 - dd / R * .6;
                v.Hurt(Field.KegPct * v.MaxHp * f, dd > .01 ? dx : .01, dd > .01 ? dz : 0, Field.KegKnock * f, Field.KegLift * f, false, null);
            }
            foreach (var q in kegs) if (!q.Gone && q != k && (q.T < 0 || q.T > Field.KegChainF) && Sq(q.X - k.X, q.Z - k.Z) < Field.KegChain * Field.KegChain) q.T = Field.KegChainF;
        }

        /// <summary>Whoever on foot steps on a cover goes through and is out; one PitBig m across or more stumbles. Either way the pit is spent.</summary>
        void TickPits()
        {
            foreach (var p in pits)
            {
                if (p.Open) continue;
                foreach (var u in Fighters.ToList())
                {
                    if (!Footloose(u) || u.Def.Has("fly") || Sq(u.X - p.X, u.Z - p.Z) > Field.PitR * Field.PitR) continue;
                    p.Open = true; Cue("pit"); if (2 * u.R < Field.PitBig) SayOf(u, " в яме!", "В яму!", 1 - u.Team, 3, 1);
                    if (2 * u.R >= Field.PitBig) { u.Hurt(Field.PitBigK * u.MaxHp, .01, 0, 0, 0, false, null); u.Wake = Math.Max(u.Wake, Field.PitStun); u.Retarget = 0; }
                    else { u.X = p.X; u.Z = p.Z; u.KX = u.KZ = 0; u.Hurt(u.Hp + 1e4, .01, 0, 0, 0, false, null); if (u.Dead) u.InPit = true; else u.Wake = Math.Max(u.Wake, Field.PitStun); }
                    break;
                }
            }
        }

        /// <summary>The first to reach a crystal (the nearer of two) takes it: more health, healed in full, CrysK times the blow; one each.</summary>
        void TickCrys()
        {
            foreach (var c in crys)
            {
                if (c.By != null) continue;
                Fighter best = null; double bd = 1e9;
                foreach (var u in Fighters)
                {
                    if (u.Dead || u.Removed || u.Under || u.Inside != null || u.Def.Has("decoy") || u.Def.Stats.ContainsKey("segN") || u.ClingTo != null || u.RideH != null || u.Hidden || u.CrysK != 0) continue;
                    double q = Sq(u.X - c.X, u.Z - c.Z), R = Field.CrysR + u.R; if (q < R * R && q < bd) { bd = q; best = u; }
                }
                if (best == null) continue;
                Cue("crys"); SayOf(best, ": сила камня!", "Сила камня!", best.Team, 2, 1); c.By = best; best.CrysK = Field.CrysK; best.MaxHp *= 1 + Field.CrysHp; best.Hp = Math.Max(best.Hp, Math.Min(best.MaxHp, best.Hp + Field.CrysHeal * best.MaxHp));
            }
        }

        sealed class Tower { public double X, Z, Cd, At = -9; public int Team; public Fighter Last; }
        Tower[] towers = new Tower[0];
        /// <summary>For drawing: each tower, its side, whom it last shot at and when.</summary>
        public IEnumerable<(double x, double z, int team, Fighter last, double at)> FieldTowers => towers.Select(t => (t.X, t.Z, t.Team, t.Last, t.At));

        /// <summary>Each tower shoots the nearest foe of its side within WtR m: WtDmg as a shot, a small push, every WtCd s.</summary>
        void TickTowers(double dt)
        {
            foreach (var t in towers)
            {
                t.Cd -= dt; if (t.Cd > 0) continue;
                Fighter best = null; double bd = 1e9;
                foreach (var u in alive[1 - t.Team])
                {
                    if (u.Dead || u.Removed || u.Under || u.Inside != null || u.Hidden || u.Def.Has("decoy")) continue;
                    double q = Sq(u.X - t.X, u.Z - t.Z), R = Field.WtR + u.R; if (q < R * R && q < bd) { bd = q; best = u; }
                }
                if (best == null) { t.Cd = .1; continue; }
                double L = Math.Sqrt(bd); if (L == 0) L = 1;
                Cue("bolt"); t.Cd = Field.WtCd; t.Last = best; t.At = Time;
                best.Hurt(Field.WtDmg, (best.X - t.X) / L, (best.Z - t.Z) / L, .6, 0, true, null);
            }
        }

        double blzK;
        /// <summary>Twice a second: a fighter with no friend beside him chills, and every BlzT s alone takes a frost; a friend warms him at once.</summary>
        void TickBlizzard(double dt)
        {
            blzK += dt; if (blzK < .5) return; blzK -= .5;
            foreach (var u in Fighters.ToList())
            {
                if (u.Dead || u.Removed || u.Under || u.Inside != null || Fighter.NoFrost(u) || u.IceT > 0 || u.StoneT > 0) { u.BlzC = 0; u.Cold = false; continue; }
                bool warm = false;
                foreach (var o in alive[u.Team])
                {
                    if (o == u || o.Dead || o.Removed || o.Under || o.Inside != null || o.Def.Has("decoy")) continue;
                    double R = u.R + o.R + Field.BlzGap; if (Sq(o.X - u.X, o.Z - u.Z) < R * R) { warm = true; break; }
                }
                if (warm) { u.BlzC = 0; u.Cold = false; continue; }
                u.Cold = true; u.BlzC += .5;
                if (u.BlzC >= Field.BlzT - 1e-6) { u.BlzC = 0; u.Frost(Field.BlizzardFrost); }
            }
        }

        double ltK = Field.LtFirst; int ltSide = -1; Fighter ltNext;
        Fighter LtPick(int team)
        {
            Fighter b0 = null;
            foreach (var u in alive[team])
            {
                if (u.Dead || u.Removed || u.Under || u.Inside != null || u.Hidden || u.Def.Has("decoy")) continue;
                if (b0 == null || u.MaxHp > b0.MaxHp || (u.MaxHp == b0.MaxHp && u.Hp > b0.Hp)) b0 = u;
            }
            return b0;
        }
        /// <summary>The fighter the next lightning will strike (chosen LtWarn s before), for drawing the crackle.</summary>
        public Fighter LightningNext => ltNext;
        /// <summary>Whom the lightning last struck, and when (for drawing the bolt).</summary>
        public (Fighter who, double at) LightningLast { get; private set; } = (null, -9);

        /// <summary>Lightning picks the biggest of one side, the sides in turn (first the side with the biggest of all): LtK of his whole health, a stun.</summary>
        void TickStorm(double dt)
        {
            ltK -= dt;
            if (ltK <= Field.LtWarn && ltNext == null)
            {
                if (ltSide < 0) { var a = LtPick(0); var c = LtPick(1); ltSide = a != null && (c == null || a.MaxHp > c.MaxHp || (a.MaxHp == c.MaxHp && a.Hp > c.Hp)) ? 0 : 1; }
                ltNext = LtPick(ltSide) ?? LtPick(1 - ltSide);
            }
            if (ltK > 0) return;
            var n = ltNext;
            var u = n != null && !n.Dead && !n.Removed && !n.Under && n.Inside == null && !n.Hidden && !n.Def.Has("decoy") ? n : (LtPick(ltSide < 0 ? 1 : ltSide) ?? LtPick(ltSide < 0 ? 0 : 1 - ltSide));
            ltK = Field.LtCd; ltNext = null; if (ltSide >= 0) ltSide = 1 - ltSide;
            if (u == null) return; Cue("zap"); Cue("thunder"); LightningLast = (u, Time);
            ltHurt = true; try { u.Hurt(u.MaxHp * Field.LtK, .01, 0, 0, 0, false, null); } finally { ltHurt = false; }
            if (!u.Dead) u.Wake = Math.Max(u.Wake, Field.LtStun);
        }

        double ppK;
        /// <summary>Four times a second: who has stood PpT s in the poppies falls asleep for PpS s, then cannot again for PpW s.</summary>
        /// <summary>The fallen of human build rise GvT s later as bones of the side that struck them down, where they lay.</summary>
        void TickGrave()
        {
            var up = new List<Fighter>();
            foreach (var c in Fighters)
            {
                if (!c.Dead || c.Removed || c.GvDone || c.DeadT < Field.GvT) continue;
                if (GraveOk(c)) up.Add(c); else c.GvDone = true;
            }
            foreach (var c in up)
            {
                Cue("whoosh"); int t = c.LastBy.Team; c.GvDone = true; c.Raised = true;
                var bn = Add(new Placement("bones", t, c.X, c.Z)); bn.Face = t != 0 ? 0 : Math.PI; bn.Comes = Coming.Grave;
                c.Remove();
            }
        }
        /// <summary>Will this fallen one rise as bones in a moment (for drawing the glow)?</summary>
        public static bool Stirs(Fighter c) => Map.Grave && c.DeadT > .2 && GraveOk(c);
        static bool GraveOk(Fighter c) =>
            c.Dead && !c.Removed && !c.Raised && !c.Copied && !c.GvDone && c.LastBy != null && !c.Def.Has("pet") && !c.Def.Texts.ContainsKey("pilot") && !c.Def.Has("decoy") && !c.Def.Stats.ContainsKey("segN") && c.Master == null
            && !(c.Def.Stats.ContainsKey("rise") && !c.Rose) && c.Def.Race != "undead" && HumanRig(c.Def.Id) && c.Def.Radius <= .9 && c.Y > -.2 && OnGround(c.X, c.Z);

        // the sleeping dragon of «Спящий дракон»
        bool drAwake; double drCd, drWind = -1, drIdle, drFx = 1, drFz;
        /// <summary>The dragon: awake, which way it looks, and whether it is winding up to breathe (for drawing).</summary>
        public (bool awake, double fx, double fz, bool winding) Dragon => (drAwake, drFx, drFz, drWind >= 0);
        static bool DrFoe(Fighter u) => !u.Dead && !u.Removed && !u.Under && u.Inside == null && !u.Def.Has("decoy") && u.Def.Race != "drake";
        void TickDragon(double dt)
        {
            Fighter best = null; double bd = 1e9;
            foreach (var side in alive) foreach (var u in side)
                {
                    if (!DrFoe(u) || u.Hidden) continue;
                    double q = Hypot(u.X, u.Z) - u.R; if (q < Field.DrR && q < bd) { bd = q; best = u; }
                }
            if (!drAwake) { if (best == null) return; Cue("roar"); Say("Дракон проснулся!", 2, 2); drAwake = true; drCd = Field.DrUp; drIdle = 0; drWind = -1; DrAim(best); return; }
            if (drWind >= 0) { drWind -= dt; if (drWind <= 1e-9) { drWind = -1; DrBreath(); } return; }
            drCd -= dt;
            if (best == null) { if ((drIdle += dt) >= Field.DrSleep) drAwake = false; return; }
            drIdle = 0; if (drCd > 0) return;
            DrAim(best); drWind = Field.DrWind; drCd = Field.DrCd;
        }
        void DrAim(Fighter u) { double L = Hypot(u.X, u.Z); if (L == 0) L = 1; drFx = u.X / L; drFz = u.Z / L; }
        /// <summary>When the dragon last breathed (for drawing the fire).</summary>
        public double DragonFireAt { get; private set; } = -9;
        void DrBreath()
        {
            Cue("breath"); DragonFireAt = Time;
            foreach (var side in alive) foreach (var u in side.ToList())
                {
                    if (!DrFoe(u)) continue;
                    double dd = Hypot(u.X, u.Z); if (dd == 0) dd = .01;
                    if (dd - u.R > Field.DrR || (dd > 2.4 && (u.X * drFx + u.Z * drFz) / dd < Field.DrCone)) continue;
                    if (u.Hidden) u.Hidden = false;
                    u.Hurt(Field.DrDmg, u.X / dd, u.Z / dd, 1, 0, false, null);
                }
        }

        // the quakes of «Дрожь земли»
        double qkNext = Field.QkOff + Field.QkWarn;
        /// <summary>When the last quake struck (for drawing the dust).</summary>
        public double QuakeAt { get; private set; } = -9;
        bool qkRumbled;
        void TickQuake()
        {
            if (Time >= qkNext - Field.QkWarn && !qkRumbled) { qkRumbled = true; Cue("rumble"); Say("Земля дрожит!", 2, 1); }
            if (Time < qkNext) return;
            qkRumbled = false; Cue("quake"); qkNext += Field.QkCd; QuakeAt = Time;
            foreach (var side in alive) foreach (var u in side)
                {
                    if (u.Dead || u.Removed || u.Under || u.Inside != null || u.Def.Has("fly") || u.Y >= .3 || u.Def.Mass >= Field.QkMass || u.Def.Has("decoy") || u.IceT > 0 || u.StoneT > 0) continue;
                    u.QkT = Field.QkT; u.MoveX = u.MoveZ = 0; u.QkSd = Math.Sin(u.X * 12.9 + u.Z * 78.2) > 0 ? 1 : -1;
                }
        }

        // the boulders of «Камнепад»
        sealed class Boulder { public double X, Z; public readonly HashSet<Fighter> Hit = new HashSet<Fighter>(); }
        readonly List<Boulder> boulders = new List<Boulder>();
        double rkNext = Field.RkOff; int rkK;
        /// <summary>Boulders rolling now (for drawing).</summary>
        public IEnumerable<(double x, double z)> Boulders => boulders.Select(o => (o.X, o.Z));
        /// <summary>How far the next boulders have come down their chutes, 0 to 1, and is the one of this lane among them (for drawing)?</summary>
        public double BoulderComing(double lane) => Time < rkNext - Field.RkWarn || (rkK % 2 != 0) == (lane == 0) ? 0 : Math.Min(1, (Time - rkNext + Field.RkWarn) / Field.RkWarn);
        void TickRocks(double dt)
        {
            if (Time >= rkNext - Field.RkWarn && Time - dt < rkNext - Field.RkWarn) { Cue("roll"); if (rkK < 2) Say("Камни катятся!", 2, 1); }
            if (Time >= rkNext) { foreach (var z in rkK % 2 != 0 ? new[] { -Field.RkL, Field.RkL } : new[] { 0.0 }) boulders.Add(new Boulder { X = Field.RkX0, Z = z }); rkK++; rkNext += Field.RkCd; }
            for (int i = boulders.Count - 1; i >= 0; i--)
            {
                var o = boulders[i]; o.X += Field.RkV * dt;
                if (o.X > Field.RkX1) { boulders.RemoveAt(i); continue; }
                foreach (var side in alive) foreach (var u in side.ToList())
                    {
                        if (o.Hit.Contains(u) || u.Dead || u.Removed || u.Under || u.Inside != null || u.Def.Has("fly") || u.Y >= 1.2) continue;
                        double dx = u.X - o.X, dz = u.Z - o.Z, Rr = Field.RkR + u.R; if (dx * dx + dz * dz > Rr * Rr) continue;
                        Cue("thud"); o.Hit.Add(u); if (u.Hidden) u.Hidden = false;
                        u.Hurt(Field.RkDmg, .6, .8 * (dz >= 0 ? 1 : -1), Field.RkKnock, Field.RkLift, false, null);
                    }
            }
        }

        /// <summary>The drawbridge goes down and up on the battle's clock; as it rises whoever is on a leaf slides back to that leaf's bank.</summary>
        void TickDraw()
        {
            bool open = Field.DbLift(Time) == 0; double a = Time - Field.DbUp0, m = a - Math.Floor(a / Field.DbP) * Field.DbP, bell = Field.DbMove + Field.DbDown - Field.DbWarn;
            if (a >= 0 && (m < Step || (DrawOpen && !open))) Cue("winch"); // it starts down, or up
            if (a >= 0 && m >= bell && m - Step < bell) { Cue("dbell"); if (a < Field.DbP) Say("Мост поднимается!", 2, 1); } // the bell before it rises
            if (DrawOpen && !open)
                foreach (var u in Fighters)
                {
                    if (u.Dead || u.Removed || u.Under || u.Inside != null || u.Def.Has("fly") || u.Def.Has("decoy") || u.Def.Stats.ContainsKey("segN") || u.Arc != null || u.ClingTo != null || u.RideH != null || u.Y > .6
                        || !(u.X > -2.6 && u.X < 2.6 && Math.Abs(u.Z) < Field.DbGap + .05)) continue;
                    double sd = u.Z > .01 ? 1 : u.Z < -.01 ? -1 : (u.Team != 0 ? -1 : 1), z1 = sd * (Field.DbGap + 1.2);
                    u.Arc = new HeaveArc { X0 = u.X, Z0 = u.Z, Y0 = u.Y, X1 = Math.Max(-1.8, Math.Min(1.8, u.X)), Z1 = z1, T = .4 + Math.Abs(z1 - u.Z) * .06, H = .9, Pad = true };
                    u.VY = 0; u.KX = u.KZ = 0; u.Target = null;
                }
            DrawOpen = open;
        }

        // the floes of «Хрупкий лёд»
        readonly double[] thW = new double[Field.ThNX * Field.ThNZ];
        /// <summary>How worn each floe is: 0 whole, 1 cracked, 2 broken (for drawing).</summary>
        public int ThinState(int i) => ThinHoles != null && ThinHoles.Contains(i) ? 2 : thW[i] >= Field.ThHp * Field.ThCrack ? 1 : 0;
        readonly HashSet<int> thCracked = new HashSet<int>();
        void TickThin(double dt)
        {
            foreach (var side in alive) foreach (var u in side)
                {
                    if (u.Dead || u.Removed || u.Under || u.Inside != null || u.Def.Has("fly") || u.Def.Has("decoy") || u.Arc != null || u.ClingTo != null || u.RideH != null || !(u.Y > -.05 && u.Y < .3)) continue;
                    int i = Field.ThTile(u.X, u.Z); if (i >= 0 && !ThinHoles.Contains(i)) thW[i] += (u.Mass != 0 ? u.Mass : 1) * dt;
                }
            foreach (int i in Field.ThTiles) {
                if (ThinHoles.Contains(i)) continue;
                if (thW[i] >= Field.ThHp) { ThinHoles.Add(i); Cue("icebrk"); } else if (thW[i] >= Field.ThHp * Field.ThCrack && thCracked.Add(i)) { Cue("icecrk"); if (!iceSaid) { iceSaid = true; Say("Лёд трещит!", 2, 1); } }
            }
        }

        // the altar of «Алтарь силы»
        double alP; int alOwn = -1;
        /// <summary>The altar's mark (+1 blue's .. -1 red's) and its owner (-1 none).</summary>
        public (double p, int own) AltarState => (alP, alOwn);
        void TickAltar(double dt)
        {
            int n0 = 0, n1 = 0;
            foreach (var side in alive) foreach (var u in side)
                    if (!u.Dead && !u.Removed && !u.Under && u.Inside == null && !u.Def.Has("decoy") && u.X * u.X + u.Z * u.Z < Field.AltR * Field.AltR) { if (u.Team != 0) n1++; else n0++; }
            int was = alOwn;
            if (n0 > n1) alP = Math.Min(1, alP + dt / Field.AltT); else if (n1 > n0) alP = Math.Max(-1, alP - dt / Field.AltT);
            if (alP >= 1) alOwn = 0; else if (alP <= -1) alOwn = 1; else if ((alOwn == 0 && alP <= 0) || (alOwn == 1 && alP >= 0)) alOwn = -1;
            if (alOwn != was && alOwn >= 0) { Cue("altar"); Say(alOwn == 1 ? "Красные взяли алтарь!" : "Синие взяли алтарь!", alOwn, 2); }
        }

        // the hives of «Пасека»: anger, swarm and calm timers
        readonly double[] hvA = new double[3], hvSw = new double[3], hvTk = new double[3], hvCd = new double[3];
        internal bool hvSting;
        /// <summary>Is hive i swarming now (for drawing)?</summary>
        public bool HiveSwarming(int i) => hvSw[i] > 0;
        /// <summary>How angry hive i is, 0 to 1 (for drawing).</summary>
        public double HiveAnger(int i) => hvA[i] / Field.HvT;
        static bool HvNear(Fighter u, double x, double z) => !u.Dead && !u.Removed && !u.Under && u.Inside == null && !u.Def.Has("decoy") && Sq(u.X - x, u.Z - z) < Field.HvR * Field.HvR;
        /// <summary>A blow near a hive angers it.</summary>
        internal void HvHurt(Fighter u, double amount)
        {
            for (int i = 0; i < Field.HvP.Length; i++)
            {
                var (x, z) = Field.HvP[i];
                if (hvSw[i] > 0 || hvCd[i] > 0 || !HvNear(u, x, z)) continue;
                hvA[i] += amount;
                if (hvA[i] >= Field.HvT) { Cue("whirl"); hvA[i] = Field.HvT; hvSw[i] = Field.HvDur; hvTk[i] = 0; }
            }
        }
        void TickHives(double dt)
        {
            for (int i = 0; i < Field.HvP.Length; i++)
            {
                var (x, z) = Field.HvP[i];
                if (hvSw[i] > 0)
                {
                    hvSw[i] -= dt; hvTk[i] -= dt;
                    if (hvTk[i] <= 0)
                    {
                        hvTk[i] += Field.HvTick; hvSting = true;
                        try
                        {
                            foreach (var side in alive) foreach (var u in side.ToList())
                                    if (HvNear(u, x, z) && !(u.Def.Race == "insect" || u.Def.Kind == "hive")) { double dx = u.X - x; u.Hurt(Field.HvD, dx != 0 ? dx : .01, u.Z - z, 0, 0, false, null); }
                        }
                        finally { hvSting = false; }
                    }
                    if (hvSw[i] <= 0) { hvSw[i] = 0; hvCd[i] = Field.HvCd; hvA[i] = 0; }
                }
                else if (hvCd[i] > 0) hvCd[i] = Math.Max(0, hvCd[i] - dt);
            }
        }

        // the cages of «Клетки»: each one's meters per side and who opened it
        readonly double[,] cgM = new double[3, 2];
        readonly int[] cgOpen = { -1, -1, -1 };
        /// <summary>Who opened cage i (-1: still shut), for drawing.</summary>
        public int CageOpen(int i) => cgOpen[i];
        /// <summary>Which side is opening cage i (-1: none) and how far it has got, 0 to 1 (for drawing).</summary>
        public (int team, double how) CageMeter(int i) => cgOpen[i] >= 0 ? (cgOpen[i], 0) : cgM[i, 0] > 0 ? (0, cgM[i, 0] / Field.CgT) : cgM[i, 1] > 0 ? (1, cgM[i, 1] / Field.CgT) : (-1, 0);
        static bool CgNear(Fighter u, double x, double z) => !u.Dead && !u.Removed && !u.Under && u.Inside == null && !u.Def.Has("decoy") && Sq(u.X - x, u.Z - z) < Field.CgR * Field.CgR;
        void TickCages(double dt)
        {
            for (int i = 0; i < Field.CgP.Length; i++)
            {
                var (x, z) = Field.CgP[i];
                if (cgOpen[i] >= 0) continue;
                bool a = alive[0].Any(u => CgNear(u, x, z)), bb = alive[1].Any(u => CgNear(u, x, z));
                if (a && bb) continue;
                if (!a && !bb) { cgM[i, 0] = Math.Max(0, cgM[i, 0] - dt * .5); cgM[i, 1] = Math.Max(0, cgM[i, 1] - dt * .5); continue; }
                int t = a ? 0 : 1; cgM[i, t] += dt; cgM[i, 1 - t] = Math.Max(0, cgM[i, 1 - t] - dt);
                if (cgM[i, t] < Field.CgT) continue;
                Cue("clack"); cgOpen[i] = t; cgM[i, t] = Field.CgT;
                int n = Field.CgW.Length;
                for (int k = 0; k < n; k++)
                {
                    double ang = (t != 0 ? Math.PI : 0) + (k - (n - 1) / 2.0) * .75, rr = 1.7;
                    double px = x + Math.Sin(ang) * rr, pz = z + Math.Cos(ang) * rr; if (!OnGround(px, pz)) { px = x; pz = z + (t != 0 ? -1.6 : 1.6); }
                    var g = Add(new Placement(Field.CgW[k], t, px, pz)); g.Face = t != 0 ? 0 : Math.PI; g.Wake = Math.Max(g.Wake, .4);
                }
            }
        }

        /// <summary>The turnstile's arms sweep from their last angle to the new one; whom they pass over is struck and thrown along the turn.</summary>
        void TickTurn(double dt)
        {
            double a0 = Field.VtAng(Time - dt), da = Field.VtAng(Time) - a0, TAU = 2 * Math.PI;
            foreach (var side in alive) foreach (var u in side.ToList())
                {
                    if (u.Dead || u.Removed || u.Under || u.Inside != null || u.Def.Has("fly") || u.Y >= Field.VtH || u.VtT > Time) continue;
                    double r = Hypot(u.X, u.Z); if (r > Field.VtL + u.R || r < .3) continue;
                    double th = Math.Atan2(u.Z, u.X), w = Math.Min(1.2, (Field.VtW + u.R) / Math.Max(r, .5)); bool hit = false;
                    for (int k = 0; k < Field.VtN && !hit; k++) { double d = (((th - a0 - k * TAU / Field.VtN + w) % TAU) + TAU) % TAU; if (d <= da + 2 * w) hit = true; }
                    if (!hit) continue;
                    Cue("thud"); u.VtT = Time + Field.VtSafe; if (u.Hidden) u.Hidden = false;
                    double c = Math.Cos(th), sn = Math.Sin(th), kx = -sn + c * .35, kz = c + sn * .35, kl = Hypot(kx, kz);
                    u.Hurt(Field.VtDmg, kx / kl, kz / kl, Field.VtKnock, Field.VtLift, false, null);
                }
        }

        /// <summary>The whirlpool's current carries everyone on foot round the pool and pulls him inward, by his weight like the wind.</summary>
        void TickWhirl(double dt)
        {
            foreach (var u in Fighters)
            {
                if (u.Dead || u.Removed || u.Under || u.Inside != null || u.TortBy != null || u.Arc != null || u.ClingTo != null || u.Def.Has("fly") || u.StoneT > 0 || u.Y > 1) continue;
                double r = Hypot(u.X, u.Z); if (r >= Field.WhR || r < .2) continue;
                double f = Math.Min(1, (Field.WhR - r) / (Field.WhR - Field.WhPool)), c = u.X / r, sn = u.Z / r, k = f * dt / u.Mass * (u.Rooted ? .15 : 1);
                u.KX += (-sn * Field.WhT - c * Field.WhI) * k; u.KZ += (c * Field.WhT - sn * Field.WhI) * k;
            }
        }

        // the portals of «Порталы»: steps taken through them so far
        int ptN;
        (double x, double z, double ox, double oz) PtOut((double x, double z) q, int n)
        {
            double L = Hypot(q.x, q.z); if (L == 0) L = 1; double ox = -q.x / L, oz = -q.z / L, o = Field.PtOut + (n / 5 % 3) * .9;
            int[] ks = { 0, 1, -1, 2, -2 };
            for (int j = 0; j < 5; j++)
            {
                double k = ks[(n + j) % 5] * .8, x = q.x + ox * o - oz * k, z = q.z + oz * o + ox * k;
                if (OnGround(x, z) && !Blockers.Any(bk => Sq(x - bk.x, z - bk.z) < 1)) return (x, z, ox, oz);
            }
            return (q.x + ox * o, q.z + oz * o, ox, oz);
        }
        void TickPortals()
        {
            for (int i = 0; i < 2; i++)
            {
                var p = Field.PtP[i];
                foreach (var u in Fighters)
                {
                    if (u.Dead || u.Removed || u.Under || u.Inside != null || u.ClingTo != null || u.ClungBy() != null || u.Arc != null || u.Def.Has("fly") || u.Def.Has("decoy") || u.Rooted || u.Net > 0 || u.RootT > 0 || u.Y >= .3 || u.PtT > Time) continue;
                    if (Sq(u.X - p.x, u.Z - p.z) >= Field.PtR * Field.PtR) continue;
                    var (x, z, ox, oz) = PtOut(Field.PtP[1 - i], ptN);
                    Cue("blink"); Show("blink", u); Show("blink", x, 0, z, u.R); u.X = x; u.Z = z; u.KX = u.KZ = 0; u.VY = 0; u.Y = 0; u.MoveX = u.MoveZ = 0; u.Face = Math.Atan2(ox, oz);
                    u.Target = null; u.Retarget = 0; u.PtT = Time + Field.PtSafe; ptN++;
                }
            }
        }

        // the flytraps of «Хищные цветы»: 0 open, 1 holding, 2 digesting
        sealed class Trap2 { public int St; public double T, OX, OZ, Bite, Face; public Fighter V; }
        readonly Trap2[] flytraps = { new Trap2(), new Trap2(), new Trap2() };
        /// <summary>Flytrap i: shut (holding or digesting), and which way it faces (for drawing).</summary>
        public (bool shut, double face) FlytrapState(int i) => (flytraps[i].St != 0, flytraps[i].Face);
        /// <summary>Flytrap i has somebody in its mouth (for drawing).</summary>
        public bool FlytrapHolds(int i) => flytraps[i].St == 1;
        void TickFlytrap(double dt)
        {
            for (int i = 0; i < Field.FtP.Length; i++)
            {
                var p = Field.FtP[i]; var q = flytraps[i];
                if (q.St == 1)
                {
                    var v = q.V;
                    if (v.Dead || v.Removed || v.Inside != null) { v.FtV = false; q.V = null; q.St = 2; q.T = Field.FtRest; continue; }
                    v.X = p.x + q.OX; v.Z = p.z + q.OZ; v.KX = v.KZ = 0; v.MoveX = v.MoveZ = 0; v.VY = 0; v.Y = 0; v.Wake = Math.Max(v.Wake, .15); // held at the mouth, helpless
                    if ((q.Bite += dt) >= .5) { q.Bite -= .5; v.Hurt(Field.FtDps * .5, 0, 0, 0, 0, false, null); }
                    if ((q.T -= dt) <= 0 && !v.Dead) { v.FtV = false; v.Wake = Math.Max(v.Wake, .3); q.V = null; q.St = 2; q.T = Field.FtRest; }
                    continue;
                }
                if (q.St == 2) { if ((q.T -= dt) <= 0) q.St = 0; continue; }
                Fighter u = null; double bd = 1e9;
                foreach (var v in Fighters)
                {
                    if (v.Dead || v.Removed || v.Under || v.Inside != null || v.Def.Has("fly") || v.Def.Has("decoy") || v.Y >= .6 || v.FtV) continue;
                    double d2 = Sq(v.X - p.x, v.Z - p.z); if (d2 < (Field.FtR + v.R) * (Field.FtR + v.R) && d2 < bd) { bd = d2; u = v; }
                }
                if (u == null) continue;
                double L = Math.Sqrt(bd); if (L == 0) L = 1; double nx = (u.X - p.x) / L, nz = (u.Z - p.z) / L;
                if (u.Hidden) u.Hidden = false;
                q.Face = Math.Atan2(nz, nx); Cue("thud");
                if ((u.Def.Mass != 0 ? u.Def.Mass : 1) >= Field.FtBig) { u.Hurt(Field.FtBite, nx, nz, 2, 0, false, null); q.St = 2; q.T = Field.FtRest; continue; }
                double o = .85 + u.R * .6; q.OX = nx * o; q.OZ = nz * o; q.V = u; u.FtV = true; q.St = 1; q.T = Field.FtHold; q.Bite = 0; u.Target = null; u.Retarget = 0;
            }
        }

        // the cannons of «Пушки»
        sealed class Gun { public double X, Z, Next, Fired = -9, Aim; public int Own = -1; }
        sealed class Ball { public int T; public double X0, Z0, X, Z, T0, T1; }
        readonly List<Gun> cannons = new List<Gun>();
        readonly List<Ball> balls = new List<Ball>();
        /// <summary>The cannons (who serves each, where it aims, when it last fired) and the balls in the air (for drawing).</summary>
        public IEnumerable<(double x, double z, int own, double aim, double fired)> Cannons => cannons.Select(c => (c.X, c.Z, c.Own, c.Aim, c.Fired));
        public IEnumerable<(double x0, double z0, double x, double z, double k)> CannonBalls => balls.Select(q => (q.X0, q.Z0, q.X, q.Z, (Time - q.T0) / (q.T1 - q.T0)));
        static bool CnFoot(Fighter u) => !u.Dead && !u.Removed && !u.Under && u.Inside == null && !u.Hidden && !u.Def.Has("fly") && !(u.Y > .6);
        void TickCannon()
        {
            foreach (var c in cannons)
            {
                bool a = false, bb = false;
                foreach (var u in Fighters) { if (!CnFoot(u) || u.Def.Has("decoy") || Sq(u.X - c.X, u.Z - c.Z) >= (Field.CnR + u.R) * (Field.CnR + u.R)) continue; if (u.Team != 0) bb = true; else a = true; }
                c.Own = a == bb ? -1 : a ? 0 : 1;
                if (c.Own < 0 || Time < c.Next) continue;
                int t = c.Own;
                var foes = alive[1 - t].Where(u => CnFoot(u) && !u.Def.Has("decoy")).ToList(); var mine = alive[t].Where(u => CnFoot(u) && !u.Def.Has("decoy")).ToList();
                Fighter best = null; double bs = 1.5, R2 = Field.CnAoe * Field.CnAoe;
                foreach (var e in foes)
                {
                    if (Sq(e.X - c.X, e.Z - c.Z) < Field.CnMin * Field.CnMin) continue;
                    double sc = 0;
                    foreach (var f in foes) if (Sq(f.X - e.X, f.Z - e.Z) < R2) sc++;
                    foreach (var f in mine) if (Sq(f.X - e.X, f.Z - e.Z) < R2) sc -= 2;
                    if (sc > bs) { bs = sc; best = e; }
                }
                if (best == null) continue;
                Cue("clank"); Cue("gun"); c.Next = Time + Field.CnCd; c.Fired = Time; c.Aim = Math.Atan2(best.Z - c.Z, best.X - c.X);
                balls.Add(new Ball { T = t, X0 = c.X, Z0 = c.Z, X = best.X, Z = best.Z, T0 = Time, T1 = Time + Field.CnFly });
            }
            for (int i = balls.Count - 1; i >= 0; i--)
            {
                var q = balls[i]; if (Time < q.T1) continue; balls.RemoveAt(i); Cue("boom");
                foreach (var v in Fighters.ToList())
                {
                    if (!CnFoot(v)) continue;
                    double dx = v.X - q.X, dz = v.Z - q.Z, dd = Hypot(dx, dz), R = Field.CnAoe + v.R; if (dd > R) continue;
                    double f = 1 - dd / R * .5;
                    v.Hurt(Field.CnDmg * f, dd > .01 ? dx : .01, dd > .01 ? dz : 0, Field.CnKnock * f, Field.CnLift * f, false, null);
                }
            }
        }

        /// <summary>Seconds into the battle when every order «Стоять» ends, so two waiting armies still meet.</summary>
        public const double HoldMax = 30;
        /// <summary>A foe within reach + 4 m (a rider adds its run-up) ends the wait; so does the time limit.</summary>
        internal void HoldCheck(Fighter u)
        {
            if (Time > HoldMax) { HoldRelease(u); return; }
            double R = u.Def.Range + u.R + 4 + u.Def.Stat("run");
            foreach (var f in alive[1 - u.Team]) if (Sq(f.X - u.X, f.Z - u.Z) < (R + f.R) * (R + f.R)) { HoldRelease(u); return; }
        }
        /// <summary>The wait ends for u and every holder of its type and side within 8 m: an ambush springs together.</summary>
        internal void HoldRelease(Fighter u)
        {
            foreach (var o in alive[u.Team]) if (o.Hold && o.Def.Id == u.Def.Id && Sq(o.X - u.X, o.Z - u.Z) < 64) { o.Hold = false; o.Retarget = 0; }
            u.Hold = false; u.Retarget = 0;
        }
        internal bool ltHurt;

        void TickPoppy(double dt)
        {
            ppK += dt; if (ppK < .25) return; ppK -= .25;
            foreach (var u in Fighters)
            {
                if (u.PpW > 0) u.PpW -= .25;
                if (u.Dead || u.Removed || u.Under || u.Inside != null || u.StoneT > 0 || u.Def.Has("fly") || u.Def.Has("decoy") || u.Def.Race == "undead" || u.Def.Race == "shroom" || u.SleepT > 0 || u.PpW > 0 || !Map.InPoppy(u.X, u.Z)) { u.PpC = 0; continue; }
                u.PpC += .25;
                if (u.PpC >= Field.PpT - 1e-6) { u.PpC = 0; u.PpW = Field.PpW; u.SleepT = Math.Max(u.SleepT, Field.PpS); u.MoveX = u.MoveZ = 0; }
            }
        }

        void TickFloes(double dt)
        {
            for (int i = Floes.Count - 1; i >= 0; i--)
            {
                var f = Floes[i]; var d = f.By.Def; double R2 = f.R * f.R;
                f.T -= dt;
                if (!f.Broke)
                {
                    var on = new List<Fighter>(); double w = 0;
                    foreach (var v in Fighters) { if (v.Team == f.Team || !OnIce(v) || Sq(v.X - f.X, v.Z - f.Z) >= R2) continue; on.Add(v); w += v.Mass; }
                    f.Load = w;
                    if (on.Count > 0 && w >= d.Stat("thinHold")) { f.Broke = true; Cue("shatter"); Cue("splash"); f.T = d.Stat("plungeT") + .4; foreach (var v in on) v.Plunge(f.By); }
                }
                if (f.T <= 0) Floes.RemoveAt(i);
            }
        }

        internal static void MoveIfGround(Fighter u, double dx, double dz)
        {
            double nx = u.X + dx, nz = u.Z + dz;
            if (OnGround(nx, nz) || !OnGround(u.X, u.Z)) { u.X = nx; u.Z = nz; }
        }

        /// <summary>
        /// An arrow, a boulder, a hive or a net: it flies to where the target will be, give or take the aim (the prototype's shoot()).
        /// </summary>
        /// <summary>A missile thrown at a spot rather than a fighter (a trap).</summary>
        internal void ShootAt(Fighter from, double x, double z, string kind)
        {
            Cue("whoosh"); double dist = Hypot(x - from.X, z - from.Z), T = Math.Max(.25, dist / 13), err = .8 + dist * .04;
            double tx = x + Rand(-err, err), tz = z + Rand(-err, err);
            Arrows.Add(new Arrow { Team = from.Team, Source = from, SX = from.X, SZ = from.Z, TX = tx, TZ = tz, T = T, Kind = kind, SY = 2.0, Peak = dist * .35 + 1, Damage = from.Def.Damage });
        }

        /// <summary>A trap set on the ground: it springs on the first foe on foot to step on it, or is gone after 30 s.</summary>
        public sealed class Trap { public int Team; public Fighter Src; public double X, Z, T; }
        public readonly List<Trap> Traps = new List<Trap>();

        void UpdateTraps()
        {
            for (int i = Traps.Count - 1; i >= 0; i--)
            {
                var tr = Traps[i];
                if (tr.T <= 0) { Traps.RemoveAt(i); continue; }
                foreach (var u in alive[1 - tr.Team].ToList())
                {
                    if (u.Dead || u.Def.Has("fly") || u.Def.Has("ethereal") || u.Under || u.Y > .3 || Sq(u.X - tr.X, u.Z - tr.Z) > (.45 + u.R) * (.45 + u.R)) continue;
                    var d = tr.Src.Def; Cue("clank");
                    u.Hurt(d.Stat("trapDmg") * Rand(.85, 1.15), .01, 0, 0, 0, false, tr.Src);
                    if (u.Def.Mass < 5) { u.RootT = Math.Max(u.RootT, d.Stat("trapHold")); u.SnaredTill = Time + u.RootT; if (u.Def.Id == "rider") u.LoseRunUp(); }
                    Traps.RemoveAt(i);
                    break;
                }
            }
        }

        internal double fellOver;

        /// <summary>A giant's boulder rolling along the ground: it strikes up to rollN foes in its track (each less), stops at a heavy one or at the edge.</summary>
        public sealed class Roll { public int Team; public Fighter Src; public double X, Z, UX, UZ, Left, V, Dmg, Fall, Knock, Ang; public int N, Max; public readonly List<Fighter> Hit = new List<Fighter>(); public double Stop = -1; }
        public readonly List<Roll> Rolls = new List<Roll>();

        internal void RollBoulder(Fighter from, Fighter t)
        {
            Cue("whoosh"); double dx = t.X - from.X, dz = t.Z - from.Z, L = Hypot(dx, dz); if (L == 0) L = 1;
            var d = from.Def;
            Rolls.Add(new Roll { Team = from.Team, Src = from, X = from.X + dx / L * 1.1, Z = from.Z + dz / L * 1.1, UX = dx / L, UZ = dz / L, Left = d.Stat("roll"), V = d.Stat("rollV"), Dmg = d.Damage, Max = (int)d.Stat("rollN"), Fall = d.Stat("rollFall"), Knock = d.Stat("knock") });
        }

        void UpdateRolls(double dt)
        {
            for (int i = Rolls.Count - 1; i >= 0; i--)
            {
                var p = Rolls[i];
                if (p.Stop >= 0) { if ((p.Stop -= dt) <= 0) Rolls.RemoveAt(i); continue; } // it lies where it stopped for a moment
                if (RollStep(p, dt)) { if (OnGround(p.X, p.Z)) p.Stop = 2; else Rolls.RemoveAt(i); }
            }
        }

        bool RollStep(Roll p, double dt)
        {
            double step = Math.Min(p.Left, p.V * dt), x0 = p.X, z0 = p.Z;
            p.X += p.UX * step; p.Z += p.UZ * step; p.Left -= step; p.V = Math.Max(5, p.V - dt * 2);
            if (!OnGround(p.X, p.Z)) return true;
            foreach (var u in alive[1 - p.Team].ToList())
            {
                if (u.Dead || u.Def.Has("fly") || u.Def.Has("ethereal") || u.Under || u.Y > .6 || p.Hit.Contains(u)) continue;
                double ox = u.X - x0, oz = u.Z - z0, along = ox * p.UX + oz * p.UZ;
                if (along < -u.R || along > step + u.R) continue;
                double side = ox * p.UZ - oz * p.UX;
                if (Math.Abs(side) > u.R + .5) continue;
                double sd = side >= 0 ? 1 : -1, f = Math.Pow(p.Fall, p.N);
                u.Hurt(p.Dmg * f * Rand(.9, 1.1), p.UX + p.UZ * sd * .9, p.UZ - p.UX * sd * .9, p.Knock * f, 3 * f, false, p.Src);
                p.Hit.Add(u); p.N++; Cue("thud");
                if (u.Def.Mass >= 5 || p.N >= p.Max) { p.Left = 0; return true; }
            }
            p.Ang += step / .6;
            return p.Left <= 0;
        }

        static bool BrLit(Fighter u) { if (u.Under || u.Inside != null) return false; foreach (var (x, z) in Field.BrP) if (Sq(u.X - x, u.Z - z) < Field.BrR * Field.BrR) return true; return false; }

        internal void Shoot(Fighter from, Fighter t, string kind)
        {
            bool arrow = kind == "arrow", axe = kind == "axe", fire = kind == "fire", seed = kind == "seed", shard = kind == "shard", dart = kind == "dart" || kind == "ice" || seed || shard;
            double speed = arrow ? 20 : kind == "dart" ? 22 : seed ? 24 : shard ? 21 : kind == "ice" ? 18 : axe || fire ? 15 : 13;
            double dist = Hypot(t.X - from.X, t.Z - from.Z), T = Math.Max(.25, dist / speed);
            double err = arrow ? (.5 + dist * .03) * from.Def.Stat("aim", 1) : seed ? .25 + dist * .025 : shard ? .25 + dist * .028 : dart ? .2 + dist * .02 : axe ? .25 + dist * .02 : fire ? .35 + dist * .03 : .8 + dist * .04;
            double tx = t.X + t.MoveX * T + Rand(-err, err), tz = t.Z + t.MoveZ * T + Rand(-err, err);
            Arrows.Add(new Arrow
            {
                Team = from.Team, Source = from, SX = from.X, SZ = from.Z, TX = tx, TZ = tz, T = T, Kind = kind,
                SY = arrow ? (from.Def.Has("mount") ? 2.1 : 1.35) : kind == "dart" ? 1.5 : seed ? 1.6 : shard ? 1.7 : kind == "ice" ? 2.0 : axe ? 1.7 : fire ? 1.6 : 2.0, Peak = dart ? dist * .06 + .15 : axe || fire ? dist * .18 + .6 : dist * (arrow ? .24 : .35) + 1,
                Fire = Map.Braz && arrow && BrLit(from), // a fire arrow from a brazier
                Damage = from.Def.Damage * (from.Def.Stats.ContainsKey("focus") ? from.FcK : 1), Aoe = from.Def.Stat("aoe"), Pin = from.Def.Stat("pin"), Dur = from.Def.Stat("dur"), Bounce = (int)from.Def.Stat("bounce"),
            });
        }

        /// <summary>A bee-keeper's swarm: twice a second it stings each foe inside (armour does not help) and keeps it slowed.</summary>
        public sealed class Swarm
        {
            public int Team;
            public Fighter Source;
            public double X, Z, R, T, Dps, Tick;
            /// <summary>Every foe it has stung.</summary>
            public readonly HashSet<Fighter> Hit = new HashSet<Fighter>();
        }
        public readonly List<Swarm> Swarms = new List<Swarm>();
        /// <summary>A blow a boa passes on to his captive is not passed on again.</summary>
        internal bool boaShield;

        /// <summary>A triton's wave rolling out (for drawing).</summary>
        public sealed class WaveFx { public double X, Z, DX, DZ, T, L, W; public int Drawn; }
        public readonly List<WaveFx> Waves = new List<WaveFx>();

        /// <summary>A stormcaller's bolt, from him through each foe it struck (for drawing, about .3 s).</summary>
        public sealed class ZapFx { public Fighter From; public List<Fighter> Hit; public double T; }
        public readonly List<ZapFx> Zaps = new List<ZapFx>();

        /// <summary>Lightning between two friends: every quarter second each foe touching the line takes a quarter of Dmg.</summary>
        public sealed class Fence { public Fighter A, B, Src; public int Team; public double T, Tk, L, W, Dmg; }
        public readonly List<Fence> Fences = new List<Fence>();

        void UpdateFences(double dt)
        {
            for (int i = Fences.Count - 1; i >= 0; i--)
            {
                var f = Fences[i]; Fighter a = f.A, bb = f.B;
                f.T -= dt;
                if (f.T <= 0 || !Fighter.FenceFree(a) || !Fighter.FenceFree(bb) || f.Src.Dead || f.Src.Removed || Hypot(a.X - bb.X, a.Z - bb.Z) > f.L + .5) { Fences.RemoveAt(i); continue; }
                if ((f.Tk -= dt) > 0) continue;
                f.Tk += .25;
                double dx = bb.X - a.X, dz = bb.Z - a.Z, L2 = dx * dx + dz * dz; if (L2 == 0) L2 = 1e-6;
                foreach (var e in alive[1 - f.Team].ToList())
                {
                    if (e.Dead || e.Removed || e.Under) continue;
                    double t = Math.Max(0, Math.Min(1, ((e.X - a.X) * dx + (e.Z - a.Z) * dz) / L2)), px = a.X + dx * t, pz = a.Z + dz * t, R0 = e.R + f.W;
                    if (Sq(e.X - px, e.Z - pz) > R0 * R0) continue;
                    double ex = e.X - px;
                    e.Hurt(f.Dmg * .25, ex != 0 ? ex : .01, e.Z - pz, .2, 0, false, f.Src);
                }
            }
        }

        /// <summary>The siren's song: the foe fights for her side for `charm` s; it changes side at once, and everyone who had it as a target looks again.</summary>
        internal void Charm(Fighter v, Fighter s)
        {
            if (v.Hold) HoldRelease(v);
            alive[v.Team].Remove(v);
            v.Team0 = v.Team; v.Team = s.Team; alive[v.Team].Add(v);
            v.CharmT = s.Def.Stat("charm"); v.CharmBy = s; v.Target = null; v.Near = null; v.Retarget = 0;
            foreach (var o in Fighters) if (o.Target == v) o.Retarget = 0;
            s.Attacking = 1;
        }

        /// <summary>Back to its own side.</summary>
        internal void Uncharm(Fighter u)
        {
            u.Team = u.Team0.Value; u.Team0 = null; u.CharmT = 0; u.CharmBy = null; u.Target = null; u.Near = null; u.Retarget = 0;
            foreach (var o in Fighters) if (o.Target == u) o.Retarget = 0;
        }

        internal bool InSwarm(Fighter u, int team) => Swarms.Exists(s => s.Team == team && Sq(u.X - s.X, u.Z - s.Z) < s.R * s.R);

        void UpdateSwarms(double dt)
        {
            for (int i = Swarms.Count - 1; i >= 0; i--)
            {
                var s = Swarms[i];
                s.T -= dt; s.Tick -= dt;
                if (s.Tick <= 0 && s.T > 0)
                {
                    s.Tick += .5;
                    foreach (var u in alive[1 - s.Team].ToList())
                    {
                        if (u.Dead || Sq(u.X - s.X, u.Z - s.Z) > (s.R + u.R) * (s.R + u.R)) continue;
                        double dx = u.X - s.X;
                        u.Hurt(s.Dps * .5, dx != 0 ? dx : .01, u.Z - s.Z, 0, 0, false, s.Source);
                        u.Slow = Math.Max(u.Slow, .8); s.Hit.Add(u);
                    }
                    if (s.Team == 0 && s.Hit.Count > Tally.Sting) Tally.Sting = s.Hit.Count; // medal «Пчелиный переполох»
                }
                if (s.T <= 0) Swarms.RemoveAt(i);
            }
        }

        /// <summary>A falcon on its way: a curve out to one side and a dive onto the mark where it stands now.</summary>
        public sealed class Falcon
        {
            public Fighter Source, Target;
            public double T, Time, X0, Y0, Z0;
            public int Side;
            public double Progress => Math.Min(1, Time / T);
        }
        public readonly List<Falcon> Falcons = new List<Falcon>();

        internal void SendFalcon(Fighter from, Fighter t)
        {
            Cue("whoosh"); Falcons.Add(new Falcon
            {
                Source = from, Target = t, T = Math.Max(.35, Hypot(t.X - from.X, t.Z - from.Z) / 15),
                X0 = from.X, Y0 = from.Y + 1.7, Z0 = from.Z, Side = Rand(0, 1) < .5 ? -1 : 1,
            });
        }

        void UpdateFalcons(double dt)
        {
            for (int i = Falcons.Count - 1; i >= 0; i--)
            {
                var p = Falcons[i];
                p.Time += dt;
                if (p.Target.Dead || p.Target.Removed) { Falcons.RemoveAt(i); continue; } // its mark is gone: it wheels off
                if (p.Time >= p.T) { FalconHit(p.Source, p.Target); Falcons.RemoveAt(i); }
            }
        }

        /// <summary>
        /// Claws count as a shot (armour turns most of it); the dive puts the mark and everyone close by off their stroke:
        /// each one's next shot, heal or blow waits `blind` s longer. Armour stands firm.
        /// </summary>
        /// <summary>One fell off the land (the prototype's ringOut): counted per side, and off a ford's open side down the waterfall.</summary>
        internal void RingOut(Fighter u)
        {
            Tally.Rings[u.HomeTeam]++;
            bool fall = Map.Fords.Any(f => u.Z > f.Z0 + .4 && u.Z < f.Z1 - .4 && (u.X <= f.X0 || u.X >= f.X1));
            if (fall && u.HomeTeam == 1) Tally.Fall++;
            int gain = 1 - u.HomeTeam; bool thin = Map.Thin; // the ice of a frozen lake, or a lake
            if (!fall && (Map.InLake(u.X, u.Z) || (thin && ThinHoles != null && ThinHoles.Contains(Field.ThTile(u.X, u.Z))))) SayOf(u, thin ? " проваливается под лёд!" : " тонет в озере!", thin ? "Под лёд!" : "В озеро!", gain, 3, 1);
            else if (fall) SayOf(u, " летит в водопад!", "В водопад!", gain, 3, 1); else SayOf(u, " за бортом!", "За борт!", gain, 3, 1);
            // the prototype counts foes drowned in a lake (medal «Круги на воде») on a line it has commented out since v339, so Lake stays 0
        }

        void FalconHit(Fighter s, Fighter t)
        {
            Cue("whip"); var d = s.Def;
            double dx = t.X - s.X;
            t.Hurt(d.Damage * Rand(.85, 1.15), dx != 0 ? dx : .01, t.Z - s.Z, 0, 0, true, s);
            double B2 = d.Stat("baoe") * d.Stat("baoe"), blind = d.Stat("blind");
            foreach (var u in alive[t.Team])
                if (!u.Dead && !u.Def.Stats.ContainsKey("armor") && (u == t || Sq(u.X - t.X, u.Z - t.Z) < B2))
                {
                    u.Cd = Math.Min(Math.Max(u.Cd, 0) + blind, blind * 1.5 + u.Def.Cooldown);
                    u.Blind = Math.Max(u.Blind, blind);
                    if (s.Team == 0) Tally.Blind++; // the blue falcons' tally
                }
        }

        /// <summary>At the first moment of the fight a houndsman's hounds stand a step ahead of him and are off.</summary>
        /// <summary>The folk a mosquito gets no blood from.</summary>
        internal static readonly HashSet<string> NoBlood = new HashSet<string> { "undead", "gear", "gem", "paper" };

        /// <summary>A weaver weaves a mirage every mirageCd s while fewer than mirageMax of hers are about: it steps out a pace before her, towards the nearest foe.</summary>
        void Weave(Fighter w, double dt)
        {
            if (w.SleepT > 0 || w.FrogT > 0 || w.IceT > 0 || w.StoneT > 0 || w.Net > 0 || w.SilT > 0 || w.Team0 != null) return;
            w.MirT = (w.MirT ?? .6) - dt;
            if (w.MirT > 0) return;
            w.MirT = .3;
            if (w.Y < -.2 || !OnGround(w.X, w.Z) || alive[1 - w.Team].Count == 0 || Fighters.Count(a => a.Master == w && !a.Dead && !a.Removed) >= w.Def.Stat("mirageMax")) return;
            Fighter f = null; double fd = 1e9;
            foreach (var o in alive[1 - w.Team]) { double dd = Sq(o.X - w.X, o.Z - w.Z); if (dd < fd) { fd = dd; f = o; } }
            double a = f != null ? Math.Atan2(f.X - w.X, f.Z - w.Z) : w.Face, x = w.X + Math.Sin(a) * 1.2, z = w.Z + Math.Cos(a) * 1.2;
            if (!OnGround(x, z)) { x = w.X; z = w.Z; }
            var m = Add(new Placement("mirage", w.Team, x, z));
            m.Master = w; m.Comes = Coming.Mirage; m.Face = a; m.Life = w.Def.Stat("mirageLife");
            Cue("mirage"); w.Attacking = .8;
            w.MirT = w.Def.Stat("mirageCd");
        }

        /// <summary>A queen hatches an ant at her head every brood s while fewer than broodMax of hers live.</summary>
        void Brood(Fighter q, double dt)
        {
            if (q.SleepT > 0 || q.FrogT > 0 || q.IceT > 0 || q.SilT > 0) return;
            q.BroodT = (q.BroodT ?? 1) - dt;
            if (q.BroodT > 0) return;
            q.BroodT = .3;
            if (q.Y < -.2 || !OnGround(q.X, q.Z) || Fighters.Count(a => a.Master == q && !a.Dead && !a.Removed) >= q.Def.Stat("broodMax")) return;
            double x = q.X + Math.Sin(q.Face) * 1.4, z = q.Z + Math.Cos(q.Face) * 1.4;
            if (!OnGround(x, z)) { x = q.X; z = q.Z; }
            var a0 = Add(new Placement("ant", q.Team, x, z));
            a0.Master = q; a0.Face = q.Face; a0.Comes = Coming.Egg;
            Cue("pop"); Show("pop", a0); q.Attacking = .8; q.Hatched++;
            q.BroodT = q.Def.Stat("brood");
        }

        /// <summary>The registrars alive now (rebuilt each step).</summary>
        internal readonly List<Fighter> Regs = new List<Fighter>();

        /// <summary>A flat paper copy of a fighter the snipper cut down stands up at the body and fights for his side (not of a pet, a giant, a copy, nor one lost in the sea).</summary>
        void CutCopy(Fighter s, Fighter c)
        {
            var d = c.Def; if (s.Dead || s.Removed || s.Paper || c.Paper || c.Inside != null || d.Has("pet") || d.Has("decoy") || d.Radius > .9 || c.Y < -.2 || !OnGround(c.X, c.Z)) return;
            if (Fighters.Count(a => a.Master == s && a.Paper && !a.Dead && !a.Removed) >= s.Def.Stat("copyMax")) return;
            c.Copied = true; Cue("whip");
            var g = Add(new Placement(d.Id, s.Team, c.X, c.Z));
            g.Paper = true; g.Comes = Coming.Paper; g.Master = s; g.Face = s.Face; g.VY = 3; g.Wake = Math.Max(g.Wake, .4);
            g.Hp = g.MaxHp = Math.Round(d.Hp * s.Def.Stat("copyHp"), MidpointRounding.AwayFromZero); if (d.Stats.ContainsKey("pack")) g.Slipped = true; // a copied houndsman brings no hounds
        }

        /// <summary>A paper plane: out along its line planeOver past the mark, a half circle, and back to her hand, cutting every foe it passes once each way.</summary>
        public sealed class Plane { public int Team; public Fighter Src; public double X, Z, UX, UZ, Left, A, Side, Dmg, HX, HZ, Back, NX, NZ, OX, OZ, CX, CZ; public int Ph; public readonly List<Fighter> Hit = new List<Fighter>(); }
        public readonly List<Plane> Planes = new List<Plane>();
        internal void ThrowPlane(Fighter from, Fighter t)
        {
            Cue("whoosh"); var d = from.Def; double dx = t.X - from.X, dz = t.Z - from.Z, L = Hypot(dx, dz); if (L == 0) L = 1;
            var p = new Plane { Team = from.Team, Src = from, X = from.X + dx / L * .5, Z = from.Z + dz / L * .5, UX = dx / L, UZ = dz / L, Left = Math.Min(L, d.Range + from.R) + d.Stat("planeOver"), Side = Rand(0, 1) < .5 ? -1 : 1, Dmg = d.Damage, HX = from.X, HZ = from.Z };
            from.PlaneOut = p; Planes.Add(p); StepPlane(p, 0);
        }
        void UpdatePlanes(double dt)
        {
            for (int i = Planes.Count - 1; i >= 0; i--) { var p = Planes[i]; if (StepPlane(p, dt)) { if (p.Src.PlaneOut == p) p.Src.PlaneOut = null; Planes.RemoveAt(i); } }
        }
        bool StepPlane(Plane p, double dt)
        {
            const double V = 11, R0 = 1.7; var s = p.Src; bool home = !s.Dead && !s.Removed; if (home) { p.HX = s.X; p.HZ = s.Z; }
            double x0 = p.X, z0 = p.Z, step = V * dt;
            if (p.Ph == 0)
            {
                step = Math.Min(step, p.Left); p.X += p.UX * step; p.Z += p.UZ * step; p.Left -= step;
                if (p.Left <= 0) { p.Ph = 1; p.A = 0; p.Hit.Clear(); p.NX = -p.UZ * p.Side; p.NZ = p.UX * p.Side; p.OX = p.UX; p.OZ = p.UZ; p.CX = p.X + p.NX * R0; p.CZ = p.Z + p.NZ * R0; } // the turn: a half circle to one side
            }
            else if (p.Ph == 1)
            {
                p.A = Math.Min(Math.PI, p.A + step / R0); double c = Math.Cos(p.A), sn = Math.Sin(p.A);
                p.X = p.CX - p.NX * R0 * c + p.OX * R0 * sn; p.Z = p.CZ - p.NZ * R0 * c + p.OZ * R0 * sn; p.UX = p.NX * sn + p.OX * c; p.UZ = p.NZ * sn + p.OZ * c;
                if (p.A >= Math.PI) p.Ph = 2;
            }
            else
            {
                // home to her hand: it bends round towards her
                double hx = p.HX - p.X, hz = p.HZ - p.Z, D = Hypot(hx, hz); if (D == 0) D = 1;
                double a = Math.Atan2(hx, hz) - Math.Atan2(p.UX, p.UZ); a = Math.Atan2(Math.Sin(a), Math.Cos(a));
                double turn = Math.Max(-3 * dt, Math.Min(3 * dt, a)), ca = Math.Cos(turn), sa = Math.Sin(turn);
                double ux = p.UX * ca + p.UZ * sa, uz = -p.UX * sa + p.UZ * ca; p.UX = ux; p.UZ = uz;
                step = Math.Min(step, D); p.X += p.UX * step; p.Z += p.UZ * step; p.Back += step;
                if (D < .6 || p.Back > 30) return true;
            }
            double sx = p.X - x0, sz = p.Z - z0, sl = Hypot(sx, sz);
            if (sl > 1e-4) foreach (var u in alive[1 - p.Team].ToList())
            {
                if (u.Dead || u.Under || p.Hit.Contains(u)) continue; // every foe the plane passes through, once each way
                double ox = u.X - x0, oz = u.Z - z0, al = (ox * sx + oz * sz) / sl; if (al < -u.R || al > sl + u.R) continue;
                if (Math.Abs(ox * sz - oz * sx) / sl > u.R + .35) continue;
                p.Hit.Add(u); if (u.Dodged()) continue;
                u.Hurt(p.Dmg * Rand(.9, 1.1), sx / sl, sz / sl, .7, .1, true, s);
            }
            return false;
        }

        /// <summary>A slimelet jumps out at the wounded slime's side (where that is off the land, at his feet), and the slime shrinks a little.</summary>
        void Bud(Fighter u)
        {
            u.Budded = true; Cue("pop"); Show("goo", u); double a = u.Face + 1.6;
            double x = u.X + Math.Sin(a) * .9, z = u.Z + Math.Cos(a) * .9; if (!OnGround(x, z)) { x = u.X; z = u.Z; }
            var g = Add(new Placement(u.Def.Texts["splitOf"], u.Team, x, z));
            g.Master = u; g.Face = u.Face; g.VY = 4; g.Comes = Coming.Blob;
        }

        /// <summary>spawnN mushroomlings pop up round a fallen bolete, each facing away from him; none if he went into the sea.</summary>
        void Sprout(Fighter u)
        {
            u.Sprouted = true;
            if (u.Y < -.2 || !OnGround(u.X, u.Z)) return; Cue("pop"); Show("pop", u);
            int n = (int)u.Def.Stat("spawnN");
            for (int i = 0; i < n; i++)
            {
                double a = u.Face + .6 + Math.PI * 2 * i / n, x = u.X + Math.Sin(a) * 1.1, z = u.Z + Math.Cos(a) * 1.1;
                if (!OnGround(x, z)) { x = u.X; z = u.Z; }
                var g = Add(new Placement(u.Def.Texts["spawnOf"], u.Team, x, z));
                g.Master = u; g.Face = a; g.VY = 4; g.Comes = Coming.Sprout;
            }
        }

        /// <summary>A puffball's spore cloud: twice a second every foe on foot inside coughs (half-speed blows, a slow step).</summary>
        public sealed class Cloud { public int Team; public Fighter Src; public double X, Z, R, T, Tick; }
        public readonly List<Cloud> Clouds = new List<Cloud>();
        internal bool InCloud(Fighter u, int team) => Clouds.Exists(c => c.Team == team && Sq(u.X - c.X, u.Z - c.Z) < c.R * c.R);

        /// <summary>A patch of burning ground: a dragon's breath or a firetail's trail.</summary>
        public sealed class Flame { public int Team; public Fighter Src; public double X, Z, R, T, Tick; }
        public readonly List<Flame> Flames = new List<Flame>();

        /// <summary>Twice a second each patch sets alight every foe on foot inside it (not fliers, nor anyone underground; the dragonkin do not burn).</summary>
        void UpdateFlames(double dt)
        {
            for (int i = Flames.Count - 1; i >= 0; i--)
            {
                var f = Flames[i];
                f.T -= dt; f.Tick -= dt;
                if (f.Tick <= 0 && f.T > 0)
                {
                    f.Tick += .5;
                    foreach (var u in alive[1 - f.Team])
                    {
                        if (u.Dead || u.Under || u.Inside != null || u.Def.Has("fly") || Sq(u.X - f.X, u.Z - f.Z) > (f.R + u.R) * (f.R + u.R)) continue;
                        u.Ignite(f.Src, 1);
                    }
                }
                if (f.T <= 0) Flames.RemoveAt(i);
            }
        }

        /// <summary>A comet called down on a ring: it strikes when its time runs out.</summary>
        public sealed class Comet { public int Team; public Fighter Src; public double X, Z, R, T, Total; }
        public readonly List<Comet> Comets = new List<Comet>();

        void UpdateComets(double dt)
        {
            for (int i = Comets.Count - 1; i >= 0; i--)
            {
                var c = Comets[i];
                c.T -= dt;
                if (c.T <= 0) { CometHit(c); Comets.RemoveAt(i); }
            }
        }

        /// <summary>Every foe in the ring is hurt (less toward the edge) and thrown back from its heart; a hidden foe there is shown.</summary>
        void CometHit(Comet c)
        {
            Cue("cometHit"); Show("star", c.X, 0, c.Z, c.R); int hits = 0; var s = c.Src; var d = s.Def;
            foreach (var v in alive[1 - c.Team].ToList())
            {
                if (v.Dead || v.Under || v.Inside != null) continue;
                double dx = v.X - c.X, dz = v.Z - c.Z, dd = Hypot(dx, dz);
                if (dd > c.R + v.R) continue;
                if (v.Hidden) v.Hidden = false;
                double f = 1 - dd / (c.R + v.R) * .4, ux = dd > .01 ? dx : Rand(-1, 1), uz = dd > .01 ? dz : Rand(-1, 1);
                v.Hurt(d.Damage * f * Rand(.9, 1.1), ux, uz, d.Stat("knock") * f, d.Stat("lift") * f, false, s); HoldBreath(++hits, 3, .06);
            }
        }

        /// <summary>A star shield fades after wardDur s (or with its bearer).</summary>
        void UpdateWards(double dt)
        {
            foreach (var u in Fighters) if (u.WardHp > 0 && (u.Dead || (u.WardT -= dt) <= 0)) u.WardHp = 0;
        }

        /// <summary>A constellation: whatever harm one star takes, each of the others takes cnstK of it too.</summary>
        public sealed class Constellation { public Fighter By; public List<Fighter> M; }
        internal bool starEchoing;

        static double SegD2(double px, double pz, double ax, double az, double bx, double bz)
        {
            double vx = bx - ax, vz = bz - az, L2 = vx * vx + vz * vz; if (L2 == 0) L2 = 1e-6;
            double t = ((px - ax) * vx + (pz - az) * vz) / L2; t = t < 0 ? 0 : t > 1 ? 1 : t;
            double qx = ax + vx * t - px, qz = az + vz * t - pz; return qx * qx + qz * qz;
        }

        static bool ThreadOk(Fighter v) => !v.Dead && !v.Removed && !v.Under && v.Inside == null && !v.Def.Has("decoy");

        int ThreadHits(Fighter u, Fighter a)
        {
            var d = u.Def; int n = 0;
            foreach (var f in alive[1 - u.Team]) { if (!ThreadOk(f)) continue; double w = d.Stat("threadW") + f.R; if (SegD2(f.X, f.Z, u.X, u.Z, a.X, a.Z) < w * w) n++; }
            return n;
        }

        /// <summary>Each star spinner holds a thread of starlight to the friend whose line crosses the most foes; it burns and slows every foe it touches.</summary>
        void TickThreads(double dt)
        {
            foreach (var u in Fighters)
            {
                var d = u.Def;
                if (!d.Stats.ContainsKey("thread")) continue;
                bool able = ThreadOk(u) && !(u.SleepT > 0) && !(u.IceT > 0) && !(u.StoneT > 0) && !(u.FrogT > 0) && !(u.SunT > 0) && !(u.PlgT > 0) && !(u.Net > 0);
                var a = u.ThrP; double R2 = d.Stat("threadR") * d.Stat("threadR");
                if (!able || (a != null && (!ThreadOk(a) || a.Team != u.Team || Sq(a.X - u.X, a.Z - u.Z) > R2 * 1.5))) a = u.ThrP = null;
                if (able && (u.thrT -= dt) <= 0)
                {
                    u.thrT = 1; Fighter best = null; int bn = 0;
                    foreach (var c in alive[u.Team])
                    {
                        if (c == u || !ThreadOk(c) || Sq(c.X - u.X, c.Z - u.Z) > R2) continue;
                        int n = ThreadHits(u, c); if (n > bn) { bn = n; best = c; }
                    }
                    a = u.ThrP = best;
                }
                if (a != null && (u.thrK -= dt) <= 0)
                {
                    u.thrK = .25;
                    foreach (var f in alive[1 - u.Team].ToList())
                    {
                        if (!ThreadOk(f)) continue;
                        double w = d.Stat("threadW") + f.R;
                        if (SegD2(f.X, f.Z, u.X, u.Z, a.X, a.Z) >= w * w) continue;
                        f.Slow = Math.Max(f.Slow, d.Stat("threadSlow"));
                        f.Hurt(d.Stat("threadDps") * .25, .01, 0, 0, 0, false, u);
                    }
                }
            }
        }

        void UpdateClouds(double dt)
        {
            for (int i = Clouds.Count - 1; i >= 0; i--)
            {
                var c = Clouds[i];
                c.T -= dt; c.Tick -= dt;
                if (c.Tick <= 0 && c.T > 0)
                {
                    c.Tick += .5;
                    foreach (var u in alive[1 - c.Team])
                    {
                        if (u.Dead || u.Under || u.Def.Has("fly") || u.Def.Race == "undead" || u.Def.Race == "shroom" || Sq(u.X - c.X, u.Z - c.Z) > (c.R + u.R) * (c.R + u.R)) continue;
                        u.Cough = .6; u.Slow = Math.Max(u.Slow, .6);
                    }
                }
                if (c.T <= 0) Clouds.RemoveAt(i);
            }
        }

        /// <summary>The dragonkin by a flame priestess's fireball are mended by its fire.</summary>
        void WarmBurst(Fighter u, double x, double z)
        {
            var d = u.Def;
            double R2 = d.Stat("flameMendR") * d.Stat("flameMendR");
            foreach (var a in alive[u.Team])
            {
                if (a.Dead || a.Removed || a.Def.Race != "drake" || a.Def.Has("decoy") || a.Hp >= a.MaxHp) continue;
                if (Sq(a.X - x, a.Z - z) >= R2) continue;
                double h = Math.Min(d.Stat("flameMend"), a.MaxHp - a.Hp); a.Hp += h; u.Healed += h;
            }
        }

        void ReleasePacks()
        {
            if (!Fighters.Exists(u => u.Def.Stats.ContainsKey("pack") && !u.Slipped)) return;
            foreach (var u in Fighters.ToList())
            {
                if (u.Dead || u.Removed || u.Slipped || !u.Def.Stats.ContainsKey("pack")) continue;
                u.Slipped = true; Cue("bark");
                int n = (int)u.Def.Stat("pack");
                double dir = u.Team != 0 ? 1 : -1;
                for (int i = 0; i < n; i++)
                {
                    double x = u.X + (i - (n - 1) / 2.0) * .6, z = u.Z + dir * .7;
                    if (!OnGround(x, z)) { x = u.X; z = u.Z; }
                    var h = Add(new Placement("hound", u.Team, x, z));
                    h.Master = u;
                }
            }
        }

        /// <summary>A barrel-man blows up: foes near him are hurt and thrown, friends only pushed; he is gone.</summary>
        internal void Explode(Fighter u)
        {
            Cue("boom"); Show("blast", u, u.Def.Stat("aoe")); int hits = 0; var d = u.Def;
            double aoe = d.Stat("aoe"), knock = d.Stat("knock"), lift = d.Stat("lift");
            foreach (var v in Fighters.ToList())
            {
                if (v.Dead || v == u) continue;
                double dx = v.X - u.X, dz = v.Z - u.Z, dd = Hypot(dx, dz);
                if (dd > aoe + v.R) continue;
                double f = 1 - dd / (aoe + v.R) * .6, ux = dd > .01 ? dx : Rand(-1, 1), uz = dd > .01 ? dz : Rand(-1, 1);
                if (v.Team != u.Team) { v.Hurt(d.Damage * f, ux, uz, knock * f, lift * f, false, u); HoldBreath(++hits, 3, .08); }
                else
                {
                    double L = Hypot(ux, uz); if (L == 0) L = 1;
                    v.KX += ux / L * knock * f * .4 / v.Mass; v.KZ += uz / L * knock * f * .4 / v.Mass; v.VY += lift * f * .3 / v.Mass;
                }
            }
            u.Hp = 0; u.Dead = true; u.Removed = true; LastFall = (u.X, u.Z);
        }

        readonly List<Fighter> wardens = new List<Fighter>();
        static readonly HashSet<string> BulwarkKinds = new HashSet<string> { "arrow", "dart", "axe", "ice", "shard", "seed", "glob", "spore" };

        /// <summary>
        /// A light missile passing low within bulwark m of a foe's warden, at his front, and not meant for him, sticks in his shield.
        /// </summary>
        static bool BulwarkCatch(Arrow p, List<Fighter> ws)
        {
            if (!BulwarkKinds.Contains(p.Kind)) return false;
            double s = p.Progress, px = p.SX + (p.TX - p.SX) * s, pz = p.SZ + (p.TZ - p.SZ) * s, py = p.SY * (1 - s) + p.Peak * 4 * s * (1 - s);
            if (py > 4) return false;
            foreach (var w in ws)
            {
                if (w.Team == p.Team) continue;
                double R0 = w.Def.Stat("bulwark");
                if (Sq(px - w.X, pz - w.Z) > R0 * R0) continue;
                if (Sq(p.TX - w.X, p.TZ - w.Z) < (w.R + .3) * (w.R + .3)) continue; // meant for him: it lands as usual
                if ((p.TX - p.SX) * Math.Sin(w.Face) + (p.TZ - p.SZ) * Math.Cos(w.Face) > 0) continue; // from behind or the side it gets past
                w.Attacking = .25; p.Source.Heard("clank");
                return true;
            }
            return false;
        }

        /// <summary>A thunderer's ball: flat and very fast toward where the foe will be, a little scatter.</summary>
        public sealed class Shot
        {
            public int Team;
            public Fighter Source;
            public double X, Z, UX, UZ, Left, Far;
        }
        public readonly List<Shot> Shots = new List<Shot>();

        internal void FireShot(Fighter from, Fighter t)
        {
            Cue("gun"); double dist = Hypot(t.X - from.X, t.Z - from.Z), T = dist / 40, err = .25 + dist * .02;
            double ax = t.X + t.MoveX * T + Rand(-err, err) - from.X, az = t.Z + t.MoveZ * T + Rand(-err, err) - from.Z, L = Hypot(ax, az);
            if (L == 0) L = 1;
            Shots.Add(new Shot { Team = from.Team, Source = from, X = from.X + ax / L * .95, Z = from.Z + az / L * .95, UX = ax / L, UZ = az / L, Left = from.Def.Range + 3, Far = from.Def.Range + 3 });
        }

        /// <summary>The ball strikes the first foe on its line (a dancer may slip it, a ghost lets it through; armour turns it anti times less) or drops past its reach.</summary>
        void UpdateShots(double dt)
        {
            for (int i = Shots.Count - 1; i >= 0; i--)
            {
                var p = Shots[i];
                double step = Math.Min(p.Left, 40 * dt), x0 = p.X, z0 = p.Z;
                var d = p.Source.Def;
                p.X += p.UX * step; p.Z += p.UZ * step; p.Left -= step;
                if (Map.Spires && Field.SpireAt(p.X, p.Z)) { Shots.RemoveAt(i); continue; } // the ball strikes a spire
                bool done = false;
                foreach (var u in alive[1 - p.Team])
                {
                    if (u.Dead || u.Def.Has("ethereal")) continue;
                    double ox = u.X - x0, oz = u.Z - z0, along = ox * p.UX + oz * p.UZ;
                    if (along < -u.R || along > step + u.R) continue;
                    if (Math.Abs(ox * p.UZ - oz * p.UX) > u.R + .15 || u.Dodged()) continue;
                    u.Hurt(d.Damage * (u.Def.Stats.ContainsKey("armor") ? d.Stat("anti") : 1) * Rand(.9, 1.1), p.UX, p.UZ, d.Stat("knock"), .5, true, p.Source);
                    done = true; Cue("clack");
                    break;
                }
                if (done || p.Left <= 0) Shots.RemoveAt(i);
            }
        }

        void UpdateArrows(double dt)
        {
            wardens.Clear();
            foreach (var u in Fighters) if (u.Def.Stats.ContainsKey("bulwark") && !u.Dead && !u.Removed && !u.Under && !(u.SleepT > 0) && !(u.Net > 0) && !(u.FrogT > 0) && !(u.IceT > 0) && !(u.StoneT > 0)) wardens.Add(u);
            for (int i = Arrows.Count - 1; i >= 0; i--)
            {
                var p = Arrows[i];
                p.Time += dt;
                if (wardens.Count > 0 && p.Progress > .15 && BulwarkCatch(p, wardens)) { Arrows.RemoveAt(i); continue; }
                if (Map.Spires && Field.SpKinds.Contains(p.Kind)) // a light missile passing a spire below its top breaks on the rock
                {
                    double s = p.Progress, px = p.SX + (p.TX - p.SX) * s, pz = p.SZ + (p.TZ - p.SZ) * s, py = p.SY * (1 - s) + p.Peak * 4 * s * (1 - s);
                    if (py <= Field.SpH && Field.SpireAt(px, pz)) { Arrows.RemoveAt(i); continue; }
                }
                if (p.Time < p.T) continue;
                Arrows.RemoveAt(i);
                if (p.Kind == "boulder") { LandBoulder(p); continue; }
                if (p.Kind == "axe") { LandAxe(p); continue; }
                if (p.Kind == "fire")
                {
                    // the ball of fire lands on a foe (a shot: armour turns the hit) and sets him alight; on the ground it just flares
                    Fighter fh = null; double fd = 1e9;
                    foreach (var u in alive[1 - p.Team])
                    {
                        if (u.Dead) continue;
                        double dd = Hypot(u.X - p.TX, u.Z - p.TZ);
                        if (dd < u.R + .5 && dd < fd) { fd = dd; fh = u; }
                    }
                    if (fh != null)
                    {
                        double sx = p.TX - p.SX;
                        Cue("clack"); fh.Hurt(p.Damage * Rand(.85, 1.15), sx != 0 ? sx : .01, p.TZ - p.SZ, .6, .1, true, p.Source);
                        if (!fh.Dead) fh.Ignite(p.Source, 0);
                    }
                    if (p.Source.Def.Stats.ContainsKey("flameMend")) WarmBurst(p.Source, p.TX, p.TZ);
                    continue;
                }
                if (p.Kind == "ice")
                {
                    // the shard strikes the foe it lands on (a shot) and frosts it; a ghost lets it through, a dancer may slip it
                    Fighter ih = null; double id0 = 1e9;
                    foreach (var u in alive[1 - p.Team])
                    {
                        if (u.Dead || u.Def.Has("ethereal")) continue;
                        double dd = Hypot(u.X - p.TX, u.Z - p.TZ);
                        if (dd < u.R + .4 && dd < id0) { id0 = dd; ih = u; }
                    }
                    if (ih != null && !ih.Dodged())
                    {
                        double sx = p.TX - p.SX;
                        Cue("clack"); ih.Hurt(p.Damage * Rand(.85, 1.15), sx != 0 ? sx : .01, p.TZ - p.SZ, .2, 0, true, p.Source);
                        if (!ih.Dead) { if (p.Source.Def.Stats.ContainsKey("shrT")) ih.ShrinkOn(p.Source); else ih.Frost(p.Source); }
                    }
                    continue;
                }
                if (p.Kind == "shard")
                {
                    // the shard strikes the foe it lands on (a shot) and sticks in him; a ghost lets it through, a dancer may slip it
                    Fighter hh = null; double hd0 = 1e9;
                    foreach (var u in alive[1 - p.Team])
                    {
                        if (u.Dead || u.Def.Has("ethereal")) continue;
                        double dd = Hypot(u.X - p.TX, u.Z - p.TZ);
                        if (dd < u.R + .4 && dd < hd0) { hd0 = dd; hh = u; }
                    }
                    if (hh != null && !hh.Dodged())
                    {
                        double sx = p.TX - p.SX; Cue("clack"); hh.Hurt(p.Damage * Rand(.85, 1.15), sx != 0 ? sx : .01, p.TZ - p.SZ, .15, 0, true, p.Source);
                        if (!hh.Dead && !hh.Removed && !hh.Def.Has("decoy")) StickShard(hh, p.Source);
                    }
                    continue;
                }
                if (p.Kind == "seed")
                {
                    // the seed strikes the foe it lands on (a shot); a ghost lets it through, a dancer may slip it
                    Fighter sh0 = null; double sd0 = 1e9;
                    foreach (var u in alive[1 - p.Team])
                    {
                        if (u.Dead || u.Def.Has("ethereal")) continue;
                        double dd = Hypot(u.X - p.TX, u.Z - p.TZ);
                        if (dd < u.R + .4 && dd < sd0) { sd0 = dd; sh0 = u; }
                    }
                    if (sh0 != null && !sh0.Dodged()) { double sx = p.TX - p.SX; Cue("clack"); sh0.Hurt(p.Damage * Rand(.85, 1.15), sx != 0 ? sx : .01, p.TZ - p.SZ, .15, 0, true, p.Source); }
                    continue;
                }
                if (p.Kind == "dart")
                {
                    // the dart pricks the foe it lands on (a shot) and poisons it; a ghost lets it through, a dancer may slip it
                    Fighter dh = null; double dd0 = 1e9;
                    foreach (var u in alive[1 - p.Team])
                    {
                        if (u.Dead || u.Def.Has("ethereal")) continue;
                        double dd = Hypot(u.X - p.TX, u.Z - p.TZ);
                        if (dd < u.R + .4 && dd < dd0) { dd0 = dd; dh = u; }
                    }
                    if (dh != null && !dh.Dodged())
                    {
                        double sx = p.TX - p.SX;
                        Cue("clack"); dh.Hurt(p.Damage * Rand(.85, 1.15), sx != 0 ? sx : .01, p.TZ - p.SZ, .2, 0, true, p.Source);
                        if (!dh.Dead && p.Source.Def.Stats.ContainsKey("venom")) dh.Envenom(p.Source);
                        if (!dh.Dead && p.Source.Def.Stats.ContainsKey("acid")) dh.AcidOn(p.Source);
                    }
                    continue;
                }
                if (p.Kind == "trap")
                {
                    // a trap stays set where it lands (in the sea it is lost)
                    if (OnGround(p.TX, p.TZ)) Cue("clank");
                    if (OnGround(p.TX, p.TZ)) Traps.Add(new Trap { Team = p.Team, Src = p.Source, X = p.TX, Z = p.TZ, T = 30 });
                    continue;
                }
                if (p.Kind == "glob")
                {
                    // the glob splats where it lands: a little harm round it, and on land (while fewer than lobMax of hers are about) a slimelet pops out
                    if (!OnGround(p.TX, p.TZ)) continue;
                    foreach (var u in alive[1 - p.Team].ToList())
                    {
                        if (u.Dead) continue;
                        double dx = u.X - p.TX, dz = u.Z - p.TZ;
                        if (dx * dx + dz * dz < (p.Aoe + u.R) * (p.Aoe + u.R)) u.Hurt(p.Damage * Rand(.85, 1.15), dx != 0 ? dx : .01, dz, .5, 0, true, p.Source);
                    }
                    Cue("pop"); Show("goo", p.TX, 0, p.TZ, p.Aoe, by: p.Source); var s0 = p.Source;
                    if (Fighters.Count(a => a.Master == s0 && !a.Dead && !a.Removed) < s0.Def.Stat("lobMax"))
                    {
                        var g = Add(new Placement("slimelet", p.Team, p.TX, p.TZ));
                        g.Master = s0; g.Face = Math.Atan2(p.TX - p.SX, p.TZ - p.SZ); g.VY = 3; g.Comes = Coming.Blob;
                    }
                    continue;
                }
                if (p.Kind == "spore")
                {
                    // the ball bursts where it lands: a little harm round it, then a spore cloud for dur s (in the sea it is lost)
                    if (!OnGround(p.TX, p.TZ)) continue;
                    foreach (var u in alive[1 - p.Team].ToList())
                    {
                        if (u.Dead) continue;
                        double dx = u.X - p.TX, dz = u.Z - p.TZ;
                        if (dx * dx + dz * dz < (p.Aoe + u.R) * (p.Aoe + u.R)) u.Hurt(p.Damage * Rand(.85, 1.15), dx != 0 ? dx : .01, dz, .4, 0, true, p.Source);
                    }
                    Cue("spore"); Clouds.Add(new Cloud { Team = p.Team, Src = p.Source, X = p.TX, Z = p.TZ, R = p.Aoe, T = p.Dur });
                    continue;
                }
                if (p.Kind == "hive")
                {
                    // the hive bursts where it lands (in the sea it is lost): a swarm for dur s
                    if (OnGround(p.TX, p.TZ)) Cue("hum");
                    if (OnGround(p.TX, p.TZ)) Swarms.Add(new Swarm { Team = p.Team, Source = p.Source, X = p.TX, Z = p.TZ, R = p.Aoe, T = p.Dur, Dps = p.Damage });
                    continue;
                }
                if (p.Kind == "net")
                {
                    // the net falls over every foe within aoe: tangled for dur s (a beast tears it in half the time, a rider loses its run-up)
                    if (!OnGround(p.TX, p.TZ)) continue;
                    int caught = 0;
                    foreach (var u in alive[1 - p.Team].ToList())
                    {
                        if (u.Dead || Sq(u.X - p.TX, u.Z - p.TZ) > (p.Aoe + u.R) * (p.Aoe + u.R)) continue;
                        caught++;
                        double T = p.Dur * (u.Def.Id == "beast" || u.Def.Id == "mammoth" || u.Def.Id == "sandworm" ? .5 : 1);
                        double dx = u.X - p.TX;
                        u.Hurt(p.Damage, dx != 0 ? dx : .01, u.Z - p.TZ, 0, 0, true, p.Source);
                        if (!(u.Net > T)) u.Net = T;
                        if (u.Def.Id == "rider") u.LoseRunUp();
                    }
                    if (caught > 0) Cue("net"); HoldBreath(caught, 3, .05); if (caught >= 4) Say($"Улов: {caught}!", p.Team, 2); if (p.Team == 0 && caught > Tally.Net) Tally.Net = caught; // medal «Богатый улов»
                    continue;
                }
                // volley: full damage to the one it lands on, 40% to everyone around; all but braced shields get pinned
                var foes = alive[1 - p.Team];
                Fighter hit = null; double hd = 1e9;
                foreach (var u in foes)
                {
                    if (u.Dead) continue;
                    double dd = Hypot(u.X - p.TX, u.Z - p.TZ);
                    if (dd < u.R + .45 && dd < hd) { hd = dd; hit = u; }
                }
                if (hit == null) continue;
                bool slip = hit.Dodged(); // a dancer slips the arrow meant for her (the rest of the volley still lands)
                foreach (var u in foes.ToList())
                {
                    bool side = u != hit;
                    if (u.Dead || (side && Hypot(u.X - p.TX, u.Z - p.TZ) > p.Aoe + u.R) || (!side && slip)) continue;
                    u.Hurt(p.Damage * (side ? .4 : 1) * Rand(.85, 1.15),
                        side ? u.X - p.TX : p.TX - p.SX, side ? u.Z - p.TZ : p.TZ - p.SZ,
                        side ? .6 : 1.2, side ? .1 : .3, true, p.Source);
                    if (!u.Braced && !u.Def.Has("ethereal")) u.Slow = Math.Max(u.Slow, p.Pin);
                }
                Cue("clack"); if (p.Fire && !slip && !hit.Dead && hit.Def.Race != "drake") hit.Ignite(p.Source, 0, Field.BrFx); // a fire arrow sets him alight
            }
            foreach (var tr in Traps) tr.T -= dt; // a set trap rusts away after 30 s
        }

        /// <summary>
        /// A hand axe strikes the foe it lands on (armour turns it like an arrow), then bounces into the nearest other foe
        /// within bounceR m with bounceF of the damage; one that lands on nobody is lost.
        /// </summary>
        void LandAxe(Arrow p)
        {
            var foes = alive[1 - p.Team];
            Fighter hit = null; double hd = 1e9;
            foreach (var u in foes)
            {
                if (u.Dead || u == p.Skip) continue;
                double dd = Hypot(u.X - p.TX, u.Z - p.TZ);
                if (dd < u.R + .5 && dd < hd) { hd = dd; hit = u; }
            }
            if (hit == null || hit.Dodged()) return;
            Cue("clack"); double sx = p.TX - p.SX;
            hit.Hurt(p.Damage * Rand(.85, 1.15), sx != 0 ? sx : .01, p.TZ - p.SZ, 1.2, .2, true, p.Source);
            if (p.Bounce <= 0) return;
            var sd = p.Source.Def;
            Fighter nx = null; double nd = sd.Stat("bounceR", 4); nd *= nd;
            foreach (var u in foes)
            {
                if (u.Dead || u == hit) continue;
                double dd = Sq(u.X - hit.X, u.Z - hit.Z);
                if (dd < nd) { nd = dd; nx = u; }
            }
            if (nx == null) return;
            double L = Math.Sqrt(nd), T = Math.Max(.15, L / 15);
            Arrows.Add(new Arrow
            {
                Team = p.Team, Source = p.Source, SX = hit.X, SZ = hit.Z, SY = 1.3, TX = nx.X + nx.MoveX * T, TZ = nx.Z + nx.MoveZ * T, T = T, Kind = "axe",
                Peak = L * .15 + .4, Damage = p.Damage * sd.Stat("bounceF", .7), Bounce = p.Bounce - 1, Skip = hit,
            });
        }

        /// <summary>A hook is out on this fighter (two hooks never go for one victim).</summary>
        internal bool HookOn(Fighter u) => Hooks.Exists(h => h.Target == u);

        internal void ThrowHook(Fighter from, Fighter t)
        {
            Cue("whip"); from.HookOut = true;
            Hooks.Add(new Hook { Source = from, Target = t, T = Math.Max(.15, Hypot(t.X - from.X, t.Z - from.Z) / 24), X = from.X, Y = 1.3, Z = from.Z });
        }

        /// <summary>The hook flies out homing on the victim (phase 0), drags it through the air (1), reels back in (2).</summary>
        void UpdateHooks(double dt)
        {
            for (int i = Hooks.Count - 1; i >= 0; i--)
            {
                var p = Hooks[i];
                var s = p.Source; var t = p.Target;
                p.Time += dt;
                if (s.Dead || s.Removed) { s.HookOut = false; Hooks.RemoveAt(i); continue; }
                double f = s.Face;
                double hx = s.X + Math.Cos(f) * .28 + Math.Sin(f) * .3, hy = s.Y + 1.2, hz = s.Z - Math.Sin(f) * .28 + Math.Cos(f) * .3;
                if (p.Phase == 0)
                {
                    if (t.Dead || t.Removed || Hypot(t.X - s.X, t.Z - s.Z) > s.Def.Range + s.R + t.R + 2) { p.Phase = 2; p.Time = 0; }
                    else
                    {
                        double k = Math.Min(1, p.Time / p.T);
                        p.X = hx + (t.X - hx) * k; p.Y = hy + (t.Y + 1 - hy) * k + Math.Sin(k * Math.PI) * .7; p.Z = hz + (t.Z - hz) * k;
                        if (k >= 1) { p.Phase = HookLatch(s, t) ? 1 : 2; p.Time = 0; }
                    }
                }
                if (p.Phase == 1)
                {
                    if (t.Removed || p.Time > 1.3 || (p.Time > .12 && t.Y <= .001)) { p.Phase = 2; p.Time = 0; }
                    else { p.X = t.X; p.Y = t.Y + 1; p.Z = t.Z; }
                }
                if (p.Phase == 2)
                {
                    if (p.Time > .25) { s.HookOut = false; Hooks.RemoveAt(i); continue; }
                    double k = Math.Min(1, dt * 14);
                    p.X += (hx - p.X) * k; p.Y += (hy - p.Y) * k; p.Z += (hz - p.Z) * k;
                }
                p.HX = hx; p.HY = hy; p.HZ = hz;
            }
        }

        /// <summary>The hook bites, then throws the victim to land just in front of the hooker (never into the sea); heavy beasts only get bitten.</summary>
        bool HookLatch(Fighter s, Fighter t)
        {
            double dx = s.X - t.X, dz = s.Z - t.Z, dist = Hypot(dx, dz); if (dist == 0) dist = .01; Cue("clank");
            dx /= dist; dz /= dist;
            t.Hurt(s.Def.Damage * Rand(.85, 1.15), dx, dz, 0, 0, false, s);
            if (t.Dead || t.Def.Id == "beast" || t.Def.Id == "mammoth" || t.Def.Id == "sandworm" || t.Def.Id == "dragon") return false;
            double D = Math.Max(0, dist - s.R - t.R - 1.4) * (t.Braced ? .5 : 1), vy = Math.Min(8, Math.Max(4, 3.5 + D * .4));
            double a = Math.Exp(-.3 * 2 * vy / 24), air = (1 - a) / .3, kk = D / (air + a / 6);
            for (double f = D, f0 = Math.Max(0, kk * air - .6); f >= f0; f -= .3)
                if (!OnGround(t.X + dx * f, t.Z + dz * f)) return false;
            t.KX = dx * kk; t.KZ = dz * kk; t.VY = vy; t.Wake = 1; Cue("whoosh");
            return true;
        }

        /// <summary>The chief's war cry: every close foe is hurt and thrown straight away from him, harder the closer.</summary>
        internal void Roar(Fighter u, List<Fighter> near)
        {
            Cue("horn"); Cue("stomp"); Show("roar", u, u.Def.Stat("roarR")); if (near.Count >= 4) Say("Рёв Вождя!", u.Team, 2); HoldBreath(1, 1, .06); var d = u.Def;
            double R0 = d.Stat("roarR");
            u.Attacking = .7;
            foreach (var f in near)
            {
                double dx = f.X - u.X, dz = f.Z - u.Z, dd = Hypot(dx, dz); if (dd == 0) dd = .01;
                double k = 1.25 - .5 * Math.Min(1, dd / R0);
                f.Hurt(d.Stat("roarDmg") * Rand(.85, 1.15), dx, dz, d.Stat("roarKnock") * k, d.Stat("roarLift") * k * Rand(.8, 1.2), false, u);
            }
        }

        /// <summary>A ballista's bolt: flat and fast along the line to the target and on past it (the prototype's shootBolt).</summary>
        internal void ShootBolt(Fighter from, Fighter t)
        {
            Cue("bolt"); double dx = t.X - from.X, dz = t.Z - from.Z, L = Hypot(dx, dz); if (L == 0) L = 1;
            var d = from.Def;
            Bolts.Add(new Bolt
            {
                Team = from.Team, Source = from, X = from.X + dx / L * 1.2, Z = from.Z + dz / L * 1.2, UX = dx / L, UZ = dz / L,
                Left = d.Range + 5, Damage = d.Damage, Anti = d.Stat("anti", 1), Max = (int)d.Stat("pierce", 5), Fall = d.Stat("fall", .8),
            });
        }

        /// <summary>Every foe the bolt touches is hit, weaker after each, shields harder (armour does not help); it stops after Max.</summary>
        void UpdateBolts(double dt)
        {
            for (int i = Bolts.Count - 1; i >= 0; i--)
            {
                var p = Bolts[i];
                double step = Math.Min(p.Left, 34 * dt), x0 = p.X, z0 = p.Z;
                p.X += p.UX * step; p.Z += p.UZ * step; p.Left -= step;
                if (Map.Spires && Field.SpireAt(p.X, p.Z)) { Bolts.RemoveAt(i); continue; } // the bolt breaks on a spire
                bool done = false;
                foreach (var u in alive[1 - p.Team].ToList())
                {
                    if (u.Dead || p.Hit.Contains(u)) continue;
                    double ox = u.X - x0, oz = u.Z - z0, along = ox * p.UX + oz * p.UZ;
                    if (along < -u.R || along > step + u.R) continue;
                    if (Math.Abs(ox * p.UZ - oz * p.UX) > u.R + .3) continue;
                    u.Hurt(p.Damage * Math.Pow(p.Fall, p.N) * (u.Def.Stats.ContainsKey("armor") ? p.Anti : 1) * Rand(.9, 1.1), p.UX, p.UZ, 3.5, .3, false, p.Source);
                    p.Hit.Add(u); p.N++; if (p.N == 1) Cue("crack"); if (p.N == 4) Say("Навылет четверых!", p.Team, 2);
                    if (p.Team == 0 && p.N > Tally.Pierce) Tally.Pierce = p.N; // the most foes one blue bolt went through (medal «Страйк»)
                    if (p.N >= p.Max) { done = true; break; }
                }
                if (done || p.Left <= 0) Bolts.RemoveAt(i);
            }
        }

        /// <summary>The hammer lands: the nearest foes (up to cleave) in a short arc in front, armour ignored, a shield's stance broken.</summary>
        internal void Smash(Fighter u)
        {
            Cue("smash"); Show("slam", u.X + Math.Sin(u.Face) * (u.R + 1.1), u.Y, u.Z + Math.Cos(u.Face) * (u.R + 1.1), 1.3); var d = u.Def;
            double fx = Math.Sin(u.Face), fz = Math.Cos(u.Face);
            var hits = new List<(double dd, Fighter v, double dx, double dz)>();
            foreach (var v in alive[1 - u.Team])
            {
                if (v.Dead) continue;
                double dx = v.X - u.X, dz = v.Z - u.Z, dd = Hypot(dx, dz); if (dd == 0) dd = .01;
                if (dd > d.Range + u.R + v.R + .4 || (dx * fx + dz * fz) / dd < .4) continue;
                hits.Add((dd, v, dx, dz));
            }
            hits.Sort((a, b) => a.dd.CompareTo(b.dd)); // the prototype's sort is stable too
            int n = Math.Min(hits.Count, (int)d.Stat("cleave")); HoldBreath(hits.Count, 2, .04);
            for (int i = 0; i < n; i++)
            {
                var (_, v, dx, dz) = hits[i];
                if (v.Def.Has("brace")) { Cue("crack"); v.Unbrace = d.Stat("breakT"); v.Daze = .2; }
                v.Hurt(d.Damage * (i > 0 ? .75 : 1) * Rand(.85, 1.15), dx, dz, d.Stat("knock"), 1.5, false, u);
            }
        }

        /// <summary>A boulder hurts every foe where it lands, less towards the edge, and throws them (armour helps).</summary>
        void LandBoulder(Arrow p)
        {
            Cue("thud"); int hits = 0; foreach (var u in alive[1 - p.Team].ToList())
            {
                if (u.Dead) continue;
                double dx = u.X - p.TX, dz = u.Z - p.TZ, dd = Hypot(dx, dz);
                if (dd < p.Aoe + u.R)
                {
                    double f = 1 - dd / (p.Aoe + u.R) * .6;
                    u.Hurt(p.Damage * f, dx != 0 ? dx : Rand(-1, 1), dz != 0 ? dz : Rand(-1, 1), 9 * f, 8 * f, true, p.Source); HoldBreath(++hits, 3, .05);
                }
            }
            if (OnGround(p.TX, p.TZ)) { Rand(-.6, .6); Rand(-.6, .6); } // the dust of the landing takes the same two draws as in the prototype
        }

        internal static double Hypot(double x, double z) => Math.Sqrt(x * x + z * z);
    }

    /// <summary>A hooker's hook: where it is (X, Y, Z), the hand it hangs from (HX, HY, HZ), and its phase.</summary>
    public sealed class Hook
    {
        public Fighter Source, Target;
        public int Phase;
        public double T, Time, X, Y, Z, HX, HY, HZ;
    }

    /// <summary>A ballista bolt in flight.</summary>
    public sealed class Bolt
    {
        public int Team, N, Max;
        public Fighter Source;
        public double X, Z, UX, UZ, Left, Damage, Anti, Fall;
        public readonly List<Fighter> Hit = new List<Fighter>();
    }

    /// <summary>An arrow or a boulder in flight: it lands where the target was going to be, give or take the aim.</summary>
    public sealed class Arrow
    {
        public int Team;
        public Fighter Source;
        /// <summary>arrow, boulder, hive, net, axe or fire.</summary>
        public string Kind;
        public bool Boulder => Kind == "boulder";
        public double SX, SY, SZ, TX, TZ, T, Time, Damage, Aoe, Pin, Peak, Dur;
        /// <summary>A fire arrow loosed by a brazier of «Жаровни».</summary>
        public bool Fire;
        /// <summary>An axe: bounces left, and the foe it bounced off (it does not come back to him).</summary>
        public int Bounce;
        public Fighter Skip;
        /// <summary>0 at the bow, 1 where it lands (for drawing).</summary>
        public double Progress => Math.Min(1, Time / T);
    }

    /// <summary>A fighter hurled by a heaver: from (X0, Y0, Z0) to (X1, 0, Z1) in T s, H m high at the top.</summary>
    public sealed class HeaveArc
    {
        public double X0, Y0, Z0, X1, Z1, T, Time, H;
        public Fighter By;
        /// <summary>Pulled out by a winchman (lands softly and drinks) rather than hurled by a heaver.</summary>
        public bool Resc;
        /// <summary>Flung by a mushroom of «Прыгучие грибы»: a soft landing.</summary>
        public bool Pad;
        /// <summary>Thrown by a whirlwind of «Смерчи»: dropped hard, stunned.</summary>
        public bool Tw;
        /// <summary>A remora leaping onto her host's back.</summary>
        public bool Ride;
        public double Progress => Math.Min(1, Time / T);
    }

    /// <summary>A fighter on the field (the prototype's Unit, without the drawing).</summary>
    public sealed class Fighter
    {
        readonly Battle b;
        /// <summary>How deep the water is where he stands, for the drawing.</summary>
        internal double WaterHere => b.WaterAt(X, Z, out _);
        /// <summary>The nearest fighters of either army, for the drawing: no farther than so many metres; how many there are of them (the array is filled from its start).</summary>
        internal int Beside(Fighter[] into, double far)
        {
            int n = 0; Array.Clear(into, 0, into.Length); double Off(Fighter o) => (o.X - X) * (o.X - X) + (o.Z - Z) * (o.Z - Z);
            foreach (var o in b.Fighters)
            {
                if (o == this || o.Dead || o.Under || o.Hidden || o.Inside != null) continue; double d = Off(o); if (d > far * far) continue;
                int at = n < into.Length ? n++ : into.Length; while (at > 0 && Off(into[at - 1]) > d) { if (at < into.Length) into[at] = into[at - 1]; at--; } if (at < into.Length) into[at] = o;
            }
            return n;
        }
        /// <summary>What is about to come down by him, for the drawing: a falling star, or a boulder, a bomb, a hive or a net of the other army. Where it is now, in how many seconds it lands, and how near to him, 1 under it and 0 far from it.</summary>
        internal double Overhead(out double x, out double y, out double z, out double left)
        {
            double near = 0; x = y = z = 0; left = 9; if (Under || Inside != null) return 0;
            double Near(double tx, double tz, double wide) { double d = Math.Sqrt((tx - X) * (tx - X) + (tz - Z) * (tz - Z)) - R - wide; return d <= 0 ? 1 : Math.Max(0, 1 - d / 3); }
            for (int i = 0; i < b.stars.Count; i++)
            {
                var s = b.stars[i]; double l = s.Th - b.Time, n = Near(s.X, s.Z, Field.StarR * .9); if (n <= 0 || l >= left || l < 0) continue;
                near = n; left = l; double h = Math.Min(l, .8) * 26; x = s.X - h * .32; y = h + .4; z = s.Z - h * .18; // as Fixtures draws it
            }
            for (int i = 0; i < b.Arrows.Count; i++)
            {
                var a = b.Arrows[i]; if (a.Team == Team || a.Kind != "boulder" && a.Kind != "bomb" && a.Kind != "hive" && a.Kind != "net") continue; double k = a.Progress, l = a.T - a.Time, n = Near(a.TX, a.TZ, Math.Max(.5, a.Aoe * .8)); if (n <= 0 || l >= left) continue;
                near = n; left = l; x = a.SX + (a.TX - a.SX) * k; y = a.SY * (1 - k) + a.Peak * 4 * k * (1 - k); z = a.SZ + (a.TZ - a.SZ) * k;
            }
            return near;
        }
        /// <summary>How high the water's face lies where he is.</summary>
        internal double WaterTop { get { b.WaterAt(X, Z, out double top); return top; } }
        /// <summary>He stands in the river of lava.</summary>
        internal bool LavaHere => Battle.Map.InLava(X, Z);
        /// <summary>How deep he sticks in quicksand here, the heavier the deeper; 0 where there is none.</summary>
        internal double MireHere => Battle.Map.InQuick(X, Z) ? Math.Min(.22 + .13 * Math.Max(0, Mass - .6), .7) : 0;
        /// <summary>The fighter's card; a werewolf's becomes his wolf form once he turns.</summary>
        public UnitDef Def { get; internal set; }
        /// <summary>The side he fights for now (a siren's charm changes it for a while; HomeTeam is his own).</summary>
        public int Team { get; internal set; }
        /// <summary>Charmed by a siren: his own side, seconds left and the siren.</summary>
        public int? Team0;
        public double CharmT;
        public Fighter CharmBy;
        public int HomeTeam => Team0 ?? Team;
        double? songT;
        public double X, Z, Y, KX, KZ, VY, MoveX, MoveZ, Face;
        public double Hp, MaxHp, R, Mass;
        public double Cd, Speed, Wake, Retarget, Slow, Unbrace, Beat, Daze;
        public bool HookOut, Slipped;
        /// <summary>Seconds left tangled in a net: no step, blows at half speed.</summary>
        public double Net;
        /// <summary>Seconds left put off its stroke by a falcon (only for drawing feathers).</summary>
        public double Blind;
        /// <summary>A hound's houndsman.</summary>
        public Fighter Master;
        /// <summary>A chief's war cry: seconds to the next one.</summary>
        double roarT = 2.5;
        /// <summary>A rider: metres of run-up, seconds of melee before wheeling away, of the wheel-away, of rearing; foes boxing him in.</summary>
        public double Run, Rc, Peel, Rear;
        int boxed, peelS, flank;
        double flankT;
        double? rpx, rpz;
        /// <summary>A horse archer's wind for riding away from the infantry.</summary>
        double? kiteT;
        /// <summary>Seconds into a hammer swing, -1 when not swinging.</summary>
        public double Swing = -1;
        /// <summary>Within a drummer's aura this step.</summary>
        public bool Haste;
        /// <summary>Share of harm a banner near him takes off this step.</summary>
        public double Guard;
        /// <summary>The shaman whose bloodlust is on him this step: blows he lands hand to hand heal him by lust of their harm.</summary>
        public Fighter Lust;
        /// <summary>An orc brute below rage of his health: blows rageCd times as often, steps rageSpd times as fast, to the end.</summary>
        public bool Raged;
        /// <summary>Flying through the air, hurled by a heaver.</summary>
        public HeaveArc Arc;
        /// <summary>Time in the lava toward its next burn; time in the spring toward its next heal.</summary>
        internal double LavaK, PadC, TwC, CrysK, BlzC, PpC, PpW;
        /// <summary>Thrown down by a quake of «Дрожь земли» (QkSd: which way he fell, for drawing).</summary>
        public double QkT, QkSd;
        internal bool GvDone, FtV;
        /// <summary>Under the order «Стоять» now; and whether it was given at the start.</summary>
        public bool Hold, Held0;
        /// <summary>The health multiplier it was placed with (1 for most).</summary>
        public double Boost = 1;
        double holdChk;
        internal double VtT = -1, PtT = -1;
        internal (double dot, double dur)? BurnFx;

        /// <summary>Knee-deep in the tide of «Прилив», and the water high.</summary>
        internal bool InTide() => Battle.Map.Tide && Math.Abs(Z) < Field.TdW && !Def.Has("fly") && Y < .3 && !Under && Inside == null && Field.TideLv(b.Time) >= .5;
        double TideSpd() => InTide() ? (Def.Race == "sea" ? Field.TdSeaSpd : Field.TdSlow) : 1;
        double TideDmg() => InTide() ? (Def.Race == "sea" ? Field.TdSeaDmg : Field.TdDmg) : 1;
        /// <summary>Chilled in the blizzard, with no friend beside him (drawn shivering).</summary>
        public bool Cold;
        /// <summary>Fell into a pit of «Волчьи ямы» (drawn sunk in it).</summary>
        public bool InPit;
        double? hvW;
        /// <summary>The one he fights in single combat (a duelist and the foe he called out), and its seconds left.</summary>
        public Fighter DuelW;
        public double DuelL;
        double? duelC;
        /// <summary>On fire: seconds left and harm a second (armour does not help); the one who set it.</summary>
        public double BurnT, BurnRate;
        public Fighter BurnBy;
        double burnK;
        int? burnGen;
        bool spread;
        /// <summary>A devourer: foes devoured (each makes his blow stronger), up to feasts.</summary>
        public int Feast;
        double? swW, flW;
        double lendC;
        /// <summary>Seconds since he fell (a body lies 9 s, sinking from the 6th); raised by a dawn-maiden, or a revived one.</summary>
        public double DeadT;
        public bool Raised, Revived;
        /// <summary>A skeleton that has stood up again (or was crushed); the skeleton bones rose from; a necromancer's raise timer.</summary>
        public bool Rose;
        public Fighter From;
        internal double? RaiseT;
        /// <summary>The foe who struck him last.</summary>
        public Fighter LastBy;
        /// <summary>Cursed by a black knight he finished: blows at CurseK of his pace, steps at CurseS of his speed.</summary>
        public double CurseK = 1, CurseS = 1;
        /// <summary>A reaper's souls gathered.</summary>
        public int Souls;
        double pestC;
        /// <summary>A miner underground: out of sight and reach (not in Alive), tunnelling to his mark.</summary>
        public bool Under;
        bool dug;
        double digT;
        Fighter dmark;
        double? ventW, fgW;
        /// <summary>Reforged by a smith: his blows strike ForgeK times as hard.</summary>
        public double ForgeK = 1;
        bool forged;
        double rsC;
        /// <summary>Pulled out of the fight once by a winchman.</summary>
        public bool Rescued;
        internal double? RvT;
        /// <summary>Asleep (no step, no blow; a blow or a shot wakes him and lands twice as hard); held by roots.</summary>
        public double SleepT, RootT;
        /// <summary>How he came into the battle after it had begun (only drawn).</summary>
        public Coming Comes;
        /// <summary>Till when it is a trap that holds him, not roots (only drawn).</summary>
        public double SnaredTill = -9;
        /// <summary>Sand folk: a mirage's life left; a whirl turning; a sandworm's captive (and the one he holds); a genie's wish; a dust veil; a sun priest's heat and a faint.</summary>
        public double Life, SpinT, InT, WishT, VeilT, SunT;
        public Fighter Inside, Gulp, Hot;
        internal double? MirT;
        double? gulpW, veilW;
        double veilOn, htE;
        int htN, wishUsed;
        /// <summary>Frost (seconds left, frosts in a row), frozen solid (seconds left, extra harm), a skater's glaze (seconds, knock, friction), in an ice hole (seconds left).</summary>
        public double FrostT, IceT, Brittle = 1, SlickT, SlickK = 1, SlickFr = 6, PlgT;
        public int FrostN;
        internal double wallFz;
        double plgX, plgZ, plgA, tiW;
        Fighter plgBy;
        double? wallW;
        double chk, side, sideS;
        double? cx0, cz0;
        /// <summary>Coughing in a spore cloud; befuddled by a dizzycap (and by whom); a death cap's poison (wait, harm, whose).</summary>
        public double Cough, ConfT, DoomT, DoomD;
        public Fighter ConfBy, DoomBy;
        /// <summary>Tinder smouldering on him: seconds left, harm a metre, harm a second, harm stored, where he was, whose.</summary>
        public double TdT;
        double tdK, tdI, tdA, tdX, tdZ;
        Fighter tdBy;
        double? fogCdT;
        public bool Sprouted;
        double? rootW;
        /// <summary>A harpist: seconds of her tune so far, and of rest before the next.</summary>
        public double LulT;
        double lulW;
        /// <summary>A sharp-eyed archer's mark and how many arrows in a row went at it.</summary>
        Fighter fcT;
        int fcN;
        internal double FcK = 1;
        /// <summary>Seconds of a dancer's last slip (for drawing).</summary>
        public double DodgeT;
        /// <summary>Poisoned by a darter: seconds left, doses (each venomDps a second), and whose venom.</summary>
        public double VenomT;
        public int VenomN;
        double venomK, venomDps;
        Fighter venomBy;
        /// <summary>A chameleon out of sight (foes look past him while they can); seconds until he fades again after a kill.</summary>
        public bool Hidden;
        bool cloaked;
        double hideT;
        /// <summary>Turned to stone by a basilisk: no step, no blow; takes half and is not budged.</summary>
        public double StoneT;
        double? gazeT;
        /// <summary>A varan's seconds of warming up.</summary>
        double wmT;
        /// <summary>A boa's captive in his coils, and the boa holding this one.</summary>
        public Fighter BcV, BcBy;
        double bcT, bcS, bcC;
        /// <summary>Held by a kraken's tentacles (while held by roots).</summary>
        public double GrabT;
        /// <summary>The kraken that last seized him (for drawing its tentacle).</summary>
        public Fighter GrabBy { get; private set; }
        double? grabW, waveT, vcT;
        /// <summary>A whirlpool priestess: seconds of her whirlpool left, and its middle.</summary>
        public double VxT, VX, VZ;
        double vxTk;
        /// <summary>A turtle in his shell (nothing gets through, he neither walks nor strikes), and his rest before the next time.</summary>
        public double InShT;
        double hidCd;
        /// <summary>A remora on her host's back, and the remora riding this one.</summary>
        public Fighter RideH, RidR;
        double ridC;
        /// <summary>Up where no blade reaches: hurled through the air, or riding on a friend's back.</summary>
        public bool Aloft => GumT > 0 || ClingTo != null || Arc != null || RideH != null;
        /// <summary>Disarmed by a gust: no blow, no shot.</summary>
        public double DisarmT;
        double airRun;
        double? dsT, rnT, snT;
        double fnC;
        /// <summary>Frightened: runs from Fearer, strikes no one. Bought off by a huckster: leaves the field when BribeT runs out.</summary>
        public double FearT, BribeT;
        /// <summary>Hushed by an owl: no spell, song, call or healing.</summary>
        public double SilT;
        /// <summary>A frog (an enchantress's hex), moonlit (shots pass through), fairy dust in his eyes (dzK odds a blow goes astray), shrunk (ShrS as tall, ShrK as strong).</summary>
        /// <summary>A slime has split; a jelly king is in the air; drops merged into this one and his blow's strength; shots stuck in the aspic.</summary>
        public bool Budded, Leaping;
        /// <summary>A paper copy cut by a snipper; a body already cut out; the plane she has out; a fortune's strength; the paper dragon's drums (x, z, dir x, dir z).</summary>
        public bool Paper, Copied;
        /// <summary>Candy folk: afloat in a gum bubble (and its height, who blew it, the fall's harm); the toffee on whose back she rides / the one on his; dared by a giant; inside a cake.</summary>
        public double GumT, GumH, GumFall, StickT, DareT, TortRu;
        public bool GumDrop;
        public Fighter GumBy, ClingTo, Clung, DareBy, TortBy, TortP;
        double? dareW; double pinD; bool tortDone;
        public Fighter ClungBy() { var v = Clung; return v != null && !v.Dead && !v.Removed && v.ClingTo == this ? v : null; }
        public Battle.Plane PlaneOut;
        public double FsT, FsK = 1;
        public double[][] SegP;
        List<double> trail;
        double? swpT, ftT; double wvP;
        internal double rgNext; bool rgQ;
        public int MrgL; public double MrgK;
        public List<double> JcS;
        double? lpT; double jcT, mrgCk;
        public double FrogT, MoonT, DzT, DzK, ShrT, ShrS = 1, ShrK = 1, ShrM = 1;
        /// <summary>Where he stood when the battle began (a fairy ring sends him back there).</summary>
        public double HomeX, HomeZ;
        /// <summary>Foes whose true names the whisperer knows.</summary>
        public HashSet<Fighter> NmSet;
        double? moonW, hexW, gateT;
        /// <summary>A sunflower that put down roots: shoots plantK times as often, cannot be pushed far, takes no step.</summary>
        public bool Rooted;
        double rtT, urT, sdT; int sdN; Fighter sdTg;
        double? prT;
        /// <summary>A bamboo man's joints grown.</summary>
        public int TallN;
        double tallT;
        /// <summary>Burrs hung on him by a burdock: how many, seconds left, who hung them.</summary>
        public int HchN;
        public double HchT;
        internal Fighter hchBy; internal UnitDef hchD; double hchSp, hchAcc;
        /// <summary>A nettle's rash: while it itches, his own blows burn him for RhK of the harm.</summary>
        public double RhT;
        internal double rhK; internal Fighter rhBy;
        internal double? bdT;
        /// <summary>Time slowed by a clock-giant's bell: he lives at LagK of the speed for LagT s, then cannot be slowed again for a while.</summary>
        public double LagT, LagK = 1, lagDur, lagImm;
        /// <summary>A wind-up soldier's spring (1 wound, 0 run down) and his rewinding.</summary>
        public double Spr = 1, RwT, SprK, SprV = 1; // SprK 0 counts as 1 (the prototype's `sprK || 1`)
        /// <summary>Health noted every half second (the last 3.5 s), for the clockmaker.</summary>
        public readonly List<double> HpH = new List<double>();
        internal double? turnT;
        double? bellT;
        public double BellA;
        /// <summary>The alarm clock ticking on him.</summary>
        public Battle.Alarm AlarmA;
        double alarmCdT;
        /// <summary>Crystal shards stuck in him, and seconds before they melt.</summary>
        public int ShN; public double ShT;
        /// <summary>The resonator's link he is in.</summary>
        public Battle.Link Lnk;
        internal double? lkT;
        /// <summary>A druse's grown crystals; gW counts down to their burst.</summary>
        public int gN; internal double gW, age; double gLast;
        /// <summary>Harm a pendulum is holding back, to come through over pendT s.</summary>
        public double PndS;
        double pndR, pndAcc;
        bool pndDrain;
        /// <summary>A star shield: harm it still soaks up, its full strength, seconds left.</summary>
        public double WardHp, WardMax, WardT;
        /// <summary>Seconds since he was last hurt counts down from 2.5.</summary>
        public double HitT;
        /// <summary>Joined into a stargazer's constellation for CnstT s.</summary>
        public Battle.Constellation CnstG;
        public double CnstT;
        /// <summary>A star spinner's thread runs to this friend.</summary>
        public Fighter ThrP;
        internal double thrT, thrK;
        /// <summary>A moon-keeper's moon: its angle round him.</summary>
        public double OrbA;
        double orbClk, cnstCdT;
        double? blT, wdT;
        Dictionary<Fighter, double> orbHit;
        int rfN;
        /// <summary>A spiked tail's sweep (for animation); a firetail's dart round her foe.</summary>
        public double TailA;
        double tailT, ftSd, trD;
        int ftSg;
        /// <summary>A werewolf who has turned; the pack leader's howl (for animation).</summary>
        public bool Shifted;
        public double HowlA;
        /// <summary>A skunk's stink: his friends within StinkR shy away at StinkP m/s.</summary>
        public double StinkT, StinkR, StinkP;
        /// <summary>A wolverine's count of foes crowding her beyond the first.</summary>
        public int CnN;
        double howlT;
        public Fighter Fearer;
        double? tossT, bbT;
        /// <summary>A queen's time to her next ant, and how many she hatched.</summary>
        internal double? BroodT;
        public int Hatched;
        /// <summary>A wasp's mark (seconds left, extra harm) and a sprayer's acid (doses, extra harm a dose).</summary>
        public double MarkT, MarkK, AcK;
        public int AcN;
        /// <summary>A beetle's horn rest; a cicada out of her old skin.</summary>
        double tsT;
        public bool Molted;
        double purse = -1;
        bool ejected;
        /// <summary>A card-sharp's last die: a six (a crushing blow) or a one (a fumble).</summary>
        bool dc6, dc1;
        bool skinUsed, selfStone;
        /// <summary>Hurled by a bouncer: he crashes down on his own side.</summary>
        internal Fighter Flung;
        double? flT;
        /// <summary>An avenger's grudge: a share of every hurt, all spent on his next blow.</summary>
        public double Grudge;
        public bool Dead, Removed, Fell;
        public Fighter Target, Near;
        /// <summary>Seconds since the last swing, shot or heal (for animation).</summary>
        public double Attacking { get => attacking; set { if (value > attacking + 1e-6) Blows++; attacking = value; } }
        double attacking;
        /// <summary>Blows, shots and spells so far (only for drawing: figure and effects take the same turn, down or across).</summary>
        public int Blows;
        /// <summary>What sets him apart from others of his kind (Kin): the place he was put on. For drawing only, the rules never read it.</summary>
        public int Seed;
        public double Dealt, Healed;
        public int Kills;

        internal Fighter(Battle battle, UnitDef def, int team, double x, double z)
        {
            b = battle; Def = def; Team = team; X = x; Z = z; HomeX = x; HomeZ = z;
            Hp = MaxHp = def.Hp; R = def.Radius; Mass = def.Mass;
            Face = team == 0 ? Math.PI : 0;
            // the same draws, in the same order, as the prototype's constructor (cd, phase, speed, wake, beat)
            Cd = b.Rand(.2, def.Cooldown);
            b.Rand(0, 6);
            Speed = def.Speed * b.Rand(.92, 1.08);
            Wake = b.Rand(0, .4);
            Beat = b.Rand(0, 1);
        }

        public bool Braced => Def.Has("brace") && !(Unbrace > 0);

        public double Hurt(double amount, double dx, double dz, double knock, double lift, bool ranged, Fighter src)
        {
            if (b.Peace) return 0;
            if (Dead || Under) return 0;
            if (Battle.Map.Hives && amount > 0 && !b.hvSting) b.HvHurt(this, amount); // a blow near a hive of «Пасека» angers it
            if (WishT > 0) return 0; // a genie's wish keeps him whole for a moment
            if (InShT > 0) return 0; // in his shell nothing gets through
            if (ranged && MoonT > 0) return 0; // moonlit, a shot or a stone passes through
            if (ranged && Def.Has("ethereal")) return 0; // a shot or a stone passes through a ghost
            if (FearT > 0 && Fearer != null) amount *= Fearer.Def.Stat("fearDmg", 1); // a blow in the back of one running in terror
            if (Def.Has("decoy")) { PopMirage(false); return 0; } // whatever touches a mirage bursts it, and nothing is hurt
            if (BcV != null && src != null && src != this && src != BcV && src.Team != Team && amount > 0 && !b.boaShield && BoaOk())
            {
                // the boa hides behind his captive
                b.boaShield = true;
                try { BcV.Hurt(amount * Def.Stat("coilK"), dx, dz, 0, 0, ranged, this); } finally { b.boaShield = false; }
                return 0;
            }
            // no one comes between two in a duel; the duelist strikes duelK times as hard in his
            if (src != null && src != this && ((DuelW != null && src != DuelW) || (src.DuelW != null && src.DuelW != this))) return 0;
            if (src != null && src.DuelW == this && src.Def.Stats.ContainsKey("duelK") && amount > 0) amount *= src.Def.Stat("duelK");
            if (ranged && !b.screening && src != null && src != this && src.Team != Team && amount > 0)
            {
                // a shot at one behind a screen strikes the screen
                var sc = ScreenOf(src);
                if (sc != null)
                {
                    double Ls = Battle.Hypot(sc.X - src.X, sc.Z - src.Z); if (Ls == 0) Ls = 1;
                    b.CueSeldom("screen"); b.screening = true; try { sc.Hurt(amount * sc.Def.Stat("screenK"), (sc.X - src.X) / Ls, (sc.Z - src.Z) / Ls, knock * .5, 0, true, src); } finally { b.screening = false; }
                    return 0;
                }
                if (Def.Stats.ContainsKey("screenK")) { double ox = src.X - X, oz = src.Z - Z, Lf = Battle.Hypot(ox, oz); if (Lf > .01 && ox * Math.Sin(Face) + oz * Math.Cos(Face) > Lf * .5) { amount *= Def.Stat("screenK"); knock *= .5; } }
            }
            if (src != null && src != this && src.DzT > 0 && src.Team != Team && amount > 0 && b.Rand(0, 1) < src.DzK) return 0; // a dazzled one's blow or shot goes astray
            if (ranged && Battle.Map.Bush.Length > 0 && !Def.Has("fly") && Y < .6 && amount > 0 && Battle.Map.InBush(X, Z)) amount *= Field.BushK; // a shot or a stone catches in the bushes
            if (MarkT > 0) amount *= 1 + MarkK; // a wasp's mark
            if (AcN > 0 && amount > 0) amount *= 1 + AcN * AcK; // armour eaten by a beetle's acid
            if (src != null && src.forged && src != this) amount *= src.ForgeK; // a weapon reforged by a smith
            if (ranged && Battle.Map.Hills.Length > 0 && src != null && src != this && amount > 0 && src.Def.Range > 3 && src.OnHill()) amount *= Field.HillDmg; // a shot from a hill
            if (Battle.Map.Tide && src != null && src != this && amount > 0) amount *= src.TideDmg(); // a blow or a shot from the tide water
            if (RideH != null && Def.Stats.ContainsKey("rideDR")) amount *= Def.Stat("rideDR"); // a remora on her host's back is half hidden behind him
            if (src != null && src.ShrT > 0 && src != this) amount *= src.ShrK; // a shrunk one strikes softer
            if (src != null && src.MrgK > 0 && src != this) amount *= src.MrgK; // a merged drop strikes harder
            if (src != null && src.FsT > 0 && src != this) amount *= src.FsK; // the strength of a fortune
            if (src != null && src.CrysK != 0 && src != this) amount *= src.CrysK; // the strength of a crystal
            if (src != null && src.Def.Stats.ContainsKey("mimic") && src != this && !ranged && src.Team != Team && Def.Damage > 0 && amount > 0) { double m = Def.Damage * src.Def.Stat("mimic") * (src.ShrT > 0 ? src.ShrK : 1); if (m > amount) amount = m; } // the copycat strikes as hard as his foe
            if (Def.Stats.ContainsKey("jcK") && ranged && amount > 0 && src != null && src != this && src.Team != Team) amount = JellyCatch(amount); // a shot sinks into the aspic
            if (Def.Stats.ContainsKey("nameK") && src != null && src != this && src.Team != Team && amount > 0 && NmSet != null && NmSet.Contains(src)) amount *= Def.Stat("nameK"); // a foe whose name the whisperer knows
            if (StoneT > 0) { amount *= .5; knock = lift = 0; } // stone takes half and does not budge
            if (FrogT > 0) { knock *= .3; lift = 0; } // a frog is hardly pushed and never thrown up
            if (Rooted) { knock *= .15; lift = 0; } // a rooted sunflower is hardly pushed
            if (Battle.Map.Ice.Length > 0 && knock > 0 && !Def.Has("fly") && Y < .6 && Battle.Map.OnFloe(X, Z)) knock *= Field.IceKnock; // slipping on the sea ice
            if (SlickT > 0) knock *= SlickK; // glazed by a skater, he flies further
            if (Def.Stats.ContainsKey("shell") && src != null && src != this && (ranged || knock > 0))
            {
                // a beetle: a blow or a shot from within 60 degrees of his front
                double ox = src.X - X, oz = src.Z - Z, L0 = Battle.Hypot(ox, oz);
                if (L0 > .01 && ox * Math.Sin(Face) + oz * Math.Cos(Face) > L0 * .5) { b.CueSeldom("clank"); amount *= Def.Stat("shell"); knock *= .5; lift *= .5; }
            }
            if (ranged && Def.Stats.ContainsKey("reflect") && src != null && src != this && !src.Dead && !src.Removed && !src.Def.Stats.ContainsKey("reflect") && src.Team != Team && ++rfN % (int)Def.Stat("reflect") == 0)
            {
                b.Cue("clank"); // the shot glances off the scales, back at the shooter
                double L1 = Battle.Hypot(src.X - X, src.Z - Z); if (L1 == 0) L1 = 1;
                src.Hurt(amount, (src.X - X) / L1, (src.Z - Z) / L1, 0, 0, true, this);
                return 0;
            }
            if (ranged && Def.Stats.TryGetValue("armor", out var armor)) amount *= armor;
            if (ranged && SpinT > 0 && Def.Stats.ContainsKey("spinArmor")) amount *= Def.Stat("spinArmor"); // the whirl of sand turns shots aside
            if (ranged && Def.Has("fly")) amount *= 1.5; // a flier is an easy mark for shots and stones
            if (Braced) { knock *= .35; lift *= .35; if (src != null && src.Def.Id == "beast") amount *= .75; }
            if (Guard > 0) { double a0 = amount; amount *= 1 - Guard; knock *= .6; lift *= .6; if (Team == 0) b.Tally.Saved += a0 - amount; } // what the banner spared the blue side
            if (Def.Stats.ContainsKey("lull") && LulT > 0 && amount > 0 && (knock > 0 || lift > 0 || ranged)) { if (LulT > .3) b.Cue("snap"); LulT = 0; lulW = Math.Max(lulW, .4); } // a blow or a shot breaks the harpist's tune
            if (SleepT > 0 && (knock > 0 || lift > 0 || ranged)) { amount *= 2; SleepT = 0; Wake = Math.Max(Wake, .3); } // a blow or a shot wakes a sleeper and lands twice as hard
            if (Def.Has("chillHit") && src != null && src != this && !ranged && knock > 0 && src.Team != Team && !src.Dead && Battle.Sq(src.X - X, src.Z - Z) < (R + src.R + 1.5) * (R + src.R + 1.5)) src.Frost(this); // who strikes the ice golem is frosted
            if (IceT > 0) { amount *= Brittle; if (knock >= 2 || lift > 0) { IceT = 0; b.Cue("shatter"); b.Show("ice", this); } } // frozen, a foe takes harder blows; a heavy one shatters the ice
            if (Def.Stats.ContainsKey("thorns") && !ranged && amount > 0 && src != null && src != this && !src.Dead && !src.Removed && src.Team != Team && !src.Def.Stats.ContainsKey("thorns") && Battle.Sq(src.X - X, src.Z - Z) < (R + src.R + 2.5) * (R + src.R + 2.5))
            {
                // a blow struck close in pricks the striker back
                double L1 = Battle.Hypot(src.X - X, src.Z - Z); if (L1 == 0) L1 = 1;
                src.Hurt(amount * Def.Stat("thorns"), (src.X - X) / L1, (src.Z - Z) / L1, .4, 0, false, this);
            }
            if (Def.Stats.ContainsKey("softK") && !ranged && amount > 0 && src != null && src != this && !src.Dead && !src.Removed && src.Team != Team && !src.Def.Stats.ContainsKey("softK") && !b.boinging && Battle.Sq(src.X - X, src.Z - Z) < (R + src.R + 2.5) * (R + src.R + 2.5))
            {
                // the blow sinks into the marshmallow, and she springs the striker back
                amount *= Def.Stat("softK"); double L1 = Battle.Hypot(src.X - X, src.Z - Z); if (L1 == 0) L1 = 1;
                b.Cue("boing"); b.boinging = true; try { src.Hurt(0, (src.X - X) / L1, (src.Z - Z) / L1, Def.Stat("boing"), Def.Stat("boingUp"), false, this); } finally { b.boinging = false; }
            }
            if (Def.Stats.ContainsKey("grow") && amount > 0 && src != null && src != this && src.Team != Team)
            {
                // a druse: his crystals dull the harm; the blow grows one more (at most one each growGap s)
                amount *= 1 - gN * Def.Stat("growK");
                if (!(gW > 0) && gN < Def.Stat("grow") && !((gLast != 0 ? gLast : -9) > age - Def.Stat("growGap"))) { gN++; gLast = age; if (gN >= Def.Stat("grow")) gW = .35; }
            }
            if (Lnk != null && amount > 0 && !b.linkSharing)
            {
                // a resonator's link shares the harm out evenly among the linked
                var k = Lnk; var ms = k.On ? k.M.Where(u => u != this && !u.Dead && !u.Removed && u.Lnk == k).ToList() : new List<Fighter>();
                if (ms.Count > 0)
                {
                    amount *= (k.Src != null ? k.Src.Def.Stat("linkK") : 1) / (ms.Count + 1);
                    b.linkSharing = true; try { foreach (var u in ms) u.Hurt(amount, .01, 0, 0, 0, false, src); } finally { b.linkSharing = false; }
                    k.Fx = .3;
                }
            }
            if (WardHp > 0 && amount > 0) { double a = Math.Min(amount, WardHp); WardHp -= a; if (WardHp <= 0) { b.Cue("wardBreak"); b.Show("ward", this); } amount -= a; knock *= .5; lift *= .5; } // a star shield soaks up the harm until it bursts
            if (src != null && src.Def.Stats.ContainsKey("dazzle") && src.Team != Team && amount > 0) { DzT = src.Def.Stat("dazzle"); DzK = src.Def.Stat("dazzleK"); } // a pixie's blow dusts him
            if (Def.Stats.ContainsKey("refract") && amount > 0 && (knock > 0 || ranged) && src != null && src != this && src.Team != Team && !b.refracting) amount = b.RefractHit(this, amount, src); // the prism sends a share of the blow into another foe
            if (Def.Stats.ContainsKey("pendK") && amount > 0 && !pndDrain) { double k = amount * Def.Stat("pendK"); amount -= k; PndS += k; pndR = PndS / Def.Stat("pendT"); } // the pendulum takes its share, to give it back later
            if (src != null && src.Def.Stats.ContainsKey("fell") && amount > Hp) b.fellOver = amount - Hp; // what is left of a woodcutter's blow
            if (Def.Stats.ContainsKey("hitCap") && amount > Def.Stat("hitCap")) amount = Def.Stat("hitCap"); // the diamond takes no more than hitCap from any one blow
            amount = Math.Min(amount, Hp);
            Hp -= amount;
            if (src != null && src.RhT > 0 && amount > 0 && src != this && src.Team != Team && (knock > 0 || lift > 0 || ranged) && !b.rashBusy) src.RashBack(amount); // an itching foe's blow burns him too
            if (Def.Stats.ContainsKey("pinata") && amount > 0) { pinD += amount; while (pinD >= Def.Stat("pinata") && Hp > 0) { pinD -= Def.Stat("pinata"); b.DropCandy(this); } } // a blow knocks a candy out of the pinata
            if (CnstT > 0 && CnstG != null && amount > 0 && !b.starEchoing) StarEcho(amount, src); // the constellation's echo
            if (Def.Stats.ContainsKey("grudge") && amount > 0 && src != null && src != this && src.Team != Team) Grudge = Math.Min(Def.Stat("grudgeMax"), Grudge + amount * Def.Stat("grudge")); // the avenger remembers
            double L = Battle.Hypot(dx, dz); if (L == 0) L = 1;
            dx /= L; dz /= L;
            KX += dx * knock / Mass; KZ += dz * knock / Mass; VY += lift / Mass;
            HitT = 2.5;
            if (Hold && amount > 0 && !b.ltHurt) b.HoldRelease(this); // a holder that is hit stops waiting
            if (src != null)
            {
                if (src.ConfT > 0 && src.ConfBy != null && src != this && src.Team == Team) src.ConfBy.Dealt += amount;
                else if ((src.Team0 == null && Team0 == null) || src.HomeTeam != HomeTeam) src.Dealt += amount; else if (src.CharmBy != null) src.CharmBy.Dealt += amount;
                if (src.HomeTeam != HomeTeam) LastBy = src;
            }
            if (src != null && src.Lust != null && !ranged && src.Team != Team && !src.Dead && src.Def.Range < 2 && !(src.VenomT > 0))
            {
                double h = Math.Min(src.MaxHp - src.Hp, amount * src.Lust.Def.Stat("lust"));
                if (h > 0) { src.Hp += h; src.Lust.Healed += h; }
            }
            if (Def.Stats.ContainsKey("hideIn") && Hp > 0 && Hp < MaxHp * Def.Stat("hideAt") && !(hidCd > 0))
            {
                // hurt below hideAt, the turtle pulls into his shell
                b.Cue("clank"); InShT = Def.Stat("hideIn"); hidCd = Def.Stat("hideCd"); Wake = Math.Max(Wake, Def.Stat("hideIn"));
            }
            if (Hp <= 0 && !Def.Has("pet") && !Def.Has("decoy") && Y > -.5) { var g = Wisher(); if (g != null) { GrantWish(g); return amount; } } // a genie near grants a wish
            if (Hp <= 0 && Def.Stats.ContainsKey("molt") && !Molted && Y > -.5) { Molt(dx, dz); return amount; } // the first death only splits the cicada's skin
            if (Hp <= 0)
            {
                if (src != null && (src.Team0 == null && Team0 == null ? src.Team != Team : src.HomeTeam != HomeTeam))
                {
                    src.Kills++;
                    if (src.Def.Has("stealth") && !src.Dead) src.hideT = .5; // a kill, and the chameleon fades again
                    if (src.Def.Stats.ContainsKey("devour") && !src.Dead) src.Devour();
                }
                else if (src != null && src.CharmBy != null && src.HomeTeam == HomeTeam) src.CharmBy.Kills++;
                else if (src != null && src.ConfT > 0 && src.ConfBy != null && src != this && src.Team == Team) src.ConfBy.Kills++;
                Die();
            }
            return amount;
        }

        /// <summary>The old skin splits: she leaps out of it away from the blow, winged and quicker, with molt of her health and her banes shaken off.</summary>
        void Molt(double dx, double dz)
        {
            b.Cue("pop"); b.Show("pop", this); var d = Def;
            Molted = true; Hp = MaxHp * d.Stat("molt"); Speed *= d.Stat("moltSpd"); Attacking = 0; Target = null;
            if (BurnT > .02) BurnT = .02;
            if (VenomT > .02) VenomT = .02;
            if (Net > .02) Net = .02;
            if (RootT > .02) RootT = .02;
            if (MarkT > .02) MarkT = .02;
            if (DoomD > .02) DoomD = .02;
            if (StickT > .02) StickT = .02;
            KX += dx * 4; KZ += dz * 4; VY += 4;
        }

        const double VeilSee = 3.5;

        internal static bool NoHeat(Fighter v) => v.Def.Race == "sand" || v.Def.Race == "drake" || v.Def.Has("ethereal") || v.Def.Has("decoy");

        /// <summary>Gone without a death: no fall, no kill (a mirage that bursts or fades, one digested by a sandworm).</summary>
        internal void Remove() { if (Removed) return; if (Team0 != null) b.Uncharm(this); Removed = true; Dead = true; }

        /// <summary>The mirage is gone; when something touched it, the sand gets in the eyes of the foes beside it: their next blow or shot comes dazzle s later.</summary>
        internal void PopMirage(bool fade)
        {
            Remove();
            if (fade) return; b.Cue("poof"); b.Show("mirage", this);
            var D = Def;
            foreach (var v in b.Alive(1 - Team))
            {
                if (v.Dead || v.Under || Battle.Sq(v.X - X, v.Z - Z) > (D.Stat("dazzleR") + v.R) * (D.Stat("dazzleR") + v.R)) continue;
                v.Cd = Math.Min(Math.Max(v.Cd, 0) + D.Stat("dazzle"), D.Stat("dazzle") * 1.5 + v.Def.Cooldown);
            }
        }

        /// <summary>A mirage fades when its time is up or its weaver falls; a spell that takes hold of it shows it for what it is.</summary>
        bool MirageTick(double dt)
        {
            Life -= dt;
            if (Life <= 0 || Master == null || Master.Dead) { PopMirage(true); return true; }
            if (Team0 != null || StoneT > 0 || IceT > 0 || SleepT > 0 || FrogT > 0 || Net > 0 || RootT > 0) { PopMirage(false); return true; }
            return false;
        }

        /// <summary>One turn of the whirl: every foe within spinR is struck (a dancer may slip it) and knocked a little outward; a net tangles the blades.</summary>
        void SpinAt()
        {
            var d = Def;
            if (Net > 0) return;
            Attacking = .3; SpinT = .75; b.Cue("whirl");
            foreach (var v in b.Alive(1 - Team).ToList())
            {
                if (v.Dead || v.Under || Battle.Sq(v.X - X, v.Z - Z) > (d.Stat("spinR") + v.R) * (d.Stat("spinR") + v.R) || v.Dodged()) continue;
                double dx = v.X - X;
                v.Hurt(d.Damage * b.Rand(.85, 1.15), dx != 0 ? dx : .01, v.Z - Z, d.Stat("knock"), 0, false, this);
            }
        }

        /// <summary>The most valuable light foe within the jaws' reach (lunge m past his bite), on the ground: not a flier, a ghost, the hidden, stone, ice, one held or hooked.</summary>
        Fighter PickSwallow()
        {
            var d = Def; double R0 = d.Range + R + d.Stat("lunge"), bv = -1e9;
            Fighter best = null;
            foreach (var v in b.Alive(1 - Team))
            {
                if (v.Dead || v.Under || v.Hidden || v.Def.Has("fly") || v.Def.Has("ethereal") || v.Def.Mass > d.Stat("swallowMass") || v.Y > .3 || v.StoneT > 0 || v.IceT > 0 || v.GrabT > 0 || b.HookOn(v)) continue;
                double dd = Battle.Hypot(v.X - X, v.Z - Z);
                if (dd > R0 + v.R) continue;
                double val = v.Def.Cost + (v.Def.Range > 3 || v.Def.Kind == "heal" || v.Def.Kind == "aura" ? 40 : 0) - dd * 3;
                if (val > bv) { bv = val; best = v; }
            }
            return best;
        }

        /// <summary>The worm gulps a fighter down whole: out of the fight, out of reach (under), chewed while held; a mirage bursts in his jaws.</summary>
        void Swallow(Fighter v)
        {
            b.Cue("gulp"); Attacking = .6;
            if (v.Def.Has("decoy")) { v.PopMirage(false); return; }
            if (v.Team0 != null) b.Uncharm(v);
            v.Hidden = false; if (v.Hold) b.HoldRelease(v);
            v.Under = true; v.Inside = this; v.InT = Def.Stat("holdT"); v.Target = null; v.KX = v.KZ = v.VY = 0; v.Y = 0; v.Net = v.RootT = 0; Gulp = v;
        }

        /// <summary>Inside the worm: carried along, chewed (digest hp/s: the worm's kill if it ends there), spat out after holdT s, at once if the worm falls.</summary>
        void InsideTick(double dt)
        {
            var w = Inside; X = w.X; Z = w.Z; InT -= dt;
            if (w.Dead || w.Removed || InT <= 0) { Spit(w); return; }
            double h = b.Peace ? 0 : Math.Min(w.Def.Stat("digest") * dt, Hp); Hp -= h; w.Dealt += h;
            if (Hp <= 0) { Under = false; Inside = null; w.Gulp = null; if (Team != w.Team) w.Kills++; Remove(); }
        }

        /// <summary>Out it comes a few paces before the worm (or where the worm fell), slimed and dazed.</summary>
        void Spit(Fighter w)
        {
            b.Cue("spit"); b.Show("goo", w); Under = false; Inside = null; if (w.Gulp == this) w.Gulp = null;
            double x = w.X + Math.Sin(w.Face) * (w.R + 1.4), z = w.Z + Math.Cos(w.Face) * (w.R + 1.4);
            if (w.Dead || !Battle.OnGround(x, z)) { x = w.X; z = w.Z; }
            X = x; Z = z; Y = .6; VY = 4; KX = Math.Sin(w.Face) * 3 / Mass; KZ = Math.Cos(w.Face) * 3 / Mass; Wake = Math.Max(Wake, 1); Target = null; Retarget = 0;
            if (!w.Dead) w.Attacking = .6;
        }

        /// <summary>The nearest genie of his side within wishR with a wish left, awake.</summary>
        Fighter Wisher()
        {
            Fighter best = null; double bd = 1e9;
            foreach (var g in b.Alive(Team))
            {
                var gd = g.Def;
                if (!gd.Stats.ContainsKey("wish") || g == this || g.Dead || g.Removed || g.Under || g.SilT > 0 || g.SleepT > 0 || g.IceT > 0 || g.wishUsed >= gd.Stat("wish")) continue;
                double d2 = Battle.Sq(g.X - X, g.Z - Z);
                if (d2 < gd.Stat("wishR") * gd.Stat("wishR") && d2 < bd) { bd = d2; best = g; }
            }
            return best;
        }

        /// <summary>The friend lives on with wishHp of his health (at most wishMax), and nothing hurts him for wishT s.</summary>
        void GrantWish(Fighter g)
        {
            b.Cue("chime"); b.Show("bless", this); var gd = g.Def;
            double h = Math.Max(1, Math.Floor(Math.Min(MaxHp * gd.Stat("wishHp"), gd.Stat("wishMax")) + .5));
            Hp = h; WishT = gd.Stat("wishT"); g.wishUsed++; g.Healed += h; g.Attacking = .3;
        }

        /// <summary>A blow, shot or spell in a sun priest's heat wears the foe out; heatMax of them, none more than heatCool s apart, and he faints.</summary>
        void HeatUp()
        {
            var d = Hot.Def;
            if (!(htE > b.Time)) htN = 0;
            htN++; htE = b.Time + d.Stat("heatCool");
            if (htN < d.Stat("heatMax")) return;
            b.Cue("faint"); htN = 0; SunT = d.Stat("faintT"); MoveX = MoveZ = 0;
        }

        internal static bool NoFrost(Fighter u) => u.Def.Race == "ice" || u.Def.Has("fly") || u.Def.Has("ethereal") || u.Def.Has("decoy");

        /// <summary>One more frost: slower while it lasts (fdur s); at freezeAt frosts in a row frozen solid for freeze s (half as long for the heaviest), and the cold spreads within frostR.</summary>
        internal void Frost(Fighter src) => Frost(src.Def);
        internal void Frost(UnitDef d)
        {
            if (Dead || Under || NoFrost(this) || StoneT > 0 || IceT > 0) return;
            FrostN = (FrostT > 0 ? FrostN : 0) + 1; FrostT = d.Stat("fdur");
            if (FrostN < d.Stat("freezeAt") || Y > .05) return;
            b.Cue("freeze"); b.Show("ice", this, 1); FrostN = 0; FrostT = 0; IceT = d.Stat("freeze") * (Def.Mass >= 5 ? .5 : 1); Brittle = d.Stat("brittle"); KX = KZ = 0; MoveX = MoveZ = 0;
            if (d.Stats.ContainsKey("frostR"))
                foreach (var o in b.Alive(Team))
                {
                    if (o == this || o.Dead || o.Under || NoFrost(o) || o.StoneT > 0 || o.IceT > 0 || Battle.Sq(o.X - X, o.Z - Z) > (d.Stat("frostR") + o.R) * (d.Stat("frostR") + o.R)) continue;
                    o.FrostN = (int)Math.Min((o.FrostT > 0 ? o.FrostN : 0) + 1, d.Stat("freezeAt") - 1); o.FrostT = d.Stat("fdur");
                }
        }

        /// <summary>A skater's blow glazes the foe with slick ice for slick s.</summary>
        void Glaze(Fighter v)
        {
            var d = Def;
            if (v.Removed || v.Under || v.StoneT > 0 || NoFrost(v)) return;
            v.SlickT = d.Stat("slick"); v.SlickK = d.Stat("slickK"); v.SlickFr = d.Stat("slickFr");
        }

        /// <summary>A ring of wall blocks on a circle of cageR m round the thickest knot (2 or more) of foes on foot within wallR m; never where his own side stands, nor across a ring already standing.</summary>
        bool RaiseWall()
        {
            var d = Def;
            double R2 = d.Stat("wallR") * d.Stat("wallR"), cr = d.Stat("cageR"), k2 = (cr - .5) * (cr - .5), c2 = (cr + d.Stat("cageClear")) * (cr + d.Stat("cageClear"));
            var fs = b.Alive(1 - Team).Where(f => !f.Dead && !f.Removed && !f.Under && !f.Def.Has("fly") && !f.Def.Has("decoy") && f.Y > -.3 && f.Y < .4 && Battle.Sq(f.X - X, f.Z - Z) < R2).ToList();
            var knots = fs.Select(f => fs.Where(g => Battle.Sq(g.X - f.X, g.Z - f.Z) < k2).ToList()).Where(k => k.Count >= 2).OrderByDescending(k => k.Count).ToList();
            foreach (var k in knots)
            {
                double cx = k.Sum(g => g.X) / k.Count, cz = k.Sum(g => g.Z) / k.Count;
                if (!Battle.OnGround(cx, cz) || b.Walls.Any(w => Battle.Sq(w.CX - cx, w.CZ - cz) < 4 * cr * cr) ||
                    b.Alive(Team).Any(o => !o.Dead && !o.Removed && !o.Under && !o.Def.Has("fly") && Battle.Sq(o.X - cx, o.Z - cz) < c2)) continue;
                int n = (int)d.Stat("wall");
                var bl = new List<(double x, double z)>();
                for (int i = 0; i < n; i++)
                {
                    double a = (double)i / n * Math.PI * 2, x = cx + Math.Cos(a) * cr, z = cz + Math.Sin(a) * cr;
                    if (Battle.OnGround(x, z)) bl.Add((x, z)); // the sea needs no wall
                }
                b.Blockers.AddRange(bl);
                b.Walls.Add(new Battle.Wall { B = bl, CX = cx, CZ = cz, T = d.Stat("wallT"), Total = d.Stat("wallT"), By = this, Team = Team });
                Attacking = .3;
                b.Cue("ice"); return true;
            }
            return false;
        }

        /// <summary>Once each thinCd s the ice fisher's blow cracks the ground under the foe into a disc of thin ice.</summary>
        void CrackIce(Fighter t)
        {
            var d = Def;
            if (tiW > b.Time || t.Def.Has("fly") || t.Def.Has("decoy") || t.Under || t.Y > .3 || !Battle.OnGround(t.X, t.Z)) return;
            if (b.Floes.Any(f => !f.Broke && Battle.Sq(f.X - t.X, f.Z - t.Z) < d.Stat("thinR") * d.Stat("thinR"))) return; // the ice there is thin already
            b.Floes.Add(new Battle.Floe { X = t.X, Z = t.Z, R = d.Stat("thinR"), T = d.Stat("thinT"), Total = d.Stat("thinT"), By = this, Team = Team });
            b.Cue("ice"); tiW = b.Time + d.Stat("thinCd");
        }

        /// <summary>Through the ice into the water to the waist.</summary>
        internal void Plunge(Fighter by)
        {
            PlgT = by.Def.Stat("plungeT"); plgX = X; plgZ = Z; plgBy = by; plgA = 0; MoveX = MoveZ = KX = KZ = 0; VY = 0;
        }

        /// <summary>In the ice hole: no step, no blow; the cold bites (not the ice folk), dealt in little bursts; he climbs out frosted.</summary>
        void PlungeTick(double dt)
        {
            PlgT -= dt; MoveX = MoveZ = 0; KX = KZ = 0;
            if (Battle.Sq(X - plgX, Z - plgZ) > 1) { PlgT = 0; return; } // taken out of the hole some other way
            X = plgX; Z = plgZ;
            var s0 = plgBy; var d = s0.Def;
            if (!NoFrost(this))
            {
                plgA += d.Stat("plungeDmg") * dt;
                if (plgA >= d.Stat("plungeDmg") * .5 || (PlgT <= 0 && plgA > 0)) { double a = plgA; plgA = 0; Hurt(a, .01, 0, 0, 0, false, s0); if (Dead) return; }
            }
            if (PlgT <= 0) { PlgT = 0; if (!NoFrost(this)) Frost(s0); Wake = Math.Max(Wake, .2); }
        }

        /// <summary>A fallen amanita's cap bursts into sleep spores: every foe within spores m sleeps for sleep s (not the undead, fliers, mushrooms, stone, anyone underground).</summary>
        void SporeBurst()
        {
            b.Cue("spore"); double R0 = Def.Stat("spores");
            foreach (var v in b.Alive(1 - Team))
            {
                if (v.Dead || v.Under || v.StoneT > 0 || v.Def.Has("fly") || v.Def.Race == "undead" || v.Def.Race == "shroom") continue;
                double dx = v.X - X, dz = v.Z - Z;
                if (dx * dx + dz * dz > (R0 + v.R) * (R0 + v.R)) continue;
                v.SleepT = Math.Max(v.SleepT, Def.Stat("sleep")); v.MoveX = v.MoveZ = 0;
            }
        }

        /// <summary>One more bite's worth of a death cap's poison; the first bite starts the wait, later ones only add to what will strike.</summary>
        void DoomBite(Fighter v)
        {
            var d = Def;
            if (v.Removed || v.Def.Has("decoy") || v.Def.Race == "shroom" || Battle.NoBlood.Contains(v.Def.Race)) return;
            if (!(v.DoomT > 0)) { v.DoomT = d.Stat("doomDelay"); v.DoomD = 0; }
            v.DoomD = Math.Min(d.Stat("doomMax"), v.DoomD + d.Stat("doom")); v.DoomBy = this;
        }

        /// <summary>If fogN foes or more who fight hand to hand stand within fogR, a cloud of spores: each of them strikes his own side for fogT s.</summary>
        bool Befuddle()
        {
            var d = Def;
            double R0 = d.Stat("fogR");
            var vs = new List<Fighter>();
            foreach (var v in b.Alive(1 - Team))
            {
                if (v.Dead || v.Removed || v.Under || v.Def.Has("decoy") || v.Def.Kind != "melee" || NoFogRace(v.Def.Race)) continue;
                double dx = v.X - X, dz = v.Z - Z;
                if (dx * dx + dz * dz < (R0 + v.R) * (R0 + v.R)) vs.Add(v);
            }
            if (vs.Count < d.Stat("fogN")) return false;
            foreach (var v in vs) { v.ConfT = d.Stat("fogT"); v.ConfBy = this; v.Target = null; v.Retarget = 0; }
            Attacking = .3;
            b.Cue("spore"); return true;
        }
        /// <summary>The folk a dizzycap's spores do not reach.</summary>
        static bool NoFogRace(string race) => race == "undead" || race == "gear" || race == "shroom";

        /// <summary>The nearest of his own side within 5 m that a blade can reach (none: he fights on as before).</summary>
        Fighter ConfusedPick()
        {
            Fighter best = null; double bd = 25;
            foreach (var f in b.Alive(Team))
            {
                if (f == this || f.Dead || f.Removed || f.Under || f.Def.Has("decoy") || f.Hidden || f.Aloft) continue;
                double dd = Battle.Sq(f.X - X, f.Z - Z);
                if (dd < bd) { bd = dd; best = f; }
            }
            return best;
        }

        /// <summary>A tinder fungus's blow shakes tinder dust onto the foe and every foe within tinderR of it.</summary>
        void TinderShake(Fighter t)
        {
            double R2 = Def.Stat("tinderR") * Def.Stat("tinderR");
            foreach (var v in b.Fighters.ToList()) if (v.Team != Team && (v == t || Battle.Sq(v.X - t.X, v.Z - t.Z) < R2)) v.TinderOn(this);
        }

        void TinderOn(Fighter u)
        {
            if (Dead || Removed || Def.Race == "drake" || Def.Has("decoy")) return;
            if (!(TdT > 0)) { tdX = X; tdZ = Z; tdA = 0; tdK = 0; tdI = 0; }
            TdT = u.Def.Stat("tinderT"); tdK = Math.Max(tdK, u.Def.Stat("tinder")); tdI = Math.Max(tdI, u.Def.Stat("tinderIdle")); tdBy = u;
        }

        /// <summary>Tinder smoulders for tdI a second, and every metre he moves fans it into tdK more; dealt in bursts of 3 or when it burns out.</summary>
        void TinderTick(double dt)
        {
            TdT -= dt;
            double m = Battle.Hypot(X - tdX, Z - tdZ);
            tdX = X; tdZ = Z;
            if (m < 2) tdA += m * tdK;
            tdA += dt * tdI;
            if (tdA >= 3 || (TdT <= 0 && tdA > 0)) { double a = tdA; tdA = 0; Hurt(a, .01, 0, 0, 0, false, tdBy); }
        }

        /// <summary>A wasp's sting marks the foe for markDur s (the strongest mark holds).</summary>
        void MarkFoe(Fighter t)
        {
            t.MarkK = t.MarkT > 0 ? Math.Max(t.MarkK, Def.Stat("mark")) : Def.Stat("mark");
            t.MarkT = Def.Stat("markDur");
        }

        /// <summary>A mosquito's bite: the friend within transR worst hurt by share (himself only if nobody else is) gets dmg*transfuse back.</summary>
        void Transfuse(Fighter t)
        {
            var d = Def;
            if (t.Def.Has("decoy") || Battle.NoBlood.Contains(t.Def.Race)) return;
            double R2 = d.Stat("transR") * d.Stat("transR"), bs = 1;
            Fighter best = null;
            foreach (var f in b.Alive(Team))
            {
                if (f == this || f.Dead || f.Removed || f.Def.Has("decoy") || f.Under || f.Hp >= f.MaxHp || Battle.Sq(f.X - X, f.Z - Z) > R2) continue;
                double sh = f.Hp / f.MaxHp;
                if (sh < bs) { bs = sh; best = f; }
            }
            if (best == null && Hp < MaxHp) best = this;
            if (best == null) return;
            double h = Math.Min(best.MaxHp - best.Hp, d.Damage * d.Stat("transfuse"));
            if (h <= 0) return;
            best.Hp += h; Healed += h;
        }

        /// <summary>A beetle's acid eats into the foe's armour: one more dose, up to acidMax, to the end of the battle.</summary>
        internal void AcidOn(Fighter src)
        {
            var d = src.Def;
            if (Def.Has("decoy")) return;
            if (AcN < d.Stat("acidMax")) AcN++;
            AcK = Math.Max(AcK, d.Stat("acid"));
        }

        void Die()
        {
            if (Dead) return;
            if (Team0 != null) b.Uncharm(this); // a charmed fighter falls on its own side
            Dead = true; Hp = 0; b.LastFall = (X, Z);
            Hidden = false; if (!Def.Has("decoy")) b.Cue("boink");
            if (Def.Stats.ContainsKey("topple") && Y > -.5) Topple(); // the colossus falls on his foes
            if (Def.Stats.ContainsKey("burst")) FireBurst();
            if (Def.Stats.ContainsKey("spores") && Y > -.5) SporeBurst();
            if (DuelW != null) DuelEnd();
            if (Def.Has("curse")) CurseKiller();
            if (Def.Stats.ContainsKey("pinata") && Y > -.5) for (int k = 0; k < Def.Stat("pinBurst"); k++) b.DropCandy(this); // the broken pinata spills its sweets
            b.SoulFeed(this); if (!b.blooded) { b.blooded = true; b.Say("Первая кровь!", 1 - Team, 1); }
            if (BcV != null) BoaEnd(); // a fallen boa lets go
            if (RideH != null || (Arc != null && Arc.Ride)) RideOff(); // a fallen remora frees her seat
        }

        /// <summary>The foe who struck the black knight down is cursed to the end of the battle.</summary>
        void CurseKiller()
        {
            var v = LastBy;
            if (v == null || v.Dead || v.Removed || v.HomeTeam == HomeTeam) return;
            b.Cue("howl"); b.Show("curse", v); v.CurseK = Math.Min(v.CurseK, Def.Stat("curseK")); v.CurseS = Math.Min(v.CurseS, Def.Stat("curseS"));
        }

        /// <summary>With soulN souls and a foe within novaR m, a reaper lets them all go: novaDmg to the novaMax nearest foes around.</summary>
        bool SoulNova()
        {
            var d = Def;
            double R0 = d.Stat("novaR");
            var hit = new List<(double dd, Fighter v, double dx, double dz)>();
            foreach (var v in b.Alive(1 - Team))
            {
                if (v.Dead) continue;
                double dx = v.X - X, dz = v.Z - Z, dd = Battle.Hypot(dx, dz);
                if (dd <= R0 + v.R) hit.Add((dd, v, dx, dz));
            }
            if (hit.Count == 0) return false;
            foreach (var (dd, v, dx, dz) in hit.OrderBy(h => h.dd).Take((int)d.Stat("novaMax")).ToList())
                v.Hurt(d.Stat("novaDmg"), dd > .01 ? dx : .01, dz, 2, .4, false, this);
            Souls = 0; Attacking = .6;
            b.Cue("wave"); return true;
        }

        /// <summary>A plague-bearer's body: of the fallen within pestR m (foes or friends), the one with the most living foes within pestB m of it.</summary>
        Fighter PestPick()
        {
            var d = Def;
            double R2 = d.Stat("pestR") * d.Stat("pestR"), B = d.Stat("pestB"), bd = 1e9;
            Fighter best = null; int bn = 0;
            foreach (var c in b.Fighters)
            {
                if (!c.Dead || c.Removed || c.Raised || c.Def.Has("pet") || (c.Def.Stats.ContainsKey("rise") && !c.Rose) || c.DeadT < .4 || c.DeadT > 8 || c.Y < -.2 || !Battle.OnGround(c.X, c.Z)) continue;
                double dd = Battle.Sq(c.X - X, c.Z - Z);
                if (dd > R2) continue;
                int n = 0;
                foreach (var v in b.Alive(1 - Team)) if (!v.Dead && Battle.Sq(v.X - c.X, v.Z - c.Z) < (B + v.R) * (B + v.R)) n++;
                if (n > bn || (n == bn && n > 0 && dd < bd)) { bn = n; bd = dd; best = c; }
            }
            return bn > 0 ? best : null;
        }

        /// <summary>The body bursts in a cloud of plague: every foe near it is hurt (less towards the edge) and thrown back; the body is gone.</summary>
        void PestBurst(Fighter c)
        {
            b.Cue("pest"); b.Show("plague", c, Def.Stat("pestR") > 0 ? Def.Stat("pestB") : 2); var d = Def;
            double B = d.Stat("pestB"), x = c.X, z = c.Z;
            c.Removed = true;
            foreach (var v in b.Alive(1 - Team).ToList())
            {
                if (v.Dead) continue;
                double dx = v.X - x, dz = v.Z - z, dd = Battle.Hypot(dx, dz);
                if (dd > B + v.R) continue;
                v.Hurt(d.Stat("pestDmg") * (1 - dd / (B + v.R) * .4), dd > .01 ? dx : .01, dz, 1.5, .3, false, this);
            }
            Attacking = .7;
        }

        /// <summary>A dying imp bursts into flame: every foe within burstR m is burned, less towards the edge (armour does not help).</summary>
        void FireBurst()
        {
            b.Cue("burst"); b.Show("fire", this, Def.Stat("burstR")); double R0 = Def.Stat("burstR");
            foreach (var v in b.Alive(1 - Team).ToList())
            {
                if (v.Dead) continue;
                double dx = v.X - X, dz = v.Z - Z, dd = Battle.Hypot(dx, dz);
                if (dd > R0 + v.R) continue;
                v.Hurt(Def.Stat("burst") * (1 - dd / (R0 + v.R) * .5) * (v.Def.Has("wood") ? 2 : 1), dd > .01 ? dx : .01, dz, 1.5, .6, false, this);
            }
        }

        /// <summary>A devourer swallows the foe he has finished: health back and a stronger blow.</summary>
        internal void Devour()
        {
            b.Cue("rage"); b.Show("rage", this); Hp = Math.Min(MaxHp, Hp + MaxHp * Def.Stat("devour"));
            if (Feast < Def.Stat("feasts")) Feast++;
        }

        /// <summary>
        /// Set alight by src: flames on a burning fighter add up (to twice one flame). A direct hit (gen 0) may leap once to the friends
        /// standing close; a leapt fire (gen 1) is weaker and shorter and leaps no further. The dragonkin do not burn.
        /// </summary>
        internal void Ignite(Fighter src, int gen, (double dot, double dur)? fx = null)
        {
            if (IceT > 0) IceT = 0; // fire melts the ice
            if (Def.Race == "drake") return;
            var D = src.Def; double dot = fx?.dot ?? D.Stat("dot"), dur = fx?.dur ?? D.Stat("dur"); // fx: a brazier's fire
            double T = dur * (gen != 0 ? .6 : 1), add = dot * (gen != 0 ? .6 : 1);
            bool on = BurnT > 0;
            BurnRate = Math.Min((on ? BurnRate : 0) + add, dot * 2); BurnT = Math.Max(on ? BurnT : 0, T); BurnBy = src; BurnFx = fx;
            if (gen == 0) { burnGen = 0; spread = false; } else if (!on) burnGen = 1;
        }

        internal void Update(double dt)
        {
            var d = Def;
            if (ClingTo != null && (Dead || Inside != null || !HoldOn())) Unstick(); // the toffee lets go
            if (Arc != null && ArcTick(dt)) return;
            if (Inside != null) { InsideTick(dt); return; } // swallowed
            if (TortBy != null) { TortRide(); return; } // inside a cake
            if (LagT > 0)
            {
                // time slowed by a bell: this one lives at LagK of the speed
                LagT -= dt;
                if (Dead || LagT <= 0) { LagT = 0; lagImm = Dead ? 0 : lagDur; } else dt *= LagK;
            }
            else if (lagImm > 0) lagImm -= dt;
            if (Battle.Map.Hglass && !Dead && X * X + Z * Z < Field.HgR * Field.HgR && !Under) dt *= Field.HgK; // in the ring of «Песочные часы» time runs slow
            if (Battle.Map.Quick.Length > 0 && !Dead && !(Y > .6) && !d.Has("fly") && Battle.Map.InQuick(X, Z)) dt *= 1 / (1 + Field.SandK * Math.Max(0, (d.Mass != 0 ? d.Mass : 1) - 1)); // stuck in quicksand, a heavy one lives slower
            if (d.Has("decoy") && !Dead && MirageTick(dt)) return;
            if (d.Texts.ContainsKey("shift") && !Dead && ShiftDue()) { Shapeshift(); return; } // a werewolf turns
            if (d.Stats.ContainsKey("dig") && !Dead)
            {
                if (!dug) { dug = true; if (!Hold) DigIn(); }
                if (Under) { Burrow(dt); return; }
            }
            // a mount keeps its footing at the shore: a push under 3.2 m/s never steps a living rider into the sea
            if (d.Has("mount") && !Dead && Y > -.05 && KX * KX + KZ * KZ < 10.24 && Battle.OnGround(X, Z) && !Battle.OnGround(X + KX * dt, Z + KZ * dt)) KX = KZ = 0;
            X += KX * dt; Z += KZ * dt;
            if (Battle.Map.Wall && !(d.Has("fly") && !Dead)) WallStop(); // «Арена»
            bool g = Y > -1 && (Battle.OnGround(X, Z) || (d.Has("fly") && !Dead)), sinking = Dead && DeadT > 6;
            if (!(GumT > 0) && ClingTo == null && RideH == null && (Y > 0 || VY > 0 || !g)) { VY -= 24 * dt; Y += VY * dt; } // afloat in a gum bubble, no falling
            if (g && !sinking && Y < 0) { if (Flung != null) FlingLand(); if (GumDrop) GumLand(); if (Leaping) LeapLand(); if (VY < -10 && !Dead) b.Cue("thud"); Y = 0; VY = 0; } // a flung foe crashes down
            bool grounded = Y <= .001 && g;
            double fr = grounded ? Math.Exp(-(SlickT > 0 ? SlickFr : 6) * dt) : Math.Exp(-.3 * dt); // on a skater's glaze he slides on
            KX *= fr; KZ *= fr;
            if (!Fell && Y < -2.5 && !g) { Fell = true; b.RingOut(this); if (LastBy != null && !Dead) LastBy.Kills++; Die(); }
            if (Y < Battle.WaterY + .3) { b.Cue("splash"); if (Team0 != null) b.Uncharm(this); Removed = true; Dead = true; return; } // into the sea
            if (Removed) return; // burst (a mirage) or gone in this very update
            if (Dead)
            {
                // a body lies where it fell, sinks into the ground after 6 s and is gone after 9
                DeadT += dt;
                if (sinking) Y -= dt * .3;
                if (DeadT > 9) Removed = true;
                return;
            }
            if (Slow > 0) Slow -= dt;
            if (Net > 0) Net -= dt;
            if (Blind > 0) Blind -= dt;
            if (SwapT > 0) SwapT -= dt;
            if (SpinT > 0) SpinT -= dt;
            if (FrostT > 0) { FrostT -= dt; if (FrostT <= 0) FrostN = 0; }
            if (Cough > 0) Cough -= dt;
            if (RootT > 0) { RootT -= dt; if (GrabT > 0) GrabT -= dt; } // held by a treant's roots or a kraken's tentacles
            if (DodgeT > 0) DodgeT -= dt;
            if (HitT > 0) HitT -= dt;
            if (FearT > 0) { FearT -= dt; if (Fearer != null && Fearer.Dead) FearT = Math.Min(FearT, .3); }
            if (SilT > 0) SilT -= dt; // hushed by an owl
            if (MoonT > 0) MoonT -= dt; // moonlit by a stag
            if (DareT > 0) DareT -= dt; // dared by a gingerbread giant
            if (StickT > 0) StickT -= dt; // a toffee just shaken loose does not leap again at once
            if (DzT > 0) DzT -= dt; // fairy dust in his eyes
            if (BribeT > 0)
            {
                // bought off, it leaves the field
                BribeT -= dt;
                if (BribeT <= 0 && !Dead) { if (Team0 != null) b.Uncharm(this); Removed = true; Dead = true; return; }
            }
            if (DisarmT > 0) DisarmT -= dt;
            if (Unbrace > 0)
            {
                Unbrace -= dt;
                if ((Daze -= dt) <= 0) { Daze = .5; b.Rand(-.2, .2); b.Rand(-.2, .2); } // sparks over the head (the same draws as the prototype)
            }
            if (Attacking > 0) Attacking = Math.Max(0, Attacking - dt);
            if (HowlA > 0) HowlA -= dt;
            if (Rear > 0) Rear -= dt;
            MoveX = MoveZ = 0;
            if (BurnT > 0)
            {
                // a tick of fire every half second; the first tick passes the fire once to every friend close by
                BurnT -= dt; burnK += dt;
                if (BurnT <= 0) BurnRate = 0;
                if (burnK >= .5)
                {
                    burnK -= .5;
                    var s0 = BurnBy;
                    Hurt(BurnRate * .5 * (d.Has("wood") ? 2 : d.Stat("melt", 1)), .01, 0, 0, 0, false, s0);
                    if (!Dead && !spread && burnGen < 1)
                    {
                        spread = true;
                        foreach (var a in b.Alive(Team)) if (a != this && !a.Dead && Battle.Sq(a.X - X, a.Z - Z) < 1.69) a.Ignite(s0, 1, BurnFx);
                    }
                }
            }
            if (d.Has("unstop") && !Dead) UnstopTick(); // nothing holds a bear
            if (d.Stats.ContainsKey("tortR") && !Dead && !Under && !tortDone) { tortDone = true; var v = TortPick(); if (v != null) TortHide(v); } // the cake takes a friend in
            if (d.Stats.ContainsKey("jcK") && !Dead && JcS != null && JcS.Count > 0 && (jcT -= dt) <= 0) JellyFling(); // the aspic shakes the shots out
            if (d.Stats.ContainsKey("tail") && !Dead) TailTick(dt); // a spiked tail sweeps those at his side and back
            if (d.Stats.ContainsKey("fort") && !Dead) FortTick(dt); // the fortune teller opens
            if (FsT > 0) FsT -= dt; // the strength of a fortune wears off
            if (d.Stats.ContainsKey("merge") && !Dead) MergeTick(dt); // a wounded drop flows into another
            if (d.Stats.ContainsKey("gate")) { if (gateT == null) gateT = d.Stat("gate0"); else if (gateT > 0) gateT -= dt; } // the fairy ring opens again
            if (ShrT > 0 && !Dead) ShrinkTick(dt); // a shrunk foe grows back in time
            if (HchN > 0 && !Dead) HitchTick(dt); // burrs prick and pass on
            if (d.Stats.ContainsKey("tallGap") && !Dead) TallTick(dt); // a bamboo man grows
            if (PndS > 0 && !Dead) PendTick(dt); // a pendulum's held-back harm
            if (alarmCdT > 0) alarmCdT -= dt;
            if (d.Stats.ContainsKey("orbitDmg") && !Dead) OrbitTick(dt); // a moon-keeper's moon
            if (d.Stats.ContainsKey("cnst") && !Dead) CnstTick(dt); // a stargazer's constellation
            if (CnstT > 0) CnstT -= dt;
            if (MarkT > 0) MarkT -= dt; // a wasp's mark wears off
            if (d.Stats.ContainsKey("toss") && tsT > 0) tsT -= dt; // a beetle's horn rests
            if (StinkT > 0) { StinkT -= dt; if (!Dead) StinkTick(dt); } // a skunk's stink
            if (VeilT > 0) VeilT -= dt; // veiled while in a dust witch's veil (she renews it each step)
            if (d.Stats.ContainsKey("veil") && !Dead)
            {
                if (veilOn > 0)
                {
                    // the dust veil goes with the witch; friends within veilR are veiled
                    veilOn -= dt;
                    double V2 = d.Stat("veilR") * d.Stat("veilR");
                    foreach (var o in b.Alive(Team)) if (!o.Dead && !o.Removed && Battle.Sq(o.X - X, o.Z - Z) < V2) o.VeilT = .3;
                }
                else if (grounded && !(SilT > 0) && !(SleepT > 0) && (veilW = (veilW ?? 1) - dt) <= 0)
                {
                    if (b.Alive(1 - Team).Any(f => !f.Dead && !f.Removed && Battle.Sq(f.X - X, f.Z - Z) < 256)) { b.Cue("whoosh"); veilW = d.Stat("veilCd"); veilOn = d.Stat("veil"); Attacking = .3; }
                    else veilW = .5;
                }
            }
            if (WishT > 0) WishT -= dt;
            if (SlickT > 0) SlickT -= dt;
            if (d.Stats.ContainsKey("fogR") && !Under && !(SleepT > 0) && !(Net > 0) && !(FrogT > 0) && !(IceT > 0) && !(StoneT > 0) && !(SilT > 0))
            {
                // the dizzycap's cloud comes round every fogCd s
                fogCdT = (fogCdT ?? d.Stat("fogCd") * .4) - dt;
                if (fogCdT <= 0) fogCdT = Befuddle() ? d.Stat("fogCd") : .4;
            }
            if (ConfT > 0)
            {
                // befuddled: when it wears off he looks for a foe again
                ConfT -= dt;
                if (ConfT <= 0) { ConfT = 0; ConfBy = null; Target = null; Retarget = 0; }
            }
            if (DoomT > 0)
            {
                // the death cap's poison waits, then strikes all at once (armour does not help)
                DoomT -= dt;
                if (DoomT <= 0) { double g0 = DoomD; var by = DoomBy; DoomD = 0; DoomBy = null; if (g0 > 1) b.Cue("spore"); if (g0 > 1) Hurt(g0, .01, 0, 0, 0, false, by); }
            }
            if (VenomT > 0)
            {
                // a tick of venom every half second for each dose (armour does not help)
                VenomT -= dt; venomK += dt;
                if (venomK >= .5) { venomK -= .5; Hurt(VenomN * venomDps * .5, .01, 0, 0, 0, false, venomBy); }
                if (VenomT <= 0) VenomN = 0;
            }
            if (d.Has("stealth") && !Dead)
            {
                // a chameleon fades at the start of the fight and after each kill
                if (b.Peace) { if (Hidden) { Hidden = false; b.Cue("fade"); } } // a victor shows himself
                else if (!cloaked) { cloaked = true; Hidden = true; hideT = 0; b.Cue("fade"); }
                if (!b.Peace && hideT > 0 && (hideT -= dt) <= 0 && !Hidden) { b.Cue("fade"); Hidden = true; hideT = 0; }
            }
            if (d.Stats.ContainsKey("stoneskin") && !Dead && !skinUsed && !(StoneT > 0) && Hp < MaxHp * d.Stat("stoneAt") && Y > -.2)
            {
                // the troll, badly hurt, turns to stone of his own will (once a fight) and heals inside it
                b.Cue("stone"); skinUsed = selfStone = true; StoneT = d.Stat("stoneDur"); KX = KZ = 0; MoveX = MoveZ = 0;
            }
            if (StoneT > 0 && selfStone) { Hp = Math.Min(MaxHp, Hp + MaxHp * d.Stat("stoneHeal") / d.Stat("stoneDur") * dt); if (StoneT <= dt) selfStone = false; }
            if (GumT > 0)
            {
                // afloat in a gum bubble: no step, no blow; up he rises and bobs there
                GumT -= dt; MoveX = MoveZ = 0; KX = KZ = 0; VY = 0;
                Y += (GumH + Math.Sin(GumT * 3) * .12 - Y) * Math.Min(1, dt * 2.4);
                if (GumT > 0) return;
                b.Cue("pop"); b.Show("bubble", this); GumT = 0; GumDrop = true; VY = 0; // the bubble pops and down he falls
            }
            if (RideH != null) { if (RideOk()) { RemRide(dt); return; } RideOff(); }
            if (ClingTo != null) { Riding(dt); return; } // a toffee on a foe's back
            if (QkT > 0) { QkT -= dt; MoveX = MoveZ = 0; if (QkT > 0) return; Wake = Math.Max(Wake, .2); } // thrown down by the quake
            if (SunT > 0) { SunT -= dt; MoveX = MoveZ = 0; if (SunT > 0) return; Wake = Math.Max(Wake, .2); } // fainted in the heat
            if (PlgT > 0) { PlungeTick(dt); if (Dead) return; if (PlgT > 0) return; } // in the icy water to the waist
            if (FrogT > 0) { FrogT -= dt; MoveX = MoveZ = 0; KX = KZ = 0; if (FrogT > 0) return; FrogT = 0; } // a frog: no step, no blow, no spell (fire and venom still work)
            if (StoneT > 0)
            {
                StoneT -= dt; MoveX = MoveZ = 0;
                if (StoneT > 0) return;
                StoneT = 0;
            }
            if (IceT > 0) { IceT -= dt; MoveX = MoveZ = 0; KX = KZ = 0; if (IceT > 0) return; IceT = 0; } // frozen solid: no step, no blow
            if (SleepT > 0)
            {
                SleepT -= dt; MoveX = MoveZ = 0;
                if (SleepT > 0) return;
                Wake = Math.Max(Wake, .25);
            }
            if (d.Stats.ContainsKey("swallow") && grounded && Gulp == null && (gulpW = (gulpW ?? 2) - dt) <= 0) { var v = PickSwallow(); if (v != null) { Swallow(v); gulpW = d.Stat("swallow"); } else gulpW = .3; } // the sandworm
            if (d.Stats.ContainsKey("grab") && grounded && (grabW = (grabW ?? 2) - dt) <= 0)
            {
                // a kraken's tentacles seize the grabN most valuable foes in reach and haul them in
                var vs = PickGrab();
                if (vs.Count > 0) { b.Cue("grab"); foreach (var v in vs) Grab(v); grabW = d.Stat("grabCd"); } else grabW = .3;
            }
            if (d.Stats.ContainsKey("gaze") && grounded && (gazeT = (gazeT ?? 1.5) - dt) <= 0)
            {
                // a basilisk's gaze turns the gazeN most valuable foes in sight to stone
                var vs = PickGaze();
                if (vs.Count > 0) { b.Cue("stone"); foreach (var v in vs) { v.StoneT = d.Stat("stone"); v.KX = v.KZ = 0; v.MoveX = v.MoveZ = 0; } gazeT = d.Stat("gazeCd"); }
                else gazeT = .3;
            }
            if (d.Stats.ContainsKey("dare") && grounded && !(SilT > 0) && (dareW = (dareW ?? 2) - dt) <= 0) dareW = DareCall() ? d.Stat("dare") : .4; // the gingerbread giant
            if (d.Stats.ContainsKey("moon") && grounded && !(SilT > 0) && (moonW = (moonW ?? 3) - dt) <= 0) moonW = MoonCall() ? d.Stat("moon") : .4; // the moon stag
            if (d.Stats.ContainsKey("hex") && grounded && !(SilT > 0) && (hexW = (hexW ?? 2.5) - dt) <= 0) { var v = PickHex(); if (v != null) { Hex(v); hexW = d.Stat("hex"); } else hexW = .3; } // the enchantress
            if (d.Stats.ContainsKey("bribe") && grounded && !(SilT > 0) && !(Net > 0) && !(SleepT > 0) && (bbT = (bbT ?? 3) - dt) <= 0)
            {
                // the huckster's purse: the bought foe drops its weapon, runs from him and leaves the field
                var v = PickBribe();
                if (v != null) { Bribe(v); bbT = d.Stat("bribe"); } else bbT = .4;
            }
            if (d.Stats.ContainsKey("disarm") && grounded && !(SilT > 0) && !(Net > 0) && !(SleepT > 0) && (dsT = (dsT ?? 2) - dt) <= 0)
            {
                // a gust tears the weapon from the foe who strikes hardest
                var v = PickDisarm();
                if (v != null) { b.Cue("whirl"); v.DisarmT = d.Stat("disarmT"); Attacking = .5; Face = Math.Atan2(v.X - X, v.Z - Z); dsT = d.Stat("disarm"); } else dsT = .4;
            }
            if (d.Stats.ContainsKey("rain") && grounded && !(SilT > 0) && !(Net > 0) && !(SleepT > 0) && (rnT = (rnT ?? 2) - dt) <= 0) rnT = RainOn() ? d.Stat("rain") : .4; // the cloud maiden's rain
            if (d.Stats.ContainsKey("vortex"))
            {
                // a priestess's whirlpool drags the foes in it while it turns; then she waits vortexCd s and picks the next crowd
                if (VxT > 0) { VxT -= dt; VortexPull(dt); }
                else if (grounded && !(SilT > 0) && !(Net > 0) && !(SleepT > 0) && (vcT = (vcT ?? 2.5) - dt) <= 0)
                {
                    var c = PickVortex();
                    if (c != null) { b.Cue("wave"); VxT = d.Stat("vortex"); VX = c.X; VZ = c.Z; vxTk = .5; Attacking = .7; Face = Math.Atan2(c.X - X, c.Z - Z); }
                    vcT = c != null ? d.Stat("vortexCd") : .4;
                }
            }
            if (d.Stats.ContainsKey("hideIn")) { if (InShT > 0) InShT -= dt; if (hidCd > 0) hidCd -= dt; } // the turtle's time in his shell and his rest
            if (d.Stats.ContainsKey("warm")) wmT += dt; // a varan warms up
            if (d.Stats.ContainsKey("forge") && grounded && !(SilT > 0) && !(Net > 0) && (fgW = (fgW ?? 1.5) - dt) <= 0) fgW = ForgeOne() ? d.Stat("forge") : .4;
            if (d.Stats.ContainsKey("soul") && grounded && Souls >= d.Stat("soulN") && !(SilT > 0) && !(Net > 0)) SoulNova();
            if (d.Stats.ContainsKey("swap") && grounded && !(SilT > 0) && !(Net > 0) && (swW = (swW ?? 2.5) - dt) <= 0) swW = SwapOne() ? d.Stat("swap") : .4;
            if (d.Stats.ContainsKey("flare") && grounded && !(SilT > 0) && (flW = (flW ?? 2) - dt) <= 0) flW = FlareUp() ? d.Stat("flare") : .4;
            if (d.Stats.ContainsKey("heave") && grounded && (hvW = (hvW ?? 2) - dt) <= 0) hvW = HeaveOne() ? d.Stat("heave") : .4;
            if (TdT > 0 && !Dead) TinderTick(dt); // tinder smoulders on him; moving fans it
            if (d.Stats.ContainsKey("fence") && !Dead)
            {
                // the summer-lightning maiden links her friends at the front
                if (fnC > 0) fnC -= dt;
                else if (grounded && !(SilT > 0) && !(Net > 0) && !(FearT > 0) && !(SleepT > 0) && !(GrabT > 0) && !b.HookOn(this)) fnC = FenceCast() ? d.Stat("fence") : .4;
            }
            if (d.Stats.ContainsKey("ride") && !Dead && RideH == null && Arc == null)
            {
                // a remora looks for a big friend to ride
                if (ridC > 0) ridC -= dt;
                else if (grounded && !(SilT > 0) && !(Net > 0) && !(FearT > 0) && !(SleepT > 0) && !(GrabT > 0) && !b.HookOn(this)) { var h = RidePick(); ridC = h != null && RideLeap(h) ? 1 : .4; }
            }
            if (d.Stats.ContainsKey("coil") && !Dead)
            {
                // a boa coils round a foe
                if (BcV != null) BoaTick(dt);
                else if (bcC > 0) bcC -= dt;
                else if (grounded && !(SilT > 0) && !(Net > 0) && !(FearT > 0) && !(SleepT > 0) && !(StoneT > 0) && !(IceT > 0)) { var v = BoaPick(); if (v != null) { BoaStart(v); bcC = d.Stat("coilCd"); } else bcC = .3; }
            }
            if (d.Stats.ContainsKey("resc") && !Dead)
            {
                if (rsC > 0) rsC -= dt;
                else if (grounded && !(SilT > 0) && !(Net > 0)) { var a = RescPick(); rsC = a != null && RescPull(a) ? d.Stat("resc") : .3; }
            }
            if (d.Stats.ContainsKey("pest") && !Dead)
            {
                if (pestC > 0) pestC -= dt;
                else if (grounded && !(SilT > 0) && !(Net > 0)) { var c = PestPick(); if (c != null) { PestBurst(c); pestC = d.Stat("pest"); } else pestC = .3; }
            }
            if (d.Stats.ContainsKey("lull") && !Dead) LulTick(dt, grounded);
            if (d.Stats.ContainsKey("lend") && !Dead)
            {
                if (lendC > 0) lendC -= dt;
                else if (Hp <= MaxHp * d.Stat("lendAt") && grounded && !(SilT > 0)) { var v = LendPick(); if (v != null) LendSwap(v); else lendC = .25; }
            }
            if (d.Stats.ContainsKey("duel"))
            {
                if (duelC == null) duelC = d.Stat("duel0"); else if (duelC > 0) duelC -= dt;
                if (duelC <= 0 && DuelW == null && grounded && !Dead && !(SilT > 0) && !(FearT > 0) && !(ConfT > 0)) { var v = DuelPick(); if (v != null) DuelStart(v); else duelC = .4; }
            }
            if (DuelW != null) DuelTick(dt);
            if (d.Stats.ContainsKey("wall") && grounded && !(SilT > 0) && !(SleepT > 0) && !(Net > 0) && (wallW = (wallW ?? 2) - dt) <= 0) wallW = RaiseWall() ? d.Stat("wallCd") : .4; // the ice mason
            if (d.Stats.ContainsKey("charm") && grounded && !(SilT > 0) && (songT = (songT ?? 2) - dt) <= 0)
            {
                // a siren's song: the foe fights for her side for a while
                var v = PickCharm();
                if (v != null) { b.Cue("song"); b.Show("charm", v); b.Charm(v, this); songT = d.Stat("charmCd"); } else songT = .3;
            }
            if (d.Stats.ContainsKey("rage") && !Raged && Hp < MaxHp * d.Stat("rage")) { Raged = true; b.Cue("rage"); b.Show("rage", this); }
            if (d.Stats.ContainsKey("howl") && !Dead && !(Net > 0) && (howlT -= dt) <= 0 && b.Alive(1 - Team).Count(v => Fearable(v) && v.Def.Mass <= Def.Stat("fearMass") && Battle.Sq(v.X - X, v.Z - Z) < (Def.Stat("howlR") + v.R) * (Def.Stat("howlR") + v.R)) >= 2) HowlAt(); // the pack leader howls
            if (d.Stats.ContainsKey("wind") && !Dead)
            {
                // run down, the wind-up soldier stands and winds himself with his key (no step, no blow), then fights on at full speed
                if (!(RwT > 0) && Spr <= 0) { RwT = d.Stat("rewind"); b.Cue("rewind"); }
                if (RwT > 0) { RwT -= dt; MoveX = MoveZ = 0; if (RwT > 0) return; Spr = 1; b.Cue("wound"); }
                SprK = d.Stat("slowK") + (d.Stat("fastK") - d.Stat("slowK")) * Spr; SprV = .8 + .4 * Spr;
            }
            Cd -= dt * (SprK != 0 ? SprK : 1) * (Rooted ? d.Stat("plantK") : 1) * (Haste ? 1.3 : 1) * (Net > 0 ? .5 : 1) * (Cough > 0 ? .5 : 1) * (Raged ? d.Stat("rageCd") : 1) * CurseK * (d.Stats.ContainsKey("warm") ? WarmK() : 1) * (d.Stats.ContainsKey("corner") ? CornerK() : 1);
            if (Swing >= 0)
            {
                // the hammer goes up for windup s, lands, and is lifted back
                double w = d.Stat("windup"), t0 = Swing;
                Swing += dt * (Haste ? 1.3 : 1);
                if (t0 < w && Swing >= w) b.Smash(this);
                if (Swing > w + .55) Swing = -1;
            }
            if (d.Stats.ContainsKey("roar") && grounded)
            {
                // the war cry waits until three foes are close, then rests roar s
                roarT -= dt;
                if (roarT <= 0)
                {
                    double R0 = d.Stat("roarR");
                    var near = b.Alive(1 - Team).Where(f => Battle.Sq(f.X - X, f.Z - Z) < (R0 + f.R) * (R0 + f.R)).ToList();
                    if (near.Count >= 3) { b.Roar(this, near); roarT = d.Stat("roar"); } else roarT = .3;
                }
            }
            if (d.Stats.ContainsKey("vent") && grounded)
            {
                // a steam suit vents when two foes are close, then builds pressure for ventCd s
                ventW = (ventW ?? 1.5) - dt;
                if (ventW <= 0)
                {
                    double R0 = d.Stat("vent");
                    var near = b.Alive(1 - Team).Where(f => !f.Dead && Battle.Sq(f.X - X, f.Z - Z) < (R0 + f.R) * (R0 + f.R)).ToList();
                    if (near.Count >= 2)
                    {
                        foreach (var f in near)
                        {
                            double dx = f.X - X, dz = f.Z - Z;
                            f.Hurt(d.Stat("ventDmg") * b.Rand(.85, 1.15), dx != 0 ? dx : .01, dz, d.Stat("ventKnock"), 1.2, false, this);
                        }
                        b.Cue("steam"); Attacking = .8; ventW = d.Stat("ventCd");
                    }
                    else ventW = .3;
                }
            }
            if (d.Stats.ContainsKey("trap") && grounded)
            {
                // a trapper tosses a trap at a foe trapMin to 11 m off every trapCd s, at most trapN set at once
                tossT = (tossT ?? .6) - dt;
                if (tossT <= 0)
                {
                    var f0 = Target; bool ok = false;
                    if (f0 != null && !f0.Dead && f0.Team != Team && !f0.Def.Has("fly") && b.Traps.Count(q => q.Src == this) < d.Stat("trapN"))
                    {
                        double dd = Battle.Hypot(f0.X - X, f0.Z - Z);
                        if (dd > d.Stat("trapMin") && dd < 11)
                        {
                            double a = Math.Max(1, Math.Min(d.Stat("trap"), dd - 1.5)), dx = (f0.X - X) / dd, dz = (f0.Z - Z) / dd;
                            b.ShootAt(this, X + dx * a, Z + dz * a, "trap");
                            Attacking = .3; Face = Math.Atan2(dx, dz); ok = true;
                        }
                    }
                    tossT = ok ? d.Stat("trapCd") : .3;
                }
            }
            if (d.Stats.ContainsKey("fling") && grounded)
            {
                // a bouncer waits for a light foe in reach, then rests `fling` s
                flT = (flT ?? 1.5) - dt;
                if (flT <= 0) { var t0 = Target; if (CanSnatch(t0)) { Fling(t0, PickFling(t0)); flT = d.Stat("fling"); } else flT = .3; }
            }
            if (d.Stats.ContainsKey("snatch") && grounded)
            {
                // a griffin waits for a light foe in front of it, then rests `snatch` s
                snT = (snT ?? 2) - dt;
                if (snT <= 0) { var t0 = Target; if (CanSnatch(t0)) { Snatch(t0); snT = d.Stat("snatch"); } else snT = .3; }
            }
            if (d.Stats.ContainsKey("segN")) { DragonTrail(); if (grounded && (swpT = (swpT ?? .5) - dt) <= 0) { swpT = d.Stat("sweepCd"); DragonSweep(); } } // the paper dragon
            if (d.Stats.ContainsKey("leap") && grounded) { lpT = (lpT ?? 2) - dt; if (lpT <= 0) lpT = LeapAt() ? d.Stat("leap") : .4; } // the jelly king springs
            if (d.Stats.ContainsKey("grow")) b.DruseTick(this, dt); // a druse: the eighth crystal bursts them all
            if (d.Stats.ContainsKey("prick") && (prT = (prT ?? .5) - dt) <= 0)
            {
                // a thorn bush: every second his thorns prick each foe pressed against him
                prT = 1;
                foreach (var f in b.Alive(1 - Team).ToList())
                {
                    if (f.Dead || f.Under || f.Inside != null || f.Def.Has("ethereal") || f.Y > 1.2) continue;
                    double dx = f.X - X, dz = f.Z - Z, pr = d.Stat("prickR") + R + f.R;
                    if (dx * dx + dz * dz > pr * pr) continue;
                    f.Hurt(d.Stat("prick") * b.Rand(.85, 1.15), dx != 0 ? dx : .01, dz, .3, 0, false, this);
                }
            }
            if (d.Stats.ContainsKey("seeds") && sdN > 0 && (sdT -= dt) <= 0)
            {
                // the rest of the volley, at the same foe while it stands
                var t0 = sdTg;
                if (t0 != null && !t0.Dead && !t0.Removed && !t0.Under && t0.Inside == null && t0.Team != Team && !(Net > 0) && Wake <= 0) { b.Cue("seed"); b.Shoot(this, t0, "seed"); sdN--; sdT = d.Stat("seedGap"); Attacking = .3; }
                else sdN = 0;
            }
            if (d.Stats.ContainsKey("plant"))
            {
                // with a foe in reach for `plant` s he puts down roots; with none in reach for `unplant` s, or lifted off the ground, he pulls them up
                var t0 = Target;
                bool inR = t0 != null && !t0.Dead && t0.Team != Team && Battle.Hypot(t0.X - X, t0.Z - Z) < FogR(d) + R + t0.R + .3; // in the fog, only a foe he can see
                if (Rooted) { if (!grounded || GrabT > 0 || b.HookOn(this)) Uproot(); else if (inR) urT = 0; else if ((urT += dt) >= d.Stat("unplant")) Uproot(); }
                else if (inR && grounded && !(Net > 0) && !(FearT > 0) && Wake <= 0 && Battle.Hypot(KX, KZ) < 1)
                {
                    if ((rtT += dt) >= d.Stat("plant")) { Rooted = true; rtT = 0; urT = 0; KX = KZ = 0; b.Cue("plant"); }
                }
                else rtT = 0;
            }
            if (d.Stats.ContainsKey("bell") && grounded)
            {
                // a clock-giant: every `bell` s, with two foes near whose time can still be slowed, he strikes the bell
                bellT = (bellT ?? 1.5) - dt;
                if (bellT <= 0) { bool ok = Wake <= 0 && !(SilT > 0) && !(Net > 0) && RingBell(); bellT = ok ? d.Stat("bell") : .4; }
            }
            if (BellA > 0) BellA = Math.Max(0, BellA - dt * .6);
            if (d.Stats.ContainsKey("ward") && grounded)
            {
                // a star giant: every `ward` s, while a foe is near, star shields on the friends round him who need them
                wdT = (wdT ?? 1) - dt;
                if (wdT <= 0) { bool ok = Wake <= 0 && !(SilT > 0) && !(Net > 0) && CastWard(); wdT = ok ? d.Stat("ward") : .4; }
            }
            if (d.Stats.ContainsKey("blink") && grounded)
            {
                // a star knight waits until a foe he may leap to stands blinkMin to blinkR m off, then rests `blink` s
                blT = (blT ?? 1.5) - dt;
                if (blT <= 0)
                {
                    bool ok = false;
                    if (Wake <= 0 && !(Net > 0) && !(RootT > 0) && !(FearT > 0) && !(SilT > 0) && !Hold && Battle.Hypot(KX, KZ) < 2.5)
                    {
                        var t0 = Target;
                        bool busy = t0 != null && !t0.Dead && t0.Team != Team && Battle.Hypot(t0.X - X, t0.Z - Z) < d.Range + R + t0.R + .6;
                        var v = PickBlink(busy); if (v != null) ok = BlinkAt(v);
                    }
                    blT = ok ? d.Stat("blink") : .3;
                }
            }
            if (d.Stats.ContainsKey("wave") && grounded)
            {
                // a triton's wave waits until two foes stand in its path, then rests waveCd s
                waveT = (waveT ?? 1.5) - dt;
                if (waveT <= 0) { if (PickWave(out var wx, out var wz, out var hit)) { WaveRoll(wx, wz, hit); waveT = d.Stat("waveCd"); } else waveT = .3; }
            }
            if (d.Stats.ContainsKey("rootR") && grounded)
            {
                // a treant's roots wait until two foes are close, then rest rootCd s
                rootW = (rootW ?? 1.5) - dt;
                if (rootW <= 0)
                {
                    double R0 = d.Stat("rootR");
                    var near = b.Alive(1 - Team).Where(f => !f.Dead && Battle.Sq(f.X - X, f.Z - Z) < (R0 + f.R) * (R0 + f.R)).ToList();
                    if (near.Count >= 2) { Roots(near); rootW = d.Stat("rootCd"); } else rootW = .3;
                }
            }
            if (d.Stats.ContainsKey("regrow") && !Dead && !(BurnT > 0) && !(VenomT > 0) && Hp < MaxHp) Hp = Math.Min(MaxHp, Hp + d.Stat("regrow") * dt); // the bark regrows while not on fire
            if (Hold && (holdChk -= dt) <= 0) { holdChk = .2; b.HoldCheck(this); } // the order «Стоять»

            if (!(grounded && (Wake -= dt) <= 0 && Battle.Hypot(KX, KZ) < 2.5) || b.Peace) return;
            Retarget -= dt;
            if (Retarget <= 0 || Target == null || Target.Dead || Target.Under || (Target.Hidden && !Hidden) || (Target.Aloft && d.Kind == "melee") || Target == ClungBy()) { PickTarget(); Retarget = b.Rand(.35, .6); }
            var t = Target;
            if (t == null) return;

            double tdx = t.X - X, tdz = t.Z - Z, dist = Battle.Hypot(tdx, tdz); if (dist == 0) dist = .001;
            double reach = (t.VeilT > 0 && d.Range > 3 && t.Team != Team ? Math.Min(d.Range, VeilSee) : t.Team != Team ? FogR(d) : d.Range) + R + t.R;
            bool want = dist > reach, away = false, canAct = true;
            if (t.Aloft && d.Kind == "melee") { want = dist > reach + 1; canAct = false; } // no blade reaches one in the air
            if (d.Has("fly") && d.Range > 2 && !want && !Battle.OnGround(X, Z)) want = true; // a flier who strikes from afar closes in until there is ground below
            if (d.Kind == "heal" || d.Kind == "aura")
            {
                if (t.Team != Team) { want = dist < 7; away = true; canAct = false; }
                else if (d.Kind == "aura" || t.Hp >= t.MaxHp * .97) { reach = d.Kind == "aura" ? (d.Stats.ContainsKey("brood") || d.Has("mirage") ? 5 : d.Stats.ContainsKey("fence") ? 4 : 2.5) : 3; want = dist > reach; canAct = false; }
            }
            bool rider = d.Id == "rider";
            if (rider)
            {
                // hit and run: after rc s of melee it wheels away (peel) for a new run-up, unless two foes box it in or it faces a braced shield
                Rc -= dt; boxed = 0;
                foreach (var f in b.Alive(1 - Team)) if (Battle.Sq(f.X - X, f.Z - Z) < (R + f.R + .35) * (R + f.R + .35)) boxed++;
                if (Run >= d.Stat("run")) Cd = Math.Min(Cd, 0); // a ready charge strikes on arrival
                if (Peel > 0)
                {
                    Peel -= dt;
                    if (boxed >= 2 || dist > reach + d.Stat("run") * .6) Peel = 0; else want = true;
                    if (Peel <= 0) Rc = d.Stat("rc");
                }
                else if (!want && Rc <= 0 && boxed < 2 && !t.Braced && Run < d.Stat("run"))
                {
                    Peel = d.Stat("peel"); Rc = d.Stat("rc"); peelS = flank != 0 ? flank : (b.Rand(0, 1) < .5 ? -1 : 1); want = true;
                }
            }
            double fx = tdx, fz = tdz, fd = dist;
            if (d.Id == "archer" || d.Id == "falcon" || d.Id == "ranger" || d.Id == "darter" || d.Id == "icewitch" || d.Id == "comet" || d.Id == "sunflower" || d.Id == "shard")
            {
                // an archer steps back from whoever comes too close
                var n = Near;
                if (n != null && !n.Dead) { fx = n.X - X; fz = n.Z - Z; fd = Battle.Hypot(fx, fz); if (fd == 0) fd = .001; }
                if (fd < 2.5) { want = true; away = true; }
            }
            else if (d.Stats.ContainsKey("kite"))
            {
                // a horse archer rides off from the infantry while the horse has wind
                var n = Near;
                if (n != null && !n.Dead) { fx = n.X - X; fz = n.Z - Z; fd = Battle.Hypot(fx, fz); if (fd == 0) fd = .001; }
                if (kiteT == null) kiteT = d.Stat("kite");
                if (n != null && !n.Dead && fd < 3.4 && n.Def.Range < 3 && kiteT > 0) { want = true; away = true; kiteT -= dt; }
                else kiteT = Math.Min(d.Stat("kite"), kiteT.Value + dt * .5);
            }
            else if (d.Id == "hooker" && dist < 2.5) { want = true; away = true; }
            else if (d.Id == "netter" && dist < 3) { want = true; away = true; }
            bool ftOn = d.Stats.ContainsKey("trail") && ftSd > 0 && !away && t.Team != Team && !t.Dead;
            if (d.Stats.ContainsKey("segN") && !away && t.Team != Team) want = true; // the paper dragon runs on through them
            if (ftOn) { ftSd -= dt; want = true; } else if (d.Stats.ContainsKey("trail")) ftSd = 0; // a firetail runs round the foe after a bite
            if (Swing >= 0 && Swing < d.Stat("windup") + .2) want = false; // planted while the hammer goes up and comes down
            if (FearT > 0 && Fearer != null) { fx = Fearer.X - X; fz = Fearer.Z - Z; fd = Battle.Hypot(fx, fz); if (fd == 0) fd = .001; want = true; away = true; canAct = false; } // runs in terror
            bool held = Hold && want && !away; if (held) want = false; // holding its spot: it faces the foe and strikes only what comes within reach
            if (Net > 0 || RootT > 0 || Rooted) want = false; // a tangled fighter, or one held by roots, cannot take a step
            double mx, mz;
            if (away) { mx = -fx / fd; mz = -fz / fd; }
            else
            {
                double gx = t.X, gz = t.Z;
                var map = Battle.Map;
                if (d.Has("fly")) { }
                else if (map.Bridges.Length > 0) BridgeWaypoint(t, ref gx, ref gz); // over the bridge, not into the sea
                else if (map.Fords.Length > 0 && Math.Sign(Z) != Math.Sign(t.Z)) gx = Clamp(gx, map.Fords[0].X0 + .9, map.Fords[0].X1 - .9); // crossing a ford: between its banks, not at the cliff beside it
                else if (map.Lakes.Length > 0) LakeWaypoint(ref gx, ref gz); // round the lake, not into it
                mx = gx - X; mz = gz - Z;
                double ml = Battle.Hypot(mx, mz); if (ml == 0) ml = .001;
                mx /= ml; mz /= ml;
                if (rider) RiderSteer(t, tdx, tdz, dist, gx == t.X && gz == t.Z, ref mx, ref mz, dt);
                if (ftOn)
                {
                    // round the foe, a little in toward him if she drifts off
                    double il = 1 / (dist != 0 ? dist : .001), ex = dist < d.Range + R + t.R + .3 ? 0 : .35;
                    mx = -tdz * il * ftSg + tdx * il * ex; mz = tdx * il * ftSg + tdz * il * ex;
                    double fl = Battle.Hypot(mx, mz); if (fl == 0) fl = 1; mx /= fl; mz /= fl;
                }
            }
            if (b.Blockers.Count > 0)
            {
                // chasing but held against a wall for a second: sidestep along it for a moment (else the fight can freeze there)
                chk -= dt;
                if (chk <= 0)
                {
                    chk = rider ? 2 : 1;
                    if (cx0 != null && want && !away && Battle.Hypot(X - cx0.Value, Z - cz0.Value) < .25 && b.Blockers.Any(q => Battle.Sq(X - q.x, Z - q.z) < (R + 1.2) * (R + 1.2)))
                    { side = rider ? 1.6 : .9; double s0 = sideS == 0 ? 1 : sideS; sideS = rider ? s0 : -s0; }
                    cx0 = X; cz0 = Z;
                }
                if (side > 0 && want && !away) { side -= dt; double o = mx; mx = -mz * sideS; mz = o * sideS; }
            }
            if (d.Stats.ContainsKey("segN") && want && !away) { double w = Math.Sin(wvP += dt * 1.7) * .45, c = Math.Cos(w), sn = Math.Sin(w), o = mx; mx = o * c + mz * sn; mz = -o * sn + mz * c; } // he weaves as he runs
            double goalFace = (want && !away) || (want && FearT > 0) ? Math.Atan2(mx, mz) : Math.Atan2(tdx, tdz); // the frightened turn tail
            double df = goalFace - Face;
            while (df > Math.PI) df -= Math.PI * 2;
            while (df < -Math.PI) df += Math.PI * 2;
            double turn = d.Stats.ContainsKey("segN") ? 1.7 : d.Id == "catapult" || d.Id == "ballista" || d.Id == "beast" || d.Id == "mammoth" || d.Id == "sandworm" ? 3 : rider ? 5 : 9;
            Face += Clamp(df, -turn * dt, turn * dt);
            bool moving = false;
            if (want)
            {
                double k = 1;
                if (rider || d.Stats.ContainsKey("segN")) { k = Clamp(Math.Cos(df - Clamp(df, -turn * dt, turn * dt)), .3, 1); mx = Math.Sin(Face); mz = Math.Cos(Face); } // a mount rides where it faces: wide arcs
                double s = Speed * k * SprV * (Haste ? 1.15 : 1) * (Raged ? d.Stat("rageSpd") : 1) * (away ? (FearT > 0 ? 1.05 : d.Stats.ContainsKey("kite") ? .9 : .35) : 1) * (Slow > 0 ? .65 : 1) * CurseS * (d.Stats.ContainsKey("warm") ? WarmK() : 1) * (FrostT > 0 ? .75 : 1)
                    * (!d.Has("fly") && Battle.Map.Wading(X, Z) ? Field.FordSlow : 1) * (!d.Has("fly") && Battle.Map.Bush.Length > 0 && Battle.Map.InBush(X, Z) ? Field.BushSlow : 1) * (Battle.Map.Tide ? TideSpd() : 1); // wading, pushing through bushes, in the tide
                double nx = X + mx * s * dt, nz = Z + mz * s * dt, ox = X, oz = Z;
                if (d.Has("fly") || Battle.OnGround(nx, nz)) { X = nx; Z = nz; }
                else if (Battle.Map.Lanes || Battle.Map.Lakes.Length > 0) LaneSlide(mx * s * dt, mz * s * dt); // slide along the edge, round notches
                else if (Battle.OnGround(nx, Z)) X = nx;
                else if (Battle.OnGround(X, nz)) Z = nz;
                MoveX = mx * s; MoveZ = mz * s; moving = true;
                if (d.Stats.ContainsKey("dive")) airRun = Math.Min(8, airRun + Battle.Hypot(X - ox, Z - oz)); // a harpy's flight before a dive
                if (d.Stats.ContainsKey("trail")) TrailStep(ox, oz); // a firetail's burning trail
                if (rider)
                {
                    // run-up: the ground really covered since the last step (after crowding pushed it back)
                    if (rpx != null) { double was = Run; Run += Battle.Hypot(ox - rpx.Value, oz - rpz.Value); if (was < d.Stat("run") && Run >= d.Stat("run")) b.Cue("gallop"); } // the full charge is heard
                    rpx = ox; rpz = oz;
                }
            }
            else if (canAct && !held && Cd <= 0 && Math.Abs(df) < .6 && !(DisarmT > 0) && !(b.Regs.Count > 0 && RegWait())) // near a registrar a foe waits his turn
            {
                Cd = d.Cooldown * b.Rand(.9, 1.1);
                Attack(t, tdx / dist, tdz / dist);
            }
            if (moving && d.Kind == "spin" && !held && Cd <= 0 && !(DisarmT > 0) && !(Net > 0) && b.Alive(1 - Team).Any(v => !v.Dead && !v.Under && Battle.Sq(v.X - X, v.Z - Z) < (Def.Stat("spinR") + v.R) * (Def.Stat("spinR") + v.R)))
            { Cd = d.Cooldown * b.Rand(.9, 1.1); SpinAt(); } // the whirl strikes on the move too
            if (!moving) rpx = null; // a rider that stops starts its run-up count afresh
        }

        internal void LoseRunUp() { Run = 0; rpx = null; }

        /// <summary>
        /// Round a lake: nothing when the straight way stays dry; else a point on the shore, the tangent from afar, a step round it
        /// near, on the side the goal lies (the prototype's lakeWaypoint).
        /// </summary>
        /// <summary>The arena's wall stops a push at the rim; it bounces one back a little, and a hard knock against it hurts.</summary>
        void WallStop()
        {
            var c = Battle.Map.Circles[0]; double Rw = c.R - .4 - (Def.Radius != 0 ? Def.Radius : .4), dx = X - c.X, dz = Z - c.Z, L = Battle.Hypot(dx, dz);
            if (L <= Rw) return;
            double nx = dx / L, nz = dz / L, o = KX * nx + KZ * nz; X = c.X + nx * Rw; Z = c.Z + nz * Rw;
            if (o <= 0) return;
            KX -= o * nx * 1.4; KZ -= o * nz * 1.4;
            if (o > Field.WallHard && !Dead) b.Cue("thud"); if (o > Field.WallHard && !Dead) Hurt(o * Field.WallK, -nx, -nz, 0, 0, false, null);
        }

        /// <summary>How far a shooter's strike reaches the foe he can see: in the fog no farther than FogSee m.</summary>
        double FogR(UnitDef d)
        {
            double r = Battle.Map.Fog && d.Range > 3 ? Math.Min(d.Range, Field.FogSee) : d.Range;
            return Battle.Map.Hills.Length > 0 && d.Range > 3 && OnHill() ? r * Field.HillK : r; // farther from a hill
        }

        /// <summary>On a hill's upper tier or its top, and on his feet.</summary>
        internal bool OnHill()
        {
            if (Def.Has("fly") || Y > .3 || Under || Inside != null) return false;
            foreach (var q in Battle.Map.Hills) if (Battle.Sq(X - q.x, Z - q.z) < (q.rm + .05) * (q.rm + .05)) return true;
            return false;
        }

        void LakeWaypoint(ref double gx, ref double gz)
        {
            var l = Battle.Map.Lakes[0]; double Rl = l.r + R + .8, ux = X - l.x, uz = Z - l.z, dx = gx - X, dz = gz - Z, len2 = dx * dx + dz * dz;
            if (len2 == 0) len2 = 1e-6;
            double t = Clamp(-(ux * dx + uz * dz) / len2, 0, 1), px = ux + dx * t, pz = uz + dz * t; if (px * px + pz * pz >= Rl * Rl) return;
            double au = Math.Atan2(uz, ux), da = Math.Atan2(gz - l.z, gx - l.x) - au;
            while (da > Math.PI) da -= 2 * Math.PI;
            while (da < -Math.PI) da += 2 * Math.PI;
            double sd = da >= 0 ? 1 : -1, dd = Battle.Hypot(ux, uz), a = au + sd * (dd > Rl + .5 ? Math.Acos(Rl / dd) : .7), rr = Rl + .3;
            gx = l.x + Math.Cos(a) * rr; gz = l.z + Math.Sin(a) * rr;
        }

        /// <summary>The portal this fighter chose to go into a bridge by (lanes fields), -1 for none yet.</summary>
        internal int NavIn = -1;

        /// <summary>Same waypoints as BridgeWaypoint: into a bridge 0.6 m past its mouth, or off its end 1.5 m beyond (the prototype's laneWaypoint).</summary>
        void LaneWaypoint(Fighter t, ref double gx, ref double gz)
        {
            b.NavWalk(this, X, Z, t.X, t.Z, true, out int first, out int ra);
            if (first < 0) return;
            var p = Battle.Map.Nav.P[first]; var br = Battle.Map.Bridges[p.b]; double o = Math.Sign(p.z - (br.Z0 + br.Z1) / 2);
            if (ra < 0) { gx = Clamp(X, br.X0 + .7, br.X1 - .7); gz = p.z + o * 1.5; return; }
            NavIn = first; gx = Clamp(X, br.X0 + .9, br.X1 - .9); gz = p.z - o * .6;
        }

        /// <summary>Blocked by the water on a lanes field: turn up to 90° either way, smaller turns first (the prototype's laneSlide).</summary>
        void LaneSlide(double dx, double dz)
        {
            foreach (var a in new[] { .5, -.5, 1, -1, 1.5, -1.5 })
            {
                double c = Math.Cos(a), s = Math.Sin(a), x = X + dx * c - dz * s, z = Z + dx * s + dz * c;
                if (Battle.OnGround(x, z)) { X = x; Z = z; return; }
            }
        }

        /// <summary>How far a foe is when picking one: straight if in reach, else (on a lanes field) the walking length.</summary>
        double Way(Fighter f, double dd)
        {
            if (!Battle.Map.Lanes) return dd;
            double e = Battle.Hypot(f.X - X, f.Z - Z);
            return e <= Def.Range + R + f.R ? e : b.NavWalk(this, X, Z, f.X, f.Z, false, out _, out _);
        }

        /// <summary>
        /// Bridges run along z: on a bridge, walk off its far end; else head for the nearest bridge between us and the target
        /// (the prototype's bridgeWaypoint).
        /// </summary>
        void BridgeWaypoint(Fighter t, ref double gx, ref double gz)
        {
            if (Battle.Map.Lanes) { LaneWaypoint(t, ref gx, ref gz); return; } // parallel bridges: the route is chosen
            Area? best = null; double bd = 1e9;
            foreach (var br in Battle.Map.Bridges)
            {
                double bz = (br.Z0 + br.Z1) / 2, hl = (br.Z1 - br.Z0) / 2;
                if (X > br.X0 && X < br.X1 && Math.Abs(Z - bz) < hl + .2)
                {
                    if (Math.Abs(t.Z - bz) > hl) { gx = Clamp(X, br.X0 + .7, br.X1 - .7); gz = bz + Math.Sign(t.Z - bz) * (hl + 1.5); }
                    return;
                }
                bool across = Math.Sign(t.Z - bz) != Math.Sign(Z - bz) || (Math.Abs(t.Z - bz) < hl && t.X > br.X0 && t.X < br.X1);
                if (across && Math.Abs(Z - bz) < bd) { bd = Math.Abs(Z - bz); best = br; }
            }
            if (best == null) return;
            var q = best.Value; double qz = (q.Z0 + q.Z1) / 2;
            gx = Clamp(X, q.X0 + .9, q.X1 - .9); gz = qz + Math.Sign(Z - qz) * ((q.Z1 - q.Z0) / 2 - .6);
        }

        static bool Roomy(double x, double z, double m) =>
            Battle.OnGround(x, z) && Battle.OnGround(x + m, z) && Battle.OnGround(x - m, z) && Battle.OnGround(x, z + m) && Battle.OnGround(x, z - m);

        /// <summary>
        /// A rider's path: wheeling away it turns aside from the target; charging it swings round the foes in its way,
        /// to the side where they are fewer (the prototype's riderSteer). Near a bridge, or while heading for one, it rides straight.
        /// </summary>
        void RiderSteer(Fighter t, double dx, double dz, double dist, bool direct, ref double mx, ref double mz, double dt)
        {
            flankT -= dt;
            if (Peel > 0)
            {
                double ax = -dx / dist, az = -dz / dist;
                foreach (var a in new[] { .7 * peelS, -.7 * peelS, 0 })
                {
                    double c = Math.Cos(a), sn = Math.Sin(a);
                    mx = ax * c - az * sn; mz = ax * sn + az * c;
                    if (a == 0 || (!Battle.Map.ByBridge(X, Z) && Roomy(X + mx * 2.5, Z + mz * 2.5, 1.3))) { if (a != 0) peelS = Math.Sign(a); break; }
                }
                return;
            }
            if (!direct || dist < 3.5 || Battle.Map.ByBridge(X, Z)) { if (flankT <= 0) flank = 0; return; }
            double px = -mz, pz = mx, lat = 0; int n = 0;
            foreach (var f in b.Alive(1 - Team))
            {
                if (f == t) continue;
                double ox = f.X - X, oz = f.Z - Z, a = ox * mx + oz * mz;
                if (a < -.5 || a > Math.Min(dist - 1, 9)) continue;
                double sd = ox * px + oz * pz;
                if (Math.Abs(sd) > 2.2 + f.R + R) continue;
                lat += sd; n++;
            }
            if (n == 0) { if (flankT <= 0) flank = 0; return; }
            if (flank == 0 || flankT <= 0)
            {
                flank = Math.Abs(lat / n) > .6 ? (lat > 0 ? -1 : 1) : flank != 0 ? flank : (b.Rand(0, 1) < .5 ? -1 : 1);
                flankT = 1.2;
            }
            for (int k = 0; k < 2; k++)
            {
                double sx = mx + px * flank * 1.3, sz = mz + pz * flank * 1.3, L = Battle.Hypot(sx, sz);
                sx /= L; sz /= L;
                if (Roomy(X + sx * 2.5, Z + sz * 2.5, 1.6) && !Battle.Map.ByBridge(X + sx * 2.5, Z + sz * 2.5)) { mx = sx; mz = sz; return; }
                flank = -flank; flankT = 1.2; // no room that way: try the other side, else ride straight
            }
        }

        /// <summary>After a run of `run` metres the rider's next hit is a charge, unless a braced shield or a pike takes it.</summary>
        void RiderStrike(Fighter t, double nx, double nz)
        {
            var d = Def;
            bool charged = Run >= d.Stat("run");
            Attacking = .3; Run = 0;
            if (charged && (t.Braced || t.Def.Has("pike")))
            {
                // stopped cold: plain damage, no push; the rider is thrown back and dazed (and runs onto a pike's point)
                b.Cue("clank"); b.Cue("thud"); t.Hurt(d.Damage * b.Rand(.85, 1.15), nx, nz, 0, 0, false, this);
                if (t.Def.Has("pike") && !t.Dead) Hurt(t.Def.Damage * (t.Def.Versus.TryGetValue("rider", out var v) ? v : 1), -nx, -nz, 0, 0, false, t);
                KX -= nx * 2; KZ -= nz * 2; Wake = d.Stat("stun"); Rear = d.Stat("stun"); Peel = 0; Rc = d.Stat("rc");
            }
            else if (charged)
            {
                b.Cue("lance"); b.Show("lance", t, 0, Math.Atan2(nx, nz)); t.Hurt(d.Stat("charge") * b.Rand(.9, 1.1), nx, nz, d.Stat("cknock"), d.Stat("clift"), false, this);
                Rc = d.Stat("rc");
            }
            else { b.Cue("clack"); t.Hurt(d.Damage * b.Rand(.85, 1.15), nx, nz, d.Stat("knock"), .8, false, this); }
        }

        void Attack(Fighter t, double nx, double nz)
        {
            var d = Def;
            if (Hot != null) HeatUp(); // struck in a sun priest's heat
            if (d.Stats.ContainsKey("wind")) Spr = Math.Max(0, Spr - 1 / d.Stat("wind")); // every blow lets the spring run down a little
            if (d.Stats.ContainsKey("stick") && !(StickT > 0) && CanStick(t) && t.Team != Team) { StickOn(t); return; } // a toffee leaps on his back
            if (d.Stats.ContainsKey("toss") && !(tsT > 0) && !t.Def.Has("fly") && !t.Def.Has("ethereal") && t.Def.Mass <= 2.5 && t.Y < .3)
            {
                // a beetle's horn throws the foe high into the air
                Attacking = .3; tsT = d.Stat("toss");
                if (t.Dodged()) return; b.Cue("thud");
                t.Hurt(d.Damage * d.Stat("tossF") * b.Rand(.9, 1.1), nx, nz, d.Stat("tossKnock"), d.Stat("tossLift"), false, this);
                if (!t.Dead) t.Wake = Math.Max(t.Wake, .8);
                return;
            }
            switch (d.Kind)
            {
                case "melee":
                    Attacking = .3;
                    double amb = Hidden ? d.Stat("ambush") : d.Stats.ContainsKey("dive") && airRun >= d.Stat("diveRun") ? d.Stat("dive") : 1;
                    if (Hidden) Hidden = false; // a chameleon shows himself with his blow from hiding
                    if (d.Stats.ContainsKey("dive")) airRun = 0; // a harpy's dive after a long flight
                    if (t.Dodged()) break; b.Cue("clack");
                    if (d.Stats.ContainsKey("chill")) t.Slow = Math.Max(t.Slow, d.Stat("chill")); // a ghost's icy touch
                    bool cull = d.Stats.ContainsKey("cull") && t.Hp < t.MaxHp * d.Stat("cull");
                    double hp0 = t.Hp; b.fellOver = 0; if (cull) { b.Cue("smash"); b.Show("cull", t); }
                    bool bst = d.Stats.ContainsKey("backstab") && BackOf(t, this);
                    t.Hurt(d.Damage * (bst ? d.Stat("backstab") : 1) * amb * b.Rand(.85, 1.15) * (d.Versus.TryGetValue(t.Def.Id, out var vs) ? vs : 1) * (cull ? d.Stat("cullK") : 1) * (Feast > 0 ? 1 + d.Stat("feast") * Feast : 1) * (TallN > 0 ? 1 + d.Stat("tallK") * TallN : 1)
                        * (d.Stats.ContainsKey("mob") ? 1 + d.Stat("mob") * MobCount() : 1) * (CnN > 0 ? 1 + d.Stat("cornK") * CnN : 1) * (d.Stats.ContainsKey("bounty") ? BountyK(t) : 1) * (d.Stats.ContainsKey("jack") ? DiceRoll() : 1) + (d.Stats.ContainsKey("grudge") ? SpendGrudge() : 0),
                        nx, nz, d.Stat("knock") * (amb > 1 ? 2 : 1) * (d.Stats.ContainsKey("jack") ? (dc6 ? 2.5 : dc1 ? 0 : 1) : 1), .8, false, this);
                    if (d.Stats.ContainsKey("transfuse") && hp0 > t.Hp) Transfuse(t);
                    if (d.Stats.ContainsKey("doom") && hp0 > t.Hp && !t.Dead) DoomBite(t);
                    if (d.Stats.ContainsKey("slick") && hp0 > t.Hp && !t.Dead) Glaze(t);
                    if (d.Stats.ContainsKey("stink") && hp0 > t.Hp && !t.Dead) StinkOn(t);
                    if (d.Stats.ContainsKey("alarmT") && hp0 > t.Hp && !t.Dead) AlarmOn(t);
                    if (d.Stats.ContainsKey("hitchDmg") && hp0 > t.Hp && !t.Dead) t.HitchOn(this, 1);
                    if (d.Stats.ContainsKey("spireL") && hp0 > t.Hp) b.SpireHit(this, t, hp0 - t.Hp);
                    if (d.Stats.ContainsKey("gate") && hp0 > t.Hp && !(gateT > 0)) { var g = GatePick(); if (g != null) GateSend(g); }
                    if (d.Stats.ContainsKey("pendK") && hp0 > t.Hp && PndS > 0) { double c = Math.Min(PndS, d.Stat("pendCut")); PndS -= c; } // his blow swings the pendulum back
                    if (d.Stats.ContainsKey("rash") && !t.Dead) RashOn(t);
                    if (d.Stats.ContainsKey("nameK") && !t.Dead) NameOn(t);
                    if (d.Stats.ContainsKey("pastT")) b.Past.Add(new Battle.PastThrust { U = this, Team = Team, X = t.X, Z = t.Z, PX = X, PZ = Z, W = d.Stat("pastT") }); // her shadow will thrust here again
                    if (d.Stats.ContainsKey("trail") && !t.Dead) { ftSd = d.Stat("trailDart"); if (ftSg == 0) ftSg = b.Loose.NextDouble() < .5 ? 1 : -1; } // a firetail darts aside after a bite
                    if (d.Stats.ContainsKey("flare") && !t.Dead) t.Ignite(this, 0); // a kindler's blow sets the foe alight
                    if (d.Stats.ContainsKey("cleave")) Cleave(t);
                    if (d.Stats.ContainsKey("fell") && t.Dead && hp0 > 0) FellChain(t, nx, nz, null, 0);
                    if (d.Stats.ContainsKey("mark") && !t.Dead) MarkFoe(t);
                    if (d.Stats.ContainsKey("tinder")) TinderShake(t);
                    if (d.Stats.ContainsKey("thin") && !t.Dead) CrackIce(t);
                    break;
                case "charge":
                    RiderStrike(t, nx, nz);
                    break;
                case "hook":
                    if (b.HookOn(t)) { Cd = .3; Retarget = 0; }
                    else { Attacking = .3; b.ThrowHook(this, t); }
                    break;
                case "spin":
                    SpinAt();
                    break;
                case "decoy": // a mirage swings, and the blade passes through
                    Attacking = .3;
                    break;
                case "stomp":
                    b.Cue("stomp"); int gored = 0; // the horns throw every foe in reach in front of him
                    Attacking = .3;
                    foreach (var u in b.Alive(1 - Team).ToList())
                    {
                        double dx = u.X - X, dz = u.Z - Z, dd = Battle.Hypot(dx, dz); if (dd == 0) dd = .01;
                        if (dd > d.Range + R + u.R + .6) continue;
                        if ((dx * Math.Sin(Face) + dz * Math.Cos(Face)) / dd < .2) continue;
                        u.Hurt(d.Damage * b.Rand(.85, 1.15), dx, dz, d.Stat("knock"), d.Stat("lift") * b.Rand(.7, 1.3), false, this);
                        b.HoldBreath(++gored, 3, .07); if (d.Has("frostStomp") && !u.Dead) u.Frost(this); // the mammoth's stomp frosts
                    }
                    break;
                case "smash":
                    Attacking = .8;
                    Swing = 0;
                    break;
                case "bolt":
                    Attacking = .3;
                    b.ShootBolt(this, t);
                    break;
                case "arrow":
                    Attacking = .3;
                    if (d.Stats.ContainsKey("focus"))
                    {
                        // each arrow in a row at the same foe strikes focus harder than the last, up to focusMax
                        fcN = fcT == t ? Math.Min((int)d.Stat("focusMax"), fcN + 1) : 0; fcT = t; FcK = 1 + d.Stat("focus") * fcN;
                    }
                    b.Cue("twang"); b.Shoot(this, t, "arrow");
                    if (d.Stats.ContainsKey("twin")) TwinShots(t);
                    break;
                case "boulder":
                case "spore":
                case "ice":
                case "hive":
                case "net":
                case "axe":
                case "fire":
                case "dart":
                case "shard":
                case "glob":
                    Attacking = .3;
                    b.Cue(ThrowCue(d)); b.Shoot(this, t, d.Kind);
                    break;
                case "gum":
                    Attacking = .3; b.BlowGum(this, t);
                    break;
                case "plane":
                    if (PlaneOut != null) { Cd = .15; break; } // one plane at a time
                    Attacking = .3; b.ThrowPlane(this, t);
                    break;
                case "roll":
                    Attacking = .3;
                    b.RollBoulder(this, t);
                    break;
                case "zap":
                    Attacking = .3;
                    Zap(t);
                    break;
                case "shot":
                    Attacking = .3;
                    b.FireShot(this, t);
                    break;
                case "falcon":
                    Attacking = .3;
                    b.SendFalcon(this, t);
                    break;
                case "bomb":
                    b.Explode(this);
                    break;
                case "hush":
                    HushAt(t);
                    break;
                case "breath":
                    BreathAt(t);
                    break;
                case "seed":
                    // the first seed of a volley
                    Attacking = .3; b.Cue("seed"); b.Shoot(this, t, "seed"); sdN = (int)d.Stat("seeds") - 1; sdT = d.Stat("seedGap"); sdTg = t;
                    break;
                case "comet":
                    Attacking = .5;
                    b.Cue("cometCall"); b.Comets.Add(new Battle.Comet { Team = Team, Src = this, X = t.X, Z = t.Z, R = d.Stat("aoe"), T = d.Stat("fall"), Total = d.Stat("fall") });
                    break;
                case "heal":
                    if (SilT > 0) { Cd = .3; break; } // hushed by an owl: no healing
                    int n = 0;
                    foreach (var u in b.Alive(Team))
                    {
                        if (u.Dead || !(u.Hp < u.MaxHp) || u.Slow > 0 || u.VenomT > 0) continue;
                        if ((u.X - t.X) * (u.X - t.X) + (u.Z - t.Z) * (u.Z - t.Z) >= 12.25) continue;
                        double h0 = u.Hp;
                        u.Hp = Math.Min(u.MaxHp, u.Hp + d.Stat("heal"));
                        Healed += u.Hp - h0; n++;
                    }
                    if (n > 0) { Attacking = .3; b.Cue("chime"); } else Cd = .3;
                    break;
            }
        }

        static bool Some(IReadOnlyList<Fighter> of, Func<Fighter, bool> so) { for (int i = 0; i < of.Count; i++) if (so(of[i])) return true; return false; }
        void PickTarget()
        {
            if (DuelW != null && DuelOk()) { Target = DuelW; return; } // in a duel there is no one else
            if (ConfT > 0) { var cf = ConfusedPick(); if (cf != null) { Target = cf; return; } } // befuddled by a dizzycap's spores: he turns on his own side
            if (DareT > 0 && DareOk()) { Target = DareBy; return; } // dared by a gingerbread giant
            Fighter best = null; double bd = 1e9;
            IReadOnlyList<Fighter> foes = b.Alive(1 - Team);
            // the rest of the field leaves two in a duel be; a blade does not go for one in the air
            if (Some(foes, f => f.DuelW != null) && Some(foes, f => f.DuelW == null)) foes = foes.Where(f => f.DuelW == null).ToList();
            if (Def.Range > 3)
            {
                // a shooter does not see a veiled foe farther than VeilSee m while there is anyone else to aim at
                double vS2 = VeilSee * VeilSee;
                if (Some(foes, f => f.VeilT > 0 && Battle.Sq(f.X - X, f.Z - Z) > vS2) && Some(foes, f => !(f.VeilT > 0))) foes = foes.Where(f => !(f.VeilT > 0) || Battle.Sq(f.X - X, f.Z - Z) <= vS2).ToList();
            }
            if (Battle.Map.Fog && Def.Range > 3)
            {
                // in the fog a shooter aims at those he can see while there are any
                double fS2 = (Field.FogSee + 1.5) * (Field.FogSee + 1.5);
                if (Some(foes, f => Battle.Sq(f.X - X, f.Z - Z) <= fS2) && Some(foes, f => Battle.Sq(f.X - X, f.Z - Z) > fS2)) foes = foes.Where(f => Battle.Sq(f.X - X, f.Z - Z) <= fS2).ToList();
            }
            if (Some(foes, f => f.Hidden) && Some(foes, f => !f.Hidden)) foes = foes.Where(f => !f.Hidden).ToList(); // the hidden are looked past while anyone else is in sight
            if (Def.Kind == "melee" && Some(foes, f => f.Aloft) && Some(foes, f => !f.Aloft)) foes = foes.Where(f => !f.Aloft).ToList();
            var rd = ClungBy(); if (rd != null) { var on = rd; foes = foes.Where(f => f != on).ToList(); } // not the toffee on his own back
            // shooters whose shots pass through a ghost aim at someone else while they can
            if (ThruKind.Contains(Def.Kind) && Some(foes, f => f.Def.Has("ethereal")) && Some(foes, f => !f.Def.Has("ethereal"))) foes = foes.Where(f => !f.Def.Has("ethereal")).ToList();
            if (Def.Kind == "heal" || Def.Kind == "aura")
            {
                // a herbalist: the most wounded friend near her; a drummer or a banner: the friend with the most friends round him
                var friends = b.Alive(Team);
                double A2 = Def.Stat("aura") * Def.Stat("aura");
                foreach (var u in friends)
                {
                    if (u == this || u.Def.Kind == "heal" || u.Def.Kind == "aura" || (Def.Stats.ContainsKey("brood") && u.Def.Has("pet")) || u.Def.Has("decoy")) continue; // a queen does not follow her ants into the fight
                    double dd = Way(u, Battle.Hypot(u.X - X, u.Z - Z)), need = 1 - u.Hp / u.MaxHp;
                    double score = Def.Kind == "heal" && need > .03 ? dd - need * 20 : dd + 40;
                    if (Def.Kind == "aura")
                    {
                        int c = 0;
                        foreach (var o in friends) if (o != this && Battle.Sq(o.X - u.X, o.Z - u.Z) < A2) c++;
                        score = dd * .5 - c * 3;
                    }
                    if (score < bd) { bd = score; best = u; }
                }
                if (best != null) { Target = best; return; }
            }
            if (Def.Id == "bomber")
            {
                // the thickest crowd near him, machines and beasts first
                foreach (var f in foes)
                {
                    int c = 0;
                    foreach (var o in foes) if (Battle.Sq(o.X - f.X, o.Z - f.Z) < 6.25) c++;
                    double score = Way(f, Battle.Hypot(f.X - X, f.Z - Z)) * .15 - c * 3 - (f.Def.Id == "beast" || f.Def.Id == "catapult" || f.Def.Id == "ballista" ? 2 : 0);
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "catapult")
            {
                // the densest group in range, armoured foes count less; else the nearest foe
                double R0 = Def.Range + R, A2 = Def.Stat("aoe") * Def.Stat("aoe");
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    double score = Way(f, dd) + b.Rand(0, .8) + 100;
                    if (dd < R0 + f.R)
                    {
                        score = dd * .02;
                        foreach (var o in foes) if (Battle.Sq(o.X - f.X, o.Z - f.Z) < A2) score -= 3 * o.Def.Stat("armor", 1);
                    }
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "rider")
            {
                // back-liners anywhere first, braced shields and beasts last; boxed in by two foes, it fights the nearest
                Fighter near = null; double nd = 1e9;
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    if (dd < nd) { nd = dd; near = f; }
                    double score = Way(f, dd) + b.Rand(0, .8) - Prey(RiderPrey, f) + (f.Braced || f.Def.Has("pike") ? 6 : f.Def.Id == "beast" ? 4 : 0);
                    if (score < bd) { bd = score; best = f; }
                }
                if (boxed >= 2) best = near;
            }
            else if (Def.Id == "steppe")
            {
                // foes in reach first, back-liners before others, armour last; notes the nearest foe to ride away from
                double R0 = Def.Range + R, nd = 1e9;
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    if (dd < nd) { nd = dd; Near = f; }
                    double score = Way(f, dd) + b.Rand(0, .8) - (dd < R0 + f.R ? 6 : 0) - (RiderPrey.ContainsKey(f.Def.Id) ? 3 : 0) + (f.Def.Stats.ContainsKey("armor") ? 5 : 0);
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "hound" || Def.Id == "chameleon" || Def.Id == "harpy")
            {
                // the back line anywhere first, armour and giants last; once two foes are at its throat it fights the nearest
                Fighter near = null; double nd = 1e9; int close = 0;
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    if (dd < nd) { nd = dd; near = f; }
                    if (dd < R + f.R + .2) close++;
                    double score = (Def.Has("fly") ? dd : Way(f, dd)) + b.Rand(0, .8) - .7 * Prey(RiderPrey, f) + (f.Def.Stats.ContainsKey("armor") ? 4 : 0) + (f.Def.Id == "beast" || f.Def.Id == "chief" ? 6 : 0);
                    if (score < bd) { bd = score; best = f; }
                }
                if (close >= 2) best = near;
            }
            else if (Def.Id == "comet")
            {
                // the thickest knot of foes in reach, away from a comet of her side already falling there; notes the nearest foe to step back from
                double Rr = Def.Range + R, A2 = (Def.Stat("aoe") + .5) * (Def.Stat("aoe") + .5), nd = 1e9;
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    if (dd < nd) { nd = dd; Near = f; }
                    double score = Way(f, dd) + b.Rand(0, .8) + 100;
                    if (dd < Rr + f.R)
                    {
                        score = dd * .05;
                        foreach (var o in foes) if (Battle.Sq(o.X - f.X, o.Z - f.Z) < A2) score -= 3;
                        foreach (var c in b.Comets) if (c.Team == Team && Battle.Sq(c.X - f.X, c.Z - f.Z) < A2) score += 8;
                    }
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "owl")
            {
                // the foe whose ring holds the most casters not yet hushed, else the thickest knot of foes; foes in reach first
                double Rr = Def.Range + R, A2 = (Def.Stat("hushR") + .3) * (Def.Stat("hushR") + .3);
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z), score = dd * .25 + b.Rand(0, .8) + (dd < Rr + f.R ? 0 : 5);
                    foreach (var o in foes) if (Battle.Sq(o.X - f.X, o.Z - f.Z) < A2) score -= Hushable(o) && !(o.SilT > 1.2) ? 4 : 1;
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "bee" || Def.Id == "puffball" || Def.Id == "slinger")
            {
                // the densest group in range (armour does not matter to bees), not one already in a friendly swarm; else walk to the nearest foe
                double R0 = Def.Range + R, A2 = (Def.Stat("aoe") + .3) * (Def.Stat("aoe") + .3);
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    double score = Way(f, dd) + b.Rand(0, .8) + 100;
                    if (dd < R0 + f.R)
                    {
                        score = dd * .02;
                        foreach (var o in foes) if (Battle.Sq(o.X - f.X, o.Z - f.Z) < A2) score -= 3;
                        if (Def.Id == "bee" ? b.InSwarm(f, Team) : b.InCloud(f, Team)) score += 6;
                    }
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "toffee")
            {
                // the nearest foe she can stick to (counted 4 m nearer), else the nearest foe
                foreach (var f in foes) { double dd = Way(f, Battle.Hypot(f.X - X, f.Z - Z)) + b.Rand(0, .8) - (CanStick(f) ? 4 : 0); if (dd < bd) { bd = dd; best = f; } }
            }
            else if (Def.Id == "gummer")
            {
                // the most valuable foe in reach she can lift, the nearest of equals; else the nearest foe
                double R0 = Def.Range + R;
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z), score = Way(f, dd) + b.Rand(0, .8) + 100;
                    if (dd < R0 + f.R && b.Gumable(f, Def, false)) score = dd * .05 - f.Def.Cost * .1;
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "planer")
            {
                // the foe in reach whose line from her holds the most foes (out to planeOver past him); else walk to the nearest
                double R0 = Def.Range + R;
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    double score = Way(f, dd) + b.Rand(0, .8) + 100;
                    if (dd < R0 + f.R)
                    {
                        score = dd * .02; double l0 = dd != 0 ? dd : 1, ux = (f.X - X) / l0, uz = (f.Z - Z) / l0, far = dd + Def.Stat("planeOver");
                        foreach (var o in foes) { double ox = o.X - X, oz = o.Z - Z, al = ox * ux + oz * uz; if (al > 0 && al < far && Math.Abs(ox * uz - oz * ux) < o.R + .4) score -= 3; }
                    }
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "netter")
            {
                // chargers and heavy hitters within reach first, more for each other foe the net would also catch; not one already tangled
                double R0 = Def.Range + R, A2 = (Def.Stat("aoe") + .4) * (Def.Stat("aoe") + .4);
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    double score = Way(f, dd) + b.Rand(0, .8) + 100;
                    if (dd < R0 + f.R)
                    {
                        score = dd * .05 - Prey(NetPrey, f);
                        foreach (var o in foes) if (o != f && Battle.Sq(o.X - f.X, o.Z - f.Z) < A2) score -= 2;
                        if (f.Net > 1) score += 8;
                    }
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "falcon")
            {
                // back-liners first (it walks up to reach them), not one already put off its stroke, armour last; notes the nearest foe to step back from
                double R0 = Def.Range + R, nd = 1e9;
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    if (dd < nd) { nd = dd; Near = f; }
                    double score = Way(f, dd) + b.Rand(0, .8) - 1.5 * Prey(FalconPrey, f) + (f.Def.Stats.ContainsKey("armor") ? 12 : 0) + (f.Cd > 1 ? 4 : 0) - (dd < R0 + f.R ? 3 : 0);
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "hooker")
            {
                // back-liners within reach first; braced shields and beasts last; never two hooks on one victim
                double R0 = Def.Range + 2;
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    double score = Way(f, dd) + b.Rand(0, .8) - (HookPrey.ContainsKey(f.Def.Id) && dd < R0 + f.R ? HookPrey[f.Def.Id] : 0)
                                   + (f.Def.Id == "beast" ? 6 : f.Braced ? 4 : 0) + (b.HookOn(f) ? 100 : 0);
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "ballista")
            {
                // the foe whose line holds the most others (a column), armour counts more; else walk to the nearest foe
                double R0 = Def.Range + R;
                foreach (var f in foes)
                {
                    double dx = f.X - X, dz = f.Z - Z, dd = Battle.Hypot(dx, dz); if (dd == 0) dd = .01;
                    double score = Way(f, dd) + b.Rand(0, .8) + 100;
                    if (dd < R0 + f.R)
                    {
                        double ux = dx / dd, uz = dz / dd;
                        score = dd * .02;
                        foreach (var o in foes)
                        {
                            double ox = o.X - X, oz = o.Z - Z, along = ox * ux + oz * uz;
                            if (along < 0 || along > R0 + 4) continue;
                            if (Math.Abs(ox * uz - oz * ux) < o.R + .35) score -= 3 * (o.Def.Stats.ContainsKey("armor") ? 1.5 : 1);
                        }
                    }
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "icewitch")
            {
                // foes in reach first, the frostiest first (the next shard may freeze it), the frozen and those frost does not take last; notes the nearest foe to step back from
                double R0 = Def.Range + R, nd = 1e9;
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    if (dd < nd) { nd = dd; Near = f; }
                    double score = Way(f, dd) + b.Rand(0, .8) - (dd < R0 + f.R ? 8 : 0) - (f.FrostT > .5 ? 2.5 * f.FrostN : 0) + (f.IceT > .4 ? 6 : 0) + (NoFrost(f) ? 7 : 0);
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "darter")
            {
                // foes in reach first, the least poisoned first, the undead last; notes the nearest foe to step back from
                double R0 = Def.Range + R, nd = 1e9;
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    if (dd < nd) { nd = dd; Near = f; }
                    double score = Way(f, dd) + b.Rand(0, .8) - (dd < R0 + f.R ? 8 : 0) + (f.VenomT > .8 ? 2.5 * f.VenomN : 0) + (f.Def.Race == "undead" ? 7 : 0);
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "headhunter")
            {
                // within 8 m the dearest foe (each coin of its cost counts .06 m nearer); else the nearest
                foreach (var f in foes)
                {
                    double dd = Way(f, Battle.Hypot(f.X - X, f.Z - Z)) + b.Rand(0, .8), sc = dd > 8 ? dd : dd - f.Def.Cost * .06;
                    if (sc < bd) { bd = sc; best = f; }
                }
            }
            else if (Def.Id == "snaketooth")
            {
                // within 9 m a foe whose back is turned to him counts 5 m nearer, one busy with another 1.5 m more; else the nearest
                foreach (var f in foes)
                {
                    double dd = Way(f, Battle.Hypot(f.X - X, f.Z - Z)) + b.Rand(0, .8);
                    double sc = dd > 9 ? dd : dd - (BackOf(f, this) ? 5 : 0) - (f.Target != null && f.Target != this ? 1.5 : 0);
                    if (sc < bd) { bd = sc; best = f; }
                }
            }
            else if (Def.Id == "ranger" || Def.Id == "sunflower")
            {
                // foes in reach first, the unarmoured before shields, then the nearest; notes the nearest foe to step back from
                double R0 = Def.Range + R, nd = 1e9;
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    if (dd < nd) { nd = dd; Near = f; }
                    double score = Way(f, dd) + b.Rand(0, .8) - (dd < R0 + f.R ? 8 : 0) + (f.Def.Stats.ContainsKey("armor") ? 4 : 0);
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "archer")
            {
                // volley: the densest group in range (shields count less), else walk to the nearest foe
                double R0 = Def.Range + R, aoe = Def.Stat("aoe") + .5, A2 = aoe * aoe, nd = 1e9;
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    if (dd < nd) { nd = dd; Near = f; }
                    double score = Way(f, dd) + b.Rand(0, .8) + 100;
                    if (dd < R0 + f.R)
                    {
                        score = dd * .05 - (f.Def.Stats.ContainsKey("armor") ? 0 : 1);
                        foreach (var o in foes)
                            if ((o.X - f.X) * (o.X - f.X) + (o.Z - f.Z) * (o.Z - f.Z) < A2) score -= 3 * o.Def.Stat("armor", 1);
                    }
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else if (Def.Id == "headsman")
            {
                // within 7 m the most wounded foe (one he can finish counts 4 m nearer still), else the nearest
                foreach (var f in foes)
                {
                    double dd = Way(f, Battle.Hypot(f.X - X, f.Z - Z)) + b.Rand(0, .8);
                    double sc = dd > 7 ? dd : dd - (1 - f.Hp / f.MaxHp) * 6 - (f.Hp < f.MaxHp * Def.Stat("cull") ? 4 : 0);
                    if (sc < bd) { bd = sc; best = f; }
                }
            }
            else if (Def.Id == "wasp")
            {
                // the nearest foe not yet marked (a fresh mark counts as 3 m further)
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z) + b.Rand(0, .8) + (f.MarkT > 1.5 ? 3 : 0);
                    if (dd < bd) { bd = dd; best = f; }
                }
            }
            else
            {
                foreach (var f in foes)
                {
                    double dd = Way(f, Battle.Hypot(f.X - X, f.Z - Z)) + b.Rand(0, .8);
                    if (dd < bd) { bd = dd; best = f; }
                }
            }
            Target = best;
        }

        /// <summary>A heaver hurls the nearest friend fit to throw onto the dearest foe of the back line 4 to heaveD m off (else any foe there).</summary>
        /// <summary>One more dose of venom (up to vmax); a fresh dose renews the time; the undead have no blood to poison.</summary>
        internal void Envenom(Fighter src)
        {
            if (Def.Race == "undead") return;
            var d = src.Def;
            VenomN = Math.Min((VenomT > 0 ? VenomN : 0) + 1, (int)d.Stat("vmax"));
            VenomT = d.Stat("vdur"); venomBy = src; venomDps = d.Stat("venom");
        }

        /// <summary>u stands outside the cone t looks along: at its side or its back.</summary>
        static bool BackOf(Fighter t, Fighter u)
        {
            double dx = u.X - t.X, dz = u.Z - t.Z, dd = Battle.Hypot(dx, dz); if (dd == 0) dd = 1;
            return (Math.Sin(t.Face) * dx + Math.Cos(t.Face) * dz) / dd < .3;
        }

        /// <summary>A varan's pace and speed, from cold to warm.</summary>
        double WarmK() { var d = Def; return d.Stat("warmLo") + (d.Stat("warmHi") - d.Stat("warmLo")) * Math.Min(1, wmT / d.Stat("warm")); }

        /// <summary>The basilisk's wide bite also catches up to cleave-1 more foes in a short arc in front, at three quarters.</summary>
        void Cleave(Fighter t)
        {
            var d = Def;
            double fx = Math.Sin(Face), fz = Math.Cos(Face);
            int n = 1;
            foreach (var v in b.Alive(1 - Team).ToList())
            {
                if (n >= d.Stat("cleave")) break;
                if (v == t || v.Dead) continue;
                double dx = v.X - X, dz = v.Z - Z, dd = Battle.Hypot(dx, dz); if (dd == 0) dd = .01;
                if (dd > d.Range + R + v.R + .4 || (dx * fx + dz * fz) / dd < .4) continue;
                v.Hurt(d.Damage * .75 * b.Rand(.85, 1.15), dx, dz, d.Stat("knock"), .5, false, this);
                n++;
            }
        }

        /// <summary>The gazeN most valuable foes within his gaze, on the ground and not stone already; a ghost has no body, the hidden are not seen.</summary>
        List<Fighter> PickGaze()
        {
            var d = Def;
            double R0 = d.Stat("gaze");
            var c = new List<(double s, Fighter f)>();
            foreach (var f in b.Alive(1 - Team))
            {
                if (f.Dead || f.Def.Has("ethereal") || f.Hidden || f.StoneT > 0 || f.Y > .05) continue;
                double dd = Battle.Hypot(f.X - X, f.Z - Z);
                if (dd <= R0 + f.R) c.Add((f.Def.Cost - dd * 3, f));
            }
            // a stable sort, high first, like the prototype's Array.sort
            return c.Select((e, i) => (e, i)).OrderByDescending(x => x.e.s).ThenBy(x => x.i).Take((int)d.Stat("gazeN")).Select(x => x.e.f).ToList();
        }

        /// <summary>The most valuable foe within the boa's reach that he can wrap.</summary>
        Fighter BoaPick()
        {
            var d = Def;
            Fighter best = null; double bs = -1e9;
            foreach (var f in b.Alive(1 - Team))
            {
                if (f.Dead || f.Removed || f.Under || f.Hidden || f.Arc != null || f.BcBy != null || f.BcV != null || f.DuelW != null || f.Def.Has("fly") || f.Def.Has("decoy") || f.Def.Stats.ContainsKey("segN") ||
                    f.Def.Has("ethereal") || f.Def.Mass > d.Stat("coilMass") || f.Y > .3 || f.StoneT > 0 || f.IceT > 0 || f.GumT > 0 || f.ClingTo != null || f.ClungBy() != null || f.InShT > 0) continue;
                double dd = Battle.Hypot(f.X - X, f.Z - Z);
                if (dd > d.Range + R + f.R + .5) continue;
                double sc = f.Def.Cost - dd * 5;
                if (sc > bs) { bs = sc; best = f; }
            }
            return best;
        }

        void BoaStart(Fighter v)
        {
            b.Cue("coil"); BcV = v; bcT = Def.Stat("coil"); bcS = .5; v.BcBy = this; v.KX = v.KZ = 0; v.Target = null;
            if (v.Def.Id == "rider") v.LoseRunUp();
            Face = Math.Atan2(v.X - X, v.Z - Z);
        }

        bool BoaOk()
        {
            var v = BcV;
            return v != null && v.BcBy == this && !v.Dead && !v.Removed && !v.Under && v.Arc == null && !(v.Y > .5) && !Dead && !Removed && Arc == null && !(Y > .5) &&
                !(SilT > 0) && !(FrogT > 0) && !(Net > 0) && !(StoneT > 0) && !(IceT > 0) && !(GumT > 0) && !(SleepT > 0) && !(FearT > 0);
        }

        void BoaEnd()
        {
            var v = BcV; BcV = null; bcT = 0; Retarget = 0;
            if (v != null) { if (v.BcBy == this) v.BcBy = null; v.Retarget = 0; v.Wake = Math.Max(v.Wake, .2); }
        }

        /// <summary>The captive is held in front of the boa and squeezed.</summary>
        void BoaTick(double dt)
        {
            if (!BoaOk() || (bcT -= dt) <= 0) { BoaEnd(); return; }
            var v = BcV; var d = Def;
            double D = R + v.R + .05, fx = Math.Sin(Face), fz = Math.Cos(Face), x = X + fx * D, z = Z + fz * D;
            if (Battle.OnGround(x, z)) { v.X = x; v.Z = z; }
            v.KX = v.KZ = 0; v.Face = Face + Math.PI; v.Wake = Math.Max(v.Wake, .15); Wake = Math.Max(Wake, .1); KX *= .5; KZ *= .5;
            if ((bcS -= dt) <= 0) { bcS = .5; v.Hurt(d.Stat("coilDmg") * .5, fx, fz, 0, 0, false, this); }
        }

        /// <summary>Up to grabN foes within the tentacles' reach but not already at its side, the most valuable first, archers and healers above all.</summary>
        List<Fighter> PickGrab()
        {
            var d = Def;
            var c = new List<(double s, Fighter f)>();
            foreach (var f in b.Alive(1 - Team))
            {
                if (f.Dead || f.Hidden || f.Def.Has("ethereal") || f.Def.Mass >= 5 || f.GrabT > 0 || f.Y > .3 || f.Y < -.3) continue;
                double dd = Battle.Hypot(f.X - X, f.Z - Z);
                if (dd > d.Stat("grab") + f.R || dd < R + f.R + 1) continue;
                c.Add((f.Def.Cost + (f.Def.Range > 3 || f.Def.Kind == "heal" || f.Def.Kind == "aura" ? 40 : 0) - dd * 3, f));
            }
            return c.Select((e, i) => (e, i)).OrderByDescending(x => x.e.s).ThenBy(x => x.i).Take((int)d.Stat("grabN")).Select(x => x.e.f).ToList();
        }

        /// <summary>A tentacle seizes the foe and hauls it to the kraken's side (it lands on land, else it is only held where it stands), then holds it `hold` s.</summary>
        void Grab(Fighter t)
        {
            double dx = X - t.X, dz = Z - t.Z, dist = Battle.Hypot(dx, dz); if (dist == 0) dist = .01;
            dx /= dist; dz /= dist;
            t.Hurt(Def.Stat("grabDmg") * b.Rand(.85, 1.15), dx, dz, 0, 0, false, this);
            if (t.Dead) return;
            double D = Math.Max(0, dist - R - t.R - .5) * (t.Braced ? .5 : 1), vy = Clamp(3 + D * .4, 3.5, 7), a = Math.Exp(-.3 * 2 * vy / 24), air = (1 - a) / .3, k = D / (air + a / 6);
            bool ok = D > .3;
            if (ok) for (double f = D, f0 = Math.Max(0, k * air - .6); f >= f0; f -= .3) if (!Battle.OnGround(t.X + dx * f, t.Z + dz * f)) { ok = false; break; }
            if (ok) { t.KX = dx * k; t.KZ = dz * k; t.VY = vy; }
            if (t.Def.Id == "rider") t.LoseRunUp();
            t.RootT = Math.Max(t.RootT, Def.Stat("hold") + (ok ? air : 0)); t.GrabT = t.RootT; t.GrabBy = this;
            Attacking = .7;
        }

        /// <summary>The strip from the triton toward his target (within reach of the wave); the foes in it, if two or more.</summary>
        bool PickWave(out double dx, out double dz, out List<Fighter> hit)
        {
            var t = Target; var d = Def; dx = dz = 0; hit = null;
            if (t == null || t.Dead || t.Team == Team) return false;
            dx = t.X - X; dz = t.Z - Z;
            double L = Battle.Hypot(dx, dz); if (L == 0) L = .001;
            if (L > d.Stat("wave")) return false;
            dx /= L; dz /= L;
            hit = new List<Fighter>();
            foreach (var f in b.Alive(1 - Team))
            {
                if (f.Dead) continue;
                double px = f.X - X, pz = f.Z - Z, a = px * dx + pz * dz;
                if (a < -.3 || a > d.Stat("wave") + f.R) continue;
                if (Math.Abs(px * dz - pz * dx) < d.Stat("waveW") + f.R) hit.Add(f);
            }
            return hit.Count >= 2;
        }

        /// <summary>The trident strikes the ground and a wave rolls down the strip: each foe in it is hurt and thrown back along it.</summary>
        void WaveRoll(double dx, double dz, List<Fighter> hit)
        {
            b.Cue("wave"); var d = Def; Attacking = .6; Face = Math.Atan2(dx, dz);
            foreach (var f in hit) f.Hurt(d.Stat("waveDmg") * b.Rand(.85, 1.15), dx, dz, d.Stat("waveKnock"), d.Stat("waveLift"), false, this);
            b.Waves.Add(new Battle.WaveFx { X = X, Z = Z, DX = dx, DZ = dz, L = d.Stat("wave"), W = d.Stat("waveW") });
        }

        /// <summary>The foe with the most foes within vortexR of it (at least vortexN, itself counted), within 10 m of the priestess; ties to the nearer.</summary>
        Fighter PickVortex()
        {
            var d = Def;
            double R2 = d.Stat("vortexR") * d.Stat("vortexR");
            var fs = b.Alive(1 - Team).Where(f => !f.Dead && !f.Under && !f.Removed && !f.Hidden && f.Y > -.3 && !f.Aloft && !(f.Def.Mass > 6)).ToList();
            Fighter best = null; double bn = d.Stat("vortexN") - 1, bd = 1e9;
            foreach (var f in fs)
            {
                double dd = Battle.Sq(f.X - X, f.Z - Z);
                if (dd > 100) continue;
                int n = 0;
                foreach (var g in fs) if (Battle.Sq(g.X - f.X, g.Z - f.Z) < R2) n++;
                if (n > bn || (n == bn && best != null && dd < bd)) { best = f; bn = n; bd = dd; }
            }
            return best;
        }

        /// <summary>Every foe within vortexR of the whirlpool's middle is dragged toward it (the heavy less), never off the land; a little hurt each half second.</summary>
        void VortexPull(double dt)
        {
            var d = Def;
            double R0 = d.Stat("vortexR"), cx = VX, cz = VZ;
            bool tick = (vxTk -= dt) <= 0; if (tick) vxTk += .5;
            foreach (var f in b.Alive(1 - Team).ToList())
            {
                if (f.Dead || f.Under || f.Removed || f.Y < -.3 || f.Aloft) continue;
                double dx = cx - f.X, dz = cz - f.Z, L = Battle.Hypot(dx, dz);
                if (L > R0 + f.R) continue;
                if (L > .35 && Battle.OnGround(f.X + dx / L * .5, f.Z + dz / L * .5))
                {
                    double k = d.Stat("vortexPull") * Math.Min(1, L / 1.2) / Math.Max(1, f.Def.Mass / 2);
                    f.KX += dx / L * k * 6 * dt; f.KZ += dz / L * k * 6 * dt;
                }
                if (tick) f.Hurt(d.Stat("vortexDmg"), 0, 0, 0, 0, false, this);
            }
        }

        /// <summary>The most valuable foe within the song, up to charmMax gold, close ones first; not the undead, the hidden or stone; only from a side of four or more.</summary>
        Fighter PickCharm()
        {
            var d = Def;
            var foes = b.Alive(1 - Team);
            int n = 0;
            foreach (var f in foes) if (!f.Dead) n++;
            if (n < 4) return null;
            Fighter best = null; double bs = -1e9;
            foreach (var f in foes)
            {
                if (f.Dead || f.Team0 != null || f.Def.Cost > d.Stat("charmMax") || f.Def.Race == "undead" || f.Hidden || f.StoneT > 0 || f.Y < -.3) continue;
                double dd = Battle.Hypot(f.X - X, f.Z - Z);
                if (dd > d.Stat("aura") + f.R) continue;
                double sc = f.Def.Cost - dd * 3;
                if (sc > bs) { bs = sc; best = f; }
            }
            return best;
        }

        /// <summary>How high a fighter's head stands (a remora sits at .55 of it on her host's back).</summary>
        internal static double HeadH(Fighter u)
        {
            switch (u.Def.Id)
            {
                case "beast": return 4.2;
                case "mammoth": return 4.6;
                case "sandworm": return 3.7;
                case "catapult": case "ballista": case "bomber": return 2.8;
                case "hammer": return 3;
                case "chief": return 3.9;
                case "stag": return 3.5;
                case "slime": return 1.55;
                case "jking": return 3.4;
                case "pdragon": return 2.6;
                case "slimelet": return 1;
                case "droplet": return .95;
                case "mimic": return 1.7;
                case "studen": return 1.75;
            }
            if (u.Def.Has("mount")) return 3.1;
            switch (u.Def.Id)
            {
                case "hound": return 1.2;
                case "brute": case "heaver": return 2.75;
                case "imp": return 1.75;
                case "pixie": return 2.45;
                case "devourer": return 3.6;
                case "treant": return 3.9;
                case "basilisk": return 2.3;
                case "kraken": return 3.1;
                case "griffin": return 3.3;
                case "beetle": return 2.2;
                case "sprayer": return 1.4;
                case "mosquito": return 2.4;
                case "wasp": return 2.5;
                case "drakeling": return 2.75;
                case "dragon": return 4.5;
                case "cicada": return 1.5;
                case "ant": return 1.15;
                case "queen": return 1.9;
                case "bolete": return 3;
                case "ginger": return 3.6;
                case "icegolem": return 3.1;
                case "sprout": return 1.4;
                case "harpy": case "storm": case "owl": return 3.15;
                default: return 2.25;
            }
        }

        static bool RideTaken(Fighter h)
        {
            var r = h.RidR;
            return r != null && !r.Dead && !r.Removed && (r.RideH == h || (r.Arc != null && r.Arc.Ride && r.Arc.By == h));
        }

        /// <summary>The nearest big friend on foot within `ride` m with no remora on his back.</summary>
        Fighter RidePick()
        {
            var d = Def;
            Fighter best = null; double bd = 1e9;
            foreach (var h in b.Alive(Team))
            {
                if (h == this || h.Dead || h.Removed || h.Under || h.Arc != null || h.Hidden || h.Def.Has("fly") || h.Def.Has("decoy") || h.Def.Stats.ContainsKey("segN") || h.Def.Mass < d.Stat("rideMass") ||
                    h.Y > .3 || h.Y < -.2 || h.FrogT > 0 || h.GumT > 0 || h.ClingTo != null || RideTaken(h)) continue;
                double dd = Battle.Hypot(h.X - X, h.Z - Z);
                if (dd > d.Stat("ride") + h.R) continue;
                if (dd < bd) { bd = dd; best = h; }
            }
            return best;
        }

        bool RideLeap(Fighter h)
        {
            double L = Battle.Hypot(h.X - X, h.Z - Z);
            Arc = new HeaveArc { X0 = X, Z0 = Z, Y0 = Y, X1 = h.X, Z1 = h.Z, T = .3 + L * .05, H = 1.4 + L * .12, By = h, Ride = true };
            VY = 0; KX = KZ = 0; Target = null; h.RidR = this;
            b.Cue("ride"); return true;
        }

        /// <summary>On his back if he is still there to ride, else on her feet.</summary>
        void RideLand(Fighter h)
        {
            if (!Dead && h != null && !h.Dead && !h.Removed && !h.Under && h.Arc == null && !(h.FrogT > 0) && !(h.GumT > 0) && h.RidR == this) { RideH = h; Y = h.Y + HeadH(h) * .55; Target = null; }
            else { if (h != null && h.RidR == this) h.RidR = null; Retarget = 0; }
        }

        bool RideOk()
        {
            var h = RideH;
            return h != null && h.RidR == this && !h.Dead && !h.Removed && !h.Under && h.Arc == null && !(h.FrogT > 0) && !(h.GumT > 0) && h.ClingTo == null &&
                !Dead && !Removed && !Under && Arc == null && !(FrogT > 0) && !(GumT > 0) && !(Net > 0) && !(GrabT > 0) && !(StoneT > 0) && !(IceT > 0) && !(SleepT > 0) && !(FearT > 0) && !b.HookOn(this);
        }

        void RideOff()
        {
            var h = RideH ?? (Arc != null && Arc.Ride ? Arc.By : null);
            RideH = null;
            if (h != null && h.RidR == this) h.RidR = null;
            Retarget = 0; Target = null; ridC = Math.Max(ridC, .8);
            if (Y > .05) VY = Math.Max(VY, 1);
        }

        /// <summary>The nearest foe in reach from the host's back.</summary>
        Fighter RidePrey()
        {
            double R0 = Def.Range + Def.Stat("rideK") + R, bd = 1e9;
            Fighter best = null;
            foreach (var f in b.Alive(1 - Team))
            {
                if (f.Dead || f.Removed || f.Under || f.Hidden) continue;
                double dd = Battle.Hypot(f.X - X, f.Z - Z) - f.R;
                if (dd < R0 && dd < bd) { bd = dd; best = f; }
            }
            return best;
        }

        /// <summary>On her host's back, facing his way, she picks him clean (he mends) and throws at the nearest foe in reach.</summary>
        void RemRide(double dt)
        {
            var h = RideH; var d = Def;
            double o = h.R * .35, f = h.Face;
            X = h.X - Math.Sin(f) * o; Z = h.Z - Math.Cos(f) * o; KX = KZ = 0; VY = 0; MoveX = h.MoveX; MoveZ = h.MoveZ;
            Y += (h.Y + HeadH(h) * .55 - Y) * Math.Min(1, dt * 12);
            if (d.Stats.ContainsKey("rideHeal") && h.Hp < h.MaxHp && !(h.Slow > 0) && !(h.VenomT > 0))
            {
                double h0 = h.Hp; h.Hp = Math.Min(h.MaxHp, h.Hp + d.Stat("rideHeal") * dt); Healed += h.Hp - h0;
            }
            Cd -= dt * (Haste ? 1.3 : 1);
            if (Cd <= 0)
            {
                var t = RidePrey();
                if (t != null)
                {
                    double dx = t.X - X, dz = t.Z - Z, L = Battle.Hypot(dx, dz); if (L == 0) L = 1;
                    Cd = d.Cooldown * b.Rand(.9, 1.1); Face = Math.Atan2(dx, dz); Target = t;
                    Attack(t, dx / L, dz / L);
                }
                else { Cd = .2; Face = f; }
            }
        }

        /// <summary>The stormcaller's bolt strikes the target, then leaps to the foe nearest the last one struck (within chainR), up to `chain` more times, ×chainF a leap. Not a shot.</summary>
        void Zap(Fighter t)
        {
            b.Cue("zap"); var d = Def;
            var hit = new List<Fighter> { t }; var cur = t;
            for (int j = 0; j < (int)d.Stat("chain"); j++)
            {
                Fighter best = null; double bd = d.Stat("chainR") * d.Stat("chainR");
                foreach (var f in b.Alive(1 - Team))
                {
                    if (f.Dead || f.Under || f.Hidden || hit.Contains(f)) continue;
                    double q = Battle.Sq(f.X - cur.X, f.Z - cur.Z);
                    if (q < bd) { bd = q; best = f; }
                }
                if (best == null) break;
                hit.Add(best); cur = best;
            }
            for (int j = 0; j < hit.Count; j++) hit[j].Hurt(d.Damage * Math.Pow(d.Stat("chainF"), j) * b.Rand(.85, 1.15), hit[j].X - X, hit[j].Z - Z, .5, 0, false, this);
            b.Zaps.Add(new Battle.ZapFx { From = this, Hit = hit });
        }

        /// <summary>A light foe right in front of the griffin, on the ground: no ghost, hidden or buried foe, no flier, no stone, not caught already.</summary>
        bool CanSnatch(Fighter t)
        {
            if (t == null || t.Dead || t.Team == Team || t.Def.Mass > 2 || t.Def.Has("ethereal") || t.Def.Has("fly") || t.Hidden || t.Under || t.StoneT > 0 || t.GrabT > 0 || t.Y < -.3) return false;
            return Battle.Hypot(t.X - X, t.Z - Z) <= Def.Range + R + t.R + .6;
        }

        /// <summary>Talons seize the foe: hurt, then hurled toward the nearest drop within `edge` m (16 directions), 1.6 m past it into the sea; with none so near, throwD m over the griffin.</summary>
        void Snatch(Fighter t)
        {
            b.Cue("screech"); b.Show("gust", t); var d = Def;
            double bx = 0, bz = 0, be = 99;
            for (int i = 0; i < 16; i++)
            {
                double a0 = i * Math.PI / 8, dx = Math.Sin(a0), dz = Math.Cos(a0), e = 99;
                for (double f = .5; f <= d.Stat("edge"); f += .5) if (!Battle.OnGround(t.X + dx * f, t.Z + dz * f)) { e = f; break; }
                if (e < be) { be = e; bx = dx; bz = dz; }
            }
            double D = be + 1.6;
            if (be > d.Stat("edge")) { bx = X - t.X; bz = Z - t.Z; double L = Battle.Hypot(bx, bz); if (L == 0) L = .01; bx /= L; bz /= L; D = d.Stat("throwD"); }
            t.Hurt(d.Stat("snatchDmg") * b.Rand(.85, 1.15), bx, bz, 0, 0, false, this);
            Attacking = .7;
            if (t.Dead) return;
            double vy = 8, a = Math.Exp(-.3 * 2 * vy / 24), air = (1 - a) / .3, k = D * (t.Braced ? .6 : 1) / (air + a / 6);
            t.KX = bx * k; t.KZ = bz * k; t.VY = vy; t.Wake = 1.3;
            if (t.Def.Id == "rider") t.LoseRunUp();
        }

        /// <summary>Of the foes within disarmR who strike at all and still hold their weapons, the one striking hardest (dmg/cd); ties to the nearer.</summary>
        Fighter PickDisarm()
        {
            var d = Def;
            double R2 = d.Stat("disarmR") * d.Stat("disarmR"), bs = 0, bd = 1e9;
            Fighter best = null;
            foreach (var f in b.Alive(1 - Team))
            {
                if (f.Dead || f.Removed || f.Under || f.Hidden || f.DisarmT > 0 || !(f.Def.Damage > 0) || f.Def.Kind == "aura" || f.Def.Kind == "heal") continue;
                double dd = Battle.Sq(f.X - X, f.Z - Z);
                if (dd > R2) continue;
                double sc = f.Def.Damage / (f.Def.Cooldown != 0 ? f.Def.Cooldown : 1);
                if (sc > bs + 1e-6 || (Math.Abs(sc - bs) < 1e-6 && dd < bd)) { best = f; bs = sc; bd = dd; }
            }
            return best;
        }

        /// <summary>Under some harm the cloud maiden's rain washes away (the timers run out on the next step).</summary>
        static bool Baned(Fighter f) =>
            f.CurseK < 1 || f.BurnT > .03 || f.VenomT > .03 || f.Slow > .03 || f.Net > .03 || f.RootT > .03 || f.SleepT > .03 || f.Blind > .03 || f.DisarmT > .03 || f.FearT > .03 || f.MarkT > .03 || f.DoomD > .03 || f.ConfT > .03 || f.FrostT > .03 || f.SlickT > .03 || f.SilT > .03 || f.LagT > .03 || f.StickT > .03;

        /// <summary>If a friend within rainR is harmed, or three are hurt below 70%, rain on all of them: every harm ends, each is healed rainHeal.</summary>
        bool RainOn()
        {
            var d = Def;
            double R2 = d.Stat("rainR") * d.Stat("rainR");
            var fs = b.Alive(Team).Where(f => !f.Dead && !f.Removed && !f.Under && Battle.Sq(f.X - X, f.Z - Z) < R2).ToList();
            if (!fs.Any(Baned) && fs.Count(f => f.Hp < f.MaxHp * .7) < 3) return false;
            foreach (var f in fs)
            {
                if (f.BurnT > 0) f.BurnT = Math.Min(f.BurnT, .02);
                if (f.VenomT > 0) f.VenomT = Math.Min(f.VenomT, .02);
                if (f.Slow > 0) f.Slow = Math.Min(f.Slow, .02);
                if (f.Net > 0) f.Net = Math.Min(f.Net, .02);
                if (f.RootT > 0) f.RootT = Math.Min(f.RootT, .02);
                if (f.SleepT > 0) f.SleepT = Math.Min(f.SleepT, .02);
                if (f.Blind > 0) f.Blind = Math.Min(f.Blind, .02);
                if (f.DisarmT > 0) f.DisarmT = Math.Min(f.DisarmT, .02);
                if (f.FearT > 0) f.FearT = Math.Min(f.FearT, .02);
                if (f.SilT > 0) f.SilT = Math.Min(f.SilT, .02);
                if (f.LagT > 0) f.LagT = Math.Min(f.LagT, .02);
                if (f.MarkT > 0) f.MarkT = Math.Min(f.MarkT, .02);
                if (f.DoomD > 0) f.DoomD = Math.Min(f.DoomD, .02);
                if (f.ConfT > 0) f.ConfT = Math.Min(f.ConfT, .02);
                if (f.FrostT > 0) f.FrostT = Math.Min(f.FrostT, .02);
                if (f.SlickT > 0) f.SlickT = Math.Min(f.SlickT, .02);
                if (f.StickT > 0) f.StickT = Math.Min(f.StickT, .02);
                if (f.CurseK < 1 || f.CurseS < 1) { f.CurseK = 1; f.CurseS = 1; }
                if (f.Hp < f.MaxHp) f.Hp = Math.Min(f.MaxHp, f.Hp + d.Stat("rainHeal"));
            }
            Attacking = .7;
            b.Cue("splash"); return true;
        }

        internal static bool FenceFree(Fighter f) => !f.Dead && !f.Removed && !f.Under && f.Arc == null;

        /// <summary>The friends within fenceR m of her that have a foe within 6 m, sorted along the front; neighbours fenceMin..fenceL m apart are linked, up to fenceN pairs.</summary>
        bool FenceCast()
        {
            var d = Def;
            var fr = new List<(Fighter f, Fighter nf)>();
            foreach (var f in b.Alive(Team))
            {
                if (f == this || !FenceFree(f) || f.Hidden || f.Def.Has("decoy") || f.Def.Stats.ContainsKey("segN") || f.RideH != null || Battle.Hypot(f.X - X, f.Z - Z) > d.Stat("fenceR") + f.R) continue;
                double nd = 36; Fighter nf = null;
                foreach (var e in b.Alive(1 - Team))
                {
                    if (e.Dead || e.Removed || e.Under || e.Def.Has("decoy")) continue;
                    double q = Battle.Sq(e.X - f.X, e.Z - f.Z);
                    if (q < nd) { nd = q; nf = e; }
                }
                if (nf != null) fr.Add((f, nf));
            }
            if (fr.Count < 2) return false;
            double cx = 0, cz = 0;
            foreach (var o in fr) { double L0 = Battle.Hypot(o.nf.X - o.f.X, o.nf.Z - o.f.Z); if (L0 == 0) L0 = 1; cx += (o.nf.X - o.f.X) / L0; cz += (o.nf.Z - o.f.Z) / L0; }
            double L = Battle.Hypot(cx, cz); if (L == 0) L = 1;
            double sx = -cz / L, sz = cx / L;
            fr = fr.OrderBy(o => o.f.X * sx + o.f.Z * sz).ToList(); // across the way to the foes (a stable sort)
            var links = new List<(Fighter, Fighter)>();
            var a = fr[0].f;
            for (int k = 1; k < fr.Count && links.Count < d.Stat("fenceN"); k++)
            {
                var bb = fr[k].f; double dd = Battle.Hypot(a.X - bb.X, a.Z - bb.Z);
                if (dd < d.Stat("fenceMin")) continue;
                if (dd <= d.Stat("fenceL")) links.Add((a, bb));
                a = bb;
            }
            if (links.Count == 0) return false;
            foreach (var (p, q) in links) b.Fences.Add(new Battle.Fence { A = p, B = q, Src = this, Team = Team, T = d.Stat("fenceT"), Tk = .25, L = d.Stat("fenceL"), W = d.Stat("fenceW"), Dmg = d.Stat("fenceDmg") });
            Attacking = .7; Target = null;
            b.Cue("fence"); return true;
        }

        /// <summary>Goblins of his side within mobR m (himself not counted), at most mobMax: each makes his blow bolder.</summary>
        int MobCount()
        {
            var d = Def; double R2 = d.Stat("mobR") * d.Stat("mobR"); int n = 0;
            foreach (var f in b.Alive(Team)) if (f != this && !f.Dead && f.Def.Race == "goblin" && Battle.Sq(f.X - X, f.Z - Z) < R2 && ++n >= d.Stat("mobMax")) break;
            return n;
        }

        /// <summary>The bounty hunter's blow, by the foe's worth.</summary>
        double BountyK(Fighter t) => Math.Min(Def.Stat("bountyMax"), 1 + t.Def.Cost * Def.Stat("bounty"));

        /// <summary>The card-sharp's last roll and when he rolled it (for drawing the die).</summary>
        public int DieFace { get; private set; }
        public double DieAt { get; private set; } = -9;
        /// <summary>The card-sharp's die for this blow: a six strikes jack times as hard, a one is a fumble (no harm, and a pause).</summary>
        double DiceRoll()
        {
            var d = Def; int r = 1 + Math.Min(5, (int)Math.Floor(b.Rand(0, 6)));
            dc6 = r == 6; dc1 = r == 1; DieFace = r; DieAt = b.Time;
            if (r == 6) b.Cue("jack"); else if (r == 1) b.Cue("fumble");
            if (r == 6) return d.Stat("jack");
            if (r == 1) { Wake = Math.Max(Wake, d.Stat("fumble")); return 0; }
            return 1;
        }

        /// <summary>The dearest foe within bribeR worth at most bribeMax (and what is left in the purse), not undead, not already bought; ties to the nearer. One deal at a time.</summary>
        Fighter PickBribe()
        {
            var d = Def;
            if (purse < 0) purse = d.Stat("bribeGold");
            double R2 = d.Stat("bribeR") * d.Stat("bribeR"), cap = Math.Min(d.Stat("bribeMax"), purse), bs = 0, bd = 1e9;
            foreach (var f in b.Alive(1 - Team)) if (f.BribeT > 0 && !f.Dead) return null;
            Fighter best = null;
            foreach (var f in b.Alive(1 - Team))
            {
                double c = f.Def.Cost;
                if (f.Dead || f.Removed || f.Under || f.Hidden || f.BribeT > 0 || f.Team0 != null || f.Def.Race == "undead" || f.Def.Has("decoy") || f.StoneT > 0 || f.Y < -.3 || c <= 0 || c > cap) continue;
                double dd = Battle.Sq(f.X - X, f.Z - Z);
                if (dd > R2) continue;
                if (c > bs || (c == bs && dd < bd)) { best = f; bs = c; bd = dd; }
            }
            return best;
        }

        void Bribe(Fighter v)
        {
            b.Cue("chime"); b.Show("coins", v); var d = Def;
            purse -= v.Def.Cost;
            v.BribeT = d.Stat("bribeT"); v.FearT = Math.Max(v.FearT, d.Stat("bribeT")); v.Fearer = this; v.DisarmT = Math.Max(v.DisarmT, d.Stat("bribeT")); v.Target = null;
            Attacking = .6; Face = Math.Atan2(v.X - X, v.Z - Z);
        }

        /// <summary>A wrecked walker: the boiler bursts (foes within blastR are scalded and thrown back) and the goblin driver jumps out; nothing if it sank.</summary>
        internal void Eject()
        {
            ejected = true;
            if (Y < -.2 || !Battle.OnGround(X, Z)) return; b.Cue("boom"); b.Show("steam", this, Def.Stat("blastR"));
            var d = Def; double R0 = d.Stat("blastR");
            foreach (var v in b.Alive(1 - Team).ToList())
            {
                if (v.Dead || v.Under) continue;
                double dx = v.X - X, dz = v.Z - Z, dd = Battle.Hypot(dx, dz);
                if (dd > R0 + v.R) continue;
                double k = 1 - dd / (R0 + v.R) * .5;
                v.Hurt(d.Stat("blastDmg") * k, dd > .01 ? dx : .01, dz, 4 * k, 2 * k, false, this);
            }
            var g = b.Add(new Placement(d.Texts["pilot"], Team, X, Z));
            g.From = this; g.Face = Face; g.VY = 6;
        }
        internal bool Ejected => ejected;

        double SpendGrudge() { double g = Grudge; Grudge = 0; return g; }

        /// <summary>Where to throw t: the foe within flingR m of the bouncer with the most of its side within 2 m; with none, 5 m back over his shoulder.</summary>
        (double x, double z) PickFling(Fighter t)
        {
            var d = Def; double R2 = d.Stat("flingR") * d.Stat("flingR"); Fighter best = null; int bn = 0;
            foreach (var f in b.Alive(t.Team))
            {
                if (f == t || f.Dead || f.Def.Has("fly") || f.Def.Has("ethereal") || f.Under || Battle.Sq(f.X - X, f.Z - Z) > R2 || Battle.Sq(f.X - t.X, f.Z - t.Z) < 6.25) continue;
                int n = 0;
                foreach (var o in b.Alive(t.Team)) if (o != t && !o.Dead && Battle.Sq(o.X - f.X, o.Z - f.Z) < 4) n++;
                if (n > bn) { bn = n; best = f; }
            }
            if (best != null) return (best.X, best.Z);
            double bx = X - t.X, bz = Z - t.Z, L = Battle.Hypot(bx, bz); if (L == 0) L = .01;
            return (X + bx / L * 5, Z + bz / L * 5);
        }

        /// <summary>The bouncer heaves the foe up and hurls it in an arc onto the spot; a braced shield flies only part of the way.</summary>
        void Fling(Fighter t, (double x, double z) to)
        {
            b.Cue("whoosh"); double bx = to.x - t.X, bz = to.z - t.Z, D = Battle.Hypot(bx, bz); if (D == 0) D = .01;
            bx /= D; bz /= D;
            double vy = 7.5, a = Math.Exp(-.3 * 2 * vy / 24), air = (1 - a) / .3, k = D * (t.Braced ? .6 : 1) / (air + a / 6);
            t.KX = bx * k; t.KZ = bz * k; t.VY = vy; t.Wake = 1.3; t.Flung = this;
            if (t.Def.Id == "rider") t.LoseRunUp();
            Attacking = .6; Face = Math.Atan2(t.X - X, t.Z - Z);
        }

        /// <summary>The flung foe crashes down: it and every one of its side within flingAoe m are hurt (less towards the edge) and knocked flat, outward.</summary>
        void FlingLand()
        {
            b.Cue("thud"); var u = Flung; var d = u.Def; double R0 = d.Stat("flingAoe"); Flung = null;
            foreach (var f in b.Alive(Team).ToList())
            {
                if (f == this || f.Dead || f.Def.Has("fly") || f.Def.Has("ethereal") || f.Under) continue;
                double dx = f.X - X, dz = f.Z - Z, dd = Battle.Hypot(dx, dz);
                if (dd > R0 + f.R) continue;
                double k = 1 - dd / (R0 + f.R) * .5;
                f.Hurt(d.Stat("flingDmg") * k, dd > .01 ? dx : .01, dz, 3 * k, 2 * k, false, u);
            }
            if (!Dead) Hurt(d.Stat("flingDmg"), .01, 0, 0, 0, false, u);
        }

        /// <summary>The felled one topples like a cut tree onto every foe in a line behind it, who takes what was left of the blow; whoever falls under it topples on.</summary>
        void FellChain(Fighter t, double nx, double nz, double? over, int depth)
        {
            var d = Def;
            double L = Battle.Hypot(nx, nz); if (L == 0) L = 1;
            double dx = nx / L, dz = nz / L;
            if (over == null) { over = b.fellOver; depth = 1; }
            b.fellOver = 0;
            var hit = new List<Fighter>();
            foreach (var v in b.Fighters)
            {
                if (v == t || v.Dead || v.Removed || v.Team == Team || v.Under || v.Hidden || v.Def.Has("fly") || v.Def.Has("decoy") || v.Y > .6) continue;
                double ox = v.X - t.X, oz = v.Z - t.Z, al = ox * dx + oz * dz, sd = Math.Abs(ox * dz - oz * dx);
                if (al <= 0 || al > t.R + d.Stat("fellL") + v.R || sd > d.Stat("fellW") + v.R) continue;
                hit.Add(v);
            }
            if (hit.Count == 0) return;
            b.Cue("timber");
            double dmg = Math.Max(d.Stat("fellMin"), over.Value) * d.Stat("fellK");
            var next = new List<(Fighter v, double o)>();
            foreach (var v in hit)
            {
                b.fellOver = 0;
                v.Hurt(dmg, dx, dz, d.Stat("fellKnock"), .4, false, this);
                if (!v.Dead) v.Wake = Math.Max(v.Wake, d.Stat("fellStun"));
                else if (depth < d.Stat("fell")) next.Add((v, b.fellOver));
            }
            b.fellOver = 0;
            foreach (var (v, o) in next) FellChain(v, v.X - t.X, v.Z - t.Z, o, depth + 1);
        }

        /// <summary>Of 16 ways round, the strip (topple m long, toppleW wide) holding the most worth of foes; all in it are crushed.</summary>
        void Topple()
        {
            b.Cue("boom"); var d = Def; double L = d.Stat("topple"), W2 = d.Stat("toppleW") / 2;
            var foes = b.Alive(1 - Team).Where(f => !f.Dead && !f.Removed && !f.Under && !f.Def.Has("fly") && !f.Def.Has("decoy") && f.Y > -.3 && f.Y < 1.2).ToList();
            bool InStrip(Fighter f, double cx, double cz)
            {
                double ox = f.X - X, oz = f.Z - Z, al = ox * cx + oz * cz;
                return al > -f.R && al < L + f.R && Math.Abs(ox * cz - oz * cx) < W2 + f.R;
            }
            double bw = 0, bcx = 0, bcz = 0; bool any = false;
            for (int k = 0; k < 16; k++)
            {
                double a = k * Math.PI / 8, cx = Math.Sin(a), cz = Math.Cos(a), w = 0;
                foreach (var f in foes) if (InStrip(f, cx, cz)) w += f.Def.Cost != 0 ? f.Def.Cost : 1;
                if (w > bw) { bw = w; bcx = cx; bcz = cz; any = true; }
            }
            if (!any) return;
            foreach (var f in foes) if (InStrip(f, bcx, bcz)) f.Hurt(d.Stat("toppleDmg"), bcx, bcz, d.Stat("toppleKnock"), 2.5, false, this);
            FallX = bcx; FallZ = bcz; b.Show("topple", this, L, Math.Atan2(bcx, bcz));
        }
        /// <summary>The way a toppled colossus fell (for drawing).</summary>
        public double FallX, FallZ;

        bool HeaveOne()
        {
            var d = Def;
            Fighter ally = null; double ad = d.Stat("heaveR") * d.Stat("heaveR");
            foreach (var a in b.Alive(Team))
            {
                var k = a.Def.Kind;
                if (a == this || a.Def.Stats.ContainsKey("heave") || a.Dead || a.Arc != null || a.ClingTo != null || a.GumT > 0 || a.Def.Has("fly") || a.Def.Mass > d.Stat("heaveMass") || a.Y > .2 || a.Hold ||
                    !(k == "melee" || k == "smash" || k == "spin") || a.FrogT > 0 || a.StoneT > 0 || a.IceT > 0 || a.SleepT > 0 || a.GumT > 0 || a.Net > 0) continue;
                double dd = Battle.Sq(a.X - X, a.Z - Z);
                if (dd < ad) { ad = dd; ally = a; }
            }
            if (ally == null) return false;
            Fighter best = null; double bs = 1e9;
            foreach (var f in b.Alive(1 - Team))
            {
                if (f.Dead || f.Hidden || f.Def.Has("fly")) continue;
                double dd = Battle.Hypot(f.X - X, f.Z - Z);
                if (dd < 4 || dd > d.Stat("heaveD")) continue;
                bool back = f.Def.Range >= 3 || f.Def.Kind == "heal" || f.Def.Kind == "aura";
                double sc = (back ? 0 : 50) - f.Def.Cost * .05 + b.Rand(0, .5);
                if (sc < bs) { bs = sc; best = f; }
            }
            if (best == null) return false;
            double dx = best.X - X, dz = best.Z - Z, L = Battle.Hypot(dx, dz), q = (L - 1.1) / L, x1 = X + dx * q, z1 = Z + dz * q;
            if (!Battle.OnGround(x1, z1)) { x1 = best.X; z1 = best.Z; if (!Battle.OnGround(x1, z1)) return false; }
            ally.Arc = new HeaveArc { X0 = X, Z0 = Z, Y0 = 2.3, X1 = x1, Z1 = z1, T = .5 + L * .05, H = 1.8 + L * .18, By = this };
            ally.X = X; ally.Z = Z; ally.Y = 2.3; ally.VY = 0; ally.KX = ally.KZ = 0; ally.Target = best; ally.Retarget = .8;
            Attacking = .7; Face = Math.Atan2(dx, dz);
            b.Cue("whoosh"); return true;
        }

        /// <summary>Along the arc; on landing every foe within 1.6 m is knocked down for the heaver's heaveDmg.</summary>
        bool ArcTick(double dt)
        {
            var a = Arc;
            if (Dead || Removed || Under) { Arc = null; return false; }
            a.Time += dt;
            double s = Math.Min(1, a.Time / a.T);
            X = a.X0 + (a.X1 - a.X0) * s; Z = a.Z0 + (a.Z1 - a.Z0) * s; Y = a.Y0 * (1 - s) + a.H * 4 * s * (1 - s);
            KX = KZ = 0; VY = 0; Face = Math.Atan2(a.X1 - a.X0, a.Z1 - a.Z0);
            if (s < 1) return true;
            Arc = null; Y = 0; if (!a.Ride) b.Cue(a.Resc ? "gulp" : "thud");
            var by = a.By;
            if (a.Ride) { RideLand(by); return false; }
            if (a.Pad) { Wake = Math.Max(Wake, .2); Retarget = 0; return false; } // a soft landing off a mushroom
            if (a.Tw) { Hurt(Field.TwDmg, .01, 0, .3, 0, false, null); Wake = Math.Max(Wake, Field.TwStun); Retarget = 0; return false; } // dropped by a whirlwind
            if (a.Resc)
            {
                // a swig from the winchman's flask
                double hh = Math.Min(MaxHp - Hp, MaxHp * by.Def.Stat("rescHeal"));
                Hp += hh; by.Healed += hh; Retarget = 0;
                return false;
            }
            const double R0 = 1.6;
            foreach (var f in b.Alive(1 - Team).ToList())
            {
                if (f.Dead || f.Y > 1.2) continue;
                double dx = f.X - X, dz = f.Z - Z, L = Battle.Hypot(dx, dz);
                if (L > R0 + f.R) continue;
                if (L == 0) L = 1;
                f.Hurt(by.Def.Stat("heaveDmg") * b.Rand(.9, 1.1), dx / L, dz / L, 3, 2, false, by);
            }
            Wake = Math.Max(Wake, .25); Retarget = 0;
            return false;
        }

        /// <summary>A changeling trades places with the dearest foe of the back line swapMin to swapR m off (else any foe there); the foe stands dazed.</summary>
        bool SwapOne()
        {
            var d = Def;
            Fighter best = null; double bs = 1e9;
            foreach (var f in b.Alive(1 - Team))
            {
                if (f.Dead || f.Removed || f.Arc != null || f.ClingTo != null || f.ClungBy() != null || f.GumT > 0 || f.Def.Has("fly") || f.Hidden || f.Y > .3 || f.Def.Mass > d.Stat("swapMass")) continue;
                double dd = Battle.Hypot(f.X - X, f.Z - Z);
                if (dd < d.Stat("swapMin") || dd > d.Stat("swapR")) continue;
                bool back = f.Def.Range >= 3 || f.Def.Kind == "heal" || f.Def.Kind == "aura";
                double sc = (back ? 0 : 50) - f.Def.Cost * .05 + b.Rand(0, .5);
                if (sc < bs) { bs = sc; best = f; }
            }
            if (best == null) return false;
            double x = X, z = Z;
            X = best.X; Z = best.Z; best.X = x; best.Z = z;
            foreach (var v in new[] { this, best }) { v.KX = v.KZ = 0; v.VY = 0; v.Y = 0; }
            best.Wake = Math.Max(best.Wake, d.Stat("swapDaze")); best.Target = null; best.Retarget = 0; best.SwapT = d.Stat("swapDaze");
            Target = null; Retarget = 0; Attacking = .5;
            b.Cue("blink"); b.Show("blink", this); b.Show("blink", best); return true;
        }
        /// <summary>Seconds left dazed after a changeling's swap (for drawing).</summary>
        public double SwapT;

        /// <summary>A kindler claps: every burning foe within flareR m (flareN at least) takes what is left of its fire at once and blows up.</summary>
        bool FlareUp()
        {
            var d = Def;
            double R2 = d.Stat("flareR") * d.Stat("flareR");
            var hot = b.Alive(1 - Team).Where(f => !f.Dead && f.BurnT > 0 && f.BurnRate > 0 && Battle.Sq(f.X - X, f.Z - Z) < R2).ToList();
            if (hot.Count < d.Stat("flareN")) return false;
            Attacking = .6;
            foreach (var f in hot)
            {
                if (f.Dead) continue;
                double rest = f.BurnRate * f.BurnT * (f.Def.Has("wood") ? 2 : f.Def.Stat("melt", 1));
                f.BurnT = 0; f.BurnRate = 0; b.Show("fire", f, 1.4);
                double L = Battle.Hypot(f.X - X, f.Z - Z); if (L == 0) L = 1;
                f.Hurt(rest * d.Stat("flareK"), (f.X - X) / L, (f.Z - Z) / L, 1, .6, false, this);
                foreach (var v in b.Alive(1 - Team).ToList())
                {
                    if (v == f || v.Dead || v.Y > 1.5) continue;
                    double dx = v.X - f.X, dz = v.Z - f.Z, dd = Battle.Hypot(dx, dz);
                    if (dd > 1.4 + v.R) continue;
                    if (dd == 0) dd = 1;
                    v.Hurt(d.Stat("flareDmg") * b.Rand(.9, 1.1), dx / dd, dz / dd, 1.5, .5, false, this);
                }
            }
            b.Cue("boom"); return true;
        }

        /// <summary>A lender's partner: within lendR m, at least lendGap more whole than he is, the one with the most health.</summary>
        Fighter LendPick()
        {
            var d = Def;
            double fu = Hp / MaxHp, bs = 0;
            Fighter best = null;
            foreach (var v in b.Alive(1 - Team))
            {
                if (v.Dead || v.Removed || v.Def.Has("decoy") || v.Def.Stats.ContainsKey("segN") || v.Def.Stats.ContainsKey("lend") || v.Hidden || v.InShT > 0 || v.DuelW != null || v.Hp < v.MaxHp * (fu + d.Stat("lendGap"))) continue;
                double L = d.Stat("lendR") + R + v.R;
                if (Battle.Sq(v.X - X, v.Z - Z) > L * L) continue;
                if (v.Hp > bs) { bs = v.Hp; best = v; }
            }
            return best;
        }

        /// <summary>The bargain: each keeps his own greatest health, but they trade the share of it they have.</summary>
        void LendSwap(Fighter v)
        {
            b.Cue("lend"); double fu = Hp / MaxHp, fv = v.Hp / v.MaxHp;
            Hp = Math.Min(MaxHp, fv * MaxHp); v.Hp = Math.Max(1, fu * v.MaxHp);
            lendC = Def.Stat("lend"); Attacking = .8;
        }

        /// <summary>A dancer may slip a blow, an arrow or an axe aimed at her (not while tangled); the dice roll only for a dodger.</summary>
        internal void Heard(string sound) => b.CueSeldom(sound);
        /// <summary>What a throw or a shot of this kind sounds like as it leaves the hand.</summary>
        static string ThrowCue(UnitDef d)
        {
            switch (d.Kind)
            {
                case "ice": return d.Stats.ContainsKey("shrT") ? "spark" : "ice";
                case "fire": return "burst";
                case "dart": return "dart";
                case "shard": return "shard";
                default: return "whoosh";
            }
        }
        internal bool Dodged()
        {
            if (!Def.Stats.ContainsKey("dodge") || Dead || Net > 0 || b.Rand(0, 1) >= Def.Stat("dodge")) return false;
            DodgeT = .3;
            return true;
        }

        /// <summary>A ranger's other arrows, each at the next nearest foe to the first mark that is still within his reach.</summary>
        void TwinShots(Fighter t)
        {
            double R0 = Def.Range + R;
            var used = new List<Fighter> { t };
            for (int i = 0; i < Def.Stat("twin"); i++)
            {
                Fighter best = null; double bd = 1e9;
                foreach (var v in b.Alive(1 - Team))
                {
                    if (v.Dead || used.Contains(v) || Battle.Hypot(v.X - X, v.Z - Z) > R0 + v.R) continue;
                    double dd = Battle.Sq(v.X - t.X, v.Z - t.Z);
                    if (dd < bd) { bd = dd; best = v; }
                }
                if (best == null) break;
                used.Add(best);
                b.Shoot(this, best, "arrow");
            }
        }

        /// <summary>Roots burst up round a treant: every close foe is held where it stands for root s and scratched.</summary>
        void Roots(List<Fighter> near)
        {
            b.Cue("stomp"); var d = Def;
            Attacking = .6;
            foreach (var f in near)
            {
                f.RootT = Math.Max(f.RootT, d.Stat("root"));
                if (f.Def.Id == "rider") f.LoseRunUp();
                f.Hurt(d.Stat("rootDmg") * b.Rand(.85, 1.15), .01, 0, 0, 0, false, this);
            }
        }

        static bool Lullable(Fighter v) => !(v.Dead || v.Removed || v.StoneT > 0 || v.Def.Has("fly") || v.Def.Race == "undead");

        /// <summary>A harpist plays while a foe is within lullR m; after lull s unbroken every foe there falls asleep for lullSleep s, then she rests lullGap s.</summary>
        /// <summary>A foe on the ground within shiftR, or his health below shiftHp; never while netted, stone, ice, asleep or rooted.</summary>
        bool ShiftDue()
        {
            var d = Def;
            if (Net > 0 || StoneT > 0 || IceT > 0 || SleepT > 0 || FrogT > 0 || RootT > 0 || Y > .3) return false;
            if (Hp < MaxHp * d.Stat("shiftHp")) return true;
            double sr = d.Stat("shiftR");
            foreach (var v in b.Alive(1 - Team)) if (!v.Dead && !v.Under && !v.Def.Has("fly") && !v.Def.Has("decoy") && Battle.Sq(v.X - X, v.Z - Z) < (sr + v.R) * (sr + v.R)) return true;
            return false;
        }

        /// <summary>The werewolf howls and is a great wolf for the rest of the fight: bigger, healed a little, his card becomes the wolf form's.</summary>
        void Shapeshift()
        {
            b.Cue("howl"); b.Show("turn", this); var d = Def;
            MaxHp = Math.Floor(MaxHp * d.Stat("shiftGrow") + .5); Hp = Math.Min(MaxHp, Hp + MaxHp * d.Stat("shiftHeal"));
            var nd = Def = b.Data.Unit(d.Texts["shift"]); R = nd.Radius; Mass = nd.Mass; Speed = nd.Speed * b.Rand(.92, 1.08);
            Cd = Math.Max(Cd, .5); Wake = Math.Max(Wake, .5); Target = null; Retarget = 0; Shifted = true;
        }

        /// <summary>Not the dead, the buried, ghosts, mirages, the undead or the beast folk, nor stone or ice.</summary>
        static bool Fearable(Fighter v) => !v.Dead && !v.Under && v.Inside == null && !v.Def.Has("ethereal") && !v.Def.Has("decoy") && v.Def.Race != "undead" && v.Def.Race != "wild" && !(v.StoneT > 0) && !(v.IceT > 0);

        /// <summary>The pack leader's howl: every foe within howlR that can be frightened (up to fearMass) runs from him for `fear` s.</summary>
        void HowlAt()
        {
            b.Cue("howl"); b.Show("howl", this, Def.Stat("howlR")); var d = Def; howlT = d.Stat("howl"); HowlA = .8; Cd = Math.Max(Cd, .5);
            double hr = d.Stat("howlR");
            foreach (var v in b.Alive(1 - Team))
                if (Fearable(v) && v.Def.Mass <= d.Stat("fearMass") && Battle.Sq(v.X - X, v.Z - Z) < (hr + v.R) * (hr + v.R)) { v.FearT = Math.Max(v.FearT, d.Stat("fear")); v.Fearer = this; }
        }

        /// <summary>Those whose gift is a spell, a song or a call.</summary>
        static bool Hushable(Fighter v) => v.Def.Kind == "heal" || v.Def.Kind == "aura";

        /// <summary>The owl's screech: every foe within hushR of the mark is struck, the casters there are hushed, the hidden shown.</summary>
        internal void FloatUp(Fighter s)
        {
            b.Cue("pop"); var d = s.Def; GumT = d.Stat("gumT"); GumH = d.Stat("gumH"); GumBy = s; GumFall = d.Stat("gumFall"); VY = 0; KX = KZ = 0; Attacking = 0;
        }
        void GumLand() { b.Cue("thud"); GumDrop = false; if (Dead) return; Hurt(GumFall * b.Rand(.9, 1.1), .01, 0, 0, 0, false, GumBy); }

        static bool CanStick(Fighter f) => !f.Dead && !f.Removed && !f.Def.Has("fly") && !f.Def.Has("ethereal") && !f.Def.Has("decoy") && !f.Under && f.Inside == null && f.ClingTo == null && f.Arc == null && f.ClungBy() == null && !(f.GumT > 0) && !(f.FrogT > 0) && f.Y < .3 && f.Y > -.2;
        void StickOn(Fighter h) { b.Cue("pop"); ClingTo = h; h.Clung = this; VY = 0; KX = KZ = 0; Attacking = .3; Cd = Def.Cooldown * .6; Target = h; }
        bool HoldOn()
        {
            var h = ClingTo;
            return !h.Dead && !h.Removed && !h.Under && h.Inside == null && !(h.GumT > 0) && !(h.FrogT > 0) && h.Team != Team && h.Y > -.3 && h.Y < 1.5 &&
                !Under && Flung == null && !(FrogT > 0) && !(StoneT > 0) && !(IceT > 0) && !(SleepT > 0) && !(Net > 0) && !(FearT > 0) && !(GumT > 0);
        }
        void Unstick()
        {
            var h = ClingTo; ClingTo = null; if (h != null && h.Clung == this) h.Clung = null; Target = null; Retarget = 0;
            if (Dead || Inside != null) return;
            double f = h != null ? h.Face : Face; VY = 2.5; KX = -Math.Sin(f) * 1.6; KZ = -Math.Cos(f) * 1.6; StickT = .8; Wake = Math.Max(Wake, .3);
        }
        void Riding(double dt)
        {
            // on his back, facing his way, gnawing him every cd s
            var h = ClingTo; double o = h.R * .55 + R * .2, f = h.Face;
            X = h.X - Math.Sin(f) * o; Z = h.Z - Math.Cos(f) * o; KX = KZ = 0; VY = 0; Face = f;
            Y += (h.Y + HeadH(h) * .5 - Y) * Math.Min(1, dt * 14);
            Cd -= dt * (Haste ? 1.3 : 1);
            if (Cd <= 0) { Cd = Def.Cooldown * b.Rand(.9, 1.1); Attacking = .3; if (!h.Dodged()) h.Hurt(Def.Damage * b.Rand(.85, 1.15), Math.Sin(f) * .01, Math.Cos(f) * .01, 0, 0, false, this); }
        }

        bool DareOk() { var g = DareBy; return g != null && !g.Dead && !g.Removed && !g.Under && g.Inside == null && g.Team != Team; }
        /// <summary>«Catch me!»: every foe within dareR m (two at least) drops his foe and goes for the giant for dareT s; healers, drummers and banners pay no heed.</summary>
        bool DareCall()
        {
            var d = Def; var vs = new List<Fighter>();
            foreach (var v in b.Alive(1 - Team)) { if (v.Dead || v.Under || v.Inside != null || v.ClingTo != null || v.Def.Has("decoy") || v.Def.Kind == "heal" || v.Def.Kind == "aura" || v.Def.Id == "healer" || Battle.Sq(v.X - X, v.Z - Z) > (d.Stat("dareR") + v.R) * (d.Stat("dareR") + v.R)) continue; vs.Add(v); }
            if (vs.Count < 2) return false;
            foreach (var v in vs) { v.DareT = d.Stat("dareT"); v.DareBy = this; v.Target = this; }
            Attacking = .5;
            b.Cue("horn"); b.Show("dare", this, Def.Stat("dareR")); return true;
        }

        /// <summary>The dearest friend fighting close in within tortR m of the cake: on foot, not too big, free.</summary>
        Fighter TortPick()
        {
            Fighter best = null; double bv = -1e9, R0 = Def.Stat("tortR");
            foreach (var u in b.Alive(Team))
            {
                var ud = u.Def;
                if (u == this || u.Dead || u.Removed || u.Under || u.Inside != null || u.TortBy != null || ud.Stats.ContainsKey("tortR") || !(ud.Kind == "melee" || ud.Kind == "smash" || ud.Kind == "spin" || ud.Kind == "bomb") || ud.Has("pet") || ud.Has("decoy") || ud.Has("fly") || ud.Stats.ContainsKey("dig") || ud.Has("stealth") || u.R > Def.Stat("tortMaxR") || !Battle.HumanRig(ud.Id) || u.ClingTo != null || u.RideH != null || u.Arc != null || u.Team0 != null) continue;
                double dd = Battle.Sq(u.X - X, u.Z - Z); if (dd > R0 * R0) continue;
                double v = ud.Cost - dd * .01; if (v > bv) { bv = v; best = u; }
            }
            return best;
        }
        void TortHide(Fighter v) { b.Cue("boing"); if (v.Hold) b.HoldRelease(v); v.Under = true; v.TortBy = this; v.tortDone = true; TortP = v; v.Target = null; v.KX = v.KZ = v.VY = 0; v.Y = 0; }
        bool TortFoe() { double R0 = Def.Stat("tortPop"); foreach (var f in b.Alive(1 - Team)) if (!f.Dead && !f.Removed && !f.Under && !f.Hidden && !f.Def.Has("decoy") && Battle.Sq(f.X - X, f.Z - Z) < (R + f.R + R0) * (R + f.R + R0)) return true; return false; }
        void TortRide()
        {
            var c = TortBy; X = c.X; Z = c.Z; Y = 0; KX = KZ = VY = 0; MoveX = MoveZ = 0; Face = c.Face;
            if (c.Dead || c.Removed || c.Under || c.Inside != null || c.Team != Team || c.TortP != this || c.TortFoe()) c.TortPop(this);
        }
        /// <summary>«Surprise!»: the friend jumps out before the cake, and the foes close by take a blow and stand dazed a moment.</summary>
        void TortPop(Fighter v)
        {
            b.Cue("popper"); b.Show("confetti", this, 1); v.TortBy = null; v.Under = false; if (TortP == v) TortP = null; b.tortAny = true;
            double x = X + Math.Sin(Face) * (R + v.R + .1), z = Z + Math.Cos(Face) * (R + v.R + .1); if (!Battle.OnGround(x, z)) { x = X; z = Z; }
            v.X = x; v.Z = z; v.Y = .4; v.VY = 5; v.Face = Face; v.Target = null; v.Retarget = 0; v.TortRu = b.Time + Def.Stat("tortRush"); // full of cake, he comes out in a sugar rush
            var d = Def;
            foreach (var f in b.Alive(1 - Team).ToList())
            {
                if (f.Dead || f.Removed || f.Under || f.Def.Has("decoy")) continue;
                double dx = f.X - X, dz = f.Z - Z, L = Battle.Hypot(dx, dz); if (L == 0) L = 1; if (L > d.Stat("tortBR") + f.R) continue;
                f.Hurt(d.Stat("tortDmg"), dx / L, dz / L, d.Stat("tortKnock"), .6, false, this);
                if (!f.Dead) { f.Wake = Math.Max(f.Wake, d.Stat("tortDaze")); f.Attacking = 0; }
            }
        }

        /// <summary>The head's path, newest first, a point every .25 m; the drums lie along it, segGap apart, each facing the one before.</summary>
        void DragonTrail()
        {
            var d = Def; double st = .25, need = d.Stat("segN") * d.Stat("segGap") + st; int cap = 2 * (int)Math.Ceiling(need / st + 3), n = (int)d.Stat("segN");
            if (trail == null) { trail = new List<double>(); double sx = Math.Sin(Face), sz = Math.Cos(Face); for (int k = 0; k * st <= need + st; k++) { trail.Add(X - sx * (k + 1) * st); trail.Add(Z - sz * (k + 1) * st); } }
            else { double dx = X - trail[0], dz = Z - trail[1]; if (dx * dx + dz * dz >= st * st) { trail.Insert(0, Z); trail.Insert(0, X); if (trail.Count > cap) trail.RemoveRange(cap, trail.Count - cap); } }
            if (SegP == null) { SegP = new double[n][]; for (int i = 0; i < n; i++) SegP[i] = new[] { X, Z, 0, 1.0 }; }
            var P = SegP; double px = X, pz = Z, acc = 0; int j = 0;
            for (int i = 0; i < n; i++)
            {
                double want = (i + 1) * d.Stat("segGap"); bool done = false;
                while (j < trail.Count / 2)
                {
                    double qx = trail[2 * j], qz = trail[2 * j + 1], L = Battle.Hypot(qx - px, qz - pz);
                    if (acc + L >= want) { double f = L > 1e-6 ? (want - acc) / L : 0; P[i][0] = px + (qx - px) * f; P[i][1] = pz + (qz - pz) * f; done = true; break; }
                    acc += L; px = qx; pz = qz; j++;
                }
                if (!done) { P[i][0] = px; P[i][1] = pz; }
            }
            for (int i = 0; i < n; i++) { double ax = i > 0 ? P[i - 1][0] : X, az = i > 0 ? P[i - 1][1] : Z, hx = ax - P[i][0], hz = az - P[i][1], L = Battle.Hypot(hx, hz); if (L > 1e-4) { P[i][2] = hx / L; P[i][3] = hz / L; } }
        }
        /// <summary>His head bites every foe at his jaws; every foe a drum of his body touches is struck and shoved out to its side (fliers pass over the body).</summary>
        void DragonSweep()
        {
            var d = Def; var P = SegP;
            foreach (var f in b.Alive(1 - Team).ToList())
            {
                if (f.Dead || f.Under || f.Inside != null || f.Y > 1.5) continue;
                double hx = f.X - X, hz = f.Z - Z;
                if (hx * hx + hz * hz < (R + f.R + .35) * (R + f.R + .35)) { Attacking = .3; if (!f.Dodged()) f.Hurt(d.Damage * b.Rand(.9, 1.1), hx != 0 ? hx : .01, hz, d.Stat("knock"), .4, false, this); continue; }
                if (f.Def.Has("fly") || P == null) continue;
                for (int i = 0; i < P.Length; i++)
                {
                    var q = P[i]; double ox = f.X - q[0], oz = f.Z - q[1]; if (ox * ox + oz * oz > (d.Stat("segR") + f.R) * (d.Stat("segR") + f.R)) continue;
                    double nx = -q[3], nz = q[2], sd = ox * nx + oz * nz >= 0 ? 1 : -1; b.Cue("whip"); f.Hurt(d.Stat("sweep") * b.Rand(.85, 1.15), nx * sd, nz * sd, d.Stat("sweepK"), .2, false, this); break;
                }
            }
        }

        /// <summary>The fortune teller opens every `fort` s while a foe is within fortR + 1 m of her.</summary>
        void FortTick(double dt)
        {
            var d = Def; if ((ftT = (ftT ?? d.Stat("fort") * .5) - dt) > 0) return;
            double R2 = (d.Stat("fortR") + 1) * (d.Stat("fortR") + 1); if (!b.Alive(1 - Team).Any(v => !v.Dead && !v.Under && Battle.Sq(v.X - X, v.Z - Z) < R2)) { ftT = .3; return; }
            ftT = d.Stat("fort"); Fortune(Math.Min(3, (int)Math.Floor(b.Rand(0, 4))));
        }
        /// <summary>0 luck heals each friend within fortR, 1 storm strikes the fortN nearest foes, 2 wind throws back every foe, 3 strength strengthens each friend's blows.</summary>
        void Fortune(int k)
        {
            b.Cue("fortune"); var d = Def; double R2 = d.Stat("fortR") * d.Stat("fortR"); Attacking = .3;
            if (k == 0 || k == 3)
            {
                foreach (var v in b.Alive(Team))
                {
                    if (v.Dead || v.Removed || v.Under || v.Inside != null || v.Def.Has("decoy") || Battle.Sq(v.X - X, v.Z - Z) > R2) continue;
                    if (k == 0) { double h = Math.Min(v.MaxHp - v.Hp, d.Stat("fortHeal")); if (h > 0) v.Hp += h; } else { v.FsT = d.Stat("fortBoostT"); v.FsK = d.Stat("fortBoost"); }
                }
            }
            else
            {
                var fs = b.Alive(1 - Team).Where(v => !v.Dead && !v.Removed && !v.Under && v.Inside == null && !v.Def.Has("decoy") && Battle.Sq(v.X - X, v.Z - Z) <= R2).ToList();
                if (k == 1) { foreach (var v in fs.OrderBy(v => Battle.Sq(v.X - X, v.Z - Z)).Take((int)d.Stat("fortN")).ToList()) { double L = Battle.Hypot(v.X - X, v.Z - Z); if (L == 0) L = 1; v.Hurt(d.Stat("fortDmg"), (v.X - X) / L, (v.Z - Z) / L, .6, 0, false, this); } }
                else foreach (var v in fs) { double L = Battle.Hypot(v.X - X, v.Z - Z); if (L == 0) L = 1; v.Hurt(0, (v.X - X) / L, (v.Z - Z) / L, d.Stat("fortKnock"), 1, false, this); }
            }
        }

        /// <summary>The screen bearer of his side standing between him and the shooter: up to screenR m in front along the line to src, within screenW of it, facing that way.</summary>
        Fighter ScreenOf(Fighter src)
        {
            Fighter best = null; double bd = 1e9, ax = src.X - X, az = src.Z - Z, L = Battle.Hypot(ax, az); if (L < 1) return null; double ux = ax / L, uz = az / L;
            foreach (var u in b.Alive(Team))
            {
                if (u == this || !u.Def.Stats.ContainsKey("screenK") || u.Dead || u.Removed || u.Under || u.Inside != null || u.FrogT > 0 || u.GumT > 0) continue;
                double rx = u.X - X, rz = u.Z - Z, along = rx * ux + rz * uz; if (along < .3 || along > u.Def.Stat("screenR") || along > L - .5) continue;
                if (Math.Abs(rx * uz - rz * ux) > u.Def.Stat("screenW") || Math.Sin(u.Face) * ux + Math.Cos(u.Face) * uz < .2) continue;
                if (along < bd) { bd = along; best = u; }
            }
            return best;
        }

        /// <summary>He would strike now: each registrar of the other side within regR m lets one blow through each regGap s among all the foes near her; he strikes only when every one of them near him has a turn free (and takes it), else he waits.</summary>
        bool RegWait()
        {
            Fighter near = null, busy = null; double now = b.Time;
            foreach (var r in b.Regs)
            {
                if (r.Team == Team || r.Dead || r.Removed || r.Under || r.Inside != null || r.SleepT > 0 || r.IceT > 0 || r.StoneT > 0 || r.FrogT > 0 || r.GumT > 0 || Battle.Sq(r.X - X, r.Z - Z) > r.Def.Stat("regR") * r.Def.Stat("regR")) continue;
                near = near ?? r; if (r.rgNext > now) { busy = r; break; }
            }
            if (near == null) return false;
            if (busy == null) { b.CueSeldom("stamp"); foreach (var r in b.Regs) if (r.Team != Team && !r.Dead && !r.Removed && Battle.Sq(r.X - X, r.Z - Z) <= r.Def.Stat("regR") * r.Def.Stat("regR")) r.rgNext = now + r.Def.Stat("regGap"); rgQ = false; return false; }
            rgQ = true;
            return true;
        }

        /// <summary>The jelly king springs onto the foe with the most foes round it, 4 to leapR m off, on land.</summary>
        bool LeapAt()
        {
            var d = Def; double A2 = d.Stat("leapAoe") * d.Stat("leapAoe"); Fighter best = null; double bs = 0;
            foreach (var f in b.Alive(1 - Team))
            {
                if (f.Dead || f.Under || f.Def.Has("fly") || f.Y > .3) continue;
                double dd = Battle.Hypot(f.X - X, f.Z - Z); if (dd < 4 || dd > d.Stat("leapR") || !Battle.OnGround(f.X, f.Z)) continue;
                int n = 0; foreach (var o in b.Alive(1 - Team)) if (!o.Dead && !o.Def.Has("fly") && Battle.Sq(o.X - f.X, o.Z - f.Z) < A2) n++;
                double sc = n * 10 - dd * .1; if (sc > bs) { bs = sc; best = f; }
            }
            if (best == null) return false;
            double bx = best.X - X, bz = best.Z - Z, D = Battle.Hypot(bx, bz); bx /= D; bz /= D;
            double vy = 9, a = Math.Exp(-.3 * 2 * vy / 24), air = (1 - a) / .3, k = D / (air + a / 6);
            KX = bx * k; KZ = bz * k; VY = vy; Leaping = true; Face = Math.Atan2(bx, bz); Wake = .3; Attacking = .5;
            b.Cue("whoosh"); return true;
        }

        /// <summary>He crashes down: leapDmg to every foe within leapAoe (less towards the edge), knocked flat, outward.</summary>
        void LeapLand()
        {
            b.Cue("stomp"); int flat = 0; Leaping = false; KX *= .2; KZ *= .2; var d = Def; double R0 = d.Stat("leapAoe");
            if (!Dead) foreach (var f in b.Alive(1 - Team).ToList())
            {
                if (f.Dead || f.Def.Has("fly") || f.Def.Has("ethereal") || f.Under) continue;
                double dx = f.X - X, dz = f.Z - Z, dd = Battle.Hypot(dx, dz); if (dd > R0 + f.R) continue;
                double k = 1 - dd / (R0 + f.R) * .5; f.Hurt(d.Stat("leapDmg") * k * b.Rand(.9, 1.1), dd > .01 ? dx : .01, dz, 4 * k, 2.5 * k, false, this); b.HoldBreath(++flat, 3, .06);
            }
        }

        /// <summary>A drop at mergeAt of her health or less flows into the nearest other drop of her side within mergeR m that has room for her (looked at four times a second).</summary>
        void MergeTick(double dt)
        {
            var d = Def; if ((mrgCk -= dt) > 0) return; mrgCk = .25;
            if (Hp > MaxHp * d.Stat("mergeAt") || Inside != null || Under || ClingTo != null || GumT > 0 || FrogT > 0 || Y > .3) return;
            Fighter best = null; double bd = d.Stat("mergeR") * d.Stat("mergeR");
            foreach (var v in b.Alive(Team))
            {
                if (v == this || v.Def.Id != Def.Id || v.Dead || v.Removed || v.Inside != null || v.Under || v.ClingTo != null || v.GumT > 0 || v.FrogT > 0 || v.Y > .3 || MrgL + v.MrgL + 1 > d.Stat("merge")) continue;
                double q = Battle.Sq(v.X - X, v.Z - Z); if (q < bd) { bd = q; best = v; }
            }
            if (best != null) MergeInto(best);
        }
        void MergeInto(Fighter v)
        {
            b.Cue("gulp"); var d = v.Def; int L = v.MrgL + MrgL + 1;
            v.MaxHp += MaxHp; v.Hp = Math.Min(v.MaxHp, v.Hp + Hp + MaxHp * d.Stat("mergeHeal")); v.MrgL = L; v.MrgK = 1 + d.Stat("mergeK") * L;
            v.R = d.Radius * (1 + d.Stat("mergeS") * L); v.Mass = d.Mass * (L + 1) * (v.ShrT > 0 ? v.ShrM : 1);
            Remove();
        }

        /// <summary>The shot sinks into the aspic: he takes jcK of it, the rest is kept for JellyFling (when he is full, it strikes in full).</summary>
        double JellyCatch(double amount)
        {
            var d = Def; if (JcS == null) JcS = new List<double>(); if (JcS.Count >= d.Stat("jcN")) return amount;
            if (JcS.Count == 0) jcT = d.Stat("jcEvery"); b.CueSeldom("gloop"); JcS.Add(amount); if (JcS.Count >= d.Stat("jcN")) jcT = 0;
            return amount * d.Stat("jcK");
        }
        /// <summary>He shakes, and every stuck shot flies out at the foes within jcR m, nearest first and round again, for jcOut of its harm.</summary>
        void JellyFling()
        {
            b.Cue("fling"); b.Show("goo", this, Def.Stat("jcR") * .5); var d = Def; double R2 = d.Stat("jcR") * d.Stat("jcR");
            var fs = b.Alive(1 - Team).Where(f => !f.Dead && !f.Removed && !f.Under && f.Inside == null && !f.Def.Has("decoy") && Battle.Sq(f.X - X, f.Z - Z) < R2).ToList();
            if (fs.Count == 0) { jcT = .3; return; }
            fs = fs.OrderBy(f => Battle.Sq(f.X - X, f.Z - Z)).ToList();
            var st = JcS; JcS = new List<double>(); Attacking = .3;
            for (int i = 0; i < st.Count; i++)
            {
                var t = fs[i % fs.Count]; if (t.Dead) continue; double L = Battle.Hypot(t.X - X, t.Z - Z); if (L == 0) L = 1;
                t.Hurt(st[i] * d.Stat("jcOut"), (t.X - X) / L, (t.Z - Z) / L, .6, .1, true, this);
            }
        }

        /// <summary>The stag calls the moonlight on every friend within moonR (not himself): at least moonMin of them, and a foe within 16.</summary>
        bool MoonCall()
        {
            var d = Def; double R2 = d.Stat("moonR") * d.Stat("moonR");
            if (!b.Alive(1 - Team).Any(f => !f.Dead && !f.Def.Has("decoy") && Battle.Sq(f.X - X, f.Z - Z) < 256)) return false;
            var fs = b.Alive(Team).Where(a => a != this && !a.Dead && !a.Def.Has("decoy") && !a.Under && a.Inside == null && Battle.Sq(a.X - X, a.Z - Z) < R2).ToList();
            if (fs.Count < d.Stat("moonMin")) return false;
            foreach (var a in fs) a.MoonT = d.Stat("moonDur");
            Attacking = .5;
            b.Cue("moon"); b.Show("moon", this, Def.Stat("moonR")); return true;
        }

        /// <summary>The most valuable foe within her reach, close ones first.</summary>
        Fighter PickHex()
        {
            var d = Def; Fighter best = null; double bs = -1e9;
            foreach (var f in b.Alive(1 - Team))
            {
                if (f.Dead || f.FrogT > 0 || f.Def.Has("decoy") || f.Hidden || f.Under || f.Inside != null || f.StoneT > 0 || f.IceT > 0 || f.Y < -.3) continue;
                double dd = Battle.Hypot(f.X - X, f.Z - Z); if (dd > d.Stat("aura") + f.R) continue;
                double sc = f.Def.Cost - dd * 3; if (sc > bs) { bs = sc; best = f; }
            }
            return best;
        }

        /// <summary>The foe is a frog for hexDur s (half for a costly one).</summary>
        void Hex(Fighter v)
        {
            b.Cue("hex"); b.Show("hex", v); var d = Def; if (v.Hold) b.HoldRelease(v);
            v.FrogT = d.Stat("hexDur") * (v.Def.Cost >= d.Stat("hexBig") ? .5 : 1); v.KX = v.KZ = 0; v.MoveX = v.MoveZ = 0; v.Target = null; Attacking = .5;
        }

        /// <summary>A fairy spark shrinks a foe for shrT s (another spark only keeps him small longer).</summary>
        internal void ShrinkOn(Fighter u)
        {
            var d = u.Def; if (Dead || Removed || Under || Inside != null || Def.Has("decoy")) return;
            if (!(ShrT > 0)) { b.Cue("shrink"); b.Show("fairy", this); ShrS = d.Stat("shrS"); ShrM = d.Stat("shrM"); ShrK = d.Stat("shrK"); Mass *= ShrM; }
            ShrT = d.Stat("shrT");
        }
        void ShrinkTick(double dt)
        {
            if ((ShrT -= dt) > 0) return;
            ShrT = 0; ShrS = 1; Mass = Def.Mass * (MrgL + 1); // a merged drop keeps its bulk
        }

        static bool GateOk(Fighter v) => !(v.Dead || v.Removed || v.Under || v.Inside != null || v.Arc != null || v.Def.Has("decoy") || v.Def.Stats.ContainsKey("segN") || v.Hidden || v.Rooted || v.GumT > 0 || v.ClingTo != null || v.ClungBy() != null || v.Y > .3 || !Battle.OnGround(v.HomeX, v.HomeZ));

        /// <summary>Of the foes within her reach (and a little more), the dearest for what health he has left.</summary>
        Fighter GatePick()
        {
            var d = Def; Fighter best = null; double bs = 0;
            foreach (var v in b.Alive(1 - Team))
            {
                if (!GateOk(v)) continue; double L = d.Range + R + v.R + 1; if (Battle.Sq(v.X - X, v.Z - Z) > L * L) continue;
                double sc = v.Def.Cost * v.Hp / v.MaxHp; if (sc > bs) { bs = sc; best = v; }
            }
            return best;
        }

        /// <summary>A fairy ring opens under v: he stands where he began the battle, dazed a moment.</summary>
        void GateSend(Fighter v)
        {
            b.Cue("gate"); b.Show("gate", v); b.Show("gate", v.HomeX, 0, v.HomeZ, v.R); var d = Def;
            v.X = v.HomeX; v.Z = v.HomeZ; v.KX = v.KZ = 0; v.VY = 0; v.Y = 0; v.MoveX = v.MoveZ = 0;
            v.Wake = Math.Max(v.Wake, d.Stat("gateDaze")); v.Target = null; v.Retarget = 0;
            gateT = d.Stat("gate"); if (Target == v) { Target = null; Retarget = 0; }
        }

        /// <summary>The whisperer's blow learns the foe's true name: from now on he harms her for nameK only.</summary>
        void NameOn(Fighter t)
        {
            if (t.Def.Has("decoy") || t.Team == Team) return;
            if (NmSet == null) NmSet = new HashSet<Fighter>();
            if (NmSet.Add(t)) b.Cue("whisper");
        }

        void HushAt(Fighter t)
        {
            b.Cue("hoot"); b.Show("hush", t, Def.Stat("hushR")); var d = Def; Attacking = .6;
            double hr = d.Stat("hushR");
            foreach (var v in b.Alive(1 - Team).ToList())
            {
                if (v.Dead || v.Under || v.Inside != null || Battle.Sq(v.X - t.X, v.Z - t.Z) > (hr + v.R) * (hr + v.R)) continue;
                if (v.Hidden) v.Hidden = false;
                if (Hushable(v)) v.SilT = Math.Max(v.SilT, d.Stat("hush"));
                double dx = v.X - t.X;
                v.Hurt(d.Damage * b.Rand(.9, 1.1), dx != 0 ? dx : .01, v.Z - t.Z, 0, 0, false, this);
            }
        }

        /// <summary>A bear shakes off every hold at once: nets, roots, slowing, sleep, fear, silence, daze, blindness, frost, disarming, spores, glaze, a charm, the icy water, the heat; and ice.</summary>
        void UnstopTick()
        {
            if (Slow > .02) Slow = .02;
            if (Net > .02) Net = .02;
            if (RootT > .02) RootT = .02;
            if (SleepT > .02) SleepT = .02;
            if (FearT > .02) FearT = .02;
            if (SilT > .02) SilT = .02;
            if (LagT > .02) LagT = .02;
            if (Daze > .02) Daze = .02;
            if (Blind > .02) Blind = .02;
            if (FrostT > .02) FrostT = .02;
            if (DisarmT > .02) DisarmT = .02;
            if (ConfT > .02) ConfT = .02;
            if (SlickT > .02) SlickT = .02;
            if (StickT > .02) StickT = .02;
            if (DareT > .02) DareT = .02;
            if (CharmT > .02) CharmT = .02;
            if (PlgT > .02) PlgT = .02;
            if (SunT > .02) SunT = .02;
            if (IceT > 0) IceT = 0;
        }

        /// <summary>A cone of flame toward the target: every foe within range and inside the cone is scorched and set alight; a dragon sets the ground alight along it.</summary>
        void BreathAt(Fighter t)
        {
            b.Cue("breath"); b.Show("flames", this, Def.Range, Math.Atan2(t.X - X, t.Z - Z)); var d = Def;
            double L = Battle.Hypot(t.X - X, t.Z - Z); if (L == 0) L = 1;
            double fx = (t.X - X) / L, fz = (t.Z - Z) / L, Rr = d.Range + R, cone = d.Stat("cone");
            Attacking = .5;
            foreach (var v in b.Alive(1 - Team).ToList())
            {
                if (v.Dead || v.Under || v.Inside != null) continue;
                double dx = v.X - X, dz = v.Z - Z, dd = Battle.Hypot(dx, dz); if (dd == 0) dd = .01;
                if (dd > Rr + v.R || (dd > R + v.R && (dx * fx + dz * fz) / dd < cone)) continue;
                if (v.Hidden) v.Hidden = false;
                v.Hurt(d.Damage * b.Rand(.9, 1.1), dx, dz, 0, 0, false, this);
                if (!v.Dead) v.Ignite(this, 0);
            }
            if (d.Stats.ContainsKey("blaze"))
                for (double s = 1.2; s <= Rr + .2; s += 1.3) b.Flames.Add(new Battle.Flame { Team = Team, Src = this, X = X + fx * s, Z = Z + fz * s, R = .85, T = d.Stat("blaze"), Tick = .25 });
        }

        /// <summary>Every trailGap m a firetail runs, the ground just behind her catches fire; over her own trail she rekindles it.</summary>
        void TrailStep(double ox, double oz)
        {
            var d = Def;
            double st = Battle.Hypot(X - ox, Z - oz);
            if (Y > .3 || Under || Inside != null || st < 1e-4) return;
            trD += st; if (trD < d.Stat("trailGap")) return; trD -= d.Stat("trailGap");
            double bx = X - (X - ox) / st * .55, bz = Z - (Z - oz) / st * .55;
            if (!Battle.OnGround(bx, bz)) return;
            double g2 = d.Stat("trailGap") * d.Stat("trailGap") * .45;
            foreach (var f in b.Flames) if (f.Src == this && Battle.Sq(f.X - bx, f.Z - bz) < g2) { f.T = d.Stat("trailT"); return; }
            b.Flames.Add(new Battle.Flame { Team = Team, Src = this, X = bx, Z = bz, R = d.Stat("trailR"), T = d.Stat("trailT"), Tick = .25 });
        }

        /// <summary>A spiked tail sweeps every ground foe at his side or his back within tailR.</summary>
        void TailTick(double dt)
        {
            var d = Def;
            if (TailA > 0) TailA -= dt;
            if ((tailT -= dt) > 0) return;
            if (SleepT > 0 || IceT > 0 || Net > 0 || Inside != null || Y > .3 || Y < -.1) return;
            var hit = new List<Fighter>();
            foreach (var v in b.Alive(1 - Team))
            {
                if (v.Dead || v.Removed || v.Def.Has("fly") || v.Inside != null || v.Under || v.Y > .5 || v.Y < -.2) continue;
                double dx = v.X - X, dz = v.Z - Z, Rr = d.Stat("tailR") + v.R;
                if (Math.Abs(dx) >= Rr || Math.Abs(dz) >= Rr || dx * dx + dz * dz >= Rr * Rr) continue;
                if (BackOf(this, v)) hit.Add(v);
            }
            if (hit.Count == 0) return;
            b.Cue("smash"); b.Show("sweep", this, Def.Stat("tailR")); tailT = d.Stat("tailCd"); TailA = .4;
            foreach (var v in hit)
            {
                double dx = v.X - X, dz = v.Z - Z, dd = Battle.Hypot(dx, dz); if (dd == 0) dd = 1;
                v.Hurt(d.Stat("tail") * b.Rand(.9, 1.1), dx / dd, dz / dd, d.Stat("tailKnock"), .6, false, this);
            }
        }

        static bool BackLine(Fighter v) => v.Def.Range >= 3 || v.Def.Id == "healer" || v.Def.Kind == "aura" || v.Def.Kind == "heal";

        /// <summary>Where the knight lands: at the foe's back, else at either side, else in front of it; on the ground and clear of walls.</summary>
        bool BlinkSpot(Fighter v, out double sx, out double sz)
        {
            double dx = v.X - X, dz = v.Z - Z, L = Battle.Hypot(dx, dz); if (L == 0) L = .01;
            double ux = dx / L, uz = dz / L, D = R + v.R + .15;
            foreach (var (a, c) in new[] { (1, 0), (0, 1), (0, -1), (-1, 0) })
            {
                double x = v.X + (ux * a - uz * c) * D, z = v.Z + (uz * a + ux * c) * D;
                if (Battle.OnGround(x, z) && !b.Blockers.Any(q => Battle.Sq(x - q.x, z - q.z) < (R + .75) * (R + .75))) { sx = x; sz = z; return true; }
            }
            sx = sz = 0; return false;
        }

        /// <summary>The foe to leap to: on the ground, seen, blinkMin to blinkR m off; the back line first, then the hurt, then the near.</summary>
        Fighter PickBlink(bool backOnly)
        {
            var d = Def; Fighter best = null; double bs = 1e9;
            foreach (var v in b.Alive(1 - Team))
            {
                if (v.Dead || v.Under || v.Inside != null || v.Hidden || v.Def.Has("fly")) continue;
                double dd = Battle.Hypot(v.X - X, v.Z - Z);
                if (dd < d.Stat("blinkMin") || dd > d.Stat("blinkR")) continue;
                bool back = BackLine(v); if (backOnly && !back) continue;
                double sc = dd * .3 - (back ? 4 : 0) - (1 - v.Hp / v.MaxHp) * 2;
                if (sc < bs && BlinkSpot(v, out _, out _)) { bs = sc; best = v; }
            }
            return best;
        }

        /// <summary>The knight steps through the stars to the foe's back and strikes at once.</summary>
        bool BlinkAt(Fighter v)
        {
            if (!BlinkSpot(v, out double sx, out double sz)) return false;
            X = sx; Z = sz; KX = KZ = 0; MoveX = MoveZ = 0;
            double nx = v.X - X, nz = v.Z - Z, L = Battle.Hypot(nx, nz); if (L == 0) L = .01;
            Face = Math.Atan2(nx, nz); Target = v; Retarget = 1.2; Attacking = .3; Cd = Math.Max(Cd, Def.Cooldown * .6);
            v.Hurt(Def.Stat("blinkDmg") * b.Rand(.9, 1.1), nx / L, nz / L, 2, 0, false, this);
            b.Cue("blink"); b.Show("blink", this); return true;
        }

        /// <summary>Star shields on the wardN friends within wardR who need them most; none while no foe is near.</summary>
        bool CastWard()
        {
            var d = Def; double wr = d.Stat("wardR"), F2 = (wr + 7) * (wr + 7), wh = d.Stat("wardHp");
            if (!b.Alive(1 - Team).Any(f => !f.Dead && Battle.Sq(f.X - X, f.Z - Z) < F2)) return false;
            var c = new List<(double k, Fighter a)>();
            foreach (var a in b.Alive(Team))
            {
                if (a == this || a.Dead || a.Under || a.Inside != null || a.Def.Has("decoy") || a.WardHp > wh * .4) continue;
                double dd = Battle.Hypot(a.X - X, a.Z - Z); if (dd > wr) continue;
                c.Add((a.Hp / a.MaxHp - (a.HitT > 1 ? .5 : 0) + dd * .03, a));
            }
            if (c.Count == 0) return false;
            Attacking = .5;
            foreach (var (_, a) in c.OrderBy(q => q.k).Take((int)d.Stat("wardN"))) { a.WardHp = wh; a.WardMax = wh; a.WardT = d.Stat("wardDur"); }
            b.Cue("ward"); return true;
        }

        /// <summary>A stargazer joins the nearest foe and up to cnstN-1 more foes near it into a constellation.</summary>
        void CnstTick(double dt)
        {
            var d = Def;
            if ((cnstCdT -= dt) > 0) return;
            if (SleepT > 0 || IceT > 0 || SilT > 0 || Inside != null) return;
            Fighter seed = null; double sd = d.Stat("cnstRange") * d.Stat("cnstRange");
            foreach (var v in b.Alive(1 - Team))
            {
                if (v.Dead || v.Removed || v.Under || v.Inside != null || v.Def.Has("decoy")) continue;
                double q = Battle.Sq(v.X - X, v.Z - Z); if (q < sd) { sd = q; seed = v; }
            }
            if (seed == null) return;
            double R2 = d.Stat("cnstR") * d.Stat("cnstR");
            var cs = new List<(double q, Fighter v)>();
            foreach (var v in b.Alive(1 - Team))
            {
                if (v == seed || v.Dead || v.Removed || v.Under || v.Inside != null || v.Def.Has("decoy")) continue;
                double q = Battle.Sq(v.X - seed.X, v.Z - seed.Z); if (q < R2) cs.Add((q, v));
            }
            if (cs.Count == 0) { cnstCdT = .5; return; }
            var g = new Battle.Constellation { By = this, M = new List<Fighter> { seed } };
            g.M.AddRange(cs.OrderBy(c => c.q).Take((int)d.Stat("cnstN") - 1).Select(c => c.v));
            foreach (var v in g.M) { v.CnstG = g; v.CnstT = d.Stat("cnst"); }
            b.Cue("chime"); foreach (var v in g.M) b.Show("bless", v); cnstCdT = d.Stat("cnstCd"); Attacking = .3;
        }

        /// <summary>The harm this star took echoes on each other star of its constellation.</summary>
        void StarEcho(double amount, Fighter src)
        {
            var g = CnstG; double k = g.By.Def.Stat("cnstK");
            b.starEchoing = true;
            try { foreach (var m in g.M) { if (m == this || m.Dead || m.Removed || m.CnstG != g || !(m.CnstT > 0)) continue; m.Hurt(amount * k, .01, 0, 0, 0, false, src); } }
            finally { b.starEchoing = false; }
        }

        /// <summary>A moon-keeper's moon goes round him and strikes the foes it passes (each at most once in orbitGap s).</summary>
        void OrbitTick(double dt)
        {
            var d = Def;
            if (IceT > 0 || SleepT > 0 || Inside != null || Under) return;
            OrbA = (OrbA + dt * Math.PI * 2 / d.Stat("orbitT")) % (Math.PI * 2);
            double now = orbClk += dt;
            double mx = X + Math.Sin(OrbA) * d.Stat("orbitR"), mz = Z + Math.Cos(OrbA) * d.Stat("orbitR");
            if (orbHit == null) orbHit = new Dictionary<Fighter, double>();
            foreach (var v in b.Alive(1 - Team).ToList())
            {
                if (v.Dead || v.Removed || v.Under || v.Inside != null || v.Def.Has("decoy")) continue;
                double Rr = d.Stat("orbitHit") + v.R, dx = v.X - mx, dz = v.Z - mz;
                if (Math.Abs(dx) >= Rr || Math.Abs(dz) >= Rr || dx * dx + dz * dz >= Rr * Rr) continue;
                if ((orbHit.TryGetValue(v, out var until) ? until : -9) > now) continue;
                orbHit[v] = now + d.Stat("orbitGap");
                double ox = v.X - X, oz = v.Z - Z, L = Battle.Hypot(ox, oz); if (L == 0) L = 1;
                v.Hurt(d.Stat("orbitDmg") * b.Rand(.9, 1.1), ox / L, oz / L, d.Stat("orbitKnock"), 0, false, this);
            }
        }

        /// <summary>The bell: the foes within bellR whose time can still be slowed (at least two) live at bellK of the speed for bellDur s.</summary>
        bool RingBell()
        {
            var d = Def; var vs = new List<Fighter>();
            foreach (var v in b.Alive(1 - Team))
            {
                if (v.Dead || v.Under || v.Inside != null || v.Removed || v.Def.Has("decoy") || v.LagT > 0 || v.lagImm > 0 || Battle.Sq(v.X - X, v.Z - Z) > (d.Stat("bellR") + v.R) * (d.Stat("bellR") + v.R)) continue;
                vs.Add(v);
            }
            if (vs.Count < 2) return false;
            BellA = 1; Attacking = Math.Max(Attacking, .3);
            foreach (var v in vs) { v.LagT = d.Stat("bellDur"); v.lagDur = d.Stat("bellImm"); v.LagK = d.Stat("bellK"); }
            b.Cue("bell"); b.Show("chime", this, Def.Stat("bellR")); return true;
        }

        /// <summary>His blow winds a ticking alarm clock onto the foe (one at a time on a foe; one every alarmCd s from him).</summary>
        void AlarmOn(Fighter v)
        {
            var d = Def;
            if (v.AlarmA != null || v.Removed || v.Def.Has("decoy") || alarmCdT > 0) return;
            var a = new Battle.Alarm { V = v, By = this, X = v.X, Z = v.Z, T = d.Stat("alarmT"), Total = d.Stat("alarmT") };
            b.Cue("clack"); b.Alarms.Add(a); v.AlarmA = a; alarmCdT = d.Stat("alarmCd");
        }

        /// <summary>The harm the pendulum held back comes through evenly, in small doses (it is not held back again).</summary>
        void PendTick(double dt)
        {
            double x = Math.Min(PndS, pndR * dt); PndS -= x; pndAcc += x;
            if (pndAcc >= 4 || PndS <= .01)
            {
                double a = pndAcc; pndAcc = 0; if (PndS <= .01) PndS = 0;
                pndDrain = true;
                try { Hurt(a, .01, 0, 0, 0, false, null); } finally { pndDrain = false; }
            }
        }

        void Uproot() { Rooted = false; urT = 0; rtT = 0; }

        /// <summary>A bamboo man grows a joint every tallGap s (not while frozen or stone): more health and harder blows.</summary>
        void TallTick(double dt)
        {
            var d = Def;
            if (TallN >= d.Stat("tallMax") || IceT > 0 || StoneT > 0) return;
            if ((tallT += dt) < d.Stat("tallGap")) return;
            tallT = 0; TallN++;
            double g = d.Hp * d.Stat("tallK"); MaxHp += g; Hp = Math.Min(MaxHp, Hp + g);
        }

        /// <summary>A burr more on him (up to hitchMax); the pricking runs hitchDur s from now.</summary>
        internal bool HitchOn(Fighter u, int n)
        {
            var d = u.Def;
            if (Removed || Dead || Def.Has("decoy") || Under || Inside != null) return false;
            HchN = (int)Math.Min(d.Stat("hitchMax"), HchN + n); HchT = d.Stat("hitchDur"); hchBy = u; hchD = d;
            if (!(hchSp > 0)) hchSp = d.Stat("hitchGap");
            return true;
        }

        /// <summary>The burrs prick once a second; every hitchGap s one goes over to the nearest friend touching him who has none.</summary>
        void HitchTick(double dt)
        {
            var d = hchD;
            if ((HchT -= dt) <= 0) { HchN = 0; return; }
            if ((hchAcc += dt) >= 1) { hchAcc -= 1; Hurt(d.Stat("hitchDmg") * HchN, .01, 0, 0, 0, false, hchBy); if (Dead) return; }
            if ((hchSp -= dt) > 0) return;
            hchSp = d.Stat("hitchGap");
            Fighter best = null; double bd = 1e9;
            foreach (var f in b.Alive(Team))
            {
                if (f == this || f.Dead || f.Removed || f.Under || f.Inside != null || f.Def.Has("decoy") || f.HchN > 0) continue;
                double Rr = R + f.R + .35, q = Battle.Sq(f.X - X, f.Z - Z);
                if (q < Rr * Rr && q < bd) { bd = q; best = f; }
            }
            if (best != null && best.HitchOn(hchBy ?? this, 1)) best.hchD = d;
        }

        /// <summary>The nettle's lash: the foe, and the foe nearest him within rash2 m, itch for `rash` s.</summary>
        void RashOn(Fighter t)
        {
            var d = Def;
            void Give(Fighter v) { v.RhT = d.Stat("rash"); v.rhK = d.Stat("rashK"); v.rhBy = this; }
            Give(t);
            Fighter o = null; double od = d.Stat("rash2") * d.Stat("rash2");
            foreach (var f in b.Alive(1 - Team))
            {
                if (f == t || f.Dead || f.Removed || f.Under || f.Inside != null || f.Def.Has("decoy")) continue;
                double q = Battle.Sq(f.X - t.X, f.Z - t.Z); if (q < od) { od = q; o = f; }
            }
            if (o != null) Give(o);
        }

        /// <summary>He itches, and the harm he just did burns him too (no source: nothing strikes back).</summary>
        internal void RashBack(double amount)
        {
            b.Cue("pest"); var by = rhBy; double h0 = Hp;
            b.rashBusy = true;
            try { Hurt(amount * rhK, .01, 0, 0, 0, false, null); } finally { b.rashBusy = false; }
            if (by != null && by.Team != Team) by.Dealt += Math.Max(0, h0 - Hp);
        }

        /// <summary>A skunk's bite leaves the foe stinking.</summary>
        void StinkOn(Fighter v)
        {
            var d = Def;
            if (v.Removed || v.Def.Has("decoy")) return;
            v.StinkT = d.Stat("stink"); v.StinkR = d.Stat("stinkR"); v.StinkP = d.Stat("stinkPush");
        }

        /// <summary>The stinker's friends who can smell shy away from him.</summary>
        void StinkTick(double dt)
        {
            double Rr = StinkR, P = StinkP * dt;
            foreach (var a in b.Fighters)
            {
                if (a == this || a.Dead || a.Removed || a.Team != Team || a.Def.Has("fly") || a.Inside != null || a.Y > .3 || a.Y < -.1 || a.Def.Has("decoy") || Battle.NoBlood.Contains(a.Def.Race)) continue;
                double dx = a.X - X, dz = a.Z - Z;
                if (Math.Abs(dx) >= Rr || Math.Abs(dz) >= Rr) continue;
                double dd = Battle.Hypot(dx, dz);
                if (dd >= Rr || dd < 1e-6) continue;
                Battle.MoveIfGround(a, dx / dd * P, dz / dd * P);
            }
        }

        /// <summary>A cornered wolverine: foes on the ground within cornR beyond the first, at most cornMax (CnN); her blows come 1 + cornS*CnN times as often.</summary>
        double CornerK()
        {
            var d = Def;
            double R2 = d.Stat("cornR") * d.Stat("cornR"), mx = d.Stat("cornMax");
            int n = 0;
            if (!Dead) foreach (var f in b.Alive(1 - Team)) if (!f.Dead && !f.Under && f.Inside == null && !f.Def.Has("fly") && Battle.Sq(f.X - X, f.Z - Z) < R2 && ++n > mx) break;
            int cn = (int)Math.Min(mx, Math.Max(0, n - 1)); if (cn >= mx && CnN < cn) b.Cue("snarl"); CnN = cn; // cornered to the utmost
            return 1 + d.Stat("cornS") * CnN;
        }

        void LulTick(double dt, bool grounded)
        {
            var d = Def;
            double R0 = d.Stat("lullR");
            if (SilT > 0 || FrogT > 0) { LulT = 0; return; } // hushed or a frog: the tune is lost
            if (lulW > 0) { lulW -= dt; return; }
            if (!grounded || Net > 0 || IceT > 0 || StoneT > 0) return;
            if (!b.Alive(1 - Team).Any(v => Lullable(v) && Battle.Sq(v.X - X, v.Z - Z) < (R0 + v.R) * (R0 + v.R))) return;
            double was = LulT; LulT += dt; double beat = d.Stat("lull") / 5; if (Math.Floor(was / beat) != Math.Floor(LulT / beat) && LulT < beat * 4.5) b.Cue("pluck");
            if (LulT < d.Stat("lull")) return;
            foreach (var v in b.Alive(1 - Team))
            {
                if (!Lullable(v) || Battle.Sq(v.X - X, v.Z - Z) > (R0 + v.R) * (R0 + v.R)) continue;
                v.SleepT = Math.Max(v.SleepT, d.Stat("lullSleep")); v.MoveX = v.MoveZ = 0;
            }
            b.Cue("lull"); LulT = 0; lulW = d.Stat("lullGap"); Attacking = .9;
        }

        /// <summary>Down he goes: out of sight, out of reach, out of the way.</summary>
        void DigIn()
        {
            b.Cue("thud"); Under = true; digT = 0; dmark = b.PickDig(this); Y = -.6; VY = 0; KX = KZ = 0; Target = null;
        }

        /// <summary>Underground: straight for the mark at dig speed; up beside it, at a shore, or after digMax s.</summary>
        void Burrow(double dt)
        {
            var d = Def;
            digT += dt;
            var m = dmark;
            if (m == null || m.Dead || m.Removed || m.Under) m = dmark = b.PickDig(this);
            if (m == null || digT >= d.Stat("digMax")) { DigOut(); return; }
            double dx = m.X - X, dz = m.Z - Z, L = Battle.Hypot(dx, dz);
            if (L == 0) L = .01;
            if (L < m.R + R + .6) { DigOut(); return; }
            double st = Math.Min(L, d.Stat("dig") * dt), nx = X + dx / L * st, nz = Z + dz / L * st;
            if (!Battle.OnGround(nx, nz)) { DigOut(); return; }
            X = nx; Z = nz; Face = Math.Atan2(dx, dz);
        }

        /// <summary>Up through the ground: a burst of earth hurts, throws back and dazes the foes right around.</summary>
        void DigOut()
        {
            b.Cue("stomp"); var d = Def; if (Team == 0 || b.BothMine) b.Say("Рудокоп в тылу!", Team, 1.5);
            Under = false; Y = 0; VY = 5; Wake = .3; dmark = null;
            foreach (var f in b.Alive(1 - Team).ToList())
            {
                double dx = f.X - X, dz = f.Z - Z, dd = Battle.Hypot(dx, dz);
                if (f.Dead || dd > d.Stat("burstR") + f.R) continue;
                f.Hurt(d.Stat("burst") * b.Rand(.85, 1.15), dx != 0 ? dx : .01, dz, 2.5, 2, false, this);
                f.Wake = Math.Max(f.Wake, .8);
            }
        }

        /// <summary>A smith reforges the weapon of the dearest friend within forgeR m not yet reforged: he strikes forgeK harder to the end.</summary>
        bool ForgeOne()
        {
            var d = Def;
            double R2 = d.Stat("forgeR") * d.Stat("forgeR"), bs = -1e9;
            Fighter best = null;
            foreach (var f in b.Fighters)
            {
                if (f == this || f.Dead || f.Removed || f.forged || f.Under || f.HomeTeam != HomeTeam || !(f.Def.Damage > 0) || f.Def.Stats.ContainsKey("forge") ||
                    f.Master != null || f.From != null || f.Def.Cost <= 0) continue;
                double dd = Battle.Sq(f.X - X, f.Z - Z);
                if (dd > R2) continue;
                double sc = f.Def.Cost - dd * .5;
                if (sc > bs) { bs = sc; best = f; }
            }
            if (best == null) return false;
            best.forged = true; best.ForgeK = 1 + d.Stat("forgeK");
            Attacking = .5; Face = Math.Atan2(best.X - X, best.Z - Z);
            b.Cue("clank"); return true;
        }

        /// <summary>A winchman's friend to pull out: within rescR m (2 m at least), down to rescAt of his health with a foe at his side; the dearest.</summary>
        Fighter RescPick()
        {
            var d = Def;
            double R2 = d.Stat("rescR") * d.Stat("rescR"), bs = -1;
            Fighter best = null;
            foreach (var a in b.Alive(Team))
            {
                if (a == this || a.Dead || a.Removed || a.Rescued || a.Arc != null || a.Hidden || a.Def.Has("fly") || a.Def.Has("decoy") || a.Def.Stats.ContainsKey("segN") || a.ClingTo != null || a.GumT > 0 || a.StoneT > 0 || a.IceT > 0 || a.Def.Mass > d.Stat("rescMass") || a.Y > .2 || a.Hp > a.MaxHp * d.Stat("rescAt")) continue;
                double dd = Battle.Sq(a.X - X, a.Z - Z);
                if (dd > R2 || dd < 4) continue;
                bool near = false;
                foreach (var f in b.Alive(1 - Team)) if (!f.Dead && Battle.Sq(f.X - a.X, f.Z - a.Z) < (2.2 + a.R + f.R) * (2.2 + a.R + f.R)) { near = true; break; }
                if (!near) continue;
                double sc = a.Def.Cost * 100 - Math.Sqrt(dd);
                if (sc > bs) { bs = sc; best = a; }
            }
            return best;
        }

        /// <summary>The friend flies up over the winchman's head on the chain and lands just behind him.</summary>
        bool RescPull(Fighter a)
        {
            double dx = X - a.X, dz = Z - a.Z, L = Battle.Hypot(dx, dz);
            if (L == 0) L = 1;
            double x1 = X + dx / L * 1.3, z1 = Z + dz / L * 1.3;
            if (!Battle.OnGround(x1, z1)) { x1 = X + dx / L * .6; z1 = Z + dz / L * .6; if (!Battle.OnGround(x1, z1)) return false; }
            a.Arc = new HeaveArc { X0 = a.X, Z0 = a.Z, Y0 = a.Y, X1 = x1, Z1 = z1, T = .45 + L * .04, H = 1.4 + L * .1, By = this, Resc = true };
            a.VY = 0; a.KX = a.KZ = 0; a.Target = null; a.Retarget = .3; a.Rescued = true;
            Attacking = .8; Face = Math.Atan2(-dx, -dz);
            b.Cue("winch"); return true;
        }

        bool DuelOk()
        {
            var v = DuelW;
            return v != null && v.DuelW == this && !v.Dead && !v.Removed && v.Team != Team && Battle.Sq(v.X - X, v.Z - Z) < 144;
        }

        /// <summary>The foe a duelist calls out: of those within duelR m who fight, on the ground, the dearest for what health he has left.</summary>
        Fighter DuelPick()
        {
            var d = Def;
            Fighter best = null; double bs = 0;
            foreach (var v in b.Alive(1 - Team))
            {
                var k = v.Def.Kind;
                if (v.Dead || v.Removed || v.DuelW != null || v.Arc != null || v.Def.Has("decoy") || v.Def.Stats.ContainsKey("segN") || v.ClingTo != null || v.ClungBy() != null || v.GumT > 0 || v.Hidden || v.Y > .3 || DuelNo.Contains(k) || v.Def.Id == "healer") continue;
                double L = d.Stat("duelR") + R + v.R;
                if (Battle.Sq(v.X - X, v.Z - Z) > L * L) continue;
                double sc = v.Def.Cost * v.Hp / v.MaxHp;
                if (sc > bs) { bs = sc; best = v; }
            }
            return best;
        }
        static readonly HashSet<string> ThruKind = new HashSet<string> { "arrow", "axe", "net", "boulder", "falcon", "shot", "dart", "roll" };
        static readonly HashSet<string> DuelNo = new HashSet<string> { "heal", "aura", "decoy", "hive", "net", "hook", "gum", "hush", "falcon", "bomb" };

        void DuelStart(Fighter v)
        {
            b.Cue("duel"); var d = Def;
            DuelW = v; v.DuelW = this; DuelL = v.DuelL = d.Stat("duelT"); duelC = d.Stat("duel");
            Target = v; v.Target = this; Retarget = v.Retarget = 1;
            foreach (var o in b.Fighters) if (o != this && o != v && (o.Target == this || o.Target == v)) o.Retarget = 0;
            Attacking = .8;
        }

        void DuelEnd()
        {
            var v = DuelW;
            DuelW = null; DuelL = 0; Target = null; Retarget = 0;
            if (v != null && v.DuelW == this) { v.DuelW = null; v.DuelL = 0; v.Target = null; v.Retarget = 0; }
        }

        void DuelTick(double dt)
        {
            DuelL -= dt;
            if (DuelL <= 0 || !DuelOk()) DuelEnd();
        }

        /// <summary>Whom the hook goes for first, and the rider (the prototype's HOOK_PREY, RIDER_PREY).</summary>
        static readonly Dictionary<string, double> HookPrey = new Dictionary<string, double>
            { ["catapult"] = 14, ["ballista"] = 14, ["healer"] = 12, ["drummer"] = 12, ["banner"] = 12, ["archer"] = 10, ["bee"] = 10, ["netter"] = 10, ["falcon"] = 10 };
        static readonly Dictionary<string, double> RiderPrey = new Dictionary<string, double>
            { ["catapult"] = 16, ["ballista"] = 16, ["archer"] = 14, ["healer"] = 14, ["drummer"] = 14, ["banner"] = 14, ["bee"] = 14, ["netter"] = 12, ["hooker"] = 8, ["steppe"] = 10, ["falcon"] = 12 };
        static readonly Dictionary<string, double> NetPrey = new Dictionary<string, double>
            { ["rider"] = 8, ["beast"] = 8, ["bomber"] = 8, ["chief"] = 6, ["hammer"] = 6, ["steppe"] = 5, ["spear"] = 3, ["brawler"] = 2 };
        static readonly Dictionary<string, double> FalconPrey = new Dictionary<string, double>
            { ["catapult"] = 9, ["ballista"] = 9, ["archer"] = 8, ["healer"] = 8, ["bee"] = 7, ["netter"] = 7, ["falcon"] = 7, ["hooker"] = 6, ["steppe"] = 6, ["drummer"] = 4, ["banner"] = 4 };
        static double Prey(Dictionary<string, double> table, Fighter f) => table.TryGetValue(f.Def.Id, out var v) ? v : 0;

        static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
