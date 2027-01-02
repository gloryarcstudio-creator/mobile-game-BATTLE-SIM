using System;
using System.Collections.Generic;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>The first battle's lesson: it goes on only when the player has done what it asks, and its words cover nothing that matters.</summary>
    public class CoachTests
    {
        static void Stay(Coach c, double sec, int blue, bool rich, bool first = true, bool erasing = false, bool painting = false) { for (double t = 0; t < sec; t += .05) c.Place(.05, blue, rich, first, erasing, painting); }

        [Test]
        public void ItWaitsForEachStep()
        {
            var c = new Coach(); Assert.IsFalse(c.On); c.Begin(); Stay(c, 20, 0, true); Assert.AreEqual(Coach.Step.Card, c.Now); Assert.AreEqual(0, c.Number);
            c.Card(true); Assert.AreEqual(Coach.Step.Paint, c.Now); Stay(c, 20, 0, true); Assert.AreEqual(Coach.Step.Paint, c.Now); Assert.IsFalse(c.Second);
            Stay(c, 1, 9, true, painting: true); Assert.IsFalse(c.Second, "not while the finger is down"); c.Lift(); Stay(c, .1, 9, true); Assert.AreEqual(Coach.Step.Paint, c.Now); Assert.IsTrue(c.Second, "there is gold for another line");
            c.Lift(); Stay(c, .1, 17, false); Assert.AreEqual(Coach.Step.Enemy, c.Now); Assert.IsFalse(c.Touch(), "a touch that comes too soon was meant for something else"); Stay(c, .5, 17, false); Assert.IsTrue(c.Touch()); Assert.AreEqual(Coach.Step.Go, c.Now); Stay(c, 60, 17, false); Assert.AreEqual(Coach.Step.Go, c.Now); Assert.AreEqual(3, c.Number); Assert.IsFalse(c.Done);
            c.Battle(.02, .02, false); Assert.IsTrue(c.Done); Assert.AreEqual(Coach.Step.Wait, c.Now); Assert.IsNull(c.Text); for (double t = 0; t < 1.3; t += .05) c.Battle(.05, t, false); Assert.AreEqual(Coach.Step.Speed, c.Now); c.SpeedPressed(); Assert.IsFalse(c.On);
        }

        [Test]
        public void ItFindsItsWayBack()
        {
            var c = new Coach(); c.Begin(); c.Card(false); Assert.AreEqual(Coach.Step.Card, c.Now); StringAssert.Contains("Рубаки", c.Text); c.Card(true); c.Lift(); Stay(c, .1, 1, true); StringAssert.Contains("дальше", c.Text); Assert.IsFalse(c.Second);
            c.Lift(); Stay(c, .1, 17, false); Stay(c, Coach.Look + .2, 17, false); Assert.AreEqual(Coach.Step.Go, c.Now, "the look at the enemy ends by itself"); Stay(c, .1, 0, true); Assert.AreEqual(Coach.Step.Paint, c.Now, "all were taken away"); Stay(c, .1, 0, true, first: false); Assert.AreEqual(Coach.Step.Card, c.Now);
            c.Stop(); Assert.IsFalse(c.On || c.Done, "left before the battle: it comes again"); c.Begin(); c.Skip(); Assert.IsTrue(c.Done); Assert.IsFalse(c.On);
            c.Begin(); c.Battle(.1, .1, false); for (double t = 0; t < 30; t += .05) c.Battle(.05, t, false); Assert.IsFalse(c.On, "it does not stay in the battle for ever");
        }

        [Test]
        public void TheSecondLineStandsWhereThereIsRoom()
        {
            Assert.AreEqual(4.1, Coach.Row(2, 9, null), 1e-9); Assert.AreEqual(5.3, Coach.Row(2, 9, new[] { 4.1, 4.0 }), 1e-9, "behind"); Assert.AreEqual(2 + .9, Coach.Row(2, 9, new[] { 8.0, 4.1 }), 1e-9, "before"); Assert.AreEqual(-5.3, Coach.Row(-2, -9, new[] { -4.1 }), 1e-9, "on the other side of the field too");
            double mid = Coach.Row(2, 9, new[] { 2.5, 8.7 }); Assert.That(mid, Is.InRange(5.0, 6.2));
        }

        [Test]
        public void TheWordsStandBesideAndNotOver()
        {
            var dice = new Random(4); int beside = 0; for (int i = 0; i < 4000; i++)
            {
                double W = 360 + dice.Next(500), H = 360 + dice.Next(500); var room = new Coach.Box(8, 100, W - 8, H - 60); double x = dice.NextDouble() * W * .8, y = dice.NextDouble() * H * .8; var keep = new Coach.Box(x, y, x + 30 + dice.Next(220), y + 30 + dice.Next(160)); double w = 90 + dice.Next(170), h = 40 + dice.Next(40);
                var (px, py) = Coach.Beside(keep, room, w, h); Assert.That(px, Is.InRange(room.L, Math.Max(room.L, room.R - w) + 1e-9)); Assert.That(py, Is.InRange(room.T, Math.Max(room.T, room.B - h) + 1e-9));
                double cx = (keep.L + keep.R) / 2; bool fits = cx > room.L && cx < room.R && (keep.T - 10 - h > room.T && keep.T - 10 <= room.B || keep.B + 10 + h < room.B && keep.B + 10 >= room.T); if (!fits) continue; beside++; Assert.IsFalse(new Coach.Box(px, py, px + w, py + h).Meets(keep), $"{i}");
            }
            Assert.Greater(beside, 1500); for (double t = 0; t < 5; t += .01) { var (at, clear, size) = Coach.Swipe(t); Assert.That(at, Is.InRange(0, 1)); Assert.That(clear, Is.InRange(0, 1)); Assert.That(size, Is.InRange(.8, 1)); }
        }
    }
}
