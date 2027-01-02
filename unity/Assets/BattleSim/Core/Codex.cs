using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace BattleSim.Core
{
    /// <summary>
    /// The fighters' book (the prototype's codex, buildCodex): each fighter's stat line, tip, and whom it beats and fears.
    /// Exported from the prototype's own page by tools/unity/export-codex.js into codex.json.
    /// </summary>
    public sealed class Codex
    {
        public sealed class Entry
        {
            public string Stat, Tip; public string[] Beats, Fears;
            /// <summary>The stat line in two: health, blow and reach for one short line (its ❤ and ⚔ are drawn as icons), and what else he can do, in words.</summary>
            public string Numbers, Skill;
        }

        static readonly Regex harm = new Regex(@"^(\d+(?:,\d+)?(?:/с)?)(?=$|,| (?!стрел|желан))");
        static readonly Regex point = new Regex(@"(?<=\d)\.(?=\d)");
        /// <summary>The prototype marks every part of the line with an emoji; the game's typefaces have none, so words stand in for those that carry a meaning.</summary>
        static void Part(Entry e)
        {
            var parts = e.Stat.Split(new[] { " · " }, System.StringSplitOptions.None); var nums = new List<string>(); var skill = new List<string>(); bool blow = parts.Any(p => p.StartsWith("⚔"));
            foreach (var part in parts.Select(x => point.Replace(x, ",")))
            {
                string p = part.Trim(), bare = Bare((p.StartsWith("💰") ? p.Substring(2) : p).Replace("❤", "здоровье").Replace("⚔", "урон").Replace("💰", "золота")); if (p.StartsWith("❤") || p == "ближний бой") { nums.Add(p); continue; } if (p.StartsWith("📏")) { nums.Add("дальность " + bare); continue; }
                if (p.StartsWith("⚔")) { int c = p.IndexOf(", ", System.StringComparison.Ordinal); nums.Add(c < 0 ? p : p.Substring(0, c)); if (c > 0) skill.Add(p.Substring(c + 2).Replace("🐕 ×3 по ❤ 55", "с ним 3 пса, здоровье каждого 55")); continue; }
                if (bare.StartsWith("комета") && e.Stat.Contains("навылет")) continue; // the prototype's book takes the ballista's bolt for a comet
                var m = harm.Match(bare); if (m.Success && !p.StartsWith("💚")) { if (!blow) { nums.Add("⚔ " + m.Value); blow = true; } skill.Add("урон " + bare); } else skill.Add(p.StartsWith("💚") ? "лечит " + bare : bare);
            }
            e.Numbers = string.Join(" · ", nums); e.Skill = string.Join(". ", skill.Select(x => { x = x.TrimEnd('.'); return char.ToUpper(x[0]) + x.Substring(1); })) + (skill.Count > 0 ? "." : "");
        }
        static string Bare(string s)
        {
            var b = new StringBuilder(); foreach (char c in s) if (!char.IsSurrogate(c) && (c < 0x2190 || c == '−' || c == '≈' || c == '≤' || c == '≥') && c != 0x200d && !(c == ' ' && (b.Length == 0 || b[b.Length - 1] == ' '))) b.Append(c); return b.ToString().Trim();
        }

        readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

        public Codex(string json)
        {
            var r = (Dictionary<string, object>)MiniJson.Parse(json);
            foreach (var kv in (Dictionary<string, object>)r["fighters"])
            {
                var m = (Dictionary<string, object>)kv.Value;
                var e = entries[kv.Key] = new Entry
                {
                    Stat = (string)m["stat"], Tip = (string)m["tip"],
                    Beats = ((List<object>)m["beats"]).Cast<string>().ToArray(), Fears = ((List<object>)m["fears"]).Cast<string>().ToArray(),
                };
                Part(e);
            }
        }

        public Entry Of(string type) => entries.TryGetValue(type, out var e) ? e : null;
        public int Count => entries.Count;

        /// <summary>The level whose cards first bring this fighter (-1 if the campaign never does).</summary>
        public static int FirstLevel(IReadOnlyList<Level> levels, string type)
        {
            for (int i = 0; i < levels.Count; i++) if (!levels[i].IsSandbox && levels[i].Unlock.Contains(type)) return i;
            return -1;
        }
    }

    /// <summary>The battle's summary per fighter type for one side (the prototype's summaryHTML): how many went in, harm done, healing, foes beaten, losses.</summary>
    public static class BattleSummary
    {
        public sealed class Row { public string Type; public int N, Lost, Kills; public double Dealt, Healed; }

        public static List<Row> Rows(Battle b, int team)
        {
            var m = new Dictionary<string, Row>();
            foreach (var u in b.Roster)
            {
                if (u.Team != team || u.Def.Has("decoy")) continue;
                if (!m.TryGetValue(u.Def.Id, out var e)) m[u.Def.Id] = e = new Row { Type = u.Def.Id };
                e.N++; if (u.Dead) e.Lost++; e.Dealt += u.Dealt; e.Kills += u.Kills; e.Healed += u.Healed;
            }
            var order = b.Data.Order.Concat(new[] { "hound", "bones" }).ToList();
            return order.Where(m.ContainsKey).Select(k => m[k]).OrderByDescending(e => e.Dealt + e.Healed).ToList(); // a stable sort, as in the prototype
        }
    }
}
