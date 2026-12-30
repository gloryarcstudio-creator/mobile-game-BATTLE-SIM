using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>The little scene at the top of the menu: a few of the player's fighters face a few of those who wait on the next level.</summary>
    public static class Diorama
    {
        /// <summary>No more than so many on a side, and how far from the middle they stand, metres.</summary>
        public const int Most = 10; public const double Near = 1.25, Far = 4.9; const double Wide = 6.4;
        /// <summary>The side the menu looks in from is kept clear of trees.</summary>
        public static bool Open(double x, double z) => x > -1 && Math.Abs(z) < 11;

        /// <summary>Blue at +z out of the cards one may play, red at -z out of the level's own army.</summary>
        public static List<Placement> Of(GameData data, IReadOnlyList<string> cards, IEnumerable<Placement> foes)
        {
            var all = new List<Placement>(); var mine = new List<(UnitDef d, int n)>(); void Take(UnitDef d, int n) { if (d != null && mine.All(m => m.d != d)) mine.Add((d, n)); }
            var pool = cards.Select(data.Unit).Where(d => !d.Has("pet") && !d.Stats.ContainsKey("segN")).ToList(); bool Shoots(UnitDef d) => d.Range >= 4;
            Take(pool.LastOrDefault(d => !Shoots(d) && d.Radius < .5 && d.Kind == "melee"), 4); Take(pool.LastOrDefault(d => Shoots(d) && d.Radius < .5), 3); // the newest of each kind he has won
            Take(pool.LastOrDefault(d => d.Radius >= .6 && d.Radius < 1.1), 1); Take(pool.LastOrDefault(d => d.Radius < .6), 2);
            Side(all, 0, mine);
            var red = foes.Where(f => f.Team == 1).GroupBy(f => f.Type).Select(g => (d: data.Unit(g.Key), n: g.Count())).Where(g => g.d.Radius < 1.3 && !g.d.Stats.ContainsKey("segN")).OrderByDescending(g => g.n).Take(4).ToList(); double sum = Math.Max(1, red.Sum(g => g.n));
            Side(all, 1, red.Select(g => (g.d, Math.Max(1, Math.Min(5, (int)Math.Round(g.n / sum * Most))))).ToList()); return all;
        }

        /// <summary>In rows, those who strike in front of those who shoot.</summary>
        static void Side(List<Placement> all, int team, List<(UnitDef d, int n)> who)
        {
            double z = Near; int left = Most;
            foreach (var (d, n) in who.OrderBy(w => w.d.Range).ThenBy(w => w.d.Radius))
            {
                double step = d.Radius * 2 + .5, r = Math.Max(d.Radius, .3); for (int k = Math.Min(n, left); k > 0;)
                {
                    if (z + r * 2 > Far + .1) return; int row = Math.Max(1, Math.Min(k, (int)(Wide / step))); for (int i = 0; i < row; i++) all.Add(new Placement(d.Id, team, (i - (row - 1) / 2.0) * step, (team == 0 ? 1 : -1) * (z + r))); k -= row; left -= row; z += r * 2 + .55;
                }
            }
        }
    }
}
