using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class RaceWarTests
    {
        static GameData data;
        static RaceWar war;
        static Dictionary<string, object> reference;

        [OneTimeSetUp]
        public void Load()
        {
            data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
            var daily = new Daily(TestFiles.Read("Resources/BattleSim/daily.json"), data, Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")));
            war = new RaceWar(TestFiles.Read("Resources/BattleSim/racewar.json"), data, daily);
            reference = (Dictionary<string, object>)MiniJson.Parse(TestFiles.Read("Tests/EditMode/racewar-reference.json"));
        }

        [Test]
        public void EveryRaceIsInTheWar() => Assert.That(war.List.Count, Is.EqualTo(data.Races.Count));

        [Test]
        public void GoldMatchesThePrototype()
        {
            var v = (List<object>)reference["values"]; int bad = 0;
            for (int i = 0; i < war.List.Count; i++) for (int j = 0; j < war.List.Count; j++) for (int k = 0; k < 3; k++)
                if (war.ValueOf(war.List[i], war.List[j], k) != (int)(double)((List<object>)((List<object>)v[i])[j])[k]) bad++;
            Assert.That(bad, Is.Zero);
        }

        [Test]
        public void ArmiesMatchThePrototype()
        {
            var bad = new List<string>();
            foreach (Dictionary<string, object> r in (List<object>)reference["fights"])
            {
                string foe = (string)r["foe"]; uint seed = (uint)(double)r["seed"];
                Assert.That(war.MapOf(seed), Is.EqualTo((string)r["map"]));
                var (foes, value, name) = war.Army(foe, seed, (string)r["map"], (int)(double)r["budget"]);
                string why = null;
                if (value != (int)(double)r["value"] || name != (string)r["name"]) why = $"{name} {value} vs {r["name"]} {r["value"]}";
                else
                {
                    var want = (List<object>)r["foes"];
                    if (want.Count != foes.Count) why = $"{foes.Count} foes vs {want.Count}";
                    else for (int i = 0; i < want.Count && why == null; i++)
                    {
                        var a = (List<object>)want[i];
                        if (foes[i].Type != (string)a[0] || foes[i].X != (double)a[1] || foes[i].Z != (double)a[2]) why = $"foe {i}: {foes[i].Type} {foes[i].X} {foes[i].Z} vs {string.Join(" ", a)}";
                    }
                }
                if (why != null) bad.Add($"{foe} seed {seed}: {why}");
            }
            Assert.That(bad, Is.Empty, string.Join("\n", bad.Take(10)));
        }

        [Test]
        public void ATournamentGoesThroughEveryOtherRace()
        {
            var d = new RaceWar.Record { Me = "orc", Foe = "cup", Diff = 2 }; var rnd = new Random(5);
            war.Go(d, rnd);
            Assert.That(d.Cup.Order.Count, Is.EqualTo(war.List.Count - 1));
            Assert.That(d.Cup.Order, Does.Not.Contain("orc"));
            war.Result(d, d.Fight, false);
            Assert.That(d.Cup.Lost, Is.EqualTo(1));
            for (int i = 0; i < war.List.Count - 1; i++) { var f = RaceWar.CupFight(d.Cup); Assert.That(war.Level(f, out _, out _).Unlock, Is.EqualTo(war.TypesOf("orc"))); war.Result(d, f, true); if (i < war.List.Count - 2) Assert.That(d.Cup, Is.Not.Null); }
            Assert.That(d.Cup, Is.Null);
            Assert.That(d.Cups["orc"], Is.EqualTo(3));
            Assert.That(d.Beaten("orc"), Is.EqualTo(war.List.Count - 1));
            var again = RaceWar.Record.Load(d.Save(), war.List);
            Assert.That(again.Save(), Is.EqualTo(d.Save()));
        }

        [Test]
        public void ASavedTournamentComesBack()
        {
            var d = new RaceWar.Record { Me = "elf", Foe = "cup" }; war.Go(d, new Random(1)); war.Result(d, d.Fight, true);
            var again = RaceWar.Record.Load(d.Save(), war.List);
            Assert.That(again.Cup.I, Is.EqualTo(1));
            Assert.That(again.Cup.Order, Is.EqualTo(d.Cup.Order));
            Assert.That(RaceWar.CupFits(again), Is.True);
            Assert.That(again.Fight.Foe, Is.EqualTo(d.Fight.Foe));
        }
    }
}
