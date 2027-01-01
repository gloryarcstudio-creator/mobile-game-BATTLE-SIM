using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>A fighter turned into a frog: it sits, blinks, puffs its throat and looks about, and now and then hops where it is, legs trailing. A crown on its head, and on its back a kerchief in its army's colour.</summary>
    public sealed partial class Conjured
    {
        readonly Dictionary<Fighter, double> frogs = new Dictionary<Fighter, double>();

        void Frog(Fighter u)
        {
            frogs.TryGetValue(u, out double age); frogs[u] = age += tick; double own = Own(u), beat = 1.35 + .25 * own, t = (age + own * .6) / beat, p = Frac(t); int hop = (int)Math.Floor(t);
            // one hop: gathers himself, flies, lands and settles; the rest of the time he sits
            double jump = p < .58 ? 0 : Clamp((p - .58) / .34), air = Math.Sin(jump * Math.PI), high = .4 * air, gather = Soft(Clamp((p - .42) / .14)) * (1 - Soft(Clamp((p - .58) / .05))), land = p > .92 ? Math.Sin((p - .92) / .08 * Math.PI) : 0, squat = Math.Max(gather, land);
            double pop = age < .34 ? Math.Max(.05, 1 - Math.Exp(-age * 16) * Math.Cos(age * 26)) : 1, left = u.FrogT, swell = left < .3 ? 1 + .22 * Math.Sin((.3 - left) * 42) * (1 - left / .3) : 1, size = 1.12 * pop * swell, turn = u.Face + .35 * Math.Sin(hop * 2.1 + own * 9) + (jump > 0 ? .35 * (Math.Sin((hop + 1) * 2.1 + own * 9) - Math.Sin(hop * 2.1 + own * 9)) * Soft(jump) : 0);
            double breath = Math.Sin(now * 2.2 + own * 6), rear = .46 - .2 * squat + (jump > 0 ? .5 * Math.Cos(jump * Math.PI) * Math.Sin(jump * Math.PI) * 2 - .28 * air : 0), pelvis = .175 - .045 * squat + .005 * breath + .1 * air, c = Math.Cos(turn), s = Math.Sin(turn), cr = Math.Cos(rear), sr = Math.Sin(rear);
            (double x, double y, double z) World(double x, double y, double z) => (u.X + (c * x + s * z) * size, u.Y + (y + high) * size, u.Z + (c * z - s * x) * size);
            (double x, double y, double z) Of(double x, double y, double z) => World(x, pelvis + y * cr + z * sr, -.16 + z * cr - y * sr); // from the body's space
            void Piece(string name, double x, double y, double z, double tilt, double yaw = 0, double wide = 1, double tall = 1, double deep = 1, int paint = 0xffffff, double roll = 0) { var q = Of(x, y, z); Put(name, q.x, q.y, q.z, turn + yaw, tilt, roll, size * wide, size * tall, size * deep, paint); }
            double flat = 1 - .12 * squat; Piece("frogbody", 0, 0, 0, -rear, 0, 1 + .1 * squat, flat, 1); Piece("frogscarf", 0, 0, 0, -rear, 0, 1 + .1 * squat, flat, 1, Colours[u.Team][0]);
            double look = .4 * Math.Tanh(3 * Math.Sin(now * .9 + own * 20)) * (1 - Math.Max(gather, air)), nod = -.04 * breath - .12 * air + .12 * squat; Piece("froghead", 0, .05, .4, nod, look, 1, 1, 1, 0xffffff, .12 * Math.Sin(now * .7 + own * 11)); // the head stays level
            double croak = Math.Max(0, Math.Sin(now * 1.7 + own * 15) - .35) / .65, puff = .75 + .15 * Math.Sin(now * 9 + own) + .75 * croak * (.75 + .25 * Math.Sin(now * 38)); Piece("frogthroat", 0, -.03, .43, 0, look * .7, puff, .8 * puff, .5 + .5 * puff);
            if (Frac(now * .37 + own * 3) < .05 || squat > .75 || age < .5) Piece("froglid", 0, .05, .4, nod, look, 1, 1, 1, 0xffffff, .12 * Math.Sin(now * .7 + own * 11));

            const double bone = .27; double trail = Clamp(jump * 5) * (1 - Soft(Clamp((jump - .5) / .42)));
            for (int i = -1; i < 2; i += 2)
            {
                var hip = Of(i * .17, -.04, .02); var heel = World(i * (.3 - .1 * trail), .03 + (trail > 0 ? -.05 * trail : 0) + .045 * (air - trail), -.2 - .42 * trail + .08 * air); if (jump <= 0) heel = World(i * .3, .012, -.2);
                Joint("frogthigh", "frogshin", hip, heel, i * .55, .5, 1); double yaw = turn + i * (.5 - .4 * trail); Put("frogfoot", heel.x, heel.y - .02 * size, heel.z, yaw, Math.Min(1.25 * trail, Math.Asin(Math.Min(.95, Math.Max(0, (heel.y - u.Y) / (.28 * size))))), 0, size); // the toes leave the ground last
                var shoulder = Of(i * .17, -.03, .36); var palm = jump > 0 ? World(i * (.2 + .05 * air), .03 + .14 * air, .3 + .2 * air * Math.Cos(jump * Math.PI * .5 + .3)) : World(i * .24, .012, .27); Joint("frogarm", "frogarm", shoulder, palm, i * .9, .2, -.5); Put("froghand", palm.x, palm.y, palm.z, turn + i * .35, .5 * air, 0, size);
            }
            // a limb of two bones from a to z, its knee towards (side, up, ahead)
            void Joint(string upper, string lower, (double x, double y, double z) a, (double x, double y, double z) z, double side, double up, double ahead)
            {
                double k = upper == lower ? .68 : 1, l1 = bone * k * size, dx = z.x - a.x, dy = z.y - a.y, dz = z.z - a.z, d = Math.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-9, stretch = Math.Max(1, d / (l1 * 1.98)); dx /= d; dy /= d; dz /= d; double half = d / 2, off = Math.Sqrt(Math.Max(0, Sq(l1 * stretch) - half * half));
                double px = c * side + s * ahead, py = up, pz = c * ahead - s * side, dot = px * dx + py * dy + pz * dz; px -= dot * dx; py -= dot * dy; pz -= dot * dz; double l = Math.Sqrt(px * px + py * py + pz * pz) + 1e-9, kx = a.x + dx * half + px / l * off, ky = a.y + dy * half + py / l * off, kz = a.z + dz * half + pz / l * off; if (upper == lower) upper = "frogarm";
                Bone(upper, a.x, a.y, a.z, kx, ky, kz, k * stretch, 1); Bone(lower, kx, ky, kz, z.x, z.y, z.z, k * stretch, upper == lower ? .72 : 1);
            }
            void Bone(string piece, double x, double y, double z, double tx, double ty, double tz, double len, double thick) { double dx = tx - x, dy = ty - y, dz = tz - z; Put(piece, x, y, z, Math.Atan2(dx, dz), -Math.Atan2(dy, Math.Sqrt(dx * dx + dz * dz) + 1e-9), 0, size * thick, size * thick, size * len); }
        }
    }
}
