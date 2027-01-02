using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BattleSim.Core;
using NUnit.Framework;

namespace BattleSim.Tests
{
    /// <summary>The fighters' models and how they move: every file reads, no triangle is inside out, no limb flies off in a fight.</summary>
    public class ModelTests
    {
        static GameData data;
        static readonly Dictionary<string, ModelData> models = new Dictionary<string, ModelData>();

        [OneTimeSetUp]
        public void Load()
        {
            data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json"));
            foreach (var id in data.Units.Keys) { var f = TestFiles.PathOf("Resources/BattleSim/models/" + id + ".bytes"); if (File.Exists(f)) models[id] = ModelData.Read(File.ReadAllBytes(f)); }
        }

        [Test]
        public void EveryFighterHasAModel()
        {
            Assert.That(data.Order.Where(k => !models.ContainsKey(k)), Is.Empty);
            Assert.That(data.Units.Keys.Where(k => !models.ContainsKey(k)), Is.Empty);
        }

        [Test]
        public void TheMeshesAreSound()
        {
            foreach (var kv in models)
            {
                var m = kv.Value; string k = kv.Key;
                Assert.That(m.Scale, Is.InRange(.4f, 2.5f), k);
                for (int i = 0; i < m.Bones.Length; i++) Assert.That(m.Bones[i].Parent, i == 0 ? Is.EqualTo(-1) : Is.InRange(0, i - 1), k + ": a bone comes after its parent");
                foreach (var q in new[] { m.Fine, m.Plain })
                {
                    Assert.That(q.Index.All(i => i < q.Count) && q.Index.Length % 3 == 0, k);
                    Assert.That(q.Bone0.Concat(q.Bone1).All(b => b < m.Bones.Length), k);
                    Assert.That(q.Colour.All(c => c < q.Palette.Length), k);
                    // turned outward: the volume the triangles close in is a positive one, and most agree with the light's normals
                    double vol = 0; int agree = 0, all = q.Index.Length / 3;
                    for (int t = 0; t < q.Index.Length; t += 3)
                    {
                        double[] V(int j) => new double[] { q.Pos[q.Index[t + j] * 3], q.Pos[q.Index[t + j] * 3 + 1], q.Pos[q.Index[t + j] * 3 + 2] };
                        double[] a = V(0), b = V(1), c = V(2), u = { b[0] - a[0], b[1] - a[1], b[2] - a[2] }, w = { c[0] - a[0], c[1] - a[1], c[2] - a[2] }, n = { u[1] * w[2] - u[2] * w[1], u[2] * w[0] - u[0] * w[2], u[0] * w[1] - u[1] * w[0] };
                        vol += (a[0] * n[0] + a[1] * n[1] + a[2] * n[2]) / 6; int o = q.Index[t] * 3;
                        if (n[0] * q.Normal[o] + n[1] * q.Normal[o + 1] + n[2] * q.Normal[o + 2] >= -1e-6) agree++;
                    }
                    Assert.That(vol, Is.GreaterThan(.01), k + ": inside out"); Assert.That(agree / (double)all, Is.GreaterThan(.97), k + ": triangles against their normals");
                }
                Assert.That(m.Fine.Index.Length / 3, Is.LessThan(7000), k); Assert.That(m.Plain.Index.Length / 3, Is.LessThan(2600), k);
            }
        }

        /// <summary>The clasps of the belts tell the trades apart: what sits in the middle of the belt differs in its colours and corners.</summary>
        [Test]
        public void TheClaspsOfTheBeltsDiffer()
        {
            var seen = new HashSet<string>(); int n = 0;
            foreach (var id in "brawler shield archer bomber bee netter banner falcon houndsman drummer hooker hammer spear chief brute shaman axer headsman heaver duelist ranger dancer hawkeye imp storm whirl".Split(' '))
            {
                var m = ModelData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/models/" + id + ".bytes"))); var g = m.Fine; int body = m.Find("body"); double far = 0; var c = new Dictionary<int, int>();
                for (int v = 0; v < g.Count; v++) if (g.Bone0[v] == body && Math.Abs(g.Pos[v * 3]) < .1 && g.Pos[v * 3 + 1] > .7 && g.Pos[v * 3 + 1] < .86) far = Math.Max(far, g.Pos[v * 3 + 2]);
                for (int v = 0; v < g.Count; v++) { if (g.Bone0[v] != body || Math.Abs(g.Pos[v * 3]) > .1 || g.Pos[v * 3 + 1] < .68 || g.Pos[v * 3 + 1] > .88 || g.Pos[v * 3 + 2] < far - .035) continue; var p = g.Palette[g.Colour[v]]; if (p[3] == 0) { int k = p[0] << 16 | p[1] << 8 | p[2]; c[k] = (c.TryGetValue(k, out int q) ? q : 0) + 1; } }
                n++; seen.Add(string.Join(" ", c.OrderBy(q => q.Key).Select(q => q.Key.ToString("x6") + ":" + q.Value)));
            }
            Assert.That(seen.Count, Is.GreaterThan(n - 4), string.Join("\n", seen));
        }

        /// <summary>The braid on the hem of a gown covers the gown: nowhere does the cloth come out through it.</summary>
        [Test]
        public void TheBraidLiesOverTheGown()
        {
            foreach (var (id, hue) in new[] { ("healer", 0x8fb0f0), ("duster", 0x8fb0f0), ("weaver", 0x8fb0f0), ("comet", 0x8fb0f0), ("starspin", 0x8fb0f0), ("sunpriest", 0xf2c94c), ("stargazer", 0xf2c94c), ("gardener", 0x8fb0f0) })
            {
                var m = ModelData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/models/" + id + ".bytes"))); var g = m.Fine; int body = m.Find("body"), seen = 0, bare = 0; var cloth = new List<int>(); var braid = new List<int>(); double foot = 9;
                for (int t = 0; t < g.Index.Length; t += 3) { int v = g.Index[t]; if (g.Bone0[v] == body) foot = Math.Min(foot, g.Pos[v * 3 + 1]); }
                for (int t = 0; t < g.Index.Length; t += 3) { int v = g.Index[t]; if (g.Bone0[v] != body || g.Pos[v * 3 + 1] > foot + .35) continue; var p = g.Palette[g.Colour[v]]; ((p[0] << 16 | p[1] << 8 | p[2]) == hue ? braid : cloth).Add(t); }
                foreach (int t in braid) for (int at = 0; at < 7; at++)
                {
                    double x = 0, y = 0, z = 0; for (int e = 0; e < 3; e++) { int v = g.Index[t + e] * 3; double k = at == 0 ? 1 / 3.0 : at < 4 ? (e == at - 1 ? .6 : .2) : e == at - 4 ? .06 : .47; x += g.Pos[v] * k; y += g.Pos[v + 1] * k; z += g.Pos[v + 2] * k; } double r = Math.Sqrt(x * x + z * z), dx = x / r, dz = z / r; double[] A = new double[3], B = new double[3]; for (int e = 0; e < 3; e++) { A[e] = g.Pos[g.Index[t + 1] * 3 + e] - g.Pos[g.Index[t] * 3 + e]; B[e] = g.Pos[g.Index[t + 2] * 3 + e] - g.Pos[g.Index[t] * 3 + e]; } double nx = A[1] * B[2] - A[2] * B[1], ny = A[2] * B[0] - A[0] * B[2], nz = A[0] * B[1] - A[1] * B[0], nl = Math.Sqrt(nx * nx + ny * ny + nz * nz); if (y > foot + .1 || (nx * dx + nz * dz) / nl < .6) continue; seen++; // its lips turn inwards
                    foreach (int q in cloth)
                    {
                        double[] u = new double[3], h = new double[3], w = new double[3]; for (int e = 0; e < 3; e++) { int v = g.Index[q + e] * 3; u[e] = g.Pos[v] * dx + g.Pos[v + 2] * dz; h[e] = g.Pos[v + 1] - y; w[e] = g.Pos[v] * dz - g.Pos[v + 2] * dx; }
                        double d = (h[1] - h[0]) * (w[2] - w[0]) - (h[2] - h[0]) * (w[1] - w[0]); if (Math.Abs(d) < 1e-9) continue; double a = (-h[0] * (w[2] - w[0]) + (h[2] - h[0]) * w[0]) / d, b = (-(h[1] - h[0]) * w[0] + h[0] * (w[1] - w[0])) / d; if (a < 0 || b < 0 || a + b > 1) continue;
                        double far = u[0] + (u[1] - u[0]) * a + (u[2] - u[0]) * b; if (far > r + .0005 && far < r + .05) { bare++; break; }
                    }
                }
                Assert.That(seen, Is.GreaterThan(20), id); Assert.That(bare, Is.LessThan(1), id + " " + bare + " of " + seen);
            }
        }

        /// <summary>No two trades of the people stand in the same boots: what they wear below the knee differs in its colours.</summary>
        [Test]
        public void EveryTradeHasBootsOfItsOwn()
        {
            var seen = new Dictionary<string, string>();
            foreach (var id in "brawler shield archer healer bomber bee netter banner falcon houndsman drummer hooker hammer spear chief goblin trapper headhunter huckster sharper brute shaman axer headsman heaver duelist thunder miner smith warden winch".Split(' '))
            {
                var m = ModelData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/models/" + id + ".bytes"))); int l = m.Find("kneeL"), r = m.Find("kneeR"); Assert.That(l >= 0 && r >= 0, id); var c = new Dictionary<int, int>();
                for (int v = 0; v < m.Fine.Count; v++) { int b = m.Fine.Bone0[v]; if (b != l && b != r) continue; var p = m.Fine.Palette[m.Fine.Colour[v]]; int k = p[0] << 16 | p[1] << 8 | p[2]; c[k] = (c.TryGetValue(k, out int n) ? n : 0) + 1; }
                string look = string.Join(" ", c.OrderByDescending(q => q.Value).Take(3).Select(q => q.Key.ToString("x6")).OrderBy(q => q, StringComparer.Ordinal)); Assert.That(c.Count, Is.GreaterThan(2), id); Assert.That(seen.TryGetValue(look, out var other), Is.False, id + " as " + other); seen[look] = id;
            }
        }

        /// <summary>Every point is held by a bone that holds at least one of its neighbours too: a point alone on a bone of its own is torn out of the skin when he moves.</summary>
        [Test]
        public void NoPointIsTornOutOfTheSkin()
        {
            var bad = new List<string>();
            foreach (var kv in models)
                foreach (var q in new[] { kv.Value.Fine, kv.Value.Plain })
                {
                    bool met(int v, int u) => q.Bone0[v] == q.Bone0[u] || q.Share[u] < 1 && q.Bone1[u] == q.Bone0[v] || q.Share[v] < 1 && q.Bone1[v] == q.Bone0[u];
                    var kept = new bool[q.Count]; var used = new bool[q.Count];
                    for (int t = 0; t < q.Index.Length; t += 3) for (int j = 0; j < 3; j++) { int v = q.Index[t + j]; used[v] = true; if (met(v, q.Index[t + (j + 1) % 3]) || met(v, q.Index[t + (j + 2) % 3])) kept[v] = true; }
                    if (q == kv.Value.Plain) { /* corners that stand together there are one point */ (int, int, int, int) At(int v) => ((int)Math.Round(q.Pos[v * 3] * 2000), (int)Math.Round(q.Pos[v * 3 + 1] * 2000), (int)Math.Round(q.Pos[v * 3 + 2] * 2000), q.Bone0[v]); var fine = new HashSet<(int, int, int, int)>(Enumerable.Range(0, q.Count).Where(v => kept[v]).Select(At)); for (int v = 0; v < q.Count; v++) kept[v] |= fine.Contains(At(v)); }
                    int lost = Enumerable.Range(0, q.Count).Count(v => used[v] && !kept[v]); if (lost > 0) bad.Add($"{kv.Key}: {lost}");
                }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>Everyone but the two engines has eyes of his own; they blink now and then, screw up at a blow and shut for one who has fallen.</summary>
        [Test]
        public void NoTwoAreQuiteAlike()
        {
            Assert.That(Kin.Seed(1.5, -7, 0), Is.EqualTo(Kin.Seed(1.5, -7, 0))); Assert.That(Kin.Of("people", "brawler", 0, models["brawler"]), Is.SameAs(Kin.Plain), "portraits show the plain look");
            foreach (var kv in models.Where(q => data.Order.Contains(q.Key)))
            {
                string k = kv.Key, race = data.Unit(k).Race; var skins = new HashSet<string>(); var hairs = new HashSet<string>(); var sizes = new HashSet<float>();
                for (int i = 0; i < 40; i++)
                {
                    int seed = Kin.Seed((i % 8 - 4) * 1.3, 6 + i / 8 * 1.3, i & 1); Assert.That(seed, Is.Not.Zero); var a = Kin.Of(race, k, seed, kv.Value); var b = Kin.Of(race, k, seed, kv.Value);
                    Assert.That(a.Skin, Is.EqualTo(b.Skin), k); Assert.That(a.Hair, Is.EqualTo(b.Hair), k); Assert.That(a.Tall, Is.EqualTo(b.Tall).And.InRange(.95f, 1.05f), k); Assert.That(a.Broad, Is.EqualTo(b.Broad).And.InRange(.96f, 1.05f), k);
                    Assert.That(a.Skin.Concat(a.Hair), Is.All.InRange(.04f, 7f), k); skins.Add(string.Join(" ", a.Skin)); hairs.Add(string.Join(" ", a.Hair)); sizes.Add(a.Tall);
                }
                if (sizes.Count == 1) continue; // engines and jellies are all alike
                Assert.That(sizes.Count, Is.GreaterThan(30), k); if (race == null || race == "people") { if (Marked(kv.Value, 4)) Assert.That(skins.Count, Is.GreaterThan(20), k); if (Marked(kv.Value, 5)) Assert.That(hairs.Count, Is.GreaterThan(20), k); }
            }
            foreach (var k in new[] { "brawler", "archer", "healer", "thunder", "rider" }) Assert.That(Marked(models[k], 4) && Marked(models[k], 5), k + " has skin and hair of his own");
        }
        static bool Marked(ModelData m, int mark) => m.Fine.Palette.Any(p => p[3] == mark) && m.Plain.Palette.Any(p => p[3] == mark);

        [Test]
        public void TheirEyesLive()
        {
            Assert.That(models.Where(q => q.Value.Find("eyes") < 0).Select(q => q.Key), Is.Empty);
            foreach (var kv in models)
            {
                int e = kv.Value.Find("lidL"); if (e < 0) e = kv.Value.Find("eyes"); if (e < 0) continue; var bone = kv.Value.Bones[e]; Assert.That(kv.Value.Fine.Bone0.Count(q => q == e), Is.InRange(16, 700), kv.Key);
                var m = new FighterMotion(kv.Value, kv.Key, 3); int shut = 0, wide = 0; for (int i = 0; i < 60 * 20; i++) { m.Step(null, 1 / 60.0); float y = m.Bones[e].SY / bone.Scl[1]; if (i < 55) Assert.That(y, Is.EqualTo(1).Within(1e-4), kv.Key); if (y < .3) shut++; else if (y > .98) wide++; }
                Assert.That(shut, Is.InRange(8, 400), kv.Key); /* some of the beasts doze */ Assert.That(wide, Is.GreaterThan(500), kv.Key);
            }
            var b = new Battle(data, 5); for (int i = 0; i < 4; i++) { b.Add(new Placement("brawler", 0, i * 1.4 - 2, 2)); b.Add(new Placement("brute", 1, i * 1.4 - 2, -2)); }
            var figures = b.Fighters.ToDictionary(f => f, f => new FighterMotion(models[f.Def.Id], f.Def.Id, f.GetHashCode())); double least = 1; int down = 0;
            for (int i = 0; i < 60 * 40; i++) { b.Tick(); foreach (var q in figures) { q.Value.Step(q.Key, Battle.Step); if (!q.Key.Dead && q.Value.Hit > .5f) least = Math.Min(least, q.Value.Open); if (q.Key.Dead && q.Key.DeadT > 1.5 && q.Key.DeadT < 8) { down++; Assert.That(q.Value.Open, Is.LessThan(.12f), q.Key.Def.Id); } } }
            Assert.That(least, Is.LessThan(.5)); Assert.That(down, Is.GreaterThan(0));
        }

        /// <summary>The blade is at the foe when the harm is dealt, not after it.</summary>
        [Test]
        public void BlowsLandWhenTheyHurt()
        {
            int all = 0, good = 0; var ids = new[] { "brawler", "shield", "brute", "knight", "skeleton", "goblin", "troll", "chameleon", "spear", "alpha", "miner", "scale" };
            for (int g = 0; g < 6; g++)
            {
                var b = new Battle(data, (uint)g + 3); for (int i = 0; i < 10; i++) b.Add(new Placement(ids[(i * 5 + g) % 12], i % 2, i / 2 * 1.5 - 3, i % 2 == 0 ? 3 : -3));
                var figures = b.Fighters.ToDictionary(f => f, f => (new FighterMotion(models[f.Def.Id], f.Def.Id, 1), new[] { 0.0 }));
                for (int i = 0; i < 60 * 25 && !(b.Over && b.Time > .1); i++)
                {
                    b.Tick(); foreach (var q in figures)
                    {
                        var (m, last) = q.Value; m.Step(q.Key, Battle.Step); if (q.Key.Dead || q.Key.Def.Kind != "melee") continue;
                        if (q.Key.Attacking > last[0] + 1e-6 && q.Key.Attacking <= .35) { all++; if (m.Swung > .08 && m.Swung < .5) good++; } last[0] = q.Key.Attacking;
                    }
                }
            }
            Assert.That(all, Is.GreaterThan(150)); Assert.That(good / (double)all, Is.GreaterThan(.7), good + " of " + all);
        }

        [Test]
        public void EveryoneHasBlowsOfHisOwn()
        {
            var kinds = new HashSet<Swing>(); var orders = new HashSet<string>(); int melee = 0;
            foreach (var id in data.Order)
            {
                if (data.Unit(id).Kind != "melee" || models[id].Find("legL") < 0) continue; melee++;
                var row = Enumerable.Range(0, 12).Select(i => Swings.Of(id, i)).ToArray(); foreach (var s in row) kinds.Add(s); orders.Add(string.Join(" ", row));
            }
            Assert.That(kinds.Count, Is.EqualTo(Enum.GetValues(typeof(Swing)).Length), "no blow is left unused"); Assert.That(orders.Count, Is.GreaterThan(35), "of " + melee);
        }

        [Test]
        public void BlowsAndSpellsAreSmooth()
        {
            var bad = new List<string>();
            foreach (var id in data.Order)
            {
                var m = models[id]; int body = m.Find("body"), head = m.Find("headB"); if (m.Find("legL") < 0 || body < 0 || head < 0) continue;
                var b = new Battle(data, 9); b.Add(new Placement(id, 0, 0, 2)); b.Add(new Placement("shield", 0, 1.5, 2)); b.Add(new Placement("treant", 1, 0, -2)); b.Tick();
                var f = b.Fighters.First(u => u.Def.Id == id); var mo = new FighterMotion(m, id, 2); double most = 0, high = 0; float[] was = null;
                for (int i = 0; i < 60 * 9 && !b.Over && !f.Dead; i++)
                {
                    b.Tick(); mo.Step(f, Battle.Step); float[] now = new float[8]; for (int k = 0; k < 2; k++) { var p = mo.Bones[k == 0 ? body : head]; FighterMotion.Turn(p.RX, p.RY, p.RZ, out now[k * 4], out now[k * 4 + 1], out now[k * 4 + 2], out now[k * 4 + 3]); }
                    bool calm = f.Y < .05 && f.IceT <= 0 && f.StoneT <= 0 && f.SleepT <= 0 && f.SpinT <= 0 && f.DodgeT <= 0 && !f.Shifted; high = Math.Max(high, calm ? mo.Bones[body].Y - m.Bones[body].Pos[1] : 0);
                    if (was != null && calm) for (int k = 0; k < 2; k++) { double d = 0; for (int a = 0; a < 4; a++) d += now[k * 4 + a] * was[k * 4 + a]; most = Math.Max(most, 2 * Math.Acos(Math.Min(1, Math.Abs(d)))); }
                    was = now;
                }
                if (most > .85 || high > .75) bad.Add($"{id}: turns {most:0.00}, rises {high:0.00}");
            }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>From behind and from the front, seen from above as in a battle, everyone shows his army's colour: the part of what is seen that wears it.</summary>
        [Test]
        public void EverybodyShowsHisColours()
        {
            const int n = 64; var bad = new List<string>();
            foreach (var id in data.Order)
            {
                var m = models[id].Fine; var part = new double[2]; double cp = Math.Cos(.66), sp = Math.Sin(.66);
                for (int side = 0; side < 2; side++)
                {
                    int sg = side == 0 ? 1 : -1, count = m.Count; var u = new double[count]; var v = new double[count]; var w = new double[count]; double u0 = 99, v0 = 99, u1 = -99, v1 = -99;
                    for (int i = 0; i < count; i++) { double x = m.Pos[i * 3] * sg, y = m.Pos[i * 3 + 1], z = m.Pos[i * 3 + 2] * sg; u[i] = x; v[i] = y * cp - z * sp; w[i] = y * sp + z * cp; u0 = Math.Min(u0, u[i]); u1 = Math.Max(u1, u[i]); v0 = Math.Min(v0, v[i]); v1 = Math.Max(v1, v[i]); }
                    double k = (n - 2) / Math.Max(u1 - u0, v1 - v0); var near = new double[n * n]; var what = new byte[n * n];
                    for (int t = 0; t < m.Index.Length; t += 3)
                    {
                        int a = m.Index[t], b = m.Index[t + 1], c = m.Index[t + 2]; double ax = (u[a] - u0) * k, ay = (v[a] - v0) * k, bx = (u[b] - u0) * k - ax, by = (v[b] - v0) * k - ay, cx = (u[c] - u0) * k - ax, cy = (v[c] - v0) * k - ay, det = bx * cy - cx * by; if (Math.Abs(det) < 1e-9) continue;
                        int own = new[] { a, b, c }.Count(i => { int q = m.Palette[m.Colour[i]][3]; return q > 0 && q < 4; });
                        for (int y = (int)Math.Ceiling(ay + Math.Min(0, Math.Min(by, cy))); y <= ay + Math.Max(0, Math.Max(by, cy)); y++) for (int x = (int)Math.Ceiling(ax + Math.Min(0, Math.Min(bx, cx))); x <= ax + Math.Max(0, Math.Max(bx, cx)); x++)
                        {
                            double p = ((x - ax) * cy - cx * (y - ay)) / det, r = (bx * (y - ay) - (x - ax) * by) / det; if (p < 0 || r < 0 || p + r > 1) continue;
                            double depth = 100 + w[a] * (1 - p - r) + w[b] * p + w[c] * r; if (depth <= near[y * n + x]) continue; near[y * n + x] = depth; what[y * n + x] = (byte)(own >= 2 ? 2 : 1);
                        }
                    }
                    part[side] = what.Count(q => q == 2) / (double)Math.Max(1, what.Count(q => q > 0));
                }
                if (Math.Min(part[0], part[1]) < .025) bad.Add($"{id}: {part[0]:0.000} before, {part[1]:0.000} behind");
            }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>Between two blows he holds his weapon up before him, not through the foe, and shrinks from the blow he sees coming.</summary>
        [Test]
        public void HeGuardsHimselfBetweenTheBlows()
        {
            var bad = new List<string>();
            foreach (var id in new[] { "knight", "brawler", "brute", "duelist", "goblin" })
            {
                var m = models[id]; int arm = m.Find("armR"), elb = m.Find("elbowR"), leg = m.Find("kneeL"), body = m.Find("body");
                var b = new Battle(data, 9); b.Add(new Placement(id, 0, 0, 1)); b.Add(new Placement("shield", 1, 0, -1)); b.Tick(); var f = b.Fighters.First(u => u.Team == 0); var mo = new FighterMotion(m, id, 2); double up = 0, still = 9, moved = -9; int n = 0;
                for (int i = 0; i < 60 * 12 && !b.Over && !f.Dead; i++)
                {
                    b.Tick(); mo.Step(f, Battle.Step); if (f.Target == null || f.Attacking > 0 || f.Cd < .35 || f.Cd > f.Def.Cooldown - .45) continue;
                    up += mo.Bones[arm].RX + mo.Bones[elb].RX; n++; double q = mo.Bones[leg].RX + Math.Abs(mo.Bones[body].RZ); still = Math.Min(still, q); moved = Math.Max(moved, q);
                }
                if (n > 0 && up / n > -.6 || n > 0 && moved - still < .1) bad.Add($"{id}: arm {up / n:0.00}, moves {moved - still:0.00}");
            }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>Whoever goes over the edge beats the air and turns over without a jerk until the water has him; he never lies down on nothing.</summary>
        [Test]
        public void NobodyLiesDownInMidAir()
        {
            var bad = new List<string>(); int fell = 0;
            foreach (var id in data.Order)
            {
                if (data.Unit(id).Has("fly") || models[id].Find("root") < 0) continue; var m = models[id]; int root = m.Find("root"), arm = m.Find("legL");
                var b = new Battle(data, 9); b.Add(new Placement(id, 0, 0, 3)); b.Add(new Placement("shield", 0, 3, 6)); b.Add(new Placement("shield", 1, 0, -12)); for (int i = 0; i < 30; i++) b.Tick();
                var f = b.Fighters.First(u => u.Def.Id == id); var mo = new FighterMotion(m, id, 2); mo.Step(f, Battle.Step); f.X = 27.5; f.KX = 3; double most = 0, lain = 0, least = 9, last = 9, turned = 0; float[] was = null; int n = 0;
                for (int i = 0; i < 120 && !f.Removed; i++)
                {
                    b.Tick(); mo.Step(f, Battle.Step); if (f.Y > -.1 || f.Removed) continue; n++; var p = mo.Bones[root]; var now = new float[4]; FighterMotion.Turn(p.RX, p.RY, p.RZ, out now[0], out now[1], out now[2], out now[3]);
                    if (was != null) { double d = 0; for (int a = 0; a < 4; a++) d += now[a] * was[a]; d = 2 * Math.Acos(Math.Min(1, Math.Abs(d))); most = Math.Max(most, d); turned += d; }
                    was = now; lain = Math.Max(lain, mo.Fallen); if (arm >= 0) { least = Math.Min(least, mo.Bones[arm].RX); last = last > 8 ? mo.Bones[arm].RX : Math.Max(last, mo.Bones[arm].RX); }
                    if (mo.Bones.Any(q => float.IsNaN(q.X + q.Y + q.Z + q.RX + q.RY + q.RZ))) most = 99;
                }
                if (n < 20) continue; fell++; if (most > .3 || lain > .05 || turned < .4 || arm >= 0 && last - least < .5) bad.Add($"{id}: jerks {most:0.00}, lies {lain:0.00}, turns {turned:0.00}, kicks {last - least:0.00}");
            }
            TestContext.WriteLine($"{fell} went over the edge"); Assert.That(bad, Is.Empty); Assert.That(fell, Is.GreaterThan(100));
        }

        /// <summary>Sleep, a faint, dizziness, fear and a net come over a fighter and leave him softly: no bone snaps from one pose to another; asleep, a man is down on his knees.</summary>
        [Test]
        public void PlightsComeAndGoSoftly()
        {
            var bad = new List<string>(); int men = 0;
            foreach (var id in data.Order)
                foreach (string what in new[] { "sleep", "faint", "daze", "fear", "net", "cough", "muddle", "poison", "glaze" })
                {
                    var m = models[id]; int body = m.Find("body"), arm = m.Find("armL"), root = m.Find("root"); if (m.Find("legL") < 0 || body < 0 || arm < 0 || root < 0) continue; if (what == "sleep") men++;
                    var b = new Battle(data, 9); b.Add(new Placement(id, 0, 0, 14)); b.Add(new Placement("shield", 1, 0, -14)); var f = b.Fighters.First(u => u.Def.Id == id); var mo = new FighterMotion(m, id, 2); float[] was = null; double most = 0, low = 0; int[] at = { body, arm, root };
                    for (int i = 0; i < 150; i++)
                    {
                        if (i >= 50 && i < 110) { switch (what) { case "sleep": f.SleepT = .05; break; case "faint": f.SunT = .05; break; case "daze": f.Daze = .05; break; case "fear": f.FearT = .05; break; case "cough": f.Cough = .05; break; case "muddle": f.ConfT = .05; break; case "poison": f.VenomT = .05; break; case "glaze": f.SlickT = .05; break; default: f.Net = .05; break; } }
                        b.Tick(); mo.Step(f, Battle.Step); var now = new float[12]; for (int k = 0; k < 3; k++) { var p = mo.Bones[at[k]]; FighterMotion.Turn(p.RX, p.RY, p.RZ, out now[k * 4], out now[k * 4 + 1], out now[k * 4 + 2], out now[k * 4 + 3]); }
                        if (was != null && i > 45) for (int k = 0; k < 3; k++) { double d = 0; for (int a = 0; a < 4; a++) d += now[k * 4 + a] * was[k * 4 + a]; most = Math.Max(most, 2 * Math.Acos(Math.Min(1, Math.Abs(d)))); }
                        was = now; if (i == 105) low = m.Bones[body].Pos[1] - mo.Bones[body].Y;
                    }
                    if (most > .85 || what == "sleep" && low < .2 && id != "ghost" && id != "genie") // those two float
                        bad.Add($"{id} {what}: {most:0.00}, down {low:0.00}");
                }
            TestContext.WriteLine(men + " on two legs"); Assert.That(bad, Is.Empty); Assert.That(men, Is.GreaterThan(90));
        }

        [Test]
        public void BeastsLieDownToSleep()
        {
            var bad = new List<string>(); int beasts = 0;
            foreach (var id in data.Order)
            {
                var m = models[id]; int body = m.Find("body"), leg = m.Find("leg0"), shin = m.Find("shin0"); if (body < 0 || leg < 0 || shin < 0 || m.Find("rider") >= 0) continue; beasts++;
                var b = new Battle(data, 9); b.Add(new Placement(id, 0, 0, 14)); b.Add(new Placement("shield", 1, 0, -14)); var f = b.Fighters.First(u => u.Def.Id == id); var mo = new FighterMotion(m, id, 2); double low = 0, most = 0, was = double.NaN, late = 0;
                for (int i = 0; i < 190; i++)
                {
                    if (i >= 50 && i < 110) f.SleepT = .05; b.Tick(); mo.Step(f, Battle.Step); double y = mo.Bones[body].Y; if (i > 45) most = Math.Max(most, Math.Abs(y - was)); was = y;
                    if (i == 105) low = m.Bones[body].Pos[1] - y; if (i == 189) late = m.Bones[body].Pos[1] - y;
                }
                double hip = m.Bones[leg].Pos[1]; if (low < hip * .25 || most > hip * .2 || late > hip * .2) bad.Add($"{id}: down {low:0.00} of {hip:0.00}, at once {most:0.00}, after {late:0.00}");
            }
            TestContext.WriteLine(beasts + " beasts"); Assert.That(bad, Is.Empty); Assert.That(beasts, Is.GreaterThan(4));
        }

        /// <summary>Who joins late gets up, climbs out or unfolds; a moment later nothing tells him from the others.</summary>
        [Test]
        public void NewcomersMakeAnEntrance()
        {
            var bad = new List<string>(); int seen = 0;
            foreach (Coming how in Enum.GetValues(typeof(Coming)))
                foreach (var id in how == Coming.Body ? data.Order.ToArray() : new[] { "bones", "brawler", "ant", "slimelet", "sprout", "hound", "rider" })
                {
                    if (how == Coming.None) continue; var m = models[id]; int root = m.Find("root"); if (root < 0) continue; var way = new List<float[]>[2]; seen++;
                    for (int twin = 0; twin < 2; twin++)
                    {
                        var b = new Battle(data, 9); b.Add(new Placement(id, 0, 0, 14)); b.Add(new Placement("shield", 1, 0, -14)); var f = b.Fighters.First(u => u.Def.Id == id); if (twin == 1) f.Comes = how; var mo = new FighterMotion(m, id, 2); way[twin] = new List<float[]>();
                        for (int i = 0; i < 90; i++) { b.Tick(); mo.Step(f, Battle.Step); var p = mo.Bones[root]; way[twin].Add(new[] { p.RX, p.RY, p.RZ, p.Y, p.SX, p.SY }); }
                    }
                    double first = 0, last = 0, jump = 0; for (int k = 0; k < 6; k++) { first = Math.Max(first, Math.Abs(way[1][0][k] - way[0][0][k])); for (int i = 78; i < 90; i++) last = Math.Max(last, Math.Abs(way[1][i][k] - way[0][i][k])); for (int i = 1; i < 90; i++) jump = Math.Max(jump, Math.Abs(way[1][i][k] - way[1][i - 1][k])); }
                    if (first < .3 || last > .01 || jump > .6) bad.Add($"{id} {how}: at first {first:0.00}, at last {last:0.00}, at once {jump:0.00}");
                }
            TestContext.WriteLine(seen + " entrances"); Assert.That(bad, Is.Empty);
        }

        /// <summary>Who is swallowed flies into the jaws and is not simply gone; the worm's neck holds together when it lunges.</summary>
        [Test]
        public void TheWormSwallowsForAllToSee()
        {
            var b = new Battle(data, 5); b.Add(new Placement("sandworm", 0, 0, 5)); for (int i = 0; i < 3; i++) b.Add(new Placement("headsman", 1, i - 1, -5)); var worm = b.Fighters[0]; var m = models["sandworm"]; var jaws = new FighterMotion(m, "sandworm", 1); int head = m.Find("headP"), neck = m.Find("leg3"), throat = m.Find("leg1");
            var folk = b.Fighters.Skip(1).ToDictionary(f => f, f => new FighterMotion(models["headsman"], "headsman", 2)); var at = new Dictionary<Fighter, (double x, double z)>(); double leap = 0, gap = 0, lump = 0; int gulped = 0, flying = 0, spat = 0; double rest = m.Bones[head].Pos[2] - m.Bones[neck].Pos[2];
            for (int i = 0; i < 1200 && (i < 5 || !b.Over); i++)
            {
                b.Tick(); if (worm.Dead) break; jaws.Step(worm, Battle.Step); gap = Math.Max(gap, jaws.Bones[head].Z - jaws.Bones[neck].Z - rest); lump = Math.Max(lump, jaws.Bones[throat].SX);
                foreach (var q in folk)
                {
                    var f = q.Key; if (f.Dead || f.Removed) continue; q.Value.Place(f, out var x, out _, out var z); bool inside = f.Inside != null; if (inside && at.TryGetValue(f, out var o)) { leap = Math.Max(leap, Math.Sqrt((x - o.x) * (x - o.x) + (z - o.z) * (z - o.z))); if (!q.Value.Swallowed(f)) flying++; else gulped++; }
                    if (!inside && gulped > 0 && at.ContainsKey(f)) spat++; at[f] = (x, z); q.Value.Step(f, Battle.Step);
                }
            }
            TestContext.WriteLine($"leap {leap:0.00}, gap {gap:0.00}, lump {lump:0.00}, in the air {flying}, inside {gulped}, after {spat}");
            Assert.That(gulped, Is.GreaterThan(30)); Assert.That(flying, Is.GreaterThan(5)); Assert.That(leap, Is.LessThan(.6), "he jumps on his way into the jaws"); Assert.That(gap, Is.LessThan(.3), "the head comes off its neck"); Assert.That(lump, Is.GreaterThan(1.2), "no lump in its throat");
        }

        /// <summary>In a boa's rings or a kraken's arm he struggles, thrown by a bouncer he turns over; it all comes on and passes off without a jerk.</summary>
        [Test]
        public void TheSeizedStruggleAndTheHurledTurnOver()
        {
            var bad = new List<string>();
            foreach (var by in new[] { "boa", "kraken", "bouncer" }) foreach (var id in new[] { "brawler", "archer", "hound" })
                {
                    var b = new Battle(data, 5); b.Add(new Placement(by, 0, 0, 4)); for (int i = 0; i < 2; i++) b.Add(new Placement(id, 1, i * 2 - 1, -4)); var m = models[id]; int root = m.Find("root"); int seized = 0; double jerk = 0, most = 0;
                    var folk = b.Fighters.Skip(1).ToDictionary(f => f, f => new FighterMotion(m, id, 2)); var was = new Dictionary<Fighter, float>();
                    for (int i = 0; i < 900 && (i < 5 || !b.Over); i++)
                    {
                        b.Tick(); foreach (var q in folk)
                        {
                            var f = q.Key; if (f.Dead || f.Removed) continue; q.Value.Step(f, Battle.Step); if (f.BcBy != null || f.GrabT > 0 || f.VY > 6.4) seized++; float rx = q.Value.Bones[root].RX; most = Math.Max(most, Math.Abs(rx));
                            if (was.TryGetValue(f, out var o)) jerk = Math.Max(jerk, Math.Abs(Math.IEEERemainder(rx - o, Math.PI * 2))); was[f] = rx;
                        }
                    }
                    TestContext.WriteLine($"{by} {id}: seized {seized}, leans {most:0.00}, at once {jerk:0.00}");
                    if (seized == 0 && id == "archer") bad.Add($"{by} never seizes a {id}"); if (seized > 0 && (jerk > .7 || most < (by == "bouncer" ? 3 : .05))) bad.Add($"{by} {id}: leans {most:0.00}, at once {jerk:0.00}");
                }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>On the way to the foe many shout, the weapon over the head; the arm goes up and comes down without a jerk.</summary>
        [Test]
        public void OnTheWayTheyShoutAWarCry()
        {
            var bad = new List<string>(); int up = 0, all = 0;
            foreach (var id in data.Order)
            {
                var d = data.Unit(id); var m = models[id]; int arm = m.Find("armR"); if (arm < 0 || m.Find("legL") < 0 || d.Kind != "melee") continue;
                for (int seed = 0; seed < 4; seed++)
                {
                    var b = new Battle(data, 9); b.Add(new Placement(id, 0, 0, 12)); b.Add(new Placement("shield", 1, 0, -12)); var f = b.Fighters[0]; var mo = new FighterMotion(m, id, seed); double was = double.NaN, jerk = 0, top = 0; all++;
                    for (int i = 0; i < 110; i++) { b.Tick(); mo.Step(f, Battle.Step); if (mo.Swung < 1) break; double x = mo.Bones[arm].RX; if (!double.IsNaN(was)) jerk = Math.Max(jerk, Math.Abs(x - was)); was = x; top = Math.Min(top, x); }
                    if (top < -2.3) up++; if (jerk > .6) bad.Add($"{id} {seed}: {jerk:0.00}");
                }
            }
            TestContext.WriteLine($"{up} of {all} raise the weapon"); Assert.That(up, Is.GreaterThan(all / 4)); Assert.That(bad, Is.Empty);
        }

        [Test]
        public void WaitingTheyKeepThemselvesBusy()
        {
            var bad = new List<string>(); int moved = 0;
            foreach (var id in data.Order)
            {
                var m = models[id]; int body = m.Find("body"), head = m.Find("headB") < 0 ? m.Find("headP") : m.Find("headB"); if (body < 0) continue;
                var mo = new FighterMotion(m, id, 4) { Race = data.Unit(id).Race ?? "people" }; double most = 0, far = 0; float[] was = null, first = null;
                for (int i = 0; i < 60 * 40; i++)
                {
                    mo.Step(null, 1 / 60.0); var now = new float[8]; for (int k = 0; k < 2; k++) { if (k == 1 && head < 0) continue; var p = mo.Bones[k == 0 ? body : head]; FighterMotion.Turn(p.RX, p.RY, p.RZ, out now[k * 4], out now[k * 4 + 1], out now[k * 4 + 2], out now[k * 4 + 3]); }
                    double Apart(float[] q) { double w = 0; for (int k = 0; k < (head < 0 ? 1 : 2); k++) { double d = 0; for (int a = 0; a < 4; a++) d += now[k * 4 + a] * q[k * 4 + a]; w = Math.Max(w, 2 * Math.Acos(Math.Min(1, Math.Abs(d)))); } return w; }
                    first = first ?? now; if (was != null) most = Math.Max(most, Apart(was)); far = Math.Max(far, Apart(first)); was = now;
                }
                if (most > .3) bad.Add($"{id}: {most:0.00}"); if (far > .3) moved++;
            }
            Assert.That(bad, Is.Empty, "nobody jerks"); Assert.That(moved, Is.GreaterThan(100));
        }

        [Test]
        public void TheBowstringGoesWithTheHand()
        {
            foreach (var id in new[] { "archer", "ranger", "hawkeye", "were", "steppe" })
            {
                var m = models[id]; int cord = m.Find("string"), nock = m.Find("nock"); Assert.That(Math.Min(cord, nock), Is.GreaterThan(0), id); double rest = m.Bones[cord].Pos[2];
                var b = new Battle(data, 4); b.Add(new Placement(id, 0, 0, 5)); b.Add(new Placement("treant", 1, 0, -5)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == id); var mo = new FighterMotion(m, id, 2); double most = 0, last = 0; int shots = 0, bare = 0, was = f.Blows;
                for (int i = 0; i < 60 * 8 && !b.Over && !f.Dead && !f.Shifted; i++)
                {
                    b.Tick(); mo.Step(f, Battle.Step); double back = rest - mo.Bones[cord].Z; most = Math.Max(most, back);
                    if (f.Blows != was) { was = f.Blows; if (last > .15) shots++; if (mo.Bones[nock].Off) bare++; } last = back;
                }
                TestContext.WriteLine($"{id}: drawn {most:0.00}, {shots} shots with the string drawn, {bare} arrows gone"); Assert.That(most, Is.InRange(.25, .6), id); Assert.That(shots, Is.GreaterThan(1), id); Assert.That(bare, Is.GreaterThanOrEqualTo(shots), id);
            }
        }

        [Test]
        public void MachinesAreWoundUpAgain()
        {
            foreach (var id in new[] { "catapult", "ballista" })
            {
                var m = models[id]; int moves = m.Find(id == "catapult" ? "arm" : "string"), stone = m.Find("stone"), winch = m.Find("winch"); Assert.That(Math.Min(moves, winch), Is.GreaterThan(0), id);
                var b = new Battle(data, 4); b.Add(new Placement(id, 0, 0, 9)); b.Add(new Placement("treant", 1, 0, -8)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == id); var mo = new FighterMotion(m, id, 2);
                double Drawn() => id == "catapult" ? mo.Bones[moves].RX : mo.Bones[moves].Z - m.Bones[moves].Pos[2]; double far = 0, back = 0, was = 0, spin = 0, turned = 0; int shots = 0, ready = 0, old = f.Blows;
                for (int i = 0; i < 60 * 16 && !b.Over && !f.Dead; i++)
                {
                    b.Tick(); mo.Step(f, Battle.Step); double now = Drawn(); far = Math.Max(far, now); if (i > 0) { back = Math.Max(back, was - now); turned += Math.Abs(mo.Bones[winch].RX - spin); }
                    if (f.Blows != old) { old = f.Blows; if (Math.Abs(was) < .2 && shots > 0) ready++; shots++; } was = now; spin = mo.Bones[winch].RX; if (now > .4) Assert.That(mo.Bones[stone].Off, Is.True, id + ": nothing lies on it while it is loose");
                }
                TestContext.WriteLine($"{id}: {shots} shots, {ready} from a drawn machine, out to {far:0.00}, back {back:0.000} a frame, winch {turned:0.0}"); Assert.That(shots, Is.GreaterThan(1), id); Assert.That(ready, Is.EqualTo(shots - 1), id); Assert.That(far, Is.GreaterThan(.9), id); Assert.That(back, Is.LessThan(.2), id); Assert.That(turned, Is.GreaterThan(5), id);
            }
        }

        /// <summary>A man stands on each machine: he winds it with his own hands, carries the shot to its place, never jumps from pose to pose, and lies on the ground beside the wreck.</summary>
        [Test]
        public void MachinesHaveTheirMan()
        {
            foreach (var id in new[] { "catapult", "ballista" })
            {
                var m = models[id]; int crew = m.Find("crew"), chest = m.Find("crewT"), el = m.Find("crewEL"), er = m.Find("crewER"), stone = m.Find("stone"), winch = m.Find("winch"), head = m.Find("crewH"); Assert.That(Math.Min(crew, Math.Min(el, er)), Is.GreaterThan(0), id);
                var b = new Battle(data, 4); b.Add(new Placement(id, 0, 0, 9)); b.Add(new Placement("treant", 1, 0, -8)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == id); var mo = new FighterMotion(m, id, 2);
                double[] At(double[] q, double y) => new[] { q[1] * y + q[3], q[5] * y + q[7], q[9] * y + q[11] }; double Gap(double[] p, double[] q) => Math.Sqrt((p[0] - q[0]) * (p[0] - q[0]) + (p[1] - q[1]) * (p[1] - q[1]) + (p[2] - q[2]) * (p[2] - q[2]));
                double[][] was = null; double dart = 0, lift = 0, far = 0; int wound = 0, near = 0, carried = 0, inHand = 0; string how = ""; double spin = 0; var rest = new double[3]; bool shown = false;
                for (int i = 0; i < 60 * 16 && !b.Over && !f.Dead; i++)
                {
                    b.Tick(); mo.Step(f, Battle.Step); var at = Places(m, mo); var now = new[] { At(at[el], -.28), At(at[er], -.28), At(at[head], .25) }; var hub = At(at[winch], 0);
                    if (was != null && i > 5) for (int n = 0; n < 3; n++) { double d = Gap(now[n], was[n]); if (d > dart) { dart = d; how = new[] { "left hand", "right hand", "head" }[n] + " at " + i; } } was = now;
                    double turn = Math.Abs(mo.Bones[winch].RX - spin); spin = mo.Bones[winch].RX; if (turn > .03 && turn < .3 && f.Cd < f.Def.Cooldown * .8) { wound++; double reach = Math.Min(Math.Sqrt(Math.Pow(now[0][1] - hub[1], 2) + Math.Pow(now[0][2] - hub[2], 2)), Math.Sqrt(Math.Pow(now[1][1] - hub[1], 2) + Math.Pow(now[1][2] - hub[2], 2))); if (reach < .55) near++; }
                    var s = At(at[stone], 0); bool seen = !mo.Bones[stone].Off; double off = Math.Abs(mo.Bones[stone].X - m.Bones[stone].Pos[0]); if (seen && off > .1) { carried++; double g = Math.Min(Gap(s, now[0]), Gap(s, now[1])); far = Math.Max(far, g); if (g < .5) inHand++; }
                }
                TestContext.WriteLine($"{id}: {how} {dart:0.00} a frame; wound {near} of {wound}; shot in hand {inHand} of {carried}, at most {far:0.00} away"); Assert.That(dart, Is.LessThan(.2), id + " " + how); Assert.That(wound, Is.GreaterThan(60), id); Assert.That(near, Is.GreaterThan(wound * .8), id); Assert.That(carried, Is.GreaterThan(10), id); Assert.That(inHand, Is.GreaterThan(carried * .9), id);
                f.Hp = 0; f.Dead = true; f.DeadT = 0; double low = 9, high = 0, aside = 0; for (int i = 0; i < 150; i++) mo.Step(f, Battle.Step); { var at = Places(m, mo); foreach (int j in new[] { crew, chest, head }) { var p = At(at[j], 0); low = Math.Min(low, p[1]); high = Math.Max(high, p[1]); aside = Math.Max(aside, Math.Abs(p[0])); } }
                TestContext.WriteLine($"{id}: lies {low:0.00} to {high:0.00} high, {aside:0.00} aside"); Assert.That(low, Is.GreaterThan(.02), id); Assert.That(high, Is.LessThan(.4), id); Assert.That(aside, Is.GreaterThan(1.6), id);
            }
        }

        /// <summary>Who throws and shoots gets the next one ready between two throws, who only helps follows the fight: no standing like a post, no jerks, and the feet stay on the ground.</summary>
        [Test]
        public void BetweenThrowsTheyGetReady()
        {
            var bad = new List<string>();
            foreach (string id in new[] { "axer", "hurler", "netter", "hooker", "slinger", "comet", "flamepriest", "puffball", "spitter", "bee", "planer", "falcon", "gummer", "healer", "enchant", "necro", "tidepriest" })
            {
                bool helper = id == "healer" || id == "enchant" || id == "necro" || id == "tidepriest"; var m = models[id]; var b = new Battle(data, 6); b.Add(new Placement(id, 0, 0, 9)); if (helper) b.Add(new Placement("brawler", 0, 0, 6)); b.Add(new Placement("treant", 1, 0, 0)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == id); var mo = new FighterMotion(m, id, 3) { Race = f.Def.Race };
                int el = m.Find("elbowL"), er = m.Find("elbowR"), he = m.Find("headB"); double[] was = null; double dart = 0, most = 0, done = 0, sunk = 0; string how = ""; int still = 0; var rest = Places(m, new FighterMotion(m, id, 3), true).Select(Inverse).ToArray(); var fine = m.Fine; var feet = Enumerable.Range(0, fine.Count).Where(i => { string n = m.Bones[fine.Bone0[i]].Name; return n.StartsWith("foot") || n.StartsWith("knee"); }).ToArray();
                for (int i = 0; i < 60 * 14 && !b.Over && !f.Dead; i++)
                {
                    b.Tick(); mo.Step(f, Battle.Step); var at = Places(m, mo); var now = new double[9]; int k = 0; foreach (int j in new[] { el, er, he }) { double y = j == he ? .25 : -.28; for (int a = 0; a < 3; a++) now[k++] = at[j][a * 4 + 1] * y + at[j][a * 4 + 3]; }
                    if (mo.Readying > .02 && was != null) { for (int j = 0; j < 9; j += 3) { double d = Math.Sqrt((now[j] - was[j]) * (now[j] - was[j]) + (now[j + 1] - was[j + 1]) * (now[j + 1] - was[j + 1]) + (now[j + 2] - was[j + 2]) * (now[j + 2] - was[j + 2])); if (d > dart) { dart = d; how = new[] { "left hand", "right hand", "head" }[j / 3] + " at " + i; } } if (i % 5 == 0 && mo.Readying > .9) { double low = 9; foreach (int v in feet) { var q = Mul(at[fine.Bone0[v]], rest[fine.Bone0[v]]); low = Math.Min(low, q[4] * fine.Pos[v * 3] + q[5] * fine.Pos[v * 3 + 1] + q[6] * fine.Pos[v * 3 + 2] + q[7]); } sunk = Math.Abs(low) > Math.Abs(sunk) ? low : sunk; } }
                    was = now; most = Math.Max(most, mo.Readying); if (f.Attacking <= 0) still++; if (mo.Readying > .5) done++;
                }
                Console.WriteLine($"## {id}: {how} {dart:0.00} a frame, ready {done / Math.Max(1, still):P0}, feet {sunk:0.00}"); if (dart > .21) bad.Add($"{id}: {how} {dart:0.00}"); if (!helper && (most < .95 || done / Math.Max(1, still) < .2) || id == "enchant" && most < .95) bad.Add($"{id}: idle, {most:0.00} {done / Math.Max(1, still):P0}"); if (sunk < -.07 || sunk > .12) bad.Add($"{id}: feet {sunk:0.00}");
            }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>In a press nobody holds his weapon through the back of a friend, nor leaves it in a foe between two blows: he lifts it, smoothly, and lowers it again when there is room.</summary>
        [Test]
        public void NoWeaponGoesThroughAFriend()
        {
            var bad = new List<string>();
            foreach (string id in new[] { "brawler", "headsman", "skeleton", "triton", "duelist", "spear", "lumber", "troll" })
            {
                var m = models[id]; int w = m.Find("wristR"); var back = Inverse(Places(m, new FighterMotion(m, id, 3), true)[w]); var fine = m.Fine; double far = 0, tx = 0, ty = 0, tz = 0;
                for (int i = 0; i < fine.Count; i++) if (fine.Bone0[i] == w) { double x = fine.Pos[i * 3], y = fine.Pos[i * 3 + 1], z = fine.Pos[i * 3 + 2], a = back[0] * x + back[1] * y + back[2] * z + back[3], b0 = back[4] * x + back[5] * y + back[6] * z + back[7], c0 = back[8] * x + back[9] * y + back[10] * z + back[11], l = a * a + b0 * b0 + c0 * c0; if (l > far) { far = l; tx = a; ty = b0; tz = c0; } }
                var b = new Battle(data, 5); for (int i = 0; i < 8; i++) b.Add(new Placement(id, 0, i % 4 * 1.1 - 1.6, 3 + i / 4 * 1.1)); for (int i = 0; i < 8; i++) b.Add(new Placement("brute", 1, i % 4 * 1.2 - 1.8, -3 - i / 4 * 1.2)); b.Tick();
                var own = b.Fighters.Where(u => u.Team == 0).ToList(); var mo = own.Select((u, i) => new FighterMotion(m, id, i + 3) { Race = u.Def.Race }).ToList(); double size = Math.Max(.2, m.Scale), leap = 0; int seen = 0, through = 0, into = 0, lifted = 0; var was = new double[own.Count];
                for (int k = 0; k < 60 * 10 && !b.Over; k++)
                {
                    b.Tick();
                    for (int n = 0; n < own.Count; n++)
                    {
                        var f = own[n]; if (f.Dead) continue; mo[n].Step(f, Battle.Step); leap = Math.Max(leap, Math.Abs(mo[n].Spared - was[n])); was[n] = mo[n].Spared; if (mo[n].Swung > 0 && mo[n].Swung < .999) continue; seen++; if (mo[n].Spared > .1) lifted++;
                        var at = Places(m, mo[n])[w]; double c = Math.Cos(f.Face), s = Math.Sin(f.Face); bool hit = false, foe = false;
                        for (double u = .35; u <= 1; u += .13) { double x = (at[0] * tx + at[1] * ty + at[2] * tz) * u + at[3], y = ((at[4] * tx + at[5] * ty + at[6] * tz) * u + at[7]) * size, z = (at[8] * tx + at[9] * ty + at[10] * tz) * u + at[11], px = f.X + (x * c + z * s) * size, pz = f.Z + (z * c - x * s) * size; if (y > .55 * size && y < 1.75 * size) hit |= own.Any(o => o != f && !o.Dead && (o.X - px) * (o.X - px) + (o.Z - pz) * (o.Z - pz) < .036 * size * size); if (y > .4 && y < 1.7) foe |= b.Fighters.Any(o => o.Team == 1 && !o.Dead && (o.X - px) * (o.X - px) + (o.Z - pz) * (o.Z - pz) < .04); }
                        if (hit) through++; if (foe) into++;
                    }
                }
                Console.WriteLine($"## {id}: {seen} looks, through a friend {through / (double)seen:P1}, in a foe {into / (double)seen:P1}, lifted {lifted / (double)seen:P0}, leap {leap:0.00}"); if (through > seen * .045) bad.Add($"{id}: through a friend {through / (double)seen:P1}"); if (into > seen * .1) bad.Add($"{id}: in a foe {into / (double)seen:P1}"); if (lifted == 0) bad.Add(id + ": never lifts it"); if (leap > .125) bad.Add($"{id}: leap {leap:0.00}");
            }
            Assert.That(bad, Is.Empty);
        }

        [Test]
        public void BeastsStrikeInMoreWaysThanOne()
        {
            var bad = new List<string>();
            foreach (var id in new[] { "stag", "hound", "beast", "beetle", "wasp", "cicada", "griffin", "kraken", "sandworm", "basilisk", "slime" })
            {
                var m = models[id]; var b = new Battle(data, 9); b.Add(new Placement(id, 0, 0, 2)); b.Add(new Placement("treant", 1, 0, -2)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == id); var mo = new FighterMotion(m, id, 2);
                var ways = new Dictionary<int, double[]>(); double most = 0; float[] was = null; int head = Math.Max(m.Find("headP"), m.Find("body"));
                for (int i = 0; i < 60 * 14 && !b.Over && !f.Dead; i++)
                {
                    b.Tick(); mo.Step(f, Battle.Step); var h = mo.Bones[head]; var now = new float[4]; FighterMotion.Turn(h.RX, h.RY, h.RZ, out now[0], out now[1], out now[2], out now[3]);
                    if (was != null && f.Y < .05 && f.IceT <= 0) { double d = 0; for (int a = 0; a < 4; a++) d += now[a] * was[a]; most = Math.Max(most, 2 * Math.Acos(Math.Min(1, Math.Abs(d)))); } was = now;
                    if (mo.Swung > .1 && mo.Swung < .3) { int way = f.Blows % 6; if (!ways.TryGetValue(way, out var w)) ways[way] = w = new double[7]; int k = 0; foreach (var n in new[] { "headP", "body", "leg0", "leg1" }) { int at = m.Find(n); if (at < 0) continue; var p = mo.Bones[at]; if (k < 6) { w[k++] += p.RX; w[k++] += p.RY + p.Y - m.Bones[at].Pos[1]; } } w[6]++; }
                }
                foreach (var w in ways.Values) for (int k = 0; k < 6; k++) w[k] /= w[6];
                double apart = 0; foreach (var x in ways.Values) foreach (var y in ways.Values) { double d = 0; for (int k = 0; k < 6; k++) d += Math.Abs(x[k] - y[k]); apart = Math.Max(apart, d); }
                TestContext.WriteLine($"{id}: {ways.Count} kinds, {apart:0.00} apart, turns {most:0.00}"); if (ways.Count < 2 || apart < .15 || most > .85) bad.Add($"{id}: {ways.Count} kinds, {apart:0.00} apart, turns {most:0.00}");
            }
            Assert.That(bad, Is.Empty);
        }

        [Test]
        public void NobodyFallsApartInAFight()
        {
            foreach (var kv in models)
            {
                if (!data.Order.Contains(kv.Key)) continue;
                var b = new Battle(data, 11); b.Add(new Placement(kv.Key, 0, 0, 3)); b.Add(new Placement("brawler", 0, 2, 4)); b.Add(new Placement("shield", 1, 0, -3)); b.Add(new Placement("archer", 1, 2, -7));
                b.Tick(); var f = b.Fighters.First(u => u.Def.Id == kv.Key); var mo = new FighterMotion(kv.Value, kv.Key, 3); double tall = Reach(kv.Value, mo, true);
                for (int i = 0; i < 300; i++)
                {
                    if (!b.Over) { b.Tick(); b.Tick(); }
                    mo.Step(f, 1 / 30.0, b.Over && !f.Dead);
                    if (f.Def.Stats.ContainsKey("segN")) continue; // the paper dragon's drums lie far behind him
                    double r = Reach(kv.Value, mo, false);
                    Assert.That(double.IsNaN(r), Is.False, kv.Key); Assert.That(r, Is.LessThan(tall * 1.35 + 1.6), kv.Key + " at " + i);
                }
            }
        }

        [Test]
        public void HoofsKeepStepWithTheGround()
        {
            foreach (var k in new[] { "rider", "steppe", "stag", "hound", "beast", "mammoth", "basilisk" })
            {
                var m = models[k]; var b = new Battle(data, 5); b.Add(new Placement(k, 0, 0, 13)); b.Add(new Placement("brawler", 1, 0, -13)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3);
                double high = m.Bones[m.Find("leg0")].Pos[1], shin = high + m.Bones[m.Find("shin0")].Pos[1], slid = 0, gone = 0, deep = 0; var was = new double[4][]; double ox = f.X, oz = f.Z; int stood = 0, lifted = 0;
                for (int i = 0; i < 60 * 3; i++)
                {
                    b.Tick(); mo.Step(f, Battle.Step); if (f.Attacking > 0) break; double way = Math.Sqrt((f.X - ox) * (f.X - ox) + (f.Z - oz) * (f.Z - oz)); ox = f.X; oz = f.Z; var at = Places(m, mo); double c = Math.Cos(f.Face), s = Math.Sin(f.Face);
                    for (int l = 0; l < 4; l++)
                    {
                        var q = at[m.Find("shin" + l)]; double x = q[3] - q[1] * shin, y = q[7] - q[5] * shin, z = q[11] - q[9] * shin; var now = new[] { f.X + (x * c + z * s) * m.Scale, y, f.Z + (z * c - x * s) * m.Scale };
                        if (i > 45) { deep = Math.Min(deep, y / high); if (y < .02 * high && was[l] != null && was[l][1] < .02 * high) { stood++; gone += way; slid += Math.Sqrt(Math.Pow(now[0] - was[l][0], 2) + Math.Pow(now[2] - was[l][2], 2)); } else if (y > .1 * high) lifted++; }
                        was[l] = now;
                    }
                }
                TestContext.WriteLine($"{k}: stood {stood}, lifted {lifted}, slid {slid / gone:0.00} of the way, deepest {deep:0.00}");
                Assert.That(stood, Is.GreaterThan(40), k); Assert.That(lifted, Is.GreaterThan(20), k + " lifts his feet"); Assert.That(slid / gone, Is.LessThan(.3), k + " slides"); Assert.That(deep, Is.GreaterThan(-.16), k + " wades in the ground");
            }
        }

        [Test]
        public void CloaksStreamAtARunAndHangAtRest()
        {
            foreach (var k in new[] { "chief", "banner", "ranger", "storm", "alpha", "titan", "blackknight", "changeling", "duelist" })
            {
                var m = models[k]; int c = m.Find("cape"); Assert.That(c, Is.GreaterThan(0), k + " wears a cloak");
                var b = new Battle(data, 5); b.Add(new Placement(k, 0, 0, 13)); b.Add(new Placement("brawler", 1, 0, -13)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double run = 0;
                for (int i = 0; i < 90; i++) { b.Tick(); mo.Step(f, Battle.Step); run = Math.Max(run, mo.Bones[c].RX); }
                var still = new FighterMotion(m, k, 3); double low = 9, high = -9; for (int i = 0; i < 300; i++) { still.Step(null, 1 / 60.0); if (i > 120) { low = Math.Min(low, still.Bones[c].RX); high = Math.Max(high, still.Bones[c].RX); } }
                TestContext.WriteLine($"{k}: {run:0.00} at a run, {low:0.00} to {high:0.00} at rest"); if (k != "banner") Assert.That(run, Is.InRange(.2, 1.3), k); // the banner walks behind the others, alone he stands
                Assert.That(low, Is.GreaterThan(-.06), k); Assert.That(high, Is.LessThan(.15), k);
            }
        }

        /// <summary>Tails swing at a run and at rest, their end wider than their root, and lie along the legs when he has fallen.</summary>
        [Test]
        public void TailsSwing()
        {
            foreach (var k in new[] { "darter", "varan", "snaketooth", "chameleon", "scale", "flamepriest", "firetail", "spike", "imp", "changeling", "devourer", "skunk", "wolverine", "basilisk", "griffin", "dragon", "hound" })
            {
                var m = models[k]; var t = new[] { m.Find("tl0"), m.Find("tl1"), m.Find("tl2") }; Assert.That(t.Min(), Is.GreaterThan(0), k + " has a tail");
                var b = new Battle(data, 5); b.Add(new Placement(k, 0, 0, 13)); b.Add(new Placement("brawler", 1, 0, -13)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double left = 9, right = -9, jump = 0, was = double.NaN;
                for (int i = 0; i < 90; i++) { b.Tick(); mo.Step(f, Battle.Step); double y = mo.Bones[t[2]].RY; left = Math.Min(left, y); right = Math.Max(right, y); if (!double.IsNaN(was)) jump = Math.Max(jump, Math.Abs(y - was)); was = y; }
                var still = new FighterMotion(m, k, 3); double low = 9, high = -9; for (int i = 0; i < 400; i++) { still.Step(null, 1 / 60.0); double y = still.Bones[t[0]].RY + still.Bones[t[1]].RY + still.Bones[t[2]].RY; low = Math.Min(low, y); high = Math.Max(high, y); }
                TestContext.WriteLine($"{k}: {left:0.00} to {right:0.00} at a run, jump {jump:0.00}, {low:0.00} to {high:0.00} at rest"); Assert.That(right - left, Is.GreaterThan(.1), k); Assert.That(jump, Is.LessThan(.25), k); Assert.That(high - low, Is.InRange(.15, 2.4), k); // more when he tries a blow to pass the time
            }
        }

        /// <summary>A hound wags and pants while he waits, lays his ears back at a run and bites with his jaw.</summary>
        [Test]
        public void HoundsWagAndPant()
        {
            var m = models["hound"]; int jaw = m.Find("jaw"), ear = m.Find("earL"), tail = m.Find("tl0"); Assert.That(new[] { jaw, ear, tail }.Min(), Is.GreaterThan(0));
            var calm = new FighterMotion(m, "hound", 3); double side = 0, pant = 0, was = 0; int swings = 0; for (int i = 0; i < 900; i++) { calm.Step(null, 1 / 60.0); double y = calm.Bones[tail].RY; side = Math.Max(side, Math.Abs(y)); if (y * was < 0) swings++; if (y != 0) was = y; pant = Math.Max(pant, calm.Bones[jaw].RX); }
            Assert.That(side, Is.InRange(.25, 1), "wags"); Assert.That(swings, Is.GreaterThan(12)); Assert.That(pant, Is.InRange(.1, .5), "pants");
            var b = new Battle(data, 5); b.Add(new Placement("hound", 0, 0, 12)); b.Add(new Placement("shield", 1, 0, -12)); b.Tick(); var f = b.Fighters[0]; var mo = new FighterMotion(m, "hound", 3); double back = 0, bite = 0, jump = 0, e0 = double.NaN;
            for (int i = 0; i < 600 && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); double e = mo.Bones[ear].RX; if (!double.IsNaN(e0)) jump = Math.Max(jump, Math.Abs(e - e0)); e0 = e; back = Math.Min(back, e); bite = Math.Max(bite, mo.Bones[jaw].RX); }
            TestContext.WriteLine($"tail {side:0.00}, {swings} swings, pant {pant:0.00}, ears {back:0.00}, jump {jump:0.00}, bite {bite:0.00}"); Assert.That(back, Is.LessThan(-.5)); Assert.That(bite, Is.GreaterThan(.45)); Assert.That(jump, Is.LessThan(.4));
        }

        /// <summary>The stag flicks his tail and ears while he waits and bells when he strikes.</summary>
        [Test]
        public void TheStagFlicksHisTail()
        {
            var m = models["stag"]; int jaw = m.Find("jaw"), ear = m.Find("earL"), tail = m.Find("tail"); Assert.That(new[] { jaw, ear, tail }.Min(), Is.GreaterThan(0));
            var calm = new FighterMotion(m, "stag", 3); double side = 0, step = 0, was = 0, lo = 9, hi = -9; for (int i = 0; i < 1200; i++) { calm.Step(null, 1 / 60.0); double y = calm.Bones[tail].RY, e = calm.Bones[ear].RY; side = Math.Max(side, Math.Abs(y)); if (i > 0) step = Math.Max(step, Math.Abs(y - was)); was = y; lo = Math.Min(lo, e); hi = Math.Max(hi, e); }
            Assert.That(side, Is.InRange(.3, .8)); Assert.That(step, Is.LessThan(.2)); Assert.That(hi - lo, Is.GreaterThan(.15), "ears");
            var b = new Battle(data, 5); b.Add(new Placement("stag", 0, 0, 10)); b.Add(new Placement("shield", 1, 0, -10)); b.Tick(); var f = b.Fighters[0]; var mo = new FighterMotion(m, "stag", 3); double open = 0; for (int i = 0; i < 900 && !b.Over; i++) { b.Tick(); mo.Step(f, Battle.Step); open = Math.Max(open, mo.Bones[jaw].RX); }
            Assert.That(open, Is.InRange(.3, .7), "bells");
        }

        /// <summary>Horses swish their tails, prick their ears and lay them back in a charge, and neigh; their gear is not dyed with the coat.</summary>
        [Test]
        public void HorsesAreAlive()
        {
            foreach (var k in new[] { "rider", "steppe" })
            {
                var m = models[k]; int jaw = m.Find("jaw"), ear = m.Find("earL"), tail = m.Find("tail"), end = m.Find("tl2"); Assert.That(new[] { jaw, ear, tail, end }.Min(), Is.GreaterThan(0), k);
                var calm = new FighterMotion(m, k, 3); double side = 0, step = 0, was = 0, lo = 9, hi = -9; for (int i = 0; i < 1200; i++) { calm.Step(null, 1 / 60.0); double y = calm.Bones[tail].RZ, e = calm.Bones[ear].RY; side = Math.Max(side, Math.Abs(y)); if (i > 0) step = Math.Max(step, Math.Abs(y - was)); was = y; lo = Math.Min(lo, e); hi = Math.Max(hi, e); }
                Assert.That(side, Is.InRange(.35, 1), k); Assert.That(step, Is.LessThan(.15), k); Assert.That(hi - lo, Is.GreaterThan(.15), k + "'s ears");
                var b = new Battle(data, 5); b.Add(new Placement(k, 0, 0, 14)); b.Add(new Placement("shield", 1, 0, -14)); b.Tick(); var f = b.Fighters[0]; var mo = new FighterMotion(m, k, 3); double open = 0, back = 0, trail = 0, jump = 0, e0 = double.NaN;
                for (int i = 0; i < 900 && !b.Over; i++) { b.Tick(); mo.Step(f, Battle.Step); double e = mo.Bones[end].RY; if (!double.IsNaN(e0)) jump = Math.Max(jump, Math.Abs(e - e0)); e0 = e; open = Math.Max(open, mo.Bones[jaw].RX); back = Math.Min(back, mo.Bones[ear].RX); trail = Math.Max(trail, Math.Abs(e)); }
                TestContext.WriteLine($"{k}: tail {side:0.00}, open {open:0.00}, ears {back:0.00}, end of the tail {trail:0.00}, jump {jump:0.00}"); Assert.That(open, Is.InRange(.3, .7), k + " neighs"); Assert.That(back, Is.LessThan(-.4), k); Assert.That(trail, Is.InRange(.1, 1.5), k); Assert.That(jump, Is.LessThan(.35), k);
            }
        }

        /// <summary>The griffin stands on all fours until the battle, then flies with his claws drawn up, reaches out with them for a blow and screams; no dust rises under him.</summary>
        [Test]
        public void TheGriffinFliesWithClawsDrawnUp()
        {
            var m = models["griffin"]; int leg = m.Find("leg0"), shin = m.Find("shin0"), hind = m.Find("shin2"), jaw = m.Find("jaw"), ear = m.Find("earL"); Assert.That(new[] { leg, shin, hind, jaw, ear }.Min(), Is.GreaterThan(0));
            var calm = new FighterMotion(m, "griffin", 3); int most = 0; for (int i = 0; i < 600; i++) { calm.Step(null, 1 / 60.0); if (Math.Max(Math.Abs(calm.Bones[leg].RX), Math.Abs(calm.Bones[hind].RX)) < .1) most++; } Assert.That(most, Is.GreaterThan(250), "stands, unless he sits down");
            var b = new Battle(data, 5); b.Add(new Placement("griffin", 0, 0, 14)); b.Add(new Placement("shield", 1, 0, -14)); b.Tick(); var f = b.Fighters[0]; var mo = new FighterMotion(m, "griffin", 3); double tuck = 0, reach = 0, open = 0, jump = 0, was = double.NaN;
            for (int i = 0; i < 900 && !b.Over; i++) { b.Tick(); mo.Step(f, Battle.Step); double a = mo.Bones[leg].RX; if (!double.IsNaN(was)) jump = Math.Max(jump, Math.Abs(a - was)); was = a; if (i == 60) tuck = mo.Bones[shin].RX; reach = Math.Min(reach, a); open = Math.Max(open, mo.Bones[jaw].RX); }
            TestContext.WriteLine($"tucked {tuck:0.00}, reaches {reach:0.00}, screams {open:0.00}, jump {jump:0.00}"); Assert.That(tuck, Is.InRange(.8, 1.4)); Assert.That(reach, Is.LessThan(-.9)); Assert.That(open, Is.InRange(.3, .7)); Assert.That(jump, Is.LessThan(.55), "a quick blow, no leap");
        }

        /// <summary>The bearers inside the paper dragon walk, each a little after the one before; waiting, a ripple runs down his body and the drums stay joined.</summary>
        [Test]
        public void ThePaperDragonIsCarried()
        {
            var m = models["pdragon"]; int one = m.Find("stepL0"), five = m.Find("stepL4"), jaw = m.Find("wingL"); Assert.That(new[] { one, five, jaw }.Min(), Is.GreaterThan(0));
            var calm = new FighterMotion(m, "pdragon", 3); double lo = 9, hi = -9, gap = 0; int s3 = m.Find("seg3");
            for (int i = 0; i < 600; i++)
            {
                calm.Step(null, 1 / 60.0); double x = calm.Bones[s3].X; lo = Math.Min(lo, x); hi = Math.Max(hi, x); Assert.That(Math.Abs(calm.Bones[one].RX), Is.LessThan(.05f));
                for (int k = 0; k + 1 < 6; k++) { var a = calm.Bones[m.Find("seg" + k)]; var b = calm.Bones[m.Find("seg" + (k + 1))]; double dx = a.X - .5 * Math.Sin(a.RY) - (b.X + .5 * Math.Sin(b.RY)), dz = a.Z - .5 * Math.Cos(a.RY) - (b.Z + .5 * Math.Cos(b.RY)); gap = Math.Max(gap, Math.Sqrt(dx * dx + dz * dz)); }
            }
            var fight = new Battle(data, 5); fight.Add(new Placement("pdragon", 0, 0, 14)); fight.Add(new Placement("shield", 1, 0, -14)); fight.Tick(); var f = fight.Fighters[0]; var mo = new FighterMotion(m, "pdragon", 3); double step = 0, apart = 0;
            for (int i = 0; i < 240; i++) { fight.Tick(); mo.Step(f, Battle.Step); step = Math.Max(step, mo.Bones[one].RX); apart = Math.Max(apart, Math.Abs(mo.Bones[one].RX - mo.Bones[five].RX)); }
            TestContext.WriteLine($"ripple {hi - lo:0.00}, joints {gap:0.00} apart, step {step:0.00}, out of step {apart:0.00}"); Assert.That(hi - lo, Is.InRange(.1, .5)); Assert.That(gap, Is.LessThan(.25)); Assert.That(step, Is.InRange(.4, .7)); Assert.That(apart, Is.GreaterThan(.2));
        }

        /// <summary>The caps of the mushroom folk are soft: they give at every step and at a blow, and come to rest when all is quiet.</summary>
        [Test]
        public void MushroomCapsAreSpringy()
        {
            foreach (var k in new[] { "amanita", "puffball", "bolete", "deathcap", "dizzycap", "tinder" })
            {
                var m = models[k]; int cap = m.Find("brim"); Assert.That(cap, Is.GreaterThan(0), k); var fight = new Battle(data, 5); fight.Add(new Placement(k, 0, 0, 14)); fight.Add(new Placement("shield", 1, 0, -14)); fight.Tick(); var f = fight.Fighters[0]; var mo = new FighterMotion(m, k, 3); double lo = 9, hi = 0, lean = 0, jump = 0, was = 1;
                for (int i = 0; i < 400; i++) { fight.Tick(); mo.Step(f, Battle.Step); var q = mo.Bones[cap]; lo = Math.Min(lo, q.SY); hi = Math.Max(hi, q.SY); lean = Math.Max(lean, Math.Abs(q.RX)); if (i > 0) jump = Math.Max(jump, Math.Abs(q.SY - was)); was = q.SY; }
                TestContext.WriteLine($"{k}: height {lo:0.00} to {hi:0.00}, leans {lean:0.00}, {jump:0.000} a step"); Assert.That(lo, Is.InRange(.8, .985), k); Assert.That(hi, Is.InRange(1.01, 1.2), k); Assert.That(lean, Is.InRange(.02, .31), k); Assert.That(jump, Is.LessThan(.12), k);
            }
        }

        /// <summary>The dragon and his child are no longer one model in two sizes: other colours, another head; the child hops about while waiting, the old one looks round.</summary>
        [Test]
        public void TheDragonsChildIsNoSmallDragon()
        {
            ModelData old = models["dragon"], child = models["drakeling"]; Assert.That(child.Find("earL"), Is.GreaterThan(0)); Assert.That(child.Find("earR"), Is.GreaterThan(0)); Assert.That(old.Find("earL"), Is.LessThan(0));
            (double high, double round, double jump) Wait(string k)
            {
                var m = models[k]; var mo = new FighterMotion(m, k, 3); int b = m.Find("body"), h = m.Find("headP"); double lo = 9, hi = -9, l = 9, r = -9, jump = 0, was = 0, wasZ = 0;
                for (int i = 0; i < 1500; i++) { mo.Step(null, 1 / 60.0); var q = mo.Bones[b]; var p = mo.Bones[h]; lo = Math.Min(lo, q.Y); hi = Math.Max(hi, q.Y); l = Math.Min(l, p.RY); r = Math.Max(r, p.RY); if (i > 0) jump = Math.Max(jump, Math.Max(Math.Abs(q.Y - was), Math.Abs(p.RZ - wasZ))); was = q.Y; wasZ = p.RZ; }
                TestContext.WriteLine($"{k}: rises {hi - lo:0.00}, looks {r - l:0.00}, {jump:0.000} a frame"); return (hi - lo, r - l, jump);
            }
            var a = Wait("dragon"); var c = Wait("drakeling"); Assert.That(c.high, Is.InRange(.1, .2)); Assert.That(a.high, Is.LessThan(.06)); Assert.That(a.round, Is.InRange(.4, .8)); Assert.That(a.jump, Is.LessThan(.08)); Assert.That(c.jump, Is.LessThan(.08)); /* the shake of the head all beasts have */
        }

        /// <summary>The wild folk listen: their ears flick now and then. The werewolf wags a tail of his own, and the hump of hair on his back is there only once he has turned.</summary>
        [Test]
        public void WildFolkPrickUpTheirEars()
        {
            foreach (var k in new[] { "were", "werewolf", "alpha", "bear", "skunk", "wolverine", "owl" })
            {
                var m = models[k]; int l = m.Find("earL"), r = m.Find("earR"); Assert.That(l, Is.GreaterThan(0), k); Assert.That(r, Is.GreaterThan(0), k); Assert.That(m.Bones[l].Parent, Is.EqualTo(m.Find("headB")), k); var mo = new FighterMotion(m, k, 3); double lo = 9, hi = -9, jump = 0, was = 0;
                for (int i = 0; i < 900; i++) { mo.Step(null, 1 / 60.0); double q = mo.Bones[l].RY; lo = Math.Min(lo, q); hi = Math.Max(hi, q); if (i > 0) jump = Math.Max(jump, Math.Abs(q - was)); was = q; }
                TestContext.WriteLine($"{k}: ear {lo:0.00} to {hi:0.00}, {jump:0.000} a frame"); Assert.That(hi - lo, Is.InRange(.1, 1.3), k); Assert.That(jump, Is.LessThan(.17), k);
            }
            Assert.That(models["were"].Find("tl2"), Is.GreaterThan(0)); int hump = models["were"].Find("maul");
            var fight = new Battle(data, 7); fight.Add(new Placement("were", 0, 0, 5)); fight.Add(new Placement("axer", 1, 0, -5)); fight.Tick(); var f = fight.Fighters[0]; var w = new FighterMotion(models["were"], "were", 3); w.Step(f, Battle.Step); Assert.That(w.Bones[hump].Off, Is.True);
            for (int i = 0; i < 900 && !f.Shifted; i++) fight.Tick(); Assert.That(f.Shifted, Is.True); for (int i = 0; i < 30; i++) { fight.Tick(); w.Step(f, Battle.Step); } Assert.That(w.Bones[hump].Off, Is.False); Assert.That(w.Bones[hump].SX, Is.InRange(.2, .28));
        }

        /// <summary>The lizards: a frill folded back along the neck springs open, a forked tongue flicks out and in again, a rattle shakes; all of it smoothly.</summary>
        [Test]
        public void TheFrillOpensAndTheTongueFlicks()
        {
            foreach (var k in new[] { "darter", "boa" })
            {
                var m = models[k]; int l = m.Find("frillL"), r = m.Find("frillR"); Assert.That(l, Is.GreaterThan(0), k); var mo = new FighterMotion(m, k, 3); double lo = 9, hi = -9, jump = 0, was = 0;
                for (int i = 0; i < 1200; i++) { mo.Step(null, 1 / 60.0); double q = mo.Bones[r].RY; Assert.That(mo.Bones[l].RY + q, Is.EqualTo(0).Within(1e-4), k); if (i > 60) { lo = Math.Min(lo, q); hi = Math.Max(hi, q); jump = Math.Max(jump, Math.Abs(q - was)); } was = q; }
                TestContext.WriteLine($"{k}: frill {lo:0.00} to {hi:0.00}, {jump:0.000} a frame"); Assert.That(lo, Is.LessThan(.2), k); Assert.That(hi, Is.InRange(1.2, 1.5), k); Assert.That(jump, Is.LessThan(.15), k);
            }
            foreach (var k in new[] { "chameleon", "varan", "snaketooth", "boa" })
            {
                var m = models[k]; int t = m.Find("tongue"); Assert.That(t, Is.GreaterThan(0), k); var mo = new FighterMotion(m, k, 3); double hi = 0; int inside = 0;
                for (int i = 0; i < 900; i++) { mo.Step(null, 1 / 60.0); hi = Math.Max(hi, mo.Bones[t].SZ); if (mo.Bones[t].SZ < .05) inside++; }
                TestContext.WriteLine($"{k}: tongue out to {hi:0.00}, inside for {inside} of 900"); Assert.That(hi, Is.GreaterThan(.9), k); Assert.That(inside, Is.GreaterThan(500), k);
            }
            Assert.That(models["boa"].Find("rattle"), Is.GreaterThan(0));
        }

        /// <summary>The sea folk have fins, not boots: fans for ears on all but the turtle, a crest on the triton that rises and sinks, a tail that the siren swims with, and each a skin of its own.</summary>
        [Test]
        public void TheSeaFolkHaveFinsAndTails()
        {
            foreach (var k in new[] { "siren", "triton", "tidepriest", "remora" }) Assert.That(models[k].Find("earL") > 0 && models[k].Find("earR") > 0, Is.True, k);
            foreach (var k in new[] { "siren", "remora" }) for (int i = 0; i < 3; i++) Assert.That(models[k].Find("tl" + i), Is.GreaterThan(0), k);
            Assert.That(models["tidepriest"].Find("beard"), Is.GreaterThan(0));
            var m = models["triton"]; int c = m.Find("crest"); Assert.That(c, Is.GreaterThan(0)); var mo = new FighterMotion(m, "triton", 3); double lo = 9, hi = 0, jump = 0, was = 0;
            for (int i = 0; i < 1200; i++) { mo.Step(null, 1 / 60.0); double q = mo.Bones[c].SY; Assert.That(mo.Bones[c].SZ, Is.EqualTo(mo.Bones[c].SY).Within(1e-5)); if (i > 60) { lo = Math.Min(lo, q); hi = Math.Max(hi, q); jump = Math.Max(jump, Math.Abs(q - was)); } was = q; }
            TestContext.WriteLine($"crest {lo:0.00} to {hi:0.00}, {jump:0.000} a frame"); Assert.That(lo, Is.InRange(.7, .88)); Assert.That(hi, Is.InRange(.98, 1.1)); Assert.That(jump, Is.LessThan(.05));
            var s = models["siren"]; int a = s.Find("tl0"), b = s.Find("tl2"); var si = new FighterMotion(s, "siren", 3); double near = 0, far = 0; jump = was = 0;
            for (int i = 0; i < 900; i++) { si.Step(null, 1 / 60.0); near = Math.Max(near, Math.Abs(si.Bones[a].RX)); double q = si.Bones[b].RX; far = Math.Max(far, Math.Abs(q)); if (i > 0) jump = Math.Max(jump, Math.Abs(q - was)); was = q; }
            TestContext.WriteLine($"tail waves {near:0.00} at the hips, {far:0.00} at the fluke, {jump:0.000} a frame"); Assert.That(far, Is.GreaterThan(near)); Assert.That(far, Is.InRange(.1, .5)); Assert.That(jump, Is.LessThan(.04));
        }

        /// <summary>Long hair hangs on two bones: at a run it streams back, it never goes through the back of one who stands, and it does not jump.</summary>
        [Test]
        public void LongHairSwings()
        {
            foreach (var k in new[] { "ranger", "dancer", "dawn", "hawkeye", "harpist", "siren", "harpy" })
            {
                var m = models[k]; int a = m.Find("hair0"), b = m.Find("hair1"); Assert.That(a > 0 && b > 0, Is.True, k); if (k != "siren" && k != "harpy") Assert.That(m.Find("earL") > 0 && m.Find("earR") > 0, Is.True, k);
                var battle = new Battle(data, 7); battle.Add(new Placement(k, 0, 0, 14)); battle.Add(new Placement("shield", 0, 4, 12)); battle.Add(new Placement("brawler", 1, 0, -12)); battle.Tick(); var f = battle.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double lo = 9, hi = -9, was = 0, step = 0;
                for (int i = 0; i < 480 && !battle.Over && !f.Dead; i++) { battle.Tick(); mo.Step(f, Battle.Step); double q = mo.Bones[a].RX; if (i > 0) step = Math.Max(step, Math.Abs(q - was)); was = q; lo = Math.Min(lo, q); hi = Math.Max(hi, q); }
                TestContext.WriteLine($"{k}: hair {lo:0.00} to {hi:0.00}, {step:0.000} a frame"); Assert.That(lo, Is.GreaterThan(-.05), k); Assert.That(hi, Is.InRange(.1, 1.11), k); Assert.That(step, Is.LessThan(.16), k);
            }
        }

        /// <summary>The sky folk's wings are half folded while they wait and open in battle; the long feathers trail behind the stroke, smoothly.</summary>
        [Test]
        public void WingsOfFeathersOpenAndTrail()
        {
            foreach (var k in new[] { "storm", "gustlash", "cloudmaid", "zarnica" })
            {
                var m = models[k]; int r = m.Find("quillR"), l = m.Find("quillL"), arm = m.Find("maul"); Assert.That(r > 0 && l > 0 && m.Find("crest") > 0, Is.True, k); var calm = new FighterMotion(m, k, 3); double rest = 0;
                for (int i = 0; i < 300; i++) { calm.Step(null, 1 / 60.0); rest += calm.Bones[arm].RY / 300; Assert.That(calm.Bones[l].RZ + calm.Bones[r].RZ, Is.EqualTo(0).Within(1e-4), k); }
                var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 14)); b.Add(new Placement("shield", 0, 4, 12)); b.Add(new Placement("brawler", 1, 0, -12)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double lo = 9, hi = -9, was = 0, step = 0, turned = 0;
                for (int i = 0; i < 300 && !b.Over && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); double q = mo.Bones[r].RZ; if (i > 60) { step = Math.Max(step, Math.Abs(q - was)); lo = Math.Min(lo, q); hi = Math.Max(hi, q); turned = mo.Bones[arm].RY; } was = q; }
                TestContext.WriteLine($"{k}: folded back by {rest:0.00}, in battle {turned:0.00}; feathers {lo:0.00} to {hi:0.00}, {step:0.000} a frame"); Assert.That(rest - turned, Is.InRange(.35, .75), k); Assert.That(hi - lo, Is.InRange(.15, 1.4), k); Assert.That(step, Is.LessThan(.25), k);
            }
        }

        /// <summary>Demons: each has a tail that rises and lashes in a fight, the spitter's sac fills and empties, the kindler's hair flickers and goes out when he falls.</summary>
        [Test]
        public void DemonsBurnAndLashTheirTails()
        {
            foreach (var k in new[] { "imp", "spitter", "devourer", "kindler", "changeling", "lender" })
            {
                var m = models[k]; int t = m.Find("tl2"), s = m.Find("sac"), h = m.Find("blaze"); Assert.That(t, Is.GreaterThan(0), k); Assert.That(s > 0, Is.EqualTo(k == "spitter"), k); Assert.That(h > 0, Is.EqualTo(k == "kindler"), k); if (k != "lender") Assert.That(m.Find("earL") > 0 && m.Find("earR") > 0, Is.True, k);
                var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 12)); b.Add(new Placement("shield", 1, 0, -10)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3);
                double lo = 9, hi = -9, was = 0, step = 0, small = 9, big = 0, puff = 0, low = 9, high = 0;
                for (int i = 0; i < 700 && !b.Over && !f.Dead; i++)
                {
                    b.Tick(); mo.Step(f, Battle.Step); double q = mo.Bones[t].RY; if (i > 30) { step = Math.Max(step, Math.Abs(q - was)); lo = Math.Min(lo, q); hi = Math.Max(hi, q); } was = q;
                    if (s > 0) { double z = mo.Bones[s].SZ; if (i > 0) step = Math.Max(step, Math.Abs(z - puff)); puff = z; small = Math.Min(small, z); big = Math.Max(big, z); }
                    if (h > 0) { double y = mo.Bones[h].SY; low = Math.Min(low, y); high = Math.Max(high, y); }
                }
                TestContext.WriteLine($"{k}: tail {lo:0.00} to {hi:0.00}, sac {small:0.00} to {big:0.00}, hair {low:0.00} to {high:0.00}, {step:0.000} a frame"); Assert.That(hi - lo, Is.InRange(.3, 2.6), k); Assert.That(step, Is.LessThan(.25), k);
                if (s > 0) { Assert.That(small, Is.LessThan(.9)); Assert.That(big, Is.InRange(1.15, 1.56)); }
                if (h > 0) { Assert.That(low, Is.InRange(.7, 1)); Assert.That(high, Is.InRange(1.1, 1.7)); f.Dead = true; for (int i = 0; i < 180; i++) mo.Step(f, Battle.Step); Assert.That(mo.Bones[h].SY, Is.LessThan(.2), "it goes out"); }
            }
        }

        /// <summary>A green fire keeps the dead going: it flickers, flares before a blow and goes out with them; a skeleton's skull jumps on its neck when he is struck and comes back to its place; the ghost's veil and the reaper's hood swing.</summary>
        [Test]
        public void TheFireOfTheDeadGoesOut()
        {
            foreach (var k in new[] { "skeleton", "bones", "necro", "blackknight", "ghost", "reaper", "plague" })
            {
                var m = models[k]; int s = m.Find("soul"), h = m.Find("headB"), v = m.Find("hair0"); bool fire = k != "ghost" && k != "reaper" && k != "plague", skull = k == "skeleton" || k == "bones"; Assert.That(s > 0, Is.EqualTo(fire), k); Assert.That(v > 0, Is.EqualTo(k == "ghost" || k == "reaper" || k == "skeleton"), k);
                if (!fire) continue;
                var b = new Battle(data, 7); b.Add(new Placement(k == "bones" ? "skeleton" : k, 0, 0, 12)); b.Add(new Placement("shield", 0, 4, 10)); b.Add(new Placement("shield", 1, 0, -10)); b.Tick(); var f = b.Fighters.First(u => u.Team == 0 && u.Def.Id != "shield"); var mo = new FighterMotion(m, k, 3); double lo = 9, hi = 0, was = 0, step = 0, up = 0, y0 = mo.Bones[h].Y;
                var calm = new FighterMotion(m, k, 3); calm.Step(null, 1 / 60.0); y0 = calm.Bones[h].Y;
                for (int i = 0; i < 700 && !b.Over && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); double q = mo.Bones[s].SY; if (i > 30) step = Math.Max(step, Math.Abs(q - was)); was = q; lo = Math.Min(lo, q); hi = Math.Max(hi, q); up = Math.Max(up, mo.Bones[h].Y - y0); }
                f.Dead = true; for (int i = 0; i < 240; i++) mo.Step(f, Battle.Step);
                TestContext.WriteLine($"{k}: fire {lo:0.00} to {hi:0.00}, {step:0.000} a frame, out at {mo.Bones[s].SY:0.000}, skull up {up:0.000}"); Assert.That(lo, Is.InRange(.6, 1), k); Assert.That(hi, Is.InRange(1.2, 1.9), k); Assert.That(step, Is.LessThan(.35), k); Assert.That(mo.Bones[s].SY, Is.LessThan(.02), k);
                if (skull) Assert.That(up, Is.InRange(.04, .3), k);
            }
        }

        /// <summary>The priest's halo and the sun on his staff turn, the weaver's mirror sways, sand whirls under the duster's hand; turbans and veils have ends that swing; a genie stays blue and a treant is of bark, whatever skins their folk have.</summary>
        [Test]
        public void TheSandPeopleHaveSunsAndMirrorsThatTurn()
        {
            foreach (var k in new[] { "weaver", "mirage", "whirl", "genie", "duster", "sunpriest" })
            {
                var m = models[k]; int h = m.Find("halo"), d = m.Find("disc"), w = m.Find("swirl"); Assert.That(h > 0, Is.EqualTo(k == "sunpriest"), k); Assert.That(d > 0, Is.EqualTo(k == "sunpriest" || k == "weaver"), k); Assert.That(w > 0, Is.EqualTo(k == "duster"), k); Assert.That(m.Find("hair0") > 0, Is.EqualTo(k != "sunpriest"), k);
                if (k == "mirage") continue; var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 12)); b.Add(new Placement("shield", 0, 4, 10)); b.Add(new Placement("shield", 1, 0, -10)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double way = 0, step = 0, big = 0; int t = h > 0 ? h : d > 0 ? d : w; if (t < 0) continue;
                double At() => h > 0 ? mo.Bones[t].RZ : mo.Bones[t].RY; double was = 0;
                for (int i = 0; i < 700 && !b.Over && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); double q = At(), by = Math.Abs(Math.IEEERemainder(q - was, Math.PI * 2)); if (i > 0) { way += by; step = Math.Max(step, by); } was = q; big = Math.Max(big, mo.Bones[t].SX); }
                TestContext.WriteLine($"{k}: turned {way:0.0}, {step:0.000} a frame, width {big:0.00}"); Assert.That(way, Is.GreaterThan(1), k); Assert.That(step, Is.LessThan(.25), k);
                f.Dead = true; for (int i = 0; i < 240; i++) mo.Step(f, Battle.Step); double rest = At(); mo.Step(f, Battle.Step); Assert.That(Math.Abs(At() - rest), Is.LessThan(.002), k); if (w > 0) { Assert.That(big, Is.InRange(1.2, 1.5)); Assert.That(mo.Bones[w].SX, Is.LessThan(.02)); }
            }
            byte[] Skin(string k) => models[k].Fine.Palette.Where(p => p[3] == 4).OrderByDescending(p => p[0] + p[1] + p[2]).First();
            for (int seed = 1; seed < 400; seed += 7)
            {
                var own = Skin("genie"); var tint = Kin.Of("sand", "genie", seed, models["genie"]).Skin; Assert.That(own[2] * Math.Pow(tint[2], 1 / 2.2), Is.GreaterThan(1.3 * own[0] * Math.Pow(tint[0], 1 / 2.2)), "a genie is blue");
                foreach (var c in Kin.Of("elf", "treant", seed, models["treant"]).Skin) Assert.That(c, Is.InRange(.35f, 1.9f), "bark stays bark");
            }
        }

        /// <summary>No two heads of the star people are alike: plumes, tails of hair and the bent tip of the stargazer's hat swing, long beards hang, the ring on the comet caller's staff turns.</summary>
        [Test]
        public void TheStarPeopleHaveHeadsOfTheirOwn()
        {
            foreach (var k in new[] { "knight", "comet", "titan", "stargazer", "luna", "starspin" })
            {
                var m = models[k]; int a = m.Find("hair0"), c = m.Find("hair1"); Assert.That(a > 0 && c > 0, Is.EqualTo(k != "titan" && k != "starspin"), k); Assert.That(m.Find("beard") > 0, Is.EqualTo(k == "titan" || k == "stargazer"), k); Assert.That(m.Find("disc") > 0, Is.EqualTo(k == "comet"), k); if (a < 0) continue;
                var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 12)); b.Add(new Placement("shield", 0, 4, 10)); b.Add(new Placement("shield", 1, 0, -10)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double lo = 9, hi = -9, was = 0, step = 0;
                for (int i = 0; i < 700 && !b.Over && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); double q = mo.Bones[a].RX; if (i > 30) step = Math.Max(step, Math.Abs(q - was)); was = q; lo = Math.Min(lo, q); hi = Math.Max(hi, q); }
                TestContext.WriteLine($"{k}: {lo:0.00} to {hi:0.00}, {step:0.000} a frame"); Assert.That(hi - lo, Is.InRange(.15, 1.7), k); Assert.That(step, Is.LessThan(.15), k);
            }
        }

        /// <summary>The lancer's cape, the fox tail on the steppe archer's hat and the ends of the hammerer's band stream back at a run; the old chief stays grey, whatever hair others get.</summary>
        [Test]
        public void CapesAndFoxTailsFlyBehindTheRiders()
        {
            foreach (var k in new[] { "rider", "steppe", "hammer" })
            {
                var m = models[k]; int a = m.Find("hair0"), c = m.Find("hair1"); Assert.That(a, Is.GreaterThan(0), k); Assert.That(c, Is.GreaterThan(a), k);
                var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 18)); b.Add(new Placement("shield", 1, 0, -18)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double far = 0;
                for (int i = 0; i < 200 && !b.Over && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); far = Math.Max(far, mo.Bones[a].RX); }
                TestContext.WriteLine($"{k}: back {far:0.00}"); Assert.That(far, Is.InRange(.15, 1.11), k); if (k != "steppe") continue;
                for (int i = 0; i < 90; i++) mo.Step(null, Battle.Step); Assert.That(Math.Abs(mo.Bones[a].RX), Is.LessThan(.2), "it hangs when he stands");
            }
            for (int seed = 1; seed < 30; seed++) { var h = Kin.Of(null, "chief", seed, models["chief"]).Hair; Assert.That(h.Max() - h.Min(), Is.LessThan(.25), "seed " + seed); }
        }

        /// <summary>Six clockwork heads, not one: the lower half of the grille drops for a cry, the weathervane spins and the cuckoo pops out at a blow, the fencer's tail is a watch chain.</summary>
        [Test]
        public void TheClockworkFolkHaveHeadsOfTheirOwn()
        {
            foreach (var k in new[] { "windup", "clock", "chimer", "alarm", "pendulum", "secondhand" })
            {
                var m = models[k]; int jaw = m.Find("jaw"), top = m.Find("bloom"); Assert.That(jaw, Is.GreaterThan(0), k); Assert.That(k == "secondhand" ? m.Find("hair1") : top, Is.GreaterThan(0), k);
                var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 14)); b.Add(new Placement("shield", 0, 1, 9)); b.Add(new Placement("shield", 1, 0, -14)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double open = 0, turn = 0, out_ = 0, z = top < 0 ? 0 : new FighterMotion(m, k, 3).Bones[top].Z, was = 0;
                for (int i = 0; i < 900 && !b.Over && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); open = Math.Max(open, mo.Bones[jaw].RX); if (top < 0) continue; var p = mo.Bones[top]; double d = Math.Abs(p.RY - was); if (i > 0) turn += Math.Min(d, Math.PI * 2 - d); was = p.RY; out_ = Math.Max(out_, p.Z - z); }
                TestContext.WriteLine($"{k}: jaw {open:0.00}, vane {turn:0.0}, out {out_:0.00}"); if (k != "clock") Assert.That(open, Is.InRange(.2, .7), k); // she stands behind and need not cry
                if (k == "chimer") Assert.That(turn, Is.GreaterThan(6)); if (k == "pendulum") Assert.That(out_, Is.InRange(.1, .2));
            }
        }

        /// <summary>The ice folk have hats, hair and beards of their own, their white hair stays white; bees go round the beekeeper's hive and are gone with it.</summary>
        [Test]
        public void TheIceFolkAndTheBeekeeper()
        {
            foreach (var (k, bone) in new[] { ("icewitch", "hair1"), ("frostmason", "beard"), ("skater", "bloom"), ("angler", "beard"), ("bee", "orbit") }) Assert.That(models[k].Find(bone), Is.GreaterThan(0), k);
            for (int i = 0; i < 60; i++) foreach (var k in new[] { "icewitch", "angler" }) foreach (var q in Kin.Of("ice", k, Kin.Seed(i * .7, i % 5, 0), models[k]).Hair) Assert.That(q, Is.InRange(.65f, 1.35f), k);
            var m = models["bee"]; int o = m.Find("orbit"); var calm = new FighterMotion(m, "bee", 3); double slow = 0, was = 0; for (int i = 0; i < 300; i++) { calm.Step(null, 1 / 60.0); double q = calm.Bones[o].RY, d = Math.Abs(q - was); if (i > 0) slow += Math.Min(d, Math.PI * 2 - d); was = q; }
            TestContext.WriteLine($"bees: {slow / 5:0.00} a second"); Assert.That(slow / 5, Is.InRange(1, 3)); Assert.That(m.Bones[o].Parent, Is.EqualTo(m.Find("hook")), "they fly with the hive");
        }

        /// <summary>Each of the crystal folk is a stone of his own colour; splinters go round four of them, faster in a fight, and go out when they fall.</summary>
        [Test]
        public void SplintersGoRoundTheCrystalFolk()
        {
            var six = new[] { "shard", "tuner", "druse", "prism", "spire", "diamond" };
            int[] Skin(string k) { var q = models[k].Fine.Palette.Where(p => p[3] == 4).OrderByDescending(p => p[0] + p[1] + p[2]).First(); return new int[] { q[0], q[1], q[2] }; }
            for (int i = 0; i < 6; i++) for (int j = 0; j < i; j++) { var a = Skin(six[i]); var c = Skin(six[j]); Assert.That(Enumerable.Range(0, 3).Sum(n => Math.Abs(a[n] - c[n])), Is.GreaterThan(24), six[i] + " and " + six[j]); }
            foreach (var k in new[] { "shard", "tuner", "prism", "diamond" })
            {
                var m = models[k]; int o = m.Find("orbit"); Assert.That(o, Is.GreaterThan(0), k); double Turn(FighterMotion.Pose p) => k == "prism" ? p.RZ : p.RY; double Way(double a, double c) { double d = Math.Abs(a - c); return Math.Min(d, Math.PI * 2 - d); }
                var calm = new FighterMotion(m, k, 3); double slow = 0, was = 0; for (int i = 0; i < 300; i++) { calm.Step(null, 1 / 60.0); double q = Turn(calm.Bones[o]); if (i > 0) slow += Way(q, was); was = q; }
                var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 14)); b.Add(new Placement("shield", 0, 1, 9)); b.Add(new Placement("shield", 1, 0, -14)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double fast = 0; was = 0;
                for (int i = 0; i < 900 && !b.Over && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); double q = Turn(mo.Bones[o]); if (i > 0) fast = Math.Max(fast, Way(q, was) / Battle.Step); was = q; }
                TestContext.WriteLine($"{k}: {slow / 5:0.00} a second at rest, {fast:0.00} at most in a fight"); Assert.That(slow / 5, Is.InRange(.3, .7), k); Assert.That(fast, Is.InRange(1.2, 5), k);
                f.Dead = true; for (int i = 0; i < 240; i++) mo.Step(f, Battle.Step); Assert.That(mo.Bones[o].SX, Is.LessThan(.05), k);
            }
        }

        /// <summary>What grows on the flower folk's heads moves: the sunflower's petals open and turn as he shoots and fold when he falls, the bamboo's leaves and the thistle's tuft swing and come to rest.</summary>
        [Test]
        public void FlowersOnHeadsSway()
        {
            foreach (var k in new[] { "sunflower", "bamboo", "burdock" })
            {
                var m = models[k]; int c = m.Find("bloom"); Assert.That(c, Is.GreaterThan(0), k);
                var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 14)); b.Add(new Placement("shield", 0, 4, 10)); b.Add(new Placement("shield", 1, 0, -14)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double was = 0, step = 0, far = 0, wide = 0, turn = 0;
                for (int i = 0; i < 900 && !b.Over && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); var p = mo.Bones[c]; if (i > 0) step = Math.Max(step, Math.Abs(p.RX - was)); was = p.RX; far = Math.Max(far, Math.Abs(p.RX)); wide = Math.Max(wide, p.SX); turn = Math.Max(turn, Math.Abs(p.RZ)); }
                TestContext.WriteLine($"{k}: leans {far:0.00}, {step:0.000} a frame, as wide as {wide:0.00}, turned {turn:0.00}"); Assert.That(step, Is.LessThan(.12), k); Assert.That(far, Is.InRange(.03, .6), k);
                if (k == "sunflower") { Assert.That(wide, Is.InRange(1.05, 1.2)); Assert.That(turn, Is.GreaterThan(.5)); }
                f.Dead = true; for (int i = 0; i < 300; i++) mo.Step(f, Battle.Step); if (k == "sunflower") Assert.That(mo.Bones[c].SX, Is.EqualTo(.74).Within(.02)); else Assert.That(mo.Bones[c].RX, Is.InRange(.2, .9), k + ": it hangs, or is pressed aside by the ground");
            }
            foreach (var k in new[] { "nettle", "gardener" }) Assert.That(models[k].Find("hair1"), Is.GreaterThan(0), k);
            foreach (var k in new[] { "nettle", "burdock", "thorn" }) Assert.That(models[k].Find("earL") > 0 && models[k].Find("earR") > 0, Is.True, k);
        }

        /// <summary>The fairy people's wings open and close while they stand, flutter on the run and hang when they fall; ears are on bones of their own, long hair swings.</summary>
        [Test]
        public void FairyWingsFlutter()
        {
            foreach (var k in new[] { "enchant", "shrinker", "gatekeeper", "whisper" })
            {
                var m = models[k]; int l = m.Find("hook"), r = m.Find("maul"); Assert.That(l > 0 && r > 0 && m.Find("earL") > 0 && m.Find("earR") > 0 && m.Find("hair0") > 0, Is.True, k);
                var calm = new FighterMotion(m, k, 3); double lo = 9, hi = -9; for (int i = 0; i < 600; i++) { calm.Step(null, 1 / 60.0); double q = calm.Bones[r].RY; lo = Math.Min(lo, q); hi = Math.Max(hi, q); Assert.That(calm.Bones[l].RY, Is.EqualTo(-q).Within(1e-4), k); }
                var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 14)); b.Add(new Placement("shield", 0, 4, 12)); b.Add(new Placement("shield", 1, 0, -14)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double was = 0, step = 0, way = 0; int n = 0;
                for (int i = 0; i < 600 && !b.Over && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); double q = mo.Bones[r].RY; if (i > 0) { way += Math.Abs(q - was); step = Math.Max(step, Math.Abs(q - was)); n++; } was = q; }
                TestContext.WriteLine($"{k}: calm {lo:0.00} to {hi:0.00}, {way / n * 60:0.0} a second in battle, {step:0.000} a frame"); Assert.That(hi - lo, Is.InRange(.35, .6), k); Assert.That(way / n * 60, Is.GreaterThan(.6), k); Assert.That(step, Is.LessThan(.2), k);
                f.Dead = true; for (int i = 0; i < 240; i++) mo.Step(f, Battle.Step); Assert.That(mo.Bones[r].RY, Is.InRange(k == "gatekeeper" ? .35 : .8, 1.25), k + " hang, or are pressed aside by the ground");
            }
        }

        /// <summary>Orcs chew as they wait and set their jaws before a fight; their ears listen; plaits and locks swing on springs, those of the sharper and the ice witch, the brawler's scarf, the healer's plait and kerchiefs too.</summary>
        [Test]
        public void OrcsSetTheirJawsAndPlaitsSwing()
        {
            foreach (var k in new[] { "brute", "shaman", "axer", "heaver", "duelist" })
            {
                var m = models[k]; int j = m.Find("jaw"); Assert.That(j > 0 && m.Find("mouth") > 0 && m.Find("earL") > 0 && m.Find("earR") > 0, Is.True, k); var calm = new FighterMotion(m, k, 3); double lo = 9, hi = -9, was = 0, step = 0;
                for (int i = 0; i < 1200; i++) { calm.Step(null, 1 / 60.0); double q = calm.Bones[j].RX; if (i > 0) step = Math.Max(step, Math.Abs(q - was)); was = q; lo = Math.Min(lo, q); hi = Math.Max(hi, q); }
                TestContext.WriteLine($"{k}: jaw {lo:0.000} to {hi:0.000}, {step:0.000} a frame"); Assert.That(lo, Is.GreaterThan(-.01), k); Assert.That(hi, Is.InRange(.02, .3), k); Assert.That(step, Is.LessThan(.05), k);
            }
            foreach (var k in new[] { "brute", "shaman", "heaver", "sharper", "icewitch", "headhunter", "bouncer", "brawler", "healer", "hooker" })
            {
                var m = models[k]; int a = m.Find("hair0"), b = m.Find("hair1"); Assert.That(a > 0 && b > 0, Is.True, k);
                var battle = new Battle(data, 7); battle.Add(new Placement(k, 0, 0, 14)); battle.Add(new Placement("shield", 0, 4, 12)); battle.Add(new Placement("brawler", 1, 0, -12)); battle.Tick(); var f = battle.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double lo = 9, hi = -9, was = 0, step = 0;
                for (int i = 0; i < 480 && !battle.Over && !f.Dead; i++) { battle.Tick(); mo.Step(f, Battle.Step); double q = mo.Bones[a].RX; if (i > 0) step = Math.Max(step, Math.Abs(q - was)); was = q; lo = Math.Min(lo, q); hi = Math.Max(hi, q); }
                TestContext.WriteLine($"{k}: hair {lo:0.00} to {hi:0.00}, {step:0.000} a frame"); Assert.That(lo, Is.GreaterThan(-.05), k); Assert.That(hi, Is.InRange(.1, 1.11), k); Assert.That(step, Is.LessThan(.15), k);
            }
        }

        /// <summary>Giants differ in skin, their ears listen, and four of them carry a paunch that breathes, sags at every step and never flies about.</summary>
        [Test]
        public void GiantsCarryTheirPaunches()
        {
            foreach (var k in new[] { "troll", "hurler", "bouncer", "avenger" })
            {
                var m = models[k]; int p = m.Find("belly"); Assert.That(p > 0 && m.Find("earL") > 0 && m.Find("earR") > 0, Is.True, k); var calm = new FighterMotion(m, k, 3); double lo = 9, hi = -9;
                for (int i = 0; i < 600; i++) { calm.Step(null, 1 / 60.0); double q = calm.Bones[p].SZ; lo = Math.Min(lo, q); hi = Math.Max(hi, q); }
                Assert.That(hi - lo, Is.InRange(.06, .2), k + " breathes");
                var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 14)); b.Add(new Placement("shield", 1, 0, -12)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double y0 = 9, y1 = -9, was = double.NaN, step = 0;
                for (int i = 0; i < 480 && !b.Over && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); double q = mo.Bones[p].Y; if (i > 0) step = Math.Max(step, Math.Abs(q - was)); was = q; y0 = Math.Min(y0, q); y1 = Math.Max(y1, q); }
                TestContext.WriteLine($"{k}: breath {hi - lo:0.000}, sags {y1 - y0:0.000}, {step:0.000} a frame"); Assert.That(y1 - y0, Is.InRange(.02, .12), k); Assert.That(step, Is.LessThan(.03), k);
            }
        }

        /// <summary>Goblins prick up their long ears and droop them in fear; the headhunter's kerchief flies behind him.</summary>
        [Test]
        public void GoblinsEarsShowTheirMood()
        {
            foreach (var k in new[] { "goblin", "trapper", "walker", "headhunter", "huckster", "sharper" })
            {
                var m = models[k]; int l = m.Find("earL"), r = m.Find("earR"); Assert.That(l > 0 && r > 0, Is.True, k); if (k == "headhunter") Assert.That(m.Find("hair0") > 0 && m.Find("hair1") > 0, Is.True, k);
                var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 14)); b.Add(new Placement("shield", 0, 4, 12)); b.Add(new Placement("brawler", 1, 0, -12)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double lo = 9, hi = -9, was = 0, step = 0, bold = 0, afraid = 0;
                for (int i = 0; i < 300 && !b.Over && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); double q = mo.Bones[r].RY; if (i > 0) step = Math.Max(step, Math.Abs(q - was)); was = q; lo = Math.Min(lo, q); hi = Math.Max(hi, q); }
                Assert.That(f.Dead, Is.False, k); for (int i = 0; i < 200; i++) { mo.Step(f, Battle.Step); if (i >= 100) bold += mo.Bones[l].RY / 100; }
                f.FearT = 5; for (int i = 0; i < 200; i++) { mo.Step(f, Battle.Step); if (i >= 100) afraid += mo.Bones[l].RY / 100; }
                TestContext.WriteLine($"{k}: ears {lo:0.00} to {hi:0.00}, {step:0.000} a frame, bold {bold:0.00}, afraid {afraid:0.00}"); Assert.That(hi - lo, Is.InRange(k == "huckster" ? .03 : .1, 1.4), k + " (the huckster keeps out of the fight)"); Assert.That(step, Is.LessThan(.25), k); Assert.That(bold - afraid, Is.InRange(.15, 1), k);
            }
        }

        /// <summary>The paper folk each fold a hat of their own; the fortune-teller's opens now one way, now the other, and smoothly.</summary>
        [Test]
        public void ThePaperOracleOpens()
        {
            var m = models["teller"]; var p = Enumerable.Range(0, 4).Select(k => m.Find("petal" + k)).ToArray(); Assert.That(p.Min(), Is.GreaterThan(0));
            var calm = new FighterMotion(m, "teller", 3); double wide = 0, deep = 0, jump = 0, x = 0, z = 0;
            for (int i = 0; i < 1200; i++) { calm.Step(null, 1 / 60.0); var a = calm.Bones[p[0]]; var b = calm.Bones[p[2]]; if (i > 0) jump = Math.Max(jump, Math.Max(Math.Abs(a.RX - x), Math.Abs(a.RZ - z))); x = a.RX; z = a.RZ; wide = Math.Max(wide, -a.RZ); deep = Math.Max(deep, a.RX); Assert.That(a.RZ + b.RZ, Is.EqualTo(0).Within(1e-4)); Assert.That(a.RX + b.RX, Is.EqualTo(0).Within(1e-4)); }
            TestContext.WriteLine($"opens {wide:0.00} and {deep:0.00}, {jump:0.000} a frame"); Assert.That(wide, Is.InRange(.3, .5)); Assert.That(deep, Is.InRange(.3, .5)); Assert.That(jump, Is.LessThan(.08));
        }

        /// <summary>Waiting, the gum bubble is blown up and bursts, over and over; the cake has a face at last and its upper layer sways.</summary>
        [Test]
        public void TheSweetFolkAreAlive()
        {
            var g = models["gummer"]; int hook = g.Find("hook"); var gum = new FighterMotion(g, "gummer", 3); double was = 0, big = 0, rise = 0; int bursts = 0;
            for (int i = 0; i < 900; i++) { gum.Step(null, 1 / 60.0); double q = gum.Bones[hook].SX; if (i > 0) { rise = Math.Max(rise, q - was); if (was >= .5 && q < .5) bursts++; } big = Math.Max(big, q); was = q; }
            Assert.That(big, Is.InRange(.9, 1.1)); Assert.That(rise, Is.LessThan(.05), "it grows, it does not jump");
            var t = models["tort"]; Assert.That(new[] { t.Find("smile"), t.Find("eyes"), t.Find("hook") }.Min(), Is.GreaterThan(0)); var eyes = t.Bones[t.Find("eyes")]; int top = t.Find("hook"); var cake = new FighterMotion(t, "tort", 3); double lo = 9, hi = -9;
            for (int i = 0; i < 300; i++) { cake.Step(null, 1 / 60.0); lo = Math.Min(lo, cake.Bones[top].RZ); hi = Math.Max(hi, cake.Bones[top].RZ); }
            TestContext.WriteLine($"bubble up to {big:0.00}, {rise:0.000} a frame, {bursts} drops, layer {hi - lo:0.000}"); Assert.That(bursts, Is.GreaterThan(1)); Assert.That(hi - lo, Is.InRange(.03, .15));
        }

        /// <summary>Light goes through jelly, gum, glaze and a ghost (5), ice and crystal (6) and through nobody else; no crystal is dyed brown, no ice yellow.</summary>
        [Test]
        public void LightGoesThroughJellyIceAndCrystal()
        {
            foreach (var k in data.Order)
            {
                string race = data.Unit(k).Race ?? "people"; var kinds = models[k].Fine.Palette.Select(p => (int)p[4]).Distinct().ToArray(); Assert.That(kinds, Is.SubsetOf(new[] { 0, 1, 2, 5, 6, 7 }), k);
                bool jelly = race == "jelly", hard = race == "gem" || race == "ice"; Assert.That(kinds.Contains(5), Is.EqualTo(jelly || k == "icegolem" || k == "gummer" || k == "toffee" || k == "tort" || k == "deathcap" || k == "ghost"), k); /* gum, caramel, glaze, dew, a ghost */ Assert.That(kinds.Contains(6), Is.EqualTo(hard && k != "mammoth" || k == "healer"), k); if (!hard || k == "mammoth") continue; // his own is fur
                var own = models[k].Fine.Palette.Where(p => p[3] == 4).OrderByDescending(p => p[0] + p[1] + p[2]).First();
                for (int i = 0; i < 40; i++) { var t = Kin.Of(race, k, Kin.Seed(i * .7, i % 5, 0), models[k]).Skin; double Lit(int c) => Math.Pow(own[c] / 255.0, 2.2) * t[c]; if (race == "ice") Assert.That(Lit(2), Is.GreaterThan(Lit(0)), k + " stays cold"); else { int top = Enumerable.Range(0, 3).OrderByDescending(c => (int)own[c]).First(); Assert.That(Lit(top), Is.GreaterThan(.8 * Enumerable.Range(0, 3).Max(Lit)), k + " keeps the colour of his stone"); } }
            }
        }

        /// <summary>Insects search with their feelers and open their jaws for a bite.</summary>
        [Test]
        public void InsectsFeelAndBite()
        {
            foreach (var k in new[] { "ant", "queen", "beetle", "sprayer", "cicada", "wasp", "mosquito" })
            {
                var m = models[k]; int feel = m.Find("feelL"), tip = m.Find("feelR2"), man = m.Find("manR"); Assert.That(Math.Min(feel, tip), Is.GreaterThan(0), k); Assert.That(man > 0, Is.EqualTo(k != "mosquito"), k); double lo = 9, hi = -9, jump = 0, was = 0, open = -9, shut = 9, snap = 0, jaw = 0;
                var calm = new FighterMotion(m, k, 3); for (int i = 0; i < 600; i++) { calm.Step(null, 1 / 60.0); double y = calm.Bones[feel].RX; lo = Math.Min(lo, y); hi = Math.Max(hi, y); if (i > 0) jump = Math.Max(jump, Math.Abs(y - was)); was = y; }
                Assert.That(hi - lo, Is.InRange(.15, 1.2), k + " feels"); Assert.That(jump, Is.LessThan(.12), k);
                if (man < 0) continue; var b = new Battle(data, 5); b.Add(new Placement(k, 0, 0, 8)); b.Add(new Placement("shield", 1, 0, -8)); b.Tick(); var f = b.Fighters[0]; var mo = new FighterMotion(m, k, 3);
                for (int i = 0; i < 1200 && (i < 5 || !b.Over); i++) { b.Tick(); mo.Step(f, Battle.Step); double y = mo.Bones[man].RY; open = Math.Max(open, y); shut = Math.Min(shut, y); if (i > 0) snap = Math.Max(snap, Math.Abs(y - jaw)); jaw = y; }
                TestContext.WriteLine($"{k}: feelers {lo:0.00} to {hi:0.00}, jaws {shut:0.00} to {open:0.00}, snap {snap:0.00}"); Assert.That(open - shut, Is.InRange(.2, .8), k + " bites"); Assert.That(snap, Is.LessThan(.45), k);
            }
        }

        /// <summary>The dragon folk's small wings beat together at a run and only breathe at rest.</summary>
        [Test]
        public void SmallWingsBeat()
        {
            foreach (var k in new[] { "scale", "flamepriest" }) // the spiketail has none
            {
                var m = models[k]; int l = m.Find("vaneL"), r = m.Find("vaneR"); Assert.That(Math.Min(l, r), Is.GreaterThan(0), k + " has wings");
                var b = new Battle(data, 5); b.Add(new Placement(k, 0, 0, 13)); b.Add(new Placement("brawler", 1, 0, -13)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double lo = 9, hi = -9, jump = 0, was = double.NaN;
                for (int i = 0; i < 90; i++) { b.Tick(); mo.Step(f, Battle.Step); double y = mo.Bones[r].RY; Assert.That(mo.Bones[l].RY, Is.EqualTo(-y).Within(1e-4), k); lo = Math.Min(lo, y); hi = Math.Max(hi, y); if (!double.IsNaN(was)) jump = Math.Max(jump, Math.Abs(y - was)); was = y; }
                var still = new FighterMotion(m, k, 3); double low = 9, high = -9; for (int i = 0; i < 400; i++) { still.Step(null, 1 / 60.0); if (i > 60) { double y = still.Bones[r].RY; low = Math.Min(low, y); high = Math.Max(high, y); } }
                TestContext.WriteLine($"{k}: {lo:0.00} to {hi:0.00} at a run, jump {jump:0.00}, {low:0.00} to {high:0.00} at rest"); Assert.That(hi - lo, Is.GreaterThan(.2), k); Assert.That(jump, Is.LessThan(.2), k); Assert.That(high - low, Is.InRange(.03, hi - lo), k);
            }
        }

        /// <summary>Winners rejoice, each folk in its own way, without a jerk; the blow and the fall carry on from the pose they find him in.</summary>
        [Test]
        public void JoyAndFallsAreSmooth()
        {
            double worstJoy = 0, worstFall = 0; string whoJoy = "", whoFall = ""; var ways = new HashSet<string>();
            foreach (var k in data.Order)
            {
                var m = models[k]; var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 13)); b.Add(new Placement("brawler", 1, 0, -13)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); var was = new float[m.Bones.Length * 4]; double moved = 0, step = 0; int bone = 0; string shape = "";
                void Look(bool first)
                {
                    step = 0; for (int i = 0; i < mo.Bones.Length; i++) { var p = mo.Bones[i]; string n = m.Bones[i].Name; Assert.That(float.IsNaN(p.RX + p.RY + p.RZ + p.Y), Is.False, k + " " + n); FighterMotion.Turn(p.RX, p.RY, p.RZ, out var x, out var y, out var z, out var w); // the turn itself, not its three angles: they leap where the turn does not
                        if (!first && !n.StartsWith("hook") && !n.StartsWith("maul") && !n.StartsWith("wing") && !n.StartsWith("vane")) { double d = 2 * Math.Acos(Math.Min(1, Math.Abs(x * was[i * 4] + y * was[i * 4 + 1] + z * was[i * 4 + 2] + w * was[i * 4 + 3]))); if (d > step) { step = d; bone = i; } } was[i * 4] = x; was[i * 4 + 1] = y; was[i * 4 + 2] = z; was[i * 4 + 3] = w; }
                }
                for (int i = 0; i < 60; i++) mo.Step(f, 1 / 60.0); Look(true);
                for (int i = 0; i < 360; i++) { mo.Step(f, 1 / 60.0, true); Look(false); moved += step; if (step > worstJoy) { worstJoy = step; whoJoy = k + " " + m.Bones[bone].Name + " at " + i; } if (i % 45 == 44) shape += Math.Round(mo.Bones[Math.Max(0, m.Find("armR"))].RX, 1) + "/" + Math.Round(mo.Bones[Math.Max(0, m.Find("body"))].RX, 1) + " "; }
                Assert.That(moved, Is.GreaterThan(1), k + " rejoices"); ways.Add(shape);
                mo.Step(f, 1 / 60.0); Look(true); f.Hurt(f.MaxHp * 9 + 9999, 1, 0, 0, 0, false, null); if (!f.Dead) continue; // some are saved by a skill of theirs
                for (int i = 0; i < 180; i++) { mo.Step(f, 1 / 60.0); Look(false); if (step > worstFall) { worstFall = step; whoFall = k + " " + m.Bones[bone].Name + " at " + i; } } Assert.That(mo.Fallen, Is.EqualTo(1).Within(.02), k + " lies");
            }
            TestContext.WriteLine($"largest turn in a frame: joy {worstJoy:0.00} ({whoJoy}), fall {worstFall:0.00} ({whoFall}); {ways.Count} different dances"); Assert.That(worstJoy, Is.LessThan(.75)); Assert.That(worstFall, Is.LessThan(.75)); Assert.That(ways.Count, Is.GreaterThan(60));
        }

        /// <summary>Lips are shut while he waits, part when he charges, strikes or is hit, and never snap from one to the other.</summary>
        [Test]
        public void FacesCryOut()
        {
            int n = 0, shouted = 0;
            foreach (var k in data.Order)
            {
                var m = models[k]; int at = m.Find("mouth"), jaw = m.Find("jaw"); if (at < 0 && jaw < 0 && m.Find("smile") < 0) continue; n++; var mo = new FighterMotion(m, k, 3); for (int i = 0; i < 20; i++) mo.Step(null, 1 / 60.0);
                Assert.That(mo.Gape, Is.LessThan(.05), k + " waits with his mouth shut"); if (at >= 0) Assert.That(mo.Bones[at].SY, Is.LessThan(.01), k);
                var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 9)); b.Add(new Placement("brawler", 1, 0, -9)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); mo = new FighterMotion(m, k, 3); double was = 0, most = 0, step = 0;
                for (int i = 0; i < 720 && !b.Over && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); most = Math.Max(most, mo.Gape); step = Math.Max(step, Math.Abs(mo.Gape - was)); was = mo.Gape; }
                if (most > .5) shouted++; Assert.That(step, Is.LessThan(.75), k); f.Hurt(f.MaxHp * 9 + 9999, 1, 0, 0, 0, false, null); if (!f.Dead) continue; for (int i = 0; i < 150; i++) mo.Step(f, 1 / 60.0); Assert.That(mo.Gape, Is.InRange(.1, .4), k + " lies still");
            }
            TestContext.WriteLine($"{n} mouths, {shouted} of them were heard"); Assert.That(n, Is.GreaterThan(120)); Assert.That(shouted, Is.GreaterThan(n * 3 / 4));
        }

        [Test]
        public void BeardsSwing()
        {
            int n = 0;
            foreach (var k in data.Order)
            {
                var m = models[k]; int at = m.Find("beard"); if (at < 0) continue; n++; var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 12)); b.Add(new Placement("shield", 0, 4, 12)); b.Add(new Placement("brawler", 1, 0, -12)); /* a comrade: those who do not fight have lost when they are alone */ b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double lo = 9, hi = -9, was = 0, step = 0;
                for (int i = 0; i < 480 && !b.Over && !f.Dead; i++) { b.Tick(); mo.Step(f, Battle.Step); double a = mo.Bones[at].RX; if (i > 0) step = Math.Max(step, Math.Abs(a - was)); was = a; lo = Math.Min(lo, a); hi = Math.Max(hi, a); }
                Assert.That(hi - lo, Is.InRange(.08, 1.3), k + "'s beard swings, but not over his head"); Assert.That(step, Is.LessThan(.3), k);
            }
            Assert.That(n, Is.GreaterThan(6));
        }

        /// <summary>The mammoth's trunk bends in three and curls when it goes up; its ears and the bull's stand out before a blow. Nothing jumps.</summary>
        [Test]
        public void TrunkAndEarsAreAlive()
        {
            foreach (var k in new[] { "mammoth", "beast" })
            {
                var m = models[k]; int ear = m.Find("earR"), nose = m.Find("nose2"); Assert.That(ear, Is.GreaterThan(0), k); Assert.That(nose >= 0, Is.EqualTo(k == "mammoth"), k);
                var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 12)); b.Add(new Placement(k, 1, 0, -12)); b.Tick(); var f = b.Fighters[0]; var mo = new FighterMotion(m, k, 3); double lo = 9, hi = -9, curl = 0, was = 0, tip = 0, step = 0;
                for (int i = 0; i < 900 && !b.Over; i++)
                {
                    b.Tick(); mo.Step(f, Battle.Step); double a = mo.Bones[ear].RY, c = nose < 0 ? 0 : mo.Bones[nose].RX; if (i > 0) step = Math.Max(step, Math.Max(Math.Abs(a - was), Math.Abs(c - tip))); was = a; tip = c; lo = Math.Min(lo, a); hi = Math.Max(hi, a); curl = Math.Min(curl, c);
                }
                Assert.That(hi - lo, Is.InRange(.25, 1.4), k + "'s ears move"); Assert.That(step, Is.LessThan(.3), k); if (nose >= 0) Assert.That(curl, Is.InRange(-1.4, -.5), "the trunk curls");
            }
        }

        /// <summary>Griffin and dragons fold their wings on the placing screen and have them open soon after the battle begins.</summary>
        [Test]
        public void GreatWingsFoldAtRest()
        {
            foreach (var k in new[] { "griffin", "dragon", "drakeling" })
            {
                var m = models[k]; int l = m.Find("wingL"), r = m.Find("wingR"); var mo = new FighterMotion(m, k, 3); for (int i = 0; i < 60; i++) mo.Step(null, 1 / 60.0); Assert.That(mo.Bones[l].RY, Is.LessThan(-.8f), k); Assert.That(mo.Bones[r].RY, Is.GreaterThan(.8f), k);
                var b = new Battle(data, 5); b.Add(new Placement(k, 0, 0, 13)); b.Add(new Placement("brawler", 1, 0, -13)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); float was = mo.Bones[l].RY, jump = 0; for (int i = 0; i < 90; i++) { b.Tick(); mo.Step(f, Battle.Step); jump = Math.Max(jump, Math.Abs(mo.Bones[l].RY - was)); was = mo.Bones[l].RY; } Assert.That(Math.Abs(was), Is.LessThan(.1f), k); Assert.That(jump, Is.LessThan(.3f), k);
            }
        }

        [Test]
        public void WinnersTurnToTheWatcher()
        {
            foreach (var k in data.Order)
            {
                var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 13)); b.Add(new Placement("brawler", 1, 0, -13)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(models[k], k, 3); double ex = f.X + 9, ez = f.Z + 9, was = 0, start = 0, most = 0;
                double Off(double a) => Math.Abs(Math.Atan2(Math.Sin(a - Math.Atan2(9, 9)), Math.Cos(a - Math.Atan2(9, 9))));
                for (int i = 0; i < 30; i++) { mo.Step(f, 1 / 60.0); Assert.That(was = mo.Facing(f, 1 / 60.0, false, ex, ez), Is.EqualTo(f.Face), k + " fights on"); } start = Off(was);
                for (int i = 0; i < 180; i++) { mo.Step(f, 1 / 60.0, true); double a = mo.Facing(f, 1 / 60.0, true, ex, ez); most = Math.Max(most, Math.Abs(Math.Atan2(Math.Sin(a - was), Math.Cos(a - was)))); was = a; }
                Assert.That(most, Is.LessThan(.075), k + " does not jump round"); bool stands = k == "catapult" || k == "ballista" || k == "sandworm" || f.SegP != null; if (!stands) Assert.That(Off(was), Is.LessThan(start * .2 + .02), k + " looks at us"); else Assert.That(was, Is.EqualTo(f.Face), k + " stays as it stood");
            }
        }

        /// <summary>Every folk walks in its own way: goblins take short quick steps bent double, the dead drag a foot, clockwork moves by ticks.</summary>
        [Test]
        public void EveryFolkWalksItsOwnWay()
        {
            (double steps, double bent, double left, double right, double still) Walk(string k)
            {
                var b = new Battle(data, 5); b.Add(new Placement(k, 0, 0, 14)); b.Add(new Placement("brawler", 1, 0, -14)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var m = models[k]; var mo = new FighterMotion(m, k, 3);
                int L = m.Find("legL"), body = m.Find("body"), kl = m.Find("kneeL"), kr = m.Find("kneeR"), turns = 0, n = 0, rest = 0; double was = 0, bent = 0, a = 0, c = 0, way = 0, x = f.X, z = f.Z;
                for (int i = 0; i < 170; i++)
                {
                    b.Tick(); mo.Step(f, Battle.Step); double r = mo.Bones[L].RX - mo.Bones[m.Find("legR")].RX; if (i < 20) { was = r; x = f.X; z = f.Z; continue; }
                    if (r > 0 != was > 0) turns++; if (Math.Abs(r - was) < .012) rest++; was = r; n++; bent += mo.Bones[body].RX; a = Math.Max(a, mo.Bones[kl].RX); c = Math.Max(c, mo.Bones[kr].RX); way += Math.Sqrt((f.X - x) * (f.X - x) + (f.Z - z) * (f.Z - z)); x = f.X; z = f.Z;
                }
                Assert.That(way, Is.GreaterThan(2), k + " walks"); return (turns / way * m.Scale, bent / n, a, c, (double)rest / n);
            }
            var man = Walk("brawler"); var goblin = Walk("goblin"); var dead = Walk("skeleton"); var gear = Walk("windup"); var elf = Walk("dancer");
            Assert.That(goblin.steps, Is.GreaterThan(man.steps * 1.12), "a goblin takes more steps"); Assert.That(goblin.bent, Is.GreaterThan(man.bent + .06), "bent double"); Assert.That(elf.bent, Is.LessThan(goblin.bent), "an elf walks upright");
            Assert.That(dead.right, Is.LessThan(dead.left * .8), "the dead drag a foot"); Assert.That(man.right, Is.EqualTo(man.left).Within(.12)); Assert.That(gear.still, Is.GreaterThan(man.still + .15), "clockwork stops between its ticks");
        }

        /// <summary>A plait, a plume or a scarf that has bones of its own hangs on them: with no point on the bone it would stay stiff.</summary>
        [Test]
        public void WhatHangsHangsOnItsBones()
        {
            foreach (var one in models) foreach (string n in new[] { "hair0", "hair1", "cape", "jaw", "earL", "earR" })
            {
                string k = one.Key; var m = one.Value; int at = m.Find(n); if (at < 0) continue;
                Assert.That(Enumerable.Range(0, m.Fine.Count).Count(i => m.Fine.Bone0[i] == at || m.Fine.Bone1[i] == at), Is.GreaterThan(3), $"{k}: nothing hangs on {n}");
            }
        }

        /// <summary>The wind of the field carries cloaks and hair its own way, whichever way he faces (as against what they hang from: he himself leans into it).</summary>
        [Test]
        public void TheWindCarriesCloaksAndHair()
        {
            try
            {
                foreach (var (k, bone) in new[] { ("ranger", "cape"), ("banner", "cape"), ("healer", "hair1"), ("luna", "hair1"), ("chief", "cape") })
                {
                    var m = models[k]; var fine = m.Fine; int at = m.Find(bone), up = m.Bones[at].Parent; while (m.Bones[up].Name.StartsWith("hair")) up = m.Bones[up].Parent; var rest = Places(m, new FighterMotion(m, k, 3), true).Select(Inverse).ToArray(); var on = Enumerable.Range(0, fine.Count).Where(i => fine.Bone0[i] == at || fine.Bone1[i] == at).ToArray();
                    foreach (double face in new[] { 0, 1.57, 3.1, -1.57 }) foreach (int way in new[] { 1, -1 })
                    {
                        double[] Middle(double gale)
                        {
                            var b = new Battle(data, 5); b.Add(new Placement(k, 0, 0, 9)); b.Add(new Placement("brawler", 1, 0, -9)); var f = b.Fighters.First(u => u.Def.Id == k); f.Face = face; var mo = new FighterMotion(m, k, 3); FighterMotion.Gale = gale; double x = 0, z = 0; int n = 0;
                            for (int i = 0; i < 120; i++) { mo.Step(f, 1 / 30.0); if (i < 60 || i % 6 != 0) continue; var now = Places(m, mo); var q = Mul(now[at], rest[at]); var stiff = Mul(now[up], rest[up]); for (int j = 0; j < q.Length; j++) q[j] -= stiff[j]; foreach (int v in on) { x += q[0] * fine.Pos[v * 3] + q[1] * fine.Pos[v * 3 + 1] + q[2] * fine.Pos[v * 3 + 2] + q[3]; z += q[8] * fine.Pos[v * 3] + q[9] * fine.Pos[v * 3 + 1] + q[10] * fine.Pos[v * 3 + 2] + q[11]; n++; } }
                            return new[] { x / n, z / n };
                        }
                        var calm = Middle(0); var blown = Middle(way); double lx = blown[0] - calm[0], lz = blown[1] - calm[1], X = lx * Math.Cos(face) + lz * Math.Sin(face);
                        TestContext.WriteLine($"{k} {face} {way}: {X:0.000}"); Assert.That(X * way, Is.GreaterThan(Math.Sin(face) * way > .5 ? -.02 : .03), $"{k} facing {face}: against the wind"); // from behind it only presses the cloak to his back
                    }
                }
            }
            finally { FighterMotion.Gale = 0; }
        }

        /// <summary>Whoever goes on two legs keeps a foot on the ground, standing or walking: he neither floats nor wades.</summary>
        [Test]
        public void NoTwoStandQuiteAlike()
        {
            var m = models["brawler"]; int l = m.Find("legL"), r = m.Find("legR"); var ways = new HashSet<string>();
            for (int n = 0; n < 12; n++)
            {
                var mo = new FighterMotion(m, "brawler", n) { Race = "people" }; double apart = 0, outward = 0, ahead = 0; for (int i = 0; i < 90; i++) { mo.Step(null, 1 / 30.0); apart += (mo.Bones[r].RZ - mo.Bones[l].RZ) / 90; outward += (mo.Bones[r].RY - mo.Bones[l].RY) / 90; ahead += (mo.Bones[r].RX - mo.Bones[l].RX) / 90; }
                Assert.That(apart, Is.InRange(.08, .4), n + ": his feet"); Assert.That(outward, Is.InRange(.2, 1), n + ": his toes"); ways.Add($"{Math.Round(apart * 12)}/{Math.Sign(Math.Round(ahead * 8))}");
            }
            Assert.That(ways.Count, Is.GreaterThan(2));
        }

        [Test]
        public void AShaftIsHeldInBothHandsAndStopsAtTheFoe()
        {
            foreach (string id in new[] { "spear", "spire", "triton", "imp", "bamboo" })
                foreach (string foe in new[] { "brawler", "troll" })
                {
                    var b = new Battle(data, 5); Fighter me = b.Add(new Placement(id, 0, 0, -3)), he = b.Add(new Placement(foe, 1, 0, 3)); he.Hp = he.MaxHp = me.Hp = me.MaxHp = 9999;
                    var mo = new FighterMotion(models[id], id, 3) { Race = me.Def.Race }; double was = double.NaN, worst = -9, jump = 0, nearest = 9; int met = 0;
                    for (int i = 0; i < 900; i++)
                    {
                        b.Tick(); mo.Step(me, Battle.Step); double size = models[id].Scale, dx = he.X - me.X, dz = he.Z - me.Z, far = Math.Sqrt(dx * dx + dz * dz), fore = dx * Math.Sin(me.Face) + dz * Math.Cos(me.Face);
                        Assert.That(mo.TipAhead, Is.GreaterThan(.2), id + ": the tip is before him"); Assert.That(mo.TipHigh, Is.InRange(.3, 3));
                        if (far - me.R - he.R > 1.3 || fore < far * .97) { was = double.NaN; continue; }
                        met++; worst = Math.Max(worst, mo.TipAhead * size - far); nearest = Math.Min(nearest, far - mo.TipAhead * size); if (!double.IsNaN(was)) jump = Math.Max(jump, Math.Abs(mo.TipAhead - was)); was = mo.TipAhead;
                    }
                    Assert.That(met, Is.GreaterThan(200), id + " fought " + foe); Assert.That(worst, Is.LessThan(he.R * .5), id + ": out of the back of " + foe); Assert.That(nearest, Is.LessThan(he.R + .15), id + ": his thrust reaches " + foe); Assert.That(jump, Is.LessThan(.3), id + ": the tip jumps");
                }
            Assert.That(double.IsNaN(new FighterMotion(models["knight"], "knight", 3).TipAhead));
        }

        [Test]
        public void AHeavyHaftIsSwungWithBothHands()
        {
            foreach (string id in new[] { "headsman", "lumber", "reaper", "troll", "avenger", "miner", "alpha", "chimer", "druse" })
            {
                var b = new Battle(data, 5); Fighter me = b.Add(new Placement(id, 0, 0, -3)), he = b.Add(new Placement("brawler", 1, 0, 3)); he.Hp = he.MaxHp = me.Hp = me.MaxHp = 9999;
                var mo = new FighterMotion(models[id], id, 3) { Race = me.Def.Race }; mo.Step(me, Battle.Step); Assert.That(double.IsNaN(mo.HandOff), id + " carries it in one hand"); int both = 0, all = 0; double worst = 0;
                for (int i = 0; i < 1200; i++)
                {
                    b.Tick(); mo.Step(me, Battle.Step); double dx = he.X - me.X, dz = he.Z - me.Z; if (Math.Sqrt(dx * dx + dz * dz) - me.R - he.R > 1.2) continue;
                    all++; if (!double.IsNaN(mo.HandOff)) { both++; worst = Math.Max(worst, mo.HandOff); }
                }
                Assert.That(all, Is.GreaterThan(300), id); Assert.That(both, Is.GreaterThan(all * .8), id + ": both hands"); Assert.That(worst, Is.LessThan(.03), id + ": the left hand is on the haft");
            }
        }

        [Test]
        public void AStabGoesIntoTheFoeNotOutOfHisBack()
        {
            foreach (string id in new[] { "knight", "brawler", "secondhand", "prism", "goblin", "sharper" })
            {
                var b = new Battle(data, 5); Fighter me = b.Add(new Placement(id, 0, 0, -2)), he = b.Add(new Placement("brawler", 1, 0, 2)); var mo = new FighterMotion(models[id], id, 3) { Race = me.Def.Race }; double worst = -9, back = 9, deep = -9; int seen = 0;
                for (int i = 0; i < 1800; i++)
                {
                    he.Hp = he.MaxHp = me.Hp = me.MaxHp = 9999; b.Tick(); mo.Step(me, Battle.Step); double dx = he.X - me.X, dz = he.Z - me.Z, far = Math.Sqrt(dx * dx + dz * dz); if (far - me.R - he.R > .9 || double.IsNaN(mo.TipAhead)) continue;
                    seen++; double tip = mo.TipAhead * models[id].Scale - far; worst = Math.Max(worst, tip); back = Math.Min(back, tip); deep = Math.Max(deep, tip);
                }
                Assert.That(seen, Is.GreaterThan(40), id); Assert.That(worst, Is.LessThan(he.R + .12), id + ": the point comes out of his back"); Assert.That(deep, Is.GreaterThan(-he.R - .25), id + ": the point reaches him");
            }
        }

        [Test]
        public void TheWeaponFliesOutOfTheHandOfTheFallen()
        {
            int lost = 0, kept = 0;
            foreach (string id in new[] { "knight", "headsman", "spear", "brawler", "skeleton", "lumber" })
                for (int seed = 0; seed < 8; seed++)
                {
                    var b = new Battle(data, 5); Fighter me = b.Add(new Placement(id, 0, 0, -1)), he = b.Add(new Placement("brute", 1, 0, 1)); b.Add(new Placement("archer", 0, 12, -14)); me.Hp = 1; he.Hp = he.MaxHp = 9999;
                    var mo = new FighterMotion(models[id], id, seed) { Race = me.Def.Race }; double was = double.NaN, highest = 0; int dead = 0;
                    for (int i = 0; i < 900 && dead < 150; i++)
                    {
                        b.Tick(); mo.Step(me, Battle.Step); if (!me.Dead) { Assert.That(mo.Dropped, Is.False, id + " lives and holds it"); continue; }
                        dead++; if (!mo.Dropped) continue; Assert.That(mo.DropLow, Is.GreaterThan(0), id + ": in the ground"); highest = Math.Max(highest, mo.DropLow); if (!double.IsNaN(was)) Assert.That(Math.Abs(mo.DropLow - was), Is.LessThan(.2), id + ": it jumps"); was = mo.DropLow;
                    }
                    Assert.That(dead, Is.GreaterThan(100), id + " fell"); if (mo.Dropped) { lost++; Assert.That(mo.DropLow, Is.LessThan(.06), id + ": it lies"); Assert.That(highest, Is.GreaterThan(.2), id + ": it flew"); } else kept++;
                }
            Assert.That(lost, Is.GreaterThan(15)); Assert.That(kept, Is.GreaterThan(3));
        }

        [Test]
        public void ShieldsAndBowsFlyOutOfTheHandsOfTheFallen()
        {
            int lost = 0, kept = 0;
            foreach (string id in new[] { "shield", "warden", "skeleton", "dancer", "snaketooth", "archer", "ranger", "hawkeye" })
                for (int seed = 0; seed < 6; seed++)
                {
                    var b = new Battle(data, 5); Fighter me = b.Add(new Placement(id, 0, 0, -1)), he = b.Add(new Placement("brute", 1, 0, 1)); b.Add(new Placement("archer", 0, 12, -14)); me.Hp = 1; he.Hp = he.MaxHp = 9999;
                    var mo = new FighterMotion(models[id], id, seed) { Race = me.Def.Race }; double was = double.NaN; int dead = 0;
                    for (int i = 0; i < 900 && dead < 150; i++)
                    {
                        b.Tick(); mo.Step(me, Battle.Step); if (!me.Dead) { Assert.That(mo.DroppedLeft, Is.False, id + " lives and holds it"); continue; }
                        dead++; if (!mo.DroppedLeft) continue; Assert.That(mo.DropLowLeft, Is.GreaterThan(0), id + ": in the ground"); if (!double.IsNaN(was)) Assert.That(Math.Abs(mo.DropLowLeft - was), Is.LessThan(.2), id + ": it jumps"); was = mo.DropLowLeft;
                    }
                    Assert.That(dead, Is.GreaterThan(100), id + " fell"); if (mo.DroppedLeft) { lost++; Assert.That(mo.DropLowLeft, Is.LessThan(.25), id + ": it lies"); } else kept++;
                }
            Assert.That(lost, Is.GreaterThan(20)); Assert.That(kept, Is.GreaterThan(3));
            var calm = new FighterMotion(models["spear"], "spear", 1); Assert.That(calm.DroppedLeft, Is.False);
        }

        [Test]
        public void TheBlowpipeGoesToTheMouthAndNotThroughTheFoe()
        {
            var m = models["darter"]; Assert.That(m.Find("reed"), Is.GreaterThan(0)); var calm = new FighterMotion(m, "darter", 3) { Race = "lizard" }; for (int i = 0; i < 40; i++) calm.Step(null, 1 / 60.0); Assert.That(calm.PipeUp, Is.EqualTo(0), "at rest it is in his hand");
            foreach (double far in new[] { 1.3, 7.0 })
            {
                var b = new Battle(data, 5); Fighter me = b.Add(new Placement("darter", 0, 0, 0)), he = b.Add(new Placement("knight", 1, 0, far)); me.Hp = me.MaxHp = he.Hp = he.MaxHp = 9999; var mo = new FighterMotion(m, "darter", 3) { Race = me.Def.Race }; double most = 0; int up = 0;
                for (int i = 0; i < 260; i++)
                {
                    b.Tick(); mo.Step(me, Battle.Step); most = Math.Max(most, mo.PipeUp); if (i < 60 || double.IsNaN(mo.PipeAhead)) continue; up++;
                    double dx = he.X - me.X, dz = he.Z - me.Z; if (Math.Cos(me.Face - Math.Atan2(dx, dz)) < .9) continue; /* he is only turning to him */ Assert.That(mo.PipeAhead * m.Scale, Is.LessThan(Math.Sqrt(dx * dx + dz * dz) + .12), "out of his back at " + i);
                }
                Assert.That(most, Is.GreaterThan(.95)); Assert.That(up, Is.GreaterThan(60), "he blows from " + far);
            }
        }

        [Test]
        public void TheHarpistPlaysWithBothHandsAndHerHarpFallsWithHer()
        {
            var m = models["harpist"]; Assert.That(m.Find("harp"), Is.GreaterThan(0)); int lost = 0; double widest = 0;
            for (int seed = 0; seed < 8; seed++)
            {
                var b = new Battle(data, 5); Fighter me = b.Add(new Placement("harpist", 0, 0, 0)), he = b.Add(new Placement("brute", 1, 0, 5)); b.Add(new Placement("archer", 0, 12, -14)); me.Hp = me.MaxHp = 9999; he.Hp = he.MaxHp = 9999; var mo = new FighterMotion(m, "harpist", seed) { Race = me.Def.Race }; int plays = 0;
                for (int i = 0; i < 120; i++) { b.Tick(); mo.Step(me, Battle.Step); if (double.IsNaN(mo.HandOnStrings)) continue; plays++; widest = Math.Max(widest, mo.HandOnStrings); }
                Assert.That(plays, Is.GreaterThan(40), "she plays"); me.Hp = me.MaxHp = 1; int dead = 0;
                for (int i = 0; i < 1800 && dead < 120; i++) { b.Tick(); mo.Step(me, Battle.Step); if (!me.Dead) continue; dead++; if (mo.DroppedLeft) Assert.That(mo.DropLowLeft, Is.GreaterThan(0), "in the ground"); }
                if (mo.DroppedLeft) { lost++; Assert.That(mo.DropLowLeft, Is.LessThan(.2), "it lies"); }
            }
            Assert.That(widest, Is.LessThan(.25), "her hands are at the strings"); Assert.That(lost, Is.GreaterThan(3));
        }

        [Test]
        public void TheGardenerWatersHerBedAndTheSirenBlowsHerConch()
        {
            double Most(string id, string foe, int foes, Func<FighterMotion, double> what, Action<FighterMotion> each)
            {
                var b = new Battle(data, 5); Fighter me = b.Add(new Placement(id, 0, 0, -3)); for (int i = 0; i < 2; i++) { var hurt = b.Add(new Placement("knight", 0, i - .5, 0)); hurt.Hp = hurt.MaxHp * .4; } for (int i = 0; i < foes; i++) b.Add(new Placement(foe, 1, i - foes * .5, 3));
                var mo = new FighterMotion(models[id], id, 3) { Race = me.Def.Race }; double most = 0; for (int i = 0; i < 420 && !me.Dead; i++) { b.Tick(); mo.Step(me, Battle.Step); most = Math.Max(most, what(mo)); each?.Invoke(mo); } return most;
            }
            var m = models["gardener"]; int can = m.Find("can"), r0 = m.Find("rain0"), r1 = m.Find("rain1"), falls = 0; Assert.That(can > 0 && r0 > 0 && r1 > 0);
            double pours = Most("gardener", "brawler", 2, mo => mo.Pouring, mo => { bool falling = !mo.Bones[r0].Off; if (falling) { falls++; Assert.That(mo.Pouring, Is.GreaterThan(.3), "drops only as she pours"); } });
            Assert.That(pours, Is.GreaterThan(.9), "she waters her bed"); Assert.That(falls, Is.GreaterThan(20));
            Assert.That(models["siren"].Find("conch"), Is.GreaterThan(0)); Assert.That(Most("siren", "brawler", 5, mo => mo.Blown, null), Is.GreaterThan(.9), "she blows her conch"); Assert.That(models["huckster"].Find("purse"), Is.GreaterThan(0));
        }

        [Test]
        public void TheLendersScalesHangLevelAndSinkWhenHeIsHurt()
        {
            var m = models["lender"]; int scales = m.Find("scales"), beam = m.Find("beam"), pan = m.Find("panR"); Assert.That(scales > 0 && beam > 0 && pan > 0); var b = new Battle(data, 5); Fighter me = b.Add(new Placement("lender", 0, 0, -12)), he = b.Add(new Placement("brawler", 1, 0, 14)); me.MaxHp = me.Hp = 9999;
            var mo = new FighterMotion(m, "lender", 3) { Race = me.Def.Race }; double whole = 0, lowest = 1, worst = 1;
            for (int i = 0; i < 200; i++)
            {
                if (i == 100) { whole = mo.Bones[beam].RZ; me.Hp = me.MaxHp * .45; } b.Tick(); mo.Step(me, Battle.Step); if (i < 20) continue; var at = Places(m, mo); lowest = Math.Min(lowest, at[scales][5] / m.Scale); worst = Math.Min(worst, at[pan][5] / m.Scale);
            }
            Assert.That(lowest, Is.GreaterThan(.75), "they hang from his hand whichever way the arm swings"); Assert.That(worst, Is.GreaterThan(.75), "nothing falls out of the pan"); Assert.That(mo.Bones[beam].RZ, Is.LessThan(whole - .1), "the pan with the soul sinks");
        }

        [Test]
        public void AWizardLeansOnHisStaff()
        {
            foreach (string id in new[] { "healer", "tidepriest", "flamepriest", "necro", "shaman", "weaver", "icewitch", "sunpriest", "clock", "comet", "dawn", "stargazer", "tuner", "gatekeeper", "enchant", "lender" /* his cane */ })
            {
                var m = models[id]; int hand = m.Find("wristR"); var fine = m.Fine; var rest = Places(m, new FighterMotion(m, id, 3), true).Select(Inverse).ToArray(); bool Held(int b) { while (b > hand) b = m.Bones[b].Parent; return b == hand; }
                var staff = Enumerable.Range(0, fine.Count).Where(i => Held(fine.Bone0[i])).ToArray(); double size = m.Scale;
                double Low(FighterMotion mo) { var at = Places(m, mo).Select((q, i) => Mul(q, rest[i])).ToArray(); double low = 9; foreach (int i in staff) { var q = at[fine.Bone0[i]]; low = Math.Min(low, q[4] * fine.Pos[i * 3] + q[5] * fine.Pos[i * 3 + 1] + q[6] * fine.Pos[i * 3 + 2] + q[7]); } return low / size; }
                var calm = new FighterMotion(m, id, 3) { Race = data.Unit(id).Race }; for (int i = 0; i < 45; i++) { calm.Step(null, 1 / 30.0); if (i % 10 == 0 /* later he may do something with it */) Assert.That(Low(calm), Is.InRange(-.05, .05), id + ": his staff stands on the ground"); }
                var b = new Battle(data, 5); var me = b.Add(new Placement(id, 0, 0, -13)); b.Add(new Placement("brawler", 1, 0, 14)); var go = new FighterMotion(m, id, 3) { Race = me.Def.Race }; double lo = 9, hi = -9; int seen = 0;
                for (int i = 0; i < 100; i++) { b.Tick(); go.Step(me, Battle.Step); if (i < 30 || double.IsNaN(go.StaffFoot)) continue; double l = Low(go); lo = Math.Min(lo, l); hi = Math.Max(hi, l); seen++; }
                if (seen > 50 && id != "gatekeeper" /* she opens her gate at once */) { Assert.That(lo, Is.InRange(-.06, .05), id + ": set down at a walk"); if (me.Z > -11.5) Assert.That(hi, Is.InRange(.07, .3), id + ": lifted at a walk"); }
            }
        }

        [Test]
        public void FeetStandOnTheGround()
        {
            var bad = new List<string>();
            foreach (var k in data.Order)
            {
                var m = models[k]; if (m.Find("legL") < 0 || data.Unit(k).Has("fly") || new[] { "ghost", "genie", "siren", "boa" }.Contains(k)) continue;
                var rest = Places(m, new FighterMotion(m, k, 3), true).Select(Inverse).ToArray(); var fine = m.Fine; var feet = Enumerable.Range(0, fine.Count).Where(i => { string n = m.Bones[fine.Bone0[i]].Name; return n.StartsWith("leg") || n.StartsWith("knee") || n.StartsWith("foot") || new[] { "bear", "wolverine", "skunk", "were" }.Contains(k) && n.StartsWith("wrist") /* they run on all fours */; }).ToArray();
                double Low(FighterMotion mo) { var at = Places(m, mo).Select((q, i) => Mul(q, rest[i])).ToArray(); double low = 9; foreach (int i in feet) { double y = 0, w = fine.Share[i]; for (int e = 0; e < 2; e++) { var q = at[e == 0 ? fine.Bone0[i] : fine.Bone1[i]]; y += (e == 0 ? w : 1 - w) * (q[4] * fine.Pos[i * 3] + q[5] * fine.Pos[i * 3 + 1] + q[6] * fine.Pos[i * 3 + 2] + q[7]); } low = Math.Min(low, y); } return low; }
                var still = new FighterMotion(m, k, 3) { Race = data.Unit(k).Race }; double a = 0; for (int i = 0; i < 240; i++) { still.Step(null, 1 / 30.0); if (i % 8 == 0) { double l = Low(still); if (Math.Abs(l) > Math.Abs(a)) a = l; } }
                var posted = new FighterMotion(m, k, 3) { Race = data.Unit(k).Race, Ordered = true }; for (int i = 0; i < 90; i++) { posted.Step(null, 1 / 30.0); if (i % 8 == 0) { double l = Low(posted); if (l < -.03 || l > .06) { bad.Add($"{k}: {l:0.00} on guard"); break; } } } // «Стоять»
                foreach (bool hurt in new[] { false, true }) // fresh, and near his end
                {
                var b = new Battle(data, 5); b.Add(new Placement(k, 0, 0, 14)); b.Add(new Placement("brawler", 1, 0, -14)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double hi = -9, lo = 9;
                for (int i = 0; i < 140; i++) { b.Tick(); if (hurt) f.Hp = f.MaxHp * .14; mo.Step(f, Battle.Step); if (f.StoneT > 0 || f.Dead) break; if (i > 30 && i % 2 == 0 && f.Y < .01) { double l = Low(mo); hi = Math.Max(hi, l); lo = Math.Min(lo, l); } }
                if (a < -.03 || a > .12 /* he may hop on his toes while he waits */ || lo < -.03 || hi > (k == "were" && hurt ? .2 : .1) /* hurt, he turns into a wolf and goes in great leaps */) bad.Add($"{k}: {a:0.00} at rest, {lo:0.00} to {hi:0.00} at a walk{(hurt ? ", hurt" : "")}");
                }
            }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>Bear, wolverine, skunk and the turned werewolf run on all fours, the back level, paws and hind feet on the ground in turn, and rear up before the foe; the hunter who has not turned runs like a man.</summary>
        [TestCase("bear")]
        [TestCase("wolverine")]
        [TestCase("skunk")]
        [TestCase("were")]
        public void BeastFolkRunOnAllFours(string who)
        {
            var m = models[who]; var b = new Battle(data, 5); b.Add(new Placement(who, 0, 0, 14)); b.Add(new Placement(who == "were" ? "archer" : "brawler", 1, 0, -14)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == who); var mo = new FighterMotion(m, who, 3); bool man = who != "were";
            int body = m.Find("body"), paw = m.Find("wristL"), foot = m.Find("kneeL"), head = m.Find("headB"); int fore = 0, hind = 0, down = 0; double most = 0, up = 9; bool struck = false;
            for (int i = 0; i < 900 && !f.Dead && !struck; i++)
            {
                b.Tick(); mo.Step(f, Battle.Step); if (!f.Shifted && who == "were") { man = mo.Fours < .01; if (!man) break; continue; } if (mo.Fours > .95) { down++; most = Math.Max(most, mo.Bones[body].RX); var at = Places(m, mo); if (at[paw][7] < .15) fore++; if (at[foot][7] < .37) hind++; Assert.That(at[head][7], Is.InRange(.3, 1.3)); }
                if (f.Attacking > 0) { struck = true; up = mo.Fours; }
            }
            Assert.That(man); Assert.That(down, Is.GreaterThan(who == "were" ? 15 : 60)); Assert.That(most, Is.InRange(1.3, 1.8)); Assert.That(fore, Is.GreaterThan(down / 5)); Assert.That(hind, Is.GreaterThan(down / 5)); Assert.That(struck); Assert.That(up, Is.LessThan(.35));
        }

        /// <summary>Struck down, the cicada leaps out of her skin: the empty one stays where she stood, her wings fill out in under a second, and in time the skin is gone.</summary>
        [Test]
        public void TheCicadaLeavesHerSkinBehind()
        {
            var m = models["cicada"]; int shell = m.Find("seg0"), hood = m.Find("hood"), wing = m.Find("wingL"); Assert.That(shell >= 0 && hood >= 0 && wing >= 0); var b = new Battle(data, 5); b.Add(new Placement("cicada", 0, 0, 5)); b.Add(new Placement("shield", 1, 0, -14)); b.Tick();
            var f = b.Fighters.First(u => u.Def.Id == "cicada"); var move = new FighterMotion(m, "cicada", 3); var fx = new Effects(); b.Flares = new List<Battle.Flare>(); void Step() { b.Tick(); f.Hp = Math.Max(f.Hp, 20); move.Step(f, Battle.Step); fx.Step(b, Battle.Step); }
            for (int i = 0; i < 10; i++) Step(); Assert.That(!move.Bones[shell].Off && !move.Bones[hood].Off && move.Bones[wing].Off, "in her skin"); Assert.That(fx.Marks, Is.EqualTo(0)); double x = f.X, z = f.Z;
            f.Hurt(f.Hp + 1, 0, 1, 0, 0, false, null); Step(); Assert.That(f.Molted && !f.Dead); Assert.That(move.Bones[shell].Off && move.Bones[hood].Off && !move.Bones[wing].Off, "out of it"); Assert.That(fx.Marks, Is.EqualTo(1)); float small = move.Bones[wing].SZ; Assert.That(small, Is.LessThan(.4));
            for (int i = 0; i < 70; i++) Step(); Assert.That(move.Bones[wing].SZ, Is.GreaterThan(.97)); Assert.That(fx.Marks, Is.EqualTo(1)); for (int i = 0; i < 15 * 60; i++) Step(); Assert.That(fx.Marks, Is.EqualTo(0));
        }

        /// <summary>The hand of a wing follows the arm: it hangs while the arm goes up and is bent up while it comes down, the same on both sides.</summary>
        [TestCase("dragon", "wing", "palm")]
        [TestCase("drakeling", "wing", "palm")]
        [TestCase("owl", "arm", "wrist")]
        [TestCase("harpy", "arm", "wrist")]
        public void WingsBendAsTheyBeat(string id, string root, string hand)
        {
            var m = models[id]; int arm = m.Find(root + "R"), palm = m.Find(hand + "R"), left = m.Find(hand + "L"); Assert.That(palm >= 0 && left >= 0); var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 14)); b.Add(new Placement("shield", 1, 0, -14)); b.Tick();
            var f = b.Fighters.First(u => u.Def.Id == id); var move = new FighterMotion(m, id, 3); float was = 0; double up = 0, down = 0; int ups = 0, downs = 0;
            for (int i = 0; i < 240; i++)
            {
                b.Tick(); f.Attacking = 0; move.Step(f, Battle.Step); float a = move.Bones[arm].RZ, p = move.Bones[palm].RZ; Assert.That(move.Bones[left].RZ, Is.EqualTo(-p).Within(1e-4)); if (i > 90) { if (a - was > .01) { up += p; ups++; } else if (a - was < -.01) { down += p; downs++; } } was = a;
            }
            Assert.That(ups > 20 && downs > 20); Assert.That(down / downs - up / ups, Is.GreaterThan(.3));
        }

        /// <summary>The copycat turns his mirror to himself while he waits, holds it up to the foe in battle and strikes with it.</summary>
        [Test]
        public void TheCopycatHoldsUpHisMirror()
        {
            var m = models["mimic"]; int glass = m.Find("glass"); Assert.That(glass, Is.GreaterThan(0)); var calm = new FighterMotion(m, "mimic", 3); float turned = 0, away = -9;
            for (int i = 0; i < 600; i++) { calm.Step(null, 1 / 60.0); float r = calm.Bones[glass].RY; turned = Math.Min(turned, r); away = Math.Max(away, r); }
            Assert.That(turned, Is.LessThan(-1)); Assert.That(away, Is.GreaterThan(-.1f)); // to himself and back

            var b = new Battle(data, 5); b.Add(new Placement("mimic", 0, 0, 2)); b.Add(new Placement("treant", 1, 0, -2)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == "mimic"); var move = new FighterMotion(m, "mimic", 3); float struck = 0;
            for (int i = 0; i < 240 && !f.Dead; i++) { b.Tick(); move.Step(f, Battle.Step); struck = Math.Max(struck, move.Bones[glass].RX); }
            Assert.That(struck, Is.GreaterThan(.6f));
        }

        /// <summary>The ghost's iron ball hangs straight down while he waits, though his arm points ahead, and swings in battle.</summary>
        [Test]
        public void TheGhostsChainHangsByItself()
        {
            var m = models["ghost"]; int c = m.Find("chain0"), arm = m.Find("armR"), low = m.Find("elbowR"), body = m.Find("body"); Assert.That(c >= 0 && m.Find("chain1") >= 0); var calm = new FighterMotion(m, "ghost", 3);
            double World(FighterMotion q) => q.Bones[c].RX + q.Bones[low].RX + q.Bones[arm].RX + q.Bones[body].RX;
            for (int i = 0; i < 300; i++) { calm.Step(null, 1 / 60.0); if (i > 200) { Assert.That(World(calm), Is.EqualTo(0).Within(.25)); Assert.That(calm.Bones[arm].RX, Is.LessThan(-.6f)); } }
            var b = new Battle(data, 5); b.Add(new Placement("ghost", 0, 0, 6)); b.Add(new Placement("treant", 1, 0, -6)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == "ghost"); var move = new FighterMotion(m, "ghost", 3); double back = 0, ahead = 0;
            for (int i = 0; i < 480 && !f.Dead; i++) { b.Tick(); move.Step(f, Battle.Step); if (f.Dead) break; double w = World(move); back = Math.Max(back, w); ahead = Math.Min(ahead, w); }
            Assert.That(back, Is.InRange(.2, 1.05)); Assert.That(ahead, Is.InRange(-1.55, -.2));
        }

        /// <summary>Until there is somebody to strike, clubs, axes and hammers lie on the shoulder behind the head, blades hang low, and swordsmen wait with both hands on the hilt; the point is never in the ground. With the first blow the weapon is in the hand.</summary>
        [Test]
        public void WeaponsRestUntilThereIsAFoe()
        {
            foreach (var id in new[] { "brute", "headsman", "lumber", "troll", "alpha", "smith", "miner", "blackknight", "titan", "colossus", "ginger" })
            {
                var m = models[id]; var calm = new FighterMotion(m, id, 3); for (int i = 0; i < 60; i++) calm.Step(null, 1 / 60.0); Assert.That(calm.Shouldering, Is.EqualTo(1), id);
                var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 12)); b.Add(new Placement("treant", 1, 0, -12)); var f = b.Fighters.First(u => u.Def.Id == id); var go = new FighterMotion(m, id, 3); int far = 0; bool struck = false;
                for (int i = 0; i < 1500 && !struck && !f.Dead; i++) { b.Tick(); go.Step(f, Battle.Step); if (go.Shouldering > .99) far++; if (f.Attacking > 0 && f.Attacking <= .35) { struck = true; for (int j = 0; j < 4; j++) { b.Tick(); go.Step(f, Battle.Step); } Assert.That(go.Shouldering, Is.LessThan(.1), id + " strikes from the hand"); } }
                Assert.That(struck, id); if (id != "miner") Assert.That(far, Is.GreaterThan(60), id + " marches with it on the shoulder");
            }
            foreach (var id in new[] { "knight", "windup", "brawler", "scale", "prism", "amanita", "nettle", "bolete", "goblin", "duelist", "skeleton", "dancer", "shield", "warden", "sharper", "tinder" })
            {
                var m = models[id]; var calm = new FighterMotion(m, id, 3); for (int i = 0; i < 60; i++) { calm.Step(null, 1 / 60.0); if (i > 10) Assert.That(calm.PointHigh, Is.InRange(-.01, .45), id + " at ease"); }
                var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 12)); b.Add(new Placement("treant", 1, 0, -12)); var f = b.Fighters.First(u => u.Def.Id == id); var go = new FighterMotion(m, id, 3); int low = 0; bool struck = false;
                for (int i = 0; i < 1500 && !struck && !f.Dead; i++) { b.Tick(); go.Step(f, Battle.Step); if (!double.IsNaN(go.PointHigh)) { low++; Assert.That(go.PointHigh, Is.InRange(-.03, .9), id + " on the march"); } if (f.Attacking > 0 && f.Attacking <= .35) { struck = true; Assert.That(double.IsNaN(go.PointHigh), id + " strikes"); } }
                Assert.That(struck, id); Assert.That(low, Is.GreaterThan(40), id + " marches with a low blade");
            }
        }

        /// <summary>Those with free hands do not stand with their arms hanging: they fold them, set them on the hips, hold their claws ready or lay hand on hand; an archer has his bow before him. On guard all of them are ready again.</summary>
        [Test]
        public void EachWaitsInHisOwnWay()
        {
            foreach (var (id, way) in new[] { ("bouncer", "folded"), ("iron", "folded"), ("heaver", "hips"), ("spike", "hips"), ("sunflower", "hips"), ("spitter", "claws"), ("firetail", "claws"), ("varan", "claws"), ("devourer", "claws"), ("teller", "clasped"), ("toffee", "clasped"), ("archer", "bow"), ("ranger", "bow") })
            {
                var m = models[id]; var q = new FighterMotion(m, id, 3); for (int i = 0; i < 60; i++) q.Step(null, 1 / 60.0);
                (double x, double y, double z) Fist(string side) { var w = Places(m, q)[m.Find("elbow" + side)]; return (w[3] - .28 * w[1], w[7] - .28 * w[5], w[11] - .28 * w[9]); }
                var l = Fist("L"); var r = Fist("R"); string at = $"{id}: {l.x:0.00} {l.y:0.00} {l.z:0.00}, {r.x:0.00} {r.y:0.00} {r.z:0.00}";
                if (way == "folded") { Assert.That(l.x, Is.GreaterThan(r.x + .1), at); Assert.That(Math.Min(l.z, r.z), Is.GreaterThan(.2), at); }
                else if (way == "hips") { Assert.That(r.x, Is.InRange(.2, .6), at); Assert.That(l.x, Is.InRange(-.6, -.2), at); Assert.That(Math.Abs(Places(m, q)[m.Find("elbowR")][3]), Is.GreaterThan(r.x), at + ": the elbow stands out"); }
                else if (way == "claws") Assert.That(Math.Min(l.z, r.z), Is.GreaterThan(.3), at);
                else if (way == "clasped") { Assert.That(Math.Abs(l.x - r.x), Is.LessThan(.2), at); Assert.That(l.z, Is.GreaterThan(.2), at); }
                else Assert.That(l.z, Is.GreaterThan(.15), at);
                q.Ordered = true; for (int i = 0; i < 90; i++) q.Step(null, 1 / 60.0); var l2 = Fist("L"); Assert.That(Math.Abs(l2.x - l.x) + Math.Abs(l2.y - l.y) + Math.Abs(l2.z - l.z), Is.GreaterThan(.03), id + " on guard");
            }
        }

        /// <summary>The dragons, the owl and the harpy stand on the ground with folded wings until the battle begins, and then leave it.</summary>
        [Test]
        public void FlyersStandUntilTheBattle()
        {
            foreach (var (id, bones, sole) in new[] { ("dragon", new[] { "leg0", "leg1", "leg2", "leg3" }, .39), ("drakeling", new[] { "leg0", "leg1", "leg2", "leg3" }, .4), ("owl", new[] { "kneeL", "kneeR" }, .36), ("harpy", new[] { "kneeL", "kneeR" }, .35) })
            {
                var m = models[id]; var q = new FighterMotion(m, id, 3); double Foot(string bone) { var w = Places(m, q)[m.Find(bone)]; return w[7] - sole * w[5]; }
                for (int i = 0; i < 60; i++) q.Step(null, 1 / 60.0);
                for (int i = 0; i < 300; i++) { q.Step(null, 1 / 60.0); if (i % 10 == 0) Assert.That(bones.Average(Foot), Is.InRange(-.08, id == "drakeling" ? .2 : .08), $"{id} at {i}"); } // the child hops about
                int wing = m.Find(m.Find("wingR") >= 0 ? "palmR" : "wristR"); double folded = Math.Abs(Places(m, q)[wing][3]);
                var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 14)); b.Add(new Placement("shield", 1, 0, -14)); var f = b.Fighters.First(u => u.Def.Id == id); double high = 0, wide = 0;
                for (int i = 0; i < 120; i++) { b.Tick(); q.Step(f, Battle.Step); high = Math.Max(high, bones.Average(Foot)); wide = Math.Max(wide, Math.Abs(Places(m, q)[wing][3])); }
                Assert.That(high, Is.GreaterThan(.1), id); Assert.That(wide, Is.GreaterThan(folded + .1), id);
            }
        }

        /// <summary>The chameleon's two eyes wander each by itself, and look ahead together before a blow.</summary>
        [Test]
        public void TheChameleonLooksTwoWaysAtOnce()
        {
            var m = models["chameleon"]; int l = m.Find("turretL"), r = m.Find("turretR"); Assert.That(l >= 0 && r >= 0); var q = new FighterMotion(m, "chameleon", 3); double apart = 0, most = 0, was = double.NaN;
            for (int i = 0; i < 900; i++) { q.Step(null, 1 / 60.0); double a = q.Bones[l].RY, b = q.Bones[r].RY; apart = Math.Max(apart, Math.Abs(a - b)); if (!double.IsNaN(was)) most = Math.Max(most, Math.Abs(a - was)); was = a; }
            Assert.That(apart, Is.GreaterThan(.6)); Assert.That(most, Is.InRange(.02, .3), "a quick turn, not a jump");
            var b1 = new Battle(data, 5); var f = b1.Add(new Placement("chameleon", 0, 0, 1)); b1.Add(new Placement("treant", 1, 0, -1)); double ahead = 9; for (int i = 0; i < 240 && !f.Dead; i++) { b1.Tick(); q.Step(f, Battle.Step); ahead = Math.Min(ahead, Math.Abs(q.Bones[l].RY - .55) + Math.Abs(q.Bones[r].RY + .55)); }
            Assert.That(ahead, Is.LessThan(.15));
        }

        /// <summary>The turtle lies down under his shell with everything drawn in, looks out before the time is up, and stands again.</summary>
        [Test]
        public void TheTurtleGoesIntoHisShell()
        {
            var m = models["turtle"]; int body = m.Find("body"), head = m.Find("headB"), leg = m.Find("legL"); Assert.That(m.Find("jaw"), Is.GreaterThan(0)); var q = new FighterMotion(m, "turtle", 3); var b = new Battle(data, 5); var f = b.Add(new Placement("turtle", 0, 0, 5)); b.Add(new Placement("treant", 1, 0, -5));
            for (int i = 0; i < 30; i++) { b.Tick(); q.Step(f, Battle.Step); } double was = q.Bones[body].RX, most = 0, inside = 0, outside = 0; f.InShT = 3;
            for (int i = 0; i < 60 * 4; i++)
            {
                b.Tick(); q.Step(f, Battle.Step); double lean = q.Bones[body].RX; most = Math.Max(most, Math.Abs(lean - was)); was = lean; double y = q.Bones[head].Y;
                if (i == 60) { Assert.That(lean, Is.InRange(1.4, 1.7)); Assert.That(q.Bones[leg].Off, Is.True); inside = y; }
                if (i == 150) { Assert.That(lean, Is.InRange(1.25, 1.45), "the front of the shell is lifted a little"); outside = y; }
            }
            Assert.That(outside, Is.GreaterThan(inside + .3)); Assert.That(most, Is.InRange(.02, .6)); Assert.That(was, Is.LessThan(.5)); Assert.That(q.Bones[leg].Off, Is.False);
        }

        /// <summary>The wolf folk have a long muzzle with a jaw; the leader howls at the sky with it open and his ears laid back.</summary>
        [Test]
        public void TheLeaderHowlsAtTheSky()
        {
            foreach (var id in new[] { "were", "werewolf", "alpha" }) Assert.That(models[id].Find("jaw") > 0 && models[id].Find("earL") > 0, id);
            var m = models["alpha"]; int jaw = m.Find("jaw"), ear = m.Find("earL"), head = m.Find("headB"); var q = new FighterMotion(m, "alpha", 3); var b = new Battle(data, 5); var f = b.Add(new Placement("alpha", 0, 0, 5)); b.Add(new Placement("treant", 1, 0, -5));
            for (int i = 0; i < 20; i++) { b.Tick(); q.Step(f, Battle.Step); } double open = q.Bones[jaw].RX, up = q.Bones[head].RX, back = q.Bones[ear].RX; f.HowlA = .8;
            for (int i = 0; i < 27; i++) { b.Tick(); q.Step(f, Battle.Step); }
            Assert.That(q.Bones[jaw].RX, Is.GreaterThan(open + .35)); Assert.That(q.Bones[head].RX, Is.LessThan(up - .5)); Assert.That(q.Bones[ear].RX, Is.LessThan(back - .5));
        }

        /// <summary>The coloured rings wander over the whites before a battle and turn to the foe in it, whichever side he is on.</summary>
        [Test]
        public void TheirEyesFollowTheFoe()
        {
            int with = models.Count(q => q.Value.Find("gazeL") >= 0 && q.Value.Find("gazeR") >= 0); Assert.That(with, Is.GreaterThan(40)); var m = models["brawler"]; int l = m.Find("gazeL"), r = m.Find("gazeR"); float rest = m.Bones[l].Pos[0], rest2 = m.Bones[r].Pos[0];
            var q0 = new FighterMotion(m, "brawler", 3); double lo = 9, hi = -9, apart = 0; for (int i = 0; i < 900; i++) { q0.Step(null, 1 / 60.0); double a = q0.Bones[l].X - rest, b = q0.Bones[r].X - rest2; lo = Math.Min(lo, a); hi = Math.Max(hi, a); apart = Math.Max(apart, Math.Abs(a - b)); }
            Assert.That(hi - lo, Is.InRange(.006, .04)); Assert.That(apart, Is.LessThan(.006), "both look the same way");
            foreach (int way in new[] { -1, 1 })
            {
                var b = new Battle(data, 5); var f = b.Add(new Placement("brawler", 0, 0, 5)); b.Add(new Placement("treant", 1, 0, -5)); var q = new FighterMotion(m, "brawler", 3); for (int i = 0; i < 40; i++) { b.Tick(); q.Step(f, Battle.Step); }
                double face = f.Face; for (int i = 0; i < 20; i++) { f.Face = face + way * .8; q.Step(f, Battle.Step); } Assert.That((q.Bones[l].X - rest) * way, Is.LessThan(-.002), "he turned away, his eyes stay on the foe");
            }
        }

        /// <summary>The limbs of a bow bend as the string is drawn and stand straight again after the shot.</summary>
        [Test]
        public void BowsBendWhenDrawn()
        {
            foreach (var id in new[] { "archer", "ranger", "hawkeye", "steppe" })
            {
                var m = models[id]; int up = m.Find("bowT"), low = m.Find("bowB"), cord = m.Find("string"); Assert.That(up >= 0 && low >= 0, id); double rest = m.Bones[cord].Pos[2];
                var b = new Battle(data, 5); var f = b.Add(new Placement(id, 0, 0, 5)); b.Add(new Placement("treant", 1, 0, -5)); var q = new FighterMotion(m, id, 3); double most = 0, least = 9; int shots = 0;
                for (int i = 0; i < 60 * 8 && !f.Dead; i++)
                {
                    b.Tick(); q.Step(f, Battle.Step); double bend = -q.Bones[up].RX, drawn = rest - q.Bones[cord].Z; Assert.That(q.Bones[low].RX, Is.EqualTo(bend).Within(.001), id); most = Math.Max(most, bend); if (i > 60) least = Math.Min(least, Math.Abs(bend)); if (drawn > .3) { shots++; Assert.That(bend, Is.GreaterThan(.15), id); }
                }
                Assert.That(shots, Is.GreaterThan(5), id); Assert.That(most, Is.InRange(.18, .3), id); Assert.That(least, Is.LessThan(.02), id);
            }
        }

        /// <summary>A hand with nothing in it hangs loose at ease, is a fist in a blow, and opens in fear and joy; a hand on a shaft stays closed.</summary>
        [Test]
        public void EmptyHandsOpenAndClose()
        {
            Assert.That(models.Count(q => q.Value.Find("fingL") >= 0 || q.Value.Find("fingR") >= 0), Is.GreaterThan(90));
            foreach (var kv in models) foreach (var side in new[] { "L", "R" }) Assert.That(kv.Value.Find("fing" + side) >= 0, Is.EqualTo(kv.Value.Find("tip" + side) >= 0), kv.Key);
            double Open(string id, Action<Fighter> how, bool won, bool calm = false)
            {
                var m = models[id]; int l = m.Find("fingL"); var b = new Battle(data, 5); var f = b.Add(new Placement(id, 0, 0, calm ? 5 : .8)); b.Add(new Placement("treant", 1, 0, calm ? -5 : -.8)); var q = new FighterMotion(m, id, 3); b.Tick();
                for (int i = 0; i < 90; i++) { how(f); q.Step(calm ? null : f, calm ? 1 / 60.0 : Battle.Step, won); } return -q.Bones[l].RZ;
            }
            foreach (var id in new[] { "axer", "duelist", "sunpriest" })
            {
                double calm = Open(id, f => { }, false, true), fear = Open(id, f => f.FearT = 2, false), joy = Open(id, f => { }, true), blow = Open(id, f => f.Attacking = f.Attacking > 0 ? 0 : .3, false);
                Assert.That(calm, Is.InRange(.2, .6), id + " at ease"); Assert.That(fear, Is.GreaterThan(.75), id + " in fear"); Assert.That(joy, Is.GreaterThan(.75), id + " in joy"); Assert.That(blow, Is.LessThan(.1), id + " in a blow");
            }
            var s = models["spear"]; var pike = new FighterMotion(s, "spear", 3); { var b = new Battle(data, 5); var f = b.Add(new Placement("spear", 0, 0, 3)); b.Add(new Placement("treant", 1, 0, -3)); for (int i = 0; i < 60; i++) { b.Tick(); pike.Step(f, Battle.Step); } } Assert.That(-pike.Bones[s.Find("fingL")].RZ, Is.LessThan(.1), "both hands on the spear");
        }

        /// <summary>The feet lie flat while he stands, however his knees are bent, and turn in the ankles as he runs.</summary>
        [Test]
        public void FeetLieFlatAndRollOff()
        {
            Assert.That(models.Count(q => q.Value.Find("footL") >= 0 && q.Value.Find("footR") >= 0), Is.GreaterThan(100));
            foreach (var id in new[] { "brawler", "goblin", "troll", "smith" })
            {
                var m = models[id]; int body = m.Find("body"); double Pitch(FighterMotion q, string side) => q.Bones[body].RX + q.Bones[m.Find("leg" + side)].RX + q.Bones[m.Find("knee" + side)].RX + q.Bones[m.Find("foot" + side)].RX;
                var calm = new FighterMotion(m, id, 3) { Ordered = true }; for (int i = 0; i < 90; i++) { calm.Step(null, 1 / 60.0); if (i > 40) { double l = Pitch(calm, "L"), r = Pitch(calm, "R"); Assert.That(Math.Min(Math.Abs(l), Math.Abs(r)), Is.LessThan(.05), id + " on guard"); Assert.That(Math.Max(l, r), Is.LessThan(.5), id + ": the heel behind may be up a little"); } }
                var b = new Battle(data, 5); var f = b.Add(new Placement(id, 0, 0, 14)); b.Add(new Placement("treant", 1, 0, -14)); var run = new FighterMotion(m, id, 3); double lo = 9, hi = -9; for (int i = 0; i < 120; i++) { b.Tick(); run.Step(f, Battle.Step); if (i < 40) continue; double a = run.Bones[m.Find("footL")].RX; lo = Math.Min(lo, a); hi = Math.Max(hi, a); } Assert.That(hi - lo, Is.GreaterThan(.25), id + " on the run");
            }
        }

        /// <summary>The eyebrows knit before a blow, go up slanting in fear and up in joy; the two are always a mirror of each other in a battle.</summary>
        [Test]
        public void TheirBrowsTellTheirMood()
        {
            Assert.That(models.Count(q => q.Value.Find("browL") >= 0 && q.Value.Find("browR") >= 0), Is.GreaterThan(60)); var m = models["brawler"]; int l = m.Find("browL"), r = m.Find("browR"); float y = m.Bones[l].Pos[1];
            (double turn, double up) Mood(Action<Fighter> how, bool won)
            {
                var b = new Battle(data, 5); var f = b.Add(new Placement("brawler", 0, 0, 5)); b.Add(new Placement("treant", 1, 0, -5)); var q = new FighterMotion(m, "brawler", 3); b.Tick();
                for (int i = 0; i < 60; i++) { how(f); q.Step(f, Battle.Step, won); }
                Assert.That(q.Bones[l].RZ, Is.EqualTo(-q.Bones[r].RZ).Within(.001)); Assert.That(q.Bones[l].Y, Is.EqualTo(q.Bones[r].Y).Within(.001)); return (q.Bones[r].RZ, q.Bones[l].Y - y);
            }
            var calm = Mood(f => { }, false); var fear = Mood(f => f.FearT = 2, false); var joy = Mood(f => { }, true); var blow = Mood(f => f.Attacking = f.Attacking > 0 ? 0 : .3, false);
            Assert.That(fear.turn, Is.LessThan(-.2), "slanting in fear"); Assert.That(fear.up, Is.GreaterThan(.02)); Assert.That(joy.up, Is.GreaterThan(.015)); Assert.That(blow.turn, Is.GreaterThan(calm.turn + .05), "knit before a blow"); Assert.That(blow.up, Is.LessThan(calm.up));
        }

        /// <summary>The plague doctor's censer and the winchman's hook hang from the hand on a chain: straight down while he waits, thrown about in battle, never through his body, and on the ground when he lies; the hook is out while it pulls a friend.</summary>
        [Test]
        public void CenserAndHookSwingOnTheirChains()
        {
            foreach (var id in new[] { "plague", "winch" })
            {
                var m = models[id]; int a = m.Find("link0"), c = m.Find("link1"); Assert.That(a >= 0 && c >= 0, id); double whole = id == "winch" ? .49 : .44; var calm = new FighterMotion(m, id, 3);
                for (int i = 0; i < 240; i++) { calm.Step(null, 1 / 60.0); if (i < 90) Assert.That(calm.BobY, Is.LessThan(-.9 * whole), id + " at ease"); }
                double M(double[] x, int row) => x[row * 4 + 1]; var w = Places(m, calm); Assert.That(M(w[a], 1), Is.EqualTo(1).Within(.15), id + ": the bone stands upright");
                var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 6)); b.Add(new Placement("treant", 1, 0, -6)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == id); var move = new FighterMotion(m, id, 3); double wide = 0, high = -9; int lain = 0;
                for (int i = 0; i < 3600 && lain < 90; i++)
                {
                    b.Tick(); move.Step(f, Battle.Step); double l = Math.Sqrt(move.BobX * move.BobX + move.BobY * move.BobY + move.BobZ * move.BobZ); Assert.That(l, Is.LessThan(whole + .01), id + ": the chain does not stretch");
                    if (f.Dead) { if (++lain > 80) Assert.That(move.BobHigh, Is.InRange(-.05, .3), id + " on the ground"); continue; }
                    wide = Math.Max(wide, Math.Sqrt(move.BobX * move.BobX + move.BobZ * move.BobZ)); high = Math.Max(high, move.BobY);
                }
                Assert.That(f.Dead, id); Assert.That(wide, Is.GreaterThan(.5 * whole), id + " swings"); Assert.That(high, Is.GreaterThan(-.6 * whole), id + " swings up");
            }
            var g = new Battle(data, 5); for (int i = 0; i < 2; i++) g.Add(new Placement("winch", 0, i * 2 - 1, 10)); for (int i = 0; i < 3; i++) g.Add(new Placement("knight", 0, i * 1.5 - 1.5, 1)); for (int i = 0; i < 6; i++) g.Add(new Placement("brute", 1, i * 1.5 - 3.7, -1));
            g.Tick(); var men = g.Fighters.Where(u => u.Def.Id == "winch").ToList(); var moves = men.Select(u => new FighterMotion(models["winch"], "winch", 3)).ToList(); int hook = models["winch"].Find("link0"), pulls = 0;
            for (int i = 0; i < 900 && !g.Over; i++) { g.Tick(); for (int j = 0; j < 2; j++) { moves[j].Step(men[j], Battle.Step); if (men[j].Attacking > .6 && !men[j].Dead) { pulls++; Assert.That(moves[j].Bones[hook].Off, "the hook is with his friend"); } } }
            Assert.That(pulls, Is.GreaterThan(5));
        }

        /// <summary>A flag is cloth: a wave runs along it, the tails go farther than the pole's end, the wind turns it, and ice holds it still.</summary>
        [Test]
        public void FlagsWaveAndFollowTheWind()
        {
            foreach (var id in new[] { "banner", "catapult", "ballista", "rider" })
            {
                var m = models[id]; int a = m.Find("fl0"), c = m.Find("fl2"); Assert.That(a >= 0 && m.Find("fl1") >= 0 && c >= 0, id); var calm = new FighterMotion(m, id, 3); double near = 0, tip = 0;
                double Swing(FighterMotion q, int i) => id == "rider" ? q.Bones[i].RZ : q.Bones[i].RY;
                for (int i = 0; i < 300; i++) { calm.Step(null, 1 / 60.0); near = Math.Max(near, Math.Abs(Swing(calm, a))); tip = Math.Max(tip, Math.Abs(Swing(calm, c))); }
                Assert.That(tip, Is.InRange(.15, .9), id); Assert.That(near, Is.LessThan(tip), id);
            }
            try
            {
                var turned = new double[2]; for (int s = 0; s < 2; s++)
                {
                    FighterMotion.Gale = s == 0 ? -1 : 1; var b = new Battle(data, 5); b.Add(new Placement("banner", 0, 0, 9)); b.Add(new Placement("brawler", 1, 0, -9)); var f = b.Fighters.First(u => u.Def.Id == "banner"); f.Face = 0; var q = new FighterMotion(models["banner"], "banner", 3); int i = models["banner"].Find("fl0");
                    for (int n = 0; n < 120; n++) q.Step(f, 1 / 60.0); turned[s] = q.Bones[i].RY; f.IceT = 5; q.Step(f, 1 / 60.0); float still = q.Bones[i].RY; for (int n = 0; n < 20; n++) q.Step(f, 1 / 60.0); Assert.That(q.Bones[i].RY, Is.EqualTo(still).Within(.02));
                }
                Assert.That(turned[0] * turned[1], Is.LessThan(-.2));
            }
            finally { FighterMotion.Gale = 0; }
        }

        /// <summary>In a line of archers some shoot from one knee and some standing; to walk everyone gets up.</summary>
        [Test]
        public void SomeArchersKneelToShoot()
        {
            var m = models["archer"]; int knee = m.Find("kneeR"), leg = m.Find("legL"), root = m.Find("body"); var b = new Battle(data, 5); b.Add(new Placement("archer", 0, 0, 7)); b.Add(new Placement("shield", 1, 0, -14)); b.Tick();
            var f = b.Fighters.First(u => u.Def.Id == "archer"); var line = Enumerable.Range(20, 24).Select(i => new FighterMotion(m, "archer", i)).ToList(); var down = new bool[line.Count]; int walking = 0;
            for (int i = 0; i < 260 && !f.Dead; i++)
            {
                b.Tick(); f.Hp = f.MaxHp; bool still = f.Target != null && i > 200; for (int n = 0; n < line.Count; n++) { line[n].Step(f, Battle.Step); bool low = line[n].Bones[knee].RX > 1.4f && line[n].Bones[leg].RX < -.7f; if (still && low) down[n] = true; if (i < 20 && low) walking++; }
            }
            int many = down.Count(q => q); Assert.That(walking, Is.EqualTo(0)); Assert.That(many, Is.InRange(5, 16), many + " of 24 kneel"); double Height(int n) => line[n].Bones[root].Y; double low0 = Enumerable.Range(0, 24).Where(n => down[n]).Average(Height), high = Enumerable.Range(0, 24).Where(n => !down[n]).Average(Height); Assert.That(high - low0, Is.GreaterThan(.12));
        }

        /// <summary>Put on the field he falls, touches the ground once and then stands as if he had always stood there; taken away he goes.</summary>
        [Test]
        public void WhoIsPutOnTheFieldDropsAndSteadies()
        {
            var bad = new List<string>();
            foreach (var k in data.Order)
            {
                var d = data.Unit(k); var still = new FighterMotion(models[k], k, 3) { Race = d.Race }; var put = new FighterMotion(models[k], k, 3) { Race = d.Race }; put.Land(d.Mass, d.Has("fly"), .1); int touched = 0; double high = 0;
                for (int i = 0; i < 90; i++) { still.Step(null, 1 / 60.0); put.Step(null, 1 / 60.0); if (put.Touched) touched++; if (i > 6) for (int n = 0; n < put.Bones.Length; n++) if (models[k].Bones[n].Name == "root") high = Math.Max(high, (put.Bones[n].Y - still.Bones[n].Y) * models[k].Scale); }
                double off = 0; for (int n = 0; n < put.Bones.Length; n++) { var a = put.Bones[n]; var b = still.Bones[n]; off = Math.Max(off, Math.Abs(a.Y - b.Y) + Math.Abs(a.RX - b.RX) + Math.Abs(a.RZ - b.RZ) + Math.Abs(a.SY - b.SY)); }
                if (touched != 1 || !put.Settled || off > .06 || high < .5) bad.Add($"{k}: touched {touched}, off by {off:0.000}, fell from {high:0.0}");
                put.Leave(); for (int i = 0; i < 20; i++) put.Step(null, 1 / 60.0); if (!put.Left) bad.Add(k + " stays");
            }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>When the battle begins he goes into it from the pose he waited in, without a jump.</summary>
        [Test]
        public void TheBattleBeginsWithoutAJump()
        {
            var bad = new List<string>();
            foreach (var k in data.Order)
            {
                var m = models[k]; var mo = new FighterMotion(m, k, 3) { Race = data.Unit(k).Race }; for (int i = 0; i < 200; i++) mo.Step(null, 1 / 60.0);
                var b = new Battle(data, 5); b.Add(new Placement(k, 0, 0, 14)); b.Add(new Placement("brawler", 1, 0, -14)); var f = b.Fighters.First(u => u.Def.Id == k); var was = mo.Bones.Select(p => new[] { p.X, p.Y, p.Z, p.RX, p.RZ }).ToArray(); double most = 0; string where = "";
                for (int i = 0; i < 3; i++)
                {
                    b.Tick(); mo.Step(f, 1 / 60.0);
                    for (int n = 0; n < was.Length; n++) { var p = mo.Bones[n]; var now = new[] { p.X, p.Y, p.Z, p.RX, p.RZ }; if (!p.Off && !m.Bones[n].Hidden) for (int c = 0; c < 5; c++) { double d = Math.Abs(now[c] - was[n][c]); if (d > most) { most = d; where = m.Bones[n].Name + " " + "xyzXZ"[c]; } } was[n] = now; }
                }
                if (most > .25) bad.Add($"{k}: {where} by {most:0.00}");
            }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>Who is near his end stoops and hangs his head; above half his health nobody does.</summary>
        [Test]
        public void TheWornStoop()
        {
            double Stoop(string k, double share)
            {
                var b = new Battle(data, 5); b.Add(new Placement(k, 0, 0, 14)); b.Add(new Placement("brawler", 1, 0, -14)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); f.Hold = true; var mo = new FighterMotion(models[k], k, 3) { Race = f.Def.Race }; double sum = 0;
                for (int i = 0; i < 120; i++) { f.Hp = f.MaxHp * share; mo.Step(f, 1 / 60.0); if (i >= 60) sum += mo.Bones[models[k].Find("body")].RX / 60; } return sum;
            }
            foreach (var k in new[] { "shield", "archer", "knight", "axer" }) { Assert.That(Stoop(k, .55), Is.EqualTo(Stoop(k, 1)).Within(1e-6), k); Assert.That(Stoop(k, .14), Is.GreaterThan(Stoop(k, 1) + .15), k); }
        }

        /// <summary>When the army changes, whoever still stands where he stood keeps his figure, and only the new ones have none.</summary>
        [Test]
        public void FiguresKeepTheirPlacesWhenTheArmyChanges()
        {
            var stood = new List<(string, int, double, double)> { ("brawler", 0, 1, 9), ("archer", 0, 3, 9), ("brawler", 0, 5, 9), ("brawler", 1, 1, -9) };
            var now = new List<Placement> { new Placement("archer", 0, 3, 9), new Placement("brawler", 0, 5, 9), new Placement("brawler", 1, 1, -9), new Placement("brawler", 0, 7, 9), new Placement("brawler", 0, 5, 9) };
            Assert.That(Lineup.Match(stood, now), Is.EqualTo(new[] { 1, 2, 3, -1, -1 }));
        }

        /// <summary>The dust of those who are put on the field and taken off it settles by itself, without a battle.</summary>
        [Test]
        public void DustOfPlacingSettles()
        {
            var fx = new Effects(); for (int i = 0; i < 60; i++) { fx.Set(i, 9, .5, 5, false, 0); fx.Unset(i, 9, .5, 1.8); } Assert.That(fx.Count, Is.InRange(100, Effects.Most));
            fx.Draw(0, 8, 20); Assert.That(fx.Mist.Triangles, Is.GreaterThan(0)); for (int i = 0; i < 120; i++) fx.Fly(1 / 60.0); Assert.That(fx.Count, Is.EqualTo(0));
        }

        /// <summary>A slain horseman flies out of the saddle and comes to lie on the ground, apart from his horse.</summary>
        [Test]
        public void HorsemenAreThrown()
        {
            foreach (var k in new[] { "rider", "steppe" }) foreach (var way in new[] { -1.0, 1.0 })
            {
                var m = models[k]; int r = m.Find("rider"); var b = new Battle(data, 7); b.Add(new Placement(k, 0, 0, 13)); b.Add(new Placement("brawler", 1, 0, -13)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3);
                for (int i = 0; i < 30; i++) mo.Step(f, 1 / 60.0); f.Hurt(9999, way, 0, 0, 0, false, null); Assert.That(f.Dead, Is.True); double top = 0, jump = 0; double[] last = null;
                for (int i = 0; i < 120; i++) { mo.Step(f, 1 / 60.0); var q = Places(m, mo)[r]; var at = new[] { q[3], q[7], q[11] }; top = Math.Max(top, at[1]); if (last != null) jump = Math.Max(jump, Math.Sqrt(Enumerable.Range(0, 3).Sum(a => (at[a] - last[a]) * (at[a] - last[a])))); last = at; }
                TestContext.WriteLine($"{k}: {last[0]:0.00} {last[1]:0.00} {last[2]:0.00}, highest {top:0.00}, fastest {jump:0.00} m a frame");
                Assert.That(top, Is.InRange(1.5, 2.2)); Assert.That(last[1], Is.InRange(.1, .35)); Assert.That(Math.Sqrt(last[0] * last[0] + last[2] * last[2]), Is.InRange(1.9, 3.8)); Assert.That(jump, Is.LessThan(.16));
            }
        }

        /// <summary>In water one stands lower, never waist-deep, comes to it gently, throws up rings and drops; on dry land nothing of it, nor for those who fly.</summary>
        [Test]
        public void TheyWadeThroughWater()
        {
            var fields = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json")); var keep = Battle.Map;
            try
            {
                foreach (var id in new[] { "spring", "swamp", "ford", "lake", "tide", "island" })
                {
                    Battle.Map = fields[id]; double deepest = 0; int wet = 0;
                    var b = new Battle(data, 7); for (int i = 0; i < 8; i++) { b.Add(new Placement(i == 7 ? "mammoth" : "knight", 0, (i - 3.5) * 1.6, 9)); b.Add(new Placement(i > 5 ? "falcon" : "brute", 1, (i - 3.5) * 1.6, -9)); }
                    var mo = new Dictionary<Fighter, FighterMotion>();
                    for (int i = 0; i < 60 * 30 && !(b.Over && b.Time > .1); i++)
                    {
                        b.Tick(); foreach (var f in b.Fighters)
                        {
                            if (!mo.TryGetValue(f, out var m)) mo[f] = m = new FighterMotion(models[f.Def.Id], f.Def.Id, 3); double was = m.Sunk; m.Step(f, Battle.Step);
                            Assert.That(Math.Abs(m.Sunk - was), Is.LessThan(.09), $"{id} {f.Def.Id} drops at once"); Assert.That(m.Sunk, Is.InRange(0, .75), id + " " + f.Def.Id);
                            if (f.Def.Has("fly")) Assert.That(m.Sunk, Is.EqualTo(0), "a flyer wades"); deepest = Math.Max(deepest, m.Sunk); if (m.Sunk > .06) wet++;
                        }
                    }
                    TestContext.WriteLine($"{id}: deepest {deepest:0.00} m, {wet} wet moments"); Assert.That(deepest, id == "island" ? Is.EqualTo(0) : Is.GreaterThan(.08), id);
                }
                foreach (var f in fields.Values) for (int i = 0; i < 400; i++) { double a = i * 2.4, r = 25 * Math.Sqrt(i / 400.0), t = i % 40, d = f.Water(Math.Cos(a) * r, Math.Sin(a) * r, t, out double top); Assert.That(d, Is.InRange(0, .6), f.Id); Assert.That(top, Is.InRange(-.2, .25), f.Id); }
            }
            finally { Battle.Map = keep; }
        }

        /// <summary>An engine's wheels turn by as much as the ground it has covered, and stand while it stands.</summary>
        [Test]
        public void WheelsRollWithTheGround()
        {
            foreach (var k in new[] { "catapult", "ballista" })
            {
                var m = models[k]; int w = m.Find("wheel0"); Assert.That(w, Is.GreaterThan(0), k);
                var b = new Battle(data, 5); b.Add(new Placement(k, 0, 0, 24)); b.Add(new Placement("brawler", 1, 0, -24)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == k); var mo = new FighterMotion(m, k, 3); double turned = 0, way = 0, before = 0, x = f.X, z = f.Z;
                for (int i = 0; i < 90; i++)
                {
                    b.Tick(); mo.Step(f, Battle.Step); double r = mo.Bones[w].RX, d = r - before; if (d < -Math.PI) d += Math.PI * 2; if (d > Math.PI) d -= Math.PI * 2; if (i > 30) { turned += d; way += Math.Sqrt((f.X - x) * (f.X - x) + (f.Z - z) * (f.Z - z)); }
                    before = r; x = f.X; z = f.Z;
                }
                TestContext.WriteLine($"{k}: {way:0.00} m, {turned:0.00} rad"); if (way > .2) Assert.That(turned * .42 * m.Scale / way, Is.InRange(.8, 1.25), k);
                var still = new FighterMotion(m, k, 3); for (int i = 0; i < 60; i++) still.Step(null, 1 / 60.0); Assert.That(still.Bones[w].RX, Is.EqualTo(0).Within(1e-6), k);
            }
        }

        /// <summary>How far the farthest bone is from where he stands, in the model's own metres.</summary>
        static double[] Inverse(double[] q)
        {
            double a = q[0], b = q[1], c = q[2], d = q[4], e = q[5], f = q[6], g = q[8], h = q[9], i = q[10], D = a * (e * i - f * h) - b * (d * i - f * g) + c * (d * h - e * g);
            var r = new[] { (e * i - f * h) / D, (c * h - b * i) / D, (b * f - c * e) / D, 0, (f * g - d * i) / D, (a * i - c * g) / D, (c * d - a * f) / D, 0, (d * h - e * g) / D, (b * g - a * h) / D, (a * e - b * d) / D, 0 };
            for (int k = 0; k < 3; k++) r[k * 4 + 3] = -(r[k * 4] * q[3] + r[k * 4 + 1] * q[7] + r[k * 4 + 2] * q[11]); return q.Length > 12 ? r.Concat(new[] { 0.0, 0, 0, 1 }).ToArray() : r;
        }

        static double Reach(ModelData m, FighterMotion mo, bool rest)
        {
            double far = 0; foreach (var q in Places(m, mo, rest)) { double l = Math.Sqrt(q[3] * q[3] + q[7] * q[7] + q[11] * q[11]); if (double.IsNaN(l)) return l; far = Math.Max(far, l); }
            return far;
        }

        /// <summary>Where every bone is and how it is turned, in the model's own metres.</summary>
        /// <summary>Whoever is kept from his foe by his own people does something about it: leans out, pushes, shakes his weapon, hops; and stops as soon as he can strike.</summary>
        [Test]
        public void TheSecondRankIsNotIdle()
        {
            var b = new Battle(data, 5); var all = new List<KeyValuePair<Fighter, FighterMotion>>();
            for (int r = 0; r < 4; r++) for (int i = 0; i < 4; i++) { string id = r < 3 ? "brawler" : "hammer"; var f = b.Add(new Placement(id, 0, (i - 1.5) * .8, 1.2 + r * .9)); all.Add(new KeyValuePair<Fighter, FighterMotion>(f, new FighterMotion(models[id], id, 3 + all.Count) { Race = "human" })); }
            b.Add(new Placement("colossus", 1, 0, -1.6)); int held = 0, high = 0, struck = 0, aside = 0;
            for (int n = 0; n < 720; n++)
            {
                b.Tick();
                for (int i = 0; i < all.Count; i++)
                {
                    var f = all[i].Key; var mo = all[i].Value; mo.Step(f, Battle.Step); if (f.Dead) continue; int arm = mo.Model.Find("armR"), body = mo.Model.Find("body");
                    if (f.Attacking > 0 && mo.HeldUp > .6) struck++; if (mo.HeldUp < .9) continue; held++; if (Math.Abs(mo.Bones[body].RZ) > .1) aside++; if (mo.Bones[arm].RX < -2) high++;
                }
            }
            Assert.Greater(held, 600, "they are held up"); Assert.Greater(aside, held / 12, "they lean out to the side: " + aside + " of " + held); Assert.Greater(high, held / 12, "a weapon is shaken over their heads"); Assert.Less(struck, held / 20, "who strikes is not held up");
        }

        /// <summary>A horse or a beast that cannot get through paws the ground and tosses its head.</summary>
        [Test]
        public void BeastsInTheRearPawTheGround()
        {
            foreach (string id in new[] { "rider", "stag" })
            {
                var b = new Battle(data, 5); var all = new List<KeyValuePair<Fighter, FighterMotion>>(); for (int i = 0; i < 9; i++) b.Add(new Placement("shield", 0, (i % 3 - 1) * 1.1, .6 + i / 3 * .9));
                for (int i = 0; i < 3; i++) { var f = b.Add(new Placement(id, 0, (i - 1) * 1.8, 5)); all.Add(new KeyValuePair<Fighter, FighterMotion>(f, new FighterMotion(models[id], id, 3 + i))); }
                b.Add(new Placement("colossus", 1, 0, -1.8)); int held = 0, paw = 0; double low = 9, high = -9;
                for (int n = 0; n < 720; n++)
                {
                    b.Tick(); foreach (var p in all) { var mo = p.Value; mo.Step(p.Key, Battle.Step); if (p.Key.Dead || mo.HeldUp < .9) continue; held++; double l = mo.Bones[mo.Model.Find("leg0")].RX, r = mo.Bones[mo.Model.Find("leg1")].RX, h = mo.Bones[Math.Max(mo.Model.Find("headP"), mo.Model.Find("headB"))].RX; if (Math.Min(l, r) < -.3) paw++; low = Math.Min(low, h); high = Math.Max(high, h); }
                }
                Assert.Greater(held, 100, id + " is held up"); Assert.Greater(paw, held / 25, id + " paws"); Assert.Greater(high - low, .25, id + " tosses the head");
            }
        }

        [Test]
        public void InsectsAndJellyInTheRearAreNotIdle()
        {
            foreach (string id in new[] { "ant", "beetle", "cicada", "slime" })
            {
                var b = new Battle(data, 5); var all = new List<KeyValuePair<Fighter, FighterMotion>>(); for (int i = 0; i < 12; i++) b.Add(new Placement("shield", 0, (i % 4 - 1.5) * .9, .6 + i / 4 * .9));
                for (int i = 0; i < 3; i++) { var f = b.Add(new Placement(id, 0, (i - 1) * 1.2, 4)); all.Add(new KeyValuePair<Fighter, FighterMotion>(f, new FighterMotion(models[id], id, 3 + i))); }
                b.Add(new Placement("colossus", 1, 0, -1.8)); int held = 0, up = 0; double low = 9, high = -9;
                for (int n = 0; n < 720; n++)
                {
                    b.Tick(); foreach (var p in all) { var mo = p.Value; mo.Step(p.Key, Battle.Step); if (p.Key.Dead || mo.HeldUp < .9) continue; held++; var q = mo.Bones[mo.Model.Find("body")]; if (id == "slime" ? q.Y > .15 : q.RX < -.12) up++; low = Math.Min(low, q.Y); high = Math.Max(high, q.Y); }
                }
                Assert.Greater(held, 100, id + " is held up"); Assert.Greater(up, held / 20, id + " rears or hops"); Assert.Less(high, .75, id + " does not fly"); Assert.Greater(low, -.1, id + " does not sink");
            }
        }

        /// <summary>Who swings a weapon back over his shoulder brings it round his head, not through it, and his hands hold a spear beside him, not inside him.</summary>
        [Test]
        public void WeaponsGoRoundTheirOwnersHeads()
        {
            foreach (string id in new[] { "troll", "druse", "luna", "miner", "stargazer", "bamboo", "spear" })
            {
                var m = models[id]; var b = new Battle(data, 5); Fighter me = b.Add(new Placement(id, 0, 0, -3)), he = b.Add(new Placement("brawler", 1, 0, 3)); var mo = new FighterMotion(m, id, 3) { Race = me.Def.Race };
                int w = m.Find("wristR"), h = m.Find("headB"), e = m.Find("elbowR"), body = m.Find("body"); var rest = Places(m, mo, true); var back = Inverse(rest[w]); var held = new List<int>(); for (int i = 0; i < m.Fine.Count; i++) if (m.Fine.Bone0[i] == w) held.Add(i); int all = 0, through = 0, sunk = 0;
                for (int n = 0; n < 900; n++)
                {
                    he.Hp = he.MaxHp = me.Hp = me.MaxHp = 9999; b.Tick(); mo.Step(me, Battle.Step); if (n % 4 != 0) continue; all++; var at = Places(m, mo); var go = Mul(at[w], back); var head = Mul(at[h], new double[] { 1, 0, 0, 0, 0, 1, 0, .31, 0, 0, 1, 0 }); int inside = 0;
                    for (int i = 0; i < held.Count; i += 7) { double x = m.Fine.Pos[held[i] * 3], y = m.Fine.Pos[held[i] * 3 + 1], z = m.Fine.Pos[held[i] * 3 + 2], dx = go[0] * x + go[1] * y + go[2] * z + go[3] - head[3], dy = go[4] * x + go[5] * y + go[6] * z + go[7] - head[7], dz = go[8] * x + go[9] * y + go[10] * z + go[11] - head[11]; if (dx * dx + dy * dy + dz * dz < .17 * .17) inside++; }
                    if (inside > 0) through++; var hand = Mul(Inverse(at[body]), Mul(at[e], new double[] { 1, 0, 0, 0, 0, 1, 0, -.28, 0, 0, 1, 0 })); if (Math.Abs(hand[3]) < .18 && Math.Abs(hand[11]) < .12 && hand[7] < 1.25) sunk++;
                }
                Assert.Less(through, all / 25, id + ": through the head"); Assert.Less(sunk, all / 50 + 1, id + ": a hand inside the body");
            }
        }

        /// <summary>The sledge is swung over the shoulder: neither his hands nor its shaft go through his head; the last blow is brought down though the battle is over by then.</summary>
        [Test]
        public void TheSledgeIsSwungOverTheShoulder()
        {
            var m = models["hammer"]; var b = new Battle(data, 5); var me = b.Add(new Placement("hammer", 0, 0, -3)); b.Add(new Placement("brawler", 1, 0, 3)); var mo = new FighterMotion(m, "hammer", 3) { Race = "human" }; int h = m.Find("headB"), maul = m.Find("maul"), l = m.Find("elbowL"), r = m.Find("elbowR"); double nearest = 9, low = 9, last = 0; int over = 0;
            for (int n = 0; n < 1800 && over < 120; n++)
            {
                b.Tick(); mo.Step(me, Battle.Step, b.Over); if (b.Over) over++; var at = Places(m, mo); var head = Mul(at[h], new double[] { 1, 0, 0, 0, 0, 1, 0, .31, 0, 0, 1, 0 });
                void Near(double[] q) { double x = q[3] - head[3], y = q[7] - head[7], z = q[11] - head[11]; nearest = Math.Min(nearest, Math.Sqrt(x * x + y * y + z * z)); }
                foreach (int e in new[] { l, r }) Near(Mul(at[e], new double[] { 1, 0, 0, 0, 0, 1, 0, -.28, 0, 0, 1, 0 })); for (double s = .2; s < 1.1; s += .15) Near(Mul(at[maul], new double[] { 1, 0, 0, 0, 0, 1, 0, -s, 0, 0, 1, 0 }));
                last = Mul(at[maul], new double[] { 1, 0, 0, 0, 0, 1, 0, -1.1, 0, 0, 1, 0 })[7]; if (over > 0) low = Math.Min(low, last);
            }
            Assert.AreEqual(120, over, "he wins"); Assert.Greater(nearest, .24, "clear of his head"); Assert.Less(low, .7, "the last blow comes down"); Assert.Greater(last, 1.5, "then it goes back on his shoulder");
        }

        /// <summary>A blow that misses stops on the ground: no blade, club or staff goes down into it, and a staff that is leaned on stands on it.</summary>
        [Test]
        public void WeaponsStopOnTheGround()
        {
            var bad = new List<string>(); foreach (string id in new[] { "knight", "ginger", "gatekeeper", "titan", "alpha", "troll", "tort", "headsman", "tidepriest", "flamepriest" })
            {
                var m = models[id]; int w = m.Find("wristR"); var fine = m.Fine; var held = Enumerable.Range(0, fine.Count).Where(i => fine.Bone0[i] == w).ToArray(); var rest = Inverse(Places(m, new FighterMotion(m, id, 3), true)[w]); var b = new Battle(data, 5); Fighter me = b.Add(new Placement(id, 0, 0, -3)), he = b.Add(new Placement("brawler", 1, 0, 3)); var mo = new FighterMotion(m, id, 3) { Race = me.Def.Race }; double low = 9;
                for (int n = 0; n < 720; n++)
                {
                    me.Hp = me.MaxHp = he.Hp = he.MaxHp = 9999; b.Tick(); mo.Step(me, Battle.Step); if (n % 4 != 0) continue; var at = Mul(Places(m, mo)[w], rest);
                    foreach (int i in held) low = Math.Min(low, at[4] * fine.Pos[i * 3] + at[5] * fine.Pos[i * 3 + 1] + at[6] * fine.Pos[i * 3 + 2] + at[7]);
                }
                if (low / m.Scale < (id == "gatekeeper" ? -.16 : -.09)) bad.Add(id + " " + (low / m.Scale).ToString("0.00"));
            }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>The fallen lie on the ground: no more than a small part of anybody is under it.</summary>
        [Test]
        public void TheFallenLieOnTheGround()
        {
            var bad = new List<string>(); foreach (string id in new[] { "knight", "troll", "healer", "goblin", "headhunter", "thorn", "sandworm", "beetle", "griffin", "beast", "drakeling", "catapult", "gardener", "axer" }) for (uint seed = 5; seed < 7; seed++)
            {
                var m = models[id]; var fine = m.Fine; var rest = Places(m, new FighterMotion(m, id, 3), true).Select(Inverse).ToArray(); var b = new Battle(data, seed); var me = b.Add(new Placement(id, 0, 0, -1.2)); b.Add(new Placement("brawler", 1, 0, 1.2)); b.Add(new Placement("clerk", 0, 0, -20)); var mo = new FighterMotion(m, id, (int)seed) { Race = me.Def.Race }; int dead = 0;
                for (int i = 0; i < 1500 && dead < 150; i++) { if (!me.Dead) me.Hp = 1; b.Tick(); mo.Step(me, Battle.Step); if (me.Dead) dead++; }
                if (dead < 150) continue; var at = Places(m, mo).Select((q, i) => Mul(q, rest[i])).ToArray(); int under = 0;
                for (int i = 0; i < fine.Count; i++) { var q = at[fine.Bone0[i]]; double y = (q[4] * fine.Pos[i * 3] + q[5] * fine.Pos[i * 3 + 1] + q[6] * fine.Pos[i * 3 + 2] + q[7]) / m.Scale; if (y < -.1) under++; }
                var lies = mo.Bones.Select(p => (p.RX, p.RY, p.RZ)).ToArray(); for (int i = 0; i < 30; i++) { b.Tick(); mo.Step(me, Battle.Step); } for (int i = 0; i < lies.Length; i++) if (m.Bones[i].Name is "body" or "headB" or "armL" or "armR" or "elbowL" or "elbowR" or "legL" or "legR" or "kneeL" or "kneeR") Assert.That(Math.Abs(mo.Bones[i].RX - lies[i].RX) + Math.Abs(mo.Bones[i].RZ - lies[i].RZ), Is.LessThan(.05), id + " lies still: " + m.Bones[i].Name);
                if (under > fine.Count * .11) bad.Add(id + " " + 100 * under / fine.Count + "%");
            }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>A chameleon that has won shows himself and is seen from then on.</summary>
        [Test]
        public void AChameleonShowsHimselfWhenItIsDecided()
        {
            var b = new Battle(data, 5); var me = b.Add(new Placement("chameleon", 0, 0, -6)); b.Add(new Placement("brawler", 1, 0, 6)); for (int i = 0; i < 30; i++) b.Tick(); Assert.That(me.Hidden, "he comes unseen"); b.Decide(); b.Peace = true; for (int i = 0; i < 90; i++) { b.Tick(); Assert.That(me.Hidden, Is.False, "the victor is seen"); }
        }

        static double[][] Places(ModelData m, FighterMotion mo, bool rest = false)
        {
            var at = new double[m.Bones.Length][];
            for (int i = 0; i < at.Length; i++)
            {
                var b = m.Bones[i]; var p = mo.Bones[i];
                var own = rest ? Trs(b.Pos[0], b.Pos[1], b.Pos[2], b.Rot[0], b.Rot[1], b.Rot[2], b.Scl[0], b.Scl[1], b.Scl[2]) : Trs(p.X, p.Y, p.Z, p.RX, p.RY, p.RZ, p.SX, p.SY, p.SZ);
                if (b.Pre != null) own = Mul(Of(b.Pre[0], b.Pre[1], b.Pre[2], b.Pre[3], b.Pre[4], b.Pre[5], b.Pre[6], b.Pre[7], b.Pre[8], b.Pre[9]), own);
                at[i] = b.Parent < 0 ? own : Mul(at[b.Parent], own);
            }
            return at;
        }

        static double[] Trs(double x, double y, double z, double rx, double ry, double rz, double sx, double sy, double sz) { FighterMotion.Turn(rx, ry, rz, out float a, out float b, out float c, out float d); return Of(x, y, z, a, b, c, d, sx, sy, sz); }
        static double[] Of(double x, double y, double z, double a, double b, double c, double d, double sx, double sy, double sz) => new[]
        {
            (1 - 2 * (b * b + c * c)) * sx, 2 * (a * b - c * d) * sy, 2 * (a * c + b * d) * sz, x,
            2 * (a * b + c * d) * sx, (1 - 2 * (a * a + c * c)) * sy, 2 * (b * c - a * d) * sz, y,
            2 * (a * c - b * d) * sx, 2 * (b * c + a * d) * sy, (1 - 2 * (a * a + b * b)) * sz, z
        };
        static double[] Mul(double[] a, double[] b)
        {
            var c = new double[12];
            for (int r = 0; r < 3; r++) for (int k = 0; k < 4; k++) c[r * 4 + k] = a[r * 4] * b[k] + a[r * 4 + 1] * b[4 + k] + a[r * 4 + 2] * b[8 + k] + (k == 3 ? a[r * 4 + 3] : 0);
            return c;
        }

        [Test]
        public void TurnsAgreeWithTheModelsOwn()
        {
            // about x, then y, then z of what is already turned, as three.js reads its Euler angles
            FighterMotion.Turn(.4, -.7, 1.1, out float x, out float y, out float z, out float w);
            var m = Of(0, 0, 0, x, y, z, w, 1, 1, 1); double c1 = Math.Cos(.4), s1 = Math.Sin(.4), c2 = Math.Cos(-.7), s2 = Math.Sin(-.7), c3 = Math.Cos(1.1), s3 = Math.Sin(1.1);
            Assert.That(m[0], Is.EqualTo(c2 * c3).Within(1e-5)); Assert.That(m[1], Is.EqualTo(-c2 * s3).Within(1e-5)); Assert.That(m[2], Is.EqualTo(s2).Within(1e-5));
            Assert.That(m[4], Is.EqualTo(c1 * s3 + s1 * s2 * c3).Within(1e-5)); Assert.That(m[6], Is.EqualTo(-s1 * c2).Within(1e-5)); Assert.That(m[10], Is.EqualTo(c1 * c2).Within(1e-5));
        }

        /// <summary>Torches, staffs, tails and hair burn softly where the view can do it: the solid flame is hidden, the soft one stands at its place, streams behind when it is moved, and goes out when he falls.</summary>
        [Test]
        public void TheFireTheyCarryIsAlive()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var bearers = models.Where(q => new FighterMotion(q.Value, q.Key, 3).Fires > 0).Select(q => q.Key).OrderBy(q => q).ToList(); Assert.That(bearers, Is.EqualTo(new[] { "firetail", "flamepriest", "kindler", "necro", "tinder", "tort" }));
            foreach (string id in bearers)
            {
                var m = models[id]; var q = new FighterMotion(m, id, 3); q.Step(null, 1 / 60.0); int bone = m.Find("fire0"); Assert.That(bone, Is.GreaterThan(0), id); Assert.That(q.Bones[bone].Off, Is.False, id + ": solid where the view does not burn it"); q.Soft = true; q.Step(null, 1 / 60.0); Assert.That(q.Bones[bone].Off, id);
                (double x, double y, int n) Burn(double way) // he is carried so far along x in each step
                {
                    var fx = new Effects(); double left = 0, top = 0; int n = 0; for (int s = 0; s < 20; s++) { fx.Clear(); q.Step(null, 1 / 60.0); for (int i = 0; i < q.Fires; i++) { q.Hearthside(i, out double x, out double y, out double z); Assert.That(y, Is.InRange(.05, 3.2), id); q.Kindle(fx, i, x + way * s, y, z, 1, 5 + s / 60.0); } fx.Draw(way * 19, 6, 20); left = 0; n = fx.Mist.Count; top = 0; for (int v = 0; v < n; v++) { left += fx.Mist.Pos[v * 3] / n; top = Math.Max(top, fx.Mist.Pos[v * 3 + 1]); } }
                    return (left - way * 19, top, n);
                }
                var still = Burn(0); var run = Burn(.08); Assert.That(still.n, Is.GreaterThan(20), id); Assert.That(run.x, Is.LessThan(still.x - .015), id + ": it streams behind him");
                var b = new Battle(data, 5); var f = b.Add(new Placement(id, 0, 0, 4)); b.Add(new Placement("shield", 1, 0, -4)); b.Tick(); f.Hp = 0; for (int i = 0; i < 900 && f.DeadT < 2.5; i++) { b.Tick(); if (!f.Dead) f.Hp = Math.Min(f.Hp, 1); q.Step(f, Battle.Step); } Assert.That(f.Dead, id); var dark = new Effects(); for (int i = 0; i < q.Fires; i++) q.Kindle(dark, i, 0, .2, 4, 1, 99); Assert.That(dark.Blowing, Is.False, id + ": it goes out with him");
            }
        }

        /// <summary>The pupils of sweets and jelly roll about in their whites: never out of them, never with a leap, shaken by a knock, at rest when nothing happens; their brows knit and rise.</summary>
        [Test]
        public void PupilsRollInGogglingEyes()
        {
            var who = models.Where(q => q.Value.Find("googL") >= 0).Select(q => q.Key).ToList(); Assert.That(who, Is.EquivalentTo(new[] { "gummer", "toffee", "ginger", "pinata", "zefir", "tort", "slime", "slimelet", "slinger", "jking", "droplet", "mimic", "studen", "pdragon" }));
            foreach (string id in who)
            {
                var m = models[id]; int l = m.Find("googL"), r = m.Find("googR"), bl = m.Find("browL"); Assert.That(Math.Min(r, bl), Is.GreaterThan(0), id); double by = Math.Abs(m.Bones[l].Pos[0]) * .3; var q = new FighterMotion(m, id, 3); double Off(int b) { double x = q.Bones[b].X - m.Bones[b].Pos[0], y = q.Bones[b].Y - m.Bones[b].Pos[1]; return Math.Sqrt(x * x + y * y) / by; }
                double calm = 0; for (int i = 0; i < 300; i++) { q.Step(null, 1 / 60.0); calm = Math.Max(calm, Off(l)); } Assert.That(calm, Is.InRange(.1, 1.15), id + " looks about");
                var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 3)); b.Add(new Placement("brawler", 1, 0, -3)); b.Add(new Placement("brawler", 1, 2, -3)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == id); double most = 0, leap = 0, apart = 0, wasX = 0, brow = 0;
                for (int i = 0; i < 600 && !b.Over; i++) { b.Tick(); q.Step(f, Battle.Step); double x = q.Bones[l].X - m.Bones[l].Pos[0]; most = Math.Max(most, Math.Max(Off(l), Off(r))); if (i > 0) leap = Math.Max(leap, Math.Abs(x - wasX) / by); wasX = x; apart = Math.Max(apart, Math.Abs(x - (q.Bones[r].X - m.Bones[r].Pos[0])) / by); brow = Math.Max(brow, Math.Abs(q.Bones[bl].RZ)); }
                Assert.That(most, Is.InRange(.2, 1.15), id + " stays in the white"); Assert.That(leap, Is.LessThan(.6), id + " without a leap"); Assert.That(apart, Is.GreaterThan(.05), id + ": each by itself"); Assert.That(brow, Is.GreaterThan(.1), id + " knits his brows");
            }
        }

        /// <summary>Clockwork folk have lamps for eyes: the brass ring stays as it is when the light goes out to a slit, a lens slides in the glass, a plate over it knits.</summary>
        [Test]
        public void ClockworkEyesAreLamps()
        {
            foreach (string id in new[] { "windup", "clock", "chimer", "alarm", "pendulum", "secondhand" })
            {
                var m = models[id]; int e = m.Find("eyes"), l = m.Find("gazeL"), b = m.Find("browL"); Assert.That(Math.Min(l, b), Is.GreaterThan(0), id); Assert.That(m.Bones[l].Parent, Is.EqualTo(e), id); int lit = Enumerable.Range(0, m.Fine.Count).Count(v => m.Fine.Bone0[v] == e); Assert.That(lit, Is.InRange(16, 40), id + ": only the glass blinks");
                var q = new FighterMotion(m, id, 3); double slid = 0, least = 1; for (int i = 0; i < 900; i++) { q.Step(null, 1 / 60.0); slid = Math.Max(slid, Math.Abs(q.Bones[l].X - m.Bones[l].Pos[0])); least = Math.Min(least, q.Bones[e].SY); } Assert.That(slid, Is.InRange(.004, .03), id + " looks about"); Assert.That(least, Is.LessThan(.2), id + " blinks");
            }
        }

        /// <summary>Paper folk have drawn eyes that look about and brows of ink, the registrar behind her spectacles too; the parade dragon's pupils roll.</summary>
        [Test]
        public void PaperFolkLookAboutWithDrawnEyes()
        {
            foreach (string id in new[] { "snipper", "planer", "teller", "screener", "clerk", "pdragon" })
            {
                var m = models[id]; int e = m.Find("eyes"), l = m.Find(id == "pdragon" ? "googL" : "gazeL"), b = m.Find("browL"); Assert.That(Math.Min(l, b), Is.GreaterThan(0), id); Assert.That(m.Bones[l].Parent, Is.EqualTo(e), id); Assert.That(Enumerable.Range(0, m.Fine.Count).Count(v => m.Fine.Bone0[v] == l), Is.GreaterThan(20), id + ": a pupil"); Assert.That(Enumerable.Range(0, m.Fine.Count).Count(v => m.Fine.Bone0[v] == b), Is.GreaterThan(10), id + ": a brow");
                var q = new FighterMotion(m, id, 3); double slid = 0; for (int i = 0; i < 900; i++) { q.Step(null, 1 / 60.0); slid = Math.Max(slid, Math.Abs(q.Bones[l].X - m.Bones[l].Pos[0])); } Assert.That(slid, Is.InRange(.004, .1), id + " looks about");
            }
        }

        /// <summary>Insects shine like polished shell, and the ant's waist holds together: no gap between its chest, its knot and its belly.</summary>
        [Test]
        public void InsectsAreOfShellAndHoldTogether()
        {
            foreach (string id in new[] { "ant", "queen", "beetle", "sprayer" }) { var m = models[id].Fine; int n = Enumerable.Range(0, m.Count).Count(v => m.Palette[m.Colour[v]][4] == 1); Assert.That(n, Is.GreaterThan(150), id + " shines"); }
            foreach (string id in new[] { "ant", "queen" })
            {
                var m = models[id]; int body = m.Find("body"); var at = new List<double>(); for (int k = 0; k < m.Fine.Index.Length; k += 3) { double lo = 9, hi = -9; for (int e = 0; e < 3; e++) { int v = m.Fine.Index[k + e]; if (m.Fine.Bone0[v] != body) lo = -99; double z = m.Fine.Pos[v * 3 + 2]; lo = Math.Min(lo, z); hi = Math.Max(hi, z); } if (lo > -9 && lo <= -.15 && hi >= -.15) at.Add(lo); }
                Assert.That(at.Count, Is.GreaterThanOrEqualTo(12), id + ": his waist is whole");
            }
        }

        /// <summary>Light shines out of crystal and ice: some facets of their arms, legs and the golem's trunk glow; the crystal folk wear gold bands.</summary>
        [Test]
        public void CrystalGleamsAndWearsGold()
        {
            foreach (string id in new[] { "shard", "diamond", "spire", "prism", "druse", "tuner", "icegolem" })
            {
                var m = models[id].Fine; int lit = Enumerable.Range(0, m.Count).Count(v => m.Palette[m.Colour[v]][4] == 2); Assert.That(lit, Is.InRange(12, m.Count / 6), id + " gleams");
                if (id == "icegolem") continue; int e = models[id].Find("elbowL"), gold = Enumerable.Range(0, m.Count).Count(v => m.Bone0[v] == e && m.Palette[m.Colour[v]][4] == 1); Assert.That(gold, Is.GreaterThan(20), id + ": a band on the wrist");
            }
        }

        /// <summary>Shirts have a collar and a placket in the light shade of the army's colour, high on the trunk.</summary>
        [Test]
        public void ShirtsHaveCollars()
        {
            foreach (string id in new[] { "archer", "triton", "mirage", "harpy", "spitter", "drummer" })
            {
                var m = models[id]; int b = m.Find("body"); double y = 0; int n = 0; for (int v = 0; v < m.Fine.Count; v++) if (m.Fine.Bone0[v] == b && m.Fine.Palette[m.Fine.Colour[v]][3] == 3 && m.Fine.Pos[v * 3 + 1] > 1.2) { n++; y = Math.Max(y, m.Fine.Pos[v * 3 + 1]); }
                Assert.That(n, Is.GreaterThan(24), id); Assert.That(y, Is.InRange(1.3, 1.6), id);
            }
        }

        /// <summary>The spiketail is told to be a dragon without wings: horns stand on his back instead; the plates of a belly lie on the trunk, not before it.</summary>
        [Test]
        public void TheSpiketailHasHornsForWings()
        {
            var m = models["spike"]; Assert.That(m.Find("vaneL"), Is.LessThan(0)); Assert.That(models["scale"].Find("vaneL"), Is.GreaterThanOrEqualTo(0)); int body = m.Find("body"), left = 0, right = 0;
            for (int v = 0; v < m.Fine.Count; v++) { var c = m.Fine.Palette[m.Fine.Colour[v]]; if (m.Fine.Bone0[v] != body || c[0] != 0xf0 || c[1] != 0xe6 || c[2] != 0xcc) continue; double x = m.Fine.Pos[v * 3]; if (x < -.1) left++; if (x > .1) right++; }
            Assert.That(left, Is.GreaterThan(20)); Assert.That(right, Is.EqualTo(left));
            foreach (var id in new[] { "spike", "firetail" })
            {
                var q = models[id]; body = q.Find("body"); double far = 0, cloth = 0; int plates = 0;
                for (int v = 0; v < q.Fine.Count; v++) { if (q.Fine.Bone0[v] != body) continue; var c = q.Fine.Palette[q.Fine.Colour[v]]; double z = q.Fine.Pos[v * 3 + 2], y = q.Fine.Pos[v * 3 + 1]; if (y < .8) continue; if (c[3] == 0 && c[0] > 210 && (c[1] > 150 && c[1] < 190 && c[2] < 90 || c[1] > 205 && c[2] > 150 && c[2] < 175)) { plates++; far = Math.Max(far, z); } else if (c[3] > 0 && c[3] < 4) cloth = Math.Max(cloth, z); }
                Assert.That(plates, Is.GreaterThan(100), id); Assert.That(far, Is.LessThan(cloth + .07), id + " " + far + " " + cloth);
            }
        }

        /// <summary>The toffee leaps over her foe onto his back and holds on there with arms and legs: no step of hers is a jolt, and she doesn't wave her arms in the air.</summary>
        [Test]
        public void TheToffeeClingsToHisBack()
        {
            var b = new Battle(data, 5); b.Add(new Placement("toffee", 0, 0, 2)); b.Add(new Placement("brute", 1, 0, -2)); b.Add(new Placement("brute", 1, 2, -2)); b.Tick();
            var f = b.Fighters.First(u => u.Def.Id == "toffee"); var m = models["toffee"]; var q = new FighterMotion(m, "toffee", 3); double far = 0, px = double.NaN, py = 0, pz = 0, high = 0; int held = 0, root = m.Find("root"), armL = m.Find("armL"), armR = m.Find("armR"), legL = m.Find("legL"), legR = m.Find("legR");
            for (int n = 0; n < 600 && !b.Over && !f.Dead; n++)
            {
                b.Tick(); q.Step(f, Battle.Step); var r = q.Bones[root]; double k = m.Scale, c = Math.Cos(f.Face), s = Math.Sin(f.Face), x = f.X + (r.X * c + r.Z * s) * k, y = f.Y + r.Y * k, z = f.Z + (r.Z * c - r.X * s) * k; var h = f.ClingTo; if (h == null) { px = double.NaN; held = 0; continue; }
                if (!double.IsNaN(px) && held > 0) far = Math.Max(far, Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py) + (z - pz) * (z - pz))); px = x; py = y; pz = z; held++; high = Math.Max(high, y);
                if (held < 45) continue; double behind = (x - h.X) * Math.Sin(h.Face) + (z - h.Z) * Math.Cos(h.Face); Assert.That(behind, Is.LessThan(0), "behind him"); foreach (int a in new[] { armL, armR }) Assert.That(q.Bones[a].RX, Is.InRange(-2.2, -1.2), "arms round his neck"); foreach (int a in new[] { legL, legR }) Assert.That(q.Bones[a].RX, Is.InRange(-1.7, -.8), "legs round him"); if (held > 90) break;
            }
            Assert.That(held, Is.GreaterThan(45), "she is up there"); Assert.That(high, Is.GreaterThan(1.6), "she leaps over him"); Assert.That(far, Is.LessThan(.6), "how far she gets in one step");
        }

        /// <summary>Bushes and crowns are coats of leaves, each leaf its own flat facets in one of several greens, not bare balls.</summary>
        [Test]
        public void BushesHaveLeaves()
        {
            foreach (string id in new[] { "thorn", "treant" }) { var g = models[id].Fine; int small = 0; var greens = new HashSet<int>();
                for (int i = 0; i < g.Index.Length; i += 3) { int a = g.Index[i], b = g.Index[i + 1], c = g.Index[i + 2]; var p = g.Palette[g.Colour[a]]; if (p[3] != 0 || p[1] <= p[0] || p[1] <= p[2]) continue; double X(int v, int k) => g.Pos[v * 3 + k]; double ux = X(b, 0) - X(a, 0), uy = X(b, 1) - X(a, 1), uz = X(b, 2) - X(a, 2), vx = X(c, 0) - X(a, 0), vy = X(c, 1) - X(a, 1), vz = X(c, 2) - X(a, 2), nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, area = Math.Sqrt(nx * nx + ny * ny + nz * nz) / 2; if (area > .0008 && area < .012) { small++; greens.Add(g.Colour[a]); } }
                Assert.That(small, Is.GreaterThan(500), id); Assert.That(greens.Count, Is.GreaterThan(7), id); }
        }

        /// <summary>So are the cloths on the backs of beasts, the skin of a dragon's wings and the bellies of ants.</summary>
        [Test]
        public void BeastsWearWovenCloth()
        {
            foreach (string id in new[] { "rider", "steppe", "griffin", "dragon", "drakeling", "hound", "stag", "basilisk", "ant", "queen" }) { var g = models[id].Fine; int dark = 0; for (int i = 0; i < g.Index.Length; i += 3) if (g.Palette[g.Colour[g.Index[i]]][3] == 2) dark++; Assert.That(dark, Is.GreaterThan(10), id); }
        }

        /// <summary>Tunics are woven in the army's darker or lighter colour, each trade in its own way: the cells of the trunk are told apart by colour, and hardly two trades have the same share of it.</summary>
        [Test]
        public void EachTradeHasItsOwnTunic()
        {
            var shares = new HashSet<string>(); foreach (string id in new[] { "brawler", "netter", "hooker", "hammer", "spear", "bomber", "chief", "headhunter", "dancer", "archer", "shaman", "duelist", "changeling", "snaketooth", "storm", "burdock", "deathcap", "sunpriest", "luna", "enchant", "devourer" })
            {
                var g = models[id].Fine; double all = 0, woven = 0; for (int i = 0; i < g.Index.Length; i += 3) { int a = g.Index[i], b = g.Index[i + 1], c = g.Index[i + 2]; int whose = g.Palette[g.Colour[a]][3]; if (whose < 1 || whose > 3 || models[id].Bones[g.Bone0[a]].Name != "body") continue;
                    double ux = g.Pos[b * 3] - g.Pos[a * 3], uy = g.Pos[b * 3 + 1] - g.Pos[a * 3 + 1], uz = g.Pos[b * 3 + 2] - g.Pos[a * 3 + 2], vx = g.Pos[c * 3] - g.Pos[a * 3], vy = g.Pos[c * 3 + 1] - g.Pos[a * 3 + 1], vz = g.Pos[c * 3 + 2] - g.Pos[a * 3 + 2], nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, area = Math.Sqrt(nx * nx + ny * ny + nz * nz); all += area; if (whose > 1) woven += area; }
                Assert.That(woven / all, Is.InRange(.12, .8), id); shares.Add(Math.Round(woven / all, 2).ToString());
            }
            Assert.That(shares.Count, Is.GreaterThan(9));
        }

        /// <summary>Giants wear a belt and a cloth or thongs under it, each his own; cloths hang on bones of their own: the knee lifts them, they swing at a walk and never go back through the legs.</summary>
        [Test]
        public void ClothsSwingWithTheStep()
        {
            foreach (string id in new[] { "troll", "hurler", "bouncer", "avenger", "colossus", "icegolem", "blackknight", "bones", "werewolf", "snaketooth", "darter" })
            {
                var m = models[id]; int a = m.Find("lapF"), c = m.Find("lapB"), l = m.Find("legL"), r = m.Find("legR"); Assert.That(a >= 0 && c >= 0, id); foreach (var g in new[] { m.Fine, m.Plain }) Assert.That(Enumerable.Range(0, g.Count).Count(v => g.Bone0[v] == a), Is.GreaterThan(5), id);
                var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 7)); b.Add(new Placement("archer", 1, 0, -7)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == id); var q = new FighterMotion(m, id, 3) { Race = f.Def.Race }; double lo = 9, hi = -9;
                for (int n = 0; n < 150 && !b.Over && !f.Dead; n++)
                {
                    b.Tick(); q.Step(f, Battle.Step, false); double before = -q.Bones[a].RX, behind = q.Bones[c].RX, ahead = -Math.Min(q.Bones[l].RX, q.Bones[r].RX), after = Math.Max(q.Bones[l].RX, q.Bones[r].RX);
                    Assert.That(before, Is.InRange(Math.Min(1.4, Math.Max(0, ahead - .15)) - 1e-3, 1.51), id + " " + n); Assert.That(behind, Is.InRange(Math.Min(1.2, Math.Max(0, after - .15)) - 1e-3, 1.31), id + " " + n); if (n > 30) { lo = Math.Min(lo, before); hi = Math.Max(hi, before); }
                }
                Assert.That(hi - lo, Is.GreaterThan(.05), id);
            }
        }

        /// <summary>Those on horseback and those at the machines are people like the rest: eyes with whites, a woven shirt; a rider's boots are in the stirrups on either side of the horse.</summary>
        [Test]
        public void RidersAndGunnersAreDrawnLikeTheRest()
        {
            foreach (string id in new[] { "rider", "steppe", "catapult", "ballista" })
            {
                var m = models[id]; var g = m.Fine; bool horse = m.Find("rider") > 0; var man = m.Bones.Select((b, i) => i).Where(i => { string n = m.Bones[i].Name; return horse ? n == "rider" || n == "face" || n == "seat" || n.StartsWith("heel") : n.StartsWith("crew") || n == "eyes"; }).ToArray();
                int whites = 0, main = 0, woven = 0, left = 0, right = 0; for (int v = 0; v < g.Count; v++) if (man.Contains(g.Bone0[v])) { var c = g.Palette[g.Colour[v]]; if (c[3] == 0 && c[0] > 235 && c[1] > 230 && c[2] > 220) whites++; if (c[3] == 1) main++; if (c[3] == 2 || c[3] == 3) woven++; if (c[3] == 0 && g.Pos[v * 3 + 1] < 1.2) { if (g.Pos[v * 3] < -.3) left++; if (g.Pos[v * 3] > .3) right++; } }
                Assert.That(whites, Is.GreaterThan(20), id); Assert.That(main, Is.GreaterThan(40), id); Assert.That(woven, Is.GreaterThan(40), id); if (horse) { Assert.That(left, Is.GreaterThan(30), id); Assert.That(right, Is.GreaterThan(30), id); }
            }
        }

        /// <summary>A staff is topped by a thing and not by a ball: a wool-wound distaff, a comet, the sun, a storm cloud, a flower, a skull with teeth; a clock's hand serves the clock for a sword.</summary>
        [Test]
        public void StavesAreToppedByThingsNotByBalls()
        {
            foreach (var (id, colours) in new[] { ("starspin", new[] { 0xb9a8ea, 0xffe27a }), ("comet", new[] { 0xfff2b8, 0x8fdcff }), ("dawn", new[] { 0xf2b632, 0xfff0b8 }), ("zarnica", new[] { 0x5b62a8, 0xffe04a }), ("enchant", new[] { 0xff8fd8, 0x57b84c }), ("puffball", new[] { 0xb99a63 }), ("necro", new[] { 0x1d1822, 0x7dffc4 }), ("shaman", new[] { 0x1d1822, 0xff7a3a }), ("pendulum", new[] { 0x35446e, 0xb9c6e6 }) })
            {
                var g = models[id].Fine; foreach (int rgb in colours) { int n = 0; for (int v = 0; v < g.Count; v++) { var c = g.Palette[g.Colour[v]]; if (c[3] == 0 && Math.Abs(c[0] - (rgb >> 16)) < 4 && Math.Abs(c[1] - (rgb >> 8 & 255)) < 4 && Math.Abs(c[2] - (rgb & 255)) < 4) n++; } Assert.That(n, Is.GreaterThan(11), id + " " + rgb.ToString("x6")); }
            }
        }

        /// <summary>The moon-keeper has one moon: his own before the battle, the one that strikes during it. The jelly king wears a woven mantle with a golden crown on it.</summary>
        [Test]
        public void OneMoonAndAWovenMantle()
        {
            var data = GameData.FromJson(TestFiles.Read("Resources/BattleSim/game-data.json")); var m = models["luna"]; int moon = m.Find("hook"); var q = new FighterMotion(m, "luna", 3) { Race = "star", Ordered = true }; q.Step(null, 1 / 60.0); Assert.That(q.Bones[moon].Off, Is.False, "on the placing screen");
            var b = new Battle(data, 5); var f = b.Add(new Placement("luna", 0, 0, 8)); b.Add(new Placement("shield", 1, 0, -8)); for (int i = 0; i < 30; i++) { b.Tick(); q.Step(f, Battle.Step, false); Assert.That(q.Bones[moon].Off, Is.True, "in battle, step " + i); }
            var g = models["jking"].Fine; var worn = new int[4]; int gold = 0; for (int v = 0; v < g.Count; v++) { var c = g.Palette[g.Colour[v]]; if (c[3] > 0 && c[3] < 4) worn[c[3]]++; if (c[3] == 0 && c[0] > 235 && c[1] > 175 && c[1] < 195 && c[2] < 70 && g.Pos[v * 3 + 2] < -.5) gold++; }
            Assert.That(worn[1], Is.GreaterThan(60)); Assert.That(worn[2], Is.GreaterThan(60)); Assert.That(worn[3], Is.GreaterThan(30)); Assert.That(gold, Is.GreaterThan(60));
        }

        /// <summary>The jelly folk can be told from one another from behind: each has something of its own sticking in its back.</summary>
        [Test]
        public void JelliesDifferFromBehind()
        {
            foreach (var (id, whose, rgb) in new[] { ("slime", 0, 0xf7f0da), ("slimelet", 0, 0xf1c9a0), ("droplet", 3, 0), ("mimic", 2, 0), ("studen", 0, 0xf39a2e), ("jking", 0, 0xf2b93a) })
            {
                var g = models[id].Fine; int n = 0; for (int v = 0; v < g.Count; v++) { if (g.Pos[v * 3 + 2] > -.25 || g.Pos[v * 3 + 1] < .2) continue; var c = g.Palette[g.Colour[v]]; if (c[3] == whose && (whose > 0 || Math.Abs(c[0] - (rgb >> 16)) < 4 && Math.Abs(c[1] - (rgb >> 8 & 255)) < 4 && Math.Abs(c[2] - (rgb & 255)) < 4)) n++; }
                Assert.That(n, Is.GreaterThan(15), id);
            }
        }

        /// <summary>The paper folk are folded from paper: their trunk, arms and hands have flat sides and sharp creases, and their sheets are printed in the colours of their army.</summary>
        [Test]
        public void ThePaperFolkAreFolded()
        {
            foreach (string id in new[] { "planer", "snipper", "teller", "screener", "clerk" })
            {
                var m = models[id]; var g = m.Fine; var own = new HashSet<int>(); foreach (string n in new[] { "body", "armL", "armR", "elbowL", "elbowR" }) { int b = m.Find(n); if (b >= 0) own.Add(b); }
                int flat = 0, all = 0; var shades = new HashSet<int>();
                for (int k = 0; k + 2 < g.Index.Length; k += 3)
                {
                    int a = g.Index[k], b = g.Index[k + 1], c = g.Index[k + 2]; if (!own.Contains(g.Bone0[a])) continue; all++; double most = 0;
                    for (int e = 0; e < 3; e++) most = Math.Max(most, Math.Max(Math.Abs(g.Normal[a * 3 + e] - g.Normal[b * 3 + e]), Math.Abs(g.Normal[a * 3 + e] - g.Normal[c * 3 + e])));
                    if (most < .02) flat++; int whose = g.Palette[g.Colour[a]][3]; if (whose >= 1 && whose <= 3) shades.Add(whose);
                }
                Assert.That(all, Is.GreaterThan(600), id); Assert.That(flat, Is.GreaterThan(all * .6), id + " is folded"); Assert.That(shades.Count, Is.EqualTo(3), id + " is printed");
            }
        }

        /// <summary>Each of the sweet folk is made of a sweet of his own: no two have the same skin, and the army's colour is on his arms or he has sleeves of sweets.</summary>
        [Test]
        public void EverySweetIsMadeOfItsOwn()
        {
            var skins = new List<byte[]>();
            foreach (string id in new[] { "toffee", "gummer", "pinata", "zefir", "tort" })
            {
                var m = models[id]; var g = m.Fine; var skin = new Dictionary<int, int>(); int arm = m.Find("armL"), sleeve = 0; Assert.That(arm, Is.GreaterThan(0), id);
                for (int v = 0; v < g.Count; v++) { int c = g.Colour[v]; if (g.Palette[c][3] == 4) { int n; skin.TryGetValue(c, out n); skin[c] = n + 1; } else if (g.Bone0[v] == arm) sleeve++; }
                Assert.That(sleeve, Is.GreaterThan(60), id + " has sleeves or stripes"); int top = -1, most = 0; foreach (var q in skin) if (q.Value > most) { most = q.Value; top = q.Key; }
                Assert.That(top, Is.GreaterThanOrEqualTo(0), id); var own = g.Palette[top];
                foreach (var o in skins) Assert.That(Math.Abs(o[0] - own[0]) + Math.Abs(o[1] - own[1]) + Math.Abs(o[2] - own[2]), Is.GreaterThan(15), id);
                skins.Add(own);
            }
        }

        /// <summary>Lizards, dragon men and mushrooms are told apart by their hides: no two of them on foot have the same one.</summary>
        [Test]
        public void EveryLizardAndDrakeHasAHideOfHisOwn()
        {
            foreach (var folk in new[] { new[] { "darter", "chameleon", "varan", "snaketooth", "boa" }, new[] { "scale", "spike", "flamepriest", "firetail" }, new[] { "amanita", "puffball", "bolete", "deathcap", "dizzycap", "tinder" } })
            {
                var hides = new List<byte[]>();
                foreach (string id in folk)
                {
                    var g = models[id].Fine; var n = new int[g.Palette.Length]; for (int v = 0; v < g.Count; v++) if (g.Palette[g.Colour[v]][3] == 4) n[g.Colour[v]]++;
                    int top = 0; for (int i = 1; i < n.Length; i++) if (n[i] > n[top]) top = i; var own = g.Palette[top]; Assert.That(n[top], Is.GreaterThan(200), id);
                    foreach (var o in hides) Assert.That(Math.Abs(o[0] - own[0]) + Math.Abs(o[1] - own[1]) + Math.Abs(o[2] - own[2]), Is.GreaterThan(60), id);
                    hides.Add(own);
                }
            }
        }

        /// <summary>The colossus wears a cloak of his army with a golden pillar on it: it hangs behind the cuirass and swings on a bone of its own.</summary>
        [Test]
        public void TheColossusWearsACloak()
        {
            var m = models["colossus"]; int cape = m.Find("cape"); Assert.That(cape, Is.GreaterThan(0)); var g = m.Fine; int cloth = 0, gold = 0;
            for (int v = 0; v < g.Count; v++) { if (g.Bone0[v] != cape) continue; var c = g.Palette[g.Colour[v]]; Assert.That(g.Pos[v * 3 + 2], Is.LessThan(-.1f), "behind him"); if (c[3] == 1) cloth++; else if (c[3] == 0 && c[0] > 235 && c[1] > 190 && c[2] < 90) gold++; }
            Assert.That(cloth, Is.GreaterThan(60)); Assert.That(gold, Is.GreaterThan(30));
        }

        /// <summary>No plain backs: the alpha's claws, the bear's paw, the angler's woven coat and the crystal folk's cut cloth are seen from behind.</summary>
        [Test]
        public void BacksCarrySignsAndPatterns()
        {
            foreach (string id in new[] { "alpha", "bear", "angler", "shard", "druse", "prism", "diamond", "whirl", "chimer", "genie" })
            {
                var g = models[id].Fine; int n = 0, body = models[id].Find("body"), cape = models[id].Find("cape"); var shades = new HashSet<int>();
                for (int v = 0; v < g.Count; v++) { if (g.Pos[v * 3 + 2] > -.05 || g.Bone0[v] != body && g.Bone0[v] != cape) continue; int whose = g.Palette[g.Colour[v]][3]; if (whose < 1 || whose > 3) continue; shades.Add(whose); n++; }
                Assert.That(n, Is.GreaterThan(40), id); Assert.That(shades.Count, Is.GreaterThan(1), id);
            }
        }

        /// <summary>The camera looks down on a throng, so that heads are most of what is seen: hats, hoods, the trim of helmets or a ribbon round the brow tell whose man he is.</summary>
        [Test]
        public void HeadsTellWhoseTheyAre()
        {
            var ids = "archer lumber shield miner thunder winch clock huckster lender trapper sharper headhunter reaper necro headsman dawn weaver cloudmaid storm zarnica gustlash hawkeye ranger luna siren icewitch enchant whisper were werewolf alpha bouncer troll brute goblin genie walker bones titan comet starspin pixie gatekeeper owl sunpriest flamepriest kindler prism spire shard diamond icegolem burdock pendulum tidepriest snaketooth hooker harpy triton varan skeleton".Split(' '); var bad = new List<string>();
            foreach (string id in ids) foreach (bool far in new[] { false, true })
            {
                var q = ModelData.Read(File.ReadAllBytes(TestFiles.PathOf("Resources/BattleSim/models/" + id + ".bytes"))); var m = far ? q.Plain : q.Fine; int head = q.Find("headB"); double all = 0, army = 0;
                for (int i = 0; i < m.Index.Length; i += 3)
                {
                    int a = m.Index[i], b = m.Index[i + 1], c = m.Index[i + 2]; if (m.Bone0[a] != head && (q.Find("hat") < 0 || m.Bone0[a] != q.Find("hat"))) continue; double P(int v, int e) => m.Pos[v * 3 + e];
                    double ux = P(b, 0) - P(a, 0), uy = P(b, 1) - P(a, 1), uz = P(b, 2) - P(a, 2), wx = P(c, 0) - P(a, 0), wy = P(c, 1) - P(a, 1), wz = P(c, 2) - P(a, 2), nx = uy * wz - uz * wy, ny = uz * wx - ux * wz, nz = ux * wy - uy * wx, size = Math.Sqrt(nx * nx + ny * ny + nz * nz);
                    all += size; int whose = m.Palette[m.Colour[a]][3]; if (whose > 0 && whose < 4) army += size;
                }
                if (army < all * (far ? .03 : .04)) bad.Add($"{id}{(far ? " from afar" : "")}: {army / all:0.000}");
            }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>No closed part of a fighter, be it a head or a bolt of lightning, is turned inside out: it would be lit from the wrong side.</summary>
        [Test]
        public void NoPartIsInsideOut()
        {
            foreach (var kv in models)
            {
                var q = kv.Value.Fine; var spots = new Dictionary<(int, int, int, int), int>(); var at = new int[q.Count]; for (int v = 0; v < q.Count; v++) { var k = ((int)Math.Round(q.Pos[v * 3] * 2000), (int)Math.Round(q.Pos[v * 3 + 1] * 2000), (int)Math.Round(q.Pos[v * 3 + 2] * 2000), (int)q.Bone0[v]); if (!spots.TryGetValue(k, out at[v])) spots[k] = at[v] = spots.Count; }
                var root = Enumerable.Range(0, spots.Count).ToArray(); int Top(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; } for (int t = 0; t < q.Index.Length; t += 3) for (int j = 1; j < 3; j++) root[Top(at[q.Index[t + j]])] = Top(at[q.Index[t]]);
                var parts = new Dictionary<int, List<int>>(); for (int t = 0; t < q.Index.Length; t += 3) { int r = Top(at[q.Index[t]]); if (!parts.TryGetValue(r, out var l)) parts[r] = l = new List<int>(); l.Add(t); }
                foreach (var l in parts.Values)
                {
                    var edges = new Dictionary<(int, int), int>(); double[] lo = { 99, 99, 99 }, hi = { -99, -99, -99 }; foreach (int t in l) for (int j = 0; j < 3 && at[q.Index[t]] != at[q.Index[t + 1]] && at[q.Index[t + 1]] != at[q.Index[t + 2]] && at[q.Index[t]] != at[q.Index[t + 2]]; j++) { int v = q.Index[t + j], a = at[v], b = at[q.Index[t + (j + 1) % 3]]; var e = (Math.Min(a, b), Math.Max(a, b)); edges.TryGetValue(e, out int n); edges[e] = n + 1; for (int c = 0; c < 3; c++) { lo[c] = Math.Min(lo[c], q.Pos[v * 3 + c]); hi[c] = Math.Max(hi[c], q.Pos[v * 3 + c]); } }
                    if (edges.Values.Any(n => n != 2) || Enumerable.Range(0, 3).Max(c => hi[c] - lo[c]) < .08) continue;
                    double vol = 0; foreach (int t in l) { double P(int j, int c) => q.Pos[q.Index[t + j] * 3 + c] - lo[c]; vol += (P(0, 0) * (P(1, 1) * P(2, 2) - P(1, 2) * P(2, 1)) - P(0, 1) * (P(1, 0) * P(2, 2) - P(1, 2) * P(2, 0)) + P(0, 2) * (P(1, 0) * P(2, 1) - P(1, 1) * P(2, 0))) / 6; }
                    Assert.That(vol, Is.GreaterThan(-.02 * (hi[0] - lo[0]) * (hi[1] - lo[1]) * (hi[2] - lo[2]) - 1e-7), $"{kv.Key} {kv.Value.Bones[q.Bone0[q.Index[l[0]]]].Name}");
                }
            }
        }

        /// <summary>Seen from four sides and from above, the figure for a crowd shows the same colours at the same places as the fine one: no skull through a helmet, no hem sunk into the cloth.</summary>
        [Test]
        public void TheCrowdFigureShowsTheSameColours()
        {
            const int wide = 60, high = 60; double sum = 0; int count = 0;
            foreach (var kv in models)
            {
                ModelData.Mesh g = kv.Value.Fine; double lo = 99, hi = -99, r = 0; for (int v = 0; v < g.Count; v++) { lo = Math.Min(lo, g.Pos[v * 3 + 1]); hi = Math.Max(hi, g.Pos[v * 3 + 1]); r = Math.Max(r, Math.Max(Math.Abs(g.Pos[v * 3]), Math.Abs(g.Pos[v * 3 + 2]))); }
                int[] Seen(ModelData.Mesh q, int side)
                {
                    var near = Enumerable.Repeat(-99.0, wide * high).ToArray(); var look = Enumerable.Repeat(-1, wide * high).ToArray(); double c = Math.Cos(side * Math.PI / 2 + .3), s = Math.Sin(side * Math.PI / 2 + .3); double x(int v) => (q.Pos[v * 3] * c - q.Pos[v * 3 + 2] * s + r * 1.3) / (r * 2.6) * wide; double back(int v) => q.Pos[v * 3] * s + q.Pos[v * 3 + 2] * c; double y(int v) => side < 4 ? (q.Pos[v * 3 + 1] - lo) / (hi - lo) * high : (r * 1.3 - back(v)) / (r * 2.6) * high; double z(int v) => side < 4 ? back(v) : q.Pos[v * 3 + 1];
                    for (int t = 0; t < q.Index.Length; t += 3)
                    {
                        int i = q.Index[t], j = q.Index[t + 1], k = q.Index[t + 2]; double ax = x(i), ay = y(i), bx = x(j), by = y(j), cx = x(k), cy = y(k), d = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay); if (Math.Abs(d) < 1e-9) continue;
                        for (int v = Math.Max(0, (int)Math.Floor(Math.Min(ay, Math.Min(by, cy)) - .5)); v < high && v + .5 <= Math.Max(ay, Math.Max(by, cy)); v++) for (int u = Math.Max(0, (int)Math.Floor(Math.Min(ax, Math.Min(bx, cx)) - .5)); u < wide && u + .5 <= Math.Max(ax, Math.Max(bx, cx)); u++)
                            { double px = u + .5 - ax, py = v + .5 - ay, e = (px * (cy - ay) - (cx - ax) * py) / d, f = ((bx - ax) * py - px * (by - ay)) / d; if (e < 0 || f < 0 || e + f > 1) continue; double w = z(i) * (1 - e - f) + z(j) * e + z(k) * f; if (w > near[v * wide + u]) { near[v * wide + u] = w; look[v * wide + u] = q.Colour[i]; } }
                    }
                    return look;
                }
                int same = 0, all = 0; for (int side = 0; side < 5; side++) { int[] a = Seen(g, side), b = Seen(kv.Value.Plain, side); for (int i = 0; i < a.Length; i++) { if (a[i] < 0 && b[i] < 0) continue; all++; if (a[i] < 0 || b[i] < 0) continue; var p = g.Palette[a[i]]; var q = kv.Value.Plain.Palette[b[i]]; if (Math.Abs(p[0] - q[0]) + Math.Abs(p[1] - q[1]) + Math.Abs(p[2] - q[2]) < 90) same++; } }
                double share = same / (double)all; sum += share; count++; TestContext.WriteLine($"{share:0.000} {kv.Key}"); Assert.That(share, Is.GreaterThan(.62), kv.Key);
            }
            Assert.That(sum / count, Is.GreaterThan(.89));
        }

        /// <summary>The figure for a crowd is the fine one with fewer corners: as tall and as wide, moved by the same bones, with the same colours, and it has kept its eyes.</summary>
        [Test]
        public void TheCrowdFigureIsTheFineOneMadeLighter()
        {
            foreach (var (id, m) in models.Select(q => (q.Key, q.Value)))
            {
                ModelData.Mesh g = m.Fine, f = m.Plain; Assert.That(f.Index.Length, Is.LessThan(g.Index.Length * .6), id);
                for (int a = 0; a < 3; a++) foreach (int side in new[] { -1, 1 }) { double End(ModelData.Mesh q) { double e = -99; for (int v = 0; v < q.Count; v++) e = Math.Max(e, side * q.Pos[v * 3 + a]); return e; } Assert.That(End(f), Is.EqualTo(End(g)).Within(.2), $"{id} {a} {side}"); }
                var own = new Dictionary<int, double[]>(); for (int v = 0; v < g.Count; v++) { int b = g.Bone0[v]; if (!own.TryGetValue(b, out var e)) own[b] = e = new[] { 99.0, 99, 99, -99, -99, -99 }; for (int a = 0; a < 3; a++) { e[a] = Math.Min(e[a], g.Pos[v * 3 + a]); e[a + 3] = Math.Max(e[a + 3], g.Pos[v * 3 + a]); } }
                var astray = new HashSet<(float, float, float)>(); for (int v = 0; v < f.Count; v++) { Assert.That(own.TryGetValue(f.Bone0[v], out var e), id); if (Enumerable.Range(0, 3).Any(a => f.Pos[v * 3 + a] < e[a] - .06 || f.Pos[v * 3 + a] > e[a + 3] + .06)) astray.Add((f.Pos[v * 3], f.Pos[v * 3 + 1], f.Pos[v * 3 + 2])); }
                Assert.That(astray.Count, Is.LessThan(7), id + ": corners held by a bone of somewhere else");
                foreach (string bone in new[] { "eyes", "gazeL", "gazeR" }) { int b = m.Find(bone); if (b >= 0 && g.Bone0.Take(g.Count).Count(q => q == b) > 8) Assert.That(f.Bone0.Take(f.Count).Count(q => q == b), Is.GreaterThan(2), $"{id} {bone}"); }
                var known = new HashSet<(int, int, int, int, int)>(g.Palette.Select(c => ((int)c[0], (int)c[1], (int)c[2], (int)c[3], (int)c[4]))); foreach (var c in f.Palette) Assert.That(known.Contains((c[0], c[1], c[2], c[3], c[4])), id);
            }
        }

        /// <summary>However a rider leans, strikes or is shaken, his boots stay by the stirrups on either side of the horse.</summary>
        [Test]
        public void BootsStayInTheStirrups()
        {
            foreach (string id in new[] { "rider", "steppe" })
            {
                var m = models[id]; int l = m.Find("heelL"), r = m.Find("heelR"), seat = m.Find("rider"); var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 8)); for (int i = 0; i < 3; i++) b.Add(new Placement("brawler", 1, i * 1.5 - 1.5, -6)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == id); var q = new FighterMotion(m, id, 3) { Race = f.Def.Race }; double most = 0, moved = 0;
                for (int n = 0; n < 480 && !b.Over && !f.Dead; n++) { b.Tick(); q.Step(f, Battle.Step, false); double lean = q.Bones[seat].RX; most = Math.Max(most, Math.Abs(lean)); moved = Math.Max(moved, Math.Abs(q.Bones[l].RX)); if (f.Rear <= 0) { Assert.That(Math.Abs(lean + q.Bones[l].RX), Is.LessThan(.3), id + " " + n); Assert.That(Math.Abs(lean + q.Bones[r].RX), Is.LessThan(.3), id + " " + n); } Assert.That(q.Bones[l].RZ, Is.GreaterThanOrEqualTo(-1e-3f)); Assert.That(q.Bones[r].RZ, Is.LessThanOrEqualTo(1e-3f)); }
                Assert.That(most, Is.GreaterThan(.1), id); Assert.That(moved, Is.GreaterThan(.1), id);
            }
        }

        /// <summary>In a crowd a fighter is drawn by his simpler model: his clothes keep their pattern, so nothing changes on him as the eye comes nearer.</summary>
        [Test]
        public void TheCrowdWearsTheSamePatterns()
        {
            double Woven(ModelData m, ModelData.Mesh g, string bone)
            {
                double all = 0, woven = 0; for (int i = 0; i < g.Index.Length; i += 3)
                {
                    int a = g.Index[i], b = g.Index[i + 1], c = g.Index[i + 2], whose = g.Palette[g.Colour[a]][3]; if (whose < 1 || whose > 3 || m.Bones[g.Bone0[a]].Name != bone) continue;
                    double ux = g.Pos[b * 3] - g.Pos[a * 3], uy = g.Pos[b * 3 + 1] - g.Pos[a * 3 + 1], uz = g.Pos[b * 3 + 2] - g.Pos[a * 3 + 2], vx = g.Pos[c * 3] - g.Pos[a * 3], vy = g.Pos[c * 3 + 1] - g.Pos[a * 3 + 1], vz = g.Pos[c * 3 + 2] - g.Pos[a * 3 + 2];
                    double nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, area = Math.Sqrt(nx * nx + ny * ny + nz * nz); all += area; if (whose > 1) woven += area;
                }
                return woven / all;
            }
            foreach (string id in new[] { "netter", "shaman", "storm", "chief", "bomber", "snaketooth", "duelist", "burdock", "harpist", "dawn", "sunpriest", "rider", "griffin", "queen", "spear", "brawler" })
            {
                var m = models[id]; double near = Woven(m, m.Fine, "body"), far = Woven(m, m.Plain, "body"); Assert.That(far, Is.EqualTo(near).Within(.2), id); Assert.That(far, Is.GreaterThan(near * .5), id);
            }
        }

        /// <summary>Wings of skin, panes and fins are a film the sun comes through (kind 7); feathers and bodies are not, and in the scenery, where 7 is something else, a film is plain.</summary>
        [Test]
        public void WingsAreThin()
        {
            int Films(string id) { var g = models[id].Fine; int n = 0; for (int i = 0; i < g.Count; i++) if (g.Palette[g.Colour[i]][4] == 7) n++; return n; }
            foreach (string id in new[] { "dragon", "drakeling", "imp", "enchant", "pixie", "wasp", "cicada", "scale", "siren", "triton", "sunflower", "gardener", "ranger" }) Assert.That(Films(id), Is.GreaterThan(60), id); foreach (string id in new[] { "griffin", "harpy", "knight", "horse" }) if (models.ContainsKey(id)) Assert.That(Films(id), Is.Zero, id);
            var s = new Shape(); s.Add(models["wasp"].Fine, 0, 0, 0, 0, 1); Assert.That(s.Kind.Count(k => k % 16 == 7), Is.Zero);
        }

        /// <summary>No limb and no weapon is suddenly somewhere else: what was still does not leap in one step and stand still again in the next.</summary>
        [Test]
        public void NothingLeapsInOneStep()
        {
            var bad = new List<string>(); foreach (string id in new[] { "winch", "miner", "scale", "nettle", "alpha", "bouncer", "sunflower", "mammoth", "zefir", "ginger", "jking", "druse" })
            {
                var m = models[id]; var b = new Battle(data, 5); for (int i = 0; i < 2; i++) b.Add(new Placement(id, 0, i * 1.5, 3)); for (int i = 0; i < 4; i++) b.Add(new Placement("brawler", 1, i * 1.2 - 1.8, -2)); b.Add(new Placement("archer", 1, 0, -5)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == id); var q = new FighterMotion(m, id, 3) { Race = f.Def.Race };
                var bones = new[] { "headB", "headP", "elbowL", "elbowR", "wristR", "kneeL", "kneeR", "wingL", "wingR" }.Select(n => m.Find(n)).Where(n => n >= 0).ToArray(); int w = m.Find("wristR"), leaps = 0; var seen = new List<double[]>(); string how = "";
                for (int n = 0; n < 720 && !b.Over && !f.Dead; n++)
                {
                    b.Tick(); q.Step(f, Battle.Step); var at = Places(m, q); seen.Add(bones.SelectMany(j => { double l = j == w ? .8 : 0; var a = at[j]; return new[] { a[3] + (a[2] - a[1]) * l, a[7] + (a[6] - a[5]) * l, a[11] + (a[10] - a[9]) * l }; }).ToArray()); if (seen.Count > 4) seen.RemoveAt(0); if (seen.Count < 4) continue;
                    for (int j = 0; j < bones.Length; j++) { double Far(int u) { double x = seen[u + 1][j * 3] - seen[u][j * 3], y = seen[u + 1][j * 3 + 1] - seen[u][j * 3 + 1], z = seen[u + 1][j * 3 + 2] - seen[u][j * 3 + 2]; return Math.Sqrt(x * x + y * y + z * z) * m.Scale; } double d = Far(1); if (d > (bones[j] == w ? .7 : .3) && d > 2.6 * Math.Max(Far(0), Far(2))) { leaps++; how += $" {m.Bones[bones[j]].Name} {d:0.0} at {n}"; } }
                }
                if (leaps > 1) bad.Add(id + how);
            }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>He who sees a foe behind him turns round: he is not turned in one step, and it does not take him long.</summary>
        [Test]
        public void NobodyIsTurnedRoundInOneStep()
        {
            foreach (var id in new[] { "brawler", "winch", "horse", "kraken" }.Where(k => models.ContainsKey(k)))
            {
                var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 2)); b.Add(new Placement("brute", 1, 0, -9)); b.Tick(); var f = b.Fighters.First(u => u.Def.Id == id); var q = new FighterMotion(models[id], id, 3); double was = q.Facing(f, Battle.Step, false, 0, 0), most = 0; double Apart(double x, double y) => Math.Abs(Math.Atan2(Math.Sin(x - y), Math.Cos(x - y)));
                Assert.That(was, Is.EqualTo(f.Face)); f.Face += 3; int n = 0; for (; n < 60; n++) { double a = q.Facing(f, Battle.Step, false, 0, 0); most = Math.Max(most, Apart(a, was)); was = a; if (Apart(a, f.Face) < 1e-6) break; }
                Assert.That(most, Is.LessThan(.25), id + " in one step"); Assert.That(n, Is.InRange(8, 24), id + " in all");
            }
        }

        /// <summary>The orc who throws his own people lifts the friend over his head first: nobody is seen to leap from the ground into the air.</summary>
        [Test]
        public void TheThrownFriendIsLiftedFirst()
        {
            var b = new Battle(data, 5); b.Add(new Placement("heaver", 0, 0, 4)); b.Add(new Placement("brawler", 0, 1.1, 4.6)); b.Add(new Placement("archer", 1, 0, -5)); b.Add(new Placement("archer", 1, 1.5, -5)); b.Tick();
            var who = b.Fighters.First(f => f.Def.Id == "brawler"); var orc = b.Fighters.First(f => f.Def.Id == "heaver"); var q = new FighterMotion(models["brawler"], "brawler", 3); var o = new FighterMotion(models["heaver"], "heaver", 4);
            double far = 0, near = 99, px = double.NaN, py = 0, pz = 0, arms = 9; double lean = 0, tips = 0; bool after = false; int flown = 0, arm = models["heaver"].Find("armL"), elbow = models["heaver"].Find("elbowL");
            for (int n = 0; n < 480 && !b.Over && !who.Dead; n++)
            {
                b.Tick(); q.Step(who, Battle.Step); o.Step(orc, Battle.Step); var r = q.Bones[models["brawler"].Find("root")]; double k = models["brawler"].Scale, c = Math.Cos(who.Face), s = Math.Sin(who.Face);
                double x = who.X + (r.X * c + r.Z * s) * k, y = who.Y + r.Y * k, z = who.Z + (r.Z * c - r.X * s) * k; bool up = who.Arc != null; if (up) { flown++; if (!double.IsNaN(px)) far = Math.Max(far, Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py) + (z - pz) * (z - pz))); }
                if (up && who.Arc.Time > .22 && who.Arc.Time < .27) { near = Math.Min(near, Math.Sqrt((x - orc.X) * (x - orc.X) + (z - orc.Z) * (z - orc.Z))); Assert.That(y, Is.GreaterThan(2).And.LessThan(3)); arms = Math.Min(arms, o.Bones[arm].RX + o.Bones[elbow].RX); }
                if (up) after = true; if (after) tips = Math.Max(tips, Math.Abs(r.RX - lean)); lean = r.RX;
                px = x; py = y; pz = z;
            }
            Assert.That(flown, Is.GreaterThan(20), "he is thrown"); Assert.That(tips, Is.LessThan(.35), "he gets up, he is not stood up in one step"); Assert.That(far, Is.LessThan(.55), "how far he is carried in one step"); Assert.That(near, Is.LessThan(1.3), "over the orc"); Assert.That(arms, Is.LessThan(-2.6), "in both hands");
        }

        /// <summary>Somebody has had a bite of the gingerbread giant's head: light crumb on one side of it, and the dough is gone there.</summary>
        [Test]
        public void TheGingerbreadGiantIsBitten()
        {
            var m = models["ginger"]; int head = m.Find("headB"), crumb; double left, right;
            foreach (var mesh in new[] { m.Fine, m.Plain })
            {
                crumb = 0; left = right = 0;
                for (int v = 0; v < mesh.Count; v++)
                {
                    if (mesh.Bone0[v] != head) continue; var c = mesh.Palette[mesh.Colour[v]]; double x = mesh.Pos[v * 3], y = mesh.Pos[v * 3 + 1]; if (c[0] > 200 && c[1] > 160 && c[1] < 205 && c[2] > 90 && c[2] < 150) { crumb++; Assert.That(x, Is.LessThan(0)); }
                    if (c[3] == 4) { left = Math.Max(left, y - x); right = Math.Max(right, y + x); }
                }
                if (mesh == m.Fine) Assert.That(crumb, Is.GreaterThan(8)); Assert.That(left, Is.LessThan(right - .05), left + " " + right);
            }
        }

        /// <summary>Pupils and brows lie on the face: none of them hangs in the air before it.</summary>
        [Test]
        public void PupilsAndBrowsLieOnTheFace()
        {
            foreach (var q in models) foreach (string name in new[] { "googL", "googR", "gazeL", "gazeR", "browL", "browR" })
            {
                var m = q.Value.Fine; int b = q.Value.Find(name); if (b < 0) continue; double least = 9; var mine = Enumerable.Range(0, m.Count).Where(v => m.Bone0[v] == b).ToList(); if (mine.Count == 0) continue;
                for (int v = 0; v < m.Count && least > .045; v++) { string on = q.Value.Bones[m.Bone0[v]].Name; if (on.StartsWith("goog") || on.StartsWith("gaze") || on.StartsWith("brow")) continue; foreach (int u in mine) { double x = m.Pos[v * 3] - m.Pos[u * 3], y = m.Pos[v * 3 + 1] - m.Pos[u * 3 + 1], z = m.Pos[v * 3 + 2] - m.Pos[u * 3 + 2]; least = Math.Min(least, Math.Sqrt(x * x + y * y + z * z)); } }
                Assert.That(least, Is.LessThan(.046), q.Key + " " + name);
            }
        }

        /// <summary>Goblins, orcs and demons have blotched skins on head and arms; the colossus wears shining bronze up to the neck.</summary>
        [Test]
        public void SkinsAreBlotchedAndBronzeCoversTheChest()
        {
            foreach (string id in new[] { "goblin", "sharper", "huckster", "brute", "axer", "imp", "kindler" })
            {
                var m = models[id].Fine; int head = models[id].Find("headB"); var n = new Dictionary<int, int>();
                for (int v = 0; v < m.Count; v++) if (m.Bone0[v] == head && m.Palette[m.Colour[v]][3] == 4) { int c = m.Colour[v]; n.TryGetValue(c, out int k); n[c] = k + 1; }
                Assert.That(n.Values.Count(k => k >= 12), Is.GreaterThanOrEqualTo(2), id);
            }
            {
                var m = models["colossus"].Fine; int body = models["colossus"].Find("body"); double lo = 9, hi = -9;
                for (int v = 0; v < m.Count; v++) if (m.Bone0[v] == body && m.Palette[m.Colour[v]][4] % 16 == 1 && m.Palette[m.Colour[v]][0] > m.Palette[m.Colour[v]][2] * 2) { lo = Math.Min(lo, m.Pos[v * 3 + 1]); hi = Math.Max(hi, m.Pos[v * 3 + 1]); }
                Assert.That(hi - lo, Is.GreaterThan(.8));
            }
        }

        /// <summary>Tails of lizards, dragon men and the griffin are patterned, each in two shades at least.</summary>
        [Test]
        public void TailsArePatterned()
        {
            foreach (string id in new[] { "darter", "chameleon", "varan", "snaketooth", "scale", "flamepriest", "firetail", "spike", "griffin" })
            {
                var m = models[id].Fine; int a = models[id].Find("tl0"), b = models[id].Find("tl1"); var n = new Dictionary<int, int>();
                for (int v = 0; v < m.Count; v++) if (m.Bone0[v] == a || m.Bone0[v] == b) { int c = m.Colour[v]; n.TryGetValue(c, out int k); n[c] = k + 1; }
                Assert.That(n.Values.Count(k => k >= 16), Is.GreaterThanOrEqualTo(2), id);
            }
        }

        /// <summary>People waiting for the battle each do what suits their trade: smoothly, with their feet on the ground, a leg up now and then.</summary>
        [Test]
        public void PeopleWaitAfterTheirTrade()
        {
            foreach (string id in new[] { "knight", "headsman", "goblin", "miner", "clerk", "brute", "hurler", "bouncer", "colossus", "ginger", "shield", "bomber", "hammer", "healer", "banner", "secondhand", "alpha", "were", "drummer", "gummer", "amanita", "imp", "huckster", "titan", "dancer", "tort" })
            {
                var m = models[id]; var mo = new FighterMotion(m, id, 3) { Race = data.Unit(id).Race }; int hb = m.Find("headB"), al = m.Find("armL"), bo = m.Find("body"); var feet = Enumerable.Range(0, m.Fine.Count).Where(v => { string n = m.Bones[m.Fine.Bone0[v]].Name; return n == "footL" || n == "footR" || n == "kneeL" || n == "kneeR"; }).ToArray();
                mo.Step(null, 1 / 60.0); var rest = Places(m, mo, true).Select(Inverse).ToArray(); var was = new float[m.Bones.Length * 3]; double quick = 0, sunk = 0, hang = 0; string what = "", how = ""; var hand = new double[6]; double dart = 0; float least = 9, most = -9;
                for (int t = 0; t < 60 * 90; t++)
                {
                    mo.Step(null, 1 / 60.0); foreach (int i in new[] { hb, bo, m.Find("legL"), m.Find("legR"), m.Find("kneeL"), m.Find("kneeR") }) { var p = mo.Bones[i]; for (int j = 0; j < 3; j++) { float a = j == 0 ? p.RX : j == 1 ? p.RY : p.RZ; if (t > 1) { double d = Math.Abs(Math.IEEERemainder(a - was[i * 3 + j], Math.PI * 2)); if (d > quick) { quick = d; what = m.Bones[i].Name + j + "@" + t / 60; } } was[i * 3 + j] = a; } }
                    least = Math.Min(least, mo.Bones[hb].RX); most = Math.Max(most, mo.Bones[hb].RX); var at = Places(m, mo); foreach (string arm in new[] { "elbowL", "elbowR" }) { var e = at[m.Find(arm)]; int o = arm == "elbowL" ? 0 : 3; double d = 0; for (int j = 0; j < 3; j++) { double a = e[j * 4 + 1] * -.28 + e[j * 4 + 3]; d += (a - hand[o + j]) * (a - hand[o + j]); hand[o + j] = a; } if (t > 1 && Math.Sqrt(d) > dart) { dart = Math.Sqrt(d); how = arm + "@" + t / 60; } } if (t % 6 != 0) continue; double low = 9;
                    var go = new double[at.Length][]; foreach (int v in feet) { int n = m.Fine.Bone0[v]; var q = go[n] = go[n] ?? Mul(at[n], rest[n]); low = Math.Min(low, q[4] * m.Fine.Pos[v * 3] + q[5] * m.Fine.Pos[v * 3 + 1] + q[6] * m.Fine.Pos[v * 3 + 2] + q[7]); }
                    sunk = Math.Min(sunk, low); hang = Math.Max(hang, low);
                }
                Assert.That(quick, Is.LessThan(.33), id + " " + what); Assert.That(dart, Is.LessThan(.33), id + " " + how); Assert.That(sunk, Is.GreaterThan(-.06), id); Assert.That(hang, Is.LessThan(.13), id); Assert.That(most - least, Is.GreaterThan(.05), id);
            }
        }

        /// <summary>Beasts waiting for the battle do not stand like posts: each does several things of its own kind, smoothly, and stands on the ground all the while.</summary>
        [Test]
        public void BeastsHaveTheirHabits()
        {
            double worst = 0; string who = "";
            foreach (string id in new[] { "hound", "rider", "steppe", "stag", "beast", "mammoth", "basilisk", "griffin", "dragon", "drakeling", "ant", "beetle", "queen", "cicada", "sprayer", "wasp", "mosquito", "kraken", "sandworm", "slime", "jking", "studen" })
            {
                var m = models[id]; var mo = new FighterMotion(m, id, 3) { Race = data.Unit(id).Race }; mo.Step(null, 1 / 60.0); int h = m.Find("headP"); bool hoofs = m.Find("shin0") >= 0; var was = new float[m.Bones.Length * 3]; double low = 0, high = 0, sunk = 0, hang = 0, lids = 1; string deep = ""; var least = new float[m.Bones.Length * 4]; var most = new float[m.Bones.Length * 4]; var feet = Enumerable.Range(0, 4).Select(i => Enumerable.Range(0, m.Fine.Count).Where(v => m.Fine.Bone0[v] == m.Find("shin" + i)).ToArray()).ToArray(); var rest = Places(m, mo, true); var back = Enumerable.Range(0, 4).Select(i => hoofs ? Inverse(rest[m.Find("shin" + i)]) : null).ToArray();
                for (int t = 0; t < 60 * 100; t++)
                {
                    mo.Step(null, 1 / 60.0); var head = mo.Bones[h]; low = Math.Min(low, head.RX); for (int i = 0; i < mo.Bones.Length; i++) { var p = mo.Bones[i]; for (int j = 0; j < 4; j++) { float a = j == 0 ? p.RX : j == 1 ? p.RY : j == 2 ? p.RZ : p.SY * 3; if (t < 2 || a < least[i * 4 + j]) least[i * 4 + j] = a; if (t < 2 || a > most[i * 4 + j]) most[i * 4 + j] = a; } } high = Math.Max(high, head.RX); lids = Math.Min(lids, mo.Open);
                    for (int i = 0; i < mo.Bones.Length; i++)
                    {
                        var p = mo.Bones[i]; string n = m.Bones[i].Name; if (n.StartsWith("wing") || n.StartsWith("goog") || n.StartsWith("gaze")) continue; double d = Math.Max(Math.Abs(p.RX - was[i * 3]), Math.Max(Math.Abs(p.RY - was[i * 3 + 1]), Math.Abs(p.RZ - was[i * 3 + 2])));
                        if (t > 0 && d > worst) { worst = d; who = id + " " + n + " at " + t; } was[i * 3] = p.RX; was[i * 3 + 1] = p.RY; was[i * 3 + 2] = p.RZ;
                    }
                    if (!hoofs || t % 12 != 0) continue;
                    var at = Places(m, mo); int stands = 0; for (int i = 0; i < 4; i++) { int b = m.Find("shin" + i); var c = Mul(at[b], back[i]); double y = feet[i].Min(v => c[4] * m.Fine.Pos[v * 3] + c[5] * m.Fine.Pos[v * 3 + 1] + c[6] * m.Fine.Pos[v * 3 + 2] + c[7]); if (y < sunk) { sunk = y; deep = i + " at " + t; } if (y < .09 * m.Scale) stands++; } hang = Math.Max(hang, 4 - stands);
                }
                int lively = Enumerable.Range(0, least.Length).Count(i => most[i] - least[i] > .3); TestContext.WriteLine($"{id}: head {low:0.00}..{high:0.00}, eyes {lids:0.00}, feet {sunk:0.00} ({deep}), {hang} in the air, {lively} move");
                Assert.That(sunk, Is.GreaterThan(-.2), id + " stands on the ground " + deep); Assert.That(hang, Is.LessThan(2), id + " does not float"); Assert.That(lively, Is.GreaterThan(2), id + " has something to do");
            }
            TestContext.WriteLine($"largest turn in a frame {worst:0.00} ({who})"); Assert.That(worst, Is.LessThan(.33), who);
        }

        /// <summary>A houndsman's hounds wait before him on the placing screen, just where the battle will let them off; none stands in another man.</summary>
        [Test]
        public void HoundsWaitBeforeTheirMaster()
        {
            var was = Battle.Map; try
            {
                Battle.Map = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json"))["island"];
                var army = new List<Placement> { new Placement("houndsman", 0, 0, 6), new Placement("knight", 0, 4, 6), new Placement("houndsman", 1, 2, -6), new Placement("brawler", 1, 2, -5.3) }; var dogs = Lineup.Packs(army, data);
                Assert.That(dogs.Count(d => d.Team == 0), Is.EqualTo(3)); Assert.That(dogs.Count(d => d.Team == 1), Is.EqualTo(2), "the brawler stands where the third would");
                var b = new Battle(data, 5); foreach (var p in army) b.Add(p); b.Tick(); foreach (var d in dogs) Assert.That(b.Fighters.Any(f => f.Def.Id == "hound" && f.Team == d.Team && Math.Abs(f.X - d.X) + Math.Abs(f.Z - d.Z) < .3), d.X + " " + d.Z);
            }
            finally { Battle.Map = was; }
        }

        /// <summary>Beasts rejoice after their own kind: no two of them move alike, none sinks into the ground while rolling or leaping, and a dog howls at the sky.</summary>
        [Test]
        public void NothingLargeIsLeftBare() // what is broad and seen from the front carries a drawing: shields, drums, breastplates, aprons, a mirror
        {
            foreach (var (id, bone, lo, hi, hues) in new[] { ("duelist", "armL", -9.0, 9.0, 6), ("drummer", "body", .6, 1.4, 6), ("colossus", "body", .95, 1.8, 4), ("titan", "body", .6, 1.5, 4), ("bee", "body", .7, 1.35, 6), ("falcon", "body", .7, 1.35, 5), ("houndsman", "body", .7, 1.35, 5), ("smith", "body", .3, 1.1, 6), ("hammer", "body", .7, 1.35, 4), ("iron", "body", .5, 1.1, 4), ("owl", "body", .8, 1.3, 4), ("weaver", "hook", -9, 9, 4) })
            {
                var m = models[id]; int b = m.Find(bone); var seen = new HashSet<int>(); Assert.That(b, Is.GreaterThanOrEqualTo(0), id);
                for (int v = 0; v < m.Fine.Count; v++) if (m.Fine.Bone0[v] == b && m.Fine.Pos[v * 3 + 1] > lo && m.Fine.Pos[v * 3 + 1] < hi && (bone != "body" || m.Fine.Pos[v * 3 + 2] > .1)) { var p = m.Fine.Palette[m.Fine.Colour[v]]; seen.Add(p[0] >> 4 << 8 | p[1] >> 4 << 4 | p[2] >> 4); }
                TestContext.WriteLine($"{id}: {seen.Count}"); Assert.That(seen.Count, Is.GreaterThanOrEqualTo(hues), id + ": bare from the front");
            }
        }

        [Test]
        public void GreatBeastsAreShaggyFromBehind() // the player sees his own army from there
        {
            foreach (string id in new[] { "mammoth", "beast" })
            {
                var m = models[id]; int b = m.Find("body"), army = 0; double low = 9; var hair = new HashSet<int>(); for (int v = 0; v < m.Fine.Count; v++) low = Math.Min(low, m.Fine.Bone0[v] == b ? m.Fine.Pos[v * 3 + 2] : 9);
                for (int k = 0; k < m.Fine.Index.Length; k += 3)
                {
                    int v = m.Fine.Index[k]; if (m.Fine.Bone0[v] != b || m.Fine.Pos[v * 3 + 2] > low * .6) continue; var p = m.Fine.Palette[m.Fine.Colour[v]];
                    if (p[3] >= 1 && p[3] <= 3) army++; else hair.Add(p[0] << 16 | p[1] << 8 | p[2]);
                }
                TestContext.WriteLine($"{id}: {army} of the army, {hair.Count} tones"); Assert.That(army, Is.GreaterThan(30), id + ": no strap in the army's colour"); Assert.That(hair.Count, Is.GreaterThan(4), id + ": bare behind");
            }
        }

        [Test]
        public void TailsOfTheWildFolkAreBrushes() // locks of several tones on every joint of the tail, not one smooth drop
        {
            foreach (string id in new[] { "were", "werewolf", "wolverine" })
            {
                var m = models[id]; for (int j = 0; j < 3; j++)
                {
                    int b = m.Find("tl" + j), n = 0; var tones = new HashSet<int>(); for (int v = 0; v < m.Fine.Count; v++) if (m.Fine.Bone0[v] == b) { n++; var p = m.Fine.Palette[m.Fine.Colour[v]]; tones.Add(p[0] << 16 | p[1] << 8 | p[2]); }
                    TestContext.WriteLine($"{id} {j}: {n} corners, {tones.Count} tones"); Assert.That(n, Is.GreaterThan(60), id + j); Assert.That(tones.Count, Is.GreaterThan(2), id + j);
                }
            }
        }

        [Test]
        public void BeastsRejoiceEachInTheirWay()
        {
            var ways = new HashSet<string>(); var ids = new[] { "hound", "rider", "beast", "mammoth", "basilisk", "griffin", "drakeling", "ant", "wasp", "kraken", "sandworm", "slime" };
            foreach (string id in ids)
            {
                var m = models[id]; var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 9)); b.Add(new Placement("shield", 1, 0, -9)); b.Tick(); var f = b.Fighters[0]; f.VX = f.VZ = 0; var mo = new FighterMotion(m, id, 3); for (int i = 0; i < 30; i++) mo.Step(f, 1 / 60.0); var rest = Places(m, mo, true).Select(Inverse).ToArray(); double low = 0; int h = m.Find("headP"); string shape = ""; double up = 0;
                for (int t = 0; t < 60 * 6; t++)
                {
                    mo.Step(f, 1 / 60.0, true); up = Math.Min(up, mo.Bones[h].RX); if (t % 30 == 0) shape += Math.Round(mo.Bones[h].RX, 1) + "/" + Math.Round(mo.Bones[0].RY, 1) + "/" + Math.Round(mo.Bones[0].Y, 1) + " "; if (t % 9 != 0 || id == "sandworm") continue; var at = Places(m, mo); var c = at.Select((q, i) => Mul(q, rest[i])).ToArray();
                    for (int v = 0; v < m.Fine.Count; v += 3) { int q = m.Fine.Bone0[v]; if (mo.Bones[q].Off) continue; low = Math.Min(low, c[q][4] * m.Fine.Pos[v * 3] + c[q][5] * m.Fine.Pos[v * 3 + 1] + c[q][6] * m.Fine.Pos[v * 3 + 2] + c[q][7]); }
                }
                TestContext.WriteLine($"{id}: lowest {low:0.00}, head up {up:0.00}"); Assert.That(low, Is.GreaterThan(-.3), id); ways.Add(shape); if (id == "hound") Assert.That(up, Is.LessThan(-.3), "howls");
            }
            Assert.That(ways.Count, Is.EqualTo(ids.Length));
        }

        /// <summary>In the whirlpool he wades to the knees and leans against the current, which on dry land far from it has no hold on him.</summary>
        [Test]
        public void TheWhirlpoolHasThemByTheLegs()
        {
            var was = Battle.Map; try
            {
                Battle.Map = Field.FromJson(TestFiles.Read("Resources/BattleSim/maps.json"))["whirl"];
                foreach (double at in new[] { 4.0, 17.0 })
                {
                    var b = new Battle(data, 5); b.Add(new Placement("brawler", 0, 0, 17)); b.Add(new Placement("brawler", 1, 0, -17)); var f = b.Fighters.First(u => u.Team == 0); f.X = 0; f.Z = at; f.Face = 0; var q = new FighterMotion(models["brawler"], "brawler", 3);
                    for (int i = 0; i < 90; i++) q.Step(f, Battle.Step); double lean = Math.Abs(q.Bones[models["brawler"].Find("body")].RZ);
                    TestContext.WriteLine($"{at}: sunk {q.Sunk:0.00}, towed {q.Towed:0.00}, leans {lean:0.00}"); if (at < 5) { Assert.That(q.Sunk, Is.InRange(.3, .6)); Assert.That(q.Towed, Is.GreaterThan(.8)); Assert.That(lean, Is.GreaterThan(.12)); } else { Assert.That(q.Sunk, Is.Zero); Assert.That(q.Towed, Is.Zero); }
                }
            }
            finally { Battle.Map = was; }
        }

        /// <summary>A boulder or a star on its way down is looked at, and ducked under just before it lands; where nothing falls, nobody ducks.</summary>
        [Test]
        public void TheyDuckUnderWhatFallsFromAbove()
        {
            foreach (var foe in new[] { "catapult", "brute" })
            {
                var b = new Battle(data, 5); foreach (var x in new[] { -3, 0, 3 }) { b.Add(new Placement("shield", 0, x, 9)); b.Add(new Placement("brawler", 0, x, 6)); b.Add(new Placement(foe, 1, x, -9)); }
                b.Tick(); var men = b.Fighters.Where(f => f.Team == 0).ToList(); var moves = men.Select((f, i) => new FighterMotion(models[f.Def.Id], f.Def.Id, i)).ToList(); int ducked = 0; double most = 0, seen = 0, late = 0;
                for (int i = 0; i < 900 && !b.Over; i++)
                {
                    b.Tick();
                    for (int k = 0; k < men.Count; k++)
                    {
                        var q = moves[k]; q.Step(men[k], Battle.Step); seen = Math.Max(seen, q.Heeds); most = Math.Max(most, q.Covers); if (q.Covers > .8) ducked++;
                        if (q.Covers > .8 && q.Heeds < .5) late++; foreach (var p in q.Bones) Assert.That(double.IsNaN(p.RX + p.RY + p.RZ + p.X + p.Y + p.Z), Is.False);
                    }
                }
                TestContext.WriteLine($"{foe}: seen {seen:0.00}, ducked {ducked}, most {most:0.00}, unseen {late}");
                if (foe == "brute") { Assert.That(seen, Is.Zero); Assert.That(most, Is.Zero); } else { Assert.That(seen, Is.GreaterThan(.95)); Assert.That(ducked, Is.GreaterThan(20)); Assert.That(late, Is.Zero, "ducks without having seen it"); }
            }
        }

        [Test]
        public void TheRibbonLiesOverTheHair()
        {
            foreach (var id in new[] { "luna", "harpy", "varan", "flamepriest", "storm", "owl", "were", "triton", "spire", "comet" })
            {
                var m = models[id]; int head = m.Find("headB"); var g = m.Fine; var ribbon = new System.Collections.Generic.List<int>(); double cx = 0, cz = 0; var hair = new System.Collections.Generic.List<int>();
                for (int i = 0; i < g.Colour.Length; i++) if (g.Bone0[i] == head) { int whose = g.Palette[g.Colour[i]][3]; if (whose == 1) { ribbon.Add(i); cx += g.Pos[i * 3]; cz += g.Pos[i * 3 + 2]; } else if (whose == 0 || whose >= 4) hair.Add(i); }
                Assert.That(ribbon.Count, Is.GreaterThan(60), id); cx /= ribbon.Count; cz /= ribbon.Count; int near = 0, over = 0;
                foreach (int h in hair)
                {
                    double x = g.Pos[h * 3] - cx, y = g.Pos[h * 3 + 1], z = g.Pos[h * 3 + 2] - cz, r = System.Math.Sqrt(x * x + z * z), top = 0; if (r < .05 || z > 0) continue; // seen from behind
                    foreach (int b in ribbon) { double u = g.Pos[b * 3] - cx, w = g.Pos[b * 3 + 2] - cz, q = System.Math.Sqrt(u * u + w * w); if (System.Math.Abs(g.Pos[b * 3 + 1] - y) < .02 && (u * x + w * z) / (q * r) > .99) top = System.Math.Max(top, q); }
                    if (top == 0 || r > top * 1.25) continue; near++; if (r > top + .01) over++;
                }
                Assert.That(over, Is.LessThanOrEqualTo(near * .1), id + ": " + over + " of " + near + " points of the hair stick out of the ribbon");
            }
        }

        [Test]
        public void WhatHangsFromTheHeadSwings()
        {
            foreach (var id in new[] { "tidepriest", "weaver", "trapper", "snaketooth" })
            {
                var m = models[id]; int root = m.Find("hair0"), tip = m.Find("hair1"); Assert.That(root, Is.GreaterThanOrEqualTo(0), id); Assert.That(tip, Is.GreaterThanOrEqualTo(0), id);
                int loose = 0; for (int i = 0; i < m.Fine.Bone0.Length; i++) if (m.Fine.Bone0[i] == root || m.Fine.Bone0[i] == tip) loose++;
                Assert.That(loose, Is.GreaterThan(20), id);
            }
        }

        [Test]
        public void TheHorsesWearABreastBand()
        {
            foreach (var id in new[] { "rider", "steppe" })
            {
                var m = models[id]; int body = m.Find("body"); double band = 0; var g = m.Fine;
                for (int i = 0; i < g.Colour.Length; i++) if (g.Bone0[i] == body && g.Pos[i * 3 + 1] > 1.1 && g.Pos[i * 3 + 1] < 1.25 && System.Math.Abs(g.Pos[i * 3]) < .12) if (g.Palette[g.Colour[i]][3] == 3) band = System.Math.Max(band, g.Pos[i * 3 + 2]);
                Assert.That(band, Is.GreaterThan(.5), id + ": a light band of the army's colour round the chest");
            }
        }

        [Test]
        public void NoHoseShowsBetweenTheShaftAndTheFoot()
        {
            foreach (var id in new[] { "titan", "knight", "brawler", "hooker", "chief", "archer", "shield", "warden" })
            {
                var g = models[id].Fine; int seen = 0, hose = 0; double low = 9, cx = 0, cz = 0; int n = 0, leg = -1;
                for (int i = 0; i < g.Colour.Length; i++) low = System.Math.Min(low, g.Pos[i * 3 + 1]);
                int knee = models[id].Find("kneeL"); for (int i = 0; i < g.Colour.Length; i++) if (g.Bone0[i] == knee) { cx += g.Pos[i * 3]; cz += g.Pos[i * 3 + 2]; n++; }
                cx /= n; cz /= n; double top = 0; for (int i = 0; i < g.Colour.Length; i++) if (g.Bone0[i] == knee) top = System.Math.Max(top, g.Pos[i * 3 + 1]);
                leg = Outermost(g, cx, cz, System.Math.PI, top + .04, null); // what the leg wears at the knee
                for (double y = low + .09; y < low + (top - low) * .6; y += .01) for (int a = 0; a < 40; a++) { int c = Outermost(g, cx, cz, a / 40.0 * System.Math.PI * 2, y, new[] { knee, models[id].Find("footL") }); if (c < 0) continue; seen++; if (c == leg) hose++; }
                Assert.That(leg, Is.GreaterThanOrEqualTo(0), id); Assert.That(seen, Is.GreaterThan(150), id); Assert.That(hose, Is.Zero, id + ": hose shows through the boot");
            }
        }

        /* the colour that is seen first when one looks at the leg from the side a, at the height y */
        static int Outermost(ModelData.Mesh g, double cx, double cz, double a, double y, int[] bones)
        {
            double dx = System.Math.Sin(a), dz = System.Math.Cos(a), best = 0; int colour = -1;
            for (int t = 0; t < g.Index.Length; t += 3)
            {
                if (bones != null && System.Array.IndexOf(bones, (int)g.Bone0[g.Index[t]]) < 0) continue; double far = -1; int hits = 0; double x0 = 0, x1 = 0, r0 = 0, r1 = 0;
                for (int j = 0; j < 3; j++)
                {
                    int p = g.Index[t + j], q = g.Index[t + (j + 1) % 3]; double ya = g.Pos[p * 3 + 1], yb = g.Pos[q * 3 + 1]; if (ya < y == yb < y) continue;
                    double u = (y - ya) / (yb - ya), x = g.Pos[p * 3] + (g.Pos[q * 3] - g.Pos[p * 3]) * u - cx, z = g.Pos[p * 3 + 2] + (g.Pos[q * 3 + 2] - g.Pos[p * 3 + 2]) * u - cz, side = x * dz - z * dx, along = x * dx + z * dz;
                    if (hits++ == 0) { x0 = side; r0 = along; } else { x1 = side; r1 = along; }
                }
                if (hits == 2 && x0 * x1 < 0) far = r0 + (r1 - r0) * x0 / (x0 - x1);
                if (far > best && (bones != null || far < .2)) { best = far; colour = g.Colour[g.Index[t]]; }
            }
            return colour;
        }

        [Test]
        public void NoClothShowsThroughTheHem()
        {
            foreach (var id in new[] { "archer", "falcon", "banner", "brawler", "smith", "warden", "drummer" })
            {
                var g = models[id].Fine; int body = models[id].Find("body"), seen = 0, through = 0; double low = 9; for (int i = 0; i < g.Colour.Length; i++) if (g.Bone0[i] == body && g.Palette[g.Colour[i]][3] == 3) low = System.Math.Min(low, g.Pos[i * 3 + 1]);
                for (double y = low + .016; y < low + .034; y += .006) for (int a = 0; a < 90; a++) { int c = Outermost(g, 0, 0, a / 90.0 * System.Math.PI * 2 + .01, y, new[] { body }); if (c < 0) continue; seen++; if (g.Palette[c][3] == 1 || g.Palette[c][3] == 2) through++; }
                Assert.That(seen, Is.GreaterThan(200), id); Assert.That(through, Is.Zero, id + ": the tunic shows through its own hem");
            }
        }

        [Test]
        public void ARobeIsGirtRoundTheWaist()
        {
            foreach (var id in new[] { "luna", "stargazer", "flamepriest", "gatekeeper" })
            {
                var g = models[id].Fine; int body = models[id].Find("body"); double best = 0;
                for (double y = .7; y < 1.1; y += .01) { int own = 0; for (int a = 0; a < 40; a++) { int c = Outermost(g, 0, 0, a / 40.0 * System.Math.PI * 2 + .01, y, new[] { body }); if (c >= 0 && g.Palette[c][3] != 1 && g.Palette[c][3] != 2) own++; } best = System.Math.Max(best, own / 40.0); }
                Assert.That(best, Is.GreaterThan(.95), id + ": a sash of another colour all the way round");
            }
        }

        [Test]
        public void ABowKeepsItsStringInACrowd()
        {
            foreach (var id in new[] { "archer", "ballista", "hawkeye", "ranger", "steppe", "were" })
            {
                var m = models[id]; int cord = m.Find("string"); Assert.That(cord, Is.GreaterThanOrEqualTo(0), id); int n = 0; for (int i = 0; i < m.Plain.Index.Length; i++) if (m.Plain.Bone0[m.Plain.Index[i]] == cord) n++;
                Assert.That(n, Is.GreaterThan(8), id);
            }
        }

        [Test]
        public void NothingHangsInTheAirInACrowd()
        {
            List<double> Gaps(ModelData.Mesh g) // empty layers from the ground to the top of the head
            {
                var full = new bool[400]; for (int i = 0; i < g.Index.Length; i += 3) { double a = g.Pos[g.Index[i] * 3 + 1], b = g.Pos[g.Index[i + 1] * 3 + 1], c = g.Pos[g.Index[i + 2] * 3 + 1]; for (int k = (int)(System.Math.Min(a, System.Math.Min(b, c)) * 50); k <= System.Math.Max(a, System.Math.Max(b, c)) * 50; k++) if (k >= 0 && k < 400) full[k] = true; }
                int top = System.Array.LastIndexOf(full, true), from = System.Array.IndexOf(full, true); return Enumerable.Range(from, top - from).Where(k => !full[k]).Select(k => k / 50.0).ToList();
            }
            foreach (var m in models) Assert.That(Gaps(m.Value.Plain).Except(Gaps(m.Value.Fine)).Count(), Is.LessThan(4), m.Key + ": a thing whose stalk is gone");
            foreach (var id in new[] { "ballista", "catapult" }) Assert.That(models[id].Plain.Index.Length / 3, Is.GreaterThan(1900), id + ": the man on the engine gets his share");
        }

        [Test]
        public void NoHatHidesTheEyes()
        {
            var blind = new List<string>(); var masked = new[] { "headsman", "changeling", "blackknight", "plague" }; // slits in a hood, masks, a visor
            foreach (var p in models)
            {
                var m = p.Value; int eyes = m.Find("eyes"), head = m.Find("headB"), hat = m.Find("hat"); if (eyes < 0 || head < 0 || masked.Contains(p.Key)) continue; var g = m.Fine; int all = 0, seen = 0;
                for (int v = 0; v < g.Count; v++)
                {
                    if (g.Bone0[v] != eyes) continue; double x = g.Pos[v * 3], y = g.Pos[v * 3 + 1], z = g.Pos[v * 3 + 2]; bool hid = false; all++;
                    for (int i = 0; i < g.Index.Length && !hid; i += 3)
                    {
                        int a = g.Index[i], b = g.Index[i + 1], c = g.Index[i + 2]; if (g.Bone0[a] != head && (hat < 0 || g.Bone0[a] != hat)) continue; double ax = g.Pos[a * 3] - x, ay = g.Pos[a * 3 + 1] - y, bx = g.Pos[b * 3] - x, by = g.Pos[b * 3 + 1] - y, cx = g.Pos[c * 3] - x, cy = g.Pos[c * 3 + 1] - y;
                        double u = bx * cy - cx * by, w = cx * ay - ax * cy, q = ax * by - bx * ay, sum = u + w + q; if (Math.Abs(sum) < 1e-12 || u / sum < 0 || w / sum < 0 || q / sum < 0) continue; if ((g.Pos[a * 3 + 2] * u + g.Pos[b * 3 + 2] * w + g.Pos[c * 3 + 2] * q) / sum > z + .015) hid = true;
                    }
                    if (!hid) seen++;
                }
                if (seen < all * .45) blind.Add(p.Key + " " + seen + " of " + all);
            }
            Assert.That(blind, Is.Empty, string.Join(", ", blind));
        }

        [Test]
        public void TheKegRollsOffAndItsSparkGoesOut()
        {
            var m = models["bomber"]; int keg = m.Find("keg"), ember = m.Find("ember"); Assert.That(keg, Is.GreaterThan(0)); Assert.That(ember, Is.GreaterThan(0));
            var b = new Battle(data, 5); b.Add(new Placement("bomber", 0, 0, 0)); b.Add(new Placement("archer", 1, 0, -9)); b.Tick(); var f = b.Fighters[0]; f.VX = f.VZ = 0; var q = new FighterMotion(m, "bomber", 3) { Race = f.Def.Race, Ordered = true };
            for (int i = 0; i < 30; i++) q.Step(f, 1 / 60.0); double y = q.Bones[keg].Y; Assert.That(y, Is.EqualTo(2.05).Within(.01)); Assert.That(q.Bones[ember].Off, Is.False);
            f.Hp = 0; f.Dead = true; for (int i = 0; i < 150; i++) q.Step(f, 1 / 60.0);
            Assert.That(q.Bones[ember].Off, Is.True); var at = q.Bones[keg]; Assert.That(Math.Abs(at.X) + Math.Abs(at.Y - 2.05) + Math.Abs(at.Z), Is.GreaterThan(.4), "it lies apart from him"); Assert.That(q.DropLowLeft, Is.InRange(-.02, .5));
        }

        [Test]
        public void TheHatComesOffWhenHeFallsAndThereIsHairUnderIt()
        {
            int seen = 0, lost = 0;
            foreach (var pair in models)
            {
                string id = pair.Key; var m = pair.Value; int hat = m.Find("hat"); if (hat < 0) continue; seen++; var mesh = m.Fine; int headB = m.Find("headB"); Assert.That(m.Bones[hat].Parent, Is.EqualTo(headB), id);
                double top = -9, own = -9, rest = 0; for (int i = 0; i < mesh.Count; i++) { double y = mesh.Pos[i * 3 + 1]; if (mesh.Bone0[i] == hat) top = Math.Max(top, y); else if (mesh.Bone0[i] == headB) { own = Math.Max(own, y); if (y > m.Bones[headB].Pos[1] + .55) rest++; } }
                Assert.That(own, Is.GreaterThan(m.Bones[headB].Pos[1] + .4), id + ": nothing under the hat"); Assert.That(top, Is.GreaterThan(own - .02), id + ": something stands out of the hat and stays behind");
                var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 0)); b.Add(new Placement("archer", 1, 0, -9)); b.Tick(); var f = b.Fighters[0]; f.VX = f.VZ = 0;
                var q = new FighterMotion(m, id, 3) { Race = f.Def.Race, Ordered = true }; for (int i = 0; i < 30; i++) q.Step(f, 1 / 60.0);
                var at = q.Bones[hat]; double x = at.X, h = at.Y, z = at.Z; Assert.That(q.DroppedHat, Is.False, id); f.Hp = 0; f.Dead = true; for (int i = 0; i < 150; i++) q.Step(f, 1 / 60.0);
                if (!q.DroppedHat) { Assert.That(Math.Abs(at.X - x) + Math.Abs(at.Y - h) + Math.Abs(at.Z - z), Is.LessThan(.01), id + ": it stays on"); continue; }
                lost++; Assert.That(Math.Abs(at.X - x) + Math.Abs(at.Y - h) + Math.Abs(at.Z - z), Is.GreaterThan(.3), id + ": it lies apart from him"); Assert.That(q.DropLowHat, Is.InRange(-.02, .4), id);
                f.Hp = 9; f.Dead = false; for (int i = 0; i < 90; i++) q.Step(f, 1 / 60.0); Assert.That(q.DroppedHat, Is.False, id + " stands up with it on"); Assert.That(Math.Abs(at.Y - h), Is.LessThan(.01), id);
            }
            Assert.That(seen, Is.GreaterThanOrEqualTo(13)); Assert.That(lost, Is.GreaterThanOrEqualTo(6));
        }

        [Test]
        public void WinnersThrowTheirHatsAndCatchThem()
        {
            int threw = 0;
            foreach (string id in new[] { "archer", "brawler", "healer", "falcon", "netter", "houndsman", "spear", "thunder", "winch" }) for (int seed = 0; seed < 4; seed++)
            {
                var m = models[id]; int hat = m.Find("hat"), head = m.Find("headB"); var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 0)); b.Add(new Placement("archer", 1, 0, -9)); b.Tick(); var f = b.Fighters[0]; f.VX = f.VZ = 0;
                var q = new FighterMotion(m, id, seed) { Race = f.Def.Race, Ordered = true }; for (int i = 0; i < 30; i++) q.Step(f, 1 / 60.0); double x = q.Bones[hat].X, y = q.Bones[hat].Y, z = q.Bones[hat].Z, most = 0, was = 0; int flights = 0;
                for (int i = 0; i < 540; i++)
                {
                    q.Step(f, 1 / 60.0, true); var p = q.Bones[hat]; most = Math.Max(most, q.HatUp); if (was < .5 && q.HatUp >= .5) flights++; Assert.That(Math.Abs(q.HatUp - was), Is.LessThan(.11), id + " " + seed + " " + i + ": it leaps"); was = q.HatUp;
                    if (q.HatUp == 0) Assert.That(Math.Abs(p.X - x) + Math.Abs(p.Y - y) + Math.Abs(p.Z - z), Is.LessThan(.01), id + ": on his head again");
                }
                if (flights == 0) { Assert.That(most, Is.EqualTo(0), id); continue; }
                threw++; Assert.That(flights, Is.EqualTo(3), id); Assert.That(most, Is.InRange(.7, 1.6), id);
            }
            Assert.That(threw, Is.InRange(14, 32));
        }

        [Test]
        public void WinnersGrin()
        {
            int many = 0;
            foreach (var pair in models)
            {
                string id = pair.Key; var m = pair.Value; int grin = m.Find("grin"), mouth = m.Find("mouth"); if (grin < 0) continue; many++; Assert.That(mouth, Is.GreaterThan(0), id); var g = m.Fine;
                double left = 9, right = -9, atLeft = 0, atRight = 0, low = 9; for (int v = 0; v < g.Count; v++) if (g.Bone0[v] == grin) { double x = g.Pos[v * 3], y = g.Pos[v * 3 + 1]; if (x < left) { left = x; atLeft = y; } if (x > right) { right = x; atRight = y; } low = Math.Min(low, y); }
                Assert.That(Math.Min(atLeft, atRight) - low, Is.GreaterThan((right - left) * .3), id + ": its corners are up");
                var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 0)); b.Add(new Placement("archer", 1, 0, -9)); b.Tick(); var f = b.Fighters[0]; var q = new FighterMotion(m, id, 3) { Race = f.Def.Race, Ordered = true };
                for (int i = 0; i < 20; i++) q.Step(f, 1 / 60.0); Assert.That(q.Bones[grin].SX, Is.LessThan(.01), id + ": no grin in a battle");
                for (int i = 0; i < 120; i++) { q.Step(f, 1 / 60.0, true); if (i > 60) { Assert.That(q.Bones[grin].SY, Is.GreaterThan(.4), id); Assert.That(q.Bones[mouth].SX, Is.LessThan(.01), id + ": one mouth is enough"); } }
            }
            Assert.That(many, Is.GreaterThan(75));
        }

        [Test]
        public void PoliteOnesBowWithTheHatInHand()
        {
            foreach (string id in new[] { "huckster", "gardener" }) for (int seed = 0; seed < 3; seed++)
            {
                var m = models[id]; int hat = m.Find("hat"), body = m.Find("body"); var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 0)); b.Add(new Placement("archer", 1, 0, -9)); b.Tick(); var f = b.Fighters[0]; f.VX = f.VZ = 0;
                var q = new FighterMotion(m, id, seed) { Race = f.Def.Race, Ordered = true }; for (int i = 0; i < 30; i++) q.Step(f, 1 / 60.0); var p = q.Bones[hat]; double x = p.X, y = p.Y, z = p.Z, px = x, py = y, pz = z, deep = 0; int bows = 0; double was = 0;
                for (int i = 0; i < 540; i++)
                {
                    q.Step(f, 1 / 60.0, true); double step = Math.Sqrt((p.X - px) * (p.X - px) + (p.Y - py) * (p.Y - py) + (p.Z - pz) * (p.Z - pz)); Assert.That(step, Is.LessThan(.12), id + " " + i + ": it leaps"); px = p.X; py = p.Y; pz = p.Z;
                    if (q.Bared > .9) deep = Math.Max(deep, q.Bones[body].RX); if (was < .5 && q.Bared >= .5) bows++; was = q.Bared; Assert.That(q.HatUp, Is.EqualTo(0), id);
                    if (q.Bared == 0) Assert.That(Math.Abs(p.X - x) + Math.Abs(p.Y - y) + Math.Abs(p.Z - z), Is.LessThan(.02), id + ": on the head again");
                }
                Assert.That(bows, Is.EqualTo(3), id); Assert.That(deep, Is.GreaterThan(.45), id + " bows");
            }
        }

        [Test]
        public void HeFansHimselfWithHisHatWhileHeWaits()
        {
            foreach (string id in new[] { "archer", "brawler", "healer", "netter", "huckster", "gardener", "trapper" })
            {
                var m = models[id]; int hat = m.Find("hat"); var b = new Battle(data, 5); b.Add(new Placement(id, 0, 0, 0)); b.Add(new Placement("archer", 1, 0, -9)); b.Tick(); var f = b.Fighters[0]; f.VX = f.VZ = 0;
                var q = new FighterMotion(m, id, 3) { Race = f.Def.Race }; q.Step(null, 1 / 60.0); var p = q.Bones[hat]; double x = p.X, y = p.Y, z = p.Z, px = x, py = y, pz = z; int fans = 0, called = -1; double was = 0;
                for (int i = 0; i < 60 * 240 && (called < 0 || i < called + 40); i++)
                {
                    q.Step(called < 0 ? null : f, 1 / 60.0); double step = Math.Sqrt((p.X - px) * (p.X - px) + (p.Y - py) * (p.Y - py) + (p.Z - pz) * (p.Z - pz)); Assert.That(step, Is.LessThan(.13), id + " " + i + ": it leaps"); px = p.X; py = p.Y; pz = p.Z;
                    if (was < .5 && q.Bared >= .5) fans++; was = q.Bared; if (fans == 2 && q.Bared > .95 && called < 0) called = i; // the battle begins while he has it off
                }
                Assert.That(called, Is.GreaterThan(0), id + " never took it off"); Assert.That(Math.Abs(p.X - x) + Math.Abs(p.Y - y) + Math.Abs(p.Z - z), Is.LessThan(.01), id + ": on his head again");
            }
        }
    }
}
