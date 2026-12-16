using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>
    /// The player's way through the campaign: the best stars won on each level (the prototype's progress.stars). A level opens once the
    /// one before it is won; the sandbox is always open.
    /// </summary>
    public sealed class Campaign
    {
        public readonly IReadOnlyList<Level> Levels;
        readonly Dictionary<int, int> stars = new Dictionary<int, int>();
        /// <summary>Every level open (the prototype's progress.all).</summary>
        public bool All;

        public Campaign(IReadOnlyList<Level> levels) { Levels = levels; }

        public int Stars(int i) => stars.TryGetValue(i, out var s) ? s : 0;
        public bool Open(int i) => Levels[i].IsSandbox || All || i == 0 || Stars(i - 1) >= 1;
        /// <summary>Notes a battle's stars; keeps the best. True when this is a new best.</summary>
        public bool Record(int i, int s) { if (s <= Stars(i)) return false; stars[i] = Math.Min(3, s); return true; }
        public int Total => stars.Values.Sum();

        /// <summary>The stars as a short string to keep ("3:2,5:3"), and back.</summary>
        public string Save() => string.Join(",", stars.OrderBy(kv => kv.Key).Select(kv => kv.Key + ":" + kv.Value));
        public void Load(string s)
        {
            stars.Clear();
            if (string.IsNullOrEmpty(s)) return;
            foreach (var part in s.Split(','))
            {
                var kv = part.Split(':');
                if (kv.Length == 2 && int.TryParse(kv[0], out var i) && int.TryParse(kv[1], out var v) && i >= 0 && i < Levels.Count && v > 0) stars[i] = Math.Min(3, v);
            }
        }
    }
}
