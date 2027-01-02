using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>What makes a battle and the menu lively: the lines over the field, the weather, the little armies behind the menu.</summary>
    public class LifeTests
    {
        static readonly GameData Data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
        static readonly Dictionary<string, Look> Looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json"));
        static List<Shout> Said(params (string text, double weight)[] l) => l.Select(s => new Shout(s.text, 0, s.weight)).ToList();

        [Test]
        public void AStrongerLineTakesThePlaceOfAWeakerOne()
        {
            var h = new Herald(); Assert.IsFalse(h.Speaking); var l = Said(("first", 1), ("second", 1)); h.Hear(l); Assert.AreEqual("first", h.Text); Assert.AreEqual(0, l.Count);
            h.Step(.5); h.Hear(Said(("weak", 1))); Assert.AreEqual("first", h.Text); h.Hear(Said(("strong", 3))); Assert.AreEqual("strong", h.Text);
            h.Step(1.35); h.Hear(Said(("weak", 1))); Assert.AreEqual("weak", h.Text, "after a while anyone may speak"); h.Step(Herald.Life); Assert.IsFalse(h.Speaking);
        }

        [Test]
        public void TheLineSpringsUpAndFades()
        {
            var h = new Herald(); h.Hear(Said(("x", 1))); double most = 0; Assert.Less(h.Clear01, .05); for (double t = 0; t < Herald.Life; t += .02) { most = Math.Max(most, h.Size); if (t > .4 && t < 1.2) { Assert.AreEqual(1, h.Size, .001); Assert.AreEqual(1, h.Clear01, .001); } h.Step(.02); }
            Assert.That(most, Is.InRange(1.05, 1.13));
        }

        [Test]
        public void ABattleTellsOfItsBrightMoments()
        {
            var b = new Battle(Data, 3) { Shouts = new List<Shout>() }; for (int i = 0; i < 6; i++) { b.Add(new Placement("brawler", 0, i - 2.5, 3)); b.Add(new Placement("brawler", 1, i - 2.5, -3)); b.Add(new Placement("shield", 0, i - 2.5, 5)); }
            for (int i = 0; i < 6000 && !(b.Over && b.Time > .1); i++) b.Tick(); var l = b.Shouts.Select(s => s.Text).ToList();
            Assert.AreEqual(1, l.Count(t => t == "Первая кровь!")); Assert.Contains("Последний враг!", l); Assert.AreEqual(1, l.Count(t => t == "Последний враг!"));
            var quiet = new Battle(Data, 3); quiet.Add(new Placement("brawler", 0, 0, 3)); quiet.Add(new Placement("brawler", 1, 0, -3)); for (int i = 0; i < 1200; i++) quiet.Tick(); Assert.IsNull(quiet.Shouts);
        }

        [Test]
        public void EveryPlaceHasItsWeather()
        {
            foreach (var look in Looks.Values)
            {
                var w = new Weather(); w.Set(look, null, 3, -2, true); Assert.That(w.Count, Is.InRange(20, Weather.Most), look.Id);
                for (int i = 0; i < 1800; i++) w.Step(1 / 30.0, 3 + i * .01, -2); w.Draw(3, 20, 24); Assert.Greater(w.Shape.Count, 60, look.Id);
                for (int i = 0; i < w.Shape.Count; i++)
                {
                    double x = w.Shape.Pos[i * 3], y = w.Shape.Pos[i * 3 + 1], z = w.Shape.Pos[i * 3 + 2]; Assert.That(y, Is.InRange(-3, 23), look.Id); Assert.That(Math.Abs(x), Is.LessThan(42), look.Id); Assert.That(Math.Abs(z), Is.LessThan(42), look.Id);
                }
                Assert.That(w.Shape.Index.Max(), Is.LessThan(w.Shape.Count)); Assert.Less(w.Shape.Triangles, 1600, look.Id);
            }
            var night = new Weather(); night.Set(Looks["dusk"], null, 0, 0); Assert.AreEqual(0, night.Birds); night.Set(Looks["meadow"], null, 0, 0); Assert.AreEqual(6, night.Birds);
            night.Clear(); Assert.AreEqual(0, night.Count + night.Birds);
        }

        [Test]
        public void TheMenuShowsTwoSmallArmiesForEveryLevel()
        {
            var levels = Level.FromJson(TestFiles.Read("Resources/BattleSim/levels.json"), Data).ToArray(); int seen = 0; var races = new HashSet<string>();
            for (int i = 0; i < levels.Length; i++)
            {
                if (levels[i].IsSandbox) continue; seen++; foreach (int turn in new[] { 0, i }) {
                var all = Diorama.Of(Data, Level.Cards(levels, i, Data), levels[i].Enemy, turn); if (turn == i && i > 60) races.Add(string.Join(",", all.Where(p => p.Team == 0).Select(p => p.Type).Distinct()));
                foreach (int t in new[] { 0, 1 }) { int n = all.Count(p => p.Team == t); Assert.That(n, Is.InRange(1, Diorama.Most + 2), $"level {i + 1}, side {t}"); }
                foreach (var p in all) { double r = Data.Unit(p.Type).Radius; Assert.That(Math.Abs(p.Z) + r, Is.LessThanOrEqualTo(Diorama.Far + .11)); Assert.That(Math.Abs(p.Z) - r, Is.GreaterThanOrEqualTo(Diorama.Near - .2)); Assert.AreEqual(p.Team == 0 ? 1 : -1, Math.Sign(p.Z)); Assert.That(Math.Abs(p.X), Is.LessThan(4.2)); }
                for (int m = 0; m < all.Count; m++) for (int k = 0; k < m; k++) { var p = all[m]; var q = all[k]; Assert.That(Math.Abs(p.Z - q.Z), Is.GreaterThan(.25), $"level {i + 1}: {p.Type} hides {q.Type}"); Assert.That(Math.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Z - q.Z) * (p.Z - q.Z)), Is.GreaterThan((Data.Unit(p.Type).Radius + Data.Unit(q.Type).Radius) * .95), $"level {i + 1}: {p.Type} stands in {q.Type}"); }
                }
            }
            Assert.Greater(seen, 80); Assert.That(races.Count, Is.GreaterThan(15), "late in the campaign always the same company stands there");
        }
    }
}
