using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class RushTests
    {
        static GameData data;
        static Rush rush;
        static Dictionary<string, object> reference;

        [OneTimeSetUp]
        public void Load()
        {
            data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
            var daily = new Daily(TestFiles.Read("Resources/BattleSim/daily.json"), data, Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")));
            rush = new Rush(data, daily);
            reference = (Dictionary<string, object>)MiniJson.Parse(TestFiles.Read("Tests/EditMode/rush-reference.json"));
        }

        [Test]
        public void WavesMatchThePrototype()
        {
            var bad = new List<string>(); int n = 0;
            foreach (Dictionary<string, object> r in (List<object>)reference["waves"])
            {
                uint seed = (uint)(double)r["seed"]; int wave = (int)(double)r["n"]; n++;
                var w = rush.Army(wave, seed);
                string why = null;
                if (w.Value != (int)(double)r["value"]) why = $"value {w.Value} vs {r["value"]}";
                else if (w.Boost != (double)r["boost"]) why = $"boost {w.Boost} vs {r["boost"]}";
                else if (w.Boss != (int)(double)r["boss"] || w.Fort != (bool)r["fort"] || w.Title != (string)r["title"]) why = $"{w.Title} vs {r["title"]}";
                else
                {
                    var foes = (List<object>)r["foes"];
                    if (foes.Count != w.Foes.Count) why = $"{w.Foes.Count} foes vs {foes.Count}";
                    else for (int i = 0; i < foes.Count && why == null; i++)
                    {
                        var a = (List<object>)foes[i]; var f = w.Foes[i];
                        double boost = a.Count > 3 ? (double)a[3] : 1; bool hold = a.Count > 4 && (double)a[4] != 0;
                        if (f.Type != (string)a[0] || f.X != (double)a[1] || f.Z != (double)a[2] || f.Boost != boost || f.Hold != hold)
                            why = $"foe {i}: {f.Type} {f.X} {f.Z} ×{f.Boost} {f.Hold} vs {string.Join(" ", a)}";
                    }
                }
                if (why != null) bad.Add($"seed {seed} wave {wave}: {why}");
            }
            Assert.That(bad, Is.Empty, $"{bad.Count} of {n} waves differ:\n" + string.Join("\n", bad.Take(10)));
        }

        [Test]
        public void GiftOffersMatchThePrototype()
        {
            var bad = new List<string>();
            foreach (Dictionary<string, object> r in (List<object>)reference["offers"])
            {
                var have = ((List<object>)r["have"]).Cast<string>().ToList();
                var o = Rush.OfferFor((uint)(double)r["seed"], (int)(double)r["n"], (int)(double)r["kept"], have);
                var want = ((List<object>)r["offer"]).Cast<string>().ToList();
                if (!o.SequenceEqual(want)) bad.Add($"seed {r["seed"]} wave {r["n"]} kept {r["kept"]} ({have.Count} cards): {string.Join(",", o)} vs {string.Join(",", want)}");
            }
            Assert.That(bad, Is.Empty, string.Join("\n", bad.Take(10)));
        }

        [Test]
        public void VeteransGrowUpToThreeSteps()
        {
            Assert.That(Rush.VetBoost(0), Is.EqualTo(1));
            Assert.That(Rush.VetBoost(5), Is.EqualTo(1.3).Within(1e-12));
            for (int v = 0; v <= 3; v++) Assert.That(Rush.VetOf(Rush.VetBoost(v)), Is.EqualTo(v));
            Assert.That(Rush.VetOf(1), Is.EqualTo(0));
            Assert.That(Rush.GoldOf(1), Is.EqualTo(140));
        }

        [Test]
        public void GiftsStrengthenOnlyTheBlueSide()
        {
            var setup = new List<Placement> { new Placement("archer", 0, 0, 6), new Placement("shield", 0, 2, 6, false, 1.2), new Placement("archer", 1, 0, -6) };
            var b = new Battle(data, 1); foreach (var p in setup) b.Add(p);
            Rush.ApplyBoons(b, new Dictionary<string, int> { ["arrows"] = 2, ["shields"] = 1 });
            var arch = data.Unit("archer"); var sh = data.Unit("shield");
            Assert.That(b.Fighters[0].Def.Damage, Is.EqualTo(arch.Damage * 1.4).Within(1e-9));
            Assert.That(b.Fighters[2].Def.Damage, Is.EqualTo(arch.Damage));
            Assert.That(arch.Damage, Is.EqualTo(15), "the shared definition is left alone");
            Assert.That(b.Fighters[1].MaxHp, Is.EqualTo(sh.Hp * 1.2 * 1.25).Within(1e-9));
        }

        [Test]
        public void ARunKeepsItsSurvivorsAndGold()
        {
            var rec = new Rush.Record { Run = Rush.NewRun(12345) };
            var L = rush.Level(rec.Run, new[] { "brawler", "shield", "archer" }, out var w);
            var setup = L.Enemy.Concat(new[] { new Placement("archer", 0, 0, 8), new Placement("archer", 0, 2, 8) }).ToList();
            var b = new Battle(data, 1); foreach (var p in setup) b.Add(p);
            b.Fighters[setup.Count - 1].Hp = 0; b.Fighters[setup.Count - 1].Dead = true;
            var lines = rush.Result(rec, true, setup, b, 120, w.Value, L.Unlock);
            Assert.That(rec.Best, Is.EqualTo(1));
            Assert.That(rec.Run.Wave, Is.EqualTo(2));
            Assert.That(rec.Run.Offer.Count, Is.EqualTo(3));
            Assert.That(lines.Count, Is.EqualTo(2));
            var again = Rush.Record.Load(rec.Save());
            Assert.That(again.Save(), Is.EqualTo(rec.Save()));
            Assert.That(again.Run.Army.Count, Is.EqualTo(rec.Run.Army.Count));
            Assert.That(Rush.Pick(again.Run, again.Run.Offer[0]), Is.True);
            Assert.That(again.Run.Offer, Is.Null);
            rush.Result(again, false, setup, b, 0, w.Value, L.Unlock);
            Assert.That(again.Run, Is.Null);
            Assert.That(again.Best, Is.EqualTo(1));
        }
    }
}
