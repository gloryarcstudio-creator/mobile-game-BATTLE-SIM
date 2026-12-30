using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>The course of a battle on the screen: speeds, pause, the slow end, who has won, the same battle once more, and what is thrown for the winner.</summary>
    public sealed class PaceTests
    {
        static readonly GameData Data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
        static List<Placement> Rows(params (string id, int team, int n)[] who)
        {
            var all = new List<Placement>(); foreach (var (id, team, n) in who) for (int i = 0; i < n; i++) all.Add(new Placement(id, team, (i % 6 - 2.5) * 1.3, (team == 0 ? 1 : -1) * (4 + i / 6 * 1.4 + all.Count(p => p.Team == team) / 6)));
            return all;
        }
        static Battle Of(uint seed, IEnumerable<Placement> who) { var b = new Battle(Data, seed); foreach (var p in who) b.Add(p); return b; }
        static string State(Battle b) => string.Join(";", b.Fighters.Select(u => $"{u.Def.Id},{u.Team},{u.X:R},{u.Y:R},{u.Z:R},{u.Hp:R},{u.Kills}"));

        [Test]
        public void SpeedsGoRoundAndTheCloseLookIsForOneBattle()
        {
            var p = new Pace(); var seen = new List<double>(); for (int i = 0; i < 5; i++) { seen.Add(p.Speed); p.Next(); } Assert.That(seen, Is.EqualTo(new[] { 1, 2, 3, .4, 1 }));
            p = new Pace(); p.Next(); p.Next(); p.Begin(); Assert.That(p.Speed, Is.EqualTo(3)); p.Next(); Assert.That(p.Speed, Is.EqualTo(.4)); p.Begin(); Assert.That(p.Speed, Is.EqualTo(1));
        }

        [Test]
        public void ThePauseTheBlowAndTheEndHoldTheBattleBack()
        {
            var b = Of(1, Rows(("brawler", 0, 1), ("brawler", 1, 1))); var p = new Pace(); p.Begin(); p.Next(); Assert.That(p.Pass(.02, b), Is.EqualTo(.04).Within(1e-9));
            p.Paused = true; Assert.That(p.Pass(.02, b), Is.Zero); Assert.That(p.Rate, Is.Zero); p.Paused = false;
            b.Halt = .05; double slow = p.Pass(.02, b) + p.Pass(.02, b); Assert.That(b.Halt, Is.Zero); Assert.That(slow, Is.LessThan(.01)); p.Pass(.02, b); Assert.That(p.Pass(.02, b), Is.EqualTo(.04).Within(1e-9), "a breath is short");
            p.Decide(); double wall = 0, own = 0; while (!p.Done) { own += p.Pass(.01, b); wall += .01; } Assert.That(wall, Is.EqualTo(Pace.Finale).Within(.03)); Assert.That(own, Is.EqualTo(Pace.Finale * Pace.Slow).Within(.02)); Assert.That(p.Pass(.01, b), Is.EqualTo(.01).Within(1e-9));
            p.Begin(); Assert.That(p.Decided || p.Done, Is.False); p.Finish(); Assert.That(p.Done);
        }

        [Test]
        public void ABattleAlwaysEndsAndSomeoneIsNamed()
        {
            var b = Of(3, Rows(("brawler", 0, 3), ("healer", 1, 2))); b.Tick(); while (!b.Finished) b.Tick(); Assert.That(b.Time, Is.LessThan(1)); Assert.That(b.Verdict(), Is.Zero, "healers alone hold nothing"); Assert.That(b.Standing(1).n, Is.EqualTo(2));
            var still = Of(3, Rows(("brawler", 0, 3), ("brawler", 1, 2))); still.Peace = true; int n = 0; while (!still.Finished && n++ < 60 * 200) still.Tick(); // nobody strikes: the time runs out
            Assert.That(still.Time, Is.EqualTo(Battle.Longest).Within(.1)); Assert.That(still.Verdict(), Is.Zero, "more of them are left"); var even = Of(3, Rows(("brawler", 0, 3), ("brawler", 1, 3))); even.Peace = true; while (!even.Finished) even.Tick(); Assert.That(even.Verdict(), Is.EqualTo(-1));
        }

        [Test]
        public void TheSameBattleGoesTheSameWayAgain()
        {
            var ids = Data.Order.Where(k => Battle.IsSupported(Data.Unit(k))).ToArray(); var dice = new Random(5); for (int k = 0; k < 24; k++)
            {
                var who = Rows(Enumerable.Range(0, 8).Select(i => (k < 2 && i == 0 ? "firetail" : ids[dice.Next(ids.Length)], i % 2, 2)).ToArray()); uint seed = (uint)(100 + k); var a = Of(seed, who); var b = Of(seed, who); b.Cues = new List<string>(); b.Shouts = new List<Shout>(); // seen, not only reckoned
                for (int i = 0; i < 60 * 40 && !a.Finished; i++) { a.Tick(); b.Tick(); b.Halt = 0; } Assert.That(State(b), Is.EqualTo(State(a))); Assert.That(b.Verdict(), Is.EqualTo(a.Verdict()));
            }
        }

        [Test]
        public void AfterTheEndNobodyIsHurt()
        {
            var ids = Data.Order.Where(k => Battle.IsSupported(Data.Unit(k))).ToArray(); var dice = new Random(8); for (int k = 0; k < 40; k++)
            {
                var b = Of((uint)k, Rows(Enumerable.Range(0, 8).Select(i => (ids[dice.Next(ids.Length)], i % 2, 2)).ToArray())); while (!b.Finished) b.Tick(); int won = b.Verdict(); b.Decide(); b.Peace = true; var hp = b.Fighters.Where(u => !u.Dead && !u.Def.Has("decoy")).ToDictionary(u => u, u => u.Hp);
                for (int i = 0; i < 180; i++) b.Tick(); foreach (var p in hp) if (p.Key.Y > -.5) Assert.That(p.Key.Dead || p.Key.Hp < p.Value - 1e-9, Is.False, $"{p.Key.Def.Id} in battle {k}"); if (won >= 0) Assert.That(b.Fighters.Any(u => u.Team == won && !u.Dead), $"battle {k}");
            }
        }

        [Test]
        public void WhatIsThrownFallsAndIsGone()
        {
            foreach (var f in Shop.Effects)
            {
                var c = new Confetti(); c.Burst(f.Id, 0x3d6fd6, 3, 1, 0); int most = 0; double high = 0; for (int i = 0; c.Falling && i < 60 * 10; i++) { c.Step(1 / 60.0); c.Draw(10, -4); most = Math.Max(most, c.Shape.Count); for (int j = 0; j < c.Shape.Count; j++) { float y = c.Shape.Pos[j * 3 + 1]; Assert.That(float.IsNaN(y), Is.False); high = Math.Max(high, y); Assert.That(y, Is.GreaterThan(-.4f)); } Assert.That(c.Shape.Index.All(k => k >= 0 && k < c.Shape.Count)); }
                Assert.That(most, Is.GreaterThan(Confetti.Most * 3), f.Id); Assert.That(high, Is.InRange(3, 20), f.Id); Assert.That(c.Falling, Is.False); Assert.That(c.Shape.Count, Is.Zero, f.Id);
            }
        }
    }
}
