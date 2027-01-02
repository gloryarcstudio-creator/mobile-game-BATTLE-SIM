using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>What holds a fighter where he stands: crystals of ice round one who is frozen, roots that climb the legs of one who is rooted, a trap shut on his shins. All of it grows out of the ground and goes back into it.</summary>
    public sealed partial class Conjured
    {
        sealed class Grip { public double Ice, Roots, Trap; public bool Snared; }
        readonly Dictionary<Fighter, Grip> grips = new Dictionary<Fighter, Grip>(); double last = double.NaN, tick;

        void Holding()
        {
            tick = double.IsNaN(last) ? 0 : Math.Max(0, Math.Min(.1, now - last)); last = now;
            foreach (var u in b.Fighters)
            {
                bool gone = u.Dead || u.Removed || u.Under || u.Inside != null || u.Hidden || u.FrogT > 0; if (gone) { grips.Remove(u); continue; }
                bool ice = u.IceT > 0, held = u.RootT > 0 && !(u.GrabT > 0) && u.BcBy == null && !u.Def.Has("fly");
                if (!grips.TryGetValue(u, out var g)) { if (!ice && !held) continue; grips[u] = g = new Grip(); }
                if (held) g.Snared = b.Time < u.SnaredTill; bool bare = u.Y > .3; // thrown into the air he leaves it behind
                g.Ice = Go(g.Ice, ice, 6, 14); g.Roots = Go(g.Roots, held && !g.Snared && !bare, 3.6, 4); g.Trap = Go(g.Trap, held && g.Snared && !bare, 14, 5);
                if (g.Ice <= 0 && g.Roots <= 0 && g.Trap <= 0) { grips.Remove(u); continue; }
                if (g.Ice > 0) Frozen(u, Soft(g.Ice)); if (g.Roots > 0) Rooted(u, Soft(g.Roots)); if (g.Trap > 0) Trapped(u, Soft(g.Trap));
            }
        }
        double Go(double k, bool on, double rise, double fall) => Clamp(k + tick * (on ? rise : -fall));
        static double Soft(double k) => k * k * (3 - 2 * k);

        /// <summary>One crystal: five flat sides and a slanted tip, from (x, y, z) along (dx, dy, dz).</summary>
        void Crystal(double x, double y, double z, double dx, double dy, double dz, double len, double w, int rgb, double turn)
        {
            double l = Math.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-9; dx /= l; dy /= l; dz /= l; double rx = dy, ry = -dx, rz = 0, q = Math.Sqrt(rx * rx + ry * ry); if (q < 1e-3) { rx = 1; ry = 0; q = 1; } rx /= q; ry /= q; double ux = dy * rz - dz * ry, uy = dz * rx - dx * rz, uz = dx * ry - dy * rx; const int n = 5;
            (double x, double y, double z) At(int i, double up, double r) { double a = turn + i * Tau / n, c = Math.Cos(a) * r, s = Math.Sin(a) * r; return (x + dx * up + rx * c + ux * s, y + dy * up + ry * c + uy * s, z + dz * up + rz * c + uz * s); }
            void Face((double x, double y, double z) p, (double x, double y, double z) a, (double x, double y, double z) c, int col, double shade)
            {
                double ax = a.x - p.x, ay = a.y - p.y, az = a.z - p.z, bx = c.x - p.x, by = c.y - p.y, bz = c.z - p.z, nx = ay * bz - az * by, ny = az * bx - ax * bz, nz = ax * by - ay * bx, m = Math.Sqrt(nx * nx + ny * ny + nz * nz) + 1e-12; nx /= m; ny /= m; nz /= m;
                double mx = (p.x + a.x + c.x) / 3 - x, my = (p.y + a.y + c.y) / 3 - y, mz = (p.z + a.z + c.z) / 3 - z, d = mx * dx + my * dy + mz * dz; bool turned = nx * (mx - d * dx) + ny * (my - d * dy) + nz * (mz - d * dz) < 0; if (turned) { nx = -nx; ny = -ny; nz = -nz; }
                int i = Solid.Vertex(p.x, p.y, p.z, nx, ny, nz, col, shade, 6), j = Solid.Vertex(a.x, a.y, a.z, nx, ny, nz, col, 1, 6), k = Solid.Vertex(c.x, c.y, c.z, nx, ny, nz, col, 1, 6); if (turned) Solid.Tri(i, k, j); else Solid.Tri(i, j, k);
            }
            var tip = (x + dx * len + rx * w * .35, y + dy * len + ry * w * .35, z + dz * len + rz * w * .35); double cut = len * .68;
            for (int i = 0; i < n; i++) { var a = At(i, 0, w * .8); var c = At(i + 1, 0, w * .8); var e = At(i, cut, w); var f = At(i + 1, cut, w); Face(a, c, f, rgb, .7); Face(a, f, e, rgb, .7); Face(e, f, tip, Look.Mix(rgb, 0xffffff, .45), 1); }
        }

        void Frozen(Fighter u, double k)
        {
            double r = u.R * .95 + .05, tall = Fighter.HeadH(u), own = Own(u) * 6; int n = u.R > .8 ? 11 : 8; if (u.Y > .3 || u.Def.Has("fly")) return; // no ground to grow from
            int from = Solid.Count, m = 11; Solid.Vertex(u.X, u.Y + .05, u.Z, 0, 1, 0, 0xb4dcee, 1); // a sheet of ice under him, frayed at the edge
            for (int i = 0; i < m; i++) { double a = i * Tau / m, q = (r + .16 + .26 * H(i, (int)(own * 50))) * k; Solid.Vertex(u.X + Math.Cos(a) * q, u.Y + .018, u.Z + Math.Sin(a) * q, 0, 1, 0, 0x93c6de, 1); } for (int i = 0; i < m; i++) Solid.Tri(from, from + 1 + (i + 1) % m, from + 1 + i);
            for (int i = 0; i < n; i++)
            {
                double a = own + i * Tau / n + .5 * (H(i, 3) - .5), big = i % 3 == 0 ? 1 : .45 + .35 * H(i, 5), len = tall * (.2 + .22 * big) * k, lean = .28 + .5 * H(i, 7), far = r * (.92 + .16 * H(i, 9));
                Crystal(u.X + Math.Cos(a) * far, u.Y - .04, u.Z + Math.Sin(a) * far, Math.Cos(a) * lean, 1, Math.Sin(a) * lean, len, (.055 + .055 * big) * (.7 + .3 * tall), i % 2 == 0 ? 0xa9dcf5 : 0xcdeefc, a);
            }
        }

        void Rooted(Fighter u, double k)
        {
            double r = u.R * .68 + .07, h = Fighter.HeadH(u) * .46 * k, own = Own(u) * 6, thick = .035 + .03 * u.R; const int vines = 4;
            for (int j = 0; j < vines; j++)
            {
                double a0 = own + j * Tau / vines + .4 * H(j, 11), way = j % 2 == 0 ? 1 : -1, top = h * (.7 + .3 * H(j, 13)), round = (1.9 + 1.3 * H(j, 17)) * way; int bark = j % 2 == 0 ? 0x74562e : 0x8a6a3a;
                (double x, double y, double z) At(double t)
                {
                    if (t < .28) { double q = t / .28, far = r + (.42 + .15 * H(j, 19)) * k * (1 - q), a = a0 - .5 * way * (1 - q); return (u.X + Math.Cos(a) * far, u.Y - .05 + .13 * Math.Sin(q * Math.PI) + .06 * q, u.Z + Math.Sin(a) * far); } // out of the earth and over to his foot
                    double c = (t - .28) / .72, b0 = a0 + round * c, wide = r * (.98 + .08 * Math.Sin(c * 9 + j) - .3 * c * (1 - c * .6)); return (u.X + Math.Cos(b0) * wide, u.Y + .01 + top * Math.Pow(c, .85), u.Z + Math.Sin(b0) * wide);
                }
                Sketch.Cord(Solid, At, 13, t => thick * (.9 - .72 * t) * (.35 + .65 * k), bark, 0, 5);
                for (int i = 0; i < 3; i++) // small leaves along it
                {
                    double t = .45 + i * .24, open = Clamp(k * 3 - 1 - i * .5); if (open <= 0) continue; var p = At(Math.Min(1, t)); double ox = p.x - u.X, oz = p.z - u.Z, l = Math.Sqrt(ox * ox + oz * oz) + 1e-9, s = (.075 + .03 * H(i, j)) * open; ox /= l; oz /= l;
                    Leaf(p.x, p.y, p.z, ox, .75, oz, s, i % 2 == 0 ? 0x6f9f3a : 0x88b84a);
                }
            }
            for (int i = 0; i < 6; i++) { double a = own + i * Tau / 6 + .3, far = r + .3 + .2 * H(i, 23); Effects.Ball(Solid, u.X + Math.Cos(a) * far, u.Y + .01, u.Z + Math.Sin(a) * far, (.05 + .04 * H(i, 29)) * k, 0x7a5c3c, 0); } // earth thrown up
        }
        /// <summary>How far the edge of a broken sheet lies in this direction: corners and dents, never a circle.</summary>
        static double Rag(int j, int n, int id, double depth) { j = (j % n + n) % n; return 1 - depth * H(j, id + 41); }
        void Sheet(double x, double y, double z, double r, int n, int id, double depth, int inner, int outer, int kind = 0)
        {
            int c = Light.Vertex(x, y, z, 0, 1, 0, inner, 1, kind); for (int j = 0; j < n; j++) { double a = (j + .35 * H(j, id + 43)) * Tau / n, q = r * Rag(j, n, id, depth); Light.Vertex(x + Math.Cos(a) * q, y, z + Math.Sin(a) * q, 0, 1, 0, outer, 1, kind); } for (int j = 0; j < n; j++) Light.Tri(c, c + 1 + (j + 1) % n, c + 1 + j);
        }
        /// <summary>Thin ice: a crooked sheet; the more weight it bears, the longer the cracks from its middle.</summary>
        void ThinIce(Battle.Floe f, double r, int id)
        {
            Brim(f.X, f.Z, r, id, 15, false); double load = Clamp(f.Load / Math.Max(1, f.By.Def.Stat("thinHold")));
            for (int j = 0; j < 6; j++)
            {
                double a = j * Tau / 6 + H(j, id) * .7, len = r * (.35 + .5 * load) * (.7 + .3 * H(j, id + 3)), x = f.X, z = f.Z;
                for (int i = 0; i < 4; i++) { double b0 = a + (H(j * 4 + i, id + 5) - .5) * 1.2, x1 = x + Math.Cos(b0) * len / 4, z1 = z + Math.Sin(b0) * len / 4; Streak((x + x1) / 2, .058, (z + z1) / 2, x1 - x, 0, z1 - z, len / 7.6, .02 * (1 - i * .2), 0x5f9fc2); x = x1; z = z1; }
            }
            for (int j = 0; j < 4; j++) { double a = H(j, id + 7) * Tau, d = r * (.3 + .45 * H(j, id + 9)); Sheet(f.X + Math.Cos(a) * d, .056, f.Z + Math.Sin(a) * d, r * .13, 9, id + j, .4, 0xf4fbff, 0xe2f3fb); } // drifted snow on it
        }
        /// <summary>A sheet of ice with a lip, clear and deep in the middle; or, open, only the ice round a hole: as thick as a hand, blue where it is broken, snow thinning out on it.</summary>
        void Brim(double x, double z, double r, int id, int n, bool open)
        {
            if (Fx != null) Fx.Shine(x, z, r * 1.5, 0xeaf6ff, .55); // hoar on what grows about it
            (double rad, double y, double lean, int rgb)[] rows = !open ? new[] { (0, .05, 0, 0x86bfdc), (.5, .05, 0, 0x9ccfe6), (.86, .05, 0, 0xc4e6f3), (.95, .05, -.1, 0xf4fbff), (1.0, .04, -.5, 0xffffff), (1.05, .0, -1.2, 0xa9d2e6) } : new[] { (.9, .026, .9, 0x3f8fb8), (.95, .1, .7, 0x8fd0ea), (.97, .115, 0, 0xffffff), (1.07, .1, -.25, 0xe6f4fb), (1.2, .03, -.5, 0xcfe6f2) }; int at = Solid.Count, m = rows.Length, all = n * 2; // the wall looks inward
            for (int j = 0; j < all; j++)
            {
                int k = j / 2; double a = (k + .35 * H(k, id + 43)) * Tau / n, q = Rag(k, n, id, .2); if (j % 2 == 1) { int next = (k + 1) % n; a = (a + (k + 1 + .35 * H(next, id + 43)) * Tau / n) / 2; q = (q + Rag(next, n, id, .2)) / 2 * (.955 + .07 * H(k, id + 51)); } double c = Math.Cos(a), s = Math.Sin(a);
                for (int i = 0; i < m; i++) { var w = rows[i]; double rad = r * (i > 2 ? w.rad * (1 + .05 * H(j, id + i)) : w.rad) * q, up = Math.Sqrt(1 + w.lean * w.lean); Solid.Vertex(x + c * rad, w.y, z + s * rad, -c * w.lean / up, 1 / up, -s * w.lean / up, w.rgb, 1, open ? 0 : 6); }
            }
            for (int j = 0; j < all; j++) for (int i = 0; i + 1 < m; i++) { int a = at + j * m + i, b = at + (j + 1) % all * m + i; Solid.Tri(a, b, a + 1); Solid.Tri(b, b + 1, a + 1); }
        }
        /// <summary>A hole in the ice: dark water, a broken rim, pieces of the sheet that bob and tilt.</summary>
        void Hole(Battle.Floe f, double r, int id)
        {
            const int n = 15; Brim(f.X, f.Z, r, id, n, true); Sheet(f.X, .03, f.Z, r * .93, n, id, .2, 0x0b2a42, 0x2a6f96); double wave = Frac(now * .7); Sketch.Arc(Light, f.X, .038, f.Z, r * .3 + r * .5 * wave, r * .3 + r * .5 * wave + .04 * (1 - wave), 0, Tau, 22, Look.Mix(0x9fd6ee, 0x2a6f96, wave));
            for (int j = 0; j < 7; j++)
            {
                double a = j * Tau / 7 + .4 * H(j, id) + .05 * Math.Sin(now * .9 + j), d = r * (.62 + .2 * H(j, id + 3)), x = f.X + Math.Cos(a) * d, z = f.Z + Math.Sin(a) * d, s = r * (.13 + .1 * H(j, 2)), tilt = .16 * Math.Sin(now * 2.1 + j * 1.7), y = .07 + .025 * Math.Sin(now * 2.1 + j); int at = Solid.Count, c = 5;
                for (int side = 0; side < 2; side++) for (int i = 0; i < c; i++) { double q = a + i * Tau / c + .5 * H(i + j * 5, id), l = s * (.75 + .5 * H(i + j * 5, 11)), px = Math.Cos(q) * l, pz = Math.Sin(q) * l; Solid.Vertex(x + px, y + tilt * px - side * .09, z + pz, side == 0 ? -tilt : px / l, side == 0 ? 1 : .1, side == 0 ? 0 : pz / l, side == 0 ? 0xeaf7fd : 0x8fc7e2, 1); }
                for (int i = 1; i + 1 < c; i++) Solid.Tri(at, at + i + 1, at + i); for (int i = 0; i < c; i++) { int k = (i + 1) % c; Solid.Tri(at + i, at + k, at + c + i); Solid.Tri(at + k, at + c + k, at + c + i); }
            }
        }
        /// <summary>One who is bought has a purse dancing over his head, coins spilling out of it.</summary>
        void Coins(Fighter u)
        {
            double h = Fighter.HeadH(u), s = Math.Sin(u.Face), c = Math.Cos(u.Face), toss = Math.Abs(Math.Sin(now * 5 + Own(u) * 6)), px = u.X + s * .25, pz = u.Z + c * .25, y = u.Y + h + .22 + .22 * toss; Put("xball", px, y, pz, u.Face, 0, 0, .17, .15, .17, 0x9a6a3a); Put("xball", px, y + .16, pz, u.Face, 0, 0, .07, .07, .07, 0x7a5028);
            for (int j = 0; j < 3; j++) { double k = Frac(now * .9 + j / 3.0), a = j * 2.4 + Own(u) * 6; Put("xball", px + Math.Cos(a) * .4 * k, y + .12 + .5 * k - 1.5 * k * k , pz + Math.Sin(a) * .4 * k, now * 9 + j, now * 7 + j, 0, .08, .08, .02, Gold); }
        }

        /// <summary>A small skull turned to the eye.</summary>
        void Skull(double x, double y, double z, double yaw, double r)
        {
            double c = Math.Cos(yaw), s = Math.Sin(yaw); (double x, double y, double z) At(double side, double up, double front) => (x + (c * side + s * front) * r, y + up * r, z + (-s * side + c * front) * r); const int bone = 0xe9e2f2, dark = 0x3a1c52;
            Put("xball", x, y, z, yaw, 0, 0, r, r * .92, r * .95, bone, true); var jaw = At(0, -.82, .22); Light.Box(jaw.x, jaw.y, jaw.z, r * 1.05, r * .62, r * .95, bone, yaw);
            for (int i = -1; i < 2; i += 2) { var e = At(i * .4, -.08, .84); Put("xball", e.x, e.y, e.z, yaw, 0, i * .35, r * .27, r * .31, r * .16, dark, true); var k = At(i * .4, -.08, .99); Effects.Ball(Light, k.x, k.y, k.z, r * .08, 0xd08cff, 2); }
            var n = At(0, -.42, .92); Put("xball", n.x, n.y, n.z, yaw, 0, 0, r * .1, r * .15, r * .08, dark, true); for (int i = -1; i < 2; i++) { var t = At(i * .27, -.92, .71); Light.Box(t.x, t.y, t.z, r * .07, r * .42, r * .04, dark, yaw); }
        }
        /// <summary>A speech bubble crossed out: he can say no spell.</summary>
        void Hush(double x, double y, double z, double yaw)
        {
            double c = Math.Cos(yaw), s = Math.Sin(yaw); void Pane(double front, double w, double h, int rgb)
            {
                const int n = 20; int at = Light.Vertex(x + s * front, y, z + c * front, s, 0, c, rgb, 1, 2); for (int i = 0; i < n; i++) { double a = i * Tau / n, u = Math.Cos(a), v = Math.Sin(a); u = Math.Sign(u) * Math.Pow(Math.Abs(u), .6) * w; v = Math.Sign(v) * Math.Pow(Math.Abs(v), .6) * h; Light.Vertex(x + c * u + s * front, y + v, z - s * u + c * front, s, 0, c, rgb, 1, 2); } for (int i = 0; i < n; i++) Light.Tri(at, at + 1 + i, at + 1 + (i + 1) % n);
                int b0 = Light.Vertex(x + c * -w * .1 + s * front, y - h * .8, z - s * -w * .1 + c * front, s, 0, c, rgb, 1, 2), b1 = Light.Vertex(x + c * w * .45 + s * front, y - h * .8, z - s * w * .45 + c * front, s, 0, c, rgb, 1, 2), b2 = Light.Vertex(x + c * -w * .12 + s * front, y - h - w * .42, z - s * -w * .12 + c * front, s, 0, c, rgb, 1, 2); Light.Tri(b0, b2, b1);
            }
            Pane(0, .34, .235, 0x6a55b0); Pane(.012, .3, .195, 0xf1ecff); for (int i = -1; i < 2; i += 2) Light.Box(x + s * .035, y, z + c * .035, .36, .062, .02, 0xe0475a, yaw, 0, i * .55, kind: 2);
        }
        /// <summary>A leaf folded along its middle, growing from (x, y, z) along (dx, dy, dz).</summary>
        void Leaf(double x, double y, double z, double dx, double dy, double dz, double s, int rgb)
        {
            double sx = -dz, sz = dx, l = Math.Sqrt(sx * sx + sz * sz) + 1e-9; sx /= l; sz /= l; int a = Solid.Vertex(x, y, z, 0, 1, 0, rgb, .8), t = Solid.Vertex(x + dx * s * 2.2, y + dy * s * 1.5, z + dz * s * 2.2, 0, 1, 0, Look.Mix(rgb, 0xffffff, .15)), m = Solid.Vertex(x + dx * s, y + dy * s * 1.1 - s * .2, z + dz * s, 0, 1, 0, Look.Times(rgb, .85));
            int p = Solid.Vertex(x + dx * s + sx * s * .7, y + dy * s * 1.1, z + dz * s + sz * s * .7, sx * -.4, .9, sz * -.4, rgb), q = Solid.Vertex(x + dx * s - sx * s * .7, y + dy * s * 1.1, z + dz * s - sz * s * .7, sx * .4, .9, sz * .4, rgb);
            Solid.Tri(a, m, p); Solid.Tri(p, m, t); Solid.Tri(a, q, m); Solid.Tri(m, q, t);
        }

        void Trapped(Fighter u, double k)
        {
            double r = u.R * .55 + .1, own = Own(u) * 6, c = Math.Cos(own), s = Math.Sin(own), open = 1.25 * (1 - k) + .12; int iron = 0x8e949e;
            (double x, double y, double z) To(double px, double py, double pz) => (u.X + px * c + pz * s, u.Y + py, u.Z - px * s + pz * c);
            Sketch.Hoop(Solid, u.X, u.Y + .03, u.Z, r + .05, .028, 0x6c717a, 16, 1);
            for (int side = -1; side < 2; side += 2) // two jaws on one hinge, shut round his shins
            {
                double up = Math.Cos(open), over = Math.Sin(open) * side; (double x, double y, double z) Jaw(double t) { double a = t * Math.PI, d = Math.Sin(a) * r * .62; return To(Math.Cos(a) * (r + .03), .04 + d * up, d * over + side * .03); }
                Sketch.Cord(Solid, Jaw, 10, t => .032, iron, 1, 4);
                for (int i = 0; i < 6; i++) { double t = .16 + i * .136; var p = Jaw(t); double dx = (u.X - p.x), dz = (u.Z - p.z); Effects.Dart(Solid, p.x + dx * .1, p.y + .05, p.z + dz * .1, dx * .5, .8, dz * .5, .075, .024, 0xc4c9d1, 1); }
            }
            for (int i = 0; i < 6; i++) { var p = To(r + .14 + i * .1, .03, .04 * Math.Sin(i * 1.9)); Put("xlink", p.x, p.y, p.z, own + Math.PI / 2, 0, i % 2 == 0 ? 0 : Math.PI / 2, .8); } // the chain and its peg
            var e = To(r + .78, .06, 0); Solid.Box(e.x, e.y, e.z, .06, .2, .06, 0x6b4a2c, own, .2);
        }

        /// <summary>A kraken's arm: over the ground in a wave, twice round the middle of him it holds, the tip curling up behind; pale suckers along the inner side. It breathes as it squeezes.</summary>
        void Coil(Fighter u, Fighter g, double now)
        {
            double k = Clamp(u.GrabT / .3), dx = u.X - g.X, dz = u.Z - g.Z, l = Math.Sqrt(dx * dx + dz * dz) + 1e-6, own = Own(u) * 6, tall = Fighter.HeadH(u), hold = .5 + .5 * Math.Sin(now * 8.5), thick = .1 + .035 * u.R, r = (u.R * .62 + thick * .8) * (1.05 - .07 * hold), low = u.Y + tall * .3; dx /= l; dz /= l;
            double x0 = g.X + dx * g.R * .55, z0 = g.Z + dz * g.R * .55, a0 = Math.Atan2(-dz, -dx) - .5, xa = u.X + Math.Cos(a0) * r, za = u.Z + Math.Sin(a0) * r, arch = .35 + .14 * l; const double reach = .36, turns = 2.15 * 2 * Math.PI;
            (double x, double y, double z) At(double t)
            {
                if (t < reach) { double s = t / reach, wave = .16 * Math.Sin(s * 7 + now * 5 + own) * Math.Sin(s * Math.PI); return (x0 + (xa - x0) * s - dz * wave, .4 + (low - .4) * s + arch * Math.Sin(s * Math.PI), z0 + (za - z0) * s + dx * wave); }
                double w = (t - reach) / (1 - reach), a = a0 + turns * w, end = Math.Max(0, (w - .84) / .16), wide = r + .12 * end * (1 + .5 * Math.Sin(now * 6 + own)); return (u.X + Math.Cos(a) * wide, low + thick * 3.7 * w + .26 * end * end, u.Z + Math.Sin(a) * wide);
            }
            double Thick(double t) => (t < reach ? .2 + (thick - .2) * t / reach : thick * (1 - .72 * Math.Pow((t - reach) / (1 - reach), 2.2))) * k;
            Sketch.Cord(Solid, At, 54, Thick, 0x8a2f68, 0, 7);
            for (int j = 1; j < 16; j++)
            {
                double t = j / 16.0 * .9, th = Thick(t); var p = At(t); if (t < reach) { Blob(p.x, p.y - th * .85, p.z, th * .42, 0xf0b4d8); continue; }
                double ox = p.x - u.X, oz = p.z - u.Z, ol = Math.Sqrt(ox * ox + oz * oz) + 1e-6; Blob(p.x + ox / ol * th * .72, p.y - th * .62, p.z + oz / ol * th * .72, th * .36, 0xf0b4d8);
            }
        }

        /// <summary>The boa's tail, thrown three times round his captive from the knees to the chest: thick rings that lie on each other, dark blotches on the back, and they tighten with every breath.</summary>
        void Constrict(Fighter u, Fighter v, double now)
        {
            double tall = Fighter.HeadH(v), hold = .5 + .5 * Math.Sin(now * 9), thick = .115 + .05 * v.R, r = (v.R * .64 + thick * .75) * (1.05 - .08 * hold), low = v.Y + tall * .13, a0 = Math.Atan2(u.Z - v.Z, u.X - v.X), xa = v.X + Math.Cos(a0) * r, za = v.Z + Math.Sin(a0) * r, own = Own(u) * 6; const double reach = .12, turns = 3.1 * 2 * Math.PI;
            (double x, double y, double z) At(double t)
            {
                if (t < reach) { double s = t / reach; return (u.X + (xa - u.X) * s, u.Y + .22 + (low - u.Y - .22) * s, u.Z + (za - u.Z) * s); }
                double w = (t - reach) / (1 - reach), a = a0 + turns * w, end = Math.Max(0, (w - .9) / .1), wide = r + .1 * end; return (v.X + Math.Cos(a) * wide, low + thick * 5.4 * w + .1 * end * Math.Sin(now * 5 + own), v.Z + Math.Sin(a) * wide);
            }
            double Thick(double t) => thick * (t < reach ? 1.15 - .15 * t / reach : 1 - .78 * Math.Pow((t - reach) / (1 - reach), 3)) * (1 + .05 * hold);
            Sketch.Cord(Solid, At, 60, Thick, 0x8d8a45, 0, 7);
            for (int j = 0; j < 17; j++) { double t = reach + .02 + j * .05, th = Thick(t); var p = At(t); double ox = p.x - v.X, oz = p.z - v.Z, ol = Math.Sqrt(ox * ox + oz * oz) + 1e-6; Blob(p.x + ox / ol * th * .55, p.y + th * .3, p.z + oz / ol * th * .55, th * .62, 0x4a3a1c); }
        }
    }
}
