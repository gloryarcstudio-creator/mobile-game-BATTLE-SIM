using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>
    /// The C# battle must end like the prototype's: parity-scenarios.json holds battles and how they went in the prototype
    /// (blue's share of wins and mean time over 200 runs, from tools/unity/prototype-parity.js). The dice differ between
    /// the two, so this compares outcomes over many runs, not one battle blow by blow.
    /// </summary>
    public class BattleParityTests
    {
        const int Runs = 200;
        const double WinTolerance = .15, TimeTolerance = .15;

        static GameData data;
        static List<Dictionary<string, object>> scenarios;
        static Dictionary<string, Field> fields;

        [OneTimeSetUp]
        public void Load()
        {
            data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
            var root = (Dictionary<string, object>)MiniJson.Parse(TestFiles.Read("Tests/EditMode/parity-scenarios.json"));
            scenarios = ((List<object>)root["scenarios"]).Cast<Dictionary<string, object>>().ToList();
            fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json"));
        }

        static List<Placement> Setup(Dictionary<string, object> sc)
        {
            var list = new List<Placement>();
            foreach (List<object> g in (List<object>)sc["groups"])
            {
                string type = (string)g[0];
                int team = (int)(double)g[1], n = (int)(double)g[2];
                double z0 = (double)g[3];
                bool hold = g.Count > 4 && (double)g[4] != 0; // the order «Стоять»
                double boost = g.Count > 5 ? (double)g[5] : 1; // the rush's health multiplier
                for (int i = 0; i < n; i++)
                    list.Add(new Placement(type, team, -9 + (i % 10) * 2, (z0 + (i / 10) * 2) * (team == 0 ? 1 : -1), hold, boost));
            }
            return list;
        }

        [Test]
        public void EndsLikeThePrototype()
        {
            var report = new List<string>();
            bool ok = true;
            var only = Environment.GetEnvironmentVariable("PARITY_ONLY"); // e.g. PARITY_ONLY=bridge,ruins: just the scenarios whose names start so
            foreach (var sc in scenarios)
            {
                if (!string.IsNullOrEmpty(only) && !only.Split(',').Any(p => ((string)sc["name"]).StartsWith(p))) continue;
                var proto = (Dictionary<string, object>)sc["prototype"];
                double pw = (double)proto["blueWins"], pt = (double)proto["time"];
                var setup = Setup(sc);
                var field = fields[sc.TryGetValue("map", out var m) ? (string)m : "island"];
                var boons = sc.TryGetValue("boons", out var bo) ? ((Dictionary<string, object>)bo).ToDictionary(kv => kv.Key, kv => (int)(double)kv.Value) : null; // the rush's gifts, blue side
                int w = 0; double t = 0;
                for (uint seed = 1; seed <= Runs; seed++)
                {
                    var r = Battle.Simulate(data, setup, seed, field: field, prep: boons == null ? null : b => Rush.ApplyBoons(b, boons));
                    if (r.Winner == 0) w++;
                    t += r.Time;
                }
                double cw = (double)w / Runs, ct = t / Runs;
                bool good = Math.Abs(cw - pw) <= WinTolerance && Math.Abs(ct - pt) <= pt * TimeTolerance;
                ok &= good;
                report.Add($"{(good ? "ok " : "BAD")} {sc["name"]}{(field.Id != "island" ? " (" + field.Name + ")" : "")}: blue wins {cw:P0} (prototype {pw:P0}), time {ct:F1} s (prototype {pt:F1} s)");
            }
            TestContext.Out.WriteLine(string.Join("\n", report));
            Assert.That(ok, Is.True, string.Join("\n", report));
        }
    }
}
