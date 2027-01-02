using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- no suddens: when a limb is to be somewhere else all at once (a blow he had no time for, a spell, a shove), it sets out from where it was seen last and is there a tenth of a second later. What moves steadily, however fast, is left alone ---- */

        sealed class Sudden { public float X, Y, Z, RX, RY, RZ, SX, SY, SZ, DX, DY, DZ, Turned, Moved, Grown; public bool Known, Mine, Bears; public double Age = 9, A, B, C, D = 1, OX, OY, OZ, PX, PY, PZ; }
        Sudden[] suddens; double striving; int trunkAt, stepNo, settledNo = -9;
        static readonly System.Collections.Generic.HashSet<string> Settling = new System.Collections.Generic.HashSet<string> { "body", "skirt", "headB", "headP", "armL", "armR", "elbowL", "elbowR", "wristL", "wristR", "legL", "legR", "kneeL", "kneeR", "leg0", "leg1", "leg2", "leg3", "shin0", "shin1", "shin2", "shin3", "wingL", "wingR" };
        const double Settles = .13;

        void Settle(Fighter f, double dt)
        {
            if (suddens == null) { suddens = new Sudden[Bones.Length]; trunkAt = Model.Find("body"); for (int i = 0; i < suddens.Length; i++) { string n = Model.Bones[i].Name; suddens[i] = new Sudden { Mine = Settling.Contains(n), Bears = n == "body" || n.StartsWith("leg") || n.StartsWith("knee") || n.StartsWith("shin") }; } }
            if (dt <= 0 || rig == "engine") return; bool ticking = (Race == "gear" || Fours > .1) && atk <= 0 && special <= 0 && wind <= 0; striving = f.HowlA > 0 || f.Attacking > 0 || atk > 0 || special > 0 || wind > .05 || air > .05 ? .25 : striving - dt; bool calm = settledNo != stepNo - 1; settledNo = stepNo; double slow = Math.Max(1, dt * 60);
            for (int i = 0; i < suddens.Length; i++)
            {
                var j = suddens[i]; if (!j.Mine) continue; var p = Bones[i]; float x = p.X, y = p.Y, z = p.Z, rx = p.RX, ry = p.RY, rz = p.RZ, sx = p.SX, sy = p.SY, sz = p.SZ;
                if (j.Known && !calm && !ticking)
                {
                    float dx = Near(rx - j.RX), dy = Near(ry - j.RY), dz = Near(rz - j.RZ), turned = Math.Abs(dx) + Math.Abs(dy) + Math.Abs(dz), moved = Math.Abs(x - j.X) + Math.Abs(y - j.Y) + Math.Abs(z - j.Z), grown = Math.Abs(sx - j.SX) + Math.Abs(sy - j.SY) + Math.Abs(sz - j.SZ), jerk = Math.Abs(dx - j.DX) + Math.Abs(dy - j.DY) + Math.Abs(dz - j.DZ);
                    double much = j.Bears && striving <= 0 && m > .25 ? (i == trunkAt ? 2.5 : 99) : 1; bool leaps = jerk > .14 * slow * much && jerk > 1.2 * j.Turned + .05, slips = moved > .07 * slow * much && moved > 2 * j.Moved + .03 || Race == "jelly" && grown > .15 * slow && grown > 2 * j.Grown + .05;
                    if (leaps) { Turn(j.RX, j.RY, j.RZ, out float e, out float ff, out float g, out float h); Turn(rx, ry, rz, out float n, out float o, out float q0, out float r); double by = 2 * Math.Acos(Math.Min(1, Math.Abs(e * n + ff * o + g * q0 + h * r))); if (turned > by * 1.8f) turned = (float)by; leaps = by > .1 * slow; } // the same turn can be said in two ways
                    if (leaps || slips)
                    {   // from where he was seen: (what was left of the last one) after the last pose, seen from the new pose, and on the way he was going
                        double k = Lasting(j), a = j.A * k, b = j.B * k, c = j.C * k, d = 1 + (j.D - 1) * k, l = 1 / Math.Sqrt(a * a + b * b + c * c + d * d + 1e-12); a *= l; b *= l; c *= l; d *= l;
                        float on = j.Turned < .8f ? .85f : 0; Turn(j.RX + j.DX * on, j.RY + j.DY * on, j.RZ + j.DZ * on, out float e, out float ff, out float g, out float h); Times(a, b, c, d, e, ff, g, h, out a, out b, out c, out d); Turn(rx, ry, rz, out e, out ff, out g, out h); Times(a, b, c, d, -e, -ff, -g, h, out a, out b, out c, out d);
                        if (d < 0) { a = -a; b = -b; c = -c; d = -d; } j.A = a; j.B = b; j.C = c; j.D = d; j.OX = j.OX * k + j.X - x; j.OY = j.OY * k + j.Y - y; j.OZ = j.OZ * k + j.Z - z; j.PX = j.PX * k + j.SX - sx; j.PY = j.PY * k + j.SY - sy; j.PZ = j.PZ * k + j.SZ - sz; j.Age = 0;
                    }
                    j.Turned = turned; j.Moved = moved; j.Grown = grown; j.DX = dx; j.DY = dy; j.DZ = dz;
                }
                else { j.Age = 9; j.Turned = j.Moved = j.Grown = j.DX = j.DY = j.DZ = 0; }
                j.Known = true; j.X = x; j.Y = y; j.Z = z; j.RX = rx; j.RY = ry; j.RZ = rz; j.SX = sx; j.SY = sy; j.SZ = sz;
                if (j.Age >= Settles) continue; double q = Lasting(j);
                if (j.D < .99999) { double a = j.A * q, b = j.B * q, c = j.C * q, d = 1 + (j.D - 1) * q, l = 1 / Math.Sqrt(a * a + b * b + c * c + d * d + 1e-12); Turn(rx, ry, rz, out float e, out float ff, out float g, out float h); Times(a * l, b * l, c * l, d * l, e, ff, g, h, out a, out b, out c, out d); Say(p, new Axes(new Vec(1 - 2 * (b * b + c * c), 2 * (a * b + d * c), 2 * (a * c - d * b)), new Vec(2 * (a * b - d * c), 1 - 2 * (a * a + c * c), 2 * (b * c + d * a)), new Vec(2 * (a * c + d * b), 2 * (b * c - d * a), 1 - 2 * (a * a + b * b)))); }
                p.X += (float)(j.OX * q); p.Y += (float)(j.OY * q); p.Z += (float)(j.OZ * q); p.SX += (float)(j.PX * q); p.SY += (float)(j.PY * q); p.SZ += (float)(j.PZ * q); j.Age += dt;
            }
        }
        /// <summary>Sets a bone to these axes. Every turn can be said in two ways: it is said in the one nearer to how the pose had it, for others read the numbers after this.</summary>
        static void Say(Pose p, in Axes a)
        {
            float ry = (float)Math.Asin(Clamp(a.Z.X, -1, 1)), rx = (float)Math.Atan2(-a.Z.Y, a.Z.Z), rz = (float)Math.Atan2(-a.Y.X, a.X.X), half = (float)Math.PI, x = Near(rx - p.RX), y = Near(ry - p.RY), z = Near(rz - p.RZ), u = Near(rx + half - p.RX), v = Near(half - ry - p.RY), w = Near(rz + half - p.RZ);
            if (Math.Abs(u) + Math.Abs(v) + Math.Abs(w) < Math.Abs(x) + Math.Abs(y) + Math.Abs(z)) { x = u; y = v; z = w; } p.RX += x; p.RY += y; p.RZ += z;
        }
        static float Near(float a) { while (a > 3.14159265f) a -= 6.28318531f; while (a < -3.14159265f) a += 6.28318531f; return a; }
        static double Lasting(Sudden j) { double u = Clamp(j.Age / Settles), v = 1 - u; return v * v * (1 + 2 * u); }
        static void Times(double ax, double ay, double az, double aw, double bx, double by, double bz, double bw, out double x, out double y, out double z, out double w)
        {
            x = aw * bx + ax * bw + ay * bz - az * by; y = aw * by - ax * bz + ay * bw + az * bx; z = aw * bz + ax * by - ay * bx + az * bw; w = aw * bw - ax * bx - ay * by - az * bz;
        }
    }
}
