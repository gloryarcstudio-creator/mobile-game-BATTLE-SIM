using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>
    /// What is drawn on the ground while fighters are placed: a ring under the finger (his place, or a cross where he can't stand, or the
    /// eraser's ring), how far a shooter reaches and whom of the foes he reaches at once, and a glow along the edge of the zone. In the battle
    /// too: a line before each one who has the order «Стоять», and a ring round the one the camera follows.
    /// One soft mesh (see Effects.Mist): a corner's fourth number is how thick the colour is there.
    /// </summary>
    public sealed class Marker
    {
        public enum Is { Ok, Bad, Erase }
        /// <summary>From here on a fighter is said to shoot: his reach is drawn.</summary>
        public const double Far = 4.9;
        public readonly Shape Shape = new Shape();
        const double Y = .07; const int White = 0xffffff, Red = 0xff4a38, Yellow = 0xffcf3a, Gold = 0xffc21f;

        double x, z, r = .5, t, on, linger, wrong; double reach; Is what; int side = 0x5b8cf0; double ahead = -1; bool held;
        /// <summary>Is there anything to be seen but the zone?</summary>
        public bool On => on > .01;

        /// <summary>The finger is here. size: the fighter's radius; range: how far he strikes; team: whose zone it is, so where the foe stands.</summary>
        public void Point(double px, double pz, double size, Is now, double range, int team, int rgb)
        {
            if (on < .05) { x = px; z = pz; r = 0; } if (now == Is.Bad && what != Is.Bad) wrong = 1;
            toX = px; toZ = pz; toR = size; what = now; reach = range > Far && now == Is.Ok ? range : 0; side = rgb; ahead = team == 0 ? -1 : 1; held = true; linger = 0;
        }
        double toX, toZ, toR = .5;
        /// <summary>The finger is gone: the ring stays for a moment, the longer where there is a reach to be seen.</summary>
        public void Lift() { if (held) { held = false; linger = reach > 0 ? 1.1 : .15; } }
        /// <summary>All gone at once.</summary>
        public void Clear() { on = linger = fa = 0; held = focused = false; posts.Clear(); golds.Clear(); Shape.Clear(); }

        sealed class Post { public double X, Z, R, Face, A; public int Rgb; public bool Seen, Off; public int Stars; }
        readonly Dictionary<object, Post> posts = new Dictionary<object, Post>(), golds = new Dictionary<object, Post>(); readonly List<object> over = new List<object>(); double fx, fz, fr, fa; int fRgb; bool focused;
        /// <summary>He has the order «Стоять»; said anew each frame before Step, and when it is said no more his line springs open and is gone.</summary>
        public void Guard(object who, double px, double pz, double size, double face, int rgb)
        {
            if (!posts.TryGetValue(who, out var p)) posts[who] = p = new Post(); p.X = px; p.Z = pz; p.R = size; p.Face = face; p.Rgb = rgb; p.Seen = true;
        }
        /// <summary>A veteran of the rush, or one of a hardened wave: a gold bow behind him with one to three studs. boost: how much more health he has, 1.1 to 1.3 and above.</summary>
        public void Veteran(object who, double px, double pz, double size, double face, double boost)
        {
            if (!golds.TryGetValue(who, out var p)) golds[who] = p = new Post(); p.X = px; p.Z = pz; p.R = size; p.Face = face; p.Seen = true; p.Stars = Studs(boost);
        }
        public static int Studs(double boost) => boost <= 1 ? 0 : Math.Max(1, Math.Min(3, (int)Math.Round((boost - 1) * 10)));
        /// <summary>The camera goes after this one; said anew each frame before Step.</summary>
        public void Follow(double px, double pz, double size, int rgb) { fx = px; fz = pz; fr = size; fRgb = rgb; focused = true; }
        /// <summary>Is there anything at all to be drawn, the zone apart?</summary>
        public bool Any => On || posts.Count + golds.Count > 0 || fa > .01;

        public void Step(double dt)
        {
            fa = Near(fa, focused ? 1 : 0, dt * 6); focused = false;
            Age(posts, dt); Age(golds, dt);
            t += dt; if (!held) linger -= dt; bool shown = held || linger > 0; on = Near(on, shown ? 1 : 0, dt * (shown ? 14 : 5)); wrong = Math.Max(0, wrong - dt * 3);
            double k = 1 - Math.Exp(-dt * 26); x += (toX - x) * k; z += (toZ - z) * k; r += (toR - r) * (1 - Math.Exp(-dt * 15));
        }
        void Age(Dictionary<object, Post> all, double dt)
        {
            foreach (var q in all) { var p = q.Value; p.A = Near(p.A, p.Seen ? 1 : 0, dt * (p.Seen ? 6 : 2.6)); if (!p.Seen && p.A <= 0) over.Add(q.Key); p.Off = !p.Seen; p.Seen = false; } foreach (var q in over) all.Remove(q); over.Clear();
        }
        static double Near(double a, double b, double d) => a < b ? Math.Min(b, a + d) : Math.Max(b, a - d);

        /// <summary>Draws it anew. zone: where the side may stand; foes: those who stand against it, with their radii.</summary>
        public void Draw(Zone? zone, int zoneRgb, IReadOnlyList<(double x, double z, double r)> foes)
        {
            Shape.Clear(); if (zone.HasValue) Edge(zone.Value, zoneRgb); foreach (var p in golds.Values) Laurels(p); foreach (var p in posts.Values) Line(p);
            if (fa > .01) { double q = fr * 1.35 + .24 + .5 * (1 - fa); Pool(fx, fz, q, fRgb, .35 * fa); for (int i = 0; i < 3; i++) Arc(fx, fz, q, -t * 1.1 + i * 2 * Math.PI / 3, 1.5, .08, White, .95 * fa); }
            if (!On) return;
            double beat = .5 + .5 * Math.Sin(t * 5), ring = r * 1.25 + .16 + .05 * beat, a = on;
            if (what == Is.Bad)
            {
                double sway = Math.Sin(t * 46) * .14 * wrong, cx = x + sway, arm = Math.Min(.42, ring * .55); Pool(cx, z, ring, Red, .42 * a); Arc(cx, z, ring, 0, 2 * Math.PI, .1, Red, a);
                Stroke(cx - arm, z - arm, cx + arm, z + arm, .13, White, a); Stroke(cx - arm, z + arm, cx + arm, z - arm, .13, White, a); return;
            }
            if (what == Is.Erase) { ring = .95 + .05 * beat; Pool(x, z, ring, Yellow, .5 * a); for (int i = 0; i < 8; i++) Arc(x, z, ring, t * .9 + i * Math.PI / 4, .5, .11, Yellow, a); return; }
            Pool(x, z, ring, side, .55 * a); for (int i = 0; i < 4; i++) Arc(x, z, ring, t * .8 + i * Math.PI / 2, 1.15, .085, White, a);
            { double tip = z + ahead * (ring + .52 + .1 * beat), w = .3, back = tip - ahead * .26; Stroke(x - w, back, x, tip, .1, White, a); Stroke(x, tip, x + w, back, .1, White, a); } // towards the foe
            if (reach <= 0) return;
            double wide = 1.15, full = reach + r, mid = ahead < 0 ? -Math.PI / 2 : Math.PI / 2; int n = Math.Max(8, (int)Math.Round(full * wide * 2 / 1.3)); double step = wide * 2 / n;
            for (int i = 0; i < n; i++) { double q = Math.Abs((i + .5) / n * 2 - 1), thick = a * .95 * (1 - q * q * q); double from = mid - wide + i * step; if (Battle.OnGround(x + Math.Cos(from + step * .3) * full, z + Math.Sin(from + step * .3) * full)) Arc(x, z, full, from, step * .6, .09, White, thick); }
            Fan(mid, wide, full, .2 * a);
            if (foes != null) foreach (var f in foes) { double dx = f.x - x, dz = f.z - z; if (Math.Sqrt(dx * dx + dz * dz) > full + f.r) continue; double fr = f.r * 1.25 + .14 + .05 * beat; Pool(f.x, f.z, fr, Red, .4 * a); Arc(f.x, f.z, fr, 0, 2 * Math.PI, .08, Red, a); } // these he can reach from there
        }

        /// <summary>The line he holds: a bow of light before his feet and a thinner one beyond it.</summary>
        void Line(Post p)
        {
            double open = p.Off ? 1 - p.A : 0, a = p.A, rad = p.R * 1.3 + .34 + .7 * open, mid = Math.PI / 2 - p.Face, half = .95 * (p.Off ? 1 : Math.Min(1, a * 1.2)) + .2 * open; int c = Look.Mix(p.Rgb, White, .5);
            Arc(p.X, p.Z, rad, mid - half, half * 2, .13, c, a); Arc(p.X, p.Z, rad + .27, mid - half * .62, half * 1.24, .075, c, a * .85);
        }

        /// <summary>The gold bow behind a veteran, and its studs.</summary>
        void Laurels(Post p)
        {
            double a = p.A, rad = p.R * 1.3 + .3, mid = -Math.PI / 2 - p.Face, gap = .34 / rad; Arc(p.X, p.Z, rad, mid - 1.05 * a, 2.1 * a, .065, Gold, a * .9);
            for (int i = 0; i < p.Stars; i++) { double q = mid + (i - (p.Stars - 1) / 2.0) * gap * 1.5, cx = p.X + Math.Cos(q) * (rad + .02), cz = p.Z + Math.Sin(q) * (rad + .02); Pool(cx, cz, .15 * a, 0xb87a10, a); Pool(cx, cz, .1 * a, Gold, a); }
        }

        int V(double px, double pz, int rgb, double thick) => Shape.Vertex(px, Y, pz, 0, 1, 0, rgb, thick, 8);
        /// <summary>A light band round a spot, soft at both edges.</summary>
        void Arc(double cx, double cz, double rad, double from, double len, double w, int rgb, double thick)
        {
            if (thick < .02 || rad < .05) return; int n = Math.Max(3, (int)Math.Ceiling(len * Math.Sqrt(rad) * 5)), at = Shape.Count;
            for (int i = 0; i <= n; i++) { double q = from + len * i / n, c = Math.Cos(q), s = Math.Sin(q); V(cx + c * (rad - w), cz + s * (rad - w), rgb, 0); V(cx + c * (rad - w * .45), cz + s * (rad - w * .45), rgb, thick); V(cx + c * (rad + w * .45), cz + s * (rad + w * .45), rgb, thick); V(cx + c * (rad + w), cz + s * (rad + w), rgb, 0); }
            for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) Quad(at + i * 4 + k, at + i * 4 + k + 1, at + i * 4 + k + 5, at + i * 4 + k + 4);
        }
        /// <summary>A straight stroke, soft at the sides.</summary>
        void Stroke(double x0, double z0, double x1, double z1, double w, int rgb, double thick)
        {
            double dx = x1 - x0, dz = z1 - z0, l = Math.Sqrt(dx * dx + dz * dz) + 1e-9, nx = -dz / l * w, nz = dx / l * w; dx *= w * .3 / l; dz *= w * .3 / l; int at = Shape.Count;
            for (int i = 0; i < 2; i++) { double px = i == 0 ? x0 - dx : x1 + dx, pz = i == 0 ? z0 - dz : z1 + dz; V(px - nx, pz - nz, rgb, 0); V(px - nx * .5, pz - nz * .5, rgb, thick); V(px + nx * .5, pz + nz * .5, rgb, thick); V(px + nx, pz + nz, rgb, 0); }
            for (int k = 0; k < 3; k++) Quad(at + k, at + k + 1, at + k + 5, at + k + 4);
        }
        /// <summary>A pool of colour, thickest at its rim.</summary>
        void Pool(double cx, double cz, double rad, int rgb, double thick)
        {
            const int n = 24; int mid = V(cx, cz, rgb, thick * .35), at = Shape.Count; for (int i = 0; i < n; i++) { double q = i * 2 * Math.PI / n; V(cx + Math.Cos(q) * rad, cz + Math.Sin(q) * rad, rgb, thick); }
            for (int i = 0; i < n; i++) Shape.Tri(mid, at + (i + 1) % n, at + i);
        }
        /// <summary>The ground a shooter covers: hardly seen near him, more towards the end of his reach.</summary>
        void Fan(double mid, double wide, double rad, double thick)
        {
            const int n = 18; int at = Shape.Count;
            for (int i = 0; i <= n; i++) { double u = i * 2.0 / n - 1, q = mid + wide * u, side1 = 1 - u * u; for (int k = 0; k < 3; k++) { double d = rad * (k == 0 ? .45 : k == 1 ? .8 : .985), px = x + Math.Cos(q) * d, pz = z + Math.Sin(q) * d; V(px, pz, White, k == 0 || !Battle.OnGround(px, pz) ? 0 : thick * side1 * (k == 1 ? .4 : 1)); } }
            for (int i = 0; i < n; i++) for (int k = 0; k < 2; k++) Quad(at + i * 3 + k, at + i * 3 + k + 1, at + i * 3 + k + 4, at + i * 3 + k + 3);
        }
        /// <summary>A glow inwards from the edge of the zone, where there is ground.</summary>
        void Edge(Zone q, int rgb)
        {
            double thick = .46 + .06 * Math.Sin(t * 1.7), w = 1.1;
            void Side(double x0, double z0, double x1, double z1, double ix, double iz)
            {
                double l = Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)); int n = Math.Max(1, (int)Math.Round(l)); int at = Shape.Count;
                for (int i = 0; i <= n; i++) { double u = (double)i / n, px = x0 + (x1 - x0) * u, pz = z0 + (z1 - z0) * u, end = Math.Min(1, Math.Min(u, 1 - u) * l / w); V(px, pz, rgb, Battle.OnGround(px, pz) ? thick : 0); V(px + ix * w * end, pz + iz * w * end, rgb, 0); }
                for (int i = 0; i < n; i++) Quad(at + i * 2, at + i * 2 + 1, at + i * 2 + 3, at + i * 2 + 2);
            }
            Side(q.X0, q.Z0, q.X1, q.Z0, 0, 1); Side(q.X0, q.Z1, q.X1, q.Z1, 0, -1); Side(q.X0, q.Z0, q.X0, q.Z1, 1, 0); Side(q.X1, q.Z0, q.X1, q.Z1, -1, 0);
        }
        void Quad(int a, int b, int c, int d) { Shape.Tri(a, b, c); Shape.Tri(a, c, d); }
    }
}
