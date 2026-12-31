using System;

namespace BattleSim.Core
{
    /// <summary>How each of the Critters looks and moves. All sizes are metres, x to its side, y up, z ahead.</summary>
    public sealed partial class Critters
    {
        /* ---- a small body in its own space ---- */
        double ox, oy, oz, size, squash; double m00, m01, m02, m10, m11, m12, m20, m21, m22; int kind; // where it stands and how it is turned
        void Stand(double x, double y, double z, double yaw, double pitch, double roll, double s, double tall = 1)
        {
            ox = x; oy = y; oz = z; size = s; squash = tall; double cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(pitch), sp = Math.Sin(pitch), cr = Math.Cos(roll), sr = Math.Sin(roll); // pitch above 0: the nose goes up
            m00 = cy * cr + sy * sp * -sr; m01 = -cy * sr - sy * sp * cr; m02 = sy * cp; m10 = cp * sr; m11 = cp * cr; m12 = sp; m20 = -sy * cr - cy * sp * sr; m21 = sy * sr - cy * sp * cr; m22 = cy * cp;
        }
        int Dot(double x, double y, double z, double nx, double ny, double nz, int rgb, double shade)
        {
            double sx = 1 / Math.Sqrt(squash), l = 1 / Math.Sqrt(nx * nx + ny * ny + nz * nz + 1e-12); x *= size * sx; y *= size * squash; z *= size * sx; nx *= l; ny *= l; nz *= l;
            return Shape.Vertex(ox + m00 * x + m01 * y + m02 * z, oy + m10 * x + m11 * y + m12 * z, oz + m20 * x + m21 * y + m22 * z, m00 * nx + m01 * ny + m02 * nz, m10 * nx + m11 * ny + m12 * nz, m20 * nx + m21 * ny + m22 * nz, rgb, shade, kind);
        }
        /// <summary>A rounded lump, its lower side in another colour if one is given; tip: its far end raised by so much.</summary>
        void Lump(double x, double y, double z, double rx, double ry, double rz, int rgb, int under = -1, double tip = 0, int rings = 5, int sides = 7)
        {
            double c = Math.Cos(tip), s = Math.Sin(tip); int at = Shape.Count;
            for (int i = 0; i <= rings; i++) { double a = Math.PI * i / rings, w = Math.Sin(a), h = Math.Cos(a); for (int k = 0; k < sides; k++) { double b = 2 * Math.PI * (k + .5) / sides, u = w * Math.Sin(b), f = w * Math.Cos(b), py = h * ry, pz = f * rz, ny = h / ry, nz = f / rz; Dot(x + u * rx, y + py * c + pz * s, z - py * s + pz * c, u / rx, ny * c + nz * s, -ny * s + nz * c, under >= 0 && h < -.25 ? under : rgb, .8 + .2 * Math.Min(1, h + .8)); } }
            for (int i = 0; i < rings; i++) for (int k = 0; k < sides; k++) { int a = at + i * sides + k, b = at + i * sides + (k + 1) % sides; if (i > 0) Shape.Tri(a, b, a + sides); if (i < rings - 1) Shape.Tri(b, b + sides, a + sides); }
        }
        void Eye(double x, double y, double z, double r, int rgb = 0x1c1a20) => Lump(x, y, z, r, r, r, rgb, -1, 0, 2, 4);
        /// <summary>A limb from one place to another, as thick at each end as told; flat below 1 squeezes it from front to back.</summary>
        void Limb(double x0, double y0, double z0, double x1, double y1, double z1, double r0, double r1, int rgb, int sides = 5, int end = -1)
        {
            double dx = x1 - x0, dy = y1 - y0, dz = z1 - z0, l = Math.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-9; dx /= l; dy /= l; dz /= l; double ax = Math.Abs(dy) > .9 ? 1 : dz, ay = 0, az = Math.Abs(dy) > .9 ? 0 : -dx, q = Math.Sqrt(ax * ax + az * az) + 1e-9; ax /= q; az /= q;
            double bx = dy * az - dz * ay, by = dz * ax - dx * az, bz = dx * ay - dy * ax; int at = Shape.Count; if (end < 0) end = rgb;
            for (int i = 0; i < 2; i++) for (int k = 0; k < sides; k++) { double a = 2 * Math.PI * k / sides, c = Math.Cos(a), s = Math.Sin(a), nx = ax * c + bx * s, ny = ay * c + by * s, nz = az * c + bz * s, r = i == 0 ? r0 : r1; Dot((i == 0 ? x0 : x1) + nx * r, (i == 0 ? y0 : y1) + ny * r, (i == 0 ? z0 : z1) + nz * r, nx, ny, nz, i == 0 ? rgb : end, ny < -.3 ? .82 : 1); }
            for (int k = 0; k < sides; k++) { int a = at + k, b = at + (k + 1) % sides; Shape.Tri(a, b, a + sides); Shape.Tri(b, b + sides, a + sides); }
        }
        void Leaf(double[] a, double[] b, double[] c, int ra, int rb, int rc) // a thin sheet: a wing, a tail
        {
            double ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2], vx = c[0] - a[0], vy = c[1] - a[1], vz = c[2] - a[2], nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx; if (ny < 0) { nx = -nx; ny = -ny; nz = -nz; }
            int i = Dot(a[0], a[1], a[2], nx, ny, nz, ra, 1); Dot(b[0], b[1], b[2], nx, ny, nz, rb, 1); Dot(c[0], c[1], c[2], nx, ny, nz, rc, 1); Shape.Tri(i, i + 1, i + 2);
        }
        static double[] V(double x, double y, double z) => new[] { x, y, z };
        static double Ease(double u) { u = Math.Max(0, Math.Min(1, u)); return u * u * (3 - 2 * u); }

        /// <summary>All that are to be seen, as one mesh.</summary>
        public void Draw()
        {
            Shape.Clear(); foreach (var c in All)
            {
                if (!c.Seen) continue; var o = c.Of; kind = o.Kind; double grow = 1, dive = 0; if (c.Form != Form.Bird && c.Form != Form.Moth) { if (c.Doing == Doing.Hide) dive = Ease(c.T / .4); else if (c.Doing == Doing.Back) dive = 1 - Ease(c.T / .7); if (dive > .98) continue; grow = 1 - .35 * dive; }
                int back = Look.Times(o.Back, Math.Min(1, c.Tint)), belly = o.Belly; double s = c.Size * grow;
                switch (c.Form) { case Form.Hare: Hare(c, s, dive, back, belly, o.Spot); break; case Form.Bird: Bird(c, s, back, belly, o.Spot); break; case Form.Crab: Crab(c, s, dive, back, belly, o.Spot); break; case Form.Lizard: Lizard(c, s, dive, back, belly, o.Spot); break; case Form.Frog: Frog(c, s, dive, back, belly, o.Spot); break; case Form.Penguin: Penguin(c, s, dive, back, belly, o.Spot); break; case Form.Beetle: Beetle(c, s, dive, back, belly, o.Spot); break; default: Moth(c, s, back, belly, o.Spot); break; }
                if (dive > 0 && c.Doing == Doing.Hide) Clods(c, dive);
            }
            kind = 0;
        }
        /// <summary>Earth thrown up where one dives in.</summary>
        void Clods(One c, double u)
        {
            kind = 0; Stand(c.X, c.Y, c.Z, c.Face, 0, 0, 1); for (int i = 0; i < 6; i++) { double a = i * 1.05 + c.Phase, r = .12 + u * (.3 + .1 * (i % 3)), y = .5 * u * (1.1 - u) * (2 + i % 3 * .5); Lump(Math.Sin(a) * r, y, Math.Cos(a) * r, .05, .04, .05, 0x7a6248, -1, a, 2, 4); }
        }
        bool Moving(One c) => c.Doing == Doing.Stroll || c.Doing == Doing.Flee;

        void Hare(One c, double s, double dive, int back, int belly, int pink)
        {
            bool go = Moving(c), run = c.Doing == Doing.Flee; double u = c.Step - Math.Floor(c.Step), air = go ? Math.Sin(Math.PI * Math.Min(1, u / .7)) : 0, kick = go ? Math.Cos(Math.PI * Math.Min(1, u / .7)) : 0, up = !go && c.Act == 1 ? Ease(c.T * 3) * Ease((c.Left) * 3) : 0, nib = !go && c.Act == 2 ? Math.Max(0, Math.Sin(c.T * 13)) * .035 : 0; // up: on its hind legs, looking round
            if (c.Doing == Doing.Back) up = Ease(c.T / .7); double leap = run ? .34 : .16, pitch = go ? kick * (run ? .42 : .25) : .18 + up * .62, look = up * Math.Sin(c.T * 2.2 + c.Phase) * .5;
            Stand(c.X, c.Y + air * leap - dive * .75 * s, c.Z, c.Face, pitch - dive * .9, 0, s * 1.15); double lng = run ? 1 + .22 * air : 1;
            Lump(0, .2, 0, .125, .135, .21 * lng, back, belly, .12); Lump(-.095, .14, -.12, .06, .1, .12, back, -1, .3, 4, 5); Lump(.095, .14, -.12, .06, .1, .12, back, -1, .3, 4, 5); Lump(0, .22, -.23 * lng, .055, .06, .05, 0xffffff, -1, 0, 3, 5);
            double hz = -.05 - (run ? air * .2 : air * .08), hy = .02 - (go ? .02 * air : up * .1); foreach (int k in side) { Limb(.1 * k, .1, -.12, .1 * k, hy, hz - .1, .04, .03, back, 4); Limb(.1 * k, hy, hz - .1, .1 * k, hy + .01, hz + .07 - (run ? air * .1 : 0), .032, .025, belly, 4); double fz = .17 + (go ? air * .1 * (run ? 1 : .5) : 0); Limb(.055 * k, .15, .13, .055 * k, up * .12 + (go ? .05 * air : 0), fz + up * .05, .035, .024, back, 4, belly); }
            double hx = Math.Sin(look) * .05, y0 = .36 - nib, z0 = .2 + nib; Lump(hx, y0, z0, .078, .082, .11, back, belly, -.1); Lump(hx + look * .05, y0 - .025, z0 + .085, .04, .035, .04, belly, -1, 0, 3, 5); Eye(hx + look * .05, y0 - .005, z0 + .125, .013, pink); Eye(hx - .066, y0 + .025, z0 + .045, .019); Eye(hx + .066, y0 + .025, z0 + .045, .019);
            double lay = run ? .95 : go ? .5 : 0; foreach (int k in side) { double tw = Math.Max(0, Math.Sin(t * 1.7 + c.Phase + k)) > .96 ? .05 : 0, bx = hx + (.075 + tw) * k + .02 * k * lay, by = y0 + .33 - lay * .2, bz = z0 - .07 - lay * .22; Limb(hx + .035 * k, y0 + .06, z0 - .01, (hx + .035 * k + bx) / 2 + .012 * k, (y0 + .06 + by) / 2, (z0 - .01 + bz) / 2 + .01, .024, .036, back, 5); Limb((hx + .035 * k + bx) / 2 + .012 * k, (y0 + .06 + by) / 2, (z0 - .01 + bz) / 2 + .01, bx, by, bz, .036, .006, back, 5, pink); }
        }
        static readonly int[] side = { -1, 1 };

        void Bird(One c, double s, int back, int belly, int beak)
        {
            bool fly = c.Doing == Doing.Flee && c.T >= 0 || c.Doing == Doing.Back, go = c.Doing == Doing.Stroll; double u = c.Step - Math.Floor(c.Step), hop = go ? Math.Sin(Math.PI * Math.Min(1, u / .7)) * .09 : 0, peck = !fly && !go && c.Act != 1 ? Math.Pow(Math.Max(0, Math.Sin(c.T * 3.1 + c.Phase)), 6) : 0, land = c.Doing == Doing.Back ? Ease((c.T - 2.3) / .8) : 0;
            Stand(c.X, c.Y + hop * s + (fly ? 0 : .02), c.Z, c.Face, fly ? c.Doing == Doing.Flee ? .35 : .1 + land * .6 : -peck * 1.0, 0, s * 1.55); double nod = !fly && c.Act == 1 ? .02 * Math.Sign(Math.Sin(c.T * 4 + c.Phase)) : 0;
            Lump(0, .15, 0, .078, .078, .14, back, belly, .2); Lump(nod, .255, .105, .058, .056, .062, back, belly, 0, 4, 6); Limb(nod, .25, .155, nod, .24, .225, .02, .002, beak, 4); Eye(nod - .048, .268, .125, .012); Eye(nod + .048, .268, .125, .012);
            Leaf(V(-.03, .14, -.11), V(.03, .14, -.11), V(-.055, .135 + land * -.06, -.29), back, back, back); Leaf(V(.03, .14, -.11), V(.055, .135 + land * -.06, -.29), V(-.055, .135 + land * -.06, -.29), back, back, back);
            if (!fly) { foreach (int k in side) { Lump(.07 * k, .16, -.03, .022, .055, .125, Look.Times(back, .82), -1, .12, 4, 5); Limb(.03 * k, .09, 0, .03 * k, 0, .02, .008, .007, beak, 3); Limb(.03 * k, .005, 0, .03 * k, .005, .06, .008, .004, beak, 3); } return; }
            double rate = c.Doing == Doing.Flee ? 24 : 17 + land * 8, glide = c.Doing == Doing.Back && land <= 0 && Math.Sin(c.T * 4 + c.Phase) > .1 ? 0 : 1, flap = .15 + glide * .95 * Math.Sin(c.Step * rate + c.Phase), tip = flap + glide * .45 * Math.Sin(c.Step * rate + c.Phase - 1); int dark = Look.Times(back, .72);
            foreach (int k in side) { double x1 = .06 + .19 * Math.Cos(flap), y1 = .19 + .19 * Math.Sin(flap), x2 = x1 + .22 * Math.Cos(tip), y2 = y1 + .22 * Math.Sin(tip); Leaf(V(.05 * k, .19, .08), V(x1 * k, y1, .1), V(.05 * k, .18, -.09), back, back, back); Leaf(V(x1 * k, y1, .1), V(x1 * k, y1, -.1), V(.05 * k, .18, -.09), back, dark, back); Leaf(V(x1 * k, y1, .1), V(x2 * k, y2, -.03), V(x1 * k, y1, -.1), back, dark, dark); }
        }

        void Crab(One c, double s, double dive, int back, int belly, int light)
        {
            bool go = Moving(c); double jig = go ? Math.Abs(Math.Sin(c.Step * Math.PI)) * .02 : 0, wave = !go && c.Act == 0 ? Math.Max(0, Math.Sin(c.T * 3.4)) : c.Doing == Doing.Flee ? .7 : 0; Stand(c.X, c.Y + jig - dive * .4 * s, c.Z, c.Face + Math.PI / 2, 0, go ? Math.Sin(c.Step * 2 * Math.PI) * .05 : 0, s * 1.25); // it goes sideways
            Lump(0, .17, 0, .2, .085, .145, back, belly); Lump(-.09, .22, -.03, .035, .02, .03, light, -1, 0, 2, 5); Lump(.07, .23, -.05, .03, .018, .025, light, -1, 0, 2, 5);
            foreach (int k in side)
            {
                Limb(.05 * k, .21, .11, .06 * k, .31, .13, .014, .012, back, 4); Lump(.06 * k, .325, .135, .028, .028, .028, 0xffffff, -1, 0, 3, 5); Eye(.062 * k, .33, .158, .015);
                for (int i = 0; i < 3; i++) { double p = c.Step * 2 * Math.PI + i * 2.1 + (k > 0 ? Math.PI : 0), lift = go ? Math.Max(0, Math.Sin(p)) * .06 : 0, sway = go ? Math.Cos(p) * .05 : 0, z = -.1 + i * .075; Limb(.16 * k, .16, z, .28 * k + sway, .2 + lift, z * 1.4, .02, .017, back, 4); Limb(.28 * k + sway, .2 + lift, z * 1.4, .37 * k + sway, lift, z * 1.7, .017, .005, back, 4, light); }
                double cy = .17 + wave * .2 * (k > 0 || c.Doing == Doing.Flee ? 1 : .3), snap = .025 + .035 * Math.Max(0, Math.Sin(t * 9 + c.Phase + k)) * (wave > .1 ? 1 : .2); Limb(.17 * k, .17, .08, .27 * k, cy, .17, .026, .024, back, 4); Lump(.27 * k, cy + .02, .22, .055, .05, .065, back, -1, 0, 4, 6); Limb(.29 * k, cy + .03, .26, .27 * k - snap * k * .3, cy + .04 + snap, .35, .03, .006, back, 4, light); Limb(.25 * k, cy + .01, .26, .25 * k, cy - .01, .34, .024, .005, back, 4, light);
            }
        }

        void Lizard(One c, double s, double dive, int back, int belly, int mark)
        {
            bool go = Moving(c); double p = c.Step * 2 * Math.PI, bend = go ? Math.Sin(p) * .05 : 0, push = !go && c.Act == 1 ? Math.Abs(Math.Sin(c.T * 4)) * .035 : 0; Stand(c.X, c.Y - dive * .3 * s, c.Z, c.Face, dive * -.5 + push * 3, 0, s * 1.6);
            Lump(0, .085, 0, .07, .05, .17, back, belly, 0, 4, 7); Lump(bend * .8, .1 + push, .215, .052, .042, .085, back, belly, 0, 4, 6); Eye(bend * .8 - .042, .125 + push, .235, .014); Eye(bend * .8 + .042, .125 + push, .235, .014); for (int i = 0; i < 4; i++) Lump(0, .13 - i * .004, .1 - i * .075, .016 + .006 * (i % 2), .012, .026, mark, -1, 0, 2, 4);
            double x = 0, z = -.14, a = 0; for (int i = 0; i < 5; i++) { a += Math.Sin((go ? p : t * 1.6 + c.Phase) - i * .8) * (go ? .4 : .22) + .05; double x1 = x + Math.Sin(a) * .085, z1 = z - Math.Cos(a) * .085; Limb(x, .075 - i * .012, z, x1, .063 - i * .01, z1, .045 - i * .009, .036 - i * .0088, back, 5, i % 2 == 0 ? mark : back); x = x1; z = z1; }
            foreach (int k in side) for (int i = 0; i < 2; i++) { double q = p + (k > 0 ? Math.PI : 0) + i * Math.PI, step = go ? Math.Sin(q) * .06 : 0, lift = go ? Math.Max(0, Math.Cos(q)) * .04 : 0, z0 = i == 0 ? .1 : -.1; Limb(.05 * k, .08, z0, .13 * k, .075 + lift, z0 + step * .5, .022, .018, back, 4); Limb(.13 * k, .075 + lift, z0 + step * .5, .155 * k, .005 + lift, z0 + step + .035, .018, .012, back, 4, belly); }
        }

        void Frog(One c, double s, double dive, int back, int belly, int mark)
        {
            bool go = Moving(c); double u = c.Step - Math.Floor(c.Step), air = go ? Math.Sin(Math.PI * Math.Min(1, u / .7)) : 0, tilt = go ? Math.Cos(Math.PI * Math.Min(1, u / .7)) * .5 : .3, sing = !go && c.Act == 0 ? Math.Max(0, Math.Sin(c.T * 5)) : 0; Stand(c.X, c.Y + air * (c.Doing == Doing.Flee ? .42 : .22) - dive * .45 * s, c.Z, c.Face, tilt * (go ? 1 : .6) - dive, 0, s * 1.3, go && u > .75 ? .88 : 1);
            Lump(0, .13, -.01, .125, .09, .155, back, belly); Lump(0, .16, .1, .1, .062, .085, back, belly, 0, 4, 7); Lump(0, .1, .125, .06 + sing * .035, .035 + sing * .04, .045 + sing * .035, belly, -1, 0, 3, 6); for (int i = 0; i < 3; i++) Lump((i - 1) * .055, .215 - Math.Abs(i - 1) * .02, -.05 - i % 2 * .04, .022, .01, .022, mark, -1, 0, 2, 4);
            foreach (int k in side)
            {
                Lump(.058 * k, .225, .105, .036, .036, .036, back, -1, 0, 3, 5); Eye(.066 * k, .232, .128, .022); double kx = .15 - air * .05, kz = .02 - air * .16, fy = -air * .06; Limb(.09 * k, .1, -.1, kx * k, .13 - air * .06, kz, .05, .036, back, 5); Limb(kx * k, .13 - air * .06, kz, .15 * k, .015 + fy, -.12 - air * .16, .034, .02, back, 5); Limb(.15 * k, .012 + fy, -.12 - air * .16, .17 * k, .012 + fy, .02 - air * .3, .026, .012, back, 4, belly);
                Limb(.09 * k, .1, .09, .12 * k, .01 + air * .04, .15 + air * .05, .026, .02, back, 4); Limb(.12 * k, .012 + air * .04, .14 + air * .05, .135 * k, .01 + air * .04, .2 + air * .05, .022, .012, back, 4, belly);
            }
        }

        void Penguin(One c, double s, double dive, int back, int belly, int beak)
        {
            bool slide = c.Doing == Doing.Flee; double down = slide ? Ease(c.Run / .25) : 0, p = c.Step * 2 * Math.PI, sway = c.Doing == Doing.Stroll ? Math.Sin(p) * .16 : 0, call = c.Doing == Doing.Rest && c.Act == 1 ? Math.Max(0, Math.Sin(c.T * 2.5)) : 0; Stand(c.X, c.Y + down * .13 * s - dive * .8 * s, c.Z, c.Face, -down * 1.45 - dive * .3, sway, s * 1.1); // away it goes on its belly
            Lump(0, .29, 0, .15, .26, .135, back); Lump(0, .27, .035, .125, .225, .118, belly, -1, 0, 5, 7); double hy = .56 + call * .02, tip = call * .5 + down * 1.2; Lump(0, hy, .01, .088, .09, .09, back); foreach (int k in side) Lump(.05 * k, hy - .01, .055, .036, .05, .038, belly, -1, 0, 3, 5); Limb(0, hy, .085, 0, hy - .01 + tip * .07, .18, .026, .004, beak, 4); Eye(-.048, hy + .022, .085, .014); Eye(.048, hy + .022, .085, .014);
            foreach (int k in side) { double lift = c.Doing == Doing.Stroll ? .18 + .1 * Math.Sin(p * 2) : call * .5 + down * .15; Limb(.13 * k, .43, 0, (.17 + lift * .2) * k, .28 + lift * .08, -.02, .032, .04, back, 5); Limb((.17 + lift * .2) * k, .28 + lift * .08, -.02, (.19 + lift * .4) * k, .15 + lift * .2, -.03 - down * .05, .04, .01, back, 5); double up = c.Doing == Doing.Stroll ? Math.Max(0, Math.Sin(p) * k) * .06 : 0; Lump(.065 * k, .015 + up, .06 - down * .08, .042, .02, .075, beak, -1, down * -1.2, 3, 5); }
            Limb(0, .08, -.1, 0, .02, -.2, .04, .008, back, 4);
        }

        void Beetle(One c, double s, double dive, int back, int belly, int spot)
        {
            bool go = Moving(c); double p = c.Step * 2 * Math.PI, open = !go && c.Act == 2 ? Math.Max(0, Math.Sin(c.T * 2.4)) * .35 : 0; Stand(c.X, c.Y - dive * .35 * s, c.Z, c.Face, -dive * .6, go ? Math.Sin(p) * .06 : 0, s * 1.5);
            Lump(0, .09, -.01, .1, .055, .15, belly, -1, 0, 3, 7); foreach (int k in side) { Lump((.05 + open * .12) * k, .13 + open * .06, -.045, .062, .058, .135, back, -1, open * .4, 4, 6); Lump((.066 + open * .12) * k, .175 + open * .06, -.005, .022, .014, .024, spot, -1, 0, 2, 5); Lump((.07 + open * .12) * k, .168 + open * .06, -.1, .02, .014, .022, spot, -1, 0, 2, 5); }
            Lump(0, .12, .1, .072, .05, .055, belly, -1, 0, 3, 6); Lump(0, .11, .165, .045, .036, .04, belly, -1, 0, 3, 5); Eye(-.034, .125, .185, .014, 0xffffff); Eye(.034, .125, .185, .014, 0xffffff);
            foreach (int k in side) { Limb(.02 * k, .135, .19, .06 * k, .19 + .012 * Math.Sin(t * 4 + k + c.Phase), .27, .007, .005, belly, 3); for (int i = 0; i < 3; i++) { double q = p + i * Math.PI + (k > 0 ? Math.PI : 0), lift = go ? Math.Max(0, Math.Sin(q)) * .03 : 0, step = go ? Math.Cos(q) * .04 : 0, z = .08 - i * .085; Limb(.08 * k, .09, z, .15 * k, .11 + lift, z + step, .012, .01, belly, 3); Limb(.15 * k, .11 + lift, z + step, .185 * k, lift, z + step * 1.5 - .01, .01, .005, belly, 3); } }
        }

        void Moth(One c, double s, int wing, int pale, int edge)
        {
            double near = c.Calm > 0 ? 17 : 12, flap = .35 + .95 * Math.Sin(c.Step * near + c.Phase); Stand(c.X, c.Y, c.Z, c.Face, .15, 0, s * 1.5); int body = kind == 2 ? edge : 0x3a3036; Limb(0, 0, -.07, 0, .01, .07, .008, .012, body, 4);
            foreach (int k in side)
            {
                double cs = Math.Cos(flap) * k, sn = Math.Sin(flap); double[] W(double a, double z) => V(.008 * k + a * cs, .01 + a * sn, z);
                Leaf(W(0, .05), W(.15, .13), W(.17, .03), wing, edge, edge); Leaf(W(0, .05), W(.17, .03), W(0, -.02), wing, edge, pale); Leaf(W(0, 0), W(.13, -.02), W(.1, -.12), wing, edge, edge); Leaf(W(0, 0), W(.1, -.12), W(0, -.05), wing, edge, wing); Limb(.004 * k, .012, .07, .03 * k, .05, .12, .003, .002, body, 3);
            }
        }
    }
}
