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
        public Dictionary<string, object> Raw = new Dictionary<string, object>();

        /// <summary>Fields the C# battle plays like the prototype (the rest have specials still to port).</summary>
        public static readonly HashSet<string> Ported = new HashSet<string> { "island", "bridge", "archipelago", "isthmus", "ruins" };
        public bool IsPorted => Ported.Contains(Id);

        /// <summary>The big round island, the field of every battle until another is picked.</summary>
        public static readonly Field Island = new Field
        {
            Id = "island", Name = "Остров", Theme = "meadow", Circles = new[] { new Circle(0, 0, 25.5) },
            Zones = Army.IslandZones,
        };

        public bool OnGround(double x, double z)
        {
            foreach (var c in Circles) { double dx = x - c.X, dz = z - c.Z; if (dx * dx + dz * dz < c.R * c.R) return true; }
            foreach (var b in Bridges) if (b.Contains(x, z)) return true;
            return false;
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
                if (m.TryGetValue("ruins", out var rs)) f.Ruins = ((List<object>)rs).Cast<List<object>>().Select(r => ((double)r[0], (double)r[1], (double)r[2])).ToArray();
                foreach (var kv in m) if (!new[] { "id", "name", "theme", "circles", "zones", "bridges", "ruins" }.Contains(kv.Key)) f.Raw[kv.Key] = kv.Value;
                all[f.Id] = f;
            }
            return all;
        }
    }
}
