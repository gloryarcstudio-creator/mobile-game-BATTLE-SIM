using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>
    /// The fighters' book (the prototype's codex, buildCodex): each fighter's stat line, tip, and whom it beats and fears.
    /// Exported from the prototype's own page by tools/unity/export-codex.js into codex.json.
    /// </summary>
    public sealed class Codex
    {
        public sealed class Entry { public string Stat, Tip; public string[] Beats, Fears; }

        readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

        public Codex(string json)
        {
            var r = (Dictionary<string, object>)MiniJson.Parse(json);
            foreach (var kv in (Dictionary<string, object>)r["fighters"])
            {
                var m = (Dictionary<string, object>)kv.Value;
                entries[kv.Key] = new Entry
                {
                    Stat = (string)m["stat"], Tip = (string)m["tip"],
                    Beats = ((List<object>)m["beats"]).Cast<string>().ToArray(), Fears = ((List<object>)m["fears"]).Cast<string>().ToArray(),
                };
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
