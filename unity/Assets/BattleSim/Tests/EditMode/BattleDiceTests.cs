using System.Collections.Generic;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class BattleDiceTests
    {
        [Test]
        public void SameNumbersAsThePrototype()
        {
            // dice-reference.json holds numbers made by the prototype's own battleDice (tools/unity/export-data.js).
            var root = (Dictionary<string, object>)MiniJson.Parse(TestFiles.Read("Tests/EditMode/dice-reference.json"));
            var runs = (List<object>)root["dice"];
            Assert.That(runs.Count, Is.GreaterThan(0));
            foreach (Dictionary<string, object> run in runs)
            {
                var seed = (uint)(double)run["seed"];
                var dice = new BattleDice(seed);
                var values = (List<object>)run["values"];
                for (int i = 0; i < values.Count; i++)
                    Assert.That(dice.Next(), Is.EqualTo((double)values[i]), $"seed {seed}, number {i}");
            }
        }

        [Test]
        public void StaysInRange()
        {
            var dice = new BattleDice(7);
            for (int i = 0; i < 10000; i++)
            {
                var v = dice.Next();
                Assert.That(v, Is.GreaterThanOrEqualTo(0.0).And.LessThan(1.0));
                Assert.That(dice.Index(6), Is.InRange(0, 5));
            }
        }

        [Test]
        public void ResumesFromState()
        {
            var a = new BattleDice(99);
            for (int i = 0; i < 5; i++) a.Next();
            var b = new BattleDice(a.State);
            Assert.That(b.Next(), Is.EqualTo(a.Next()));
        }
    }
}
