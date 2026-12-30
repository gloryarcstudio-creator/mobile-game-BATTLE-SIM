using System;

namespace BattleSim.Core
{
    /// <summary>
    /// What is thrown for the winner: paper, gold foil or petals from two cannons at the edges of the view, stars that drift down, or three fireworks,
    /// whichever effect is worn in the shop. It hangs about the place the camera looks at and throws dice of its own.
    /// </summary>
    public sealed class Confetti
    {
        struct Piece { public double X, Y, Z, VX, VY, VZ, Phase, Speed, A, B, C, Wait; public int Rgb; }
        public const int Most = 150; public const double Life = 5.5;
        readonly Piece[] all = new Piece[Most]; readonly Random rnd = new Random(23); double t = 1e9; Scrap form; double size; bool glow;

        public readonly Shape Shape = new Shape();
        public bool Falling => t <= Life;
        double R(double a, double b) => a + rnd.NextDouble() * (b - a);

        /// <summary>style: an effect of the shop (confetti, gold, petals, stars, salute). half: half the width of the view on the ground, metres; (ax, az): to the right on it.</summary>
        public void Burst(string style, int army, double half, double ax, double az)
        {
            int[] cols; form = Scrap.Paper; size = .36; glow = false; string how = "cannon";
            switch (style)
            {
                case "gold": cols = new[] { 0xffd23f, 0xffe68a, 0xf5b324, 0xffffff, 0xe29a12, army }; size = .26; break;
                case "petals": cols = new[] { 0xff9ec7, 0xffc7de, 0xffffff, 0xff7eb6, 0xf7b2d9, army }; form = Scrap.Petal; size = .42; break;
                case "stars": cols = new[] { 0xffd23f, 0xffffff, 0xbfe3ff, 0xfff1a8, army }; form = Scrap.Star; size = .5; how = "sky"; break;
                case "salute": cols = new[] { 0xffd23f, 0xffffff, 0xff7eb6, 0x5ee07a, 0xffa53d, army }; form = Scrap.Mote; size = .26; glow = true; how = "bang"; break;
                default: cols = new[] { 0xffd23f, 0xffffff, 0xff7eb6, 0x5ee07a, 0xffa53d, army, army }; break;
            }
            t = 0; half = Math.Max(2.4, Math.Min(11, half)); double close = Math.Min(1, .4 + half / 15); size *= Math.Min(1, close + .2); var shells = new (double x, double y, double z, int rgb)[3]; for (int i = 0; i < 3; i++) shells[i] = (R(-.6, .6) * half, R(6, 9) * close + 1, R(-3, 1) * close, cols[rnd.Next(cols.Length)]);
            for (int i = 0; i < Most; i++)
            {
                var p = new Piece { Phase = R(0, 6.3), Speed = R(.7, 1.4), A = R(0, 6.3), B = R(0, 6.3), C = R(0, 6.3), Rgb = cols[rnd.Next(cols.Length)] };
                if (how == "cannon") { double side = i % 2 == 0 ? -1 : 1, d = half * R(.8, 1.05), k = R(.25, .6); p.X = side * ax * d; p.Z = side * az * d; p.Y = R(.5, 2); p.VX = -p.X * k; p.VZ = -p.Z * k; p.VY = R(10, 16); p.Wait = R(0, .25); }
                else if (how == "sky") { p.X = R(-1.2, 1.2) * half; p.Z = R(-1.2, 1.2) * half; p.Y = R(2, 17) * close; p.VX = R(-.5, .5); p.VZ = R(-.5, .5); p.VY = R(-1, 0); p.Wait = R(0, .8); }
                else { var s = shells[i % 3]; double u = R(-1, 1), a = R(0, 6.3), q = Math.Sqrt(1 - u * u), v = R(8, 12) * close; p.X = s.x; p.Y = s.y; p.Z = s.z; p.VX = q * Math.Cos(a) * v; p.VZ = q * Math.Sin(a) * v; p.VY = u * v + 3; p.Wait = i % 3 * .55; if (rnd.NextDouble() < .7) p.Rgb = s.rgb; }
                all[i] = p;
            }
        }
        public void Clear() { t = 1e9; Shape.Clear(); }

        public void Step(double dt)
        {
            if (!Falling) return; t += dt; double drag = Math.Exp(-1.6 * dt); for (int i = 0; i < Most; i++)
            {
                ref var p = ref all[i]; if (t < p.Wait) continue; p.VY = Math.Max((p.VY - 14 * dt) * drag, -1.6 * p.Speed); p.VX *= drag; p.VZ *= drag; // paper flutters down slowly
                p.X += (p.VX + Math.Sin(t * 2.2 * p.Speed + p.Phase) * .9) * dt; p.Y += p.VY * dt; p.Z += (p.VZ + Math.Cos(t * 1.7 * p.Speed + p.Phase) * .6) * dt; if (p.Y < .06) { p.Y = .06; p.VX = p.VZ = 0; continue; }
                p.A += 5 * p.Speed * dt; p.C += 3.3 * p.Speed * dt;
            }
        }

        /// <summary>All of it as one mesh about (x, z).</summary>
        public void Draw(double x, double z)
        {
            Shape.Clear(); if (!Falling) return; double k = Math.Min(1, (Life - t) / .6) * size; if (k <= 0) return;
            for (int i = 0; i < Most; i++) { var p = all[i]; if (t < p.Wait) continue; bool lies = p.Y <= .06; Sketch.Bit(Shape, form, x + p.X, p.Y, z + p.Z, lies ? 0 : p.A, p.B, lies ? 0 : p.C, glow ? k * (.6 + .4 * Math.Sin(t * 9 + p.Phase)) : k, p.Rgb, glow); }
        }
    }
}
