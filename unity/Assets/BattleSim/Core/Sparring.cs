using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>The small battle shown beside the fighters' book: a few of those one reads about against a few of those they beat.</summary>
    public static class Sparring
    {
        /// <summary>How far from the middle the first of them stand, metres.</summary>
        public const double Near = 2.1;
        /// <summary>After so many seconds the next one comes, even if this one is not over.</summary>
        public const double Longest = 24;

        static readonly HashSet<string> helpers = new HashSet<string> { "aura", "heal", "hush" };
        /// <summary>They ride off, or swallow and whirl whoever comes near: a small battle against them shows little.</summary>
        static readonly HashSet<string> shy = new HashSet<string> { "steppe", "devourer", "whirl" };
        static bool Fair(UnitDef d) => Battle.IsSupported(d) && !d.Has("pet") && !d.Stats.ContainsKey("segN") && d.Radius < 1.1;

        /// <summary>Whom he meets the round-th time: one after another of those he beats, then from the beginning again.</summary>
        public static UnitDef Foe(GameData data, Codex.Entry e, UnitDef d, int round)
        {
            var all = (e?.Beats ?? new string[0]).Select(data.Unit).Where(f => f != null && f != d && Fair(f) && !helpers.Contains(f.Kind) && !shy.Contains(f.Id)).Take(6).ToList(); return all.Count > 0 ? all[round % all.Count] : data.Unit("brawler");
        }

        /// <summary>Everyone who stands there: his own at +z, the others at -z, both sides worth about the same.</summary>
        public static List<Placement> Of(GameData data, Codex.Entry e, UnitDef d, int round)
        {
            var foe = Foe(data, e, d, round); int n = Math.Max(1, Math.Min(d.Radius > .7 ? 1 : 3, (int)Math.Round(130.0 / Math.Max(1, d.Cost)))); var all = new List<Placement>(); double worth = n * d.Cost;
            if (helpers.Contains(d.Kind)) // who helps needs somebody to help
            {
                n = 1; var mate = data.FightersOf(d.Race).Where(m => m != d && m.Kind == "melee" && Fair(m)).OrderBy(m => m.Cost).FirstOrDefault() ?? data.Unit("brawler"); int k = Math.Max(2, Math.Min(4, (int)Math.Round(120.0 / Math.Max(1, mate.Cost)))); Row(all, mate, 0, k, Near); worth = d.Cost + k * mate.Cost; Row(all, d, 0, 1, Near + mate.Radius * 2 + .9);
            }
            else Row(all, d, 0, n, d.Range >= 4 ? Near + 1.6 : Near);
            Row(all, foe, 1, Math.Max(1, Math.Min(5, (int)Math.Floor(.25 + worth * .7 / Math.Max(1, foe.Cost)))), foe.Range >= 4 ? Near + 1.6 : Near); return all;
        }

        static void Row(List<Placement> all, UnitDef d, int team, int n, double z)
        {
            double step = d.Radius * 2 + .45; for (int i = 0; i < n; i++) all.Add(new Placement(d.Id, team, (i - (n - 1) / 2.0) * step + (team == 0 ? .1 : -.1), (team == 0 ? 1 : -1) * (z + d.Radius)));
        }
    }
}
