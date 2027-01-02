using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    public class FixturesTests
    {
        static readonly string[] Blue = { "shield", "archer", "rider", "brawler", "sprout", "balloon" }, Red = { "brute", "axer", "spitter", "beast", "imp", "hammer" };
        static Battle Fight(GameData data, uint seed, Field f)
        {
            var b = new Battle(data, seed);
            for (int t = 0; t < 2; t++) { var ids = (t == 0 ? Blue : Red).Where(id => data.Order.Contains(id)).ToArray(); var z = f.Zones[t]; for (int i = 0; i < 14; i++) b.Add(new Placement(ids[i % ids.Length], t, z.X0 + (z.X1 - z.X0) * ((i % 7 + .5) / 7), (z.Z0 + z.Z1) / 2 + (i / 7 - .5) * 1.8)); }
            return b;
        }
        static void Sound(Shape s, string what) { Assert.That(s.Pos.All(v => !float.IsNaN(v) && Math.Abs(v) < 400), Is.True, what + ": a corner is nowhere"); Assert.That(s.Index.All(i => i >= 0 && i < s.Count), Is.True, what); }

        [Test]
        public void TheDragonOfEveryWorldHasACoatOfItsOwn()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var kit = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes"))); var coats = new List<(string look, double r, double g, double b)>();
            foreach (var look in looks.Values)
            {
                var x = new Fixtures(fields["lair"], look, kit, (a, c) => 0x60a040) { Fx = new Effects() }; var s = x.Parts.First(p => p.Name == "drbody").Shape; double r = 0, g = 0, b = 0; for (int v = 0; v < s.Count; v++) { r += s.Colour[v * 4]; g += s.Colour[v * 4 + 1]; b += s.Colour[v * 4 + 2]; }
                coats.Add((look.Id, r / s.Count, g / s.Count, b / s.Count)); Assert.That((r + g + b) / s.Count / 3, Is.GreaterThan(45), look.Id + ": too dark to see");
            }
            int like = 0; for (int i = 0; i < coats.Count; i++) for (int k = 0; k < i; k++) if (Math.Abs(coats[i].r - coats[k].r) + Math.Abs(coats[i].g - coats[k].g) + Math.Abs(coats[i].b - coats[k].b) < 12) like++; Assert.That(like, Is.LessThan(14), "too many dragons of one colour");
        }

        [Test]
        public void GrassOnFallingLandIsThatOfItsWorld()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var kit = PropData.Read(System.IO.File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes")));
            foreach (string look in new[] { "dusk", "desert", "meadow" })
            {
                var x = new Fixtures(fields["crumble"], looks[look], kit, (a, c) => looks[look].Grass); x.Pose(null, 0, 0); var arc = x.Parts.First(p => p.Name == "arc").Shape; int tips = 0; double red = 0, green = 0;
                for (int v = 0; v < arc.Count; v++) if (arc.Pos[v * 3 + 1] > .2) { tips++; red += arc.Colour[v * 4]; green += arc.Colour[v * 4 + 1]; }
                Assert.That(tips, Is.GreaterThan(20), look); Assert.That((red + green) / 2 / tips, Is.GreaterThan(120), look + ": dark thorns"); if (look != "meadow") Assert.That(red, Is.GreaterThan(green * .95), look + ": straw");
            }
        }

        [Test]
        public void EveryFieldsThingsStandMoveAndLeaveTheBattleAlone()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var fields = Field.FromJson(File.ReadAllText(TestFiles.PathOf("Resources/BattleSim/maps.json"))); var looks = Look.ReadAll(File.ReadAllText(TestFiles.PathOf("Resources/BattleSim/themes.json")));
            PropData Kit(string id) => PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/" + id + ".bytes"))); var kit = Kit("fixtures"); int dressed = 0; var still = new List<string>(); var reversed = new List<string>(); var keep = Battle.Map;
            try
            {
                foreach (var f in fields.Values)
                {
                    Battle.Map = f; var x = new Fixtures(f, looks[f.Theme], kit, new Scenery(f, looks[f.Theme], Kit(f.Theme)).GroundAt) { Fx = new Effects() }; Battle.FieldClock = -1; x.Pose(null, 1, .03); string first = Places(x);
                    Sound(x.Stand, f.Id); Sound(x.Flat, f.Id); foreach (var (s, name) in x.Parts.Select(p => (p.Shape, p.Name)).Concat(new[] { (x.Stand, "stand"), (x.Flat, "flat") })) { var (against, all) = SceneryTests.InsideOut(s); if (against > all * .02 + 1) reversed.Add($"{f.Id} {name}: {against} of {all}"); } foreach (var p in x.Pools) Sound(p.shape, f.Id + " pool"); foreach (var p in x.Parts) Sound(p.Shape, f.Id + " " + p.Name); if (x.Stand.Count + x.Flat.Count + x.Parts.Count + x.Pools.Count > 0) dressed++;
                    Assert.That(x.Stand.Triangles + x.Flat.Triangles + x.Parts.Where(p => p.Name != "pitcover" /* never seen together with the open pit */).Sum(p => p.Shape.Triangles), Is.LessThan(45000), f.Id + " is too heavy for a phone");
                    foreach (var p in x.Parts) Assert.That(p.On == null || x.Parts.IndexOf(p.On) < x.Parts.IndexOf(p), Is.True, f.Id + ": " + p.Name + " hangs on something made later");
                    var way = new List<(string, double, double, double)>[2]; bool stirred = false;
                    for (int watched = 0; watched < 2; watched++) // the same battle twice, one after the other (the drawbridge and the ice are shared by all battles), the second one watched
                    {
                        Battle.FieldClock = -1; Battle.DrawOpen = false; Battle.ThinHoles = null; var b = Fight(data, 5, f);
                        for (int i = 0; i < 60 * 22 && !(b.Over && b.Time > .1); i++)
                        {
                            b.Tick(); if (watched == 0 || i % 4 != 0) continue; x.Pose(b, 1 + b.Time, Battle.Step * 4); x.Fx.Step(b, Battle.Step * 4); Assert.That(x.Air.Triangles + (x.People?.Triangles ?? 0), Is.LessThan(22000), f.Id);
                            foreach (var p in x.Parts) Assert.That(new[] { p.X, p.Y, p.Z, p.Yaw, p.Tilt, p.Roll, p.SX, p.SY, p.SZ }.All(v => !double.IsNaN(v) && Math.Abs(v) < 1e4), Is.True, f.Id + ": " + p.Name); if (i % 40 == 0) { Sound(x.Air, f.Id + " air"); stirred |= Places(x) != first; }
                        }
                        way[watched] = b.Fighters.Select(u => (u.Def.Id, u.X, u.Z, u.Hp)).ToList();
                    }
                    Assert.That(way[1].SequenceEqual(way[0]), Is.True, f.Id + ": the battle went another way"); if (!stirred && x.Parts.Count > 0) still.Add(f.Id);
                    Battle.FieldClock = -1; Battle.DrawOpen = false; Battle.ThinHoles = null; x.Pose(null, 1, .5); // placed anew: whole again
                    foreach (var p in x.Parts) if (p.Name == "arc" || p.Name == "keg" || p.Name == "floe" || p.Name == "gate" || p.Name == "pitcover") Assert.That(p.Shown, Is.True, f.Id + ": " + p.Name + " stays gone");
                }
            }
            finally { Battle.Map = keep; Battle.FieldClock = -1; }
            Assert.That(string.Join("; ", reversed.Distinct()), Is.Empty, "faces turned inside out"); Assert.That(dressed, Is.GreaterThan(38)); Assert.That(still, Is.SubsetOf(new[] { "lake", "braz" }), "nothing moves there"); // a pool's rim and the fire's rings: the flames themselves are in Air
        }
        /// <summary>Shores are not the same yellow everywhere, and no two worlds of different seas have the same stream.</summary>
        /// <summary>Towers, bridges and spires are made of what each world has; the armies' colours, gold and light are the same everywhere.</summary>
        [Test]
        public void WhatPeopleBuiltIsOfTheStoneAndWoodOfTheWorld()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var kit = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes")));
            foreach (var look in looks.Values) foreach (int c in new[] { 0x3d6fd6, 0x274a9a, 0x8fb0f0, 0xe8c24a, 0xffd84a, 0x3b3a40, 0xffffff, 0xc8402e }) Assert.That(look.Fit(c), Is.EqualTo(c), look.Id + " " + c.ToString("x6"));
            Assert.That(looks["meadow"].Fit(0x9b6a43), Is.EqualTo(0x9b6a43)); Assert.That(looks["meadow"].Layer(0xc97f4a), Is.EqualTo(0xc97f4a));
            string Mean(string id, string look) { var s = new Fixtures(fields[id], looks[look], kit, (a, c) => 0x60a040) { Fx = new Effects() }.Stand; double r = 0, g = 0, b = 0; for (int v = 0; v < s.Count; v++) { r += s.Colour[v * 4]; g += s.Colour[v * 4 + 1]; b += s.Colour[v * 4 + 2]; } int n = s.Count * 7; return (int)(r / n) + " " + (int)(g / n) + " " + (int)(b / n); }
            foreach (string id in new[] { "spires", "towers", "grave" }) { var seen = new HashSet<string>(); foreach (string look in new[] { "meadow", "candy", "glacier", "volcano", "crystal", "paper" }) seen.Add(Mean(id, look)); Assert.That(seen.Count, Is.GreaterThan(4), id + ": " + string.Join("; ", seen)); }
        }

        /// <summary>What one sinks in is darker in the middle than at the brow in every world, and snow lies on the thickets where it is cold.</summary>
        [Test]
        public void MiresAndThicketsAreOfTheirWorld()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var kit = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes")));
            int Light(int c) => (c >> 16 & 255) * 3 + (c >> 8 & 255) * 6 + (c & 255); var seen = new HashSet<int>(); foreach (var look in looks.Values) { Assert.That(Light(look.Mire(0xfbeab8)), Is.GreaterThan(Light(look.Mire(0x7a5830)) + 300), look.Id); seen.Add(look.Mire(0xdcba7a)); }
            Assert.That(seen.Count, Is.GreaterThan(10)); Assert.That(looks["desert"].Mire(0xdcba7a), Is.EqualTo(0xdcba7a));
            double White(string look) { var s = new Fixtures(fields["thicket"], looks[look], kit, (a, c) => looks[look].Grass) { Fx = new Effects() }.Stand; int n = 0; for (int v = 0; v < s.Count; v++) if (s.Colour[v * 4] > 200 && s.Colour[v * 4 + 1] > 200 && s.Colour[v * 4 + 2] > 200) n++; return n / (double)s.Count; }
            Assert.That(White("glacier"), Is.InRange(.2, .75)); Assert.That(White("meadow"), Is.LessThan(.15));
        }

        /// <summary>The arena's floor is the dust of its own world, never so bright that fighters are lost on it nor the same in two of them.</summary>
        [Test]
        public void TheArenaIsStrewnWithTheDustOfItsWorld()
        {
            var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var seen = new HashSet<int>();
            foreach (var look in looks.Values) { int c = look.Strewn, l = ((c >> 16 & 255) * 3 + (c >> 8 & 255) * 6 + (c & 255)) / 10; Assert.That(l, Is.InRange(95, 222), look.Id); seen.Add(c); }
            Assert.That(seen.Count, Is.GreaterThan(looks.Count - 5));
        }

        /// <summary>In the middle of the arena lies a mosaic in the colours of stone, along the wall a paved walk; all of it is flat, so that nobody wades through it, and what was left lying keeps to the wall.</summary>
        [Test]
        public void TheArenaHasAMosaicAndAPavedWalk()
        {
            var field = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json"))["arena"]; var kit = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes")));
            foreach (var look in Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")).Values)
            {
                var x = new Fixtures(field, look, kit, (a, c) => 0x60a040) { Fx = new Effects() }; var s = x.Flat; var middle = new HashSet<int>(); var walk = new HashSet<int>();
                for (int v = 0; v < s.Count; v++)
                {
                    double r = Math.Sqrt(s.Pos[v * 3] * s.Pos[v * 3] + s.Pos[v * 3 + 2] * s.Pos[v * 3 + 2]); int c = s.Colour[v * 4] << 16 | s.Colour[v * 4 + 1] << 8 | s.Colour[v * 4 + 2]; Assert.That(s.Pos[v * 3 + 1], Is.LessThan(.06), look.Id); Assert.That(s.Normal[v * 3 + 1], Is.GreaterThan(.99), look.Id);
                    if (r < 2.1) middle.Add(c); else if (r > 14 && r < 15.66) walk.Add(c);
                }
                Assert.That(middle.Count, Is.GreaterThan(8), look.Id); Assert.That(walk.Count, Is.GreaterThan(12), look.Id);
                for (int v = 0; v < x.Stand.Count; v++) Assert.That(Math.Sqrt(x.Stand.Pos[v * 3] * x.Stand.Pos[v * 3] + x.Stand.Pos[v * 3 + 2] * x.Stand.Pos[v * 3 + 2]), Is.GreaterThan(11), look.Id + ": something stands where they fight");
            }
        }

        /// <summary>Reeds grow only where reeds can: a pond of sweets is set about with sticks of candy, one of scrap with pipes, and each world has its own; none is heavier than reeds are.</summary>
        [Test]
        public void EveryWorldHasItsOwnPlantsAtTheWater()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var kit = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes")));
            int Brown(string id, string look, out int all) { var s = new Fixtures(fields[id], looks[look], kit, (a, c) => looks[look].Grass) { Fx = new Effects() }.Stand; int n = 0; for (int v = 0; v < s.Count; v++) if (s.Colour[v * 4] == 0x8a && s.Colour[v * 4 + 1] == 0x58 && s.Colour[v * 4 + 2] == 0x34) n++; all = s.Triangles; return n; } // the heads of the reeds
            foreach (string id in new[] { "lake", "swamp", "ford" })
            {
                Assert.That(Brown(id, "meadow", out int usual), Is.GreaterThan(20), id); Assert.That(Brown(id, "glacier", out _), Is.GreaterThan(20), id);
                foreach (string look in new[] { "candy", "crystal", "junk", "clockwork", "paper", "jelly" }) { Assert.That(Brown(id, look, out int own), Is.EqualTo(0), id + " " + look); Assert.That(own, Is.LessThan(usual * 1.15), id + " " + look); }
            }
        }

        [Test]
        public void ShoresAndStreamsTakeTheColourOfTheirWorld()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var kit = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes")));
            foreach (string id in new[] { "ford", "lake", "swamp", "tide" })
            {
                var seen = new HashSet<string>();
                foreach (string look in new[] { "meadow", "gloom", "glacier", "desert", "candy", "crystal" })
                {
                    var x = new Fixtures(fields[id], looks[look], kit, (a, c) => looks[look].Grass) { Fx = new Effects() }; double r = 0, g = 0, b = 0; int n = 0; var s = x.Flat;
                    for (int v = 0; v < s.Count; v++) { int R = s.Colour[v * 4], G = s.Colour[v * 4 + 1], B = s.Colour[v * 4 + 2]; if (G > R) continue; r += R; g += G; b += B; n++; } Assert.That(n, Is.GreaterThan(20), id + " " + look); seen.Add((int)(r / n / 6) + " " + (int)(g / n / 6) + " " + (int)(b / n / 6));
                }
                Assert.That(seen.Count, Is.GreaterThan(4), id + ": " + string.Join("; ", seen));
            }
        }

        /// <summary>Snow settles on heads in the blizzard and a little where it snows anyway, all is wet in the storm, elsewhere dry and bare.</summary>
        [Test]
        public void SnowSettlesAndRainWets()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json"));
            Assert.That(looks["frost"].Fallen(fields["blizzard"]).snow, Is.GreaterThan(looks["frost"].Fallen(fields["island"]).snow)); Assert.That(looks["frost"].Fallen(fields["island"]).snow, Is.GreaterThan(0));
            foreach (var f in fields.Values) foreach (var l in looks.Values) { var (snow, wet) = l.Fallen(f); Assert.That(wet > 0, Is.EqualTo(f.Storm), f.Id); if (l.Id != "frost" && !f.Blizzard) Assert.That(snow, Is.EqualTo(0), f.Id + " " + l.Id); }
        }

        /// <summary>Water and lava that reach the side of an island pour over it in one sheet, clear of the turf and the rock, down to the sea; the tide does so only while it is in.</summary>
        [Test]
        public void RiversPourOverTheRim()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var keep = Battle.Map; var kit = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes")));
            // the sheet, seen from the side: every height between the ground and the sea is covered, no step of the mesh wider than a few metres, and it faces out
            void Sheet(Shape s, int from, int side, double rim, string what)
            {
                double low = 9, top = -99, near = 99; int down = 0, back = 0;
                for (int i = from; i + 2 < s.Index.Count; i += 3)
                {
                    double P(int k, int a) => s.Pos[s.Index[i + k] * 3 + a]; double ux = P(1, 0) - P(0, 0), uy = P(1, 1) - P(0, 1), uz = P(1, 2) - P(0, 2), vx = P(2, 0) - P(0, 0), vy = P(2, 1) - P(0, 1), vz = P(2, 2) - P(0, 2), nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, l = Math.Sqrt(nx * nx + ny * ny + nz * nz); if (l < 1e-6) continue;
                    double y0 = Math.Min(P(0, 1), Math.Min(P(1, 1), P(2, 1))), y1 = Math.Max(P(0, 1), Math.Max(P(1, 1), P(2, 1))), x = (P(0, 0) + P(1, 0) + P(2, 0)) / 3, z = (P(0, 2) + P(1, 2) + P(2, 2)) / 3; if (x * side < 5 || y0 > -1.2) continue;
                    down++; if (nx * side < 0 && l > .05) back++; low = Math.Min(low, y0); top = Math.Max(top, y1); near = Math.Min(near, rim > 20 ? Math.Sqrt(x * x + z * z) : x * side);
                }
                Assert.That(down, Is.GreaterThan(20), what); Assert.That(low, Is.LessThan(-13), what + " ends in the air"); Assert.That(top, Is.GreaterThan(-.8), what + " begins too low"); Assert.That(near, Is.GreaterThan(rim), what + " runs inside the rock"); Assert.That(back, Is.Zero, what + " shows its back");
            }
            try
            {
                foreach (var (id, rim) in new[] { ("ford", 9.1), ("lava", 26.3) })
                {
                    var f = Battle.Map = fields[id]; var x = new Fixtures(f, looks[f.Theme], kit, (a, c) => 0x60a040); var falls = x.Pools.Where(q => q.shape.Pos.Where((v, i) => i % 3 == 1).Min() < -10).ToList(); Assert.That(falls.Count, Is.EqualTo(id == "ford" ? 2 : 1), id);
                    foreach (var q in falls) { int side = q.shape.Pos.Where((v, i) => i % 3 == 0).Sum() > 0 ? 1 : -1; Sheet(q.shape, 0, side, rim, id); }
                }
                {
                    var f = Battle.Map = fields["tide"]; var x = new Fixtures(f, looks[f.Theme], kit, (a, c) => 0x60a040) { Fx = new Effects() }; var b = new Battle(data, 5); b.Add(new Placement("treant", 0, 0, 14)); b.Add(new Placement("treant", 1, 0, -14)); double dry = 0, wet = 0;
                    while (b.Time < 9) { b.Tick(); double lv = Field.TideLv(b.Time); if (lv > 0 && lv < 1) continue; x.Pose(b, b.Time, Battle.Step); double low = x.Air.Count == 0 ? 0 : x.Air.Pos.Where((v, i) => i % 3 == 1).Min(); if (lv <= 0) dry = Math.Min(dry, low); else wet = Math.Min(wet, low); }
                    Assert.That(dry, Is.GreaterThan(-5), "the falls run dry"); Assert.That(wet, Is.LessThan(-13), "the tide pours over the rim");
                }
            }
            finally { Battle.Map = keep; }
        }

        /// <summary>Bushes give way to whoever pushes through them (their tops are marked as bending, their feet are not), and torn leaves fly.</summary>
        [Test]
        public void BushesGiveWay()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var keep = Battle.Map; var kit = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes")));
            try
            {
                var f = Battle.Map = fields["thicket"]; var x = new Fixtures(f, looks[f.Theme], kit, (a, c) => 0x60a040); int bends = x.Stand.Kind.Count(k => k >= 32), firm = x.Stand.Kind.Count(k => k >= 16 && k < 32); Assert.That(bends, Is.GreaterThan(500)); Assert.That(firm, Is.GreaterThan(100));
                var bush = f.Bush[0]; int Leaves(bool through)
                {
                    var b = new Battle(data, 3); b.Add(new Placement("brawler", 0, bush.X, bush.Z + 4)); b.Add(new Placement("brawler", 1, bush.X, bush.Z - 4)); var fx = new Effects(); fx.Ground(looks[f.Theme], f); int most = 0;
                    if (!through) Battle.Map = fields["island"]; for (int i = 0; i < 150; i++) { b.Tick(); fx.Step(b, Battle.Step); fx.Draw(0, 10, 12); most = Math.Max(most, fx.Shape.Triangles); } Battle.Map = f; return most;
                }
                Assert.That(Leaves(true), Is.GreaterThan(Leaves(false)));
            }
            finally { Battle.Map = keep; }
        }

        /// <summary>The wind leans on the grass while it blows and carries leaves, snow drives across in the blizzard, rain fills the view in the storm and lightning lights the field up; elsewhere it is still.</summary>
        [Test]
        public void TheWeatherIsSeen()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var keep = Battle.Map;
            PropData Kit(string id) => PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/" + id + ".bytes"))); var kit = Kit("fixtures");
            try
            {
                foreach (var (id, least) in new[] { ("wind", 700), ("blizzard", 1000), ("tstorm", 1000), ("island", 0) })
                {
                    var f = fields[id]; Battle.Map = f; var fx = new Effects(); var x = new Fixtures(f, looks[f.Theme], kit, (a, c) => 0x60a040) { Fx = fx }; var b = Fight(data, 5, f); double left = 0, right = 0, flash = 0; int drawn = 0; fx.Draw(0, 14, 18);
                    for (int i = 0; i < 60 * 16; i++)
                    {
                        if (i < 5 || !b.Over) b.Tick(); if (i % 4 != 0) continue; double t = b.Time; x.Pose(b, t, Battle.Step * 4); fx.Draw(0, 14, 18); int n = fx.Shape.Triangles + fx.Mist.Triangles; drawn = Math.Max(drawn, n); Assert.That(n, Is.LessThan(12000), id);
                        Assert.That(fx.Mist.Pos.All(v => !float.IsNaN(v) && Math.Abs(v) < 80), Is.True, id); left = Math.Min(left, x.Gale); right = Math.Max(right, x.Gale); flash = Math.Max(flash, x.Flash);
                    }
                    Assert.That(drawn, least == 0 ? (NUnit.Framework.Constraints.IResolveConstraint)Is.EqualTo(0) : Is.GreaterThan(least), id); Assert.That(right, least == 0 ? (NUnit.Framework.Constraints.IResolveConstraint)Is.EqualTo(0) : Is.GreaterThan(.15), id);
                    if (id == "wind") Assert.That(left, Is.LessThan(-.8), "it turns round"); if (id == "tstorm") Assert.That(flash, Is.GreaterThan(.5)); Assert.That(Look.Cast(f).sun, id == "tstorm" || id == "blizzard" ? (NUnit.Framework.Constraints.IResolveConstraint)Is.LessThan(.8) : Is.EqualTo(1), id);
                }
            }
            finally { Battle.Map = keep; }
        }
        /// <summary>The foam along the tide's shores is one lace from end to end: no gaps, no steps where pieces meet, never wider than a hand or two.</summary>
        [Test]
        public void TheTideIsEdgedWithOneLace()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var kit = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes"))); var keep = Battle.Map;
            try
            {
                var f = Battle.Map = fields["tide"]; var x = new Fixtures(f, looks[f.Theme], kit, (a, c) => 0x60a040) { Fx = new Effects() }; var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var b = new Battle(data, 5); b.Add(new Placement("treant", 0, 0, 14)); b.Add(new Placement("treant", 1, 0, -14)); while (b.Time < 20 && Field.TideLv(b.Time) < 1) b.Tick(); x.Pose(b, b.Time, Battle.Step);
                foreach (int side in new[] { -1, 1 })
                {
                    var foam = Enumerable.Range(0, x.Air.Count).Where(v => x.Air.Colour[v * 4] == 255 && x.Air.Colour[v * 4 + 1] == 255 && x.Air.Colour[v * 4 + 2] == 255 && Math.Abs(x.Air.Pos[v * 3 + 1] - .202) < .001 && x.Air.Pos[v * 3 + 2] * side > Field.TdW - .7).ToList();
                    var rows = foam.GroupBy(v => Math.Round(x.Air.Pos[v * 3], 2)).OrderBy(g => g.Key).Select(g => (at: g.Key, lo: g.Min(v => x.Air.Pos[v * 3 + 2]), hi: g.Max(v => x.Air.Pos[v * 3 + 2]))).Where(g => Math.Abs(g.at) < 23).ToList();
                    Assert.That(rows.Count, Is.GreaterThan(100)); Assert.That(rows.Max(r => r.hi - r.lo), Is.LessThan(.4)); for (int i = 1; i < rows.Count; i++) { Assert.That(rows[i].at - rows[i - 1].at, Is.LessThan(.5)); Assert.That(Math.Abs(side > 0 ? rows[i].hi - rows[i - 1].hi : rows[i].lo - rows[i - 1].lo), Is.LessThan(.2), "no step at " + rows[i].at); }
                }
            }
            finally { Battle.Map = keep; }
        }
        /// <summary>What the look strews on the ground (clover, petals, tiles) keeps off the floors that the field's own things have laid, and there is still some of it elsewhere.</summary>
        [Test]
        public void NothingIsStrewnOnTheFloorOfTheFieldsOwnThings()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); int floored = 0;
            foreach (var f in fields.Values)
            {
                var floors = Fixtures.Floored(f).ToList(); if (floors.Count == 0) continue; floored++;
                foreach (string id in new[] { "bloom", "roses" }) { var plain = new Scenery(f, looks[id], PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/" + id + ".bytes")))); foreach (var (x, z, r) in plain.Strewn) foreach (var q in floors) Assert.That(Math.Sqrt((x - q.x) * (x - q.x) + (z - q.z) * (z - q.z)), Is.GreaterThanOrEqualTo(r + q.r - 1e-6), id); Assert.That(plain.Strewn.Count, Is.GreaterThan(0), id); }
            }
            Assert.That(floored, Is.GreaterThan(8));
        }
        static string Places(Fixtures x) => string.Join(";", x.Parts.Select(p => $"{p.Shown} {p.X:f2} {p.Y:f2} {p.Z:f2} {p.Yaw:f2} {p.Tilt:f2} {p.Roll:f2} {p.SX:f3} {p.SY:f3} {p.Tint}"));
        /// <summary>What a face is made of is one thing all over it: between turf and plain stone, for one, lie the numbers of the sky and of what glows, and a dotted bright line would run there.</summary>
        [Test]
        public void NoFaceIsOfTwoKinds()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var looks = Look.ReadAll(TestFiles.Read("Resources/BattleSim/themes.json")); var kit = PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/fixtures.bytes"))); var bad = new List<string>();
            foreach (var f in fields.Values)
            {
                var x = new Fixtures(f, looks[f.Theme ?? "meadow"], kit, (a, c) => 0x60a040) { Fx = new Effects() }; var s = new Scenery(f, looks[f.Theme ?? "meadow"], PropData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/props/" + (f.Theme ?? "meadow") + ".bytes"))));
                foreach (var (name, m) in new[] { ("flat", x.Flat), ("stand", x.Stand), ("ground", s.Ground), ("cover", s.Cover) }) { int n = 0; for (int t = 0; t < m.Index.Count; t += 3) { double a = m.Kind[m.Index[t]] % 16, b = m.Kind[m.Index[t + 1]] % 16, c = m.Kind[m.Index[t + 2]] % 16; if (Math.Max(a, Math.Max(b, c)) - Math.Min(a, Math.Min(b, c)) > 1) n++; } if (n > 0) bad.Add(f.Id + " " + name + " " + n); }
            }
            Assert.That(bad, Is.Empty);
        }
    }
}
