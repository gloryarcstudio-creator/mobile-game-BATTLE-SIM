using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>The little scene at the top of the menu: a few of the player's fighters face a few of those who wait on the next level.</summary>
    public static class Diorama
    {
        /// <summary>No more than so many on a side, and how far from the middle they stand, metres.</summary>
        public const int Most = 10; public const double Near = 1.25, Far = 4.9;
        /// <summary>The side the menu looks in from is kept clear of trees.</summary>
        public static bool Open(double x, double z) => x < 1 && Math.Abs(z) < 11;

        /// <summary>Blue at +z out of the cards one may play, red at -z out of the level's own army. turn: 0 shows the newest cards; else one of the races of which three kinds or more are won, each turn another.</summary>
        public static List<Placement> Of(GameData data, IReadOnlyList<string> cards, IEnumerable<Placement> foes, int turn = 0)
        {
            var all = new List<Placement>(); var mine = new List<(UnitDef d, int n)>(); void Take(UnitDef d, int n) { if (d != null && mine.All(m => m.d != d)) mine.Add((d, n)); }
            var pool = cards.Select(data.Unit).Where(d => !d.Has("pet") && !d.Stats.ContainsKey("segN")).ToList(); if (turn > 0) { var folk = pool.GroupBy(d => d.Race).Where(g => g.Count() >= 3).ToList(); if (folk.Count > 1) pool = folk[turn % folk.Count].ToList(); } bool Shoots(UnitDef d) => d.Range >= 4;
            Take(pool.LastOrDefault(d => !Shoots(d) && d.Radius < .5 && d.Kind == "melee"), 4); Take(pool.LastOrDefault(d => Shoots(d) && d.Radius < .5), 3); // the newest of each kind he has won
            Take(pool.LastOrDefault(d => d.Radius >= .6 && d.Radius < 1.1), 1); Take(pool.LastOrDefault(d => d.Radius < .6), 2); if (mine.Count < 3) foreach (var d in pool.Where(d => d.Radius < 1.3).Reverse().Take(3)) Take(d, 2);
            Side(all, 0, mine);
            var red = foes.Where(f => f.Team == 1).GroupBy(f => f.Type).Select(g => (d: data.Unit(g.Key), n: g.Count())).Where(g => g.d.Radius < 1.3 && !g.d.Stats.ContainsKey("segN")).OrderByDescending(g => g.n).Take(4).ToList(); double sum = Math.Max(1, red.Sum(g => g.n));
            Side(all, 1, red.Select(g => (g.d, Math.Max(1, Math.Min(5, (int)Math.Round(g.n / sum * Most))))).ToList()); return all;
        }

        static readonly double[] lanes = { .2, 1.9, -1.5, 1, -.7, 2.7, -2.3, 3.4 };
        /// <summary>The menu looks along their front, so they do not stand in rows, where one would hide the next: each has a place of his own from left to right and the next one stands nearer or farther. Those who strike are in front of those who shoot, kinds take turns.</summary>
        static void Side(List<Placement> all, int team, List<(UnitDef d, int n)> who)
        {
            var line = new List<UnitDef>(); foreach (bool shoots in new[] { false, true }) { var some = who.Where(w => w.d.Range >= 4 == shoots).OrderByDescending(w => w.d.Radius).ToList(); for (int turn = 0; turn < Most; turn++) foreach (var (d, n) in some) if (turn < n && line.Count < Most) line.Add(d); }
            if (line.Count > 2) { int big = 1; for (int i = 2; i < line.Count; i++) if (line[i].Range >= 4 == line[line.Count - 1].Range >= 4 && line[i].Radius >= line[big].Radius) big = i; var b = line[big]; line.RemoveAt(big); line.Add(b); } // the bulky ones at both ends: they need the room
            double Room(UnitDef d) => Math.Max(d.Radius, .3); double Step() => line.Count < 2 ? 0 : Math.Min(1.15, (Far - Room(line[line.Count - 1]) - Near - Room(line[0])) / (line.Count - 1));
            while (line.Count > 2 && Step() < .33) line.RemoveAt(line.LastIndexOf(line.GroupBy(d => d).OrderByDescending(g => g.Count()).First().Key)); // too many for the room: one of the most numerous kind goes
            double step = Step(), first = Near + Room(line[0]), side = team == 0 ? 1 : -1; var here = new List<(double x, double z, double r)>();
            for (int i = 0; i < line.Count; i++)
            {
                double r = Room(line[i]), z = Math.Max(Near + r, Math.Min(Far - r, first + step * i)); for (int k = 0; k < lanes.Length; k++)
                {
                    double x = lanes[(i + k) % lanes.Length]; if (here.Any(o => Math.Sqrt((o.x - x) * (o.x - x) + (o.z - z) * (o.z - z)) < o.r + r + .15)) continue;
                    here.Add((x, z, r)); all.Add(new Placement(line[i].Id, team, x, side * z)); break;
                }
            }
        }
    }
}
