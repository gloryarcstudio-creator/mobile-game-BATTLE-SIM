using System;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>The people on the stands of the arena: where they are, and what they make of the battle.</summary>
    public class CrowdTests
    {
        [Test]
        public void TheStandsAreOutsideTheRingAndLowEnoughToLookOver()
        {
            var s = new Shape(); Crowd.Seats(s); Assert.That(s.Triangles, Is.InRange(500, 5000)); for (int i = 0; i < s.Count; i++) { double x = s.Pos[i * 3], y = s.Pos[i * 3 + 1], z = s.Pos[i * 3 + 2]; Assert.That(Math.Sqrt(x * x + z * z), Is.InRange(16.1, 21)); Assert.That(y, Is.LessThan(5.8)); }
            var c = new Crowd(); Assert.That(c.All.Count, Is.InRange(90, 190)); foreach (int team in new[] { 0, 1 }) Assert.That(c.All.Count(o => o.Team == team), Is.GreaterThan(35)); foreach (var o in c.All) Assert.That(Math.Sqrt(o.X * o.X + o.Z * o.Z), Is.InRange(Crowd.From + .3, Crowd.From + Crowd.Deep * Crowd.Rows - .3));
            var all = new Shape(); c.Draw(all, 3); c.Cloths(all, 3); Assert.That(all.Triangles, Is.LessThan(20000)); Assert.That(all.Pos.All(v => !float.IsNaN(v) && Math.Abs(v) < 23), Is.True); for (int i = 0; i < all.Count; i++) { double a = all.Normal[i * 3], b = all.Normal[i * 3 + 1], d = all.Normal[i * 3 + 2]; Assert.That(a * a + b * b + d * d, Is.EqualTo(1).Within(.02)); }
            Assert.That(all.Index.Max(), Is.LessThan(all.Count));
        }

        [Test]
        public void TheyRejoiceOverAFallenFoeAndMournTheirOwn()
        {
            var was = Battle.Map; try
            {
                Battle.Map = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json"))["arena"]; var b = new Battle(GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")), 5); for (int i = 0; i < 3; i++) b.Add(new Placement("knight", 0, i - 1, -3)); b.Add(new Placement("goblin", 1, 0, 2));
                var c = new Crowd(); double now = 0; double Mean(int team, Func<Crowd.One, double> of) => c.All.Where(o => o.Team == team).Average(of); void Go(double s) { for (double e = now + s; now < e; now += Battle.Step * 2) { b.Tick(); b.Tick(); c.Step(b, now, Battle.Step * 2); } }
                for (int i = 0; i < 60; i++) { c.Step(null, now, .03); now += .03; } Assert.That(c.All.Max(o => o.Joy + o.Woe), Is.LessThan(.01), "nothing has happened yet"); int guard = 0; while (!b.Over && guard++ < 400) Go(.1); Assert.That(b.Over, Is.True); Go(3);
                Assert.That(Mean(0, o => o.Joy), Is.GreaterThan(.7)); Assert.That(Mean(1, o => o.Joy), Is.LessThan(.1)); Assert.That(Mean(1, o => o.Woe), Is.GreaterThan(.5)); Assert.That(c.All.Where(o => o.Team == 0).Max(o => o.Leap), Is.GreaterThan(.1)); Assert.That(c.All.Where(o => o.Team == 1).Max(o => o.Leap), Is.LessThan(.05));
                c.Step(null, now, .03); for (int i = 0; i < 90; i++) { c.Step(null, now, .03); now += .03; } Assert.That(c.All.Max(o => o.Joy + o.Woe), Is.LessThan(.05), "the next battle begins anew");
            }
            finally { Battle.Map = was; }
        }

        [Test]
        public void AWaveGoesRoundWhenTheBattleBegins()
        {
            var was = Battle.Map; try
            {
                Battle.Map = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json"))["arena"]; var b = new Battle(GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")), 5); b.Add(new Placement("knight", 0, 0, -9)); b.Add(new Placement("knight", 1, 0, 9));
                var c = new Crowd(); var rose = new double[c.All.Count]; int most = 0; for (int i = 0; i < 480; i++) { b.Tick(); c.Step(b, 50 + i * Battle.Step, Battle.Step); for (int k = 0; k < rose.Length; k++) rose[k] = Math.Max(rose[k], c.All[k].Joy); most = Math.Max(most, c.All.Count(o => o.Joy > .4)); }
                Assert.That(rose.Count(v => v > .3), Is.GreaterThan(rose.Length * 3 / 4), "everybody gets up once"); Assert.That(most, Is.LessThan(rose.Length / 2), "but not all together");
            }
            finally { Battle.Map = was; }
        }
    }
}
