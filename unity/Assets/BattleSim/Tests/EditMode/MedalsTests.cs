using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class MedalsTests
    {
        static GameData data;

        [OneTimeSetUp]
        public void Load() => data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));

        [Test]
        public void EveryMedalShowsWhatItIsGivenFor()
        {
            var faces = Portraits.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/portraits.bytes")));
            foreach (var m in Medals.All) { Assert.That(Paintbox.Icons, Does.Contain(m.Plate), m.Name); Assert.That(Paintbox.Icons.Contains(m.Icon) || faces.Has(m.Icon), Is.True, $"{m.Name}: nothing to draw for {m.Icon}"); }
            Assert.That(Medals.All.Select(m => m.Plate + m.Icon).Distinct().Count(), Is.EqualTo(Medals.All.Length), "two medals look the same");
        }

        [Test]
        public void TwentyEightMedalsAsInThePrototype()
        {
            Assert.That(Medals.All.Length, Is.EqualTo(28));
            Assert.That(Medals.All.Select(m => m.Id).Distinct().Count(), Is.EqualTo(28));
        }

        [Test]
        public void EachIsWonOnce()
        {
            var got = new Dictionary<string, string>();
            var c = new Medals.Context { Win = true, Lost = 0, Spent = 300, Budget = 600, N0 = 5, N1 = 15, Types = 2, Time = 30, BonusAll = 6 };
            var fresh = Medals.Check(c, got, "2026-12-17").Select(m => m.Id).ToList();
            Assert.That(fresh, Is.EqualTo(new[] { "first", "clean", "thrift", "few" }));
            Assert.That(Medals.Check(c, got, "2026-12-18"), Is.Empty);
            Assert.That(got["first"], Is.EqualTo("2026-12-17"));
            Assert.That(Medals.Load(Medals.Save(got)), Is.EqualTo(got));
        }

        [Test]
        public void TheRushKeepsNoThriftMedal()
        {
            var got = new Dictionary<string, string>();
            Medals.Check(new Medals.Context { Win = true, Rush = true, Spent = 10, Budget = 600, Wave = 5, BonusAll = 6, N0 = 1, N1 = 1 }, got, "d");
            Assert.That(got.ContainsKey("thrift"), Is.False);
            Assert.That(got.ContainsKey("rush5"), Is.True);
            Assert.That(got.ContainsKey("rush10"), Is.False);
        }

        [Test]
        public void ABattleFillsTheTally()
        {
            // blue ballistas into a deep column of brawlers: a bolt goes through several; blue banners spare their line
            var setup = new List<Placement>();
            for (int i = 0; i < 4; i++) setup.Add(new Placement("ballista", 0, -3 + i * 2, 12));
            for (int i = 0; i < 2; i++) setup.Add(new Placement("banner", 0, -1 + i * 2, 9));
            for (int i = 0; i < 6; i++) setup.Add(new Placement("shield", 0, -5 + i * 2, 7));
            for (int i = 0; i < 20; i++) setup.Add(new Placement("brawler", 1, -1 + i % 2 * 2, -4 - i / 2 * 1.1));
            int pierce = 0; double saved = 0;
            for (uint seed = 1; seed <= 10; seed++)
            {
                var b = new Battle(data, seed); foreach (var p in setup) b.Add(p);
                b.Tick(); for (int k = 0; k < 2000 && !b.Over; k++) b.Tick();
                pierce = System.Math.Max(pierce, b.Tally.Pierce); saved += b.Tally.Saved;
                var c = Medals.FromBattle(b, setup, b.Alive(1).Count == 0);
                Assert.That(c.N0, Is.EqualTo(12)); Assert.That(c.N1, Is.EqualTo(20)); Assert.That(c.Types, Is.EqualTo(3));
            }
            Assert.That(pierce, Is.GreaterThanOrEqualTo(2));
            Assert.That(saved, Is.GreaterThan(0));
        }

        [Test]
        public void TheChronicleAddsUp()
        {
            var setup = new List<Placement> { new Placement("archer", 0, 0, 8), new Placement("archer", 0, 2, 8), new Placement("brawler", 1, 0, -6) };
            var b = new Battle(data, 3); foreach (var p in setup) b.Add(p);
            b.Tick(); for (int k = 0; k < 4000 && !b.Over; k++) b.Tick();
            var c = new Chronicle(); c.Add(b, true, "2026-12-17"); c.Add(b, false, "2026-12-18");
            Assert.That(c.Battles, Is.EqualTo(2)); Assert.That(c.Wins, Is.EqualTo(1)); Assert.That(c.Used["archer"], Is.EqualTo(4));
            Assert.That(c.Since, Is.EqualTo("2026-12-17")); Assert.That(c.Favourite, Is.EqualTo("archer"));
            Assert.That(Chronicle.Load(c.Save()).Save(), Is.EqualTo(c.Save()));
        }
    }
}
