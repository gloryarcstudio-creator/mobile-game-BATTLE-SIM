using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class ArmyTests
    {
        static GameData data;

        [OneTimeSetUp]
        public void Load() => data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));

        [Test]
        public void EveryHintStaysLongEnoughToBeRead()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); Assert.That(Reading.Time(null), Is.EqualTo(0)); Assert.That(Reading.Time("Снова"), Is.EqualTo(1.6).Within(1e-9));
            foreach (var l in Level.FromJson(TestFiles.Read("Resources/BattleSim/levels.json"), data)) foreach (string text in new[] { l.Hint, l.BanNote })
                if (!string.IsNullOrEmpty(text)) Assert.That(text.Length / (Reading.Time(text) + 2), Is.LessThan(15), l.Name + ": too many letters a second");
        }

        [Test]
        public void FieldsHaveTheirOwnZones()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json"));
            var prev = Battle.Map;
            try
            {
                Battle.Map = fields["bridge"];
                var army = new Army(data, 1000);
                Assert.That(army.Check(0, "brawler", 0, 12), Is.EqualTo(PlaceCheck.Ok), "on the blue island");
                Assert.That(army.Check(0, "brawler", 10, 5), Is.EqualTo(PlaceCheck.Zone), "the sea beside the bridge");
                Battle.Map = fields["archipelago"];
                army = new Army(data, 1000);
                Assert.That(army.Check(0, "brawler", 0, 20), Is.EqualTo(PlaceCheck.Ok));
                Assert.That(army.Check(0, "brawler", 0, 6), Is.EqualTo(PlaceCheck.Zone), "the middle islet is nobody's zone");
                Battle.Map = fields["ruins"];
                army = new Army(data, 1000);
                Assert.That(army.Check(0, "brawler", 3.5, 5), Is.EqualTo(PlaceCheck.Ok), "the colonnades stand in the middle, outside the zones");
                Assert.That(new Battle(data, 1).Blockers.Count, Is.EqualTo(12), "and they are solid in battle");
            }
            finally { Battle.Map = prev; }
        }

        [Test]
        public void PlacesOnlyInOwnZone()
        {
            var a = new Army(data, 340);
            Assert.That(a.Place(0, "brawler", 0, 8), Is.EqualTo(PlaceCheck.Ok));
            Assert.That(a.Place(0, "brawler", 0, -8), Is.EqualTo(PlaceCheck.Zone));
            Assert.That(a.Place(0, "brawler", 13, 8), Is.EqualTo(PlaceCheck.Zone));
            Assert.That(a.Place(1, "brawler", 0, -8), Is.EqualTo(PlaceCheck.Ok));
        }

        [Test]
        public void NoTwoOnOneSpot()
        {
            var a = new Army(data, 340);
            a.Place(0, "shield", 0, 8);
            Assert.That(a.Place(0, "brawler", .5, 8), Is.EqualTo(PlaceCheck.Busy));
            Assert.That(a.Place(0, "brawler", 1.2, 8), Is.EqualTo(PlaceCheck.Ok));
        }

        [Test]
        public void BudgetLimitsTheArmy()
        {
            var a = new Army(data, 100);
            for (int i = 0; i < 5; i++) Assert.That(a.Place(0, "brawler", -8 + i * 2, 8), Is.EqualTo(PlaceCheck.Ok));
            Assert.That(a.Spent, Is.EqualTo(100));
            Assert.That(a.Place(0, "brawler", 4, 8), Is.EqualTo(PlaceCheck.Gold));
            Assert.That(a.Place(1, "brawler", 0, -8), Is.EqualTo(PlaceCheck.Ok), "the enemy is not counted");
            Assert.That(a.EraseAt(0, -8, 8), Is.EqualTo(1));
            Assert.That(a.Spent, Is.EqualTo(80));
        }

        [Test]
        public void FirstLevelMatchesPrototype()
        {
            var L = Level.First(data);
            Assert.That(L.Enemy.Count, Is.EqualTo(14));
            Assert.That(L.Enemy.All(p => p.Team == 1 && p.Z < 0));
            // F('brawler', 0, -6, 12, 12): one row of 12, 1.15 m apart, centred on x = 0
            var br = L.Enemy.Where(p => p.Type == "brawler").ToList();
            Assert.That(br.Min(p => p.X), Is.EqualTo(-5.5 * 1.15).Within(1e-9));
            Assert.That(br.All(p => p.Z == -6));
            Assert.That(L.StarsFor(true, 300), Is.EqualTo(3));
            Assert.That(L.StarsFor(true, 320), Is.EqualTo(2));
            Assert.That(L.StarsFor(true, 340), Is.EqualTo(2));
            Assert.That(L.StarsFor(false, 100), Is.EqualTo(0));
        }

        [Test]
        public void FirstLevelCanBeWon()
        {
            // a known answer: the whole budget in brawlers (17 for 340 gold) outnumbers the enemy line
            var setup = Level.First(data).Enemy.Concat(Level.F(data, "brawler", 0, 0, 7, 17, 10)).ToList();
            int wins = Enumerable.Range(1, 40).Count(s => Battle.Simulate(data, setup, (uint)s).Winner == 0);
            Assert.That(wins, Is.GreaterThan(30));
        }
    
        [Test]
        public void SandboxOffersEveryPortedFighter()
        {
            var L = Level.Sandbox(data);
            Assert.That(L.Unlock.Length, Is.EqualTo(164), "all 20 fighters of the people and the 6 of each of orcs, demons, elves, undead, dwarves, lizards, sea and sky folk, goblins, giants, insects, mushrooms, ice, sand and wild folk, dragonkin, star, clockwork, flower, crystal, fairy, jelly, paper and candy folk");
            Assert.That(L.Unlock.All(id => Battle.IsSupported(data.Unit(id))));
            Assert.That(L.StarsFor(true, 10), Is.EqualTo(0));
            var a = new Army(data, L.Budget);
            Assert.That(a.Place(1, "catapult", 0, -10), Is.EqualTo(PlaceCheck.Ok));
        }
    }
}
