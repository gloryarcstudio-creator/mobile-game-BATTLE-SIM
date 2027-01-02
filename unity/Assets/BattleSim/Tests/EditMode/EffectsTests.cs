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
                    most = Math.Max(most, fx.Count); seen += fx.Count; foreach (var s in new[] { fx.Shape, fx.Mist }) { Assert.That(s.Pos.All(v => !float.IsNaN(v) && Math.Abs(v) < 200), Is.True); Assert.That(s.Index.All(k => k < s.Count), Is.True); } if (i % 2 == 0) tris = Math.Max(tris, fx.Shape.Triangles + fx.Mist.Triangles);
                }
                Assert.That(b.Fighters.Select(f => (f.Def.Id, f.X, f.Z, f.Hp)).SequenceEqual(a.Fighters.Select(f => (f.Def.Id, f.X, f.Z, f.Hp))), Is.True, "the battle went another way");
            }
            TestContext.WriteLine(tris + " triangles, " + most + " bits"); Assert.That(tris, Is.LessThan(16000)); Assert.That(most, Is.InRange(60, Effects.Most)); Assert.That(seen, Is.GreaterThan(5000));
        }

        [TestCase("brawler", true)]
        [TestCase("bear", true)]
        [TestCase("treant", true)]
        [TestCase("knight", false)]
        [TestCase("skeleton", false)]
        [TestCase("ghost", false)]
        public void ArrowsStickInWhatIsSoft(string id, bool soft)
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var b = Fight(data, 5, Enumerable.Repeat("archer", 8).ToArray(), new[] { id, id }); var fx = new Effects(); int most = 0, ground = 0; double oldest = 0;
            foreach (var f in b.Fighters) if (f.Team == 1) f.Hp = f.MaxHp = 1e6;
            for (int i = 0; i < 60 * 9; i++)
            {
                b.Tick(); fx.Step(b, Battle.Step); Assert.That(fx.Shafts.Count, Is.LessThanOrEqualTo(Effects.MostShafts)); foreach (var s in fx.Shafts) oldest = Math.Max(oldest, s.Age);
                foreach (var g in fx.Shafts.Where(s => s.In != null).GroupBy(s => s.In)) { most = Math.Max(most, g.Count()); Assert.That(g.Key.Def.Id, Is.EqualTo(id)); Assert.That(g.All(s => s.Team == 0 && s.Y > .2), Is.True); }
                ground = Math.Max(ground, fx.Shafts.Count(s => s.In == null));
            }
            TestContext.WriteLine(id + ": " + most + " in one, " + ground + " in the ground, " + oldest.ToString("0.0") + " s"); if (soft) Assert.That(most, Is.InRange(2, Effects.MostInOne)); else Assert.That(most, Is.EqualTo(0)); Assert.That(oldest, Is.LessThan(9.1));
            foreach (var f in b.Fighters) f.Dead = true; for (int i = 0; i < 40; i++) fx.Step(b, Battle.Step); Assert.That(fx.Shafts.Count(s => s.In != null), Is.EqualTo(0), "none is left hanging over the fallen");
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

        /// <summary>Round the heap of a great worm the sand thins out into the grass, follows him and stops at the edge of the island.</summary>
        [Test]
        public void SandThinsOutRoundTheWorm()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var b = new Battle(data, 3); b.Add(new Placement("sandworm", 0, 0, 6)); b.Add(new Placement("treant", 1, 0, -8)); var fx = new Effects(); var f = b.Fighters[0]; b.Tick(); fx.Step(b, Battle.Step);
            for (int k = 0; k < 90; k++) { b.Tick(); fx.Step(b, Battle.Step); } fx.Draw(0, 12, 20); double cx = f.X - 2.5 * Math.Sin(f.Face), cz = f.Z - 2.5 * Math.Cos(f.Face); int thick = 0, clear = 0; double near = 0;
            for (int i = 0; i < fx.Mist.Count; i++) { if (fx.Mist.Kind[i] % 16 != 8) continue; double x = fx.Mist.Pos[i * 3] - cx, z = fx.Mist.Pos[i * 3 + 2] - cz, r = Math.Sqrt(x * x + z * z), q = fx.Mist.Colour[i * 4 + 3] / 255.0; if (r < 1.9 && q > .9) { thick++; near = Math.Max(near, r); } if (r > 2.4 && r < 4 && q < .01) clear++; }
            Assert.That(thick, Is.GreaterThan(60)); Assert.That(clear, Is.GreaterThanOrEqualTo(25)); f.Hp = 0; f.Dead = true; fx.Step(b, Battle.Step); fx.Draw(0, 12, 20); int left = 0; for (int i = 0; i < fx.Mist.Count; i++) if (fx.Mist.Kind[i] % 16 == 8 && fx.Mist.Colour[i * 4 + 3] > 230 && Math.Abs(fx.Mist.Pos[i * 3] - cx) < 1.5 && Math.Abs(fx.Mist.Pos[i * 3 + 2] - cz) < 1.5) left++; Assert.That(left, Is.LessThan(thick / 2));
        }

        /// <summary>A giant's blow breaks the ground: ice shows under the snow, fire in the cracks of a volcano, earth under the grass.</summary>
        [Test]
        public void BrokenGroundShowsWhatLiesBeneath()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json"));
            foreach (var (look, ice, fire) in new[] { ("glacier", true, false), ("volcano", false, true), ("meadow", false, false) })
            {
                var b = new Battle(data, 3); b.Add(new Placement("titan", 0, 0, 2)); b.Add(new Placement("treant", 1, 0, -2)); var fx = new Effects(); fx.Ground(looks[look], null); int shards = 0, hot = 0, most = 0;
                for (int k = 0; k < 420 && !b.Over || k == 0; k++)
                {
                    b.Tick(); fx.Step(b, Battle.Step); if (k % 6 != 0) continue; fx.Draw(0, 12, 20); int i6 = 0, i2 = 0; for (int i = 0; i < fx.Shape.Count; i++) { double y = fx.Shape.Pos[i * 3 + 1]; int kind = fx.Shape.Kind[i] % 16; if (kind == 6 && y < .5) i6++; if (kind == 2 && y < .04) i2++; }
                    shards = Math.Max(shards, i6); hot = Math.Max(hot, i2); most = Math.Max(most, fx.Shape.Triangles);
                }
                Assert.That(shards > 20, Is.EqualTo(ice), look + " ice " + shards); Assert.That(hot > 40, Is.EqualTo(fire), look + " fire " + hot); Assert.That(most, Is.LessThan(16000));
            }
            Assert.That(looks.Values.Select(Effects.SoilOf).Distinct().Count(), Is.GreaterThan(9));
        }

        /// <summary>What flies off a struck fighter has the colour of his own hide, not one colour for the whole race.</summary>
        [Test]
        public void ScalesAndSporesAreOfHisOwnColour()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var seen = new HashSet<int>();
            foreach (var (id, hue) in new[] { ("varan", 0xc09a52), ("snaketooth", 0x7a62a8), ("spike", 0x7f9440), ("flamepriest", 0x83407c), ("firetail", 0xd2582a), ("amanita", 0xe0543a), ("dizzycap", 0x9a66b8), ("spire", 0x14994e), ("shard", 0xe2409a) })
            {
                var b = new Battle(data, 3); b.Add(new Placement(id, 0, 0, 2)); b.Add(new Placement("brawler", 1, 0, -6)); var fx = new Effects(); b.Tick(); fx.Step(b, Battle.Step); var f = b.Fighters.First(q => q.Def.Id == id); f.Hp = 0; f.Dead = true; int own = 0;
                for (int k = 0; k < 20; k++)
                {
                    b.Tick(); fx.Step(b, Battle.Step); fx.Draw(0, 8, 14); var c = fx.Shape.Colour;
                    for (int i = 0; i < fx.Shape.Count; i++) if (Math.Abs(c[i * 4] - (hue >> 16)) + Math.Abs(c[i * 4 + 1] - (hue >> 8 & 255)) + Math.Abs(c[i * 4 + 2] - (hue & 255)) < 8) own++;
                }
                Assert.That(own, Is.GreaterThan(20), id + " " + own); Assert.That(seen.Add(hue), id);
            }
        }

        /// <summary>A wave that rolls over the land: clear at its ends and where it drags over the ground, white along the lip, the lip hanging over its hollow face; gone unless it is said anew.</summary>
        [Test]
        public void AWaveCurlsOver()
        {
            foreach (double age in new[] { .05, .2, .33 })
            {
                var fx = new Effects(); fx.Surf(2, 3, 0, 1, 1.8, 1.2, 2.5, 1, age); Assert.That(fx.Blowing); fx.Draw(0, 8, 14); var m = fx.Mist; double high = 0, lip = -9, root = 9, wide = 0; int clear = 0, white = 0;
                for (int i = 0; i < m.Count; i++)
                {
                    double x = m.Pos[i * 3] - 2, y = m.Pos[i * 3 + 1], z = m.Pos[i * 3 + 2] - 3, thick = m.Colour[i * 4 + 3] / 255.0; high = Math.Max(high, y); wide = Math.Max(wide, Math.Abs(x)); if (Math.Abs(x) > 1.79) Assert.That(thick, Is.LessThan(.01), "its ends are not cut off"); if (thick < .01) clear++; if (m.Colour[i * 4] > 235 && thick > .8) white++; Assert.That(y, Is.GreaterThan(0));
                    if (Math.Abs(x) < .3) { if (y > .85) lip = Math.Max(lip, z); else if (y > .2 && y < .4 && z > -.3) root = Math.Min(root, z); }
                }
                Assert.That(high, Is.InRange(.9, 1.5)); Assert.That(wide, Is.InRange(1.7, 1.9)); Assert.That(lip, Is.GreaterThan(root + .1), "the lip hangs over"); Assert.That(clear, Is.GreaterThan(30)); Assert.That(white, Is.GreaterThan(20)); Assert.That(m.Triangles, Is.LessThan(700)); fx.Draw(0, 8, 14); Assert.That(fx.Mist.Triangles, Is.Zero, "it must be said anew");
            }
        }

        /// <summary>What flies off a fighter is of his own colours: no brown tufts from a grey mammoth.</summary>
        [Test]
        public void WhatFliesOffIsOfTheFightersOwnColour()
        {
            foreach (var q in Effects.Hues)
            {
                string path = TestFiles.PathOf("Resources/BattleSim/models/" + q.Key + ".bytes"); if (q.Key == "pinata" || !System.IO.File.Exists(path)) continue; // her sweets are of every colour
                var m = ModelData.Read(System.IO.File.ReadAllBytes(path)).Fine; var much = new Dictionary<int, int>(); for (int v = 0; v < m.Count; v++) { var p = m.Palette[m.Colour[v]]; int c = p[0] << 16 | p[1] << 8 | p[2]; much.TryGetValue(c, out int n); much[c] = n + 1; }
                foreach (int h in q.Value) Assert.That(much.Where(c => c.Value > m.Count * .01).Min(c => Math.Abs((c.Key >> 16) - (h >> 16)) + Math.Abs((c.Key >> 8 & 255) - (h >> 8 & 255)) + Math.Abs((c.Key & 255) - (h & 255))), Is.LessThan(75), $"{q.Key}: 0x{h:x6}");
            }
        }

        /// <summary>A roar, a howl, a dare, a screech and a bell run along the ground, where they hide no one; higher up there are only short arcs near him who cries.</summary>
        [Test]
        public void CriesRunUnderTheFeetAndNotOverTheHeads()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
            foreach (var n in new[] { "roar", "howl", "dare", "chime", "hush" })
            {
                var b = new Battle(data, 1); b.Add(new Placement("brawler", 0, 30, 30)); b.Flares = new List<Battle.Flare> { new Battle.Flare(n, 0, 0, 0, 5, 0, 1.6) }; var fx = new Effects(); int high = 0;
                for (int i = 0; i < 70; i++)
                {
                    fx.Step(b, 1 / 60.0); fx.Draw(3, 8, 12); var m = fx.Mist;
                    for (int v = 0; v < m.Count; v++) { double x = m.Pos[v * 3], y = m.Pos[v * 3 + 1], z = m.Pos[v * 3 + 2]; if (m.Kind[v] % 16 == 7 || x * x + z * z > 400 || y < .8) continue; high++; if (m.Colour[v * 4 + 3] > 20) Assert.That(Math.Sqrt(x * x + z * z), Is.LessThan(2.6), $"{n}: light over their heads at {i}"); }
                }
                if (n != "hush") Assert.That(high, Is.GreaterThan(100), n + ": nothing leaves his mouth"); // the screech is heard where it strikes, not where the owl is
            }
        }

        /// <summary>A werewolf who turns bursts out of his coat, and nothing wide is drawn over those who fight round him.</summary>
        [Test]
        public void TheWerewolfTurnsInACloudOfFur()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var b = new Battle(data, 5); b.Add(new Placement("were", 0, 0, 1)); b.Add(new Placement("shield", 1, 0, -1)); b.Flares = new List<Battle.Flare>(); var fx = new Effects(); b.Tick(); var f = b.Fighters[0]; int most = 0, turned = 0, left = 60;
            for (int i = 0; i < 600 && left > 0; i++)
            {
                if (b.Flares.Any(q => q.What == "turn")) turned++; fx.Step(b, Battle.Step); fx.Draw(0, 8, 12); b.Tick(); if (f.Def.Id != "werewolf") continue; left--; most = Math.Max(most, fx.Shape.Triangles);
                for (int v = 0; v < fx.Mist.Count; v++) if (fx.Mist.Pos[v * 3 + 1] > .9 && fx.Mist.Colour[v * 4 + 3] > 40) Assert.That(Math.Abs(fx.Mist.Pos[v * 3] - f.X), Is.LessThan(1.9), "a hoop hides the fight");
            }
            TestContext.WriteLine($"{turned} {most}"); Assert.That(f.Def.Id, Is.EqualTo("werewolf")); Assert.That(turned, Is.EqualTo(1)); Assert.That(most, Is.GreaterThan(150)); Assert.That(left, Is.Zero);
        }

        [Test]
        public void WavesRunOutAndBreakUp()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
            foreach (var n in new[] { "roar", "howl", "dare", "chime", "moon", "hush", "gate" })
            {
                var b = new Battle(data, 1); b.Add(new Placement("brawler", 0, 30, 30)); const double R = 4; b.Flares = new List<Battle.Flare> { new Battle.Flare(n, 0, 0, 0, R, 0, 1.6) }; var fx = new Effects(); double far = 0, before = 0; double even = 1;
                for (int i = 0; i < 90; i++)
                {
                    fx.Step(b, 1 / 60.0); fx.Draw(3, 8, 12); Assert.That(fx.Shape.Triangles + fx.Mist.Triangles, Is.LessThan(5000), n); var pos = fx.Shape.Pos.Concat(fx.Mist.Pos).ToArray(); int all = pos.Length / 3; double now = 0; var crest = new double[36];
                    for (int v = 0; v < all; v++) { double x = pos[v * 3], z = pos[v * 3 + 2], d = Math.Sqrt(x * x + z * z); if (d < 9) now = Math.Max(now, d); }
                    for (int v = 0; v < fx.Mist.Count; v++) if (fx.Mist.Kind[v] == 8) { double x = fx.Mist.Pos[v * 3], z = fx.Mist.Pos[v * 3 + 2]; int way = Math.Min(35, (int)((Math.Atan2(z, x) + Math.PI) * 18 / Math.PI)); crest[way] = Math.Max(crest[way], fx.Mist.Colour[v * 4 + 3] / 255.0); }
                    if (i < 15) { Assert.That(now, Is.GreaterThan(before - .35), n + " runs outwards"); before = now; } far = Math.Max(far, now); if (i >= 5 && i < 20) even = Math.Min(even, crest.Min() / crest.Max());
                }
                Assert.That(far, Is.InRange(R * .85, R * 1.6 + .6), n); Assert.That(even, Is.LessThan(.8), n + " is stronger here and weaker there, it is no plain circle"); Assert.That(fx.Shape.Count + fx.Mist.Count, Is.EqualTo(0), n + " leaves nothing behind");
            }
        }

        /// <summary>Dust is a mesh of its own, laid over the rest: what lies on the ground first, then the puffs, those far off before those near by; a stain is gone at its edge.</summary>
        [Test]
        public void DustIsSoftAndLaidFarFirst()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var b = Fight(data, 3, new[] { "bomber", "bomber", "hammer", "catapult" }, new[] { "troll", "heaver", "axer", "axer" }); var fx = new Effects(); int puffs = 0, stains = 0, flashes = 0; // no one here whose rage or roar runs out as a ring of light
            for (int i = 0; i < 60 * 8 && !(b.Over && b.Time > .1); i++)
            {
                b.Tick(); fx.Step(b, Battle.Step); fx.Draw(3, 9, 16); var m = fx.Mist; Assert.That(fx.Shape.Kind.All(k => k < 7)); Assert.That(m.Kind.All(k => k >= 7 && k <= 9)); if (m.Count == 0) continue;
                int first = m.Kind.FindIndex(k => k != 8); if (first < 0) first = m.Count; Assert.That(m.Kind.LastIndexOf(8), Is.LessThan(first), "stains lie under the puffs"); stains += first; puffs += m.Count - first;
                // whatever lies on the ground, a stain, a pit or the light of a flash, is gone at its rim: a side that only one triangle has
                var spots = new Dictionary<(float, float, float), int>(); var same = new int[first]; for (int k = 0; k < first; k++) { var at = (m.Pos[k * 3], m.Pos[k * 3 + 1], m.Pos[k * 3 + 2]); if (!spots.TryGetValue(at, out same[k])) spots[at] = same[k] = k; }
                var sides = new Dictionary<long, int>(); for (int t = 0; t < m.Index.Count; t += 3) if (m.Index[t] < first) for (int e = 0; e < 3; e++) { int p = same[m.Index[t + e]], q = same[m.Index[t + (e + 1) % 3]]; long key = Math.Min(p, q) * 1000000L + Math.Max(p, q); sides.TryGetValue(key, out int n); sides[key] = n + 1; }
                foreach (var side in sides) if (side.Value == 1) Assert.That(m.Colour[(int)(side.Key / 1000000) * 4 + 3] + m.Colour[(int)(side.Key % 1000000) * 4 + 3], Is.Zero, "a hard edge");
                for (int k = 0; k < first; k++) if (m.Colour[k * 4] == 255) { flashes++; break; }
                Assert.That(Enumerable.Range(0, m.Count).All(v => Math.Abs(m.Normal[v * 3] * m.Normal[v * 3] + m.Normal[v * 3 + 1] * m.Normal[v * 3 + 1] + m.Normal[v * 3 + 2] * m.Normal[v * 3 + 2] - 1) < .01));
            }
            Assert.That(puffs, Is.GreaterThan(2000)); Assert.That(stains, Is.GreaterThan(500)); Assert.That(flashes, Is.GreaterThan(5), "bombs light up the ground");
        }

        /// <summary>The whirlwinds of the windy field turn before the battle too; each stands where it throws people about, grows wider upwards, and is gone when nobody says it is there.</summary>
        [Test]
        public void WhirlwindsAreFunnelsOfDust()
        {
            var fx = new Effects(); Assert.That(fx.Blowing, Is.False); fx.Funnel(5, -3, 2.5, 0, 0xc08a40); Assert.That(fx.Blowing); fx.Clear(); fx.Draw(0, 6, 20); var m = fx.Mist; Assert.That(fx.Blowing, Is.False); Assert.That(m.Triangles, Is.InRange(1500, 5000));
            double Wide(double y0, double y1) { double w = 0; for (int i = 0; i < m.Count; i++) if (m.Pos[i * 3 + 1] >= y0 && m.Pos[i * 3 + 1] < y1) w = Math.Max(w, Math.Sqrt(Math.Pow(m.Pos[i * 3] - 5, 2) + Math.Pow(m.Pos[i * 3 + 2] + 3, 2))); return w; }
            Assert.That(Wide(6.5, 8), Is.GreaterThan(Wide(2.6, 3.6) * 1.6)); Assert.That(Wide(0, 9), Is.LessThan(5.5)); fx.Draw(0, 6, 20); Assert.That(m.Count, Is.Zero);
        }

        /// <summary>One sees who heals whom: green sparks fly from the herbalist's staff to the wounded, and only then the light winds up round him.</summary>
        [Test]
        public void HealingFliesFromTheHealer()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var b = new Battle(data, 3); b.Add(new Placement("healer", 0, 0, 14)); b.Add(new Placement("shield", 0, 0, 12)); b.Add(new Placement("catapult", 1, 0, -22)); b.Tick();
            var by = b.Fighters.First(f => f.Def.Kind == "heal"); var hurt = b.Fighters.First(f => f.Def.Id == "shield"); hurt.Hp *= .4; var fx = new Effects(); fx.Step(b, Battle.Step); double sent = -1, flew = -1, wound = -1;
            for (int i = 0; i < 400 && wound < 0; i++)
            {
                double hp = hurt.Hp; b.Tick(); fx.Step(b, Battle.Step); fx.Draw(6, 6, 20); if (hurt.Hp > hp && sent < 0) sent = b.Time; var s = fx.Mist; double gap = Math.Sqrt((hurt.X - by.X) * (hurt.X - by.X) + (hurt.Z - by.Z) * (hurt.Z - by.Z)); if (sent < 0) continue; Assert.That(gap, Is.GreaterThan(1.2));
                for (int v = 0; v < s.Count; v++) { double dx = s.Pos[v * 3] - by.X, dz = s.Pos[v * 3 + 2] - by.Z, t = (dx * (hurt.X - by.X) + dz * (hurt.Z - by.Z)) / gap / gap; if (s.Kind[v] != 9) continue; if (t > .55 && t < .7 && s.Pos[v * 3 + 1] > 1.2 && flew < 0) flew = b.Time; if (t > .8 && s.Pos[v * 3 + 1] < .4 && wound < 0) wound = b.Time; }
            }
            int again = 0; bool lit = false; for (int i = 0; i < 360; i++) { hurt.Hp = Math.Min(hurt.Hp, hurt.MaxHp * .5); b.Tick(); fx.Step(b, Battle.Step); fx.Draw(6, 6, 20); var s = fx.Mist; bool green = Enumerable.Range(0, s.Count).Any(v => s.Kind[v] == 9 && s.Colour[v * 4 + 1] > 215 && s.Colour[v * 4] < 150 && s.Pos[v * 3 + 1] < .4); if (green && !lit) again++; lit = green; }
            Assert.That(again, Is.GreaterThan(1), "each time she heals, not only the first");
            TestContext.WriteLine($"sent {sent:0.00}, over half way {flew:0.00}, round him {wound:0.00}"); Assert.That(flew - sent, Is.InRange(.1, .6)); Assert.That(wound, Is.GreaterThan(flew));
        }

        [Test]
        public void HelpersShowWhomTheyHelp()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
            // the furthest any light lies from him on the ground, and whether some climbs round his friend
            (double far, bool lit) See(string id, double friend, bool asleep)
            {
                var b = new Battle(data, 3); b.Add(new Placement(id, 0, 0, 14)); b.Add(new Placement("shield", 0, 0, 14 - friend)); b.Add(new Placement("catapult", 1, 0, -22)); b.Tick();
                var by = b.Fighters.First(f => f.Def.Id == id); var pal = b.Fighters.First(f => f.Def.Id == "shield"); var fx = new Effects(); double far = 0; bool lit = false;
                for (int i = 0; i < 170; i++)
                {
                    by.X = 0; by.Z = 14; pal.X = 0; pal.Z = 14 - friend; if (asleep) by.SleepT = 5; b.Tick(); fx.Step(b, Battle.Step); fx.Draw(6, 6, 20); foreach (var s in new[] { fx.Shape, fx.Mist })
                    for (int v = 0; v < s.Count; v++)
                    {
                        if (s.Kind[v] != 2 && (s.Kind[v] != 8 || s.Colour[v * 4 + 3] < 8)) continue; // light: a glowing thing, or a wave on the ground where it can still be seen
                        double x = s.Pos[v * 3], y = s.Pos[v * 3 + 1], z = s.Pos[v * 3 + 2], d = Math.Sqrt((x - by.X) * (x - by.X) + (z - by.Z) * (z - by.Z)), p = Math.Sqrt((x - pal.X) * (x - pal.X) + (z - pal.Z) * (z - pal.Z));
                        if (y < .2) far = Math.Max(far, d); if (y > .8 && p < 1) lit = true;
                    }
                }
                return (far, lit);
            }
            foreach (var id in new[] { "drummer", "shaman", "banner" })
            {
                double aura = data.Units[id].Stat("aura"); var near = See(id, 2.5, false); var away = See(id, aura + 3, false); var off = See(id, 2.5, true); TestContext.WriteLine($"{id} {aura}: {near.far:0.00}");
                Assert.That(near.far, Is.InRange(aura - .5, aura + .5), id + "'s wave ends where the help ends"); Assert.That(near.lit, Is.True, id);
                Assert.That(away.lit || away.far > 1, Is.False, id + " has no one near"); Assert.That(off.lit || off.far > 1, Is.False, id + " sleeps");
            }
        }

        /// <summary>A boot leaves a sole and a heel, a paw its toes, a horse its shoes: no two kinds of feet leave the same print, and every print is about as large as the foot.</summary>
        [Test]
        public void EveryFootLeavesAPrintOfItsOwn()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var keep = Battle.Map;
            try
            {
                Battle.Map = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json"))["island"]; var seen = new System.Collections.Generic.Dictionary<string, string>();
                foreach (var id in new[] { "knight", "were", "varan", "rider", "stag", "skater", "skeleton", "catapult", "mammoth" })
                {
                    var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, id == "catapult" ? 15 : 9)); b.Add(new Placement("ghost", 1, 0, id == "catapult" ? -15 : -9)); var fx = new Effects { Print = Effects.PrintOf(looks["frost"]) }; var f = b.Fighters[0]; b.Tick(); int first = 0; double x0 = 99, x1 = -99, z0 = 99, z1 = -99;
                    for (int i = 0; i < 400 && first == 0; i++) { b.Tick(); fx.Step(b, Battle.Step); if (fx.PrintCount > 0 && fx.NewPrints && fx.Prints.Count > 0) first = fx.PrintCount; }
                    Assert.That(first, Is.GreaterThan(0), id); for (int v = 0; v < fx.Prints.Count; v++) if (fx.Prints.Colour[v * 4 + 3] > 2) { x0 = System.Math.Min(x0, fx.Prints.Pos[v * 3]); x1 = System.Math.Max(x1, fx.Prints.Pos[v * 3]); z0 = System.Math.Min(z0, fx.Prints.Pos[v * 3 + 2]); z1 = System.Math.Max(z1, fx.Prints.Pos[v * 3 + 2]); }
                    string print = $"{fx.Prints.Count / first} corners, {fx.Prints.Triangles / first} triangles"; Assert.That(fx.Prints.Triangles / first, Is.LessThan(45), id); Assert.That(seen.TryGetValue(print, out var other), Is.False, $"{id} and {other}"); seen[print] = id;
                    if (first == 1) Assert.That(System.Math.Max(x1 - x0, z1 - z0), Is.InRange(.15, id == "skater" ? 1.1 : .75), id);
                }
            }
            finally { Battle.Map = keep; }
        }

        [Test]
        public void SnowKeepsTheirTracksForAWhile()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var keep = Battle.Map;
            try
            {
                Battle.Map = fields["bridge"]; var red = new[] { "brute", "rider", "hound", "beetle", "catapult", "slime", "brute", "spear", "spear", "hound" }; var blue = new[] { "shield", "steppe", "queen", "ballista", "mammoth", "siren", "axer", "axer", "archer", "ghost" };
                foreach (var id in new[] { "frost", "meadow" })
                {
                    var b = new Battle(data, 7); for (int i = 0; i < 10; i++) { b.Add(new Placement(blue[i], 0, (i % 5 - 2) * 2, 10 + i / 5 * 2)); b.Add(new Placement(red[i], 1, (i % 5 - 2) * 2, -10 - i / 5 * 2)); }
                    var fx = new Effects { Print = Effects.PrintOf(looks[id]) }; int most = 0, drawn = 0, new_ = 0;
                    for (int i = 0; i < 60 * 14; i++)
                    {
                        if (!b.Over || i < 5) b.Tick(); fx.Step(b, Battle.Step); most = System.Math.Max(most, fx.PrintCount); drawn = System.Math.Max(drawn, fx.Prints.Triangles); if (fx.NewPrints) { new_++; fx.NewPrints = false; }
                        if (i % 60 != 0) continue; for (int v = 0; v < fx.Prints.Count; v++) Assert.That(Battle.Map.Circles.Any(c => (fx.Prints.Pos[v * 3] - c.X) * (fx.Prints.Pos[v * 3] - c.X) + (fx.Prints.Pos[v * 3 + 2] - c.Z) * (fx.Prints.Pos[v * 3 + 2] - c.Z) < (c.R + 2) * (c.R + 2)), Is.True, "a track off the ground");
                        Assert.That(SceneryTests.InsideOut(fx.Prints).against, Is.Zero, "tracks turned inside out");
                    }
                    if (id == "meadow") { Assert.That(most, Is.Zero, "grass takes no tracks"); continue; }
                    Assert.That(most, Is.InRange(60, Effects.MostPrints)); Assert.That(drawn, Is.LessThan(15600)); Assert.That(new_, Is.LessThan(60 * 14 / 6 + 2), "drawn anew too often");
                    var empty = new Battle(data, 1); for (int i = 0; i < 60 * 17; i++) fx.Step(empty, Battle.Step); Assert.That(fx.PrintCount, Is.Zero, "they are filled in again"); Assert.That(fx.Prints.Count, Is.Zero);
                }
            }
            finally { Battle.Map = keep; }
        }

        /// <summary>Lightning and the trails of arrows are said anew for each frame: a jagged thread from one end to the other, soft at both rims, that is gone when nobody says it.</summary>
        [Test]
        public void LightningIsAJaggedThreadOfLight()
        {
            var fx = new Effects(); var shapes = new HashSet<string>();
            for (int seed = 0; seed < 6; seed++)
            {
                fx.Bolt(0, 2, 0, 8, 1.5, 3, .07, 0x6fb4ff, 1, seed); Assert.That(fx.Blowing); fx.Draw(4, 9, 18); var m = fx.Mist; Assert.That(m.Triangles, Is.InRange(40, 300)); double off = 0, near = 9, far = 9;
                for (int v = 0; v < m.Count; v += 3)
                {
                    Assert.That(m.Colour[v * 4 + 3] + m.Colour[(v + 2) * 4 + 3], Is.Zero, "soft at its rims"); double x = m.Pos[v * 3 + 3], y = m.Pos[v * 3 + 4], z = m.Pos[v * 3 + 5]; off = Math.Max(off, Math.Abs(x * 3 - z * 8) / Math.Sqrt(73)); near = Math.Min(near, Math.Sqrt(x * x + (y - 2) * (y - 2) + z * z)); far = Math.Min(far, Math.Sqrt((x - 8) * (x - 8) + (y - 1.5) * (y - 1.5) + (z - 3) * (z - 3)));
                }
                Assert.That(near + far, Is.LessThan(.01), "from one end to the other"); Assert.That(off, Is.InRange(.12, 2.2), "no straight line"); shapes.Add(string.Join(" ", m.Pos.Select(q => q.ToString("0.0")))); fx.Draw(4, 9, 18); Assert.That(fx.Mist.Count, Is.Zero);
            }
            Assert.That(shapes.Count, Is.EqualTo(6)); fx.Via(0, 1, 0); fx.End(.1, 0xffffff); Assert.That(fx.Blowing, Is.False, "one place makes no thread"); fx.Via(0, 1, 0); fx.Via(1, 1, 0); fx.End(.1, 0xffffff); fx.Draw(0, 4, 8); Assert.That(fx.Mist.Count, Is.EqualTo(6));
        }

        /// <summary>Light gathers at the head of the staff before a spell, is spent with it, and winds in from round about.</summary>
        [Test]
        public void LightGathersAtTheStaffBeforeASpell()
        {
            foreach (var id in new[] { "healer", "necro", "icewitch", "weaver", "shaman", "enchant", "flamepriest", "sunpriest", "clock", "comet", "tuner", "gardener", "shrinker", "dawn", "tidepriest", "stargazer", "gatekeeper" })
            {
                var m = ModelData.Read(System.IO.File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/models/" + id + ".bytes"))); var mo = new FighterMotion(m, id, 1); mo.Step(null, 0);
                Assert.That(mo.StaffHead(out double x, out double y, out double z), id); Assert.That(y, Is.InRange(.2, 3.2), id); Assert.That(System.Math.Sqrt(x * x + z * z), Is.LessThan(2), id); Assert.That(mo.Gathered, Is.EqualTo(0), id);
            }
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var b = new Battle(data, 4); b.Add(new Placement("icewitch", 0, 0, 5)); b.Add(new Placement("brute", 1, 0, -5)); var f = b.Fighters.First(u => u.Def.Id == "icewitch");
            var w = new FighterMotion(ModelData.Read(System.IO.File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/models/icewitch.bytes"))), "icewitch", 1); double most = 0, was = 0; bool spent = false;
            for (int i = 0; i < 300 && !f.Dead; i++) { b.Tick(); w.Step(f, Battle.Step); most = System.Math.Max(most, w.Gathered); if (w.Gathered > .9) was = i; if (was > 0 && i - was < 24 && w.Gathered < .1) spent = true; }
            Assert.That(most, Is.GreaterThan(.95)); Assert.That(spent, "it goes out with the spell");
            var fx = new Effects(); fx.Gather(1, 2, 3, 1, 0xa8e8ff, .4); Assert.That(fx.Blowing); fx.Draw(1, 6, 20); int near = 0, glows = 0; for (int v = 0; v < fx.Mist.Count; v++) if (fx.Mist.Kind[v] == 9) { glows++; double dx = fx.Mist.Pos[v * 3] - 1, dy = fx.Mist.Pos[v * 3 + 1] - 2, dz = fx.Mist.Pos[v * 3 + 2] - 3; Assert.That(dx * dx + dy * dy + dz * dz, Is.LessThan(2.5)); if (dx * dx + dy * dy + dz * dz < .3) near++; }
            Assert.That(near, Is.GreaterThan(20)); Assert.That(glows, Is.GreaterThan(near)); fx.Draw(1, 6, 20); Assert.That(fx.Mist.Count, Is.EqualTo(0), "it is said anew for each frame");
        }

        /// <summary>Whoever wades the lava sinks into it to the shins and burns about the legs; the dragonkin do not; the fallen go under.</summary>
        [Test]
        public void LavaTakesTheirLegsAndSwallowsTheFallen()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var prev = Battle.Map;
            try
            {
                Battle.Map = fields["lava"]; var b = new Battle(data, 7); b.Add(new Placement("brute", 0, 0, 3.4)); b.Add(new Placement("archer", 1, 0, -12)); b.Add(new Placement("archer", 1, 2, -12)); var f = b.Fighters[0]; var fx = new Effects();
                var w = new FighterMotion(ModelData.Read(System.IO.File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/models/brute.bytes"))), "brute", 1); double most = 0; int flames = 0, lit = 0; bool waded = false, under = false; double after = 0;
                for (int i = 0; i < 900 && !under; i++)
                {
                    if (i < 5 || !b.Over) b.Tick(); fx.Step(b, Battle.Step); w.Step(f, Battle.Step); bool lava = Battle.Map.InLava(f.X, f.Z);
                    if (lava && !f.Dead) { waded = true; most = System.Math.Max(most, w.Sunk); if (++flames == 30) { fx.Draw(0, 8, 14); lit = fx.Mist.Kind.Take(fx.Mist.Count).Count(k => k == 9); } if (f.Hp > 0 && flames > 40) f.Hp = System.Math.Min(f.Hp, 4); }
                    if (f.Dead) { after += Battle.Step; if (!lava) break; under = w.Sunk > .6; }
                }
                Assert.That(waded); Assert.That(most, Is.InRange(.25, .4)); Assert.That(lit, Is.GreaterThan(20), "it burns about his legs"); Assert.That(f.Dead && under, "he goes under");
            }
            finally { Battle.Map = prev; }
        }

        /// <summary>In the ford the water stands above his boots, foam goes round his legs, and the fallen float at the top of it.</summary>
        [Test]
        public void WaterClosesRoundHisLegs()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var prev = Battle.Map;
            try
            {
                var ford = Battle.Map = fields["ford"]; var b = new Battle(data, 7); for (int i = 0; i < 5; i++) { b.Add(new Placement("brawler", 0, i * 1.4 - 2.8, 7)); b.Add(new Placement("brawler", 1, i * 1.4 - 2.8, -7)); }
                var model = ModelData.Read(System.IO.File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/models/brawler.bytes"))); var mo = b.Fighters.ToDictionary(f => f, f => new FighterMotion(model, "brawler", 1)); var fx = new Effects(); double line = 0; int foam = 0, afloat = 0;
                for (int i = 0; i < 900 && (i < 5 || !b.Over); i++)
                {
                    b.Tick(); fx.Step(b, Battle.Step); foreach (var f in b.Fighters)
                    {
                        var m = mo[f]; m.Step(f, Battle.Step); double deep = ford.Water(f.X, f.Z, b.Time, out double top); if (deep < .5 || f.Y > .05) continue;
                        if (!f.Dead) line = System.Math.Max(line, m.Sunk + top); else if (f.DeadT > 1.5) { afloat++; Assert.That(m.Sunk + top, Is.InRange(.02, .4), "he floats"); }
                    }
                    if (i % 30 == 0) { fx.Draw(0, 10, 12); foam = System.Math.Max(foam, fx.Mist.Triangles); }
                }
                Assert.That(line, Is.InRange(.3, .55), "above his boots, below his belt"); Assert.That(foam, Is.InRange(400, 14000)); Assert.That(afloat, Is.GreaterThan(0));
            }
            finally { Battle.Map = prev; }
        }

        /// <summary>On the steps of the altar he stands higher; a flytrap lifts him off his feet.</summary>
        [Test]
        public void TheFieldsThingsHoldAndLiftHim()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var prev = Battle.Map;
            var model = ModelData.Read(System.IO.File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/models/brawler.bytes")));
            (double up, double held) Fight(string id, double x)
            {
                Battle.Map = fields[id]; var b = new Battle(data, 7); b.Add(new Placement("brawler", 0, x, 5)); b.Add(new Placement("brawler", 1, x, -5)); var mo = b.Fighters.ToDictionary(f => f, f => new FighterMotion(model, "brawler", 1)); double up = 0, held = 0; int trap = System.Array.FindIndex(Field.FtP, p => p.x == x);
                for (int i = 0; i < 420; i++)
                {
                    b.Tick(); double high = 0; foreach (var f in b.Fighters) { mo[f].Step(f, Battle.Step); up = System.Math.Max(up, -mo[f].Sunk); mo[f].Place(f, out _, out var y, out _); if (f.Y < .01) high = System.Math.Max(high, y - f.Y); }
                    if (id == "flytrap" && b.FlytrapHolds(trap)) held = System.Math.Max(held, high);
                }
                return (up, held);
            }
            try
            {
                Assert.That(Fight("altar", 0).up, Is.InRange(.2, .46)); Assert.That(Fight("island", 0).up, Is.EqualTo(0));
                var bite = Fight("flytrap", 0); Assert.That(bite.held, Is.InRange(.05, .9)); Assert.That(fields["altar"].Stair(0, 9), Is.EqualTo(0)); Assert.That(fields["hglass"].Stair(1.5, 0), Is.EqualTo(.3).Within(.01));
            }
            finally { Battle.Map = prev; }
        }

        /// <summary>Who treads on the straw goes down out of sight, and the pit fills with earth after him.</summary>
        [Test]
        public void ThePitSwallowsHim()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var prev = Battle.Map;
            var model = ModelData.Read(System.IO.File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/models/brawler.bytes"))); var kit = PropData.Read(System.IO.File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes")));
            try
            {
                var f = Battle.Map = fields["pits"]; var b = new Battle(data, 7); var pit = f.Traps[0]; b.Add(new Placement("brawler", 0, pit.x, pit.z + 2)); b.Add(new Placement("brawler", 1, pit.x, pit.z - 6)); var mo = b.Fighters.ToDictionary(u => u, u => new FighterMotion(model, "brawler", 1)); var x = new Fixtures(f, looks[f.Theme], kit, (a, c) => 0x60a040); double down = 0;
                x.Pose(b, 0, Battle.Step); int Shown() => x.Parts.Count(p => p.Name == "pitfill" && p.Shown); Assert.That(Shown(), Is.Zero);
                for (int i = 0; i < 420; i++) { b.Tick(); x.Pose(b, b.Time, Battle.Step); foreach (var u in b.Fighters) { mo[u].Step(u, Battle.Step); if (u.InPit) down = System.Math.Max(down, mo[u].Sunk); } }
                Assert.That(down, Is.GreaterThan(2.4), "he is out of sight"); Assert.That(Shown(), Is.GreaterThan(0));
            }
            finally { Battle.Map = prev; }
        }

        /// <summary>A bubble is drawn once for each time it is asked for, turned to the eye, thin in the middle and clear at its edge.</summary>
        [Test]
        public void ABubbleShinesAtItsEdge()
        {
            var fx = new Effects(); fx.Bubble(0, 1, 0, .8, 1.1, 0x7f98ff); fx.Draw(0, 8, 12); var m = fx.Mist; Assert.That(m.Triangles, Is.InRange(80, 160)); double middle = 0, edge = 0;
            for (int i = 0; i < m.Count; i++) { double x = m.Pos[i * 3], d = System.Math.Abs(x) / .8, a = m.Colour[i * 4 + 3] / 255.0; if (d < .05 && System.Math.Abs(m.Pos[i * 3 + 1] - 1.4) < .5) middle = System.Math.Max(middle, a); if (d > .93 && d < 1) edge = System.Math.Max(edge, a); }
            Assert.That(edge, Is.GreaterThan(.5)); Assert.That(middle, Is.LessThan(.3)); fx.Draw(0, 8, 12); Assert.That(fx.Mist.Triangles, Is.Zero, "said anew for each frame");
        }

        /// <summary>Quicksand takes the heavy deeper than the light, and lets a flyer be.</summary>
        [Test]
        public void QuicksandTakesTheHeavyDeeper()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var prev = Battle.Map;
            try
            {
                Battle.Map = fields["quick"]; double Deep(string id)
                {
                    var b = new Battle(data, 7); b.Add(new Placement(id, 0, 0, 2)); b.Add(new Placement("archer", 1, 0, -14)); var f = b.Fighters[0]; var w = new FighterMotion(ModelData.Read(System.IO.File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/models/" + id + ".bytes"))), id, 1); double most = 0;
                    for (int i = 0; i < 90; i++) { b.Tick(); w.Step(f, Battle.Step); most = System.Math.Max(most, w.Sunk); } return most;
                }
                double light = Deep("skeleton"), heavy = Deep("mammoth"); Assert.That(light, Is.InRange(.15, .35)); Assert.That(heavy, Is.GreaterThan(light + .15)); Assert.That(Deep("wasp"), Is.LessThan(.01));
            }
            finally { Battle.Map = prev; }
        }

        /// <summary>When rage takes the brute he goes red, throws his arms wide and roars; soon he fights on.</summary>
        [Test]
        public void RageIsSeen()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var b = new Battle(data, 4); b.Add(new Placement("brute", 0, 0, 9)); b.Add(new Placement("archer", 1, 0, -9)); var f = b.Fighters[0]; var fx = new Effects();
            var w = new FighterMotion(ModelData.Read(System.IO.File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/models/brute.bytes"))), "brute", 1); int arm = w.Model.Find("armL"); double wide = 0, red = 0; int fire = 0;
            for (int i = 0; i < 20; i++) { b.Tick(); fx.Step(b, Battle.Step); w.Step(f, Battle.Step); } Assert.That(w.Flush, Is.EqualTo(0)); f.Hp = f.MaxHp * .4;
            for (int i = 0; i < 40; i++) { b.Tick(); fx.Step(b, Battle.Step); w.Step(f, Battle.Step); wide = System.Math.Max(wide, -w.Bones[arm].RZ); red = System.Math.Max(red, w.Flush); fx.Draw(0, 8, 20); fire = System.Math.Max(fire, fx.Shape.Kind.Take(fx.Shape.Count).Count(k => k == 2)); }
            Assert.That(f.Raged); Assert.That(wide, Is.GreaterThan(1)); Assert.That(red, Is.GreaterThan(.8)); Assert.That(fire, Is.GreaterThan(60)); for (int i = 0; i < 30; i++) { b.Tick(); w.Step(f, Battle.Step); } Assert.That(-w.Bones[arm].RZ, Is.LessThan(.8));
        }

        /// <summary>Jelly splashes in the colour of its own army, and the drops lie on the grass for a while.</summary>
        [Test]
        public void JellySplashesInItsArmysColour()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
            for (int team = 0; team < 2; team++)
            {
                var b = new Battle(data, 4); b.Add(new Placement("slime", team, 0, team == 0 ? 4 : -4)); b.Add(new Placement("archer", 1 - team, 0, team == 0 ? -4 : 4)); var f = b.Fighters[0]; var fx = new Effects(); fx.Colours[0] = new[] { 0x20c020, 0x108010, 0x80e080 }; // a colour from the shop
                b.Tick(); fx.Step(b, Battle.Step); f.Hp -= f.MaxHp * .3; b.Tick(); fx.Step(b, Battle.Step); int high = 0, low = 0;
                void Look(out int drops, double from, double to) { drops = 0; fx.Draw(0, 8, 20); for (int i = 0; i < fx.Shape.Count; i++) if (fx.Shape.Kind[i] == 5 && fx.Shape.Pos[i * 3 + 1] > from && fx.Shape.Pos[i * 3 + 1] < to) { drops++; int r = fx.Shape.Colour[i * 4], g = fx.Shape.Colour[i * 4 + 1]; Assert.That(team == 0 ? g > r : r > g, "a drop of another colour"); } }
                Look(out high, .15, 4); for (int i = 0; i < 60; i++) { b.Tick(); fx.Step(b, Battle.Step); } Look(out low, 0, .1);
                Assert.That(high, Is.GreaterThan(30)); Assert.That(low, Is.GreaterThan(30)); Assert.That(SceneryTests.InsideOut(fx.Shape).against, Is.EqualTo(0));
            }
        }

        /// <summary>Feathers from the winged, cogs from clockwork, bones from skeletons: whoever is struck, something of his own flies off, lands and is gone.</summary>
        [Test]
        public void WhatHeIsMadeOfFliesOff()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var kinds = new HashSet<string>();
            foreach (var id in data.Order)
            {
                var b = new Battle(data, 4); b.Add(new Placement(id, 0, 0, 0)); b.Add(new Placement("archer", 1, 0, -11)); var f = b.Fighters[0]; var fx = new Effects(); fx.Step(b, Battle.Step); f.Hp -= f.MaxHp * .3; fx.Step(b, Battle.Step); fx.Step(b, Battle.Step);
                fx.Draw(0, 6, 14); int bits = fx.Shape.Triangles + fx.Mist.Triangles; Assert.That(bits, Is.InRange(20, 1600), id); Assert.That(fx.Shape.Pos.Concat(fx.Mist.Pos).All(v => !float.IsNaN(v)), Is.True, id);
                kinds.Add(string.Join(",", Enumerable.Range(0, fx.Shape.Count).Select(i => fx.Shape.Colour[i * 4] << 16 | fx.Shape.Colour[i * 4 + 1] << 8 | fx.Shape.Colour[i * 4 + 2]).Distinct().OrderBy(c => c).Take(4)));
                f.Hp = f.MaxHp; b.Fighters[1].Hp = 0; for (int i = 0; i < 110; i++) fx.Fly(Battle.Step * 2); Assert.That(fx.Count, Is.EqualTo(0), id + ": it never goes away");
            }
            TestContext.WriteLine(kinds.Count + " ways"); Assert.That(kinds.Count, Is.GreaterThan(25));
        }

        /// <summary>Whoever falls off the island lands in the sea of that world: fire where it is lava, cloud where it is cloud, drops elsewhere.</summary>
        [Test]
        public void TheSeaOfEachWorldSplashesInItsOwnWay()
        {
            var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); Assert.That(looks.Values.Select(l => l.Sea).Distinct().Count(), Is.EqualTo(7)); Assert.That(looks.Values.All(l => l.Sea == 0 || l.Sea > 2 && l.Sea < 9));
            (int fire, int cloud, int solid) Fall(string look)
            {
                var b = new Battle(data, 4); b.Add(new Placement("brawler", 0, 0, 5)); b.Add(new Placement("brawler", 1, 0, -5)); var f = b.Fighters[0]; var fx = new Effects(); fx.Ground(looks[look], null); b.Tick(); fx.Step(b, Battle.Step); f.X = 60; f.Y = Battle.WaterY + 2; fx.Step(b, Battle.Step); f.Y = Battle.WaterY + .3; fx.Step(b, Battle.Step); fx.Step(b, .1); fx.Draw(60, -5, 12);
                return (fx.Mist.Kind.Take(fx.Mist.Count).Count(k => k == 9), fx.Mist.Kind.Take(fx.Mist.Count).Count(k => k == 7), fx.Shape.Count);
            }
            var lava = Fall("volcano"); var sky = Fall("peaks"); var water = Fall("meadow"); Assert.That(lava.fire, Is.GreaterThan(100)); Assert.That(sky.fire, Is.EqualTo(0)); Assert.That(sky.cloud, Is.GreaterThan(100)); Assert.That(sky.solid, Is.LessThan(water.solid)); Assert.That(water.cloud, Is.EqualTo(0)); Assert.That(water.solid, Is.GreaterThan(100));
        }

        /// <summary>A flame is a sheet that light shines through: it stands on the ground, melts away at its edges, licks, and turns to the eye wherever that is.</summary>
        [Test]
        public void FlamesAreSoftAndStandOnTheGround()
        {
            (double low, double top, int edge, int full, double tip, int tris) Look(double now, double ex, double ez, double h)
            {
                var fx = new Effects(); fx.Blaze(now, 1, .02, 2, .2, h, 0xf0481a, 0xffe06a, 3); Assert.That(fx.Blowing); fx.Draw(ex, 6, ez); var m = fx.Mist; double low = 9, top = 0, tip = 0; int edge = 0, full = 0;
                for (int v = 0; v < m.Count; v++) { Assert.That(m.Kind[v] % 16, Is.EqualTo(9)); double x = m.Pos[v * 3], y = m.Pos[v * 3 + 1], z = m.Pos[v * 3 + 2], a = m.Colour[v * 4 + 3] / 255.0; Assert.That(Math.Abs(x - 1) < 1.5 && Math.Abs(z - 2) < 1.5); low = Math.Min(low, y); if (a > .8) full++; if (a < .01) edge++; if (a > .2 && y > top) { top = y; tip = x; } }
                return (low, top, edge, full, tip, m.Triangles);
            }
            foreach (var (ex, ez) in new[] { (1d, 20d), (-18, 2), (12, -14) }) { var a = Look(1, ex, ez, 1); Assert.That(a.low, Is.InRange(.005, .1)); Assert.That(a.top, Is.InRange(.6, 1.4)); Assert.That(a.edge, Is.GreaterThan(10)); Assert.That(a.full, Is.GreaterThan(10)); }
            double least = 9, most = -9; for (int i = 0; i < 12; i++) { double x = Look(1 + i * .1, 1, 20, 1).tip; least = Math.Min(least, x); most = Math.Max(most, x); } Assert.That(most - least, Is.GreaterThan(.1), "it licks"); Assert.That(Look(1, 1, 20, .3).tris, Is.LessThan(Look(1, 1, 20, 1).tris * .6), "a small one is light");
        }
    }
}
