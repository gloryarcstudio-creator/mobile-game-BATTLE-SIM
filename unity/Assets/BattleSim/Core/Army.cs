using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>Why a fighter cannot stand at a spot (the prototype's canPlace answers).</summary>
    public enum PlaceCheck { Ok, Zone, Busy, Gold }

    /// <summary>A rectangle of the field where one side sets up its army.</summary>
    public readonly struct Zone
    {
        public readonly double X0, X1, Z0, Z1;
        public Zone(double x0, double x1, double z0, double z1) { X0 = x0; X1 = x1; Z0 = z0; Z1 = z1; }
        public bool Contains(double x, double z) => x >= X0 && x <= X1 && z >= Z0 && z <= Z1;
    }

    /// <summary>A campaign level: the budget, the star thresholds, the fighters the player may use and the enemy army.</summary>
    public sealed class Level
    {
        public string Name, Hint;
        /// <summary>The field it is fought on (a maps.json id), its look, and its colour on the level list (#rrggbb).</summary>
        public string Map = "island", Theme = "meadow", Color = "#5fa83a";
        /// <summary>Fighters not allowed here, and the line that says so.</summary>
        public string[] Ban = new string[0];
        public string BanNote;
        /// <summary>A master's trial (after the finale): the field challenges are these.</summary>
        public bool Bonus;
        public int Budget;
        /// <summary>★★ for spending at most Stars[0] gold, ★★★ for at most Stars[1].</summary>
        public int[] Stars;
        public string[] Unlock;
        public List<Placement> Enemy;
        /// <summary>The player's fighters already standing when it opens (the rush's veterans); they count against the gold.</summary>
        public List<Placement> Mine = new List<Placement>();
        /// <summary>Both sides are the player's to set up; no stars.</summary>
        public bool IsSandbox;

        /// <summary>Stars for a battle: 0 if lost, else 1 to 3 by the gold spent.</summary>
        public int StarsFor(bool won, int spent) => !won || IsSandbox ? 0 : spent <= Stars[1] ? 3 : spent <= Stars[0] ? 2 : 1;

        /// <summary>The prototype's formation helper F(type, cx, cz, n, cols, sp): rows extend away from the centre line.</summary>
        public static IEnumerable<Placement> F(GameData data, string type, int team, double cx, double cz, int n, int cols, double sp = 0)
        {
            if (sp == 0) sp = data.Unit(type).Radius * 2 + .35;
            int rows = (n + cols - 1) / cols, wide = Math.Min(cols, n);
            for (int i = 0; i < n; i++)
            {
                int c = i % cols, r = i / cols;
                yield return new Placement(type, team, cx + (c - (wide - 1) / 2.0) * sp, cz - (r - (rows - 1) / 2.0) * sp);
            }
        }

        /// <summary>
        /// The sandbox: both armies are set up by the player, with every fighter of the people ported so far and no budget.
        /// </summary>
        public static Level Sandbox(GameData data) => new Level
        {
            Name = "Песочница",
            Hint = "Расставь обе армии сам.",
            Budget = int.MaxValue, Stars = new[] { 0, 0 }, IsSandbox = true,
            Unlock = data.Order.Select(data.Unit).Where(Battle.IsSupported).Select(u => u.Id).ToArray(),
            Enemy = new List<Placement>(),
        };

        /// <summary>The campaign of the prototype (levels.json: LEVELS, the sandbox last); the enemy is the red side.</summary>
        public static List<Level> FromJson(string json, GameData data)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            var list = new List<Level>();
            static string[] Strs(object o) => ((List<object>)o).Cast<string>().ToArray();
            foreach (Dictionary<string, object> m in (List<object>)root["levels"])
            {
                bool sandbox = m.ContainsKey("sandbox");
                if (sandbox) { var sb = Sandbox(data); sb.Name = (string)m["name"]; sb.Hint = (string)m["hint"]; sb.Color = (string)m["color"]; list.Add(sb); continue; }
                var st = (List<object>)m["stars"];
                list.Add(new Level
                {
                    Name = (string)m["name"], Hint = (string)m["hint"], Map = (string)m["map"], Theme = (string)m["theme"], Color = (string)m["color"],
                    Budget = (int)(double)m["budget"], Stars = new[] { (int)(double)st[0], (int)(double)st[1] },
                    Unlock = m.TryGetValue("unlock", out var u) ? Strs(u) : new string[0],
                    Ban = m.TryGetValue("ban", out var bn) ? Strs(bn) : new string[0], BanNote = m.TryGetValue("banNote", out var bnn) ? (string)bnn : null,
                    Bonus = m.ContainsKey("bonus"),
                    Enemy = ((List<object>)m["enemy"]).Cast<List<object>>().Select(e => new Placement((string)e[0], 1, (double)e[1], (double)e[2], (double)e[3] != 0)).ToList(),
                });
            }
            return list;
        }

        /// <summary>The fighters the player may use on level idx: what the campaign has unlocked up to it (in card order), less its bans.</summary>
        public static string[] Cards(IReadOnlyList<Level> levels, int idx, GameData data)
        {
            var L = levels[idx]; if (L.IsSandbox) return L.Unlock;
            var set = new HashSet<string>(); for (int i = 0; i <= idx; i++) foreach (var k in levels[i].Unlock) set.Add(k);
            return data.Order.Where(k => set.Contains(k) && !L.Ban.Contains(k)).ToArray();
        }

        /// <summary>The first level of the prototype, «Зелёная опушка» (LEVELS[0]).</summary>
        public static Level First(GameData data) => new Level
        {
            Name = "Зелёная опушка",
            Hint = "Разминка. Рубаки дешёвые и быстро добегают до лучников.",
            Budget = 340, Stars = new[] { 340, 300 }, Unlock = new[] { "brawler", "shield", "archer" },
            Enemy = F(data, "brawler", 1, 0, -6, 12, 12).Concat(F(data, "archer", 1, 0, -9.5, 2, 2, 3)).ToList(),
        };
    }

    /// <summary>
    /// The army being set up before a battle: placing by tap or by painting a line, erasing, the gold spent.
    /// Ported from the prototype's inZone, canPlace, spent and paintAt.
    /// </summary>
    public sealed class Army
    {
        /// <summary>Set-up zones of «Остров»: blue (team 0) on the near half, red on the far one.</summary>
        public static readonly Zone[] IslandZones = { new Zone(-12, 12, 3, 15), new Zone(-12, 12, -15, -3) };

        readonly GameData data;
        public readonly int Budget;
        public readonly List<Placement> Units = new List<Placement>();
        readonly Zone[] zones;

        public Army(GameData data, int budget, Zone[] zones = null)
        {
            this.data = data; Budget = budget; this.zones = zones ?? Battle.Map.Zones;
        }

        /// <summary>Gold spent by the player's side (team 0); the enemy is free.</summary>
        public int Spent => Units.Where(u => u.Team == 0).Sum(u => data.Unit(u.Type).Cost);

        public bool InZone(int team, double x, double z) => zones[team].Contains(x, z) && Battle.OnGround(x, z);

        public PlaceCheck Check(int team, string type, double x, double z)
        {
            if (!InZone(team, x, z)) return PlaceCheck.Zone;
            double r = data.Unit(type).Radius;
            foreach (var u in Units)
                if (Battle.Hypot(u.X - x, u.Z - z) < (data.Unit(u.Type).Radius + r) * .95) return PlaceCheck.Busy;
            foreach (var (bx, bz) in Battle.Map.RuinBlockers())
                if (Battle.Hypot(bx - x, bz - z) < r + .7) return PlaceCheck.Busy; // not on top of the ruins
            if (team == 0 && Spent + data.Unit(type).Cost > Budget) return PlaceCheck.Gold;
            return PlaceCheck.Ok;
        }

        public PlaceCheck Place(int team, string type, double x, double z)
        {
            var why = Check(team, type, x, z);
            if (why == PlaceCheck.Ok) Units.Add(new Placement(type, team, x, z));
            return why;
        }

        /// <summary>Removes the side's fighters within reach of the spot; returns how many.</summary>
        public int EraseAt(int team, double x, double z) =>
            Units.RemoveAll(u => u.Team == team && Battle.Hypot(u.X - x, u.Z - z) < data.Unit(u.Type).Radius + .6);

        /// <summary>How far a painted line moves before the next fighter is put down.</summary>
        public double PaintGap(string type) => data.Unit(type).Radius * 2 + .25;
    }
}
