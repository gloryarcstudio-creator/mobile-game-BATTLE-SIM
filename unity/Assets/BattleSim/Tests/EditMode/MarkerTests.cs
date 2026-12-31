using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>What is drawn on the ground while fighters are placed.</summary>
    public class MarkerTests
    {
        static readonly (double, double, double)[] foes = { (0, -4, .4), (0, -14, .4) };
        static Marker At(Marker.Is what, double range) { var m = new Marker(); m.Point(0, 7, .4, what, range, 0, 0x3b7be8); for (int i = 0; i < 30; i++) { m.Point(0, 7, .4, what, range, 0, 0x3b7be8); m.Step(1 / 60.0); } return m; }
        static int Drawn(Marker m, IReadOnlyList<(double, double, double)> foes) { m.Draw(null, 0, foes); return m.Shape.Triangles; }

        [Test]
        public void AShootersReachMarksWhomHeReaches()
        {
            var m = At(Marker.Is.Ok, 13); int none = Drawn(m, null), one = Drawn(m, foes), near = Drawn(m, foes.Take(1).ToList()), far = Drawn(m, foes.Skip(1).ToList());
            Assert.That(one, Is.GreaterThan(none)); Assert.That(near, Is.EqualTo(one)); Assert.That(far, Is.EqualTo(none)); // 11 m away and 21 m away, he shoots 13 m
            var close = At(Marker.Is.Ok, 1.2); Assert.That(Drawn(close, foes), Is.LessThan(none)); // who strikes from near has no reach drawn
            var bad = At(Marker.Is.Bad, 13); Assert.That(Drawn(bad, foes), Is.EqualTo(Drawn(bad, null)));
        }

        [Test]
        public void TheMarkLingersAndGoes()
        {
            var m = At(Marker.Is.Ok, 13); m.Lift(); for (int i = 0; i < 30; i++) m.Step(1 / 60.0); Assert.That(m.On); for (int i = 0; i < 90; i++) m.Step(1 / 60.0); Assert.That(m.On, Is.False); Assert.That(Drawn(m, foes), Is.EqualTo(0));
            m.Draw(new Zone(-12, 12, 3, 15), 0x5b8cf0, null); Assert.That(m.Shape.Triangles, Is.InRange(50, 400));
            for (int i = 0; i < m.Shape.Count; i++) Assert.That(m.Shape.Pos[i * 3 + 2], Is.InRange(2.99f, 15.01f));
        }

        [Test]
        public void ALineIsHeldAsLongAsTheOrder()
        {
            var m = new Marker(); object one = new object(), two = new object(); void Go(int n, params object[] who) { for (int i = 0; i < n; i++) { foreach (var w in who) m.Guard(w, w == one ? 0 : 3, 7, .4, Math.PI, 0x3b7be8); m.Step(1 / 60.0); } }
            Go(30, one, two); int both = Drawn(m, null); Assert.That(both, Is.GreaterThan(0)); for (int i = 0; i < m.Shape.Count; i++) Assert.That(m.Shape.Pos[i * 3 + 2], Is.LessThan(7)); // before their feet, towards the foe
            Go(60, one); Assert.That(Drawn(m, null), Is.EqualTo(both / 2)); Go(60); Assert.That(Drawn(m, null), Is.EqualTo(0)); Assert.That(m.Any, Is.False);
            for (int i = 0; i < 30; i++) { m.Guard(one, 0, 7, .4, Math.PI, 0x3b7be8); m.Veteran(one, 0, 7, .4, Math.PI, 1.2); m.Step(1 / 60.0); } Assert.That(Drawn(m, null), Is.GreaterThan(both / 2)); for (int i = 0; i < 60; i++) m.Step(1 / 60.0); // both at once about the same man
            Assert.That(new[] { 1, 1.1, 1.2, 1.3, 2.5 }.Select(Marker.Studs), Is.EqualTo(new[] { 0, 1, 2, 3, 3 }));
            m.Follow(1, 1, .4, 0xffffff); m.Step(1 / 60.0); Assert.That(m.Any); for (int i = 0; i < 60; i++) m.Step(1 / 60.0); Assert.That(m.Any, Is.False);
        }

        [Test]
        public void ReachIsShorterInFogAndLongerFromAHill()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var maps = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var was = Battle.Map; UnitDef archer = data.Unit("archer"), shield = data.Unit("shield");
            try
            {
                Battle.Map = maps["island"]; Assert.That(Battle.Reach(archer, 0, 7), Is.EqualTo(archer.Range));
                Battle.Map = maps.Values.First(f => f.Fog); Assert.That(Battle.Reach(archer, 0, 7), Is.EqualTo(Field.FogSee)); Assert.That(Battle.Reach(shield, 0, 7), Is.EqualTo(shield.Range));
                Battle.Map = maps.Values.First(f => f.Hills.Length > 0); var h = Battle.Map.Hills[0]; Assert.That(Battle.Reach(archer, h.x, h.z), Is.GreaterThan(archer.Range)); Assert.That(Battle.Reach(shield, h.x, h.z), Is.EqualTo(shield.Range));
            }
            finally { Battle.Map = was; }
        }
    }
}
