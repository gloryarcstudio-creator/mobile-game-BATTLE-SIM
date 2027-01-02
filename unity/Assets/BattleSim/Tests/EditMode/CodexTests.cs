using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class CodexTests
    {
        static GameData data;
        static Codex codex;

        [OneTimeSetUp]
        public void Load()
        {
            data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
            codex = new Codex(TestFiles.Read("Resources/BattleSim/codex.json"));
        }

        [Test]
        public void EveryFighterHasACard()
        {
            foreach (var k in data.Order) Assert.That(codex.Of(k), Is.Not.Null, k);
            Assert.That(codex.Count, Is.EqualTo(data.Order.Count));
        }

        [Test]
        public void BeatsAndFearsNameRealFightersAndNeverBoth()
        {
            foreach (var k in data.Order)
            {
                var e = codex.Of(k);
                Assert.That(e.Beats.Concat(e.Fears).All(data.Units.ContainsKey), k);
                Assert.That(e.Beats.Intersect(e.Fears), Is.Empty, k);
            }
            Assert.That(codex.Of("tort").Fears, Is.EqualTo(new[] { "brawler", "hammer", "houndsman" }));
        }

        [Test]
        public void TheSummaryCountsBothSides()
        {
            var setup = new List<Placement> { new Placement("archer", 0, 0, 8), new Placement("archer", 0, 2, 8), new Placement("healer", 0, 1, 10), new Placement("brawler", 1, 0, -6), new Placement("brawler", 1, 2, -6) };
            var b = new Battle(data, 2); foreach (var p in setup) b.Add(p);
            b.Tick(); for (int k = 0; k < 4000 && !b.Over; k++) b.Tick();
            var blue = BattleSummary.Rows(b, 0); var red = BattleSummary.Rows(b, 1);
            Assert.That(blue.Sum(r => r.N), Is.EqualTo(3)); Assert.That(red.Single().N, Is.EqualTo(2));
            Assert.That(blue.First(r => r.Type == "archer").Dealt, Is.GreaterThan(0));
            Assert.That(red.Single().Lost + blue.Sum(r => r.Lost), Is.GreaterThan(0));
        }
    }
}
