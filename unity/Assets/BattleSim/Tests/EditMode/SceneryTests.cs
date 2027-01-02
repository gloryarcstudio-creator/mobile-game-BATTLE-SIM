using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class SceneryTests
    {
        static Dictionary<string, Field> fields; static Dictionary<string, Look> looks;
        static Dictionary<string, Field> Fields => fields ?? (fields = Field.FromJson(File.ReadAllText(TestFiles.PathOf("Resources/BattleSim/maps.json"))));
        static Dictionary<string, Look> Looks => looks ?? (looks = Look.ReadAll(File.ReadAllText(TestFiles.PathOf("Resources/BattleSim/themes.json"))));
        static Scenery Build(string field, string look) { Battle.Map = Fields[field]; try { return new Scenery(Fields[field], Looks[look], PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/" + look + ".bytes")))); } finally { Battle.Map = Field.Island; } }

        /// <summary>Grass is fresh on a meadow and straw in the desert and on the crags: nobody waters it there.</summary>
        [Test]
        public void RuinsAreBuiltOfTheStuffOfTheirWorld()
        {
            var seen = new HashSet<string>(); foreach (string look in new[] { "meadow", "gloom", "candy", "jelly", "insects", "clockwork", "junk", "paper", "reef", "shrooms", "fae", "crystal", "volcano", "glacier", "desert" })
            {
                var props = PropData.Read(File.ReadAllBytes(TestFiles.PathOf($"Resources/BattleSim/props/{look}.bytes"))); Assert.That(props.Ruins.Count, Is.EqualTo(2), look);
                foreach (var m in props.Ruins) { Assert.That(m.Index.Length / 3, Is.LessThan(5000), look); } var most = props.Ruins[0].Colour.GroupBy(c => c).OrderByDescending(g => g.Count()).First().Key; var q = props.Ruins[0].Palette[most]; seen.Add($"{q[0] >> 4},{q[1] >> 4},{q[2] >> 4}");
            }
            Assert.That(seen.Count, Is.GreaterThan(11), "ruins of many worlds are of the same stone: " + string.Join(" ", seen));
        }

        [Test]
        public void GrassIsDryWhereTheGroundIsDry()
        {
            foreach (var (look, fresh) in new[] { ("meadow", true), ("insects", true), ("desert", false), ("crags", false) })
            {
                var c = Build("island", look).Cover; int green = 0, all = 0;
                for (int v = 0; v < c.Count; v++) { if (c.Kind[v] % 16 != 4 || c.Kind[v] < 32) continue; all++; int r = c.Colour[v * 4], g = c.Colour[v * 4 + 1]; if (g > r + 20) green++; }
                Assert.That(all, Is.GreaterThan(500), look); if (fresh) Assert.That(green, Is.GreaterThan(all / 2), look); else Assert.That(green, Is.LessThan(all / 50 + 1), look + " " + green + " of " + all);
            }
        }

        /// <summary>How many faces are wound against the way their corners say they look, and how many there are.</summary>
        internal static (int against, int all) InsideOut(Shape s)
        {
            int against = 0, all = 0;
            for (int k = 0; k < s.Index.Count; k += 3)
            {
                double[] P(List<float> l, int i) => new double[] { l[i * 3], l[i * 3 + 1], l[i * 3 + 2] }; double[] a = P(s.Pos, s.Index[k]), b = P(s.Pos, s.Index[k + 1]), c = P(s.Pos, s.Index[k + 2]), n = P(s.Normal, s.Index[k]);
                double ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2], vx = c[0] - a[0], vy = c[1] - a[1], vz = c[2] - a[2], nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, l2 = Math.Sqrt(nx * nx + ny * ny + nz * nz); if (l2 < 1e-6) continue;
                all++; if ((nx * n[0] + ny * n[1] + nz * n[2]) / l2 < -.35) against++;
            }
            return (against, all);
        }
        static void Sound(Shape s, string what)
        {
            Assert.That(s.Pos.All(v => !float.IsNaN(v) && Math.Abs(v) < 400), Is.True, what + ": a corner is nowhere"); Assert.That(s.Index.All(i => i >= 0 && i < s.Count), Is.True, what);
            var (against, all) = InsideOut(s);
            Assert.That(against, Is.LessThan(all * .02 + 1), what + ": faces turned inside out");
        }

        [Test]
        public void EveryFieldIsBuiltWhole()
        {
            var heavy = new List<string>();
            foreach (var f in Fields.Values)
            {
                var s = Build(f.Id, f.Theme); foreach (var (q, n) in new[] { (s.Ground, "ground"), (s.Stand, "trees"), (s.Clouds, "clouds") }) Sound(q, f.Id + " " + n);
                int all = s.Ground.Triangles + s.Cover.Triangles + s.Stand.Triangles + s.Far.Triangles; TestContext.WriteLine($"{f.Id}: {all} = ground {s.Ground.Triangles}, cover {s.Cover.Triangles}, standing {s.Stand.Triangles}, far {s.Far.Triangles}"); if (all >= 90000) heavy.Add($"{f.Id} {all}");
                bool Slope(int i) => f.Hills.Any(h => Math.Sqrt(Math.Pow(s.Stand.Pos[i * 3] - h.x, 2) + Math.Pow(s.Stand.Pos[i * 3 + 2] - h.z, 2)) < h.rb + .45); // stones sunk into a hillside may stay, if they reach no higher than a fighter's shin
                double shin = 0; for (int i = 0; i < s.Stand.Count; i++) if (Slope(i)) shin = Math.Max(shin, s.Stand.Pos[i * 3 + 1] - f.HillY(s.Stand.Pos[i * 3], s.Stand.Pos[i * 3 + 2])); TestContext.WriteLine($"{f.Id} shin {shin:0.00}"); Assert.That(shin, Is.LessThan(.36), f.Id + ": stones on the slopes");
                for (int i = 0; i < s.Stand.Count; i++) // nothing tall grows where the fighters are set up, save the field's own ruins
                    if (f.Ruins.Length == 0 && f.Bridges.Length == 0) foreach (var z in f.Zones) Assert.That(!Slope(i) && s.Stand.Pos[i * 3] > z.X0 && s.Stand.Pos[i * 3] < z.X1 && s.Stand.Pos[i * 3 + 2] > z.Z0 && s.Stand.Pos[i * 3 + 2] < z.Z1 && s.Stand.Pos[i * 3 + 1] < 1, Is.False, f.Id);
            }
            Assert.That(heavy, Is.Empty, "too heavy for a phone");
        }

        [Test]
        public void BridgesAreClearToWalkAndLitAtTheirCorners()
        {
            foreach (var id in new[] { "bridge", "archipelago", "lanes" })
            {
                var f = Fields[id]; var s = Build(id, f.Theme);
                foreach (var b in f.Bridges)
                {
                    var lit = new bool[4]; double deck = -9;
                    for (int i = 0; i < s.Stand.Count; i++)
                    {
                        double x = s.Stand.Pos[i * 3], y = s.Stand.Pos[i * 3 + 1], z = s.Stand.Pos[i * 3 + 2];
                        Assert.That(x > b.X0 + .2 && x < b.X1 - .2 && z > b.Z0 && z < b.Z1, Is.False, id + ": something stands on the bridge");
                        if (s.Stand.Kind[i] % 16 == 2) for (int k = 0; k < 4; k++) if (Math.Abs(x - ((k & 1) == 0 ? b.X0 : b.X1)) < .4 && Math.Abs(z - ((k & 2) == 0 ? b.Z0 + .4 : b.Z1 - .4)) < .4) lit[k] = true;
                    }
                    for (int i = 0; i < s.Ground.Count; i++)
                    {
                        double x = s.Ground.Pos[i * 3], z = s.Ground.Pos[i * 3 + 2]; if (x > b.X0 + .2 && x < b.X1 - .2 && z > b.Z0 && z < b.Z1) deck = Math.Max(deck, s.Ground.Pos[i * 3 + 1]);
                    }
                    Assert.That(lit.All(q => q), Is.True, id + ": a corner without its lantern"); Assert.That(deck, Is.InRange(.02, .09), id + ": feet sink into the deck");
                }
            }
        }

        [Test]
        public void EachSkyHasItsSunItsMoonOrItsStars()
        {
            const int plain = 60 * 18 * 2; // the dome alone
            foreach (var look in Looks.Keys)
            {
                var d = Build("island", look).Dome; int more = d.Triangles - plain; Assert.That(more, Is.InRange(40, 3600), look); Assert.That(d.Pos.All(v => !float.IsNaN(v)), Is.True, look);
                for (int i = 60 * 19; i < d.Count; i++) { double x = d.Pos[i * 3], y = d.Pos[i * 3 + 1], z = d.Pos[i * 3 + 2]; Assert.That(y, Is.GreaterThan(5), look + ": it shines under the horizon"); Assert.That(Math.Sqrt(x * x + y * y + z * z), Is.InRange(200, Scenery.DomeR * Math.Cos(.09)), look + ": hidden behind the sky"); }
            }
            foreach (var f in Fields.Values.Where(f => f.Fog || f.Blizzard || f.Storm)) { var d = Build(f.Id, f.Theme).Dome; Assert.That(d.Triangles, Is.EqualTo(plain), f.Id + ": the sky is covered"); }
        }

        [Test]
        public void GrassAndCrownsBendInTheWind()
        {
            foreach (var look in new[] { "meadow", "frost", "autumn", "desert" })
            {
                var s = Build("island", look); int blades = 0, crowns = 0;
                for (int i = 0; i < s.Cover.Count; i++) { int bend = s.Cover.Kind[i] >> 4; if (bend > Shape.Rooted >> 4) { blades++; Assert.That(s.Cover.Pos[i * 3 + 1], Is.GreaterThan(.04), look + ": what stands in the earth stays there"); } Assert.That(s.Cover.Kind[i] & 15, Is.LessThan(5)); }
                for (int i = 0; i < s.Stand.Count; i++) if (s.Stand.Kind[i] >> 4 > 0) { crowns++; Assert.That(s.Stand.Pos[i * 3 + 1], Is.GreaterThan(.7), look); }
                for (int i = 0; i < s.Ground.Count; i++) if ((s.Ground.Kind[i] & 15) == Shape.Turf) Assert.That(s.Ground.Kind[i] >> 4, Is.EqualTo(0));
                TestContext.WriteLine($"{look}: {blades} blades and petals, {crowns} places in the crowns"); Assert.That(blades, Is.GreaterThan(400), look); Assert.That(crowns, Is.GreaterThan(300), look); Assert.That(s.Ground.Kind.Count(k => k == Shape.Turf), Is.GreaterThan(1000), look);
            }
        }

        /// <summary>The grass parts where someone stands, closes slowly behind him, and is left alone by who flies; no more places than the shader has room for.</summary>
        [Test]
        public void GrassPartsBeforeFeet()
        {
            var b = new Battle(GameData.FromJson(File.ReadAllText(TestFiles.PathOf("Resources/BattleSim/game-data.json"))), 7); b.Add(new Placement("shield", 0, 0, 14)); b.Add(new Placement("griffin", 0, 5, 14)); for (int i = 0; i < 34; i++) b.Add(new Placement("brawler", 1, i % 9 * 1.5 - 6, -10 - i / 9 * 1.5)); b.Tick();
            var t = new Tread(); var on = Fields["island"]; var who = b.Fighters.First(f => f.Def.Id == "shield"); t.Step(b.Fighters, on, .02, who.X, who.Z);
            Assert.That(t.Count, Is.EqualTo(Tread.Most)); Assert.That(t.Spots[0], Is.EqualTo(who.X).Within(.01), "the nearest first"); Assert.That(t.Spots[3], Is.InRange(.4, 1.5));
            double At(double x, double z) { double most = 0; for (int i = 0; i < t.Count; i++) if (Math.Abs(t.Spots[i * 4] - x) < .4 && Math.Abs(t.Spots[i * 4 + 2] - z) < .4) most = Math.Max(most, t.Spots[i * 4 + 3]); return most; }
            double x0 = who.X, z0 = who.Z; who.Removed = true; t.Step(b.Fighters, on, .1, x0, z0); double soon = At(x0, z0); Assert.That(soon, Is.GreaterThan(.3), "it does not spring up at once"); for (int i = 0; i < 40; i++) t.Step(b.Fighters, on, .1, x0, z0); Assert.That(At(x0, z0), Is.EqualTo(0));
            for (int i = 0; i < 40; i++) { b.Tick(); t.Step(b.Fighters, on, Battle.Step, x0, z0); } var g = b.Fighters.First(f => f.Def.Id == "griffin"); if (g.Y > 1) Assert.That(At(g.X, g.Z), Is.LessThan(.2), "he flies over it");
        }

        /// <summary>Where the trees bear blossoms the grass is still green, and every blade is lit as the turf it grows from.</summary>
        [Test]
        public void GrassIsGreenUnderBlossoms()
        {
            foreach (var look in new[] { "bloom", "roses", "meadow" })
            {
                var c = Build("island", look).Cover; int blades = 0, green = 0; for (int i = 0; i < c.Count; i++) if (c.Kind[i] > 15 && c.Kind[i] % 16 == 4) { blades++; if (c.Colour[i * 4 + 1] >= Math.Max(c.Colour[i * 4], c.Colour[i * 4 + 2])) green++; }
                Assert.That(blades, Is.GreaterThan(3000), look); Assert.That(green, Is.GreaterThan(blades * .97), look);
            }
        }

        [Test]
        public void TheRockBelowTheTurfIsDressedInEveryWorld()
        {
            var seen = new Dictionary<string, string>();
            foreach (var look in Looks.Keys)
            {
                var s = Build("bridge", look); Sound(s.Ground, look + " cliffs"); Assert.That(s.Scarps, Is.GreaterThan(1500), look + ": bare slabs"); Assert.That(s.Scarps, Is.LessThan(s.Ground.Count * .72), look + ": too much on the rock");
                var hues = new SortedSet<int>(); for (int i = 0; i < s.Ground.Count; i++) { double y = s.Ground.Pos[i * 3 + 1]; if (y < -2 && y > -9) hues.Add((s.Ground.Colour[i * 4] >> 6) << 4 | (s.Ground.Colour[i * 4 + 1] >> 6) << 2 | s.Ground.Colour[i * 4 + 2] >> 6); }
                seen[look] = string.Join(",", hues);
            }
            Assert.That(seen.Values.Distinct().Count(), Is.GreaterThan(Looks.Count * .7), "cliffs of many worlds look the same");
            var hot = Build("bridge", "volcano").Ground; Assert.That(Enumerable.Range(0, hot.Count).Any(i => hot.Kind[i] == 2 && hot.Colour[i * 4] > 240 && hot.Colour[i * 4 + 1] > 130), Is.True, "no fire in the cracks");
        }

        [Test]
        public void TheGroundOfALookIsSoundAndLow()
        {
            foreach (var look in Looks.Keys)
            {
                var s = Build("island", look); Sound(s.Cover, look + " ground"); Assert.That(s.Cover.Triangles, Is.LessThan(25000), look);
                int glow = s.Cover.Kind.Count(k => (k & 15) == 2), white = Enumerable.Range(0, s.Cover.Count).Count(i => s.Cover.Kind[i] == 0 && s.Cover.Pos[i * 3 + 1] > .06 && s.Cover.Colour[i * 4] > 225 && s.Cover.Colour[i * 4 + 2] > 225);
                if (look == "volcano") { Assert.That(glow, Is.GreaterThan(400), "molten rock in the cracks"); for (int i = 0; i < s.Cover.Count; i++) if ((s.Cover.Kind[i] & 15) == 2) Assert.That(s.Cover.Pos[i * 3 + 1], Is.LessThan(.05), "it lies in the ground"); }
                if (look == "frost" || look == "glacier") Assert.That(white, Is.GreaterThan(150), look + ": snowdrifts");
            }
        }

        /// <summary>Every other world too has something of its own on the ground, and no grass or flower grows on the path over the meadow.</summary>
        [Test]
        public void EveryLawnHasSomethingOfItsOwn()
        {
            foreach (var look in new[] { "meadow", "bloom", "autumn", "taiga", "roses", "insects", "giants", "starfall", "peaks", "gloom", "shrooms" })
            {
                var s = Build("island", look); int n = s.Floor.to - s.Floor.from; Assert.That(n, Is.InRange(500, 7000), look); double high = 0; for (int v = s.Floor.from; v < s.Floor.to; v++) high = System.Math.Max(high, s.Cover.Pos[v * 3 + 1]); Assert.That(high, Is.LessThan(.7), look);
            }
            var m = Build("island", "meadow"); var road = new List<(float x, float z)>(); for (int v = m.Floor.from; v < m.Floor.to; v++) { int c = v * 4; if (m.Cover.Kind[v] == Shape.Turf && m.Cover.Colour[c] > m.Cover.Colour[c + 1] + 8) road.Add((m.Cover.Pos[v * 3], m.Cover.Pos[v * 3 + 2])); } Assert.That(road.Count, Is.GreaterThan(150), "a path");
            int grown = 0; for (int v = 0; v < m.Floor.from; v++) if (m.Cover.Kind[v] == Shape.Rooted + 4) foreach (var (x, z) in road) if (System.Math.Abs(m.Cover.Pos[v * 3] - x) < .12 && System.Math.Abs(m.Cover.Pos[v * 3 + 2] - z) < .12) { grown++; break; } Assert.That(grown, Is.LessThan(12));
        }

        /// <summary>The made-up worlds do not stand on a lawn: their ground is of another colour and carries things of its own, which lie flat enough to walk over.</summary>
        [Test]
        public void EveryMadeUpWorldHasAGroundOfItsOwn()
        {
            var hues = new List<(string id, int rgb)>();
            foreach (var look in new[] { "clockwork", "paper", "crystal", "fae", "junk", "jelly", "candy" })
            {
                int g = Looks[look].Grass; foreach (var (id, rgb) in hues) Assert.That(System.Math.Abs((g >> 16) - (rgb >> 16)) + System.Math.Abs((g >> 8 & 255) - (rgb >> 8 & 255)) + System.Math.Abs((g & 255) - (rgb & 255)), Is.GreaterThan(30), look + " looks like " + id); hues.Add((look, g));
                var s = Build("island", look); TestContext.WriteLine($"{look}: cover {s.Cover.Triangles}, floor {s.Floor.to - s.Floor.from} corners"); Assert.That(s.Floor.to - s.Floor.from, Is.GreaterThan(1200), look); double high = 0, far = 0; for (int v = s.Floor.from; v < s.Floor.to; v++) { high = System.Math.Max(high, s.Cover.Pos[v * 3 + 1]); far = System.Math.Max(far, System.Math.Abs(s.Cover.Pos[v * 3])); }
                Assert.That(high, Is.LessThan(look == "paper" || look == "fae" ? .6 : .2), look); Assert.That(far, Is.LessThan(25.5), look);
            }
        }

        [Test]
        public void EveryLookHasItsTrees()
        {
            foreach (var look in Looks.Keys) { var s = Build("island", look); Assert.That(s.Trees, Is.GreaterThan(15), look); Sound(s.Stand, look); Assert.That(s.Cover.Triangles, Is.GreaterThan(800), look); }
        }

        [Test]
        public void TreesStandOnTheGroundAndHaveLeaves()
        {
            int leafy = 0;
            foreach (var look in Looks.Keys)
            {
                var props = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/" + look + ".bytes"))); Assert.That(props.Trees.Count, Is.EqualTo(6), look);
                for (int k = 0; k < 6; k++)
                {
                    var t = props.Trees[k]; double low = 9, high = 0, reach = 0; string what = look + " " + k; for (int i = 0; i < t.Count; i++) { low = Math.Min(low, t.Pos[i * 3 + 1]); high = Math.Max(high, t.Pos[i * 3 + 1]); reach = Math.Max(reach, Math.Max(Math.Abs(t.Pos[i * 3]), Math.Abs(t.Pos[i * 3 + 2]))); }
                    Assert.That(low, Is.InRange(-1.3, .2), what + " stands on the ground"); Assert.That(high, Is.InRange(.2, 6), what); Assert.That(reach, Is.LessThan(3.2), what); Assert.That(t.Index.Length / 3, Is.LessThan(3000), what + " is light enough");
                }
                if (look == "meadow" || look == "autumn" || look == "frost" || look == "bloom") // leaves of many shades, not smooth balls
                    foreach (var t in props.Trees) { int shades = t.Palette.Count(p => look == "frost" ? p[2] > 120 : look == "meadow" ? p[1] > p[0] && p[1] > p[2] : p[0] > p[2]); if (shades >= 6) leafy++; }
            }
            Assert.That(leafy, Is.GreaterThanOrEqualTo(20));
        }

        [Test]
        public void TheSameFieldLooksTheSameEachTime()
        {
            var a = Build("lanes", "bloom"); var b = Build("lanes", "bloom"); Assert.That(a.Stand.Pos.SequenceEqual(b.Stand.Pos) && a.Ground.Colour.SequenceEqual(b.Ground.Colour), Is.True);
        }

        [Test]
        public void TheGroundOneStandsOnIsDrawn()
        {
            foreach (var id in new[] { "island", "arena", "isthmus" })
            {
                var f = Fields[id]; var s = Build(id, f.Theme); double far = 0; for (int i = 0; i < s.Ground.Count; i++) if (Math.Abs(s.Ground.Pos[i * 3 + 1]) < .05) far = Math.Max(far, f.Circles.Min(c => Math.Sqrt(Math.Pow(s.Ground.Pos[i * 3] - c.X, 2) + Math.Pow(s.Ground.Pos[i * 3 + 2] - c.Z, 2)) - c.R));
                Assert.That(far, Is.InRange(0, 2.8), id); // the turf reaches the edge and no more than a step past it (a bridge farther)
            }
        }

        [Test]
        public void TheCameraWalksRoundToComeNearer()
        {
            var deep = new List<(double, double, double)>(); foreach (double x in new[] { -3.0, 3 }) foreach (double z in new[] { -13.0, -9, 9, 13 }) deep.Add((x, 1, z));
            double Near(double aspect, double turn) { var (x, y, z) = Framing.Fit(deep, 36, 40, aspect, .9, .8, .74, 0, turn); return Math.Sqrt(x * x + y * y + z * z); }
            double wide = Framing.Side(deep, 36, 40, 2.1, .9, .8, .74, 0), upright = Framing.Side(deep, 46, 50, .46, .9, .8, .74, 0);
            Assert.That(wide, Is.LessThan(-30)); Assert.That(upright, Is.InRange(-20, 0)); Assert.That(Near(2.1, wide), Is.LessThan(Near(2.1, 0) * .85)); // much nearer on a wide screen, from behind on a tall one
            double clear = Framing.Side(deep, 36, 40, 2.1, .9, .8, .74, 0, Fields["towers"].Tall()); Assert.That(clear, Is.GreaterThan(wide), "a tower in front of the fight");
            var square = new List<(double, double, double)>(); foreach (double x in new[] { -8.0, 8 }) foreach (double z in new[] { -8.0, 8 }) square.Add((x, 1, z)); // no nearer from anywhere: he stays where he stood while the army was placed
            Assert.That(Framing.Side(square, 36, 40, 2.1, .9, .8, .74, 0, null, 90), Is.EqualTo(0)); Assert.That(Framing.Side(square, 36, 40, 2.1, .9, .8, .74, 0, null, 90, -90), Is.EqualTo(-90));
            for (int turn = 0; turn >= -60; turn -= 20) // everyone is on the screen from there too
            {
                double p = 36 * Math.PI / 180, a = turn * Math.PI / 180, t = Math.Tan(20 * Math.PI / 180), lx = -Math.Sin(a) * Math.Cos(p), ly = -Math.Sin(p), lz = -Math.Cos(a) * Math.Cos(p), edge = 0; var (x, y, z) = Framing.Fit(deep, 36, 40, 2.1, .9, .8, .74, 0, turn);
                foreach (var (qx, qy, qz) in deep)
                {
                    double dx = qx - x, dy = qy - y, dz = qz - z, f = dx * lx + dy * ly + dz * lz, r = dx * Math.Cos(a) - dz * Math.Sin(a), u = dy * Math.Cos(p) - (dx * Math.Sin(a) + dz * Math.Cos(a)) * Math.Sin(p);
                    edge = Math.Max(edge, Math.Max(Math.Abs(r) / (f * t * 2.1 * .9), u > 0 ? u / (f * t * .8) : -u / (f * t * .74)));
                }
                Assert.That(edge, Is.InRange(.999, 1.0001), "turned by " + turn);
            }
        }

        [Test]
        public void TheCameraSeesEveryone()
        {
            var rnd = new Random(4);
            for (int n = 0; n < 200; n++)
            {
                var pts = Enumerable.Range(0, 6 + n % 30).Select(_ => (rnd.NextDouble() * 30 - 15, rnd.NextDouble() * 3, rnd.NextDouble() * 36 - 18)).ToList(); double pitch = 25 + n % 40, fov = 40, aspect = n % 2 == 0 ? 2.1 : .46, side = .9, top = .8, bottom = .6;
                var (x, y, z) = Framing.Fit(pts, pitch, fov, aspect, side, top, bottom, 0); double p = pitch * Math.PI / 180, t = Math.Tan(fov * Math.PI / 360), edge = 0;
                foreach (var q in pts)
                {
                    double dx = q.Item1 - x, dy = q.Item2 - y, dz = q.Item3 - z, f = -dz * Math.Cos(p) - dy * Math.Sin(p), u = dy * Math.Cos(p) - dz * Math.Sin(p); Assert.That(f, Is.GreaterThan(0));
                    double sx = Math.Abs(dx) / (f * t * aspect * side), sy = u > 0 ? u / (f * t * top) : -u / (f * t * bottom); edge = Math.Max(edge, Math.Max(sx, sy)); Assert.That(Math.Max(sx, sy), Is.LessThan(1.0001));
                }
                Assert.That(edge, Is.GreaterThan(.999), "it could have come nearer");
            }
        }

        /// <summary>When the camera comes down to the winners it does not stop behind a tree, and does not wander where nothing is in its way.</summary>
        [Test]
        public void TheWinnersAreNotHiddenByATree()
        {
            var who = new List<(double x, double y, double z)>(); for (int i = -2; i <= 2; i++) { who.Add((i, 0, 0)); who.Add((i, 1.9, 1)); who.Add((i, 0, -1)); }
            double Part(double turn, double across, List<(double x, double z, double h, double r)> woods) => Framing.Hidden(Framing.Eye(who, 27, 40, 2, .9, .35, .74, 9, across, turn), who, woods);
            foreach (double across in new[] { .5, .25 }) foreach (double turn in new[] { 0.0, -40, -90 })
                {
                    var eye = Framing.Eye(who, 27, 40, 2, .9, .35, .74, 9, across, turn); var woods = new List<(double x, double z, double h, double r)> { (eye.x * .6, eye.z * .6, 5, 1.8) };
                    double way = Framing.Aside(who, 27, 40, 2, .9, .35, .74, 9, across, turn, woods); Assert.That(Part(turn, across, woods), Is.GreaterThan(.3)); Assert.That(Part(turn + way, across, woods), Is.LessThan(.1)); Assert.That(Math.Abs(way), Is.InRange(8, 64));
                    Assert.That(Framing.Aside(who, 27, 40, 2, .9, .35, .74, 9, across, turn, new List<(double x, double z, double h, double r)> { (-eye.x, -eye.z, 5, 1.8) }), Is.EqualTo(0), "a tree behind them");
                }
            var s = Build("island", "autumn"); Assert.That(s.Woods.Count, Is.EqualTo(s.Trees)); foreach (var t in s.Woods) { Assert.That(t.h, Is.InRange(1, 14)); Assert.That(t.r, Is.InRange(.2, 6)); }
        }

        /// <summary>A blizzard leaves drifts of one white snow in every land, and no ripples of bare sand between them.</summary>
        [Test]
        public void ABlizzardSnowsEveryLandOver()
        {
            int White(string field, string look) { var c = Build(field, look).Cover; int n = 0; for (int v = 0; v < c.Count; v++) if (c.Colour[v * 4] == 0xd2 && c.Colour[v * 4 + 1] == 0xe1 && c.Colour[v * 4 + 2] == 0xf3) n++; return n; }
            foreach (string look in new[] { "meadow", "desert", "volcano", "candy", "frost" }) { Assert.That(White("blizzard", look), Is.GreaterThan(60), look); Assert.That(White("island", look), Is.Zero, look); }
        }
    }
}
