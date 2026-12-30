using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class ConjuredTests
    {
        static void Sound(Shape s, string what)
        {
            for (int i = 0; i < s.Count * 3; i++) if (float.IsNaN(s.Pos[i]) || Math.Abs(s.Pos[i]) > 400 || float.IsNaN(s.Normal[i])) Assert.Fail(what + ": a corner is nowhere"); foreach (int i in s.Index) if (i < 0 || i >= s.Count) Assert.Fail(what + ": a triangle has no corner");
        }
        /// <summary>Two of each fighter of one people against two of each of the next.</summary>
        static Battle Fight(GameData data, uint seed, int race)
        {
            var b = new Battle(data, seed); for (int t = 0; t < 2; t++)
            {
                var ids = data.FightersOf(data.Races[(race + t) % data.Races.Count].Id).Take(12).ToList(); int n = ids.Count * 2;
                for (int i = 0; i < n; i++) b.Add(new Placement(ids[i % ids.Count].Id, t, (i % 8 - 3.5) * 1.5, (t == 0 ? 1 : -1) * (5 + i / 8 * 1.7)));
            }
            return b;
        }

        [Test]
        public void WhateverIsThrownOrConjuredIsDrawnAndTheBattleIsLeftAlone()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var draw = new Conjured(PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes"))));
            var known = new HashSet<string> { "arrow", "dart", "seed", "shard", "ice", "axe", "boulder", "hive", "spore", "net", "trap", "glob", "fire" }; var flown = new HashSet<string>(); int most = 0, frames = 0; string where = ""; var clock = new Stopwatch();
            for (int race = 0; race < data.Races.Count; race++)
            {
                var way = new List<(string, double, double, double)>[2]; string who = data.Races[race].Id;
                for (int watched = 0; watched < 2; watched++) // the same battle twice, one after the other, the second one watched
                {
                    var b = Fight(data, 11, race);
                    for (int i = 0; i < 60 * 18 && !(b.Over && b.Time > .1); i++)
                    {
                        b.Tick(); foreach (var a in b.Arrows) flown.Add(a.Kind); if (watched == 0 || i % 3 != 0) continue;
                        clock.Start(); draw.Draw(b, 20 + b.Time, 3, 9, 14); clock.Stop(); frames++; int n = draw.Solid.Triangles + draw.Light.Triangles; if (n > most) { most = n; where = who + " at " + b.Time.ToString("f1"); } if (i % 21 == 0) { Sound(draw.Solid, who); Sound(draw.Light, who); }
                    }
                    way[watched] = b.Fighters.Select(u => (u.Def.Id, u.X, u.Z, u.Hp)).ToList();
                }
                Assert.That(way[1].SequenceEqual(way[0]), Is.True, who + ": the battle went another way");
            }
            TestContext.WriteLine($"{frames} frames, {clock.Elapsed.TotalMilliseconds / frames:f3} ms each; most triangles {most} ({where}); flown: {string.Join(" ", flown)}");
            Assert.That(flown, Is.SubsetOf(known), "something flies that has no look of its own"); Assert.That(flown.Count, Is.GreaterThan(9)); Assert.That(most, Is.LessThan(30000), where);
            draw.Clear(); Assert.That(draw.Solid.Count + draw.Light.Count, Is.Zero);
        }
    }
}
