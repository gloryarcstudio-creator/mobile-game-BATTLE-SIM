using System;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class MusterTests
    {
        /// <summary>On every field the victors come together on firm ground, nobody inside another, and all are there in time for the result.</summary>
        [Test]
        public void TheVictorsRunTogether()
        {
            var bad = new System.Collections.Generic.List<string>(); double closer = 0; int all = 0; var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var before = Battle.Map;
            try
            {
                foreach (var map in Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")).Values)
                {
                    Battle.Map = map; var b = new Battle(data, 3); var army = new[] { "brawler", "archer", "healer", "goblin", "colossus", "rider", "axer", "imp" };
                    for (int i = 0; i < 24; i++) { double a = i * 2.4, r = 2.6 * Math.Sqrt(i); double x = r * Math.Cos(a), z = 7 + r * Math.Sin(a); if (Battle.OnGround(x, z)) b.Add(new Placement(army[i % army.Length], 0, x, z)); }
                    b.Tick(); if (b.Alive(0).Count < 6) continue; b.Decide(); b.Peace = true; var dry = b.Alive(0).ToDictionary(f => f, f => Battle.OnGround(f.X, f.Z)); double Spread() { var u = b.Alive(0); double x = u.Average(f => f.X), z = u.Average(f => f.Z); return u.Max(f => Math.Sqrt((f.X - x) * (f.X - x) + (f.Z - z) * (f.Z - z))); }
                    double was = Spread(), leap = 0; var m = new Muster(b, 0, 12, 20); for (int i = 0; i < 270; i++) { var at = b.Alive(0).Select(f => (f, f.X, f.Z)).ToList(); m.Step(1 / 60.0); b.Tick(); leap = Math.Max(leap, at.Max(q => Math.Abs(q.f.X - q.X) + Math.Abs(q.f.Z - q.Z))); }
                    all++; closer += Spread() / was; if (leap > .5) bad.Add($"{map.Id}: a leap of {leap:0.00}"); foreach (var f in b.Alive(0)) { if (dry.TryGetValue(f, out var was0) && was0 && !Battle.OnGround(f.X, f.Z)) bad.Add($"{map.Id}: {f.Def.Id} stands in the water"); if (m.Running(f)) bad.Add($"{map.Id}: {f.Def.Id} still runs"); }
                }
            }
            finally { Battle.Map = before; }
            TestContext.WriteLine($"{all} fields, spread {closer / all:0.00} of what it was"); Assert.That(all, Is.GreaterThan(30)); Assert.That(closer / all, Is.LessThan(.8), "they do not come together"); Assert.That(bad, Is.Empty);
        }

        /// <summary>The victors get one banner, the beaten a torn flag; a draw leaves two torn flags. They stand on dry ground and fall from the sky without a hole in the mesh.</summary>
        [Test]
        public void FlagsMarkTheEndOfABattle()
        {
            var bad = new System.Collections.Generic.List<string>(); var before = Battle.Map; var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var kit = PropData.Read(System.IO.File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes"))); int banners = 0, rags = 0, all = 0;
            try
            {
                foreach (var map in Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")).Values)
                {
                    Battle.Map = map; var b = new Battle(data, 3); for (int i = 0; i < 6; i++) { if (Battle.OnGround(i * 1.2 - 3, 9)) b.Add(new Placement("brawler", 0, i * 1.2 - 3, 9)); if (Battle.OnGround(i * 1.2 - 3, 7)) b.Add(new Placement("archer", 1, i * 1.2 - 3, 7)); }
                    for (int i = 0; i < 60 * 60 && (i < 5 || !b.Over); i++) b.Tick(); int won = b.Verdict(); all++;
                    foreach (int side in new[] { won, -1 })
                    {
                        var m = new Muster(b, side, 12, 20); if (m.Flags.Count(f => !f.Torn) > (side < 0 ? 0 : 1)) bad.Add($"{map.Id}: too many banners"); if (side >= 0) { banners += m.Flags.Count(f => !f.Torn); rags += m.Flags.Count(f => f.Torn); }
                        foreach (var f in m.Flags) { if (!Battle.OnGround(f.X, f.Z)) bad.Add($"{map.Id}: a flag in the water"); if (f.Torn && f.Team == side) bad.Add($"{map.Id}: the victors' flag is torn"); }
                        var draw = new Conjured(kit) { End = m }; for (int i = 0; i < 200; i++) { m.Step(1 / 60.0); if (i % 20 == 0) { draw.Draw(b, i / 60.0, 12, 9, 20); draw.End = m; if (draw.Solid.Pos.Any(float.IsNaN) || draw.Solid.Normal.Any(float.IsNaN)) bad.Add($"{map.Id}: a hole at {i}"); } }
                    }
                }
            }
            finally { Battle.Map = before; }
            TestContext.WriteLine($"{all} fields: {banners} banners, {rags} torn flags"); Assert.That(bad, Is.Empty); Assert.That(banners, Is.GreaterThan(all * .9)); Assert.That(rags, Is.GreaterThan(all / 2));
        }
    }
}
