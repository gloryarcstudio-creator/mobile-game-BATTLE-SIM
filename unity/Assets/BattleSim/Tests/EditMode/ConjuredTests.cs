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

        /// <summary>The catcher's net comes down from above, lies close upon whoever is under it, man, beast or beetle, slips to the ground when he is free and is gone a little later.</summary>
        [Test]
        public void TheNetLiesOnWhoIsCaught()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var kit = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes")));
            foreach (var id in new[] { "knight", "troll", "stag", "beetle", "wasp", "dragon" })
            {
                var b = new Battle(data, 5); var f = b.Add(new Placement(id, 0, 0, 14)); b.Add(new Placement("shield", 1, 0, -14)); b.Tick(); var draw = new Conjured(kit); var move = new FighterMotion(ModelData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/models/" + id + ".bytes"))), id, 3); draw.Motion = _ => move; double[] hull = null; double t = 0;
                (int count, double top) Frame(double net) { f.Net = net; move.Step(f, 1 / 60.0); draw.Draw(b, t += 1 / 60.0, 12, 9, 20); double top = 0; for (int i = 1; i < draw.Solid.Pos.Count; i += 3) top = Math.Max(top, draw.Solid.Pos[i]); Sound(draw.Solid, id); return (draw.Solid.Count, top); }
                int bare = Frame(0).count; double first = Frame(2).top, last = 0; for (int i = 0; i < 60; i++) { var q = Frame(2); last = q.top; Assert.That(q.count, Is.GreaterThan(bare + 500)); Assert.That(draw.Solid.Triangles, Is.LessThan(4000), id); }
                int n = move.Hull(f.Face, ref hull); double head = 0; for (int i = 0; i < n; i++) head = Math.Max(head, hull[i * 3 + 1] + Math.Max(0, f.Y)); Assert.That(n, Is.GreaterThan(40), id);
                Assert.That(first, Is.GreaterThan(head + .25), id); // the highest point may be a fist that struggles Assert.That(last, Is.InRange(head - .25, head + .25), id + ": the top of the net upon his head");
                int over = 0, near = 0; double wide = Math.Max(.35, f.R * .55); for (int i = 0; i < n; i++) { double x = f.X + hull[i * 3], y = Math.Max(0, f.Y) + hull[i * 3 + 1], z = f.Z + hull[i * 3 + 2]; if (y < head * .55) continue; near++; for (int v = 0; v < draw.Solid.Count; v++) { double dx = draw.Solid.Pos[v * 3] - x, dz = draw.Solid.Pos[v * 3 + 2] - z; if (dx * dx + dz * dz < wide * wide && draw.Solid.Pos[v * 3 + 1] > y - .1) { over++; break; } } }
                Assert.That(over, Is.GreaterThan(near * .8), $"{id}: {over} of {near} points under the net");
                for (int i = 0; i < 30; i++) last = Frame(0).top; Assert.That(last, Is.LessThan(Math.Max(.35, head * .35)), id + ": it has slipped off"); for (int i = 0; i < 40; i++) last = Frame(0).count; Assert.That(last, Is.EqualTo(bare), id);
            }
        }

        /// <summary>Who is turned into a frog sits on the ground, hops now and then, wears his army's kerchief, and is himself again afterwards.</summary>
        [Test]
        public void TheFrogSitsAndHops()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var draw = new Conjured(PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes"))));
            var b = new Battle(data, 5); var f = b.Add(new Placement("knight", 0, 0, 14)); b.Add(new Placement("shield", 1, 0, -14)); b.Tick(); double t = 0; int sat = 0, flew = 0; f.FrogT = 5; double high = 0;
            for (int i = 0; i < 300; i++)
            {
                f.FrogT = 5 - i / 60.0; draw.Draw(b, t += 1 / 60.0, 12, 9, 20); var s = draw.Solid; Sound(s, "frog"); double low = 9, top = 0; for (int v = 1; v < s.Pos.Count; v += 3) { low = Math.Min(low, s.Pos[v]); top = Math.Max(top, s.Pos[v]); }
                Assert.That(s.Triangles, Is.InRange(1500, 3600)); Assert.That(low, Is.GreaterThan(-.07), "frame " + i); if (low < .05) sat++; else flew++; high = Math.Max(high, low); Assert.That(top, Is.LessThan(1.9));
                int blue = 0; for (int v = 0; v < s.Count; v++) if (s.Colour[v * 4 + 2] > s.Colour[v * 4] + 60 && s.Colour[v * 4 + 2] > s.Colour[v * 4 + 1] + 40) blue++; Assert.That(blue, Is.GreaterThan(80), "the kerchief");
            }
            Assert.That(sat, Is.GreaterThan(150)); Assert.That(flew, Is.GreaterThan(20)); Assert.That(high, Is.GreaterThan(.12)); f.FrogT = 0; draw.Draw(b, t += 1 / 60.0, 12, 9, 20); Assert.That(draw.Solid.Triangles, Is.LessThan(500));
        }

        /// <summary>A constellation is drawn star by star, hangs over those it joins, and is gone with its time.</summary>
        [Test]
        public void AConstellationIsDrawnStarByStar()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var draw = new Conjured(PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes"))));
            var b = new Battle(data, 5); var by = b.Add(new Placement("stargazer", 0, 0, 14)); var joined = new List<Fighter>(); foreach (double x in new[] { 0.0, 3, -3, 6 }) joined.Add(b.Add(new Placement("shield", 1, x, -10))); b.Tick();
            var g = new Battle.Constellation { By = by, M = joined }; double whole = by.Def.Stat("cnst"); int At(double age) { foreach (var u in joined) { u.CnstG = g; u.CnstT = whole - age; } draw.Draw(b, 3 + age, 12, 9, 20); Sound(draw.Light, "stars"); return draw.Light.Triangles; }
            int first = At(.01), some = At(.2), all = At(1); Assert.That(some, Is.GreaterThan(first)); Assert.That(all, Is.GreaterThan(some)); double low = 99; for (int v = 1; v < draw.Light.Pos.Count; v += 3) low = Math.Min(low, draw.Light.Pos[v]); Assert.That(low, Is.GreaterThan(joined[0].Y + 1.7), "over their heads");
            At(whole + .1); Assert.That(draw.Light.Triangles, Is.LessThan(first), "gone");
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

        /// <summary>Ice, roots and a trap grow round him who is held, each in its own way, and are gone when he is free.</summary>
        [Test]
        public void AMirroredThingFacesOutwards()
        {
            // the falcon's other wing is its first one mirrored: as wide, on the other side, and not inside out
            var wing = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes"))).All["xfalconwing"]; var a = new Shape(); var b = new Shape(); a.Put(wing, 0, 0, 0, 0, 0, 0, 1, 1, 1); b.Put(wing, 0, 0, 0, 0, 0, 0, -1, 1, 1); Assert.That(b.Triangles, Is.EqualTo(a.Triangles)); Assert.That(a.Pos.Where((v, i) => i % 3 == 0).Max(), Is.GreaterThan(.6)); Assert.That(b.Pos.Where((v, i) => i % 3 == 0).Min(), Is.LessThan(-.6));
            foreach (var s in new[] { a, b })
            {
                int good = 0; for (int i = 0; i < s.Index.Count; i += 3) { double[] P(int k) => new double[] { s.Pos[s.Index[i + k] * 3], s.Pos[s.Index[i + k] * 3 + 1], s.Pos[s.Index[i + k] * 3 + 2] }; double[] p = P(0), q = P(1), r = P(2), u = { q[0] - p[0], q[1] - p[1], q[2] - p[2] }, v = { r[0] - p[0], r[1] - p[1], r[2] - p[2] }; int n = s.Index[i] * 3; if ((u[1] * v[2] - u[2] * v[1]) * s.Normal[n] + (u[2] * v[0] - u[0] * v[2]) * s.Normal[n + 1] + (u[0] * v[1] - u[1] * v[0]) * s.Normal[n + 2] > 0) good++; }
                Assert.That(good, Is.GreaterThan(s.Triangles * .95).Or.LessThan(s.Triangles * .05)); if (s == a) side = good > s.Triangles / 2; else Assert.That(good > s.Triangles / 2, Is.EqualTo(side), "inside out");
            }
        }
        bool side;

        [Test]
        public void WhatHoldsAFighterGrowsAndGoes()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var kit = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes"))); var full = new List<int>();
            foreach (string what in new[] { "ice", "roots", "trap" })
            {
                var draw = new Conjured(kit); var b = new Battle(data, 3); b.Add(new Placement("shield", 0, 0, 14)); b.Add(new Placement("shield", 1, 0, -14)); var f = b.Fighters[0]; int none = 0, first = 0, most = 0, late = 0;
                for (int i = 0; i < 120; i++)
                {
                    if (i == 20) { if (what == "ice") f.IceT = .8; else f.RootT = .8; if (what == "trap") f.SnaredTill = b.Time + .8; }
                    b.Tick(); draw.Draw(b, 20 + b.Time, 3, 9, 20); int n = draw.Solid.Triangles + draw.Light.Triangles; Sound(draw.Solid, what); if (i == 18) none = n; if (i == 21) first = n; if (i > 40 && i < 60) most = Math.Max(most, n); if (i == 119) late = n;
                    for (int v = 0; v < draw.Solid.Count && i > 20 && i < 60; v++) { double dx = draw.Solid.Pos[v * 3] - f.X, dz = draw.Solid.Pos[v * 3 + 2] - f.Z; Assert.That(Math.Sqrt(dx * dx + dz * dz), Is.LessThan(1.8), what + " lies far from him"); }
                }
                Assert.That(first, Is.GreaterThan(none), what); Assert.That(most, Is.InRange(none + 60, none + 1500), what); Assert.That(late, Is.EqualTo(none), what + ": left behind"); full.Add(most);
            }
            Assert.That(full.Distinct().Count(), Is.EqualTo(3));
        }
        /// <summary>When a whole throng is slowed, one dial lies under it, not one over another; each keeps the two hands that turn back at his feet. Those who stand apart have a dial each.</summary>
        [Test]
        public void OneDialDoesForAThrong()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var kit = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes")));
            int Size(int n, double gap) { var b = new Battle(data, 3); for (int i = 0; i < n; i++) b.Add(new Placement("shield", 0, 0, 14)); b.Add(new Placement("shield", 1, 0, -14)); var draw = new Conjured(kit); for (int i = 0; i < n; i++) { b.Fighters[i].X = i * gap; b.Fighters[i].Z = 8; } draw.Draw(b, 1, 0, 10, 20); int bare = draw.Light.Count; foreach (var f in b.Fighters.Take(n)) f.LagT = 2; draw.Draw(b, 1, 0, 10, 20); return draw.Light.Count - bare; }
            int one = Size(1, 0), four = Size(4, .5), apart = Size(4, 4); Assert.That(one, Is.GreaterThan(0)); Assert.That(apart, Is.EqualTo(one * 4)); Assert.That(four, Is.LessThan(one * 2.5)); Assert.That(four, Is.GreaterThan(one));
        }
        /// <summary>The shader tells stone, ice and hoar by how thick the coat is: each of the three has a thickness of its own, the same in the materials and in the shader, and no other coat comes near it at any strength.</summary>
        [Test]
        public void StoneIceAndHoarAreToldByTheirThickness()
        {
            string look = TestFiles.Read("Resources/BattleSim/shaders/LowPolyLook.hlsl"), sheets = TestFiles.Read("Runtime/Materials.cs"); var own = new[] { ("Stone", .94), ("Ice", .84), ("Hoar", .74) };
            foreach (var (coat, thick) in own) { string n = thick.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); Assert.That(look, Does.Contain("abs(coat.a - " + n + ")"), coat); Assert.That(sheets, Does.Contain("coat == Coat." + coat + " ? " + n.Substring(1) + "f"), coat); }
            foreach (double whole in new[] { .55, .5, .3, .28, 1, .88 }) for (int step = 1; step <= 5; step++) foreach (var (coat, thick) in own) Assert.That(Math.Abs(whole * step / 5 - thick), Is.GreaterThan(.02), coat + " against " + whole * step / 5);
        }

        [Test]
        public void TheIceOfTheAnglerLiesFaceUpWithALip()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var b = new Battle(data, 5); b.Add(new Placement("angler", 0, -3, 0)); b.Add(new Placement("brawler", 1, 3, 0)); int steps = 0; do b.Tick(); while (b.Floes.Count == 0 && !b.Over && steps++ < 1800);
            Assert.That(b.Floes.Count, Is.GreaterThan(0)); for (int i = 0; i < 30; i++) b.Tick(); var f = b.Floes[0]; var c = new Conjured(PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes")))) { Fx = new Effects() }; c.Draw(b, 1, 0, 14, 14); var m = c.Solid; int seen = 0; double top = 0;
            for (int t = 0; t < m.Index.Count; t += 3)
            {
                int i0 = m.Index[t] * 3, i1 = m.Index[t + 1] * 3, i2 = m.Index[t + 2] * 3; double x = m.Pos[i0], z = m.Pos[i0 + 2]; if (Math.Sqrt((x - f.X) * (x - f.X) + (z - f.Z) * (z - f.Z)) > f.R * .6 || m.Pos[i0 + 1] > .2) continue;
                double ax = m.Pos[i1] - x, az = m.Pos[i1 + 2] - z, bx = m.Pos[i2] - x, bz = m.Pos[i2 + 2] - z; seen++; top = Math.Max(top, m.Pos[i0 + 1]); Assert.That(az * bx - ax * bz, Is.GreaterThanOrEqualTo(-1e-6), "a face of the ice looks down");
            }
            Assert.That(seen, Is.GreaterThan(20)); Assert.That(top, Is.LessThan(.13));
        }
    }
}
