using System;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>What a battle does to the grass (Core/Meadow.cs).</summary>
    public class MeadowTests
    {
        GameData data; Field island, was;

        [SetUp] public void Up() { data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); island = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json"))["island"]; was = Battle.Map; Battle.Map = island; }
        [TearDown] public void Down() { Battle.Map = was; }

        [Test]
        public void GrassStaysTroddenWhereTheyFought()
        {
            var b = new Battle(data, 3); for (int i = 0; i < 6; i++) { b.Add(new Placement("brawler", 0, i * 1.2 - 3, 5)); b.Add(new Placement("brawler", 1, i * 1.2 - 3, -5)); }
            var m = new Meadow(); Assert.That(m.Bare); m.Step(b, island, .02); Assert.That(m.Half, Is.InRange(15, 60));
            for (int i = 0; i < 480; i++) { b.Tick(); m.Step(b, island, Battle.Step); }
            var fallen = b.Fighters.First(f => f.Dead); Assert.That(m.At(fallen.X, fallen.Z).trod, Is.GreaterThan(.5), "under one who fell"); Assert.That(m.At(0, 14).trod, Is.EqualTo(0), "where nobody went"); Assert.That(m.At(fallen.X, fallen.Z).burnt, Is.EqualTo(0));
            Assert.That(m.New); Assert.That(m.Here(0, 14), Is.EqualTo(0)); var up = b.Fighters.First(f => !f.Dead); Assert.That(m.Here(up.X, up.Z), Is.GreaterThan(.6), "where he stands, what hides him opens"); for (int i = 0; i < Meadow.Side; i++) Assert.That(m.Map[i * 4] + m.Map[i * Meadow.Side * 4] + m.Map[i * 4 + 3], Is.EqualTo(0), "the rim of the map stays clean: the shader repeats it");
            m.Step(new Battle(data, 4), island, .02); Assert.That(m.Bare, "another battle, fresh grass");
        }

        [Test]
        public void WhatBurnsStaysBlackAndRimeThaws()
        {
            var b = new Battle(data, 3); b.Add(new Placement("brawler", 0, 0, 9)); b.Add(new Placement("brawler", 1, 0, -9)); var m = new Meadow(); m.Step(b, island, .2);
            m.Burn(8, 2, 1.5, 1); m.Freeze(-8, 2, 1.5, 1); m.Sear(0, 0, 0, 1, 6, .4, 1); Assert.That(m.At(8, 2).burnt, Is.GreaterThan(.9)); Assert.That(m.At(11, 2).burnt, Is.EqualTo(0)); Assert.That(m.At(-8, 2).rime, Is.GreaterThan(.9));
            for (double r = 1.5; r < 5.5; r += .5) Assert.That(m.At(r, 0).burnt, Is.GreaterThan(.5), $"the fan has no holes, {r} m out"); Assert.That(m.At(-3, 0).burnt, Is.EqualTo(0));
            for (int i = 0; i < 200; i++) m.Step(b, island, .1); Assert.That(m.At(8, 2).burnt, Is.GreaterThan(.9)); Assert.That(m.At(-8, 2).rime, Is.LessThan(.1));
        }

        [Test]
        public void ABlastBurnsTheGrassUnderIt()
        {
            var b = new Battle(data, 3); for (int i = 0; i < 3; i++) { b.Add(new Placement("bomber", 0, i * 2 - 2, 4)); b.Add(new Placement("brawler", 1, i * 2 - 2, -4)); }
            var m = new Meadow(); var fx = new Effects { Meadow = m }; m.Step(b, island, .2); for (int i = 0; i < 420 && (i < 5 || !b.Over); i++) { b.Tick(); fx.Step(b, Battle.Step); fx.Draw(0, 14, 16); m.Step(b, island, Battle.Step); }
            Assert.That(Enumerable.Range(0, Meadow.Side * Meadow.Side).Count(i => m.Map[i * 4 + 1] > 120), Is.InRange(6, 900));
        }
    }
}
