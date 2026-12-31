using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>
    /// What the fighters throw, plant and conjure, and the signs over their heads: arrows and axes in flight, nets, hooks, falcons, swarms, spore clouds,
    /// burning ground, beds of flowers, walls of ice, lightning, a kraken's tentacles, a charmed one's heart. It only reads the battle and draws everything
    /// anew each frame into two shapes. The pieces come from tools/unity/export-fixtures.js (those whose names begin with x).
    /// </summary>
    public sealed class Conjured
    {
        /// <summary>Solid things (they cast shadows), and what glows or lies flat (it does not).</summary>
        public readonly Shape Solid = new Shape(), Light = new Shape();
        readonly Dictionary<string, ModelData.Mesh> kit; double now, ex, ey, ez; Battle b;
        const double Tau = Math.PI * 2; const int Gold = 0xffd23f, Pink = 0xff8fc8, Violet = 0xb98cff;

        public Conjured(PropData pieces) { kit = pieces.All; }
        /// <summary>Takes what is soft: spores that hang in the air.</summary>
        public Effects Fx;
        public void Clear() { Solid.Clear(); Light.Clear(); b = null; }

        /// <summary>All of it as it is now, seen from (eyeX, eyeY, eyeZ); clock: any steadily running time.</summary>
        public void Draw(Battle battle, double clock, double eyeX, double eyeY, double eyeZ)
        {
            Solid.Clear(); Light.Clear(); b = battle; now = clock; ex = eyeX; ey = eyeY; ez = eyeZ;
            Flying(); Ground(); Sky(); foreach (var u in b.Fighters) if (!u.Dead && !u.Removed && !u.Under && u.Inside == null) Signs(u);
        }

        /* ---- helpers ---- */
        static double H(int i, int k = 0) => Sketch.H(i, k);
        static double Frac(double v) => v - Math.Floor(v);
        static double Clamp(double v) => Math.Max(0, Math.Min(1, v));
        /// <summary>A number that stays with him, so that his signs do not all move together.</summary>
        static double Own(Fighter u) => Frac(u.R * 7.3 + u.MaxHp * .137 + u.HomeX * .71 + u.HomeZ * .37);
        void Put(string piece, double x, double y, double z, double yaw = 0, double tilt = 0, double roll = 0, double size = 1, int paint = 0xffffff, bool light = false) => Put(piece, x, y, z, yaw, tilt, roll, size, size, size, paint, light);
        void Put(string piece, double x, double y, double z, double yaw, double tilt, double roll, double sx, double sy, double sz, int paint = 0xffffff, bool light = false)
        {
            if (!kit.TryGetValue(piece, out var m)) throw new KeyNotFoundException("no such piece: " + piece); (light ? Light : Solid).Put(m, x, y, z, yaw, tilt, roll, Math.Max(1e-3, sx), Math.Max(1e-3, sy), Math.Max(1e-3, sz), paint);
        }
        /// <summary>The same, flying along (dx, dy, dz).</summary>
        void Fly(string piece, double x, double y, double z, double dx, double dy, double dz, double roll = 0, double size = 1, int paint = 0xffffff) => Put(piece, x, y, z, Math.Atan2(dx, dz), -Math.Atan2(dy, Math.Sqrt(dx * dx + dz * dz) + 1e-9), roll, size, paint);
        void Blob(double x, double y, double z, double r, int rgb, int kind = 0) => Effects.Ball(Light, x, y, z, r, rgb, kind);
        void Streak(double x, double y, double z, double dx, double dy, double dz, double len, double w, int rgb) { double l = Math.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-9; Effects.Dart(Light, x, y, z, dx / l, dy / l, dz / l, len, w, rgb, 2); }
        void Ring(double x, double z, double r, double w, int rgb, double y = .055, int n = 30, int kind = 2) => Sketch.Arc(Light, x, y, z, Math.Max(0, r - w), r, 0, Tau, n, rgb, kind);
        /// <summary>Turned to the eye.</summary>
        double Facing(double x, double z) => Math.Atan2(ex - x, ez - z);

        /* ---- in flight ---- */
        void Flying()
        {
            foreach (var p in b.Arrows)
            {
                double s = p.Progress; (double x, double y, double z) At(double t) => (p.SX + (p.TX - p.SX) * t, p.SY * (1 - t) + p.Peak * 4 * t * (1 - t), p.SZ + (p.TZ - p.SZ) * t); var a = At(s); var q = At(Math.Min(1, s + .02)); double dx = q.x - a.x, dy = q.y - a.y, dz = q.z - a.z; if (s >= .98) { dx = p.TX - p.SX; dz = p.TZ - p.SZ; dy = -p.SY - p.Peak * 4; } double spin = p.Time * 7 + p.SX;
                switch (p.Kind)
                {
                    case "arrow":
                        Fly("xarrow", a.x, a.y, a.z, dx, dy, dz, 0, 1.15); Tail(p, s, At, p.Fire ? .16 : .09, p.Fire ? .05 : .014, p.Fire ? 0xff9a2a : 0xffffff);
                        if (p.Fire) { Blob(a.x, a.y, a.z, .15, 0xffe27a, 2); Sketch.Tongue(Light, now, a.x, a.y, a.z, .13, .45, 0xf4511a, 0xffe47a, spin); } break;
                    case "dart": Fly("xdart", a.x, a.y, a.z, dx, dy, dz, 0, 1.25); Tail(p, s, At, .07, .02, 0xa6e06a); break;
                    case "seed": Fly("xseed", a.x, a.y, a.z, dx, dy, dz, spin * 3, 1.2); break;
                    case "shard": Fly("xneedle", a.x, a.y, a.z, dx, dy, dz, spin, .95, 0xb67cff); Tail(p, s, At, .08, .03, 0xe0c4ff); break;
                    case "ice":
                        if (p.Source != null && p.Source.Def.Stats.ContainsKey("shrT")) { Put("xstar", a.x, a.y, a.z, Facing(a.x, a.z), 0, now * 5, .2, 0xffb3ea, true); Tail(p, s, At, .1, .045, 0xffd6f4); } // a fairy's spark
                        else { Fly("xneedle", a.x, a.y, a.z, dx, dy, dz, spin, 1.15, 0xaee4ff); Tail(p, s, At, .09, .035, 0xf0fbff); } break;
                    case "axe": Put("xaxe", a.x, a.y, a.z, Math.Atan2(p.TX - p.SX, p.TZ - p.SZ), p.Time * 16, 0, 1.15); break;
                    case "boulder": Put("boulder", a.x, a.y, a.z, spin * .3, p.Time * 5, 0, .38); break;
                    case "hive": Put("xhive", a.x, a.y, a.z, spin, p.Time * 4, 0, 1.1); for (int j = 0; j < 4; j++) Sketch.Bee(Light, now, a.x, a.y, a.z, .5, j, .8); break;
                    case "spore": Put("xspore", a.x, a.y, a.z, spin, p.Time * 5, 0, 1.15); Tail(p, s, At, .1, .06, 0xe6d8b0); break;
                    case "net": Put("xnet", a.x, a.y, a.z, p.Time * 6, .12 * Math.Sin(p.Time * 9), 0, .35 + .85 * Math.Min(1, s * 1.8)); break;
                    case "trap": Put("xtrap0", a.x, a.y, a.z, spin, p.Time * 6, 0, 1); break;
                    case "glob": { double w = Math.Sin(p.Time * 18) * .05; Put("xball", a.x, a.y, a.z, spin, 0, 0, .25 + w, .23 - w, .25 + w, 0x7fe05a); Tail(p, s, At, .1, .06, 0x9ef07a); break; }
                    case "fire": // a ball of fire with a tail behind it, one flame inside another
                        {
                            double l = Math.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-9, beat = 1 + .08 * Math.Sin(now * 31 + spin); dx /= -l; dy /= -l; dz /= -l; double gone = s * Math.Sqrt((p.TX - p.SX) * (p.TX - p.SX) + (p.TZ - p.SZ) * (p.TZ - p.SZ)), tail = Math.Min(1, .25 + gone * .6); // the tail grows as it flies
                            Effects.Comet(Light, a.x, a.y, a.z, dx, dy, dz, .25 * beat, .3 + .95 * tail, .13 * Math.Sin(now * 19 + spin), spin, 0xff8a1f, 0xff8a1f, 0xf4511a, 0xd8300f, 2);
                            Effects.Comet(Light, a.x - dx * .1, a.y - dy * .1, a.z - dz * .1, dx, dy, dz, .19, .24 + .46 * tail, .06 * Math.Sin(now * 23 + spin), spin, 0xfffbe0, 0xffe88a, 0xffc93a, 0xffa02a, 2); break;
                        }
                    default: Blob(a.x, a.y, a.z, .16, 0xffffff); break;
                }
            }
            foreach (var p in b.Bolts) { Fly("xbolt", p.X, 1.45, p.Z, p.UX, 0, p.UZ, now * 9, 1.15); Streak(p.X - p.UX * 1.5, 1.45, p.Z - p.UZ * 1.5, p.UX, 0, p.UZ, .9, .035, 0xffffff); }
            foreach (var p in b.Shots) { double y = 1 - (1 - p.Left / p.Far) * .35; Put("xball", p.X, y, p.Z, 0, 0, 0, .14, 0x3a3d46); Streak(p.X - p.UX * .75, y, p.Z - p.UZ * .75, p.UX, 0, p.UZ, .7, .07, 0xffe0a0); }
            foreach (var h in b.Hooks)
            {
                double dx = h.X - h.HX, dy = h.Y - h.HY, dz = h.Z - h.HZ, l = Math.Sqrt(dx * dx + dy * dy + dz * dz); if (l > .05) { Sketch.Rope(Solid, h.HX, h.HY, h.HZ, h.X, h.Y, h.Z, h.Phase == 0 ? .1 * l * .3 : 0, .03, 0xc7a56e, 7); Fly("xhook", h.X, h.Y, h.Z, dx, dy, dz, 0, 1.2); }
            }
            foreach (var p in b.Falcons)
            {
                double dx = p.Target.X - p.X0, dz = p.Target.Z - p.Z0, l = Math.Max(1, Math.Sqrt(dx * dx + dz * dz)); (double x, double y, double z) At(double k) { double arc = Math.Sin(k * Math.PI) * Math.Min(3, l * .25) * p.Side; return (p.X0 + dx * k - dz / l * arc, p.Y0 + (1.6 - p.Y0) * k + Math.Sin(k * Math.PI) * 2.5, p.Z0 + dz * k + dx / l * arc); }
                double t = p.Progress; var a = At(t); var q = At(Math.Min(1, t + .03)); double vx = q.x - a.x, vy = q.y - a.y, vz = q.z - a.z, yaw = Math.Atan2(vx, vz), tilt = -Math.Atan2(vy, Math.Sqrt(vx * vx + vz * vz) + 1e-9), flap = t > .7 ? -.75 : .55 * Math.Sin(now * 22), bank = -.35 * p.Side; Put("xfalcon", a.x, a.y, a.z, yaw, tilt, bank, 1.25);
                foreach (int s in new[] { 1, -1 }) { double r = bank + s * flap, c = Math.Cos(yaw), n = Math.Sin(yaw), o = .12 * s; Put("xfalconwing", a.x + c * o, a.y + .04, a.z - n * o, yaw, tilt, r, 1.35 * s, 1.35, 1.35); }
            }
            foreach (var p in b.Planes) { double y = 1.55 + .06 * Math.Sin(now * 5 + p.HX); Put("xplane", p.X, y, p.Z, Math.Atan2(p.UX, p.UZ), .06 * Math.Sin(now * 4), p.Ph == 1 ? -.6 * p.Side : .1 * Math.Sin(now * 6), 1.25); Streak(p.X - p.UX * 1.2, y, p.Z - p.UZ * 1.2, p.UX, 0, p.UZ, .55, .02, 0xffffff); }
            foreach (var g in b.Gums) { double r = .16 + .2 * Clamp(g.T * 2.2), w = .03 * Math.Sin(now * 11 + g.X); Put("xball", g.X, g.Y, g.Z, Facing(g.X, g.Z), 0, 0, r + w, r - w, r + w, Pink); }
            int i = 0; foreach (var c in b.Candies)
            {
                double f = Clamp(c.T / .4); int col = new[] { 0xff6f91, 0x5fc8f0, 0xffc93c, 0x8ed45a }[(int)(H((int)(c.X0 * 50 + c.Z0 * 90)) * 4) & 3]; i++;
                Put("xcandy", c.X0 + (c.X - c.X0) * f, .15 + 1.1 * (1 - f) + 1.4 * f * (1 - f) + (f >= 1 ? .04 * Math.Abs(Math.Sin(now * 5 + i)) : 0), c.Z0 + (c.Z - c.Z0) * f, i * 1.7 + now * (f < 1 ? 9 : .8), 0, f < 1 ? now * 12 : .2, 1.2, col);
            }
            foreach (var r in b.Rolls) Put("boulder", r.X, .62, r.Z, Math.Atan2(r.UX, r.UZ), r.Ang, 0, .5);
        }
        /// <summary>A few streaks left hanging behind it on its way.</summary>
        void Tail(Arrow p, double s, Func<double, (double x, double y, double z)> at, double back, double w, int rgb)
        {
            double step = back / Math.Max(.15, p.T); for (int j = 1; j <= 3; j++) { double k = s - step * j * .8; if (k < 0) return; var a = at(k); var q = at(k + step * .5); Streak(a.x, a.y, a.z, q.x - a.x, q.y - a.y, q.z - a.z, Math.Sqrt((q.x - a.x) * (q.x - a.x) + (q.y - a.y) * (q.y - a.y) + (q.z - a.z) * (q.z - a.z)) + .02, w * (1.15 - j * .25), rgb); }
        }

        /* ---- on the ground ---- */
        void Ground()
        {
            foreach (var t in b.Traps) Put("xtrap0", t.X, 0, t.Z, t.X * 3, 0, 0, 1);
            foreach (var s in b.Swarms)
            {
                double k = Clamp(s.T * 2), r = s.R * k; Sketch.Hoop(Light, s.X, .05, s.Z, r, .03, 0xffc93a, 26, 2); int n = 12 + (int)(s.R * 7); for (int j = 0; j < n; j++) Sketch.Bee(Light, now, s.X, .35 + 1.5 * Frac(j * .61), s.Z, r * (.15 + .82 * Frac(j * .37)), j, 1);
            }
            foreach (var c in b.Clouds) // low puffs of spores rolling round and round
            {
                double k = Clamp(c.T * 2); Sketch.Rim(Light, c.X, .055, c.Z, c.R * k, .05, 0xe6d49a, now * .3); int id = (int)(c.X * 9 + c.Z * 5); for (int j = 0; j < 14; j++) { double a = j * 2.4 + now * (.35 + .1 * (j % 3)), r = c.R * k * (.3 + .62 * Math.Sqrt((j + .5) / 14)), y = .32 + .35 * H(j, id) + .08 * Math.Sin(now * 2 + j); Fx?.Wisp(c.X + Math.Cos(a) * r, y, c.Z + Math.Sin(a) * r, (.45 + .35 * H(j, 3)) * k, j % 3 == 0 ? 0xc9ad68 : 0xeadfb8, .55 * k); }
                for (int j = 0; j < 12; j++) { double u = Frac(now * .35 + H(j, id)), a = H(j, id + 1) * Tau + now * .5, r = c.R * k * Math.Sqrt(H(j, id + 2)); Blob(c.X + Math.Cos(a) * r, .15 + u * 1.5, c.Z + Math.Sin(a) * r, .045 * Math.Sin(u * Math.PI) * k, j % 2 == 0 ? 0xb98a3e : 0xfff2c4); } // single spores rise out of it
            }
            foreach (var f in b.Flames) // a trail of many fires has fewer, larger tongues in each
            {
                double k = Clamp(f.T * 2), id = f.X * 3 + f.Z * 5; int n = Math.Max(2, (int)((4 + f.R * 3) * Math.Min(1, 14.0 / b.Flames.Count))); double big = n < 4 ? 1.35 : 1; Sketch.Disc(Light, f.X, .035, f.Z, f.R * .95 * k, 14, 0x2a1a16, 0x5c4430);
                for (int j = 0; j < n; j++) { double a = j * 2.4 + id, r = f.R * .78 * Math.Sqrt((j + .3) / n); Sketch.Tongue(Light, now, f.X + Math.Cos(a) * r, .02, f.Z + Math.Sin(a) * r, .2 * big * k * (1 + .2 * Math.Sin(now * 11 + j)), big * (.5 + .45 * H(j, 7)) * k * (1 + .2 * Math.Sin(now * 9 + j * 2)), 0xf0481a, 0xffe06a, id + j); }
            }
            foreach (var c in b.Comets)
            {
                double k = Clamp(1 - c.T / c.Total), f = Clamp(1 - c.T / .55); Sketch.Rim(Light, c.X, .055, c.Z, c.R * (1 + .02 * Math.Sin(now * 12)), .12, 0xffd84a, now * .9); Sketch.Rim(Light, c.X, .06, c.Z, c.R * (1 - .82 * k), .1 + .1 * k, 0xffa63a, -now * 1.6);
                for (int j = 0; j < 5; j++) // a star is drawn on the ground, line by line; its rim closes in as the comet nears
                {
                    double a = j * Tau / 5 + now * .5, e = a + 2 * Tau / 5, x0 = c.X + Math.Cos(a) * c.R, z0 = c.Z + Math.Sin(a) * c.R, dx = c.X + Math.Cos(e) * c.R - x0, dz = c.Z + Math.Sin(e) * c.R - z0, l0 = Math.Sqrt(dx * dx + dz * dz) + 1e-6, u = Clamp(k * 2.2 - j * .16); if (u > .02) Streak(x0 + dx * u / 2, .06, z0 + dz * u / 2, dx / l0, 0, dz / l0, l0 * u / 2, .05, 0xffe07a);
                    Put("xstar", x0, .1, z0, 0, -Math.PI / 2, a, .16, 0xfff6c0, true);
                }
                if (c.T >= .55) continue; double ux = c.X - (c.Src?.X ?? c.X), uz = c.Z - (c.Src?.Z ?? c.Z), l = Math.Sqrt(ux * ux + uz * uz) + 1e-6; ux /= l; uz /= l; double x = c.X - ux * 5 * (1 - f), y = 11 * (1 - f) + .3, z = c.Z - uz * 5 * (1 - f); Put("xstar", x, y, z, Facing(x, z), 0, now * 9, .55, 0xffe98a, true);
                foreach (var (len, wide, turn, rgb) in new[] { (4.6, .3, 0.0, 0xff9a3a), (3.7, .17, 2.1, 0xffc85a), (3.9, .15, 4.2, 0xff7a3a), (2.6, .24, 0.0, 0xfff4c0) }) // three tongues wound about each other, white hot at the head
                    Sketch.Cord(Light, q => { double d = q * len, w = turn == 0 ? .06 * Math.Sin(now * 21 + q * 7) : .26 * (1 - .4 * q) * Math.Min(1, q * 5), a = turn + now * 14 - q * 5; return (x - ux * d * .45 + Math.Cos(a) * w, y + d, z - uz * d * .45 + Math.Sin(a) * w); }, 9, q => wide * Math.Pow(1 - q, .8) * (.75 + .25 * Math.Sin(q * 9 - now * 25)) + .004, rgb, 2, 6);
                for (int j = 0; j < 8; j++) { double q = Frac(H(j) + now * 2.4), s = (H(j, 2) - .5) * 1.1 * q; Blob(x - ux * q * 2 + s, y + q * 4.6, z - uz * q * 2 + (H(j, 4) - .5) * 1.1 * q, .07 * (1 - q), 0xffe9a0, 2); }
            }
            foreach (var e in b.Past) // a pale dial where her shadow will thrust again, its hand running out
            {
                double r = e.U.Def.Stat("pastR") + .25, k = Clamp(e.W / Math.Max(.1, e.U.Def.Stat("pastT"))); Sketch.Rim(Light, e.X, .055, e.Z, r, .1, 0x5fd8f8, now * .7); for (int j = 0; j < 12; j++) { double a = j * Tau / 12, c = Math.Cos(a), s = Math.Sin(a); Sketch.Arc(Light, e.X, .06, e.Z, r * .72, r * .88, a - .05, .1, 1, 0xd6f7ff, 2); }
                foreach (var (len, w, a) in new[] { (r * .7, .05, Tau * k), (r * .45, .07, Tau * k * .3) }) Streak(e.X + Math.Cos(a) * len / 2, .08, e.Z + Math.Sin(a) * len / 2, Math.Cos(a), 0, Math.Sin(a), len / 2, w, 0xffffff);
            }
            foreach (var q in b.Beds)
            {
                double k = Clamp(Math.Min(q.T / .4, (q.Total - q.T) / .6)); Put("xbed", q.X, 0, q.Z, q.X * 3, 0, 0, q.R * k, 1.5 * k, q.R * k); Sketch.Rim(Light, q.X, .06, q.Z, q.R * k, .035, 0xc8f59a, now * .25);
                for (int j = 0; j < 7; j++) { double u = Frac(now * .4 + H(j)), a = H(j, 1) * Tau, r = q.R * Math.Sqrt(H(j, 2)); Blob(q.X + Math.Cos(a) * r, .2 + u * 1.3, q.Z + Math.Sin(a) * r, .055 * k * Math.Sin(u * Math.PI), 0xd8ffb0, 2); }
            }
            foreach (var w in b.Walls)
            {
                double k = Clamp(Math.Min((w.Total - w.T) / .25, w.T)); int j = 0; foreach (var (x, z) in w.B) { j++; Put("xiceblock", x, -.05 - (1 - k) * .3, z, Math.Atan2(x - w.CX, z - w.CZ), 0, 0, 1.05, Math.Max(.03, k) * (.9 + .25 * H(j, (int)w.CX + 50)), 1.05); }
            }
            foreach (var f in b.Floes)
            {
                double k = Clamp(Math.Min((f.Total - f.T) / .3, f.T * 2)), r = f.R * k; int id = (int)(f.X * 11 + f.Z * 7);
                if (!f.Broke) { Sketch.Disc(Light, f.X, .03, f.Z, r, 22, 0xbfe4f6, 0xeaf8ff); Ring(f.X, f.Z, r, .12, 0xffffff, .034, 22, 0); for (int j = 0; j < 7; j++) { double a = H(j, id) * Tau, d = r * .75 * H(j, id + 3), c = a + 1 + H(j, id + 5); Streak(f.X + Math.Cos(a) * d, .036, f.Z + Math.Sin(a) * d, Math.Cos(c), 0, Math.Sin(c), r * .18, .014, 0x7fb9d6); } }
                else { Sketch.Disc(Light, f.X, .03, f.Z, r, 22, 0x123e5c, 0x2f7ca6); Ring(f.X, f.Z, r, .16, 0xf2fbff, .036, 22, 0); for (int j = 0; j < 8; j++) { double a = j * 2.4 + now * .12, d = r * (.35 + .5 * H(j, id)); Light.Box(f.X + Math.Cos(a) * d, .06 + .02 * Math.Sin(now * 2 + j), f.Z + Math.Sin(a) * d, .3 + .3 * H(j, 2), .08, .25 + .2 * H(j, 3), 0xe6f6ff, j); } }
            }
            foreach (var w in b.Waves) // a crest that rolls down its strip, foam on its lip
            {
                double k = Clamp(w.T / .45), a = .7 + k * (w.L - .7), fade = Clamp((.6 - w.T) * 5), h = 1.15 * fade * Math.Min(1, .5 + k * 2), nx = w.DZ, nz = -w.DX; const int n = 9; (double back, double up, int rgb)[] line = { (-1.5, .03, 0x2f9fdc), (-.7, .5, 0x3fb2ea), (-.1, 1, 0x8fdcf6), (.22, .93, 0xffffff), (.2, .6, 0x5fc4ee), (.05, .05, 0x2b8cc8) }; int at = Light.Count;
                for (int i = 0; i <= n; i++) { double o = (i / (double)n - .5) * 2, side = o * (w.W + .15), arch = 1 - .55 * o * o, bow = -.5 * o * o; foreach (var (back, up, rgb) in line) Light.Vertex(w.X + w.DX * (a + back + bow) + nx * side, up * h * arch * (1 + .08 * Math.Sin(now * 20 + i * 2)), w.Z + w.DZ * (a + back + bow) + nz * side, w.DX * .5, .8, w.DZ * .5, rgb, 1, 0); }
                int m = line.Length; for (int i = 0; i < n; i++) for (int j = 0; j + 1 < m; j++) { int q = at + i * m + j; Light.Tri(q, q + m, q + 1); Light.Tri(q + 1, q + m, q + m + 1); }
                for (int j = 0; j < 9; j++) { double o = (j / 8.0 - .5) * 2, s = o * w.W, y = h * (1 - .55 * o * o); Blob(w.X + w.DX * (a + .15 - .5 * o * o) + nx * s, y + .08 * Math.Sin(now * 25 + j * 2), w.Z + w.DZ * (a + .15 - .5 * o * o) + nz * s, (.13 + .08 * H(j)) * fade, 0xffffff); }
            }
        }

        /* ---- lightning, light and bonds ---- */
        void Sky()
        {
            int flick = (int)(now * 22); foreach (var z in b.Zaps)
            {
                double k = 1 - z.T / .3, x = z.From.X, y = z.From.Y + Fighter.HeadH(z.From) * .8, q = z.From.Z; int j = 0; foreach (var f in z.Hit) { double y1 = f.Y + Fighter.HeadH(f) * .55; for (int s = 0; s < 2; s++) Sketch.Bolt(Light, x, y, q, f.X, y1, f.Z, 6, s == 0 ? .28 : .5, (s == 0 ? .1 : .045) * k + .012, s == 0 ? 0xffffff : 0x9ccbff, flick / 2 + j * 7 + s * 31); Put("xstar", f.X, y1, f.Z, Facing(f.X, f.Z), 0, j, .32 * k, 0xe4f2ff, true); x = f.X; y = y1; q = f.Z; j++; }
            }
            foreach (var f in b.Fences)
            {
                if (f.A.Dead || f.B.Dead) continue; for (int s = 0; s < 3; s++) Sketch.Bolt(Light, f.A.X, f.A.Y + 1.15, f.A.Z, f.B.X, f.B.Y + 1.15, f.B.Z, 7, .22 + s * .09, s == 0 ? .055 : .03, s == 0 ? 0xffffff : 0x86bcff, flick + s * 17 + (int)(f.L * 10)); foreach (var u in new[] { f.A, f.B }) Put("xstar", u.X, u.Y + 1.15, u.Z, Facing(u.X, u.Z), 0, now * 8, .2, 0xcfe6ff, true);
            }
            foreach (var k in b.Links) // a crystal over the linked, a thread of light down to each; it flares as harm is shared
            {
                double x = 0, y = 0, z = 0; int n = 0; foreach (var u in k.M) if (!u.Dead && !u.Removed && u.Lnk == k) { x += u.X; z += u.Z; y = Math.Max(y, u.Y + Fighter.HeadH(u)); n++; } if (n == 0) continue; x /= n; z /= n; y += 1.35 + .08 * Math.Sin(now * 2.4); double hot = k.Fx > 0 ? 1 : 0, life = Clamp(k.T * 2);
                Put("xcrystal", x, y, z, now * 1.6, 0, 0, (.75 + .2 * hot) * life, hot > 0 ? 0xf0e0ff : 0xb07cff); foreach (var u in k.M) if (!u.Dead && !u.Removed && u.Lnk == k) Sketch.Rope(Light, x, y - .2, z, u.X, u.Y + Fighter.HeadH(u) * .95, u.Z, -.15, (.02 + .025 * hot) * life, hot > 0 ? 0xffffff : 0xd9b8ff, 6, 2, 3);
            }
            foreach (var q in b.Alarms) // an alarm clock over its victim, or left where he fell; it shakes harder as its time runs out
            {
                double k = 1 - q.T / q.Total, size = 1.15 + .15 * k; bool up = !q.V.Dead && !q.V.Removed; double x = up ? q.V.X : q.X, z = up ? q.V.Z : q.Z, y = up ? q.V.Y + Fighter.HeadH(q.V) + .67 : .32 * size + .06 * k * Math.Abs(Math.Sin(now * 26)); Put("xalarm", x, y, z, Facing(x, z), 0, Math.Sin(now * (18 + 40 * k)) * .17 * (.5 + k), size);
            }
            Battle.Constellation last = null; foreach (var u in b.Fighters)
            {
                if (u.Dead || u.Removed) continue;
                if (u.ThrP != null && !u.ThrP.Dead) // a thread of starlight to a friend
                {
                    var v = u.ThrP; Sketch.Rope(Light, u.X, u.Y + 1.15, u.Z, v.X, v.Y + 1.15, v.Z, .05, .03, 0xfff4c0, 8, 2, 4); double l = Math.Sqrt((v.X - u.X) * (v.X - u.X) + (v.Z - u.Z) * (v.Z - u.Z)); for (int j = 0; j < (int)l + 1; j++) { double t = Frac(now * .35 + j / (l + 1)); Put("xstar", u.X + (v.X - u.X) * t, u.Y + 1.15 + .05 * Math.Sin(now * 6 + j), u.Z + (v.Z - u.Z) * t, Facing(u.X, u.Z), 0, now * 3 + j, .11, 0xffffff, true); }
                }
                if (u.CnstG != null && u.CnstT > 0 && u.CnstG != last) // the lines of a constellation
                {
                    last = u.CnstG; Fighter from = null; foreach (var v in last.M) { if (v.Dead || v.Removed || v.CnstT <= 0) continue; if (from != null) Sketch.Rope(Light, from.X, from.Y + Fighter.HeadH(from) + .55, from.Z, v.X, v.Y + Fighter.HeadH(v) + .55, v.Z, 0, .018, 0xfff3c4, 3, 2, 3); from = v; }
                }
                if (u.GrabT > 0 && u.GrabBy != null && !u.GrabBy.Dead && !u.GrabBy.Removed) // a kraken's tentacle, coiled round his middle
                {
                    var g = u.GrabBy; double k = Clamp(u.GrabT / .3), dx = u.X - g.X, dz = u.Z - g.Z, l = Math.Sqrt(dx * dx + dz * dz) + 1e-6, y = u.Y + .85, r = u.R + .12, own = Own(u) * 6; dx /= l; dz /= l; double x0 = g.X + dx * g.R * .6, z0 = g.Z + dz * g.R * .6, x1 = u.X - dx * r, z1 = u.Z - dz * r, a0 = Math.Atan2(-dz, -dx);
                    Sketch.Cord(Solid, t => t < .62 ? (x0 + (x1 - x0) * t / .62 - dz * .22 * Math.Sin(t * 9 + now * 5 + own), .35 + (y - .35) * t / .62 + (.5 + .15 * l) * Math.Sin(t / .62 * Math.PI), z0 + (z1 - z0) * t / .62 + dx * .22 * Math.Sin(t * 9 + now * 5 + own)) : (u.X + Math.Cos(a0 + (t - .62) * 26) * r, y + (t - .62) * 1.1, u.Z + Math.Sin(a0 + (t - .62) * 26) * r), 26, t => (.19 - .13 * t) * k, 0xa04a86, 0, 6);
                    for (int j = 1; j < 6; j++) { double t = j / 6.0; Blob(x0 + (x1 - x0) * t, .35 + (y - .35) * t + (.5 + .15 * l) * Math.Sin(t * Math.PI) - .1, z0 + (z1 - z0) * t, .055 * k, 0xf0b4d8); }
                }
                if (u.BcV != null && !u.BcV.Dead && !u.BcV.Removed) // the boa's rings round his captive
                {
                    var v = u.BcV; double q = 1 - .07 * Math.Sin(now * 9), r = (v.R + .16) * q, dx = u.X - v.X, dz = u.Z - v.Z, a0 = Math.Atan2(dz, dx); Sketch.Cord(Solid, t => t < .3 ? (u.X + (v.X + Math.Cos(a0) * r - u.X) * t / .3, u.Y + .4 - .15 * Math.Sin(t / .3 * Math.PI), u.Z + (v.Z + Math.Sin(a0) * r - u.Z) * t / .3) : (v.X + Math.Cos(a0 + (t - .3) * 27) * r, v.Y + .38 + (t - .3) * 1.35, v.Z + Math.Sin(a0 + (t - .3) * 27) * r), 34, t => .15 - .05 * t, 0xa3924c, 0, 6);
                    for (int j = 0; j < 8; j++) { double t = .34 + j * .08, a = a0 + (t - .3) * 27; Blob(v.X + Math.Cos(a) * (r + .1), v.Y + .42 + (t - .3) * 1.35, v.Z + Math.Sin(a) * (r + .1), .07, 0x4f3519); }
                }
                if (u.Arc != null && u.Arc.Resc && u.Arc.By != null && !u.Arc.By.Dead) // the winchman's chain
                {
                    var w = u.Arc.By; double dx = u.X - w.X, dy = u.Y - w.Y - .2, dz = u.Z - w.Z, l = Math.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-6; int n = Math.Min(60, (int)(l / .2)); double yaw = Math.Atan2(dx, dz), tilt = -Math.Asin(Math.Max(-1, Math.Min(1, dy / l))); for (int j = 0; j < n; j++) { double t = (j + .5) / n; Solid.Box(w.X + dx * t, w.Y + 1.1 + dy * t, w.Z + dz * t, j % 2 == 0 ? .13 : .045, j % 2 == 0 ? .045 : .13, .17, j % 2 == 0 ? 0x9aa0aa : 0x7c828c, yaw, tilt); }
                }
            }
        }

        /* ---- signs on a fighter ---- */
        void Signs(Fighter u)
        {
            double own = Own(u) * 6, top = u.Y + Fighter.HeadH(u), head = top + .32, x = u.X, z = u.Z, yaw = Facing(x, z); double t = now + own;
            if (u.FrogT > 0) { Put("xfrog", x, u.Y + Math.Abs(Math.Sin(now * 4.2 + own)) * .35, z, u.Face, -.25 * Math.Cos((now * 4.2 + own) * 2), 0, 1.15); return; }
            if (u.TortBy != null || u.Hidden) return;
            void Over(string piece, double size, int paint, double up = .1, double roll = 0) { Put(piece, x, head + up + .05 * Math.Sin(t * 3), z, yaw, 0, roll, size, paint, true); head += size * 1.6 + .05; }
            void Round(string piece, int n, double r, double y, double speed, double size, int paint) { for (int j = 0; j < n; j++) { double a = t * speed + j * Tau / n, px = x + Math.Cos(a) * r, pz = z + Math.Sin(a) * r; Put(piece, px, y + .05 * Math.Sin(t * 5 + j * 2), pz, Facing(px, pz), 0, t * 2 + j, size, paint, true); } }
            if (u.Team0 != null) Over("xheart", .24 * (1 + .12 * Math.Sin(now * 9)) * Clamp(u.CharmT / .4 + .2), 0xff6fb5); // charmed by a siren
            if (u.Def.Stats.ContainsKey("lull") && u.LulT > 0) { int n = Math.Min(4, (int)Math.Ceiling(u.LulT / u.Def.Stat("lull") * 4)); double c = Math.Cos(yaw), s = Math.Sin(yaw); for (int j = 0; j < n; j++) { double o = (j - (n - 1) / 2.0) * .42; Put("xnote", x + c * o, head + .3 + (j % 2) * .18 + .06 * Math.Sin(t * 5 + j), z - s * o, yaw, 0, .1 * Math.Sin(t * 4 + j), .32, j % 2 == 0 ? 0xffc93c : 0xb98ae6, true); } }
            if (b.Time - u.DieAt < 1.1) Die(x, head + .45 + Math.Max(0, .3 - (b.Time - u.DieAt)) * 1.5, z, yaw, u.DieFace);
            if (u.SleepT > 0) for (int j = 0; j < 2; j++) { double k = Frac(now * .5 + j * .5 + own * .13), s = (.1 + .09 * k) * Math.Min(1, (1 - k) * 3), c = Math.Cos(yaw), n = Math.Sin(yaw), o = .25 + k * .35 + .06 * Math.Sin(k * 9); Zed(x + c * o, top + .15 + k * .75, z - n * o, yaw, s, 0xf0e2ff); }
            if (u.MarkT > 0) { double r = u.R + .35, a = now * 2; for (int j = 0; j < 4; j++) { double q = a + j * Tau / 4; Sketch.Sickle(Light, x, u.Y + .07, z, r + .1, .16, q, 1.25, 7, 0xff9a10, 0xffe27a); } Put("xcrystal", x, head + .25 + .08 * Math.Sin(t * 6), z, t, Math.PI, 0, .32, 0xffc21a, true); head += .5; } // a wasp's mark: a pointer over him
            if (u.ConfT > 0) { for (int j = 0; j < 2; j++) Sketch.Cord(Light, q => (x + Math.Cos(q * 9 + t * 5 + j * Math.PI) * (.1 + .3 * q), head + .1 + .05 * j, z + Math.Sin(q * 9 + t * 5 + j * Math.PI) * (.1 + .3 * q)), 12, q => .035, j == 0 ? 0xb27cf0 : 0xf0c8ff, 2, 3); head += .3; } // his head spins
            if (u.Daze > 0) Round("xstar", 3, .42, top + .22, 5, .13, 0xffe066);
            if (u.Blind > 0) { double k = Clamp(u.Blind / .4); for (int j = 0; j < 3; j++) { double a = t * 3.2 + j * Tau / 3; Put("xfeather", x + Math.Cos(a) * .55, top + .3 + .06 * Math.Sin(t * 5 + j * 2), z + Math.Sin(a) * .55, a, .3, .5 * Math.Sin(t * 4 + j), 1.1 * k); } }
            if (u.DzT > 0) Round("xstar", 4, .5, top + .05, 3.4, .1, 0xfff2a0); // fairy dust
            if (u.DoomT > 0) for (int j = 0; j < 3; j++) { double a = t * 2.4 + j * Tau / 3; Blob(x + Math.Cos(a) * .42, top + .25, z + Math.Sin(a) * .42, .09, 0x8a3fc0, 2); Blob(x + Math.Cos(a - .3) * .42, top + .22, z + Math.Sin(a - .3) * .42, .055, 0x5a2a80); }
            if (u.SilT > 0) { Put("xball", x, head + .2, z, yaw, 0, 0, .2, 0x9b8cd8, true); double c = Math.Cos(yaw), s = Math.Sin(yaw); Light.Box(x + s * .2, head + .2, z + c * .2, .28, .07, .05, 0xffffff, yaw, 0, .5, kind: 2); Light.Box(x + s * .2, head + .2, z + c * .2, .28, .07, .05, 0xffffff, yaw, 0, -.5, kind: 2); head += .45; } // hushed: a ball with a cross on it
            if (u.StinkT > 0) for (int j = 0; j < 5; j++) { double k = Frac(now * .6 + j / 5.0), a = j * 2.4 + t; Blob(x + Math.Cos(a) * (u.R * .7 + .1 * k), u.Y + .6 + k * (Fighter.HeadH(u) * .8), z + Math.Sin(a) * (u.R * .7 + .1 * k), .13 * Math.Sin(k * Math.PI), j % 2 == 0 ? 0xa5d43c : 0x7fae2a); }
            if (u.RhT > 0) for (int j = 0; j < 5; j++) { double a = j * 2.4 + own, y = u.Y + .4 + (Fighter.HeadH(u) - .7) * H(j, 9); Blob(x + Math.Cos(a) * u.R * .85, y, z + Math.Sin(a) * u.R * .85, .055 + .02 * Math.Sin(t * 12 + j), 0xb8ff5a, 2); }
            for (int j = 0; j < Math.Min(5, u.HchN); j++) { double a = j * 2.4 + own + u.Face; Put("xburr", x + Math.Cos(a) * u.R * .85, u.Y + .5 + (Fighter.HeadH(u) - .8) * Frac(j * .43 + .2), z + Math.Sin(a) * u.R * .85, a, 0, 0, 1.1); }
            for (int j = 0; j < Math.Min(6, u.ShN); j++) { double a = u.Face + j * 2.4 + .5, y = u.Y + .5 + (Fighter.HeadH(u) - .9) * Frac(j * .43 + .3), r = u.R * .8; Fly("xneedle", x + Math.Sin(a) * r, y, z + Math.Cos(a) * r, -Math.Sin(a), -.25, -Math.Cos(a), 0, .9, 0xb67cff); }
            for (int j = 0; j < Math.Min(7, u.gN); j++) { double a = u.Face + j * 2.4, s = .32 + .05 * u.gN; Put("xcrystal", x + Math.Sin(a) * u.R * .5, u.Y + Fighter.HeadH(u) * (.62 + .1 * (j % 3)), z + Math.Cos(a) * u.R * .5, a, .7, 0, s, j % 2 == 0 ? Violet : 0xe0a8ff); } // what a druse has grown
            if (u.WardHp > 0 && u.WardMax > 0) { double k = u.WardHp / u.WardMax, r = u.R + .45; double h = u.Y + Fighter.HeadH(u) * .5; Sketch.Hoop(Light, x, h, z, r, .012 + .016 * k, 0xcdd6ff, 24, 2, .1, t * 1.4); Round("xstar", Math.Max(1, (int)Math.Ceiling(k * 5)), r, h, 1.4, .17, 0xf4f0ff); } // a star shield
            if (u.CnstT > 0) Put("xstar", x, top + .55, z, yaw, 0, t, .22, 0xfff0a0, true);
            if (u.Def.Stats.ContainsKey("orbitDmg")) { double far = u.Def.Stat("orbitR"), a = u.OrbA; Put("xmoon", x + Math.Sin(a) * far, u.Y + 1.3, z + Math.Cos(a) * far, now, 0, 0, 1.15); for (int j = 1; j < 7; j++) { double q = a - j * .14; Blob(x + Math.Sin(q) * far, u.Y + 1.3, z + Math.Cos(q) * far, .1 * (1 - j / 7.0), 0xfff6cf, 2); } } // a moon-keeper's little moon
            if (u.MoonT > 0) { for (int j = 0; j < 3; j++) Sketch.Sickle(Light, x, u.Y + .05, z, u.R + .45, .15, now * 1.3 + own + j * Tau / 3, 1.75, 10, 0x7090ff, 0xffffff); for (int j = 0; j < 5; j++) { double k = Frac(now * .5 + H(j) + own), a = j * 2.4 + own; Blob(x + Math.Cos(a) * (u.R + .3), u.Y + k * Fighter.HeadH(u), z + Math.Sin(a) * (u.R + .3), .05 * Math.Sin(k * Math.PI), 0xeef2ff, 2); } }
            if (u.LagT > 0) { double r = u.R + .45; for (int j = 0; j < 12; j++) { double d = j * Tau / 12, w = j % 3 == 0 ? .15 : .09; Sketch.Arc(Light, x, u.Y + .05, z, r - (j % 3 == 0 ? .16 : .07), r + .06, d - w / 2 / r, w / r, 1, 0xd89a2a, 2); } double a = -now * .7; foreach (var (l, q) in new[] { (r * .85, a), (r * .55, a * 3) }) Streak(x + Math.Cos(q) * l / 2, u.Y + .07, z + Math.Sin(q) * l / 2, Math.Cos(q), 0, Math.Sin(q), l / 2, .04, 0xffe2a0); } // his time runs slow
            if (u.Rooted) Put("xroots", x, u.Y, z, own, 0, 0, u.R + .55);
            if (u.Net > 0) Net(u, Clamp(u.Net / .5));
            if (u.RootT > 0 && !(u.GrabT > 0) && u.BcBy == null && !u.Def.Has("fly")) Sketch.Hoop(Light, x, u.Y + .08, z, u.R + .12, .05, 0x6f8f3a, 14, 0); // held where he stands
        }
        /// <summary>The ropes of a net over a tangled fighter.</summary>
        void Net(Fighter u, double k)
        {
            double h = Fighter.HeadH(u) + .1, r = Math.Max(u.R + .3, .7), shake = .04 * Math.Sin(now * 27); for (int j = 0; j < 7; j++) { double a = j * Tau / 7 + shake; Sketch.Cord(Light, q => (u.X + Math.Cos(a + q * 1.1) * r * Math.Sin(q * 1.75), u.Y + h * Math.Cos(q * 1.52), u.Z + Math.Sin(a + q * 1.1) * r * Math.Sin(q * 1.75)), 6, q => .022 * k, 0xf1e4bc, 0, 3); Sketch.Cord(Light, q => (u.X + Math.Cos(a - q * 1.1) * r * Math.Sin(q * 1.75), u.Y + h * Math.Cos(q * 1.52), u.Z + Math.Sin(a - q * 1.1) * r * Math.Sin(q * 1.75)), 6, q => .022 * k, 0xd8c79a, 0, 3); }
            Sketch.Hoop(Light, u.X, u.Y + .06, u.Z, r * 1.02, .035 * k, 0xc7b283, 16);
        }
        /// <summary>A die turned to the eye with the face that was rolled.</summary>
        void Die(double x, double y, double z, double yaw, int face)
        {
            const double a = .4; double c = Math.Cos(yaw), s = Math.Sin(yaw); Light.Box(x, y, z, a, a, a, face == 6 ? 0xffd23a : face == 1 ? 0xb8b0a8 : 0xffffff, yaw); int pip = face == 6 ? 0x7a2a10 : 0x1a1a1a;
            void Dot(double px, double py) => Effects.Ball(Light, x + c * px * .11 + s * a * .5, y + py * .11, z - s * px * .11 + c * a * .5, .042, pip, 0); if (face % 2 == 1) Dot(0, 0); if (face > 1) { Dot(-1, 1); Dot(1, -1); } if (face > 3) { Dot(1, 1); Dot(-1, -1); } if (face == 6) { Dot(-1, 0); Dot(1, 0); }
        }
        /// <summary>The letter Z, turned to the eye.</summary>
        void Zed(double x, double y, double z, double yaw, double s, int rgb) { Light.Box(x, y + s, z, s * 1.7, s * .42, s * .3, rgb, yaw, kind: 2); Light.Box(x, y - s, z, s * 1.7, s * .42, s * .3, rgb, yaw, kind: 2); Light.Box(x, y, z, s * 2.3, s * .4, s * .3, rgb, yaw, 0, .87, kind: 2); }
    }
}
