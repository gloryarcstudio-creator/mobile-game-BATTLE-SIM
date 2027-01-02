using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class CampaignTests
    {
        static GameData data;
        static List<Level> levels;
        static Dictionary<string, Field> fields;

        [OneTimeSetUp]
        public void Load()
        {
            data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
            levels = Level.FromJson(TestFiles.Read("Resources/BattleSim/levels.json"), data);
            fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json"));
        }

        [Test]
        public void ReadsEveryLevel()
        {
            Assert.That(levels.Count, Is.EqualTo(90));
            Assert.That(levels.Last().IsSandbox, Is.True);
            Assert.That(levels.Count(l => l.Bonus), Is.EqualTo(77));
            Assert.That(levels.Sum(l => l.Enemy.Count(e => e.Hold)), Is.EqualTo(347), "enemies told to hold their spot");
        }

        [Test]
        public void TheFirstLevelIsTheOneBuiltByHand()
        {
            var a = levels[0].Enemy; var b = Level.First(data).Enemy;
            Assert.That(a.Count, Is.EqualTo(b.Count));
            for (int i = 0; i < a.Count; i++)
            {
                Assert.That(a[i].Type, Is.EqualTo(b[i].Type));
                Assert.That(a[i].X, Is.EqualTo(b[i].X).Within(1e-3));
                Assert.That(a[i].Z, Is.EqualTo(-b[i].Z).Within(1e-3).Or.EqualTo(b[i].Z).Within(1e-3));
            }
        }

        [Test]
        public void EveryLevelCanBeFought()
        {
            foreach (var L in levels.Where(l => !l.IsSandbox))
            {
                Assert.That(fields.ContainsKey(L.Map) && Field.Ported.Contains(L.Map), Is.True, L.Name + ": field " + L.Map);
                foreach (var e in L.Enemy) Assert.That(Battle.IsSupported(data.Unit(e.Type)), Is.True, L.Name + ": " + e.Type);
                Assert.That(Level.Cards(levels, levels.IndexOf(L), data), Is.Not.Empty, L.Name);
            }
        }

        [Test]
        public void CardsAddUpAlongTheCampaign()
        {
            Assert.That(Level.Cards(levels, 0, data), Is.EqualTo(new[] { "brawler", "shield", "archer" }));
            var c1 = Level.Cards(levels, 1, data);
            Assert.That(c1, Does.Contain("healer").And.Contain("archer"));
            int banned = levels.FindIndex(l => l.Ban.Length > 0);
            foreach (var k in levels[banned].Ban) Assert.That(Level.Cards(levels, banned, data), Does.Not.Contain(k));
        }

        [Test]
        public void OpensLevelsOneByOneAndKeepsTheBestStars()
        {
            var c = new Campaign(levels);
            Assert.That(c.Open(0) && !c.Open(1) && c.Open(levels.Count - 1), Is.True);
            Assert.That(c.Record(0, 2), Is.True);
            Assert.That(c.Record(0, 1), Is.False);
            Assert.That(c.Open(1) && !c.Open(2), Is.True);
            c.Record(1, 3);
            var d = new Campaign(levels); d.Load(c.Save());
            Assert.That(d.Stars(0), Is.EqualTo(2)); Assert.That(d.Stars(1), Is.EqualTo(3)); Assert.That(d.Total, Is.EqualTo(5));
            d.Load("junk,7:9,x:1"); Assert.That(d.Stars(7), Is.EqualTo(3));
        }
    }
}
