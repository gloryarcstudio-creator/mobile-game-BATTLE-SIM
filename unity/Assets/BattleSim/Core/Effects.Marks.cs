using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>
    /// What a blow leaves behind for a while: scorched earth, craters, cracks, frost, arrows stuck in the ground; and what takes longer than a spark:
    /// clods of earth, rolling smoke, the ribbons of light round someone healed.
    /// </summary>
    public sealed partial class Effects
    {
        enum Trace : byte { Crater, Scorch, Cracks, Frost, Husk }
        struct Mark { public double X, Z, R, Turn, Age, Life, DX, DZ, Tilt; public Trace What; public int Seed; public bool Fire, Wood; }
        /// <summary>So many cast skins lie about at once.</summary>
        public const int MostHusks = 6;
        /// <summary>The oldest marks give way to new ones.</summary>
        public const int MostMarks = 26;
        readonly List<Mark> marks = new List<Mark>(MostMarks); int made;
        public int Marks => marks.Count;

        /// <summary>What burns, freezes or is torn up here is told to it, so that the grass shows it too.</summary>
        public Meadow Meadow;

        void Leave(Trace what, double x, double z, double r, double life, double turn = 0, double dx = 0, double dz = 0, double tilt = 0, bool fire = false)
        {
            if (!Battle.OnGround(x, z) || Battle.Map.Wading(x, z)) return;
            if (what == Trace.Cracks) for (int i = 0; i < marks.Count; i++) { var m = marks[i]; if (m.What == what && Battle.Sq(m.X - x, m.Z - z) < .2 * r * r) { m.Age = Math.Min(m.Age, .3); m.R = Math.Max(m.R, r); marks[i] = m; return; } } // broken already: it stays so for longer
            if (what == Trace.Husk) { int n = 0, first = -1; for (int i = marks.Count - 1; i >= 0; i--) if (marks[i].What == what) { n++; first = i; } if (n >= MostHusks) marks.RemoveAt(first); }
            if (marks.Count >= MostMarks) { int old = 0; for (int i = 1; i < marks.Count; i++) if (marks[i].Life - marks[i].Age < marks[old].Life - marks[old].Age) old = i; marks.RemoveAt(old); }
            if (what == Trace.Scorch) Meadow?.Burn(x, z, r * 1.1, 1); else if (what == Trace.Crater) { Meadow?.Burn(x, z, r, .7); Bury(x, z, r); } else if (what == Trace.Frost) Meadow?.Freeze(x, z, r * 1.1, 1);
            marks.Add(new Mark { What = what, X = x, Z = z, R = r, Life = life, Turn = turn, DX = dx, DZ = dz, Tilt = tilt, Seed = made++, Fire = fire, Wood = Planked(x, z) });
        }
        const int Plank = 0xa06a42;
        /// <summary>A bridge of boards: what breaks here is wood, not turf.</summary>
        static bool Planked(double x, double z) { var all = Battle.Map.Bridges; for (int i = 0; i < all.Length; i++) if (all[i].Contains(x, z)) return true; return false; }

        /// <summary>Lumps of earth or stone thrown up: they fall, bounce and lie a moment.</summary>
        internal void Clods(double x, double z, int n, double r, double size, int col)
        {
            if (Planked(x, z)) col = Plank;
            for (int i = 0; i < n; i++) { double a = R(0, 6.283), v = r * R(.7, 1.9); Put(Form.Clod, x + Math.Cos(a) * r * .2, .15, z + Math.Sin(a) * r * .2, Math.Cos(a) * v, R(3, 6.4), Math.Sin(a) * v, R(.9, 1.6), size * R(.55, 1.2), size * .7, Look.Times(col, R(.8, 1.1)), Look.Times(col, .85), 13, .5, 0, R(0, 6.283)); }
        }
        /// <summary>Smoke or dust that rolls out and climbs.</summary>
        void Billow(double x, double y, double z, int n, double r, int from, int to, double up, double life, int kind = 0)
        {
            for (int i = 0; i < n; i++) { double a = i * 6.283 / n + R(-.4, .4), v = r * R(.7, 1.5); Put(Form.Cloud, x + Math.Cos(a) * r * .22, y + R(.05, .3), z + Math.Sin(a) * r * .22, Math.Cos(a) * v, up * R(.5, 1.2), Math.Sin(a) * v, life * R(.7, 1.15), r * R(.1, .16), r * R(.24, .36), from, to, -.35, 2.6, kind, R(0, 6.283)); }
        }

        void Wear(double dt)
        {
            for (int i = marks.Count - 1; i >= 0; i--) { var m = marks[i]; m.Age += dt; if (m.Age >= m.Life) { marks.RemoveAt(i); continue; } marks[i] = m; }
        }

        /// <summary>How much higher than the bare ground the floor of this field lies (the arena's sand).</summary>
        public double Floor;
        readonly List<(double x, double z, double r, double thick)> chars = new List<(double, double, double, double)>();
        /// <summary>The ground is burnt black here in this frame: to be said anew for each.</summary>
        public void Char(double x, double z, double r, double thick = .85) { if (chars.Count < 60 && r > .05 && thick > .02) { chars.Add((x, z, r, thick)); Meadow?.Burn(x, z, r, thick); } }
        readonly List<(double x, double z, double a, double r0, double r1, double span, int rgb, double thick, bool burnt)> fans = new List<(double, double, double, double, double, double, int, double, bool)>();
        /// <summary>A sector of the ground glows (or lies burnt) in this frame, soft at its rims: to be said anew for each. a: its middle, span: to either side.</summary>
        public void Fan(double x, double z, double a, double r0, double r1, double span, int rgb, double thick, bool burnt = false) { if (fans.Count < 8) { fans.Add((x, z, a, r0, r1, span, rgb, thick, burnt)); if (burnt) Meadow?.Sear(x, z, a, r0, r1, span, thick); } }
        const int MostGlares = 40; readonly List<(double x, double z, double r, int rgb, double thick)> glares = new List<(double, double, double, int, double)>();
        /// <summary>A fire or a flash near the ground throws its light on it in this frame, soft and strongest in the middle: to be said anew for each.</summary>
        public void Shine(double x, double z, double r, int rgb, double thick) { if (glares.Count < MostGlares && r > .1 && thick > .02) glares.Add((x, z, r, rgb, Math.Min(1, thick))); }
        /// <summary>The same for a flash that goes out by itself.</summary>
        public void Glare(double x, double z, double r, double life, int from, int to) => Put(Form.Glare, x, .05, z, 0, 0, 0, life, r * .7, r, from, to);
        static readonly double[] reach = { 0, .22, .48, .75, 1 }, light = { 1, .8, .42, .13, 0 };
        void Glares()
        {
            var s = Mist; double y = Floor + .031;
            foreach (var g in glares)
            {
                int n = g.r < 2.5 ? 12 : 18, m = reach.Length, at = s.Count; for (int i = 0; i < n; i++) { double c = Math.Cos(i * 2 * Math.PI / n), e = Math.Sin(i * 2 * Math.PI / n); for (int j = 0; j < m; j++) s.Vertex(g.x + c * g.r * reach[j], y, g.z + e * g.r * reach[j], 0, 1, 0, g.rgb, light[j] * g.thick, 8); }
                for (int i = 0; i < n; i++) for (int j = 0; j + 1 < m; j++) { int a = at + i * m + j, b = at + (i + 1) % n * m + j; if (j > 0) s.Tri(a, b, a + 1); s.Tri(b, b + 1, a + 1); }
            }
            glares.Clear();
        }
        readonly List<(double x, double z, double r, double w, int rgb, double thick, int beats, double turn, double from, double span)> glows = new List<(double, double, double, double, int, double, int, double, double, double)>();
        readonly List<(double x0, double z0, double x1, double z1, double w, int rgb, double thick)> rays = new List<(double, double, double, double, double, int, double)>();
        /// <summary>A ring of soft light on the ground in this frame, w wide, with a faint veil inside it; beats: so many bright spots run round it. To be said anew for each frame, as Ray.</summary>
        public void Glow(double x, double z, double r, double w, int rgb, double thick = 1, int beats = 0, double turn = 0) { if (glows.Count < 48 && r > .03 && thick > .02) glows.Add((x, z, r, w, rgb, thick, beats, turn, 0, 0)); }
        /// <summary>A part of such a ring: from this angle on, so far round (below 0: the other way). It fades in at its ends.</summary>
        public void Band(double x, double z, double r, double w, int rgb, double thick, double from, double span, int beats = 0, double turn = 0) { if (glows.Count < 48 && r > .03 && thick > .02 && Math.Abs(span) > .01) glows.Add((x, z, r, w, rgb, thick, beats, turn, span < 0 ? from + span : from, Math.Min(Math.Abs(span), 2 * Math.PI - .001))); }
        /// <summary>A line of soft light on the ground.</summary>
        public void Ray(double x0, double z0, double x1, double z1, double w, int rgb, double thick = 1) { if (rays.Count < 160 && thick > .02) rays.Add((x0, z0, x1, z1, w, rgb, thick)); }
        void Lights()
        {
            var s = Mist; double y = Floor + .033;
            foreach (var g in glows)
            {
                int n = Math.Max(18, Math.Min(44, (int)(14 + g.r * 9))), at = s.Count; const int m = 5; double hub = Math.Max(0, g.r - g.w * 5); bool whole = g.span <= 0;
                for (int i = 0; i < n; i++)
                {
                    double a = whole ? i * 2 * Math.PI / n : g.from + g.span * i / (n - 1), c = Math.Cos(a), e = Math.Sin(a), end = whole ? 1 : Math.Min(1, Math.Min(i, n - 1 - i) * g.span / (n - 1) * g.r / (g.w * 2)), beat = g.beats == 0 ? 1 : .55 + .45 * Math.Sin(a * g.beats - g.turn * g.beats);
                    for (int j = 0; j < m; j++) { double d = j == 0 ? hub : Math.Max(0, g.r + (j == 1 ? -1.3 : j == 2 ? -.5 : j == 3 ? .4 : 1.1) * g.w), k = j == 0 ? .03 : j == 1 ? .28 : j == 4 ? 0 : beat; s.Vertex(g.x + c * d, y, g.z + e * d, 0, 1, 0, j == 2 || j == 3 ? Look.Mix(g.rgb, 0xffffff, .4 * beat) : g.rgb, k * g.thick * end, 8); }
                }
                for (int i = 0; i < (whole ? n : n - 1); i++) for (int j = 0; j + 1 < m; j++) { int a = at + i * m + j, b = at + (i + 1) % n * m + j; s.Tri(a, b, a + 1); s.Tri(b, b + 1, a + 1); }
            }
            foreach (var r in rays)
            {
                double dx = r.x1 - r.x0, dz = r.z1 - r.z0, l = Math.Sqrt(dx * dx + dz * dz); if (l < .01) continue; dx /= l; dz /= l; int at = s.Count; double tip = Math.Min(r.w, l * .3);
                for (int i = 0; i < 4; i++) for (int j = -1; j < 2; j++) { double along = i == 0 ? 0 : i == 1 ? tip : i == 2 ? l - tip : l, k = j != 0 ? 0 : i == 0 || i == 3 ? .35 : 1; s.Vertex(r.x0 + dx * along - dz * j * r.w, y + .002, r.z0 + dz * along + dx * j * r.w, 0, 1, 0, j == 0 ? Look.Mix(r.rgb, 0xffffff, .4) : r.rgb, k * r.thick, 8); }
                for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) { int a = at + i * 3 + j; s.Tri(a, a + 3, a + 1); s.Tri(a + 3, a + 4, a + 1); }
            }
            glows.Clear(); rays.Clear();
        }
        void Fans()
        {
            foreach (var f in fans)
            {
                const int n = 14; double[] way = { 0, .12, .5, .9, 1 }, full = f.burnt ? new[] { 0, .8, 1, .7, 0 } : new[] { 0, .45, .7, 1, .25 }; var s = Mist; int at = s.Count, m = way.Length;
                for (int i = 0; i <= n; i++) for (int j = 0; j < m; j++) { double u = i / (double)n * 2 - 1, a = f.a + u * f.span, r = f.r0 + (f.r1 - f.r0) * way[j], side = Math.Min(1, (1 - Math.Abs(u)) * 5 + (f.burnt ? 0 : .25)) * (f.burnt ? .75 + .25 * Rough(j, i) : 1); s.Vertex(f.x + Math.Cos(a) * r, Floor + (f.burnt ? .027 : .032), f.z + Math.Sin(a) * r, 0, 1, 0, Look.Mix(f.rgb, f.burnt ? Dust : 0xffd060, f.burnt ? .3 * (1 - full[j]) : .3 * full[j]), f.thick * full[j] * side, 8); }
                for (int i = 0; i < n; i++) for (int j = 0; j + 1 < m; j++) { int p = at + i * m + j, q = p + m; s.Tri(p, q, p + 1); s.Tri(q, q + 1, p + 1); }
            }
            fans.Clear();
        }
        void Traces(Shape s)
        {
            for (int i = 0; i < chars.Count; i++) { var c = chars[i]; int seed = (int)Math.Abs(c.x * 13 + c.z * 7) % 97; Stain(new Mark { X = c.x, Z = c.z, Turn = seed, Seed = seed }, c.r, Floor + .012 + .0007 * (i % 9), 0x241c18, Look.Mix(Dust, 0x3a2c22, .8), c.thick); }
            chars.Clear(); Fans(); Lights();
            foreach (var m in marks)
            {
                double grow = Math.Min(1, m.Age * 9), left = Math.Min(1, (m.Life - m.Age) / 1.4), k = grow * (1 - (1 - left) * (1 - left)); if (k < .02) continue; double lie = Floor + .018 + .0011 * (m.Seed % 9); // two that overlap must not flicker
                switch (m.What)
                {
                    case Trace.Crater: { int earth = m.Wood ? 0x6a452c : Earth; Pit(m, m.R * (.6 + .4 * grow), lie, earth, k); Rim(s, m, m.R * grow, left, earth); } break;
                    case Trace.Scorch: Stain(m, m.R * 1.2, lie, 0x2e2620, Look.Mix(Dust, 0x4a3c2e, .7), .88 * k); if (m.Age < 1.1) Blot(s, m, m.R * .45 * (1 - m.Age / 1.1) * k, lie + .008, 0xffc04a, 0xe0481a, .5, 2); break;
                    case Trace.Frost: Stain(m, m.R * 1.1 * k, lie, 0xeefaff, 0xb4e2f8, .85 * k); Rime(s, m, m.R * grow, left, lie + .004); break;
                    case Trace.Cracks: { int earth = m.Wood ? 0x6a452c : Earth, top = m.Wood ? Plank : Turf; Rifts(s, m, m.R * grow, left, lie, hot && !m.Wood ? Look.Mix(0xff7a1e, 0x3a1610, Math.Min(1, m.Age / 2.6)) : Look.Times(earth, .4), Look.Mix(top, 0xffffff, .38), hot && !m.Wood && m.Age < 2 ? 2 : 0); Slabs(s, m, m.R, grow * left, m.Wood ? top : Look.Mix(top, earth, .3), earth, Soil == Ice && !m.Wood ? 6 : 0); } break;
                    case Trace.Husk: Husk(s, m, left); break;
                }
            }
        }
        static readonly double[] huskZ = { .37, .3, .18, .05, -.09, -.24, -.42, -.6, -.76 }, huskW = { .06, .2, .27, .28, .25, .26, .23, .165, .03 }, huskY = { .46, .47, .5, .5, .48, .46, .42, .36, .29 }, huskGape = { 0, .3, .62, .66, .4, 0, 0, 0, 0 };
        /// <summary>The skin a cicada leapt out of: it stands as she stood, empty and torn open along the back, rocks a little, and falls in at last.</summary>
        static void Husk(Shape s, Mark m, double left)
        {
            const int n = 9; double size = 1.45 * m.R, rock = Math.Exp(-m.Age * 3.5) * Math.Sin(m.Age * 21) * .22, c = Math.Cos(m.Turn), e = Math.Sin(m.Turn), tall = .25 + .75 * left, sink = (1 - left) * .3;
            void At(double lx, double ly, double lz, out double x, out double y, out double z) { lx += ly * rock; x = m.X + (e * lz + c * lx) * size; y = ly * size * tall - sink; z = m.Z + (c * lz - e * lx) * size; }
            void On(int i, int j, out double x, out double y, out double z) { double gap = huskGape[i], a = gap + (6.2832 - 2 * gap) * j / n, w = huskW[i] * (j == 0 || j == n ? 1 + .22 * gap : 1), h = w * .86; At(Math.Sin(a) * w, huskY[i] - .06 + Math.Cos(a) * h, huskZ[i], out x, out y, out z); }
            for (int i = 0; i + 1 < huskZ.Length; i++)
            {
                At(0, huskY[i] - .06, (huskZ[i] + huskZ[i + 1]) / 2, out double mx, out double my, out double mz); int col = i < 4 ? 0xc08a48 : i % 2 == 0 ? 0xa87038 : 0xcf9c5c;
                for (int j = 0; j < n; j++)
                {
                    On(i, j, out double ax, out double ay, out double az); On(i, j + 1, out double bx, out double by, out double bz); On(i + 1, j, out double dx, out double dy, out double dz); On(i + 1, j + 1, out double gx, out double gy, out double gz);
                    s.Facet(ax, ay, az, bx, by, bz, dx, dy, dz, col, 1, 1, .92, mx, my, mz); s.Facet(bx, by, bz, gx, gy, gz, dx, dy, dz, col, 1, .92, .92, mx, my, mz);
                    if (i > 4 || j == 0 || j == n - 1) continue; double ox = 2 * (ax + gx) / 2 - mx, oy = ay + gy - my, oz = az + gz - mz; // the inside, seen through the tear
                    s.Facet(ax, ay, az, bx, by, bz, dx, dy, dz, 0x5a3820, .9, .9, .7, ox, oy, oz); s.Facet(bx, by, bz, gx, gy, gz, dx, dy, dz, 0x5a3820, .9, .7, .7, ox, oy, oz);
                }
            }
            for (int i = 0; i < 6; i++)
            {
                double sg = i % 2 == 0 ? -1 : 1, lz = .2 - .16 * (i / 2), way = (i / 2 - 1) * -.12; At(sg * .2, .38, lz, out double x0, out double y0, out double z0); At(sg * .46, .46, lz + way * .5, out double x1, out double y1, out double z1); At(sg * .55, .0, lz + way * 1.6, out double x2, out double y2, out double z2);
                Limb(s, x0, y0, z0, x1, y1, z1, .017 * size); Limb(s, x1, y1, z1, x2, y2, z2, .014 * size);
            }
        }
        static void Limb(Shape s, double x0, double y0, double z0, double x1, double y1, double z1, double w) { double dx = x1 - x0, dy = y1 - y0, dz = z1 - z0, l = Math.Sqrt(dx * dx + dy * dy + dz * dz); if (l > .01) Dart(s, (x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2, dx / l, dy / l, dz / l, l / 2, w, 0x8a5a30, 0); }
        static double Rough(int seed, int i) { double v = Math.Sin(seed * 12.9898 + i * 78.233) * 43758.5453; return v - Math.Floor(v); }
        /// <summary>A flat blot with a ragged edge: dark within, paler without; ragged: how far its rays reach.</summary>
        static void Blot(Shape s, Mark m, double r, double y, int dark, int pale, double ragged, int kind = 0)
        {
            const int n = 18; int mid = s.Vertex(m.X, y, m.Z, 0, 1, 0, dark, 1, kind), at = s.Count;
            for (int ring = 0; ring < 2; ring++) for (int i = 0; i < n; i++) { double a = m.Turn + i * 2 * Math.PI / n, f = ring == 0 ? .56 + .1 * Rough(m.Seed, i + 40) : 1 - ragged * (i % 2 == 0 ? .75 + .25 * Rough(m.Seed, i) : .35 * Rough(m.Seed, i)); s.Vertex(m.X + Math.Cos(a) * r * f, y, m.Z + Math.Sin(a) * r * f, 0, 1, 0, ring == 0 ? Look.Mix(dark, pale, .3) : pale, 1, kind); }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; s.Tri(mid, at + j, at + i); s.Tri(at + i, at + j, at + n + i); s.Tri(at + j, at + n + j, at + n + i); }
        }
        /// <summary>Burnt or broken earth: thick in the middle, gone at its uneven edge (kind 8 of Mist: it lies flat, so nothing but its own thickness thins it).</summary>
        void Stain(Mark m, double r, double y, int dark, int pale, double thick)
        {
            const int n = 20; var s = Mist; int mid = s.Vertex(m.X, y, m.Z, 0, 1, 0, dark, thick, 8), at = s.Count;
            for (int ring = 0; ring < 3; ring++) for (int i = 0; i < n; i++) { double a = m.Turn + i * 2 * Math.PI / n, f = (ring == 0 ? .42 : ring == 1 ? .74 : 1.05) + (.05 + .07 * ring) * (2 * Rough(m.Seed, i + (ring == 2 ? 0 : 40)) - 1); s.Vertex(m.X + Math.Cos(a) * r * f, y, m.Z + Math.Sin(a) * r * f, 0, 1, 0, ring == 0 ? Look.Mix(dark, pale, .35) : pale, ring == 0 ? thick * .92 : ring == 1 ? thick * (.4 + .3 * Rough(m.Seed, i + 80)) : 0, 8); }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; s.Tri(mid, at + j, at + i); for (int k = 0; k < 2 * n; k += n) { s.Tri(at + k + i, at + k + j, at + k + n + i); s.Tri(at + k + j, at + k + n + j, at + k + n + i); } }
        }
        /// <summary>Frost flowers: feathered needles of ice that grow over the ground from the middle.</summary>
        static void Rime(Shape s, Mark m, double r, double left, double y)
        {
            void Needle(double x, double z, double a, double len, double w, int foot, int tip)
            {
                double c = Math.Cos(a), e = Math.Sin(a); w *= left; int v = s.Vertex(x, y, z, 0, 1, 0, foot, 1, 6); s.Vertex(x + c * len * .35 - e * w, y + w * .5, z + e * len * .35 + c * w, 0, 1, 0, 0xffffff, 1, 6); s.Vertex(x + c * len * .35 + e * w, y + w * .5, z + e * len * .35 - c * w, 0, 1, 0, foot, 1, 6); s.Vertex(x + c * len, y, z + e * len, 0, 1, 0, tip, 1, 6); s.Tri(v, v + 1, v + 2); s.Tri(v + 1, v + 3, v + 2);
            }
            for (int i = 0; i < 7; i++)
            {
                double a = m.Turn + (i + .5 * Rough(m.Seed, i)) * 2 * Math.PI / 7, len = r * (.62 + .4 * Rough(m.Seed, i + 9)), c = Math.Cos(a), e = Math.Sin(a); Needle(m.X, m.Z, a, len, r * .045, 0x9fdcf8, 0xe6f8ff);
                for (int j = 1; j <= 3; j++) foreach (int side in new[] { -1, 1 }) Needle(m.X + c * len * j * .23, m.Z + e * len * j * .23, a + side * (.85 + .2 * Rough(m.Seed, i * 7 + j)), len * (.4 - .08 * j), r * .028, 0x8fd2f4, 0xf4fcff);
            }
        }
        /// <summary>A hole torn in the ground: it is only painted, but its wall towards the sun lies in shadow and the one across is lit, so it looks deep. Tongues of thrown earth run out from it.</summary>
        void Pit(Mark m, double r, double y, int earth, double thick)
        {
            const int n = 20; var s = Mist; int deep = Look.Times(earth, .46), mid = s.Vertex(m.X, y, m.Z, 0, 1, 0, deep, thick, 8), at = s.Count;
            for (int ring = 0; ring < 4; ring++) for (int i = 0; i < n; i++)
            {
                double a = m.Turn + i * 2 * Math.PI / n, c = Math.Cos(a), e = Math.Sin(a), lit = (c - e) * .707, f = (ring == 0 ? .34 : ring == 1 ? .6 : ring == 2 ? .86 : 1.28) + (.03 + .035 * ring) * (2 * Rough(m.Seed, i + ring * 20) - 1);
                s.Vertex(m.X + c * r * f, y, m.Z + e * r * f, 0, 1, 0, ring == 3 ? Look.Mix(earth, Dust, .5) : Look.Times(earth, ring == 0 ? .54 + .16 * lit : ring == 1 ? .7 + .34 * lit : .86), ring == 3 ? 0 : ring == 2 ? thick * .85 : thick, 8);
            }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; s.Tri(mid, at + j, at + i); for (int k = 0; k < 3 * n; k += n) { s.Tri(at + k + i, at + k + j, at + k + n + i); s.Tri(at + k + j, at + k + n + j, at + k + n + i); } }
            for (int i = 0; i < 9; i++)
            {
                double a = m.Turn + (i + .7 * Rough(m.Seed, i + 90)) * 2 * Math.PI / 9, c = Math.Cos(a), e = Math.Sin(a), far = r * (1.35 + .75 * Rough(m.Seed, i + 100)), w = r * (.07 + .07 * Rough(m.Seed, i + 110)); int v = s.Count;
                for (int j = 0; j < 3; j++) { double d = j == 0 ? r * .6 : j == 1 ? r : far, h = j == 0 ? w * .7 : w; if (j == 2) { s.Vertex(m.X + c * d, y + .0004, m.Z + e * d, 0, 1, 0, earth, 0, 8); break; } for (int q = -1; q < 2; q++) s.Vertex(m.X + c * d - e * h * q, y + .0004, m.Z + e * d + c * h * q, 0, 1, 0, earth, q == 0 && j == 1 ? thick * .7 : 0, 8); }
                for (int q = 0; q < 2; q++) { s.Tri(v + q, v + q + 3, v + q + 1); s.Tri(v + q + 3, v + q + 4, v + q + 1); s.Tri(v + q + 3, v + 6, v + q + 4); }
            }
        }
        /// <summary>The lip of a crater: broken lumps of earth, large and small, with gaps between them; at the end they sink away.</summary>
        static void Rim(Shape s, Mark m, double r, double left, int col)
        {
            const int n = 13;
            for (int i = 0; i < n; i++)
            {
                double big = Rough(m.Seed, i); if (big < .16) continue; double a = m.Turn + (i + .6 * Rough(m.Seed, i + 30)) * 2 * Math.PI / n, far = r * (.86 + .2 * Rough(m.Seed, i + 60)), w = r * (.09 + .13 * big), h = w * (.75 + .5 * Rough(m.Seed, i + 45));
                Lump(s, m.X + Math.Cos(a) * far, -h * 1.1 * (1 - left), m.Z + Math.Sin(a) * far, w, h, a, m.Seed + i * 3, Look.Times(col, .85 + .4 * Rough(m.Seed, i + 75)));
                if (i % 3 == 0) { double b = a + .3, away = r * (1.3 + .45 * Rough(m.Seed, i + 15)); Lump(s, m.X + Math.Cos(b) * away, -h * (1 - left), m.Z + Math.Sin(b) * away, w * .5, h * .5, b * 3, m.Seed + i, col); }
            }
        }
        /// <summary>One lump of earth that lies on the ground: four crooked sides and a slanting top.</summary>
        static void Lump(Shape s, double x, double y, double z, double r, double h, double turn, int seed, int col)
        {
            double Px(int i, bool top) => x + Math.Cos(turn + (i & 3) * 1.571 + .5 * Rough(seed, i & 3)) * r * (top ? .58 : 1.05);
            double Pz(int i, bool top) => z + Math.Sin(turn + (i & 3) * 1.571 + .5 * Rough(seed, i & 3)) * r * (top ? .58 : 1.05);
            double Py(int i) => y + h * (.65 + .45 * Rough(seed, (i & 3) + 8)); double low = y - .02, mid = y + h * .3;
            for (int i = 0; i < 4; i++)
            {
                s.Facet(Px(i, false), low, Pz(i, false), Px(i + 1, false), low, Pz(i + 1, false), Px(i, true), Py(i), Pz(i, true), col, .7, .7, 1, x, mid, z);
                s.Facet(Px(i + 1, false), low, Pz(i + 1, false), Px(i + 1, true), Py(i + 1), Pz(i + 1, true), Px(i, true), Py(i), Pz(i, true), col, .7, 1, 1, x, mid, z);
            }
            s.Facet(Px(0, true), Py(0), Pz(0, true), Px(1, true), Py(1), Pz(1, true), Px(2, true), Py(2), Pz(2, true), col, 1.08, 1.08, 1.08, x, low, z);
            s.Facet(Px(0, true), Py(0), Pz(0, true), Px(2, true), Py(2), Pz(2, true), Px(3, true), Py(3), Pz(3, true), col, 1.08, 1.08, 1.08, x, low, z);
        }
        /// <summary>Cracks that run out from where a hammer or a giant's foot came down.</summary>
        static void Rifts(Shape s, Mark m, double r, double left, double y, int col, int lit, int kind)
        {
            for (int i = 0; i < 7; i++) for (int pass = 0; pass < 2; pass++) // the edge across from the sun catches its light
            {
                double a = m.Turn + (i + .7 * Rough(m.Seed, i)) * 2 * Math.PI / 7, len = r * (.65 + .5 * Rough(m.Seed, i + 9)) / 4, w = r * .066 * left, off = pass == 0 ? w * .55 : 0, x = m.X + off * .7, z = m.Z - off * .7; int at = s.Count;
                for (int j = 0; j <= 4; j++)
                {
                    double q = a + (j % 2 == 0 ? .5 : -.5) * (.6 + .5 * Rough(m.Seed, i * 5 + j)), c = Math.Cos(a), e = Math.Sin(a), t = j == 4 ? 0 : w * (1.15 - j * .24); s.Vertex(x - e * t, y - (pass == 0 ? .004 : 0), z + c * t, 0, 1, 0, pass == 0 ? lit : col, 1, pass == 0 ? 0 : kind); s.Vertex(x + e * t, y - (pass == 0 ? .004 : 0), z - c * t, 0, 1, 0, pass == 0 ? lit : col, 1, pass == 0 ? 0 : kind); x += Math.Cos(q) * len; z += Math.Sin(q) * len;
                    if (j > 0) { int p = at + j * 2; s.Tri(p - 2, p, p - 1); s.Tri(p - 1, p, p + 1); }
                }
            }
        }
        /// <summary>Plates of ground broken loose round the blow: their inner edge is driven in, the outer one stands up and shows the earth beneath.</summary>
        static void Slabs(Shape s, Mark m, double r, double up, int top, int earth, int kind)
        {
            for (int i = 0; i < 7; i++)
            {
                double pick = Rough(m.Seed, i + 21); if (pick < .22) continue; double a = m.Turn + (i + .85) * 2 * Math.PI / 7, half = .2 + .12 * Rough(m.Seed, i + 31), r0 = r * (.2 + .1 * pick), r1 = r * (.46 + .22 * Rough(m.Seed, i + 41)), h = r * (.07 + .1 * pick) * up, skew = .12 * (pick - .6);
                double ax = m.X + Math.Cos(a - half) * r0, az = m.Z + Math.Sin(a - half) * r0, bx = m.X + Math.Cos(a + half) * r0, bz = m.Z + Math.Sin(a + half) * r0, cx = m.X + Math.Cos(a + half * .9 + skew) * r1, cz = m.Z + Math.Sin(a + half * .9 + skew) * r1, dx = m.X + Math.Cos(a - half * .9 + skew) * r1 * .93, dz = m.Z + Math.Sin(a - half * .9 + skew) * r1 * .93, h1 = h * (.75 + .5 * Rough(m.Seed, i + 51)), mx = (ax + cx) / 2, mz = (az + cz) / 2;
                s.Facet(ax, .012, az, bx, .012, bz, cx, h, cz, top, .8, .8, 1.06, mx, -1, mz); s.Facet(ax, .012, az, cx, h, cz, dx, h1, dz, top, .8, 1.06, 1.06, mx, -1, mz);
                double c1 = h * .66, d1 = h1 * .6; int skin = Look.Mix(Look.Times(top, .74), earth, .15); // the turf itself, then what it grew on
                s.Facet(cx, h, cz, dx, h1, dz, cx, c1, cz, skin, 1, 1, .92, m.X, 0, m.Z); s.Facet(dx, h1, dz, cx, c1, cz, dx, d1, dz, skin, 1, .92, .92, m.X, 0, m.Z);
                s.Facet(cx, c1, cz, dx, d1, dz, cx, -.02, cz, earth, 1, 1, .6, m.X, 0, m.Z, kind); s.Facet(dx, d1, dz, cx, -.02, cz, dx, -.02, dz, earth, 1, .6, .6, m.X, 0, m.Z, kind);
                s.Facet(bx, .012, bz, cx, h, cz, cx, c1, cz, skin, .8, .95, .85, mx, 0, mz); s.Facet(bx, .012, bz, cx, c1, cz, cx, -.02, cz, earth, .8, .95, .6, mx, 0, mz, kind); s.Facet(ax, .012, az, dx, h1, dz, dx, d1, dz, skin, .8, .95, .85, mx, 0, mz); s.Facet(ax, .012, az, dx, d1, dz, dx, -.02, dz, earth, .8, .95, .6, mx, 0, mz, kind);
            }
        }
        /// <summary>Those whose mere presence helps their friends, and the colours of their help: the drummer's haste, the shaman's thirst for blood, the banner's guard.</summary>
        static readonly Dictionary<string, (int near, int far)> Cheers = new Dictionary<string, (int, int)> { { "drummer", (0xfff0a0, 0xffa62e) }, { "shaman", (0xffb0a0, 0xe0303a) }, { "banner", (0xffffff, 0x86c4ff) } };
        /// <summary>A wave runs out from him as far as his help reaches; as it passes a friend, light climbs round that friend. False if there is no one near to help.</summary>
        bool Cheer(Battle b, Fighter by, int near, int far)
        {
            if (by.SleepT > 0 || by.FrogT > 0 || by.IceT > 0 || by.SilT > 0) return false; double reach = by.Def.Stat("aura"); int n = 0;
            foreach (var u in b.Fighters)
            {
                if (u == by || u.Team != by.Team || u.Dead || u.Removed || u.Under || u.Hidden || u.Inside != null || n >= 8) continue; double d = Math.Sqrt(Battle.Sq(u.X - by.X, u.Z - by.Z)); if (d >= reach) continue; n++;
                double r = u.Def.Radius + .18, h = Fighter.HeadH(u), turn = R(0, 6.283); wait = .08 + .42 * d / reach; Put(Form.Ring, u.X, u.Y + .07, u.Z, 0, 0, 0, .4, r * .8, r + .3, near, far, kind: 2);
                for (int i = 0; i < 4; i++) { double a = turn + i * 1.571; Put(Form.Chip, u.X + Math.Cos(a) * r, u.Y + .25 + h * .1 * i, u.Z + Math.Sin(a) * r, 0, 1.3 + h * .6, 0, .5, .2, .13, near, far, kind: 2); }
            }
            wait = 0; if (n == 0) return false; Put(Form.Ring, by.X, by.Y + .06, by.Z, 0, 0, 0, .55, by.Def.Radius, reach, near, far, kind: 2, arc: -4); return true;
        }

        /// <summary>The healer at work near by sends it: a glow at the hand and a string of green sparks that fly over in a bow, so that one sees who helps whom.</summary>
        bool Gift(Battle b, Fighter to, double head, out double after)
        {
            after = 0; Fighter by = null; double best = 81; foreach (var u in b.Fighters) if (u != to && u.Team == to.Team && !u.Dead && !u.Removed && !u.Under && !u.Hidden && u.Inside == null && u.Def.Kind == "heal" && u.Attacking > .15) { double d = Battle.Sq(u.X - to.X, u.Z - to.Z); if (d < best) { best = d; by = u; } }
            if (by == null) return false; double h = Fighter.HeadH(by), x = by.X + Math.Sin(by.Face) * .5, y = by.Y + h * 1.3, z = by.Z + Math.Cos(by.Face) * .5, dx = to.X - x, dy = to.Y + head * .55 - y, dz = to.Z - z, far = Math.Sqrt(dx * dx + dz * dz), way = .24 + far * .025;
            wait = .1; Put(Form.Star, x, y, z, 0, 0, 0, .32, .5, .95, 0xffffff, 0x7df2a0, kind: 2, turn: R(0, 1.5)); Put(Form.Ring, x, y, z, 0, 0, 0, .3, .08, .55, 0xc8ffd2, 0x4ee07a, kind: 2); // the staff is up by now
            for (int i = 0; i < 9; i++) { wait = .14 + i * .022; double g = 8 * (.3 + far * .07) / (way * way), w = .3 - .025 * i; Put(i == 0 ? Form.Star : Form.Ball, x, y, z, dx / way, dy / way + g * way / 2, dz / way, way, i == 0 ? .34 : w * .55, i == 0 ? .34 : w * .4, i == 0 ? 0xffffff : 0xd8ffe0, 0x4ee07a, g, kind: 2, turn: R(0, 1.5)); }
            wait = 0; after = .14 + way; return true;
        }

        /// <summary>Two ribbons of light that wind up round someone healed.</summary>
        void Ribbons(Bit q, double k, int col)
        {
            const int n = 14; double from = Math.Max(0, k * 1.5 - .5), to = Math.Min(1, k * 1.7), left = Math.Min(1, (1 - k) * 3); if (to - from < .03) return;
            for (int b = 0; b < 2; b++) for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i <= n; i++) { double t = from + (to - from) * i / n, a = q.Turn + b * Math.PI + t * 7.5, r = q.S0 * (1.08 - .38 * t); Via(q.X + Math.Cos(a) * r, q.Y + .08 + q.S1 * t, q.Z + Math.Sin(a) * r); }
                End(pass == 0 ? .19 : .06, pass == 0 ? col : Look.Mix(col, 0xffffff, .7), (pass == 0 ? .55 : 1) * left, true);
            }
        }
    }
}
