using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>
    /// What drifts in the air of a place: leaves in autumn, snow in the frost, fireflies at dusk, petals in the garden, sparks over the volcano;
    /// and the gulls that circle high above. It goes with the camera, throws dice of its own and never touches the battle.
    /// </summary>
    public sealed class Weather
    {
        enum Form { Mote, Leaf, Petal, Paper, Feather }
        sealed class Kind { public int N; public double Size, Fall, Sway, Tumble, Bob, Wind, Lo, Hi; public bool Glow; public int[] Cols; public Form Form; }
        sealed class Bit { public double X, Y, Z, Phase, Speed, A, B, C; public int Col; }
        sealed class Gull { public double R, H, W, Phase, A; }

        /// <summary>No more than so many at once.</summary>
        public const int Most = 180;
        /// <summary>How far from the middle of the view they reach, metres: less on a narrow screen, where the same few would be thinly spread.</summary>
        public double Reach { get; private set; } = 26;
        const int Gulls = 6;

        static Kind K(Form form, int n, double size, double fall, double sway, double tumble, double lo, double hi, int[] cols, double bob = 0, bool glow = false, double wind = 0) =>
            new Kind { Form = form, N = n, Size = size, Fall = fall, Sway = sway, Tumble = tumble, Lo = lo, Hi = hi, Cols = cols, Bob = bob, Glow = glow, Wind = wind };
        static readonly Dictionary<string, Kind> kinds = new Dictionary<string, Kind>
        {
            ["meadow"] = K(Form.Mote, 40, .12, -.12, .7, .6, .3, 7, new[] { 0xfff3a8, 0xffffff, 0xffe680 }, .45), // pollen
            ["autumn"] = K(Form.Leaf, 70, .5, 1.25, 1.4, 2.6, 0, 17, null), // in the colours of the place's own trees
            ["frost"] = K(Form.Mote, 170, .17, 1.6, .55, 1.2, 0, 18, new[] { 0xffffff, 0xeef5ff }), // snow
            ["dusk"] = K(Form.Mote, 46, .2, 0, .9, 0, .4, 5, new[] { 0xfffbe6, 0xfff3b8 }, .6, true), // fireflies
            ["bloom"] = K(Form.Petal, 90, .38, .85, 1.6, 2.2, 0, 16, new[] { 0xf6b6cc, 0xfbd3e0, 0xffffff, 0xf4a9c4 }),
            ["volcano"] = K(Form.Mote, 60, .15, -.8, .6, 1.6, 0, 12, new[] { 0xffb347, 0xff7a2a, 0xffd36b }, 0, true), // embers rising
            ["gloom"] = K(Form.Mote, 38, .18, 0, .8, 0, .3, 4, new[] { 0x9dffcf, 0xd9ecf7, 0xc9b8ff }, .5, true), // pale wisps
            ["bog"] = K(Form.Mote, 34, .13, 0, 1.1, 0, .4, 3.2, new[] { 0xeaff7a, 0xc8ff5a, 0xfff2a0 }, .7, true),
            ["reef"] = K(Form.Mote, 36, .12, -.35, .9, 0, .2, 6, new[] { 0xffffff, 0xd8f6ff, 0xbdeeff }, .3, true), // spray
            ["peaks"] = K(Form.Feather, 44, .34, .45, 1.4, 1.6, 0, 14, new[] { 0xffffff, 0xf2f4fa, 0xdfe6ff }),
            ["junk"] = K(Form.Mote, 40, .1, .25, .9, 1.3, 0, 10, new[] { 0x4a4440, 0x6a625a, 0xffa04a, 0x3a3634 }), // soot and sparks
            ["giants"] = K(Form.Mote, 34, .13, .12, 1.3, .8, .3, 8, new[] { 0xffffff, 0xf4eefa, 0xe8dcf4 }), // thistle down
            ["insects"] = K(Form.Petal, 30, .26, .2, 1.4, 1.4, .3, 9, new[] { 0xffb8d0, 0xfff4f8, 0xffe27a }),
            ["shrooms"] = K(Form.Mote, 42, .14, -.18, .9, 0, .3, 6, new[] { 0xd9ffb0, 0xc9b8ff, 0x9ae8ff }, .5, true), // glowing spores
            ["glacier"] = K(Form.Mote, 70, .12, .35, .8, 1, 0, 12, new[] { 0xffffff, 0xd8f4ff, 0xbfe8ff }, 0, true),
            ["desert"] = K(Form.Mote, 90, .08, .06, .5, 1.6, 0, 4, new[] { 0xf3dca0, 0xe8c27a, 0xfff0c8, 0xd8a468 }, 0, false, 3.2), // sand in the wind
            ["taiga"] = K(Form.Leaf, 55, .2, .3, .9, 1.4, 0, 10, new[] { 0xc9a45a, 0x9aa85a, 0xe0c878, 0x7a9a4a }), // needles
            ["crags"] = K(Form.Mote, 48, .11, -.3, 1, 1.2, 0, 10, new[] { 0xffd36b, 0xffe9a8, 0x7a6a66, 0xff9a4a }, 0, true),
            ["starfall"] = K(Form.Mote, 52, .11, .25, .6, 1.6, 0, 10, new[] { 0xfff2b0, 0xffe066, 0xd6dcff, 0xb9c4ff }, 0, true), // stardust
            ["clockwork"] = K(Form.Mote, 44, .11, -.22, .8, 1.4, 0, 10, new[] { 0xfdf8f0, 0xffffff, 0xffd86a, 0xe8c878 }, 0, true),
            ["roses"] = K(Form.Petal, 56, .3, .6, 1.4, 2.2, 0, 10, new[] { 0xe8344f, 0xff6f9a, 0xffb0c8, 0xc8204a }),
            ["crystal"] = K(Form.Mote, 50, .12, -.18, .6, 2.6, 0, 9, new[] { 0xe6d6ff, 0xffffff, 0xb98cff, 0x9ae6ff }, 0, true),
            ["fae"] = K(Form.Mote, 52, .11, .1, 1.3, 2, .2, 8, new[] { 0xffd6f0, 0xb8fff0, 0xfff2a0, 0xffffff }, .4, true),
            ["jelly"] = K(Form.Mote, 36, .16, -.25, .8, .6, 0, 9, new[] { 0xffffff, 0xe0fff0, 0xffe0f4, 0xf0ffd0 }, .3), // bubbles
            ["paper"] = K(Form.Paper, 44, .2, .45, 1.2, 3, .2, 9, new[] { 0xffffff, 0xffc0d0, 0xc0e8ff, 0xfff0a0, 0xd8f0c0 }, .2),
            ["candy"] = K(Form.Paper, 40, .16, .55, .9, 2.5, .2, 9, new[] { 0xff5f9e, 0x8ee0ff, 0xffe070, 0xa8f0a0, 0xffffff }, .2), // sprinkles
        };
        /// <summary>Where no gulls fly: at night, over fire, sand and the enchanted lands.</summary>
        static readonly HashSet<string> birdless = new HashSet<string> { "dusk", "volcano", "gloom", "desert", "taiga", "crags", "starfall", "clockwork", "roses", "crystal", "fae", "jelly", "paper", "candy" };

        public readonly Shape Shape = new Shape();
        readonly Random rnd = new Random(11); readonly List<Bit> bits = new List<Bit>(); readonly List<Gull> gulls = new List<Gull>(); Kind kind; double t, cx, cz;
        public int Count => bits.Count; public int Birds => gulls.Count;
        double R(double a, double b) => a + rnd.NextDouble() * (b - a);

        /// <summary>The weather of this look, spread about (x, z). No gulls where a storm rages.</summary>
        public void Set(Look look, Field field, double x, double z, bool narrow = false)
        {
            Clear(); Reach = narrow ? 16 : 26; cx = x; cz = z; if (kinds.TryGetValue(look.Id, out kind)) { var cols = kind.Cols ?? look.Leaves; for (int i = 0; i < Math.Min(kind.N, Most); i++) { var p = new Bit { Col = cols[rnd.Next(cols.Length)] }; Place(p, false); bits.Add(p); } }
            if (!birdless.Contains(look.Id) && !(field != null && (field.Storm || field.Blizzard))) for (int i = 0; i < Gulls; i++) { double r = R(15, 31); gulls.Add(new Gull { R = r, H = R(9, 15), W = (i % 3 != 0 ? 1 : -1) * R(4, 6) / r, Phase = R(0, 6.3), A = R(0, 6.3) }); }
        }
        public void Clear() { bits.Clear(); gulls.Clear(); Shape.Clear(); kind = null; }

        void Place(Bit p, bool top)
        {
            p.X = cx + R(-Reach, Reach); p.Z = cz + R(-Reach, Reach); p.Y = !top ? R(kind.Lo, kind.Hi) : kind.Fall > 0 ? kind.Hi + R(0, 2) : kind.Lo + R(0, .3); p.Phase = R(0, 6.3); p.Speed = R(.7, 1.3); p.A = R(0, 6.3); p.B = R(0, 6.3); p.C = R(0, 6.3);
        }

        /// <summary>A moment later, the middle of the view being at (x, z).</summary>
        public void Step(double dt, double x, double z)
        {
            t += dt; cx = x; cz = z; foreach (var g in gulls) g.A += g.W * dt; if (kind == null) return;
            foreach (var p in bits)
            {
                p.Y -= kind.Fall * p.Speed * dt; if (kind.Bob > 0) p.Y += Math.Sin(t * 1.3 * p.Speed + p.Phase) * kind.Bob * dt;
                p.X += (kind.Wind * p.Speed + Math.Sin(t * .9 * p.Speed + p.Phase) * kind.Sway) * dt; p.Z += Math.Cos(t * .7 * p.Speed + p.Phase * 1.3) * kind.Sway * .6 * dt;
                if (p.Y < kind.Lo - .2 || p.Y > kind.Hi + 2.5) Place(p, true);
                p.X -= Math.Round((p.X - cx) / (2 * Reach)) * 2 * Reach; p.Z -= Math.Round((p.Z - cz) / (2 * Reach)) * 2 * Reach; // what is left behind comes in again on the other side
                p.A += kind.Tumble * p.Speed * dt; p.C += kind.Tumble * .7 * p.Speed * dt;
            }
        }

        /// <summary>All of it as one mesh, seen from (ex, ey, ez): what drifts right before the eye is left out.</summary>
        public void Draw(double ex, double ey, double ez)
        {
            Shape.Clear(); foreach (var p in bits)
            {
                double dx = p.X - ex, dy = p.Y - ey, dz = p.Z - ez, near = Math.Min(1, (Math.Sqrt(dx * dx + dy * dy + dz * dz) - 5) / 6); if (near <= 0) continue;
                double s = kind.Size * near * (kind.Glow ? .55 + .45 * Math.Abs(Math.Sin(t * 2.4 * p.Speed + p.Phase)) : 1); int k = kind.Glow ? 2 : 3;
                double ca = Math.Cos(p.A), sa = Math.Sin(p.A), cb = Math.Cos(p.B), sb = Math.Sin(p.B), cc = Math.Cos(p.C), sc = Math.Sin(p.C);
                void V(double x, double y, double z, double nx, double ny, double nz, int kindOf, double shade = 1)
                {
                    double x1 = x * cc - y * sc, y1 = x * sc + y * cc, y2 = y1 * ca - z * sa, z2 = y1 * sa + z * ca, u1 = nx * cc - ny * sc, v1 = nx * sc + ny * cc, v2 = v1 * ca - nz * sa, w2 = v1 * sa + nz * ca;
                    Shape.Vertex(p.X + (x1 * cb + z2 * sb) * s, p.Y + y2 * s, p.Z + (-x1 * sb + z2 * cb) * s, u1 * cb + w2 * sb, v2, -u1 * sb + w2 * cb, p.Col, shade, kindOf);
                }
                switch (kind.Form)
                {
                    case Form.Mote: { int at = Shape.Count; V(.5, 0, 0, 1, 0, 0, k); V(-.5, 0, 0, -1, 0, 0, k); V(0, .5, 0, 0, 1, 0, k); V(0, -.5, 0, 0, -1, 0, k); V(0, 0, .5, 0, 0, 1, k); V(0, 0, -.5, 0, 0, -1, k); foreach (int a in ends) foreach (int b in ups) foreach (int c in sides) Shape.Tri(at + a, at + b, at + c); break; }
                    case Form.Paper: { int at = Shape.Count; V(-.5, 0, -.32, 0, 1, 0, 0); V(.5, 0, -.32, 0, 1, 0, 0); V(.5, 0, .32, 0, 1, 0, 0); V(-.5, 0, .32, 0, 1, 0, 0); Shape.Tri(at, at + 2, at + 1); Shape.Tri(at, at + 3, at + 2); break; }
                    default: // a blade folded along its middle: long for a leaf, round for a petal, narrow for a feather
                        double wide = kind.Form == Form.Petal ? .4 : kind.Form == Form.Feather ? .16 : .27, bend = kind.Form == Form.Petal ? .18 : .1, q = Math.Sqrt(bend * bend + wide * wide);
                        foreach (int side in way) { int at = Shape.Count; double nx = -side * bend / q, ny = wide / q; V(0, 0, -.5, nx, ny, 0, 0, .86); V(side * wide, bend, -.12, nx, ny, 0, 0); V(side * wide * .8, bend * .8, .2, nx, ny, 0, 0); V(0, 0, .55, nx, ny, 0, 0, .92); Shape.Tri(at, at + 1, at + 2); Shape.Tri(at, at + 2, at + 3); }
                        break;
                }
            }
            foreach (var g in gulls) Fly(g);
        }
        static readonly int[] ends = { 0, 1 }, ups = { 2, 3 }, sides = { 4, 5 }, way = { -1, 1 };

        /// <summary>A gull on its round, banked into the turn: a few strokes of the wings, then a glide.</summary>
        void Fly(Gull g)
        {
            double r = g.R + Math.Sin(t * .13 + g.Phase) * 4, dir = Math.Sign(g.W), beat = Math.Max(0, Math.Sin(t * .55 + g.Phase * 2)), flap = .12 + beat * .55 * Math.Sin(t * 9 + g.Phase);
            double x = Math.Cos(g.A) * r, y = g.H + Math.Sin(t * .5 + g.Phase) * .8 + beat * Math.Sin(t * 9 + g.Phase) * .05, z = Math.Sin(g.A) * r, fx = -Math.Sin(g.A) * dir, fz = Math.Cos(g.A) * dir, sx = fz, sz = -fx, bank = dir * .22;
            (double x, double y, double z) P(double side, double up, double ahead) { double a = side * Math.Cos(bank) - up * Math.Sin(bank), b = side * Math.Sin(bank) + up * Math.Cos(bank); return (x + sx * a + fx * ahead, y + b, z + sz * a + fz * ahead); }
            void Tri((double x, double y, double z) a, (double x, double y, double z) b, (double x, double y, double z) c, int rgb, double ny, double shade = 1) { int at = Shape.Count; Shape.Vertex(a.x, a.y, a.z, 0, ny, 0, rgb, shade); Shape.Vertex(b.x, b.y, b.z, 0, ny, 0, rgb, shade); Shape.Vertex(c.x, c.y, c.z, 0, ny, 0, rgb, shade); Shape.Tri(at, at + 1, at + 2); }
            var beak = P(0, 0, .62); var tail = P(0, .02, -.56); var fan0 = P(-.13, .03, -.74); var fan1 = P(.13, .03, -.74); // the body: a slim spindle, white above and grey below
            foreach (int s in way) { var flank = P(.15 * s, 0, .08); var back = P(0, .13, .04); var belly = P(0, -.12, .06); Tri(beak, flank, back, 0xffffff, 1); Tri(tail, back, flank, 0xffffff, 1); Tri(beak, belly, flank, 0xdfe5ee, -1); Tri(tail, flank, belly, 0xdfe5ee, -1); }
            Tri(tail, fan0, fan1, 0xffffff, 1); Tri(beak, P(0, .035, .5), P(.03, -.02, .5), 0xf5a63a, 1); Tri(beak, P(0, .035, .5), P(-.03, -.02, .5), 0xf5a63a, 1);
            foreach (int s in way) // an inner wing that rises and an outer one that lags behind it
            {
                double c1 = Math.Cos(flap), s1 = Math.Sin(flap), low = flap - .25 - beat * .3 * Math.Cos(t * 9 + g.Phase), c2 = Math.Cos(low), s2 = Math.Sin(low);
                var root0 = P(.08 * s, .03, .24); var root1 = P(.08 * s, .03, -.2); var bend0 = P((.08 + .62 * c1) * s, .03 + .62 * s1, .3); var bend1 = P((.08 + .62 * c1) * s, .03 + .62 * s1, -.1); var tip = P((.08 + .62 * c1 + .72 * c2) * s, .03 + .62 * s1 + .72 * s2, -.06); var dark0 = P((.08 + .62 * c1 + .46 * c2) * s, .03 + .62 * s1 + .46 * s2, .14); var dark1 = P((.08 + .62 * c1 + .46 * c2) * s, .03 + .62 * s1 + .46 * s2, -.08);
                Tri(root0, bend0, bend1, 0xeef1f5, 1); Tri(root0, bend1, root1, 0xeef1f5, 1); Tri(bend0, dark0, dark1, 0xeef1f5, 1); Tri(bend0, dark1, bend1, 0xeef1f5, 1); Tri(dark0, tip, dark1, 0x4a505c, 1);
            }
        }
    }
}
