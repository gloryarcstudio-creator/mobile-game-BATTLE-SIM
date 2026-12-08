using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class GameDataTests
    {
        static GameData data;

        [OneTimeSetUp]
        public void Load() => data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));

        [Test]
        public void HasAllRacesAndFighters()
        {
            Assert.That(data.Races.Count, Is.EqualTo(25), "24 races + people");
            Assert.That(data.Units.Count, Is.EqualTo(171));
            Assert.That(data.Order.Count, Is.EqualTo(164));
        }

        [Test]
        public void EveryRaceHasSixFighters()
        {
            foreach (var race in data.Races.Where(r => r.Id != "people"))
                Assert.That(data.FightersOf(race.Id).Count(), Is.EqualTo(6), race.Name);
            Assert.That(data.FightersOf("people").Count(), Is.EqualTo(20));
        }

        [Test]
        public void EveryFighterIsSane()
        {
            foreach (var u in data.Units.Values)
            {
                Assert.That(u.Name, Is.Not.Empty, u.Id);
                Assert.That(u.Hp, Is.GreaterThan(0), u.Id);
                // Summons (hound, ant, ...) are free; every fighter the player can pick costs gold.
                if (data.Order.Contains(u.Id)) Assert.That(u.Cost, Is.GreaterThan(0), u.Id);
                Assert.That(u.Radius, Is.GreaterThan(0), u.Id);
                Assert.That(data.Races.Any(r => r.Id == u.Race), u.Id + " has unknown race " + u.Race);
            }
        }

        [Test]
        public void ReadsPrototypeStatsExactly()
        {
            var brawler = data.Unit("brawler");
            Assert.That(brawler.Name, Is.EqualTo("Рубака"));
            Assert.That(brawler.Cost, Is.EqualTo(20));
            Assert.That(brawler.Hp, Is.EqualTo(72));
            Assert.That(brawler.Damage, Is.EqualTo(18));
            Assert.That(brawler.Stat("knock"), Is.EqualTo(2.5));

            var shield = data.Unit("shield");
            Assert.That(shield.Stat("armor"), Is.EqualTo(0.2));
            Assert.That(shield.Has("brace"), Is.True);

            Assert.That(data.Unit("spear").Versus["rider"], Is.EqualTo(3));
            Assert.That(data.Race("candy").Name, Is.EqualTo("Сладкий народ"));
        }
    }
}
