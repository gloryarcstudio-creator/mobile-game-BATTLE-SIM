using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class BattleTests
    {
        static GameData data;

        [OneTimeSetUp]
        public void Load() => data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));

        /// <summary>n fighters of a type in rows inside a side's zone (blue z 3..15, red z -15..-3, as on «Остров»).</summary>
        static IEnumerable<Placement> Rows(string type, int team, int n, double z0)
        {
            for (int i = 0; i < n; i++)
            {
                double x = -9 + (i % 10) * 2, z = (z0 + (i / 10) * 2) * (team == 0 ? 1 : -1);
                yield return new Placement(type, team, x, z);
            }
        }

        static double BlueWins(IEnumerable<Placement> setup, int runs = 60)
        {
            var s = setup.ToList();
            int w = 0;
            for (uint seed = 1; seed <= runs; seed++) if (Battle.Simulate(data, s, seed).Winner == 0) w++;
            return (double)w / runs;
        }

        [Test]
        public void AllPeopleFightersArePorted()
        {
            foreach (var u in data.FightersOf("people"))
                Assert.That(Battle.IsSupported(u), Is.True, u.Id);
            Assert.That(Battle.IsSupported(data.Unit("hound")), Is.True, "the houndsman's hounds");
            foreach (var u in data.FightersOf("orc").Concat(data.FightersOf("demon")).Concat(data.FightersOf("elf")).Concat(data.FightersOf("undead")).Concat(data.FightersOf("dwarf")).Concat(data.FightersOf("lizard")).Concat(data.FightersOf("sea")).Concat(data.FightersOf("sky")).Concat(data.FightersOf("goblin")).Concat(data.FightersOf("giant")).Concat(data.FightersOf("insect")).Concat(data.FightersOf("shroom")).Concat(data.FightersOf("ice")).Concat(data.FightersOf("sand")).Concat(data.FightersOf("wild")).Concat(data.FightersOf("drake")).Concat(data.FightersOf("star")).Concat(data.FightersOf("gear")).Concat(data.FightersOf("flora")).Concat(data.FightersOf("gem")).Concat(data.FightersOf("fae")).Concat(data.FightersOf("jelly")).Concat(data.FightersOf("paper")).Concat(data.FightersOf("candy")))
                Assert.That(Battle.IsSupported(u), Is.True, u.Id);
            foreach (var id in data.Order) // all 25 races are in: every fighter of the card row is ported
                Assert.That(Battle.IsSupported(data.Unit(id)), Is.True, id);
        }

        [Test]
        public void SameSeedSameBattle()
        {
            var setup = Rows("brawler", 0, 8, 6).Concat(Rows("archer", 0, 4, 10)).Concat(Rows("shield", 1, 5, 6)).Concat(Rows("healer", 1, 2, 10)).ToList();
            var a = Battle.Simulate(data, setup, 1234);
            var b = Battle.Simulate(data, setup, 1234);
            Assert.That((a.Winner, a.Time, a.BlueLeft, a.RedLeft), Is.EqualTo((b.Winner, b.Time, b.BlueLeft, b.RedLeft)));
            Assert.That(a.Time, Is.LessThan(150), "the battle ends");
        }

        [Test]
        public void MirrorBattleIsEven()
        {
            var setup = Rows("brawler", 0, 10, 6).Concat(Rows("brawler", 1, 10, 6));
            Assert.That(BlueWins(setup, 100), Is.InRange(.3, .7));
        }

        [Test]
        public void MoreFightersWin()
        {
            Assert.That(BlueWins(Rows("brawler", 0, 12, 6).Concat(Rows("brawler", 1, 6, 6))), Is.GreaterThan(.95));
        }

        [Test]
        public void HealerHelps()
        {
            var with = BlueWins(Rows("brawler", 0, 10, 6).Concat(Rows("healer", 0, 2, 12)).Concat(Rows("brawler", 1, 11, 6)));
            var without = BlueWins(Rows("brawler", 0, 10, 6).Concat(Rows("brawler", 1, 11, 6)));
            Assert.That(with, Is.GreaterThan(without));
        }

        [Test]
        public void ShieldsShrugOffArrows()
        {
            // 4 shields (200 gold) beat 5 archers (200 gold): arrows hardly hurt them
            Assert.That(BlueWins(Rows("shield", 0, 4, 6).Concat(Rows("archer", 1, 5, 10))), Is.GreaterThan(.9));
        }
    }
}
