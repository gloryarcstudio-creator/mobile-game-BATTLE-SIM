using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>One race: its names in Russian, colour and icon.</summary>
    public sealed class RaceDef
    {
        public string Id, Name, Chip, Many, Color, Icon;
    }

    /// <summary>
    /// One fighter type (an entry of DEFS in the prototype). The stats every fighter has are fields;
    /// a fighter's special skills keep the prototype's own keys in Stats (numbers), Flags (true/false) and Texts.
    /// </summary>
    public sealed class UnitDef
    {
        public string Id, Name, Emoji, Kind, Race, Desc;
        public int Cost;
        public double Hp, Damage, Range, Cooldown, Speed, Radius, Mass;
        public bool Female;
        public readonly Dictionary<string, double> Stats = new Dictionary<string, double>();
        public readonly HashSet<string> Flags = new HashSet<string>();
        public readonly Dictionary<string, string> Texts = new Dictionary<string, string>();
        /// <summary>Damage multipliers against given fighter types (the prototype's `vs`).</summary>
        public readonly Dictionary<string, double> Versus = new Dictionary<string, double>();

        public double Stat(string key, double fallback = 0) => Stats.TryGetValue(key, out var v) ? v : fallback;
        public bool Has(string flag) => Flags.Contains(flag);

        public UnitDef() { }

        /// <summary>A copy to change for one fighter (the prototype's Object.assign({}, u.def)).</summary>
        public UnitDef Clone()
        {
            var c = new UnitDef
            {
                Id = Id, Name = Name, Emoji = Emoji, Kind = Kind, Race = Race, Desc = Desc, Cost = Cost, Hp = Hp, Damage = Damage, Range = Range,
                Cooldown = Cooldown, Speed = Speed, Radius = Radius, Mass = Mass, Female = Female,
            };
            foreach (var kv in Stats) c.Stats[kv.Key] = kv.Value;
            foreach (var f in Flags) c.Flags.Add(f);
            foreach (var kv in Texts) c.Texts[kv.Key] = kv.Value;
            foreach (var kv in Versus) c.Versus[kv.Key] = kv.Value;
            return c;
        }
    }

    /// <summary>All fighters and races, read from game-data.json (exported from the prototype by tools/unity/export-data.js).</summary>
    public sealed class GameData
    {
        public string Source { get; private set; }
        /// <summary>Fighters the player can pick, in the prototype's order. Summons (hound, ant, ...) are not in it.</summary>
        public IReadOnlyList<string> Order { get; private set; }
        public IReadOnlyList<RaceDef> Races { get; private set; }
        public IReadOnlyDictionary<string, UnitDef> Units { get; private set; }

        public UnitDef Unit(string id) =>
            Units.TryGetValue(id, out var u) ? u : throw new KeyNotFoundException($"no fighter '{id}'");

        public RaceDef Race(string id) =>
            Races.FirstOrDefault(r => r.Id == id) ?? throw new KeyNotFoundException($"no race '{id}'");

        /// <summary>The pickable fighters of one race, in order.</summary>
        public IEnumerable<UnitDef> FightersOf(string raceId) => Order.Select(Unit).Where(u => u.Race == raceId);

        static readonly HashSet<string> Common = new HashSet<string>
            { "id", "name", "emoji", "cost", "hp", "dmg", "range", "cd", "speed", "r", "mass", "kind", "race", "desc", "fem", "vs" };

        public static GameData FromJson(string json)
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(json);
            var races = ((List<object>)root["races"]).Cast<Dictionary<string, object>>().Select(r => new RaceDef
            {
                Id = (string)r["id"], Name = (string)r["name"], Chip = (string)r["chip"],
                Many = (string)r["many"], Color = (string)r["col"], Icon = (string)r["icon"],
            }).ToList();

            var units = new Dictionary<string, UnitDef>();
            foreach (Dictionary<string, object> d in (List<object>)root["units"])
            {
                var u = new UnitDef
                {
                    Id = (string)d["id"], Name = (string)d["name"], Emoji = (string)d["emoji"],
                    Kind = (string)d["kind"], Race = (string)d["race"], Desc = (string)d["desc"],
                    Cost = (int)Num(d, "cost"), Hp = Num(d, "hp"), Damage = Num(d, "dmg"), Range = Num(d, "range"),
                    Cooldown = Num(d, "cd"), Speed = Num(d, "speed"), Radius = Num(d, "r"), Mass = Num(d, "mass"),
                    Female = d.TryGetValue("fem", out var f) && f is bool fb && fb,
                };
                if (d.TryGetValue("vs", out var vs) && vs is Dictionary<string, object> vsd)
                    foreach (var kv in vsd) u.Versus[kv.Key] = (double)kv.Value;
                foreach (var kv in d)
                {
                    if (Common.Contains(kv.Key)) continue;
                    switch (kv.Value)
                    {
                        case double n: u.Stats[kv.Key] = n; break;
                        case bool b: if (b) u.Flags.Add(kv.Key); break;
                        case string t: u.Texts[kv.Key] = t; break;
                        default: throw new FormatException($"{u.Id}.{kv.Key}: unsupported value");
                    }
                }
                units.Add(u.Id, u);
            }

            var order = ((List<object>)root["order"]).Cast<string>().ToList();
            foreach (var id in order)
                if (!units.ContainsKey(id)) throw new FormatException($"order names unknown fighter '{id}'");

            return new GameData { Source = (string)root["source"], Order = order, Races = races, Units = units };
        }

        static double Num(Dictionary<string, object> d, string key) => d.TryGetValue(key, out var v) && v is double n ? n : 0;
    }
}
