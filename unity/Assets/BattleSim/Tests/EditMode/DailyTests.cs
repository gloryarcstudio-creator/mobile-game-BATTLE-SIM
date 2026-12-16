using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class DailyTests
    {
        static GameData data;
        static Daily daily;

        [OneTimeSetUp]
        public void Load()
        {
            data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
            daily = new Daily(TestFiles.Read("Resources/BattleSim/daily.json"), data, Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")));
        }

        [Test]
        public void KeepsTheElevenTypesItWasTunedOn() => Assert.That(daily.Order.Count, Is.EqualTo(11));

        [Test]
        public void SameStreamAsThePrototype()
        {
            // mulberry32 seeded by FNV-1a: the first numbers for a known text, from the prototype's prng() run in node
            var R = Daily.Prng("isl-daily/2026-12-16");
            Assert.That(R(), Is.EqualTo(0.7104760666843504));
            Assert.That(R(), Is.EqualTo(0.8462761014234275));
            Assert.That(R(), Is.EqualTo(0.5396469128318131));
        }

        [Test]
        public void FixedRoundsLikeJavaScript()
        {
            Assert.That(Daily.Fixed(1.005, 2), Is.EqualTo(1.0)); // 1.005 is 1.00499999... in binary
            Assert.That(Daily.Fixed(0.125, 2), Is.EqualTo(0.13)); // a true tie goes up
            Assert.That(Daily.Fixed(-0.125, 2), Is.EqualTo(-0.13));
            Assert.That(Daily.Fixed(-12.345678, 2), Is.EqualTo(-12.35));
        }

        [Test]
        public void EveryDayIsTheSameChallengeAsInThePrototype()
        {
            var root = (Dictionary<string, object>)MiniJson.Parse(TestFiles.Read("Tests/EditMode/daily-reference.json"));
            int n = 0;
            foreach (Dictionary<string, object> r in (List<object>)root["days"])
            {
                string day = (string)r["day"];
                var g = daily.Gen(day);
                Assert.That(g.Theme, Is.EqualTo(r["theme"]), day + " theme");
                Assert.That(g.Map, Is.EqualTo(r["map"]), day + " map");
                Assert.That(g.Arch, Is.EqualTo(r["arch"]), day + " army");
                Assert.That(g.Mod, Is.EqualTo(r["mod"]), day + " modifier");
                Assert.That(g.Cards, Is.EqualTo(((List<object>)r["cards"]).Cast<string>().ToArray()), day + " cards");
                var army = ((List<object>)r["army"]).Cast<List<object>>().ToList();
                Assert.That(g.Army.Count, Is.EqualTo(army.Count), day + " army size");
                for (int i = 0; i < army.Count; i++)
                {
                    Assert.That(g.Army[i].type, Is.EqualTo(army[i][0]), $"{day} #{i}");
                    Assert.That(g.Army[i].x, Is.EqualTo((double)army[i][1]), $"{day} #{i} x");
                    Assert.That(g.Army[i].z, Is.EqualTo((double)army[i][2]), $"{day} #{i} z");
                }
                Assert.That(g.Value, Is.EqualTo((int)(double)r["value"]), day + " value");
                Assert.That(g.Budget, Is.EqualTo((int)(double)r["budget"]), day + " budget");
                var st = (List<object>)r["stars"];
                Assert.That(g.Stars, Is.EqualTo(new[] { (int)(double)st[0], (int)(double)st[1] }), day + " stars");
                n++;
            }
            Assert.That(n, Is.GreaterThan(130));
        }
    }
}
