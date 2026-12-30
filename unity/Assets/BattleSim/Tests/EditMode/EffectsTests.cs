using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class EffectsTests
    {
        static Battle Fight(GameData data, uint seed, string[] blue, string[] red)
        {
            var b = new Battle(data, seed);
            for (int i = 0; i < blue.Length; i++) b.Add(new Placement(blue[i], 0, (i % 6 - 2.5) * 1.6, 4 + i / 6 * 1.8)); for (int i = 0; i < red.Length; i++) b.Add(new Placement(red[i], 1, (i % 6 - 2.5) * 1.6, -4 - i / 6 * 1.8));
            return b;
        }

        [Test]
        public void WatchingChangesNothingAndStaysLight()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var ids = data.Order.ToList(); int most = 0, seen = 0, tris = 0;
            for (int g = 0; g < 12; g++) // every fighter comes on at least once
            {
                var blue = ids.Skip(g * 7).Take(7).Concat(new[] { "healer", "archer", "bomber" }).ToArray(); var red = ids.Skip(84 + g * 7).Take(7).Concat(new[] { "catapult", "spitter", "hammer" }).ToArray();
                var a = Fight(data, (uint)g + 1, blue, red); var b = Fight(data, (uint)g + 1, blue, red); var fx = new Effects();
                for (int i = 0; i < 60 * 14 && !(a.Over && a.Time > .1); i++)
                {
                    a.Tick(); b.Tick(); if (i % 2 == 0) { fx.Step(b, Battle.Step * 2); fx.Draw(3, 12, 20); }
                    most = Math.Max(most, fx.Count); seen += fx.Count; Assert.That(fx.Shape.Pos.All(v => !float.IsNaN(v) && Math.Abs(v) < 200), Is.True); Assert.That(fx.Shape.Index.All(k => k < fx.Shape.Count), Is.True); if (i % 2 == 0) tris = Math.Max(tris, fx.Shape.Index.Count / 3);
                }
                Assert.That(b.Fighters.Select(f => (f.Def.Id, f.X, f.Z, f.Hp)).SequenceEqual(a.Fighters.Select(f => (f.Def.Id, f.X, f.Z, f.Hp))), Is.True, "the battle went another way");
            }
            Assert.That(tris, Is.LessThan(16000)); Assert.That(most, Is.InRange(60, Effects.Most)); Assert.That(seen, Is.GreaterThan(5000));
        }

        [Test]
        public void EveryArtIsSeen()
        {
            // the battle notes what is to be seen, and Effects knows how to draw every name it uses
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var code = TestFiles.Read("Core/Battle.cs");
            var names = System.Text.RegularExpressions.Regex.Matches(code, "Show\\(\"(\\w+)\"").Cast<System.Text.RegularExpressions.Match>().Select(m => m.Groups[1].Value).Distinct().ToList(); Assert.That(names.Count, Is.GreaterThan(30));
            foreach (var n in names)
            {
                var b = new Battle(data, 1); b.Add(new Placement("brawler", 0, 0, 9)); b.Flares = new List<Battle.Flare> { new Battle.Flare(n, 0, 0, 0, 1.5, 0, 1.6) }; var fx = new Effects(); int most = 0;
                for (int i = 0; i < 40; i++) { fx.Step(b, 1 / 60.0); most = Math.Max(most, fx.Count); }
                Assert.That(b.Flares, Is.Empty); Assert.That(most, Is.GreaterThan(2), n);
            }
        }
    }
}
