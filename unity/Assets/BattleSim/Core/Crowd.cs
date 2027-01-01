using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>
    /// The people on the stands of the arena: one half of them for each army. They follow the fight with their eyes, clap, wave pennants, leap up when the
    /// other side loses a fighter, clutch their heads when their own does, and at the end half of them rejoice and the other half sit with their heads down.
    /// It only reads the battle. All of them are drawn into one Shape.
    /// </summary>
    public sealed class Crowd
    {
        const double Tau = Math.PI * 2;
        /// <summary>The stands begin at this distance from the middle; each of the steps is this deep and this high.</summary>
        public const double From = 16.42, Deep = 1.08, First = .72, High = .68; public const int Rows = 3;
        const double Gap = .125; // half of what is left open at each tower, as an angle

        public sealed class One
        {
            public double X, Y, Z, A, Yaw, Size, Wide, H, Look; public int Team; internal int Top; internal bool Pennant; internal readonly int[] Hue = new int[6];
            /// <summary>How glad and how unhappy, 0 to 1; Leap: how far off the step now.</summary>
            public double Joy, Woe, Leap;
        }
        public readonly List<One> All = new List<One>();

        /* ---- what they are made of: a few small solids, drawn again and again ---- */
        sealed class Solid { public double[] P, N; public byte[] Slot; public float[] Shade; public int[] T; }
        sealed class Maker
        {
            readonly List<double> p = new List<double>(), n = new List<double>(); readonly List<byte> slot = new List<byte>(); readonly List<float> shade = new List<float>(); readonly List<int> t = new List<int>();
            int V(double x, double y, double z, double a, double b, double c, int s, double k) { double l = 1 / Math.Sqrt(a * a + b * b + c * c + 1e-12); p.Add(x); p.Add(y); p.Add(z); n.Add(a * l); n.Add(b * l); n.Add(c * l); slot.Add((byte)s); shade.Add((float)k); return slot.Count - 1; }
            void Tri(int a, int b, int c) // whichever way it is given, it ends up facing the way its corners do
            {
                double ux = p[b * 3] - p[a * 3], uy = p[b * 3 + 1] - p[a * 3 + 1], uz = p[b * 3 + 2] - p[a * 3 + 2], vx = p[c * 3] - p[a * 3], vy = p[c * 3 + 1] - p[a * 3 + 1], vz = p[c * 3 + 2] - p[a * 3 + 2], x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx;
                double w = x * (n[a * 3] + n[b * 3] + n[c * 3]) + y * (n[a * 3 + 1] + n[b * 3 + 1] + n[c * 3 + 1]) + z * (n[a * 3 + 2] + n[b * 3 + 2] + n[c * 3 + 2]); t.Add(a); if (w < 0) { t.Add(c); t.Add(b); } else { t.Add(b); t.Add(c); }
            }
            /// <summary>Rings of (height, radius across, radius from front to back, ahead) from the bottom up; the last may be a point.</summary>
            public Maker Lathe(int sides, int s, double x, params double[] r)
            {
                int rows = r.Length / 4, at = slot.Count; for (int i = 0; i < rows; i++) for (int k = 0; k < sides; k++)
                    {
                        double a = Tau * (k + .5) / sides, c = Math.Sin(a), d = Math.Cos(a); int lo = Math.Max(0, i - 1), hi = Math.Min(rows - 1, i + 1); double up = (r[lo * 4 + 1] - r[hi * 4 + 1]) / Math.Max(.01, Math.Abs(r[hi * 4] - r[lo * 4])) * (r[hi * 4] >= r[lo * 4] ? 1 : -1);
                        V(x + c * r[i * 4 + 1], r[i * 4], d * r[i * 4 + 2] + r[i * 4 + 3], c, up, d, s, i == 0 ? .72 : 1);
                    }
                for (int i = 0; i + 1 < rows; i++) for (int k = 0; k < sides; k++)
                    { int a = at + i * sides + k, b = at + i * sides + (k + 1) % sides; if (r[i * 4 + 1] > .001) Tri(a, b, a + sides); if (r[i * 4 + 5] > .001) Tri(b, b + sides, a + sides); }
                return this;
            }
            /// <summary>A flat piece with a side of its own toward (a, b, c), and the other side too if both.</summary>
            public Maker Leaf(int s, double a, double b, double c, bool both, params double[] q)
            {
                for (int side = 0; side < (both ? 2 : 1); side++) { int at = slot.Count, k = q.Length / 3; double e = side == 0 ? 1 : -1; for (int i = 0; i < k; i++) V(q[i * 3], q[i * 3 + 1], q[i * 3 + 2], a * e, b * e, c * e, s, 1); for (int i = 2; i < k; i++) Tri(at, at + i - 1, at + i); }
                return this;
            }
            public Solid Done() => new Solid { P = p.ToArray(), N = n.ToArray(), Slot = slot.ToArray(), Shade = shade.ToArray(), T = t.ToArray() };
        }
        // slots: 0 skin, 1 coat, 2 hair or hat, 3 belt and sleeves' ends, 4 eyes, 5 pennant
        static readonly Solid body = new Maker().Lathe(6, 1, 0, 0, .2, .16, 0, .54, .185, .13, 0, .67, .07, .06, 0).Done(), belt = new Maker().Lathe(6, 3, 0, .27, .205, .163, 0, .34, .202, .16, 0).Done();
        static readonly Solid head = new Maker().Lathe(6, 0, 0, -.17, .08, .08, .01, -.07, .185, .18, .01, .07, .19, .185, 0, .19, 0, 0, 0)
            .Leaf(4, 0, 0, 1, false, -.1, -.01, .182, -.05, -.01, .19, -.05, .065, .19, -.1, .065, .182).Leaf(4, 0, 0, 1, false, .1, -.01, .182, .05, -.01, .19, .05, .065, .19, .1, .065, .182).Done();
        static readonly Solid arm = new Maker().Lathe(3, 1, 0, 0, .066, .062, 0, -.24, .056, .056, .01).Lathe(3, 0, 0, -.22, .05, .05, .01, -.31, .066, .066, .02, -.37, 0, 0, .02).Done();
        static readonly Solid pennant = new Maker().Lathe(3, 3, 0, -1, .014, .014, .03, -.26, .014, .014, .03).Leaf(5, 1, 0, 0, true, 0, -.98, .03, 0, -.66, .03, 0, -.82, .46).Done();
        static readonly Solid[] tops =
        {
            new Maker().Lathe(6, 2, 0, -.06, .205, .175, -.045, .12, .2, .19, -.03, .23, 0, 0, -.02).Done(), // short hair
            new Maker().Lathe(6, 2, 0, -.26, .14, .1, -.11, -.02, .21, .175, -.05, .13, .2, .19, -.03, .235, 0, 0, -.02).Done(), // long hair
            new Maker().Lathe(6, 2, 0, .07, .32, .32, 0, .11, .18, .18, 0, .25, .11, .11, 0, .26, 0, 0, 0).Done(), // a broad hat
            new Maker().Lathe(6, 2, 0, .06, .2, .2, 0, .13, .25, .25, -.03, .21, .17, .17, -.04, .23, 0, 0, -.04).Done(), // a beret
            new Maker().Lathe(6, 2, 0, .05, .2, .2, 0, .17, .15, .15, 0, .42, .02, .02, -.1, .45, 0, 0, -.11).Done(), // a pointed cap
            new Maker().Leaf(0, 0, .3, 1, true, .17, .02, 0, .15, .12, -.02, .42, .14, -.06).Leaf(0, 0, .3, 1, true, -.17, .02, 0, -.15, .12, -.02, -.42, .14, -.06).Lathe(4, 2, 0, .15, .07, .07, 0, .24, .05, .05, -.04, .34, 0, 0, -.09).Done(), // long ears and a tuft
            new Maker().Lathe(6, 2, 0, -.34, .03, .02, .16, -.17, .15, .09, .09, -.08, .165, .07, .1).Lathe(6, 2, 0, .04, .205, .2, 0, .17, .15, .15, 0, .21, 0, 0, 0).Done(), // a beard and a cap
            new Maker().Lathe(4, 3, .12, .1, .045, .045, 0, .2, .035, .035, .0, .3, 0, 0, .03).Lathe(4, 3, -.12, .1, .045, .045, 0, .2, .035, .035, .0, .3, 0, 0, .03).Done(), // small horns
        };

        static double H(double a, double b = 0) { double s = Math.Sin(a * 127.1 + b * 311.7 + 7.3) * 43758.5453; return s - Math.Floor(s); }
        static readonly int[] skins = { 0xf2c9a0, 0xe0ab7c, 0xb97b50, 0x8a5636 }, hairs = { 0x3a2a20, 0x6b4426, 0xa9672c, 0xd9ae5a, 0x8b8b90 }, coats = { 0xe4d6b4, 0xb98d5c, 0x7e8f5a, 0x8f7aa0, 0xd8a24a, 0x6f8f92 }, green = { 0x86b04a, 0x6f9a44, 0xa0b860 }, odd = { 0x9a7fc4, 0xd0685a, 0x6fb0b4 };
        readonly double[] glee = new double[2], woe = new double[2]; readonly int[] fell = new int[2]; double was = -1, quiet, fx, fz, wave = -9;
        /// <summary>The armies' colours: main, dark and light, blue's first.</summary>
        public int[][] Colours = { new[] { 0x3d6fd6, 0x274a9a, 0x8fb0f0 }, new[] { 0xd6463d, 0x9a2f28, 0xf09a8f } };

        public Crowd()
        {
            for (int side = 0; side < 4; side++) for (int row = 0; row < Rows; row++)
                {
                    double r = From + Deep * (row + .5) + .05, a0 = Math.PI / 4 + side * Math.PI / 2 + Gap + .035, wide = Math.PI / 2 - 2 * Gap - .07; int n = (int)(wide * r / 1.02);
                    for (int i = 0; i < n; i++)
                    {
                        double id = side * 101 + row * 37 + i, a = a0 + wide * (i + .5) / n; if (Math.Abs(a - a0 - wide / 2) < .045 || H(id) > .53) continue; a += (H(id, 1) - .5) * .018; // the stairs, and some free seats
                        double x = Math.Sin(a) * r, z = Math.Cos(a) * r, k = H(id, 2); var o = new One { X = x, Y = First + High * row, Z = z, A = a, Yaw = a + Math.PI, Size = 1.1 + .2 * H(id, 3), Wide = .95 + .2 * H(id, 4), H = H(id, 5), Team = x < 0 ? 0 : 1, Pennant = H(id, 6) < .17 }; All.Add(o);
                        o.Top = k < .2 ? 0 : k < .36 ? 1 : k < .47 ? 2 : k < .6 ? 3 : k < .7 ? 4 : k < .84 ? 5 : k < .93 ? 6 : 7; int q = (int)(H(id, 7) * 60);
                        o.Hue[0] = o.Top == 5 ? green[q % 3] : o.Top == 7 ? odd[q % 3] : skins[q % 4]; o.Hue[2] = hairs[q / 4 % 5]; o.Hue[3] = 0x5a4030; o.Hue[4] = 0x241d22; if (o.Top == 6) { o.Size *= .9; o.Wide *= 1.22; } if (o.Top == 5) o.Size *= .9;
                        o.Hue[1] = H(id, 8) < .66 ? -1 : coats[q % 6]; o.Hue[5] = -1; if (o.Top == 2) o.Hue[2] = 0xe2c27a; else if (o.Top == 3 || o.Top == 4) o.Hue[2] = -2; if (o.Hue[1] >= 0 && o.Top == 7) o.Hue[1] = -1; // -1 and -2: the army's colour, and its dark one
                    }
                }
        }

        /// <summary>What they saw in the last moment; b: none while placing.</summary>
        public void Step(Battle b, double now, double dt)
        {
            double t = b == null ? -1 : b.Time; if (b == null || t < was) { fell[0] = fell[1] = 0; glee[0] = glee[1] = woe[0] = woe[1] = 0; quiet = 0; fx = fz = 0; wave = -9; } was = t; dt = Math.Min(dt, .1); double soft = 1 - Math.Exp(-dt * 2.5), tx = 0, tz = 0; int n = 0; quiet += dt;
            for (int s = 0; s < 2; s++) { glee[s] *= Math.Exp(-dt * .75); woe[s] *= Math.Exp(-dt * .9); }
            if (b != null)
            {
                int d0 = 0, d1 = 0, left = 0; foreach (var f in b.Fighters) if (f.Dead) { if (f.Team == 0) d0++; else d1++; } else if (!f.Removed) { tx += f.X; tz += f.Z; n++; left += f.Team == 0 ? 1 : -1; }
                Seen(0, d0); Seen(1, d1); if (n > 0) { fx += (tx / n - fx) * soft; fz += (tz / n - fz) * soft; }
                if (b.Finished) { int w = left > 0 ? 0 : left < 0 ? 1 : -1; for (int s = 0; s < 2; s++) if (w == s) { glee[s] = 1; woe[s] = 0; } else if (w == 1 - s) { glee[s] = 0; woe[s] = 1; } }
            }
            else { fx -= fx * soft; fz -= fz * soft; }
            if (b != null && !b.Finished && (t < .1 || quiet > 9)) { if (now - wave > 7) wave = now; quiet = 0; } // nothing falls: a wave goes round the stands
            foreach (var o in All)
            {
                double eager = .45 + .55 * o.H, j = Math.Min(1, glee[o.Team] * eager * 1.5), u = woe[o.Team] * eager, k = 1 - Math.Exp(-dt * (3 + 9 * H(o.H * 91))), dx = fx - o.X, dz = fz - o.Z;
                double rise = (now - wave) * 1.35 - 1, w = rise < 8 ? Math.Abs(((o.A - rise) % Tau + Tau + Math.PI) % Tau - Math.PI) : 9; if (w < .42) j = Math.Max(j, .9 * (1 - w / .42) * (1 - woe[o.Team])); // the wave's crest
                o.Joy += (j - o.Joy) * k; o.Woe += (u - o.Woe) * k; double to = Math.Atan2(dx, dz) - o.Yaw; to -= Math.Round(to / Tau) * Tau; o.Look += (Math.Max(-.9, Math.Min(.9, to)) - o.Look) * soft; o.Leap = .3 * o.Joy * o.Joy * Math.Abs(Math.Sin(now * (5.6 + 1.6 * o.H) + o.H * 40));
            }
        }
        void Seen(int team, int dead) { if (dead > fell[team]) { double k = .55 + .15 * (dead - fell[team]); glee[1 - team] = Math.Min(1, glee[1 - team] + k); woe[team] = Math.Min(1, woe[team] + k); quiet = 0; } fell[team] = dead; }

        /* ---- drawing ---- */
        readonly double[] trunk = new double[9], limb = new double[9], turn = new double[9];
        static void Times(double[] a, double[] b, double[] to) { for (int i = 0; i < 3; i++) for (int k = 0; k < 3; k++) to[i * 3 + k] = a[i * 3] * b[k] + a[i * 3 + 1] * b[3 + k] + a[i * 3 + 2] * b[6 + k]; }
        /// <summary>Turned about the upright, then about its own side (above 0: the upper end goes ahead), then about the way it looks.</summary>
        static void Turn(double yaw, double pitch, double roll, double[] m)
        {
            double cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(pitch), sp = Math.Sin(pitch), cr = Math.Cos(roll), sr = Math.Sin(roll);
            m[0] = cy * cr + sy * sp * sr; m[1] = -cy * sr + sy * sp * cr; m[2] = sy * cp; m[3] = cp * sr; m[4] = cp * cr; m[5] = -sp; m[6] = -sy * cr + cy * sp * sr; m[7] = sy * sr + cy * sp * cr; m[8] = cy * cp;
        }
        void Put(Shape to, Solid s, One o, double[] m, double x, double y, double z, double wide)
        {
            double k = o.Size, kw = k * wide; int at = to.Count; var side = Colours[o.Team]; double px = o.X + (trunk[0] * x + trunk[1] * y + trunk[2] * z) * k, py = o.Y + o.Leap + (trunk[3] * x + trunk[4] * y + trunk[5] * z) * k, pz = o.Z + (trunk[6] * x + trunk[7] * y + trunk[8] * z) * k;
            for (int i = 0; i < s.Slot.Length; i++)
            {
                double a = s.P[i * 3] * kw, b = s.P[i * 3 + 1] * k, c = s.P[i * 3 + 2] * kw, u = s.N[i * 3], v = s.N[i * 3 + 1], w = s.N[i * 3 + 2]; int h = o.Hue[s.Slot[i]]; if (h < 0) h = side[h == -2 ? 1 : 0];
                to.Vertex(px + m[0] * a + m[1] * b + m[2] * c, py + m[3] * a + m[4] * b + m[5] * c, pz + m[6] * a + m[7] * b + m[8] * c, m[0] * u + m[1] * v + m[2] * w, m[3] * u + m[4] * v + m[5] * w, m[6] * u + m[7] * v + m[8] * w, h, s.Shade[i]);
            }
            for (int i = 0; i < s.T.Length; i += 3) to.Tri(at + s.T[i], at + s.T[i + 1], at + s.T[i + 2]);
        }
        static double Mix(double a, double b, double k) => a + (b - a) * k;

        public void Draw(Shape to, double now)
        {
            foreach (var o in All)
            {
                double p = o.H * 40, joy = o.Joy, sad = o.Woe * (1 - joy), beat = now * (5.6 + 1.6 * o.H) + p, act = H(Math.Floor(now / 2.6 + o.H * 9), o.H * 17), part = now / 2.6 + o.H * 9; part -= Math.Floor(part); double at = Math.Sin(Math.PI * part); at = Math.Min(1, at * 2.2) * (1 - joy) * (1 - sad);
                // the right arm, then the left: how far it is raised ahead, and how far to the side
                double r1 = .25 + .06 * Math.Sin(now * 1.3 + p), r2 = .25 + .06 * Math.Sin(now * 1.1 + p * 2), s1 = .22, s2 = .22;
                if (act < .2) { double c = Math.Abs(Math.Sin(now * 9 + p)); r1 = Mix(r1, 1.5, at); r2 = Mix(r2, 1.5, at); s1 = Mix(s1, -.52 + .4 * c, at); s2 = Mix(s2, -.52 + .4 * c, at); } // clapping
                else if (act < .32) { r1 = Mix(r1, 2.75 + .3 * Math.Sin(now * 8 + p), at); s1 = Mix(s1, .1, at); } // a fist up
                else if (act < .4) { r2 = Mix(r2, 2.9, at); s2 = Mix(s2, .45 + .4 * Math.Sin(now * 7 + p), at); } // waving to somebody
                if (o.Pennant) { r1 = Mix(r1, 2.5 + .2 * Math.Sin(now * 2.6 + p), 1 - sad); s1 = Mix(s1, .15 + .4 * Math.Sin(now * 3.3 + p), 1 - sad); }
                r1 = Mix(r1, 2.8 + .25 * Math.Sin(beat), joy); r2 = Mix(r2, 2.8 + .25 * Math.Sin(beat + .6), joy); s1 = Mix(s1, .35 + .15 * Math.Sin(beat), joy); s2 = Mix(s2, .35 - .15 * Math.Sin(beat), joy);
                double held = was >= 0 && woe[o.Team] > .97 ? 0 : 1; r1 = Mix(r1, 2.45 * held + .5 * (1 - held), sad); r2 = Mix(r2, 2.45 * held + .5 * (1 - held), sad); s1 = Mix(s1, -.25, sad); s2 = Mix(s2, -.25, sad); // hands to the head; when all is lost, into the lap
                Turn(o.Yaw + o.Look * .45, .05 + .2 * sad - .1 * joy, .035 * Math.Sin(now * 1.2 + p) + .07 * joy * Math.Sin(beat * .5), trunk);
                Put(to, body, o, trunk, 0, 0, 0, o.Wide); Put(to, belt, o, trunk, 0, 0, 0, o.Wide);
                Turn(o.Look * .6, .1 + .45 * sad - .25 * joy + .04 * Math.Sin(now * 1.7 + p), .06 * Math.Sin(now * .8 + p), turn); Times(trunk, turn, limb); Put(to, head, o, limb, 0, .8, .01, 1); Put(to, tops[o.Top], o, limb, 0, .8, .01, 1);
                Raise(r1, s1, turn); Times(trunk, turn, limb); Put(to, arm, o, limb, .17 * o.Wide, .56, 0, 1); if (o.Pennant) Put(to, pennant, o, limb, .17 * o.Wide, .56, 0, 1);
                Raise(r2, -s2, turn); Times(trunk, turn, limb); Put(to, arm, o, limb, -.17 * o.Wide, .56, 0, 1);
            }
        }
        /// <summary>An arm that hangs down, raised ahead by a and then swung to the side by s.</summary>
        static void Raise(double a, double s, double[] m)
        {
            double ca = Math.Cos(a), sa = Math.Sin(a), cs = Math.Cos(s), sn = Math.Sin(s); m[0] = cs; m[1] = -sn; m[2] = 0; m[3] = sn * ca; m[4] = ca * cs; m[5] = sa; m[6] = -sn * sa; m[7] = -sa * cs; m[8] = ca;
        }

        /* ---- the stands ---- */
        /// <summary>Four blocks of stone steps round the ring, with stairs in the middle of each, a parapet behind and arches in the outer wall.</summary>
        public static void Seats(Shape s)
        {
            int[] stone = { 0xc4b596, 0xbcab8a, 0xcbbd9f }; const int dark = 0x9a8b72, wood = 0x9c6b41, shade = 0x4a3d33; const int n = 18; double wide = Math.PI / 2 - 2 * Gap, top = First + High * (Rows - 1), back = From + Deep * Rows, far = back + .34, rim = top + .78;
            double[] P(double a, double r, double y) => new[] { Math.Sin(a) * r, y, Math.Cos(a) * r };
            void Quad(double[] a, double[] b, double[] c, double[] d, int rgb, double k0, double k1, double ox, double oy, double oz) { s.Facet(a, b, c, rgb, k0, k0, k1, ox, oy, oz); s.Facet(a, c, d, rgb, k0, k1, k1, ox, oy, oz); }
            for (int side = 0; side < 4; side++)
            {
                double a0 = Math.PI / 4 + side * Math.PI / 2 + Gap;
                for (int i = 0; i < n; i++)
                {
                    double a = a0 + wide * i / n, b = a0 + wide * (i + 1) / n, m = (a + b) / 2; double[] low = P(m, 18, -40), mid = P(m, 40, 1), hub = P(m, 0, 1);
                    for (int row = 0; row < Rows; row++)
                    {
                        double r = From + Deep * row, y = First + High * row, y0 = row == 0 ? 0 : y - High; int c = stone[(i * 2 + row) % 3];
                        Quad(P(a, r, y0), P(b, r, y0), P(b, r, y), P(a, r, y), Look.Times(c, .86), .7, 1, mid[0], mid[1], mid[2]); // the riser
                        Quad(P(a, r, y), P(b, r, y), P(b, r + .4, y), P(a, r + .4, y), Look.Times(wood, .94 + .06 * (i % 3)), 1, 1, low[0], low[1], low[2]); Quad(P(a, r + .4, y), P(b, r + .4, y), P(b, r + Deep, y), P(a, r + Deep, y), c, 1, .8, low[0], low[1], low[2]); // a plank to sit on and the stone behind it
                    }
                    Quad(P(a, back, top), P(b, back, top), P(b, back, rim), P(a, back, rim), stone[i % 3], .75, 1, mid[0], mid[1], mid[2]); Quad(P(a, back - .05, rim), P(b, back - .05, rim), P(b, far + .07, rim), P(a, far + .07, rim), 0xd6c9ac, 1, 1, low[0], low[1], low[2]);
                    Quad(P(a, far + .07, rim - .2), P(b, far + .07, rim - .2), P(b, far + .07, rim), P(a, far + .07, rim), 0xc9bb9c, .9, 1, hub[0], hub[1], hub[2]); Quad(P(a, far, .2), P(b, far, .2), P(b, far, rim - .2), P(a, far, rim - .2), stone[(i + 1) % 3], .9, .8, hub[0], hub[1], hub[2]);
                    Quad(P(a, far + .1, -3.4), P(b, far + .1, -3.4), P(b, far + .1, .2), P(a, far + .1, .2), Look.Times(dark, .96 + .04 * (i % 2)), .6, 1, hub[0], hub[1], hub[2]);
                    double q = (b - a) * .3, o = far + .02, y1 = .2, y2 = 1.35; Quad(P(m - q, o, y1), P(m + q, o, y1), P(m + q, o, y2), P(m - q, o, y2), shade, .7, 1, hub[0], hub[1], hub[2]); Quad(P(m - q, o, y2), P(m + q, o, y2), P(m + q * .55, o, y2 + .36), P(m - q * .55, o, y2 + .36), shade, 1, 1, hub[0], hub[1], hub[2]); // an arch
                }
                for (int e = 0; e < 2; e++) // the ends
                {
                    double a = a0 + e * wide; var inside = P(a0 + wide / 2, 18, 0); void End(double r0, double r1, double y) => Quad(P(a, r0, -3.4), P(a, r1, -3.4), P(a, r1, y), P(a, r0, y), dark, .6, 1, inside[0], inside[1], inside[2]);
                    for (int row = 0; row < Rows; row++) End(From + Deep * row, From + Deep * (row + 1), First + High * row); End(back, far + .07, rim);
                }
                double at = a0 + wide / 2; for (int k = 2; k < Rows * 2; k += 2) s.Box(Math.Sin(at) * (From + Deep * k / 2 - .15), First + High * (k / 2 - 1) + High * .25, Math.Cos(at) * (From + Deep * k / 2 - .15), .95, High * .5, .36, 0xd6c9ac, at); // half steps of the stairs
                foreach (double k in Poles) { double a = a0 + wide * k, r = back + .17; s.Box(Math.Sin(a) * r, rim + 1.25, Math.Cos(a) * r, .09, 2.6, .09, 0x6b4630, a); s.Box(Math.Sin(a) * r, rim + 2.6, Math.Cos(a) * r, .17, .17, .17, 0xe0b23a, a); s.Box(Math.Sin(a) * (r - .06), rim + 2.3, Math.Cos(a) * (r - .06), .98, .07, .07, 0x6b4630, a); }
            }
        }
        static readonly double[] Poles = { .04, .33, .67, .96 };

        /// <summary>The long flags on the parapet and the pennants on the towers, each in the colours of the half it stands in.</summary>
        public void Cloths(Shape s, double now)
        {
            double wide = Math.PI / 2 - 2 * Gap, r = From + Deep * Rows + .05, top = First + High * (Rows - 1) + .78 + 2.28;
            for (int side = 0; side < 4; side++)
            {
                double a0 = Math.PI / 4 + side * Math.PI / 2 + Gap; for (int k = 0; k < Poles.Length; k++) { double a = a0 + wide * Poles[k]; Long(s, now, Math.Sin(a) * r, top, Math.Cos(a) * r, a + Math.PI, side * 4 + k, Colours[Math.Sin(a) < 0 ? 0 : 1]); }
                double b = Math.PI / 4 + side * Math.PI / 2, x = Math.Sin(b) * 16, z = Math.Cos(b) * 16; Fly(s, now, x, 4.66, z, side, Colours[x < 0 ? 0 : 1]);
            }
        }
        /// <summary>A flag that hangs from a bar, a light band down its middle, two tails below.</summary>
        static void Long(Shape s, double now, double x, double y, double z, double yaw, int id, int[] c)
        {
            const int n = 4, m = 5; double cy = Math.Cos(yaw), sy = Math.Sin(yaw); for (int face = 0; face < 2; face++)
            {
                int at = s.Count; double e = face == 0 ? 1 : -1; for (int j = 0; j <= m; j++) for (int i = 0; i <= n; i++)
                    {
                        double u = i * 2.0 / n - 1, v = j / (double)m, ph = now * 2.6 + id * 1.7 - v * 4.2 + u * .8, d = v * .12 * Math.Sin(ph), slope = v * .12 * 4.2 * Math.Cos(ph) / 1.5, a = u * .42, h = -v * 1.5 - (j == m ? .22 * Math.Abs(u) : 0), l = e / Math.Sqrt(1 + slope * slope); // toward the ring: d
                        s.Vertex(x + a * cy + d * sy, y + h, z - a * sy + d * cy, sy * l, slope * l, cy * l, i == n / 2 ? c[2] : c[j == m ? 1 : 0], .86 + .14 * (1 - v));
                    }
                for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) { int a = at + j * (n + 1) + i, b = a + 1, d = a + n + 1; if (face == 0) { s.Tri(a, d, b); s.Tri(b, d, d + 1); } else { s.Tri(a, b, d); s.Tri(b, d + 1, d); } }
            }
        }
        /// <summary>A pennant that streams from the tip of a tower.</summary>
        static void Fly(Shape s, double now, double x, double y, double z, int id, int[] c)
        {
            const int n = 7; double yaw = .9 + .25 * Math.Sin(now * .4 + id), cy = Math.Cos(yaw), sy = Math.Sin(yaw); for (int face = 0; face < 2; face++)
            {
                int at = s.Count; double e = face == 0 ? 1 : -1; for (int i = 0; i <= n; i++)
                {
                    double u = i / (double)n, ph = now * 6 + id * 2 - u * 6, d = u * .13 * Math.Sin(ph), slope = -u * .13 * 6 / 1.25 * Math.Cos(ph), a = u * 1.25, h = .25 * (1 - u) + .015; double nx = -slope, l = Math.Sqrt(1 + nx * nx);
                    for (int k = 0; k < 2; k++) s.Vertex(x + a * cy + d * sy, y + (k == 0 ? h : -h) - .1 * u * u, z - a * sy + d * cy, (sy + nx * cy) / l * e, 0, (cy - nx * sy) / l * e, i < 2 ? c[2] : c[0]);
                }
                for (int i = 0; i < n; i++) { int a = at + i * 2; if (face == 0) { s.Tri(a, a + 1, a + 2); s.Tri(a + 2, a + 1, a + 3); } else { s.Tri(a, a + 2, a + 1); s.Tri(a + 2, a + 3, a + 1); } }
            }
        }
    }
}
