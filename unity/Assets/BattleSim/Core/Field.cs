using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>A rectangle on the ground (open edges): a bridge, a ford.</summary>
    public readonly struct Area
    {
        public readonly double X0, X1, Z0, Z1;
        public Area(double x0, double x1, double z0, double z1) { X0 = x0; X1 = x1; Z0 = z0; Z1 = z1; }
        public bool Contains(double x, double z) => x > X0 && x < X1 && z > Z0 && z < Z1;
    }

    /// <summary>A round island top.</summary>
    public readonly struct Circle
    {
        public readonly double X, Z, R;
        public Circle(double x, double z, double r) { X = x; Z = z; R = r; }
    }

    /// <summary>
    /// A battle field (one entry of the prototype's MAPS): islands as circles, bridges between them, the two placing zones,
    /// broken colonnades (ruins) that nothing walks through. Read from maps.json (tools/unity/export-maps.js); what a field
    /// adds beyond that (lakes, fords, braziers, ...) stays in Raw until it is ported, and such fields are not Ported yet.
    /// </summary>
    public sealed class Field
    {
        public string Id, Name, Theme;
        public Circle[] Circles;
        public Area[] Bridges = new Area[0];
        /// <summary>Blue's zone [0] and red's [1].</summary>
        public Zone[] Zones;
        /// <summary>Colonnades: centre and turn; each is three solid circles along its base.</summary>
        public (double x, double z, double yaw)[] Ruins = new (double, double, double)[0];
        /// <summary>Flooded saddles between islands («Брод»): ground, slow to wade, with waterfalls off their open sides.</summary>
        public Area[] Fords = new Area[0];
        /// <summary>Lakes («Озеро»): a shallow rim to wade (r), a deep middle (deep) that is no ground, so a push there drowns.</summary>
        public (double x, double z, double r, double deep)[] Lakes = new (double, double, double, double)[0];
        /// <summary>Murky pools («Болото»): shallow, slow to wade.</summary>
        public Circle[] Marsh = new Circle[0];
        /// <summary>Thickets («Заросли»): a shot at one standing in them catches in the branches; slow to push through.</summary>
        public Circle[] Bush = new Circle[0];

        /// <summary>Sea ice between islands («Ледяной пролив»): dry ground where every blow throws a fighter IceKnock times as far.</summary>
        public Area[] Ice = new Area[0];
        /// <summary>Geysers («Долина гейзеров»): each blows every GeyserT s, its first blast GeyserT0 s in, at its phase ph.</summary>
        public (double x, double z, double r, double ph)[] Geysers = new (double, double, double, double)[0];
        /// <summary>«Арена»: a low wall on the rim stops every push; nobody falls into the sea.</summary>
        public bool Wall => Flag("wall");
        /// <summary>«Ветреный утёс»: gusts drive the fighters on foot sideways, by turns either way.</summary>
        public bool Wind => Flag("wind");
        /// <summary>«Туманная низина»: a shooter sees a foe no farther than FogSee m.</summary>
        public bool Fog => Flag("fog");
        /// <summary>«Огненная река»: a river of lava; wading it is slow and burns (not the dragonkin).</summary>
        public Area[] Lava = new Area[0];
        /// <summary>«Живой родник»: the living spring heals the side with more fighters standing in it.</summary>
        public Circle[] Springs = new Circle[0];
        /// <summary>«Зыбучие пески»: quicksand pits where a heavy fighter lives slower (steps, blows, everything).</summary>
        public Circle[] Quick = new Circle[0];
        public const double LavaD = 10, SpringH = 20, SandK = 1;
        public bool InLava(double x, double z) { foreach (var f in Lava) if (f.Contains(x, z)) return true; return false; }
        public bool InSpring(double x, double z) => Springs.Any(p => InCircle(x, z, p.X, p.Z, p.R));
        public bool InQuick(double x, double z) { foreach (var p in Quick) if (InCircle(x, z, p.X, p.Z, p.R)) return true; return false; }
        /// <summary>«Остров обвалов»: rings round a firm core; each falls arc by arc (CrN arcs, CrStep s apart) from its time t on.</summary>
        public (double r0, double r1, double t, double off)[] Rings = new (double, double, double, double)[0];
        /// <summary>«Прыгучие грибы»: whoever steps on a mushroom flies PadD m on towards the foe's side.</summary>
        public Circle[] Pads = new Circle[0];
        /// <summary>«Звёздный дождь»: every StarEvery s a star is aimed at the thickest crowd and strikes StarWarn s later.</summary>
        public bool Meteor => Flag("meteor");
        /// <summary>«Холмы»: terraced hills; from the upper tier a shooter reaches HillK times farther and strikes HillDmg times as hard.</summary>
        public (double x, double z, double rb, double rm, double rt, double h1, double h)[] Hills = new (double, double, double, double, double, double, double)[0];
        public const int CrN = 6;
        public const double CrStep = .25, PadD = 9, PadCd = 2.5, StarT0 = 3, StarEvery = 3, StarWarn = 1.2, StarR = 2, StarDmg = 40, StarKnock = 1.6, StarLift = 1.5, HillK = 1.5, HillDmg = 1.33;

        /// <summary>Is this spot of the crumbling land still there? Whole before the battle (Battle.FieldClock &lt; 0).</summary>
        public bool CrumbleUp(double x, double z)
        {
            double r = Math.Sqrt(x * x + z * z);
            foreach (var g in Rings)
                if (r >= g.r0 && r < g.r1)
                {
                    double a = ((Math.Atan2(z, x) - g.off) % 6.2832 + 6.2832) % 6.2832;
                    int k = Math.Min(CrN - 1, (int)Math.Floor(a / (6.2832 / CrN)));
                    double clock = Battle.FieldClock;
                    return clock < 0 || clock < g.t + k * CrStep;
                }
            return false;
        }

        /// <summary>How high the ground stands here (0 off the hills); for drawing.</summary>
        public double HillY(double x, double z)
        {
            foreach (var q in Hills)
            {
                double d = Math.Sqrt((x - q.x) * (x - q.x) + (z - q.z) * (z - q.z)); if (d >= q.rb) continue;
                return d <= q.rt ? q.h : d <= q.rm ? q.h1 + (q.h - q.h1) * (q.rm - d) / (q.rm - q.rt) : q.h1 * (q.rb - d) / (q.rb - q.rm);
            }
            return 0;
        }
        /// <summary>«Смерчи»: two whirlwinds on a slow loop (TwPos); a light fighter they touch flies off, a heavy one is shoved.</summary>
        public bool Twister => Flag("twister");
        /// <summary>«Бочки с порохом»: stacks of kegs a fighter on foot lights by walking up; they blow, and set off the next ones.</summary>
        public (double x, double z)[] Kegs = new (double, double)[0];
        /// <summary>«Волчьи ямы»: covered pits; whoever steps on one falls in and is out (a big one stumbles).</summary>
        public (double x, double z)[] Traps = new (double, double)[0];
        /// <summary>«Камни силы»: crystals; the first to reach one grows stronger for the rest of the battle.</summary>
        public (double x, double z)[] Crys = new (double, double)[0];
        public const double TwR = 2, TwL = 10, TwDmg = 40, TwHeavy = 3, TwStun = 1, TwCd = 2.5, TwX = 10, TwZ = 5, TwW1 = .38, TwW2 = .3;
        public const double KegR = 3, KegPct = .3, KegKnock = 2.4, KegLift = 1.3, KegFuse = .6, KegTouch = 1, KegChain = 3, KegChainF = .18;
        public const double PitR = .85, PitBig = 2, PitBigK = .25, PitStun = 1.5;
        public const double CrysR = .8, CrysK = 2, CrysHeal = 1, CrysHp = .5;

        /// <summary>Where whirlwind k stands t s into the battle; the second is the first turned half round.</summary>
        public static (double x, double z) TwPos(int k, double t)
        {
            double x = -TwX * Math.Cos(t * TwW1), z = TwZ * Math.Sin(t * TwW2);
            return k != 0 ? (-x, -z) : (x, z);
        }
        /// <summary>«Башни»: towers [x, z, team] that shoot the nearest foe of their side in reach; solid, cannot be hurt.</summary>
        public (double x, double z, int team)[] Towers = new (double, double, int)[0];
        /// <summary>«Метель»: a fighter with no friend beside him chills; every BlzT s alone he takes a frost.</summary>
        public bool Blizzard => Flag("blizzard");
        /// <summary>«Гроза»: every LtCd s lightning strikes the biggest fighter of one side, the sides in turn.</summary>
        public bool Storm => Flag("tstorm");
        /// <summary>«Маковое поле»: a band of poppies (circles); standing in them PpT s puts one to sleep for PpS s.</summary>
        public Circle[] Poppies = new Circle[0];
        public const double WtR = 8, WtCd = 1.1, WtDmg = 28;
        public const double BlzGap = 1.2, BlzT = 1.5;
        public const double LtCd = 2.5, LtK = .18, LtStun = .7, LtFirst = 2, LtWarn = .6;
        public const double PpT = .75, PpS = 3, PpW = 5.5;
        /// <summary>«Прилив»: the sea floods a band across the middle (|z| &lt; TdW) on the battle's clock; in the water one walks slower and strikes softer, the sea folk faster and harder.</summary>
        public bool Tide => Flag("tide");
        /// <summary>«Старый погост»: a fighter of human build who falls on the ground rises GvT s later as bones of the side that struck him down.</summary>
        public bool Grave => Flag("grave");
        /// <summary>«Спящий дракон»: a dragon sleeps on a rock in the middle; whoever comes within DrR m wakes it, and it breathes fire on the nearest.</summary>
        public bool Lair => Flag("lair");
        /// <summary>«Дрожь земли»: from QkOff s, every QkCd s, after a rumble of QkWarn s, a quake throws down everyone on foot lighter than QkMass for QkT s.</summary>
        public bool Quake => Flag("quake");
        public const double TdW = 3.6, TdDry = 5, TdUp = 1.5, TdHi = 5, TdOff = 2, TdSlow = .45, TdDmg = .6, TdSeaSpd = 1.25, TdSeaDmg = 1.3, TdP = TdDry + 2 * TdUp + TdHi;
        public const double GvT = 1.2;
        /// <summary>«Камнепад»: from RkOff s, every RkCd s, boulders roll across the island (+x): down the middle lane, then both side lanes, by turns.</summary>
        public bool Rocks => Flag("rocks");
        /// <summary>«Цепной мост»: a drawbridge (|z| &lt; DbGap) that is ground only while all the way down; whoever is on it as it rises slides back to his bank.</summary>
        public bool Draw => Flag("draw");
        /// <summary>«Хрупкий лёд»: a pond of ThS×ThS floes across the middle; the fighters on them wear them by their mass, and at ThHp a floe breaks.</summary>
        public bool Thin => Flag("thin");
        /// <summary>«Алтарь силы»: a stone altar in the middle; the side that holds it (by standing round it) has haste.</summary>
        public bool Altar => Flag("altar");
        public const double RkL = 9, RkR = 1.25, RkV = 10, RkOff = 3, RkWarn = 1.4, RkCd = 4, RkDmg = 50, RkKnock = 7, RkLift = 2.5, RkX0 = -22, RkX1 = 32;
        public const double DbGap = 2.5, DbUp0 = 6, DbDown = 9, DbUp = 5, DbMove = .8, DbWarn = 1.2, DbP = 2 * DbMove + DbDown + DbUp;
        public const double ThS = 2, ThX0 = -13, ThZ0 = -4, ThHp = 20, ThCrack = .45;
        public const int ThNX = 13, ThNZ = 4;
        public const double AltR = 4.5, AltT = 2.5;
        /// <summary>«Жаровни»: two braziers in each camp; a bowman shooting within BrR of one looses fire arrows that set the foe alight.</summary>
        public bool Braz => Flag("braz");
        /// <summary>«Пасека»: hives across the middle; blows struck near a hive anger it, and at HvT it swarms, stinging everyone round it.</summary>
        public bool Hives => Flag("hives");
        /// <summary>«Лес скал»: rows of tall spires across the middle; light missiles that pass one low break on it.</summary>
        public bool Spires => Flag("spires");
        /// <summary>«Клетки»: cages of prisoners across the middle; a side alone at a cage for CgT s frees them to fight for it.</summary>
        public bool Cages => Flag("cages");
        public const double BrR = 3.2;
        public static readonly (double dot, double dur) BrFx = (6, 3);
        public static readonly (double x, double z)[] BrP = { (-6, 8.5), (6, 8.5), (-6, -8.5), (6, -8.5) };
        public const double HvR = 3.5, HvT = 60, HvDur = 6, HvTick = .5, HvD = 8, HvCd = 3;
        public static readonly (double x, double z)[] HvP = { (-7, 0), (0, 0), (7, 0) };
        public const double SpR = .75, SpH = 4;
        public static readonly (double x, double z)[] SpP = { (-10, 0), (-5, 0), (0, 0), (5, 0), (10, 0), (-12.5, 4.2), (-7.5, 4.2), (-2.5, 4.2), (2.5, 4.2), (7.5, 4.2), (12.5, 4.2), (-12.5, -4.2), (-7.5, -4.2), (-2.5, -4.2), (2.5, -4.2), (7.5, -4.2), (12.5, -4.2) };
        public static readonly HashSet<string> SpKinds = new HashSet<string> { "arrow", "dart", "axe", "ice", "shard", "seed", "glob", "spore", "fire" };
        public const double CgR = 3, CgT = .8;
        /// <summary>«Вертушка»: a turnstile in the middle whose arms sweep round; whom an arm passes over is struck and thrown along the turn.</summary>
        public bool Turn => Flag("turn");
        /// <summary>«Омут»: a whirlpool (a lake) whose current carries those on foot round it and pulls them in.</summary>
        public bool Whirl => Flag("whirl");
        /// <summary>«Песочные часы»: within HgR of the hourglass everyone lives at HgK of the speed.</summary>
        public bool Hglass => Flag("hglass");
        /// <summary>«Порталы»: two linked portals, one in each camp; whoever steps in comes out by the other.</summary>
        public bool Portals => Flag("portals");
        /// <summary>«Хищные цветы»: flytraps that snap up the nearest fighter on foot, hold and chew him, then rest.</summary>
        public bool Flytrap => Flag("flytrap");
        /// <summary>«Пушки»: a cannon in each camp that fires while only one side's fighters stand by it.</summary>
        public bool Cannon => Flag("cannon");
        public const double VtL = 9, VtP = 8, VtDmg = 10, VtKnock = 6, VtLift = 2, VtW = .45, VtH = 1.2, VtSafe = .6;
        public const int VtN = 2;
        public static double VtAng(double t) => 2 * Math.PI * t / VtP;
        public const double WhPool = 5, WhDeep = 3.2, WhR = 11, WhT = 10, WhI = 1.5;
        public const double HgR = 6.5, HgK = .5;
        public const double PtR = 1.7, PtSafe = 6, PtOut = 2.4;
        public static readonly (double x, double z)[] PtP = { (-8, 12), (8, -12) };
        public const double FtR = 2.3, FtHold = 2.5, FtRest = 2, FtDps = 36, FtBig = 4, FtBite = 30;
        public static readonly (double x, double z)[] FtP = { (-7, 0), (0, 0), (7, 0) };
        public const double CnR = 2.6, CnCd = 3.5, CnT0 = 1, CnFly = .9, CnAoe = 2.4, CnDmg = 45, CnKnock = 2.2, CnLift = 1.2, CnMin = 2;
        public static readonly (double x, double z)[] CnP = { (-7, 12.5), (7, -12.5) };
        /// <summary>How high the stone steps round the altar and under the hourglass are at this spot (for drawing: the battle itself is flat).</summary>
        public double Stair(double x, double z)
        {
            if (!Altar && !Hglass) return 0; double r = Math.Sqrt(x * x + z * z); double On(double rim, double high) => high * Math.Max(0, Math.Min(1, (rim + .12 - r) / .24));
            return Altar ? On(2.2, .22) + On(1.6, .22) : On(1.7, .3) + On(1.32, .2);
        }
        /// <summary>The solid things of the last fields: the turnstile's hub, the hourglass, the flytraps' stems, the cannons.</summary>
        public IEnumerable<(double x, double z)> PropBlockers2()
        {
            if (Turn) { yield return (0, 0); yield return (.5, 0); yield return (-.5, 0); yield return (0, .5); yield return (0, -.5); }
            if (Hglass) { yield return (0, 0); yield return (.6, 0); yield return (-.6, 0); yield return (0, .6); yield return (0, -.6); }
            if (Flytrap) foreach (var p in FtP) yield return p;
            if (Cannon) foreach (var (x, z) in CnP) { yield return (x, z); yield return (x - .5, z); yield return (x + .5, z); }
        }
        public static readonly (double x, double z)[] CgP = { (-8, 0), (0, 0), (8, 0) };
        public static readonly string[] CgW = { "brawler", "brawler", "brawler", "brawler" };
        public static bool SpireAt(double x, double z) { foreach (var (sx, sz) in SpP) if ((x - sx) * (x - sx) + (z - sz) * (z - sz) < SpR * SpR) return true; return false; }
        /// <summary>What stands high enough to hide a fight from the camera: where, how high, how thick.</summary>
        public IEnumerable<(double x, double z, double h, double r)> Tall()
        {
            foreach (var t in Towers) yield return (t.x, t.z, 5, 1.5);
            if (Spires) foreach (var (x, z) in SpP) yield return (x, z, 4.2, .9);
        }
        /// <summary>The solid things of these fields: braziers, hives, spires, cages.</summary>
        public IEnumerable<(double x, double z)> PropBlockers()
        {
            if (Braz) foreach (var p in BrP) yield return p;
            if (Hives) foreach (var p in HvP) yield return p;
            if (Spires) foreach (var p in SpP) yield return p;
            if (Cages) foreach (var (x, z) in CgP) { yield return (x - .45, z); yield return (x + .45, z); yield return (x, z - .45); yield return (x, z + .45); }
        }
        /// <summary>The floes of the pond (the outer rows a floe shorter at each end), as tile numbers.</summary>
        public static readonly int[] ThTiles = MakeTiles();
        static int[] MakeTiles() { var l = new List<int>(); for (int iz = 0; iz < ThNZ; iz++) for (int ix = iz % 3 != 0 ? 0 : 1; ix < ThNX - (iz % 3 != 0 ? 0 : 1); ix++) l.Add(iz * ThNX + ix); return l.ToArray(); }
        /// <summary>The floe under (x, z), or -1.</summary>
        public static int ThTile(double x, double z)
        {
            int ix = (int)Math.Floor((x - ThX0) / ThS), iz = (int)Math.Floor((z - ThZ0) / ThS);
            if (ix < 0 || ix >= ThNX || iz < 0 || iz >= ThNZ || (iz % 3 == 0 && (ix == 0 || ix == ThNX - 1))) return -1; return iz * ThNX + ix;
        }
        /// <summary>How far the drawbridge is raised at battle time t: 1 up, 0 down.</summary>
        public static double DbLift(double t)
        {
            double a = t - DbUp0; if (a < 0) return 1; double m = a % DbP;
            return m < DbMove ? 1 - m / DbMove : m < DbMove + DbDown ? 0 : m < 2 * DbMove + DbDown ? (m - DbMove - DbDown) / DbMove : 1;
        }
        public const double DrR = 7, DrCone = .8, DrCd = 2.6, DrWind = .6, DrUp = 1, DrDmg = 40, DrSleep = 6, DrRock = 1.1;
        public const double QkOff = 2.5, QkWarn = 1, QkCd = 5.5, QkT = 2, QkMass = 3;
        /// <summary>How high the tide stands at battle time t: 0 dry .. 1 full.</summary>
        public static double TideLv(double t)
        {
            double p = ((t - TdOff) % TdP + TdP) % TdP;
            if (p < TdUp) return p / TdUp; p -= TdUp; if (p < TdHi) return 1; p -= TdHi; if (p < TdUp) return 1 - p / TdUp; return 0;
        }
        /// <summary>The dragon's rock: solid.</summary>
        public IEnumerable<(double x, double z)> LairBlockers()
        {
            if (!Lair) yield break;
            yield return (0, 0);
            for (int k = 0; k < 6; k++) yield return (Math.Cos(k * Math.PI / 3) * DrRock, Math.Sin(k * Math.PI / 3) * DrRock);
        }
        /// <summary>The frost of the blizzard, as from a frost witch's shard.</summary>
        public static readonly UnitDef BlizzardFrost = MakeFrost();
        static UnitDef MakeFrost() { var d = new UnitDef { Id = "blizzard" }; d.Stats["fdur"] = 4; d.Stats["freezeAt"] = 3; d.Stats["freeze"] = 2.5; d.Stats["brittle"] = 1.5; return d; }
        public IEnumerable<(double x, double z)> TowerBlockers() => Towers.SelectMany(t => new[] { (t.x - .45, t.z), (t.x + .45, t.z), (t.x, t.z - .45), (t.x, t.z + .45) });
        public bool InPoppy(double x, double z) => Poppies.Any(p => InCircle(x, z, p.X, p.Z, p.R));
        bool Flag(string k) => Raw.TryGetValue(k, out var v) && v is bool on && on;

        public const double FordSlow = .6, BushK = .5, BushSlow = .8, IceKnock = 1.8;
        public const double GeyserT = 6, GeyserT0 = 3, GeyserDmg = 40, GeyserLift = 7, GeyserKnock = 3;
        public const double WallHard = 4, WallK = 3;
        public const double WindT = 8, WindT0 = 4, WindOn = 2.5, WindA = 32;
        public const double FogSee = 5;

        /// <summary>On the sea ice, not on an island.</summary>
        public bool OnFloe(double x, double z) => Ice.Any(f => f.Contains(x, z)) && !Circles.Any(c => InCircle(x, z, c.X, c.Z, c.R));

        /// <summary>The wind at battle time t: which way (+x or -x) and how strong (0..1); it swells and dies away.</summary>
        public static (int dir, double s) WindAt(double t)
        {
            if (t < WindT0) return (1, 0);
            int k = (int)Math.Floor((t - WindT0) / WindT); double p = t - WindT0 - k * WindT;
            return (k % 2 != 0 ? -1 : 1, p < WindOn ? Math.Sin(Math.PI * p / WindOn) : 0);
        }
        public Dictionary<string, object> Raw = new Dictionary<string, object>();

        /// <summary>Fields the C# battle plays like the prototype (the rest have specials still to port).</summary>
        public static readonly HashSet<string> Ported = new HashSet<string> { "island", "bridge", "archipelago", "lanes", "isthmus", "ruins", "ford", "lake", "swamp", "thicket", "floe", "geyser", "arena", "wind", "fog", "lava", "spring", "quick", "crumble", "bounce", "meteor", "hills", "twister", "kegs", "pits", "crys", "towers", "blizzard", "tstorm", "poppy", "tide", "grave", "lair", "quake", "rocks", "draw", "thin", "altar", "braz", "hives", "spires", "cages", "turn", "whirl", "hglass", "portals", "flytrap", "cannon" };
        public bool IsPorted => Ported.Contains(Id);

        /// <summary>Parallel bridges («Три моста»): fighters choose a bridge by walking length and crowding (see Battle.NavWalk).</summary>
        public bool Lanes => Raw.TryGetValue("lanes", out var v) && v is bool on && on;

        /// <summary>
        /// The walking net of a lanes field (the prototype's navInit): land is a group of touching circles; each bridge end is a
        /// portal on one land (portal i^1 is the other end of the same bridge); D holds the shortest walk between any two portals.
        /// </summary>
        internal sealed class Net
        {
            public int[] Land;
            public (double x, double z, int b, int land)[] P;
            public double[,] D;
        }
        Net net;
        internal Net Nav => net ?? (net = BuildNet());

        Net BuildNet()
        {
            int n = Circles.Length; var up = Enumerable.Range(0, n).ToArray();
            int Top(int i) => up[i] == i ? i : (up[i] = Top(up[i]));
            for (int i = 0; i < n; i++)
                for (int j = i + 1; j < n; j++)
                    if (Math.Sqrt(Math.Pow(Circles[i].X - Circles[j].X, 2) + Math.Pow(Circles[i].Z - Circles[j].Z, 2)) < Circles[i].R + Circles[j].R) up[Top(j)] = Top(i);
            var N = new Net { Land = Enumerable.Range(0, n).Select(Top).ToArray() };
            net = N; // LandAt below reads it
            N.P = Bridges.SelectMany((b, i) => { double x = (b.X0 + b.X1) / 2; return new[] { (x, b.Z0, i, LandAt(x, b.Z0 + .3)), (x, b.Z1, i, LandAt(x, b.Z1 - .3)) }; }).ToArray();
            int k = N.P.Length; var D = N.D = new double[k, k];
            for (int i = 0; i < k; i++)
                for (int j = 0; j < k; j++)
                {
                    var p = N.P[i]; var q = N.P[j];
                    D[i, j] = i == j ? 0 : p.b == q.b ? Math.Abs(p.z - q.z) : p.land == q.land ? Math.Sqrt((p.x - q.x) * (p.x - q.x) + (p.z - q.z) * (p.z - q.z)) : 1e9;
                }
            for (int m = 0; m < k; m++) for (int i = 0; i < k; i++) for (int j = 0; j < k; j++) if (D[i, m] + D[m, j] < D[i, j]) D[i, j] = D[i, m] + D[m, j];
            return N;
        }

        /// <summary>The land group under (x, z), else the nearest one.</summary>
        internal int LandAt(double x, double z)
        {
            int best = 0; double bd = 1e9;
            for (int i = 0; i < Circles.Length; i++) { var c = Circles[i]; double d = Math.Sqrt((x - c.X) * (x - c.X) + (z - c.Z) * (z - c.Z)) - c.R; if (d < bd) { bd = d; best = i; } }
            return Nav.Land[best];
        }

        /// <summary>Bridge i gives -1-i; land gives its group.</summary>
        public int RegionAt(double x, double z)
        {
            for (int i = 0; i < Bridges.Length; i++) if (Bridges[i].Contains(x, z)) return -1 - i;
            return LandAt(x, z);
        }

        /// <summary>The big round island, the field of every battle until another is picked.</summary>
        public static readonly Field Island = new Field
        {
            Id = "island", Name = "Остров", Theme = "meadow", Circles = new[] { new Circle(0, 0, 25.5) },
            Zones = Army.IslandZones,
        };

        public bool OnGround(double x, double z)
        {
            if (Battle.ThinHoles != null && Battle.ThinHoles.Count > 0) { int i = ThTile(x, z); if (i >= 0 && Battle.ThinHoles.Contains(i)) return false; } // a broken floe of «Хрупкий лёд»
            if (InLake(x, z)) return false;
            foreach (var c in Circles) { double dx = x - c.X, dz = z - c.Z; if (dx * dx + dz * dz < c.R * c.R) return true; }
            if (Rings.Length > 0 && CrumbleUp(x, z)) return true; // the rings round the core, till they fall
            if (!(Draw && !Battle.DrawOpen && Math.Abs(z) < DbGap)) foreach (var b in Bridges) if (b.Contains(x, z)) return true; // a raised drawbridge is no ground
            foreach (var f in Fords) if (f.Contains(x, z)) return true;
            foreach (var f in Ice) if (f.Contains(x, z)) return true;
            return false;
        }

        static bool InCircle(double x, double z, double cx, double cz, double r) => (x - cx) * (x - cx) + (z - cz) * (z - cz) < r * r;
        /// <summary>In the deep middle of a lake.</summary>
        public bool InLake(double x, double z) { foreach (var l in Lakes) if (InCircle(x, z, l.x, l.z, l.deep)) return true; return false; } // loops, not Any: they are asked thousands of times a second and must leave no garbage
        /// <summary>In the shallow water of a ford, not on an island.</summary>
        public bool InFord(double x, double z)
        {
            bool wet = false; foreach (var f in Fords) if (f.Contains(x, z)) { wet = true; break; }
            if (wet) foreach (var c in Circles) if (InCircle(x, z, c.X, c.Z, c.R)) return false; return wet;
        }
        /// <summary>Wading at a lake's rim.</summary>
        public bool InShallow(double x, double z) { foreach (var l in Lakes) if (InCircle(x, z, l.x, l.z, l.r) && !InCircle(x, z, l.x, l.z, l.deep)) return true; return false; }
        public bool InMarsh(double x, double z) { foreach (var p in Marsh) if (InCircle(x, z, p.X, p.Z, p.R)) return true; return false; }
        public bool InBush(double x, double z) { foreach (var p in Bush) if (InCircle(x, z, p.X, p.Z, p.R)) return true; return false; }
        /// <summary>Slow water underfoot: a ford, a lake's rim, a pool.</summary>
        public bool Wading(double x, double z) => (Fords.Length > 0 && InFord(x, z)) || (Lakes.Length > 0 && InShallow(x, z)) || (Marsh.Length > 0 && InMarsh(x, z)) || (Lava.Length > 0 && InLava(x, z));

        /// <summary>
        /// Water at this place at battle time t, to draw by: how deep one stands in it (0: dry) and how high its face lies. It comes on gently
        /// from the shore. The rules ask Wading() and its like instead.
        /// </summary>
        public double Water(double x, double z, double t, out double top)
        {
            top = .05; double deep = 0; void In(double cx, double cz, double r, double d) { double l = Math.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)); if (l < r) deep = Math.Max(deep, d * Math.Min(1, (r - l) / 1.1)); }
            foreach (var l in Lakes) { In(l.x, l.z, l.r, .34); In(l.x, l.z, l.deep, .56); }
            foreach (var m in Marsh) In(m.X, m.Z, m.R, .3); foreach (var s in Springs) In(s.X, s.Z, s.R, .3);
            if (deep > 0) return deep;
            foreach (var a in Fords) if (a.Contains(x, z))
            {
                double off = double.MaxValue; foreach (var c in Circles) off = Math.Min(off, Math.Sqrt((x - c.X) * (x - c.X) + (z - c.Z) * (z - c.Z)) - c.R); if (off <= 0) return 0;
                top = -.12; return .54 * Math.Min(1, off / 1.1);
            }
            if (Tide && t >= 0 && Math.Abs(z) < TdW) { double lv = TideLv(t); top = -.06 + lv * .24; return lv < .3 ? 0 : .04 + .2 * Math.Min(1, (TdW - Math.Abs(z)) / 1.1) * lv; }
            return 0;
        }

        /// <summary>Within 2 m of a bridge (2.5 m along it): riders neither flank nor wheel there (the prototype's byBridge).</summary>
        public bool ByBridge(double x, double z) => Bridges.Any(b => x > b.X0 - 2 && x < b.X1 + 2 && z > b.Z0 - 2.5 && z < b.Z1 + 2.5);

        /// <summary>The solid circles of the ruins.</summary>
        public IEnumerable<(double x, double z)> RuinBlockers() =>
            Ruins.SelectMany(r => new[] { -1, 0, 1 }.Select(k => (r.x + k * Math.Cos(r.yaw), r.z - k * Math.Sin(r.yaw))));

        public static Dictionary<string, Field> FromJson(string json)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            var all = new Dictionary<string, Field>();
            foreach (Dictionary<string, object> m in (List<object>)root["maps"])
            {
                static Area R(object o) { var d = (Dictionary<string, object>)o; return new Area((double)d["x0"], (double)d["x1"], (double)d["z0"], (double)d["z1"]); }
                var f = new Field
                {
                    Id = (string)m["id"], Name = (string)m["name"], Theme = (string)m["theme"],
                    Circles = ((List<object>)m["circles"]).Cast<Dictionary<string, object>>().Select(c => new Circle((double)c["x"], (double)c["z"], (double)c["r"])).ToArray(),
                    Zones = ((List<object>)m["zones"]).Select(R).Select(a => new Zone(a.X0, a.X1, a.Z0, a.Z1)).ToArray(),
                };
                if (m.TryGetValue("bridges", out var bs)) f.Bridges = ((List<object>)bs).Select(R).ToArray();
                static Circle C(object o) { var d = (Dictionary<string, object>)o; return new Circle((double)d["x"], (double)d["z"], (double)d["r"]); }
                if (m.TryGetValue("fords", out var fs)) f.Fords = ((List<object>)fs).Select(R).ToArray();
                if (m.TryGetValue("lakes", out var ls)) f.Lakes = ((List<object>)ls).Cast<Dictionary<string, object>>().Select(l => ((double)l["x"], (double)l["z"], (double)l["r"], (double)l["deep"])).ToArray();
                if (m.TryGetValue("marsh", out var ms)) f.Marsh = ((List<object>)ms).Select(C).ToArray();
                if (m.TryGetValue("ice", out var ic)) f.Ice = ((List<object>)ic).Select(R).ToArray();
                if (m.TryGetValue("geysers", out var gs)) f.Geysers = ((List<object>)gs).Cast<Dictionary<string, object>>().Select(g => ((double)g["x"], (double)g["z"], (double)g["r"], (double)g["ph"])).ToArray();
                if (m.TryGetValue("lava", out var lv)) f.Lava = ((List<object>)lv).Select(R).ToArray();
                if (m.TryGetValue("springs", out var sp)) f.Springs = ((List<object>)sp).Select(C).ToArray();
                if (m.TryGetValue("quick", out var qk)) f.Quick = ((List<object>)qk).Select(C).ToArray();
                if (m.TryGetValue("rings", out var rg)) f.Rings = ((List<object>)rg).Cast<Dictionary<string, object>>().Select(g => ((double)g["r0"], (double)g["r1"], (double)g["t"], (double)g["off"])).ToArray();
                if (m.TryGetValue("pads", out var pd)) f.Pads = ((List<object>)pd).Select(C).ToArray();
                if (m.TryGetValue("hills", out var hl)) f.Hills = ((List<object>)hl).Cast<Dictionary<string, object>>().Select(q => ((double)q["x"], (double)q["z"], (double)q["rb"], (double)q["rm"], (double)q["rt"], (double)q["h1"], (double)q["h"])).ToArray();
                static (double, double)[] Pts(object o) => ((List<object>)o).Cast<List<object>>().Select(p => ((double)p[0], (double)p[1])).ToArray();
                if (m.TryGetValue("kegs", out var kg)) f.Kegs = Pts(kg);
                if (m.TryGetValue("traps", out var tp)) f.Traps = Pts(tp);
                if (m.TryGetValue("crys", out var cy)) f.Crys = Pts(cy);
                if (m.TryGetValue("towers", out var tw)) f.Towers = ((List<object>)tw).Cast<List<object>>().Select(p => ((double)p[0], (double)p[1], (int)(double)p[2])).ToArray();
                if (m.TryGetValue("poppies", out var pp)) f.Poppies = ((List<object>)pp).Cast<List<object>>().Select(p => new Circle((double)p[0], (double)p[1], (double)p[2])).ToArray();
                if (m.TryGetValue("bush", out var us)) f.Bush = ((List<object>)us).Select(C).ToArray();
                if (m.TryGetValue("ruins", out var rs)) f.Ruins = ((List<object>)rs).Cast<List<object>>().Select(r => ((double)r[0], (double)r[1], (double)r[2])).ToArray();
                foreach (var kv in m) if (!new[] { "id", "name", "theme", "circles", "zones", "bridges", "ruins", "fords", "lakes", "marsh", "bush", "ice", "geysers" }.Contains(kv.Key)) f.Raw[kv.Key] = kv.Value;
                all[f.Id] = f;
            }
            return all;
        }
    }
}
