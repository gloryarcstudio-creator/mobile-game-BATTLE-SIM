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

        [Test]
        public void ReadsTheFields()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json"));
            Assert.That(fields.Count, Is.EqualTo(48), "every field of the prototype's sandbox");
            var island = fields["island"];
            Assert.That(island.Name, Is.EqualTo(Field.Island.Name));
            Assert.That(island.Circles.Single().R, Is.EqualTo(Field.Island.Circles[0].R));
            Assert.That(island.Zones[0].Z0, Is.EqualTo(Field.Island.Zones[0].Z0));
            foreach (var id in Field.Ported) Assert.That(fields.ContainsKey(id), id);
            var bridge = fields["bridge"];
            Assert.That(bridge.OnGround(0, 0), Is.True, "on the bridge");
            Assert.That(bridge.OnGround(4, 0), Is.False, "beside it, in the sea");
            Assert.That(fields["ruins"].RuinBlockers().Count(), Is.EqualTo(12), "four colonnades of three circles");
            var ford = fields["ford"];
            Assert.That(ford.OnGround(0, 0) && ford.InFord(0, 0) && ford.Wading(0, 0), "the ford between the islands is slow ground");
            Assert.That(ford.InFord(0, 13.5), Is.False, "the island beside it is dry");
            var lake = fields["lake"];
            Assert.That(lake.OnGround(0, 0), Is.False, "the deep middle drowns");
            Assert.That(lake.OnGround(5.5, 0) && lake.Wading(5.5, 0), "the rim is shallow");
            Assert.That(fields["swamp"].Wading(0, 0) && fields["thicket"].InBush(0, 0));
            Assert.That(fields["floe"].OnFloe(0, 0) && fields["floe"].OnGround(0, 0), "the strait's ice is ground");
            Assert.That(fields["geyser"].Geysers.Length, Is.EqualTo(5));
            Assert.That(fields["arena"].Wall && fields["wind"].Wind && fields["fog"].Fog);
            Assert.That(Field.WindAt(3).s, Is.EqualTo(0), "no wind before the first gust");
            Assert.That(Field.WindAt(5.25).dir, Is.EqualTo(1)); Assert.That(Field.WindAt(5.25).s, Is.EqualTo(1).Within(1e-9), "the first gust at its height, toward +x");
            Assert.That(Field.WindAt(13.25).dir, Is.EqualTo(-1), "the next one the other way");
            Assert.That(fields["lava"].InLava(0, 0) && fields["lava"].Wading(0, 0), "the lava river is slow to wade");
            Assert.That(fields["spring"].InSpring(0, 0) && fields["quick"].InQuick(0, 0));
        }

        [Test]
        public void WalksTheLanesLikeThePrototype()
        {
            // from, to, walking length, first portal, region of the start: the prototype's __game.nav on «Три моста» (v367)
            var want = new[]
            {
                new double[] { 0, 18, 0, -18, 36, 3, 0 }, new[] { -9.0, 16, 9, -16, 40.96014184352572, 3, 0 }, new[] { -12.0, 0, 0, -18, 25.700378782444087, 0, -1 },
                new double[] { 0, 0, 0, 20, 20, 2, 6 }, new[] { 12.0, 15, -12, -15, 45.05633133047382, 3, 0 }, new double[] { 0, 7, 0, -20, 27, 2, -2 },
            };
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json"));
            var prev = Battle.Map;
            try
            {
                Battle.Map = fields["lanes"];
                var b = new Battle(data, 1);
                foreach (var w in want)
                {
                    double len = b.NavWalk(null, w[0], w[1], w[2], w[3], false, out int first, out int ra);
                    Assert.That(len, Is.EqualTo(w[4]).Within(1e-9), string.Join(",", w));
                    Assert.That(first, Is.EqualTo((int)w[5]), string.Join(",", w));
                    Assert.That(ra, Is.EqualTo((int)w[6]), string.Join(",", w));
                }
            }
            finally { Battle.Map = prev; }
        }
    }
}
