using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>
    /// The special fields' own things: towers, kegs, cages, cannons, the sleeping dragon, geysers, rivers of lava and so on. What stands still is
    /// put into two meshes when the field is laid; what moves is a list of parts, posed every frame from the battle (which it only reads); rain,
    /// snow, steam and sparks are drawn anew each frame into Air. The pieces come from tools/unity/export-fixtures.js.
    /// </summary>
    public sealed partial class Fixtures
    {
        /// <summary>One moving piece: where it is, how it is turned (yaw, then tilt about x, then roll about z), its size; it may hang on another.</summary>
        public sealed class Part
        {
            public string Name; public Shape Shape; public Part On; public bool Casts = true, Shown = true;
            public double X, Y, Z, Yaw, Tilt, Roll, SX = 1, SY = 1, SZ = 1; public int Tint = 0xffffff;
            public void At(double x, double y, double z) { X = x; Y = y; Z = z; }
            public void Size(double k) { SX = SY = SZ = k; }
        }

        public readonly Shape Stand = new Shape(), Flat = new Shape(), Air = new Shape();
        /// <summary>Those who look on from the stands, and the flags there (none: this field has no stands); Moved: drawn anew just now. Calm: seldom, to spare a slow device.</summary>
        public Shape People; public bool Moved, Calm;
        /// <summary>Pools, each in its own colour; molten: lava rather than water;</summary>
        public readonly List<(Shape shape, int rgb, bool molten)> Pools = new List<(Shape, int, bool)>();
        public readonly List<Part> Parts = new List<Part>();
        /// <summary>Where the blasts and splashes of the field's things go (none: they are left out).</summary>
        public Effects Fx;

        /// <summary>How hard the wind blows over the field now, a minus: to the left; the grass and the trees lean with it.</summary>
        public double Gale { get; private set; }
        /// <summary>Lightning lights the whole field up: 0 to 1.</summary>
        public double Flash { get; private set; }

        const int Blue = 0x4a7fe0, Red = 0xe0503f, Pale = 0xf3e6c0; static int Side(int t) => t == 0 ? Blue : t == 1 ? Red : Pale;
        const double Tau = Math.PI * 2;
        readonly Field f; readonly Look look; readonly Func<double, double, int> ground; readonly Dictionary<string, ModelData.Mesh> kit; readonly Dictionary<string, Shape> shapes = new Dictionary<string, Shape>();
        readonly List<Action<Battle, double>> moves = new List<Action<Battle, double>>(); // what each thing does: the battle (none while placing) and its time (-1 then)
        readonly Random rnd; double now, dt;
        double R(double a, double b) => a + rnd.NextDouble() * (b - a);
        static double Frac(double v) => v - Math.Floor(v);
        /// <summary>A number of its own for each i, always the same.</summary>
        static double H(int i, int k = 0) => Sketch.H(i, k);
        static double Clamp(double v) => Math.Max(0, Math.Min(1, v));

        public Fixtures(Field field, Look look, PropData pieces, Func<double, double, int> groundAt)
        {
            f = field; this.look = look; kit = pieces.All; ground = groundAt; int seed = 17; foreach (char c in field.Id) seed = seed * 31 + c; rnd = new Random(seed);
            Waters(); Fire(); Machines(); Weather(); Beasts();
        }

        /// <summary>Everything where it is now. b: the battle, or none while placing; now: any steadily running clock.</summary>
        public void Pose(Battle b, double clock, double step) { now = clock; dt = step; Air.Clear(); double t = b == null ? -1 : b.Time; foreach (var m in moves) m(b, t);
            foreach (var (h, r) in zones) { h.Shown = Fx == null; double breath = .5 + .5 * Math.Sin(now * 1.6 + h.X); Fx?.Glow(h.X, h.Z, r, .3 + .06 * breath, h.Tint, .62 + .18 * breath); } // how far it reaches: a soft ring of light
        }
        readonly List<(Part ring, double r)> zones = new List<(Part, double)>();

        static readonly (double x, double z, double yaw)[] Mills = { (-10.6, 2.5, Math.PI / 2), (-9.2, -16.4, 2.2) }, Menhirs = { (-24.4, -3.2, .2), (-25, .4, -.25), (-24.2, 3.9, .1) };
        static readonly (double x, double z, double r)[] Craters = { (-17, 3, 1.6), (16.5, -4, 1.3), (-6, 19.5, 1.2), (8, -19.5, 1.5), (20, 9, 1.1), (-19, -10, 1.2) };
        /// <summary>Where the field's own things have laid a floor of their own: soot about the lair, trampled earth about cages, the sand of the hourglass. Flowers, leaves and tiles of the look keep off it: they would lie on it like a cut-out.</summary>
        public static IEnumerable<(double x, double z, double r)> Floored(Field f)
        {
            if (f.Quake) foreach (var (x, z, a, n) in Cracks) foreach (var (px, pz) in Split(x, z, a, n)) yield return (px, pz, .75);
            if (f.Lair) yield return (0, 0, 6.1); if (f.Altar) yield return (0, 0, 5.6); if (f.Turn) yield return (0, 0, 3.3); if (f.Hglass) yield return (0, 0, Field.HgR);
            foreach (var (on, at, r) in new[] { (f.Braz, Field.BrP, 2.1), (f.Spires, Field.SpP, 1.9), (f.Hives, Field.HvP, 1.7), (f.Cages, Field.CgP, 2.9), (f.Portals, Field.PtP, 2.8), (f.Flytrap, Field.FtP, 2.0) }) if (on) foreach (var (x, z) in at) yield return (x, z, r);
            foreach (var q in f.Towers) yield return (q.x, q.z, 2.2); foreach (var q in f.Crys) yield return (q.x, q.z, 1.6); if (f.Meteor) foreach (var c in Craters) yield return (c.x, c.z, c.r * 1.25 + .8);
        }
        /// <summary>Where trees and big stones must not stand, so that the field's own things can be seen.</summary>
        public static IEnumerable<(double x, double z, double r)> KeepClear(Field f)
        {
            if (f.Wind) foreach (var m in Mills) { yield return (m.x, m.z, 3.6); yield return (m.x + Math.Sin(m.yaw) * 2.5, m.z + Math.Cos(m.yaw) * 2.5, 3.2); yield return (m.x + 1, m.z + 4.5, 3); }
            if (f.Fog) foreach (var m in Menhirs) yield return (m.x, m.z, 1.8); if (f.Meteor) foreach (var c in Craters) yield return (c.x, c.z, c.r * 1.25 + 1.2);
            foreach (var p in f.Poppies) yield return (p.X, p.Z, p.R + 1); if (f.Cannon) foreach (var (x, z) in Field.CnP) yield return (x, z, Field.CnR + 1); if (f.Portals) foreach (var (x, z) in Field.PtP) yield return (x, z, 3.4); if (f.Rocks) yield return (-25, 0, 13);
        }

        /* ---- laying things down ---- */
        readonly Dictionary<string, ModelData.Mesh> fitted = new Dictionary<string, ModelData.Mesh>();
        static readonly string[] Same = { "canes", "shoots", "scrap", "works", "pencils", "jellies", "rushes", "straws", "slice", "plate", "lid", "float", "boat", "ring", "reeds", "lily", "poppies", "puffbush", "keg", "gun", "ball", "hive", "foam", "hourglass", "trap", "portal", "pad", "frog", "x", "lostshield", "lostspear", "losthelm", "lostsword" };
        /// <summary>The hide of the sleeping dragon and the skin of its wings in each world; in the others it is green with amber wings.</summary>
        static readonly Dictionary<string, (int Hide, int Wing)> Hides = new Dictionary<string, (int, int)>
        {
            ["volcano"] = (0xa8352a, 0x4a3440), ["frost"] = (0x6fa8d6, 0xcfe8f8), ["glacier"] = (0x5a9ccc, 0xd8f0ff), ["taiga"] = (0x7c8a96, 0xc8503c), ["gloom"] = (0x6a6086, 0x58c8a4), ["dusk"] = (0x7a4f8e, 0xf0a05a), ["desert"] = (0xd09a48, 0x9a4630), ["crags"] = (0xb8683c, 0x3f7f86),
            ["autumn"] = (0xb6502c, 0xf2c04a), ["bloom"] = (0xd0709a, 0xfff0f4), ["bog"] = (0x5f7440, 0xb0884a), ["reef"] = (0x2a94a8, 0xff8a6a), ["peaks"] = (0x58708e, 0xf0c060), ["junk"] = (0xa8683c, 0x6a9a96), ["clockwork"] = (0xc0904a, 0x57a088), ["shrooms"] = (0x9a4450, 0xf0d8b0), ["insects"] = (0x3a8a3a, 0xffc83a),
            ["starfall"] = (0x3f4c9c, 0xc09af4), ["crystal"] = (0x8a62d0, 0xb8f0ff), ["fae"] = (0x2f9c9a, 0xf090d8), ["roses"] = (0x2f8a62, 0xe25a78), ["jelly"] = (0xd860b0, 0x9ae85a), ["paper"] = (0xd8dce4, 0xe8604a), ["candy"] = (0xf088b0, 0x8ad8f8)
        };
        static readonly string[] Drake = { "drbody", "drneck", "drhead", "drjaw", "drwing" };
        /// <summary>A colour of the green dragon in another coat: green becomes hide, the orange of the wings their skin; horn, belly, teeth and tongue stay.</summary>
        internal static int Hide(int c, (int Hide, int Wing) coat)
        {
            int r = c >> 16, g = c >> 8 & 255, b = c & 255; double light = (.3 * r + .6 * g + .1 * b) / 255; int In(int to, double of) { double k = light / of; return k <= 1 ? Look.Times(to, .25 + .75 * k) : Look.Mix(to, 0xffffff, Math.Min(.5, (k - 1) * .5)); }
            if (g > r * 1.15 && g > b * 1.05) return In(coat.Hide, .42); return r > b * 1.9 && r > g * 1.25 && r > 100 ? In(coat.Wing, .62) : c;
        }
        /// <summary>A piece in the stone and the wood of this world.</summary>
        ModelData.Mesh Kit(string name)
        {
            if (fitted.TryGetValue(name, out var m)) return m; if (!kit.TryGetValue(name, out m)) throw new KeyNotFoundException("no such piece: " + name);
            if (!Same.Any(q => name.StartsWith(q, StringComparison.Ordinal)))
            {
                bool rock = name.StartsWith("spire", StringComparison.Ordinal), drake = Array.IndexOf(Drake, name) >= 0; var coat = drake && Hides.TryGetValue(look.Id, out var own) ? own : default; var old = m;
                m = new ModelData.Mesh { Pos = old.Pos, Normal = old.Normal, Shade = old.Shade, Share = old.Share, Colour = old.Colour, Bone0 = old.Bone0, Bone1 = old.Bone1, Index = old.Index, Palette = old.Palette.Select(p => { if (p[4] == 2) return p; int c = p[0] << 16 | p[1] << 8 | p[2]; c = drake ? coat.Hide == 0 ? c : Hide(c, coat) : name == "lair" && p[0] < 150 && p[0] > p[2] && p[0] - p[2] < 60 ? Look.Mix(c, Look.Times(look.Rock, (.3 * p[0] + .6 * p[1] + .1 * p[2]) / 84), .72) : rock ? look.Layer(c) : look.Fit(c); var q = (byte[])p.Clone(); q[0] = (byte)(c >> 16); q[1] = (byte)(c >> 8); q[2] = (byte)c; return q; }).ToArray() };
            }
            return fitted[name] = m;
        }
        void Set(string name, double x, double z, double yaw = 0, double size = 1, double tall = 1, double tint = 1, double y = 0) { if (name.StartsWith("reeds", StringComparison.Ordinal)) Weed(name[5], x, z, yaw, size, y); else Stand.Add(Kit(name), x, y, z, yaw, size, tint, tall); }
        /// <summary>What grows at the water's edge in each world, and what floats there: reeds and lilies, or sticks of candy and slices of marmalade, crystals, pipes, cogs, pencils and paper boats, jelly.</summary>
        static readonly Dictionary<string, (string Edge, string Leaf, int Paint)> Weeds = new Dictionary<string, (string, string, int)>
        {
            ["candy"] = ("canes", "slice", 0xffffff), ["crystal"] = ("shoots", "plate", 0xffffff), ["junk"] = ("scrap", "lid", 0xffffff), ["clockwork"] = ("works", "float", 0xffffff), ["paper"] = ("pencils", "boat", 0xffffff), ["jelly"] = ("jellies", "ring", 0xffffff),
            ["frost"] = ("rushes", null, 0xffffff), ["glacier"] = ("rushes", null, 0xffffff), ["desert"] = ("straws", null, 0xffffff), ["crags"] = ("straws", null, 0xffffff), ["dusk"] = ("straws", null, 0xe8c8b0), ["autumn"] = ("straws", null, 0xf0d0a0), ["gloom"] = ("straws", null, 0x9c98a8), ["volcano"] = ("straws", null, 0x6e5c58),
        };
        void Weed(char kind, double x, double z, double yaw, double size, double y) { bool own = Weeds.TryGetValue(look.Id, out var w); Stand.Add(Kit((own ? w.Edge : "reeds") + kind), x, y, z, yaw, size, 1, 1, own ? w.Paint : 0xffffff); }
        void Lily(int i, double x, double z, double yaw, double size, int paint)
        {
            if (Weeds.TryGetValue(look.Id, out var w) && w.Leaf != null) Lay(w.Leaf + (i & 1), x, z, yaw, size, 0xffffff, .05); else Lay(i % 3 == 1 ? "lilyflower" : "lily", x, z, yaw, size, paint, .07);
        }
        void Lay(string name, double x, double z, double yaw = 0, double size = 1, int paint = 0xffffff, double y = 0) => Flat.Add(Kit(name), x, y, z, yaw, size, 1, 1, paint);
        Part Put(string name, double x, double y, double z, double yaw = 0, double size = 1, int tint = 0xffffff, Part on = null, bool casts = true)
        {
            if (!shapes.TryGetValue(name, out var s)) { shapes[name] = s = new Shape(); s.Add(Kit(name), 0, 0, 0, 0, 1); }
            return Put(name, s, x, y, z, yaw, size, tint, on, casts);
        }
        Part Put(string name, Shape s, double x, double y, double z, double yaw = 0, double size = 1, int tint = 0xffffff, Part on = null, bool casts = true)
        {
            var p = new Part { Name = name, Shape = s, On = on, Casts = casts, X = x, Y = y, Z = z, Yaw = yaw, Tint = tint, SX = size, SY = size, SZ = size }; Parts.Add(p); return p;
        }
        /// <summary>A patch on the ground: its colour out to r, then over soft metres into the ground's own.</summary>
        /// <summary>How far the whirlpool drags: a soft edge on the ground, and marks that glide from it towards the water, as the current turns.</summary>
        void Draught(int rgb)
        {
            if (Fx == null) return; Fx.Glow(0, 0, 11, .2, rgb, .45, 10, -.18 * now);
            for (int k = 0; k < 20; k++)
            {
                double q = Frac(now * .2 + (k % 2) * .5), a = k * Tau / 20 - .18 * now - .25 * q, r = 10.6 - 3.3 * q, s = .5 * (1 - .25 * q), ca = Math.Cos(a), sa = Math.Sin(a), show = .75 * Math.Sin(Math.PI * q);
                foreach (int e in new[] { -1, 1 }) Fx.Ray(ca * (r - s * .5), sa * (r - s * .5), ca * (r + s * .5) - sa * e * s, sa * (r + s * .5) + ca * e * s, .15, rgb, show);
            }
        }
        void Patch(double x, double z, double r, int rgb, double soft, double y = .02, double rough = .03, int inner = -1)
        {
            const int n = 40; int mid = Flat.Vertex(x, y, z, 0, 1, 0, inner >= 0 ? inner : rgb, 1, Shape.Turf), at = Flat.Count; double a0 = R(0, 6);
            for (int i = 0; i < n; i++)
            {
                double a = i * Tau / n, w = 1 + rough * (Math.Sin(a * 3 + a0) + .7 * Math.Sin(a * 5 + a0 * 2)), c = Math.Cos(a), s = Math.Sin(a), o = r * w + soft; Flat.Vertex(x + c * r * w, y, z + s * r * w, 0, 1, 0, rgb, 1, Shape.Turf);
                double ox = x + c * o, oz = z + s * o; Flat.Vertex(ox, soft > 0 ? .008 : y, oz, 0, 1, 0, soft > 0 ? ground(ox, oz) : rgb, 1, Shape.Turf);
            }
            for (int i = 0; i < n; i++) { int a = at + i * 2, b = at + (i + 1) % n * 2; Flat.Tri(mid, b, a); Flat.Tri(a, b, a + 1); Flat.Tri(b, b + 1, a + 1); }
        }
        /// <summary>A beach where an island meets the water of a ford: from the grass to wet sand under the water, narrowing to nothing at the brinks.</summary>
        void Beach(Circle c, Area a)
        {
            double to = c.Z > (a.Z0 + a.Z1) / 2 ? -1 : 1, half = (a.X1 - a.X0) / 2, mid = (a.X0 + a.X1) / 2, a0 = R(0, 6); const int n = 44; int at = Flat.Count, rows = 5; int dry = Sand(0xe6d3a0), wet = Look.Mix(Sand(0xc2a878), Stream, .3);
            for (int i = 0; i <= n; i++)
            {
                double x = a.X0 + (a.X1 - a.X0) * i / n, dx = Math.Max(-1, Math.Min(1, (x - c.X) / c.R)), dz = to * Math.Sqrt(1 - dx * dx), e = Clamp((half - Math.Abs(x - mid)) / 2.2); e = e * e * (3 - 2 * e);
                double w = e * (1 + .35 * Math.Sin(x * .9 + a0) + .2 * Math.Sin(x * 2.3 + a0 * 2));
                void At(double q, double y, int rgb) { double r = c.R + q, px = c.X + dx * r, pz = c.Z + dz * r; Flat.Vertex(px, y, pz, 0, 1, 0, rgb < 0 ? ground(px, pz) : rgb); }
                At(-.15 - 1.5 * w, .008, -1); At(-.1 - .75 * w, .02, dry); At(.4, .018, Look.Mix(dry, wet, .25)); At(.42 + .5 * e, -.08, Look.Mix(dry, wet, .7)); At(.45 + 1.1 * e, -.2, wet);
            }
            for (int i = 0; i < n; i++) for (int k = 0; k + 1 < rows; k++) { int p = at + i * rows + k, q = p + rows; if (to > 0) { Flat.Tri(p, p + 1, q); Flat.Tri(q, p + 1, q + 1); } else { Flat.Tri(p, q, p + 1); Flat.Tri(q, q + 1, p + 1); } }
            for (int k = 0; k < 9; k++) { double x = mid + R(-.8, .8) * half, dx = (x - c.X) / c.R, dz = to * Math.Sqrt(1 - dx * dx), r = c.R + R(-.2, .7); Set("reeds" + k % 3, c.X + dx * r, c.Z + dz * r, R(0, 6), R(.55, .95), 1, 1, r > c.R + .3 ? -.12 : 0); }
        }
        /// <summary>A strip along x, wide in its own colour, then fading into the ground on both sides.</summary>
        void Strip(double x0, double x1, double z, double half, int rgb, double soft, double y = .02, bool round = false)
        {
            int n = Math.Max(2, (int)((x1 - x0) / .7)), at = Flat.Count; double a0 = R(0, 6), a1 = R(0, 6), way = Math.Min(.3, half * .16); const int m = 7;
            for (int i = 0; i <= n; i++)
            {
                double x = x0 + (x1 - x0) * i / n; if (round) { double lim = Math.Sqrt(Math.Max(0, 25.2 * 25.2 - (half + soft) * (half + soft))); x = Math.Max(-lim, Math.Min(lim, x)); }
                double Bank(double a) => way * (Math.Sin(x * .8 + a) + .6 * Math.Sin(x * 1.9 + a * 2) + .4 * Math.Sin(x * 4.3 + a * 3)); double u = half + Bank(a0), d = half + Bank(a1);
                foreach (var (o, k) in new[] { (-u - soft, 0), (-u, 1), (-u * .55, 2), (0.0, 3), (d * .55, 2), (d, 1), (d + soft, 0) }) Flat.Vertex(x, k == 0 ? .008 : y, z + o, 0, 1, 0, k == 0 ? ground(x, z + o) : Look.Times(rgb, (k == 1 ? 1 : k == 2 ? .93 : .97) * (.97 + .06 * H(i, k))), 1, Shape.Turf);
            }
            for (int i = 0; i < n; i++) for (int k = 0; k + 1 < m; k++) { int a = at + i * m + k, b = a + m; Flat.Tri(a, a + 1, b); Flat.Tri(b, a + 1, b + 1); }
        }
        /// <summary>The broken edge of the sea ice: columns of ice, deeper blue the further down, a bank of blown snow that hangs over the edge, icicles under it.</summary>
        void Brink(double x, double z, double half, int s)
        {
            double[] P(double o, double y, double t) => new[] { x + s * o, y, t };
            void Side(double[] a, double[] b, double[] c, int rgb, double sa, double sb, double sc, double dx, double dy, double dz) => Stand.Facet(a, b, c, rgb, sa, sb, sc, a[0] - dx * 99, a[1] - dy * 99, a[2] - dz * 99);
            void Plate(double[] a, double[] b, double[] c, double[] d, int rgb, double top, double low, double ox, double oy, double oz) { Side(a, b, c, rgb, top, top, low, ox, oy, oz); Side(a, c, d, rgb, top, low, low, ox, oy, oz); }
            for (double t = z - half; t < z + half;)
            {
                double w = R(.7, 1.6), o = R(.1, .55), y = R(-.5, -.2), cut = R(.2, .4), foot = o + R(.05, .4), low = R(-5.2, -2.6), t1 = t + w, mid = t + w * R(.3, .7); int[] blue = { 0xcdeaf8, 0x9fd0ec, 0x78b4dc }; int hue = Look.Mix(blue[(int)R(0, 2.99)], 0xa9d8f0, .45), deep = Look.Mix(hue, 0x4a86b8, .55);
                foreach (var (ya, yb, oa, ob, rgb) in new[] { (y, low, o, foot, hue), (low, -14.0, foot + .25, foot + .5, deep) })
                {
                    Plate(P(oa - cut, ya, t), P(oa, ya, mid), P(ob, yb, mid), P(ob - cut, yb, t), rgb, 1, .72, s, 0, -.4); Plate(P(oa, ya, mid), P(oa - cut, ya, t1), P(ob - cut, yb, t1), P(ob, yb, mid), Look.Times(rgb, .92), 1, .72, s, 0, .4);
                    Side(P(oa - cut, ya, t), P(oa, ya, mid), P(oa - cut, ya, t1), Look.Mix(rgb, 0xffffff, .5), 1, 1, 1, 0, 1, 0); foreach (var (e, side) in new[] { (t, -1), (t1, 1) }) Plate(P(-.2, ya, e), P(oa - cut, ya, e), P(ob - cut, yb, e), P(-.2, yb, e), Look.Times(rgb, .85), 1, .72, 0, 0, side);
                }
                t = t1;
            }
            int n = (int)(half * 2 / .3), at = Stand.Count, white = Look.Mix(ground(x, z - half), 0xffffff, .3), blueish = 0x9dbbe0; double p = R(0, 6), q = R(0, 6); var lip = new double[n + 1]; const int m = 9; // the fourth row lies twice: turf above, ice below
            for (int i = 0; i <= n; i++)
            {
                double t = z - half + half * 2 * i / n, end = Math.Min(1, Math.Min(i, n - i) / 4.0), h = (.17 + .07 * Math.Sin(t * 1.3 + p) + .04 * Math.Sin(t * 3.1 + q)) * end, o = lip[i] = .42 + .16 * Math.Sin(t * 1.7 + q) + .08 * Math.Sin(t * 4.3 + p), w = (1.1 + .4 * Math.Sin(t * .9 + p) + .15 * Math.Sin(t * 2.9)) * end + .2;
                foreach (var (oo, y, nx, ny, rgb) in new[] { (-w, -.092, -.1, 1.0, 0xd4e9f4), (-w * .55, h * .35 - .06, -.3, 1, Look.Mix(white, 0xb9d3ea, .35)), (-.1, h, -.12, 1, white), (o * .6, h * .92, .25, 1, white), (o, h * .5 - .03, 1, .35, 0xe2edf8), (o, h * .5 - .03, 1, .3, 0xe2edf8), (o * .97, h * .5 - .2, 1, -.4, blueish), (o * .7, h * .4 - .3, .3, -1, 0x7fa4d0), (-.1, -.3, 0, -1.0, 0x7fa4d0) }) { double l = Math.Sqrt(nx * nx + ny * ny); Stand.Vertex(x + s * oo, y, t, s * nx / l, ny / l, 0, ny > .3 ? Look.Mix(rgb, ground(x + s * oo, t), 1 - end * .8) : rgb, 1, ny > .3 ? Shape.Turf : 0); }
            }
            for (int i = 0; i < n; i++) for (int k = 0; k + 1 < m; k++) { if (k == 4) continue; int a = at + i * m + k, b = a + m; if (s > 0) { Stand.Tri(a, b, a + 1); Stand.Tri(b, b + 1, a + 1); } else { Stand.Tri(a, a + 1, b); Stand.Tri(b, a + 1, b + 1); } }
            for (int k = 0; k < 26; k++) // icicles, in bunches
            {
                int i = Math.Max(1, Math.Min(n - 1, (int)(n * Frac(k / 26.0 + .03 * Math.Sin(k * 2.1))))); double t = z - half + half * 2 * i / n + R(-.1, .1), o = lip[i] * .86, l = (.3 + .75 * Math.Abs(Math.Sin(k * .7 + p))) * R(.7, 1.2), r = .05 + .045 * l, y = -.16; var tip = P(o, y - l, t); double[] C(int j) => P(o + r * Math.Cos(j * 1.571 + .4), y, t + r * Math.Sin(j * 1.571 + .4));
                for (int j = 0; j < 4; j++) Side(C(j), C(j + 1), tip, 0xc4e6f7, .95, .95, 1.1, s * Math.Cos((j + .5) * 1.571 + .4), 0, Math.Sin((j + .5) * 1.571 + .4));
            }
        }
        /// <summary>Stones of light in a ring, lit one after another as someone fills it (how: -1 to 1, the sign tells which way round); a flame runs ahead until it is full.</summary>
        void Lights(double x, double z, double r, double how, int rgb, int parts, double half, bool done)
        {
            int side = how > 0 ? 1 : -1; double full = Math.Min(1, Math.Abs(how)) * parts, at = -Math.PI / 2 + side * full * Tau / parts;
            if (Fx != null) { Fx.Band(x, z, r, half * .8, rgb, 1, -Math.PI / 2, side * full * Tau / parts, 6, now * .5 * side); Fx.Band(x, z, r, half * .3, Look.Mix(rgb, 0xffffff, .55), .9, -Math.PI / 2, side * full * Tau / parts); }
            else for (int k = 0; k < full; k++) { double q = Clamp(full - k), glow = .5 + .5 * Math.Sin(now * 3 - k * .5); Arc(Air, x, .06, z, r - half * q, r + half * q, -Math.PI / 2 + side * (k + .12) * Tau / parts, side * .76 * Tau / parts, 2, Look.Mix(rgb, 0xffffff, .12 + .3 * glow * glow), 2); }
            if (!done || full < parts - .5) Flame(x + Math.Cos(at) * r, .06, z + Math.Sin(at) * r, .3, rgb, Look.Mix(rgb, 0xffffff, .75));
        }
        static readonly double[][] ico = Scenery.Ico();
        /// <summary>A small rough stone half sunk in the ground.</summary>
        void Pebble(double x, double z, double r, double h, int rgb, int seed)
        {
            double[] P(int i) { var q = ico[i]; double k = .8 + .4 * H(i, seed), a = seed * 1.7, c = Math.Cos(a), e = Math.Sin(a), u = q[0] * k * r * 1.2, v = q[2] * k * r * .9; return new[] { x + u * c + v * e, Math.Max(-.03, h * .3 + q[1] * k * h), z - u * e + v * c }; }
            var F = Scenery.IcoFaces; for (int i = 0; i < F.Length; i += 3) { var a = P(F[i]); var b = P(F[i + 1]); var c = P(F[i + 2]); if (a[1] + b[1] + c[1] < 0) continue; int col = Look.Times(rgb, .92 + .16 * H(i, seed + 5)); Stand.Facet(a, b, c, col, .7 + .3 * Clamp(a[1] / h), .7 + .3 * Clamp(b[1] / h), .7 + .3 * Clamp(c[1] / h), x, 0, z); }
        }
        /// <summary>A round floor of old flagstones: each a little askew and of its own tone, worn at the edges, some sunk under the sand.</summary>
        void Paving(double r0, double r1, int rings, int rgb)
        {
            for (int k = 0; k < rings; k++)
            {
                double a0 = k * .37, wide = (r1 - r0) / rings, q0 = r0 + k * wide, q1 = q0 + wide; int n = (int)Math.Round((q0 + q1) / 2 * Tau / (wide * 1.55));
                for (int i = 0; i < n; i++)
                {
                    double lost = H(i, k + 140); if (lost > .93 && k > 0) continue; double u0 = a0 + (i + .16 * (H(i, k + 141) - .5)) * Tau / n, u1 = a0 + (i + 1 + .16 * (H((i + 1) % n, k + 141) - .5)) * Tau / n, y = .017 + .003 * H(i, k + 142); int col = Look.Times(rgb, .86 + .2 * H(i, k + 143)), at = Flat.Count; const int m = 4;
                    for (int ring = 0; ring < 2; ring++) // its worn brim, then its face
                    {
                        double gap = ring == 0 ? .035 : .11; int c = ring == 0 ? Look.Times(col, .8) : col;
                        for (int j = 0; j <= m; j++) foreach (bool outer in new[] { false, true }) { double r = outer ? q1 - gap : q0 + gap, a = u0 + gap / r + (u1 - u0 - 2 * gap / r) * j / m; if ((j == 0 || j == m) && ring == 0) r += outer ? -.05 : .05; Flat.Vertex(Math.Cos(a) * r, y + ring * .002, Math.Sin(a) * r, 0, 1, 0, c, 1, Shape.Turf); }
                    }
                    for (int ring = 0; ring < 2; ring++) for (int j = 0; j < m; j++) { int p = at + ring * (m + 1) * 2 + j * 2; Flat.Tri(p, p + 2, p + 1); Flat.Tri(p + 1, p + 2, p + 3); }
                }
            }
        }
        static readonly (double x, double z, double way, int steps)[] Cracks = { (-21.0, -1.0, .1, 27), (-6.0, -16.0, 1.2, 8), (8.0, 15.0, -1.9, 7), (14.0, -12.0, 2.4, 6), (-15.0, 12.0, -.6, 6), (17.0, 5.0, 3.3, 5) };
        /// <summary>The way a fissure takes over the ground, step by step.</summary>
        static IEnumerable<(double x, double z)> Split(double x, double z, double way, int steps)
        {
            int seed = (int)(x * 31 + z * 7); for (int k = 0; k <= steps * 2; k++) { if (x * x + z * z > 24.6 * 24.6) yield break; yield return (x, z); double turn = way + (H(k, seed) - .5) * 1.5, step = .55 + .4 * H(k, seed + 5); x += Math.Cos(turn) * step; z += Math.Sin(turn) * step; }
        }
        /// <summary>A fissure torn open in the ground: a dark deep with ragged brims, earth thrown up at both sides, narrowing to a point at each end.</summary>
        void Fissure(double x, double z, double way, int steps, double wide)
        {
            int at = Flat.Count, rows = 0, seed = (int)(x * 31 + z * 7), deep = 0x1e1714, earth = Look.Times(Look.Mix(Look.Mix(look.Cliff, 0x6b5238, .6), ground(x, z), .3), .92); const int m = 11;
            double nx = -Math.Sin(way), nz = Math.Cos(way); bool first = -nz * -1 - .5 * nx > 0; // the wall that faces the eye and the sun is seen, the other one is hidden under its own brim
            foreach (var (px0, pz0) in Split(x, z, way, steps))
            {
                int k = rows; x = px0; z = pz0; double t = k / (steps * 2.0), w = 1.15 * wide * Math.Pow(Math.Sin(Math.PI * Math.Min(1, .04 + t * .96)), .6) * (.65 + .7 * H(k, seed + 1)); if (t >= 1) w = .01;
                double l = w * (.5 + .2 * H(k, seed + 2)), r = w * (.5 + .2 * H(k, seed + 3)), rim = .1 + w * .55, tone = .85 + .3 * H(k, seed + 4), up = w > .05 ? .05 : 0;
                void At(double o, double y, int c, int kind) { double px = x + nx * o, pz = z + nz * o; Flat.Vertex(px, y, pz, 0, 1, 0, c < 0 ? ground(px, pz) : c, 1, kind); }
                At(-l - rim - .35, .008, -1, Shape.Turf); At(-l - rim * .5, up + .012, Look.Times(earth, tone), Shape.Turf); At(-l, .024, Look.Times(earth, tone * .82), Shape.Turf);
                double[] down = { 0, .26, .5, .66, 1 }; int[] rock = { Look.Times(earth, .92 * tone), Look.Times(earth, .68 * tone), Look.Times(earth, .4), deep, deep }; // the turf and the rock have borders of their own: the kind may not change within a face
                for (int i = 0; i < 5; i++) At(first ? -l + (l + r) * down[i] : r - (l + r) * down[4 - i], .024, rock[first ? i : 4 - i], 0);
                At(r, .024, Look.Times(earth, tone * .82), Shape.Turf); At(r + rim * .5, up + .012, Look.Times(earth, tone), Shape.Turf); At(r + rim + .35, .008, -1, Shape.Turf);
                rows++; if (k % 3 == 1 && w > .12) for (int j = 0; j < 2; j++) { double o = (j == 0 ? -1 : 1) * (w + .15 + .35 * H(k, seed + 6 + j)); Pebble(x + nx * o, z + nz * o, .1 + .16 * H(k, seed + 8 + j), .09 + .1 * H(k, seed + 9), Look.Mix(look.Rock, earth, .35 * j), seed + k * 3 + j); }
            }
            for (int i = 0; i + 1 < rows; i++) for (int k = 0; k + 1 < m; k++) { if (k == 2 || k == 7) continue; int a = at + i * m + k, b = a + m; Flat.Tri(a, a + 1, b); Flat.Tri(b, a + 1, b + 1); }
        }
        /* a pond's ice, broken into floes that fit each other: the corners of the game's square tiles are moved a little, and their sides are crooked */
        static (double x, double z) Corner(int ix, int iz) => (Field.ThX0 + ix * Field.ThS + .86 * (H(ix * 31 + iz, 71) - .5), Field.ThZ0 + iz * Field.ThS + .86 * (H(ix * 31 + iz, 72) - .5));
        static List<(double x, double z)> Floe(int i, double grow)
        {
            int ix = i % Field.ThNX, iz = i / Field.ThNX; var at = new[] { (ix, iz), (ix + 1, iz), (ix + 1, iz + 1), (ix, iz + 1) }; var l = new List<(double x, double z)>();
            for (int k = 0; k < 4; k++)
            {
                var a = at[k]; var b = at[(k + 1) % 4]; bool turned = a.Item1 > b.Item1 || a.Item2 > b.Item2; var p = turned ? b : a; var q = turned ? a : b; var (x0, z0) = Corner(p.Item1, p.Item2); var (x1, z1) = Corner(q.Item1, q.Item2); int id = p.Item1 * 40 + p.Item2 * 2 + (p.Item1 == q.Item1 ? 1 : 0); var side = new List<(double x, double z)>();
                for (int j = 0; j < 3; j++) { double t = j / 3.0 + (turned ? 1 / 3.0 : 0), o = t < .1 || t > .9 ? 0 : .3 * (H(id, (int)Math.Round(t * 3) + 80) - .5); side.Add((x0 + (x1 - x0) * t - (z1 - z0) * o * .5, z0 + (z1 - z0) * t + (x1 - x0) * o * .5)); }
                if (turned) side.Reverse(); l.AddRange(side);
            }
            double cx = l.Average(v => v.x), cz = l.Average(v => v.z); return l.Select(v => { double dx = v.x - cx, dz = v.z - cz, d = Math.Sqrt(dx * dx + dz * dz); return (v.x + dx / d * grow, v.z + dz / d * grow); }).ToList();
        }
        static void Slab(Shape s, List<(double x, double z)> p, double x, double y, double z, int rgb, int kind = 0)
        {
            int at = s.Vertex(p.Average(v => v.x) - x, y, p.Average(v => v.z) - z, 0, 1, 0, rgb, 1, kind); foreach (var v in p) s.Vertex(v.x - x, y, v.z - z, 0, 1, 0, rgb, 1, kind); int n = p.Count; for (int i = 0; i < n; i++) s.Tri(at, at + 1 + (i + 1) % n, at + 1 + i);
        }
        /// <summary>One floe about its tile's middle: a white brim, clear blue ice within, scratches of skates and bubbles caught in it.</summary>
        static Shape Ice(int i, double x, double z)
        {
            var s = new Shape(); var p = Floe(i, -.022); int n = p.Count; double cx = p.Average(v => v.x) - x, cz = p.Average(v => v.z) - z; var rows = new (double k, double y, double up, int rgb)[] { (1, -.03, .1, 0x7fb4d0), (1, .045, .5, 0xe4f4fb), (.965, .075, 1, 0xeef8fc), (.9, .075, 1, 0xcfe6f0), (.5, .075, 1, 0xb2d8e8) };
            foreach (var q in rows) for (int k = 0; k < n; k++) { double dx = p[k].x - x - cx, dz = p[k].z - z - cz, d = Math.Sqrt(dx * dx + dz * dz), w = Math.Sqrt(1 - q.up * q.up), f = q.k > .9 || q.k < .6 ? q.k : q.k - .16 * H(i * 13 + k, 90); s.Vertex(cx + dx * f, q.y, cz + dz * f, dx / d * w, q.up, dz / d * w, q.rgb); }
            int mid = s.Vertex(cx, .075, cz, 0, 1, 0, 0xa4d0e4); for (int r = 0; r + 1 < rows.Length; r++) for (int k = 0; k < n; k++) { int a = r * n + k, b = r * n + (k + 1) % n; s.Tri(a, a + n, b); s.Tri(b, a + n, b + n); }
            for (int k = 0; k < n; k++) s.Tri(mid, (rows.Length - 1) * n + (k + 1) % n, (rows.Length - 1) * n + k);
            for (int k = 0; k < 3; k++) { double a = H(i, k + 91) * 6, l = .2 + .4 * H(i, k + 94), ox = cx + (H(i, k + 97) - .5) * .9, oz = cz + (H(i, k + 100) - .5) * .9, c = Math.Cos(a), e = Math.Sin(a), w = .014 + .012 * H(i, k + 103); int v = s.Vertex(ox - c * l, .08, oz - e * l, 0, 1, 0, 0xf4fbff); s.Vertex(ox - e * w, .08, oz + c * w, 0, 1, 0, 0xffffff); s.Vertex(ox + e * w, .08, oz - c * w, 0, 1, 0, 0xffffff); s.Vertex(ox + c * l, .08, oz + e * l, 0, 1, 0, 0xf4fbff); s.Tri(v, v + 1, v + 2); s.Tri(v + 1, v + 3, v + 2); }
            for (int k = 0; k < 4; k++) if (H(i, k + 110) > .4) { double r = .03 + .05 * H(i, k + 114), ox = cx + (H(i, 118) - .5) * .8 + (H(i, k + 119) - .5) * .4, oz = cz + (H(i, 123) - .5) * .8 + (H(i, k + 124) - .5) * .4; Arc(s, ox, .079, oz, r * .55, r, 0, Tau, 8, 0xe2f4fc); }
            return s;
        }
        static Shape Round(double r, double x = 0, double z = 0, double y = 0, double tall = 1, int n = 44)
        {
            var s = new Shape(); int mid = s.Vertex(x, y, z, 0, 1, 0, 0xffffff); for (int i = 0; i < n; i++) { double a = i * Tau / n; s.Vertex(x + Math.Cos(a) * r, y, z + Math.Sin(a) * r * tall, 0, 1, 0, 0xffffff); }
            for (int i = 0; i < n; i++) s.Tri(mid, mid + 1 + (i + 1) % n, mid + 1 + i); return s;
        }
        static Shape Slab(double x0, double x1, double z0, double z1, double y)
        {
            var s = new Shape(); int n = Math.Max(1, (int)((x1 - x0) / 2)); for (int i = 0; i <= n; i++) { double x = x0 + (x1 - x0) * i / n; s.Vertex(x, y, z0, 0, 1, 0, 0xffffff); s.Vertex(x, y, z1, 0, 1, 0, 0xffffff); }
            for (int i = 0; i < n; i++) { int a = i * 2; s.Tri(a, a + 1, a + 2); s.Tri(a + 2, a + 1, a + 3); } return s;
        }
        /// <summary>
        /// A pool of its own uneven outline: pale over the shallows, dark from r1 on in, its colours run into each other. The shade of a vertex
        /// tells the shader how far the shore is (0 at the brim, 1 from Brim metres on), so that the waves lap at it.
        /// </summary>
        void Water(double x, double z, double r, int rgb, double y, double r1 = 0, int deep = 0)
        {
            var s = new Shape(); const int n = 56; double a0 = R(0, 6); int pale = Look.Mix(rgb, 0xbfeee2, .3); if (r1 <= 0) { r1 = r * .45; deep = Look.Times(rgb, .86); }
            var rings = new List<(double r, int c)> { (r, pale), (r - Math.Min(.4, r * .15), Look.Mix(pale, rgb, .5)), ((r + r1) / 2 + .1, rgb), (r1 + .1, Look.Mix(rgb, deep, .35)), (r1 - Math.Min(.7, r1 * .3), deep) };
            int mid = s.Vertex(x, y, z, 0, 1, 0, deep, Math.Min(1, r / Brim));
            foreach (var (q, c) in rings) for (int i = 0; i < n; i++) { double a = i * Tau / n, w = q * (1 + .022 * (q / r) * (Math.Sin(a * 3 + a0) + .6 * Math.Sin(a * 7 + a0 * 2))); s.Vertex(x + Math.Cos(a) * w, y, z + Math.Sin(a) * w, 0, 1, 0, c, Math.Min(1, (r - q) / Brim)); }
            for (int k = 0; k + 1 < rings.Count; k++) for (int i = 0; i < n; i++) { int a = mid + 1 + k * n + i, b = mid + 1 + k * n + (i + 1) % n; s.Tri(a, a + n, b); s.Tri(b, a + n, b + n); }
            for (int i = 0; i < n; i++) { int a = mid + 1 + (rings.Count - 1) * n; s.Tri(mid, a + (i + 1) % n, a + i); }
            Pools.Add((s, 0xffffff, false));
        }
        /// <summary>The water over a ford, telling how far the islands are, as Water does.</summary>
        Shape Saddle(double x0, double x1, double z0, double z1, double y, int rgb)
        {
            var s = new Shape(); int n = (int)Math.Ceiling((x1 - x0) / .6), m = (int)Math.Ceiling((z1 - z0) / .6); int pale = Look.Mix(rgb, 0xbfeee2, .32), deep = Look.Times(rgb, .86);
            for (int i = 0; i <= n; i++) for (int k = 0; k <= m; k++)
            {
                double x = x0 + (x1 - x0) * i / n, z = z0 + (z1 - z0) * k / m, off = 9; foreach (var c in f.Circles) off = Math.Min(off, Math.Sqrt((x - c.X) * (x - c.X) + (z - c.Z) * (z - c.Z)) - c.R);
                double q = Clamp((off + .15) / Brim); s.Vertex(x, y, z, 0, 1, 0, q < .4 ? Look.Mix(pale, rgb, q / .4) : Look.Mix(rgb, deep, (q - .4) / .6), q);
            }
            for (int i = 0; i < n; i++) for (int k = 0; k < m; k++) { int a = i * (m + 1) + k, b = a + m + 1; s.Tri(a, a + 1, b); s.Tri(b, a + 1, b + 1); }
            return s;
        }
        /// <summary>From here on to the open side of a ford the water bends over its lip, metres.</summary>
        const double Lip = 1.9;
        /// <summary>The way of the water over the lip: how far out of the lip it is, and how deep.</summary>
        static readonly double[,] Over = { { -Lip, -.12 }, { -1, -.125 }, { -.5, -.15 }, { -.18, -.22 }, { .05, -.38 }, { .24, -.75 }, { .42, -1.6 }, { .58, -3.2 }, { .74, -6 }, { .88, -9.6 }, { 1, -13.8 } };
        /// <summary>A point on that way, d metres along it from where the water begins to bend.</summary>
        static void Along(double d, out double o, out double y)
        {
            int n = Over.GetLength(0); o = Over[n - 1, 0]; y = Over[n - 1, 1]; if (d < 0) { o = -Lip + d; y = -.12; return; }
            for (int i = 0; i + 1 < n; i++) { double a = Over[i + 1, 0] - Over[i, 0], b = Over[i + 1, 1] - Over[i, 1], l = Math.Sqrt(a * a + b * b); if (d <= l) { o = Over[i, 0] + a * d / l; y = Over[i, 1] + b * d / l; return; } d -= l; }
        }
        /// <summary>The way of what pours over the rim of an island of 25.5 m: how far from its middle, how high. Clear of the turf and of the rock.</summary>
        static readonly double[,] Brow = { { 25.3, 0 }, { 25.92, -.01 }, { 26.14, -.14 }, { 26.3, -.45 }, { 26.44, -1.2 }, { 26.64, -2.6 }, { 26.86, -5 }, { 27.02, -9 }, { 27.12, -14 } };
        /// <summary>A sheet that pours over the rim at the end of the x axis (s: -1 or 1), half wide, lift above the ground at the top; it narrows and swells on its way. paint: a colour for every point, row by row; none is white.</summary>
        static void Pour(Shape to, int s, double half, double lift, double narrow, int cols, int[] paint, int kind = 0)
        {
            int at = to.Count, m = Brow.GetLength(0);
            for (int k = 0; k < m; k++) for (int i = 0; i <= cols; i++)
            {
                double v = i * 2.0 / cols - 1, down = k / (m - 1.0), a = half * (1 - narrow * down) * (v + .05 * Math.Sin(k * 1.7 + i * 2.1) * (1 - Math.Abs(v)) + (k > 1 ? .03 * Math.Sin(k * 2.3 + s) : 0)) / 25.5, d = Brow[k, 0] + (k > 1 ? .2 * (1 - v * v) + .07 * Math.Sin(i * 2.4 + s) : 0), nx = k < 2 ? .05 : k == 2 ? .5 : .95, side = k < 2 ? 0 : .45 * v, l = Math.Sqrt(1 + side * side);
                to.Vertex(s * d * Math.Cos(a), Brow[k, 1] + lift * Math.Max(0, 1 - k * .3), d * Math.Sin(a), s * nx / l, Math.Sqrt(1 - nx * nx) / l, side / l, paint == null ? 0xffffff : paint[k * (cols + 1) + i], 1, kind);
            }
            for (int k = 0; k + 1 < m; k++) for (int i = 0; i < cols; i++) { int p = at + k * (cols + 1) + i, q = p + cols + 1; if (s > 0) { to.Tri(p, p + 1, q); to.Tri(q, p + 1, q + 1); } else { to.Tri(p, q, p + 1); to.Tri(q, q + 1, p + 1); } }
        }
        /// <summary>A point on that way, t from the top (0) to the sea (1).</summary>
        static void Down(double t, out double d, out double y)
        {
            double k = Clamp(t) * (Brow.GetLength(0) - 1.001); int i = (int)k; k -= i; d = Brow[i, 0] + (Brow[i + 1, 0] - Brow[i, 0]) * k; y = Brow[i, 1] + (Brow[i + 1, 1] - Brow[i, 1]) * k;
        }
        /// <summary>
        /// The open side of a ford (s: -1 or 1): the water quickens, bends over an uneven lip between boulders and falls into the sea in pale and white
        /// threads. Streaks of foam run with it, spray hangs over the brink.
        /// </summary>
        void Falls(Area a, int s, int rgb)
        {
            double x0 = s > 0 ? a.X1 : a.X0, l = a.Z1 - a.Z0, h = s > 0 ? 3 : 7; int n = (int)Math.Ceiling(l / .3), m = Over.GetLength(0); var sheet = new Shape(); int deep = Look.Times(rgb, .86), pale = Look.Mix(rgb, 0xdff6f8, .62);
            double Lips(double z) => .3 + .22 * Math.Sin(z * .9 + h) + .13 * Math.Sin(z * 2.3 + h * 2); // how far out the lip is there
            for (int i = 0; i <= n; i++)
            {
                double z = a.Z0 + l * i / n, e = Lips(z), thread = H(i, (int)h) * .55 + .45 * (.5 + .5 * Math.Sin(z * 3.1 + h)), off = 9; foreach (var c in f.Circles) off = Math.Min(off, Math.Sqrt((x0 - c.X) * (x0 - c.X) + (z - c.Z) * (z - c.Z)) - c.R); double q = Clamp((off + .15) / Brim);
                for (int k = 0; k < m; k++)
                {
                    double o = Over[k, 0], far = k == 0 ? 0 : k < 3 ? .5 : 1, t = Clamp((o + Lip) / (Lip + .2)), nx = k < 2 ? .05 : k < 4 ? .45 : .95;
                    int c = Look.Mix(Look.Mix(rgb, deep, q), pale, t * t * .9); if (k > 3) c = Look.Mix(pale, 0xffffff, thread * Math.Min(1, (k - 3) * .45)); if (k > m - 4) c = Look.Mix(c, 0xeafafc, .5);
                    sheet.Vertex(x0 + s * (o + e * far + (k > 4 ? .14 * thread : 0)), Over[k, 1], z, s * nx, Math.Sqrt(1 - nx * nx), 0, c, 1);
                }
            }
            for (int i = 0; i < n; i++) for (int k = 0; k + 1 < m; k++) { int p = i * m + k, q = p + m; if (s > 0) { sheet.Tri(p, q, p + 1); sheet.Tri(q, q + 1, p + 1); } else { sheet.Tri(p, p + 1, q); sheet.Tri(q, p + 1, q + 1); } }
            Pools.Add((sheet, 0xffffff, false));
            var rocks = new List<(double z, double r)>(); for (int k = 0; k < 6; k++) { double z = a.Z0 + l * (k + .5 + R(-.3, .3)) / 6, r = R(.34, .62); rocks.Add((z, r)); int stone = Look.Mix(0xa39d92, look.Rock, .5); Effects.Ball(Stand, x0 + s * (Lips(z) - .25), -.3, z, r, stone, 0); Effects.Ball(Stand, x0 + s * (Lips(z) - .5), -.34, z + R(-.2, .2) + r * .9, r * .62, Look.Times(stone, .9), 0); }
            int id = (int)h * 50;
            moves.Add((b, t) =>
            {
                for (int k = 0; k < 40; k++) // streaks of foam that run to the brink and over it
                {
                    double u = Frac(now * (.3 + .1 * H(k, id)) + H(k, id + 1)), d = -2.6 + 3.4 * u + 5 * u * u * u, z = a.Z0 + .5 + (l - 1) * Frac((k + H(k, id + 2)) / 40), len = (.55 + .5 * H(k, id + 4)) * (1 + 2.6 * u * u), wide = (.03 + .035 * H(k, id + 3) + .07 * u * u) * Math.Min(1, u * 5), calm = 1 - .75 * u; int at = Air.Count; const int parts = 8; double e = Lips(z);
                    for (int i = 0; i <= parts; i++)
                    {
                        double v = i / (double)parts; Along(d - len * (1 - v), out double o, out double y); double half = wide * Math.Sin(Math.PI * (.08 + .84 * v)), x = x0 + s * (o + e * Clamp((o + Lip) / 1.5) + (y < -.3 ? .19 : .02)), way = d - len * (1 - v), sway = (.13 * Math.Sin(way * 2.1 + k * 1.7) + .06 * Math.Sin(way * 4.7 + k)) * calm; half *= 1 - .45 * calm * (.5 + .5 * Math.Sin(v * 11 + k)); int c = Look.Mix(rgb, 0xffffff, Math.Min(.92, .22 + .75 * u) * (.25 + .75 * Math.Sin(Math.PI * v))); // crooked where the water is slow, drawn straight by the brink; its ends melt into the water
                        Air.Vertex(x, y + .025, z + sway - half, s * .4, .9, 0, c, 1, 2); Air.Vertex(x, y + .025, z + sway + half, s * .4, .9, 0, c, 1, 2);
                    }
                    for (int i = 0; i < parts; i++) { int p = at + i * 2; if (s > 0) { Air.Tri(p, p + 1, p + 2); Air.Tri(p + 2, p + 1, p + 3); } else { Air.Tri(p, p + 2, p + 1); Air.Tri(p + 2, p + 3, p + 1); } }
                }
                foreach (var (z, r) in rocks) { double beat = .5 + .5 * Math.Sin(now * 2.1 + z * 3), q = r * .95 + .1 * beat, face = s > 0 ? Math.PI : 0; Arc(Air, x0 + s * (Lips(z) - .25), -.09, z, q, q + .05 + .05 * beat, face - 1.25, 2.5, 10, 0xeafbfd); } // it breaks at the boulders
                for (int k = 0; k < 34; k++) { double v = .55 + .25 * H(k, id + 13), q = Frac(now * v + H(k, id + 14)), z = a.Z0 + .3 + (l - .6) * Frac((k + H(k, id + 15)) / 34), d = 3 + 12 * q * (.4 + .6 * q), len = 1 + 1.8 * q; Along(d, out double o, out double y); Streak(x0 + s * (o + Lips(z) + .2), y - len / 2, z, -s * .03, 1, 0, len, .022 + .02 * H(k, id + 16), 0xffffff, 2); }
                for (int k = 0; k < 24; k++) { double q = Frac(now * (.22 + .08 * H(k, id + 9)) + H(k, id + 10)), z = a.Z0 + l * H(k, id + 11); Fx?.Wisp(x0 + s * (.7 + .5 * q), -1.1 + 1.7 * q, z + .3 * Math.Sin(now * .5 + k), .3 + .5 * q, 0xf2fbff, .2 * Math.Sin(Math.PI * q)); } // spray over the brink
                for (int k = 0; k < 9; k++) { double q = Frac(now * .5 + H(k, id + 7)); Blob(x0 + s * (1 + q * 1.3), Battle.WaterY + .2 + q * 1.4, a.Z0 + 1 + (l - 2) * H(k, id + 8), .75 * Math.Sin(q * Math.PI), 0xf2fcff); }
            });
        }
        /// <summary>How far from the shore the waves still lap, metres.</summary>
        const double Brim = 2.5;
        /// <summary>Where the bottom of a lake drops away the water ruffles: short crooked ripples, thin at their ends, no two alike.</summary>
        static Shape Riffle(double r)
        {
            const int arcs = 26, n = 7; var s = new Shape();
            for (int i = 0; i < arcs; i++)
            {
                double a = (i + .8 * H(i, 3)) * 2 * Math.PI / arcs, wide = .09 + .2 * H(i, 5), at = r + .42 * (H(i, 7) - .5), w = .018 + .034 * H(i, 9), bow = .1 * (H(i, 11) - .3); int v = s.Count;
                for (int j = 0; j <= n; j++) { double u = j / (double)n * 2 - 1, q = at + bow * (1 - u * u), t = w * (1 - u * u), g = a + u * wide; s.Vertex(Math.Cos(g) * (q - t), 0, Math.Sin(g) * (q - t), 0, 1, 0, 0xffffff); s.Vertex(Math.Cos(g) * (q + t), 0, Math.Sin(g) * (q + t), 0, 1, 0, 0xffffff); if (j > 0) { int k = v + j * 2; s.Tri(k - 2, k, k - 1); s.Tri(k - 1, k, k + 1); } }
            }
            return s;
        }
        /// <summary>A ring on the ground, whole or in dashes, white until it is tinted.</summary>
        static Shape Hoop(double r, double w, int dashes = 0, double part = .6, int kind = 0)
        {
            var s = new Shape(); int n = dashes > 0 ? dashes : 1, m = dashes > 0 ? 3 : 64; for (int d = 0; d < n; d++) Arc(s, 0, 0, 0, r - w / 2, r + w / 2, d * Tau / n, (dashes > 0 ? part : 1) * Tau / n, m, 0xffffff, kind);
            if (dashes > 0) return s; // a whole ring is a drawn circle: a bold line, a thin one inside it and beads between them
            Arc(s, 0, 0, 0, r - .36, r - .31, 0, Tau, 64, 0xffffff, kind); int beads = 4 * (int)Math.Round(r * 1.5);
            for (int i = 0; i < beads; i++)
            {
                double a = i * Tau / beads, l = i % (beads / 4) == 0 ? .3 : i % 2 == 0 ? .1 : .05, c = Math.Cos(a), n1 = Math.Sin(a), q = r - .19, side = l * .6; int at = s.Count;
                foreach (var (u, v) in new[] { (l, 0.0), (0.0, side), (-l, 0.0), (0.0, -side) }) s.Vertex(c * (q + u) - n1 * v, .002, n1 * (q + u) + c * v, 0, 1, 0, 0xffffff, 1, kind);
                s.Tri(at, at + 2, at + 1); s.Tri(at, at + 3, at + 2);
            }
            return s;
        }
        /// <summary>Quicksand: soft arms of sand wind down into the dark middle; turning, they seem to run in.</summary>
        static Shape Swirl(double r)
        {
            const int n = 54, rows = 10; var s = new Shape(); double Wave(double q, double a) { double u = q / r, env = Clamp((1 - u) * 5) * Clamp(u * 3); double t = 3 * a - 8.5 * Math.Log(u + .2) + .4 * Math.Sin(2 * a + u * 5); return .06 * env * (Math.Sin(t) + .35 * Math.Sin(2 * t + .9)); }
            int mid = s.Vertex(0, .004, 0, 0, 1, 0, 0x7a5830, 1, Shape.Turf), at = s.Count;
            for (int k = 1; k <= rows; k++) for (int i = 0; i < n; i++)
                {
                    double u = Math.Pow(k / (double)rows, .85), q = u * r * .985, a = i * Tau / n, c = Math.Cos(a), e = Math.Sin(a), h = Wave(q, a), away = (Wave(q + .05, a) - Wave(q - .05, a)) / .1, along = (Wave(q, a + .02) - Wave(q, a - .02)) / (.04 * q); away += .16 * Clamp((1 - u) * 5); // the whole of it leans towards the middle
                    double nx = -(away * c - along * e) * .9, nz = -(away * e + along * c) * .9, l = Math.Sqrt(nx * nx + 1 + nz * nz); s.Vertex(c * q, Math.Max(.002, h + .03 * Clamp((1 - u) * 5)), e * q, nx / l, 1 / l, nz / l, Look.Mix(Look.Mix(0x8a6536, 0xdcba7a, Clamp(u * 1.25)), h < 0 ? 0x8f6230 : 0xfbeab8, Math.Min(.75, Math.Abs(h) * (h < 0 ? 11 : 7))), 1, Shape.Turf);
                }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; s.Tri(mid, at + j, at + i); for (int k = 0; k + 1 < rows; k++) { int a = at + k * n + i, b = at + k * n + j; s.Tri(a, b, a + n); s.Tri(a + n, b, b + n); } }
            return s;
        }
        /// <summary>The low bank of blown sand round a pit, higher here and lower there.</summary>
        void Bank(double x, double z, double r)
        {
            const int n = 60; int at = Flat.Count; double p = R(0, 6), g = R(0, 6);
            for (int i = 0; i < n; i++)
            {
                double a = i * Tau / n, c = Math.Cos(a), s = Math.Sin(a), big = 1 + .35 * Math.Sin(a * 3 + p) + .25 * Math.Sin(a * 7 + g), o = r + .12 * Math.Sin(a * 4 + g);
                void At(double q, double y, double lean, int col) { double l = Math.Sqrt(1 + lean * lean); Flat.Vertex(x + c * q, y, z + s * q, c * lean / l, 1 / l, s * lean / l, col < 0 ? ground(x + c * q, z + s * q) : col, 1, Shape.Turf); }
                At(o - .3, .034, -.25, look.Mire(0xdcb877)); At(o - .06, .05 + .07 * big, -.8, look.Mire(0xd2ab68)); At(o + .12, .06 + .1 * big, 0, look.Mire(0xeed6a0)); At(o + .34, .045 + .06 * big, .35, look.Mire(0xdfc48c)); At(o + .55 + .25 * big, .008, .1, -1);
            }
            for (int i = 0; i < n; i++) for (int k = 0; k < 4; k++) { int a = at + i * 5 + k, b = at + (i + 1) % n * 5 + k; Flat.Tri(a, b, a + 1); Flat.Tri(a + 1, b, b + 1); }
        }
        /// <summary>A rut trodden into the ground in a ring: bare earth in the middle, grass again at both sides.</summary>
        void Rut(double r, double half, int rgb)
        {
            const int n = 96; int at = Flat.Count; double a0 = R(0, 6), a1 = R(0, 6);
            for (int i = 0; i < n; i++)
            {
                double a = i * Tau / n, c = Math.Cos(a), s = Math.Sin(a), w = half * (1 + .22 * Math.Sin(a * 9 + a0) + .16 * Math.Sin(a * 17 + a1)), e = half * (1 + .22 * Math.Sin(a * 11 + a1) + .16 * Math.Sin(a * 19 + a0));
                void At(double q, double y, int col) => Flat.Vertex(c * q, y, s * q, 0, 1, 0, col < 0 ? ground(c * q, s * q) : col);
                At(r - w - .55, .008, -1); At(r - w, .018, rgb); At(r, .02, Look.Times(rgb, .86)); At(r + e, .018, rgb); At(r + e + .55, .008, -1);
            }
            for (int i = 0; i < n; i++) for (int k = 0; k < 4; k++) { int a = at + i * 5 + k, b = at + (i + 1) % n * 5 + k; Flat.Tri(a, b, a + 1); Flat.Tri(a + 1, b, b + 1); }
        }
        static void Arc(Shape s, double x, double y, double z, double r0, double r1, double from, double span, int n, int rgb, int kind = 0) => Sketch.Arc(s, x, y, z, r0, r1, from, span, n, rgb, kind);
        Shape Named(string name, Func<Shape> make) { if (!shapes.TryGetValue(name, out var s)) shapes[name] = s = make(); return s; }
        Part Hoop(double x, double z, double r, double w, int dashes, int tint, double y = .045)
        {
            var p = Put("hoop", Named("hoop" + r + "/" + w + "/" + dashes, () => Hoop(r, w, dashes)), x, y, z, 0, 1, tint, null, false); if (dashes > 0) zones.Add((p, r)); return p;
        }
        int Dim(double k) => Look.Times(look.Grass, k * .84);
        void Blob(double x, double y, double z, double r, int rgb, int kind = 0) { if (kind == 2 && r < .13 && Fx != null) Fx.Ember(x, y, z, r * 1.7, rgb); else Effects.Ball(Air, x, y, z, r, rgb, kind); } // small lights are soft
        void Streak(double x, double y, double z, double dx, double dy, double dz, double len, double w, int rgb, int kind = 0) { double l = Math.Sqrt(dx * dx + dy * dy + dz * dz); Effects.Dart(Air, x, y, z, dx / l, dy / l, dz / l, len, w, rgb, kind); }
        /// <summary>Steam or smoke rising from a spot without end: n puffs, one after another.</summary>
        void Wisp(double x, double y, double z, int n, double high, double size, double secs, int c0, int c1, int id)
        {
            for (int i = 0; i < n; i++) { double k = Frac(now / secs + (double)i / n + H(id)), a = H(id, i) * 6; Fx?.Wisp(x + Math.Sin(now * .8 + a) * .25 * k + (H(id, i + 9) - .5) * .5, y + high * k, z + Math.Cos(now * .7 + a) * .2 * k, size * (.8 + 1.5 * k), Look.Mix(c0, c1, k), .75 * Math.Min(1, k * 6) * Math.Min(1, (1 - k) * 1.8)); }
        }
        /// <summary>Running water: clear and light, of the sea of this place.</summary>
        int Stream => look.Id == "meadow" ? 0x35b4cc : (look.Water >> 16 & 255) > (look.Water & 255) ? Look.Mix(look.Water, 0xffffff, .12) : Look.Mix(0x35b4cc, look.Water, .62);
        /// <summary>The sand of a shore in this place: greyer where the rock is grey, rimed in the snow.</summary>
        int Sand(int rgb) => look.Sand(rgb);
        /// <summary>Stones round a pool as water leaves them: in heaps with bare shore between, a big one with small ones at its side, of this place's rock; the ground has crept over the heads of the big ones.</summary>
        void Stones(double x, double z, double r)
        {
            int key = (int)(x * 7 + z * 13 + r * 31), n = (int)(r * 3.3) + 4; int rock = Look.Mix(look.Rock, 0xe6e0d2, .35), crept = Look.Times(look.Grass, .92);
            for (int i = 0; i < n; i++)
            {
                double h = H(key + i, 3), a = (i + .7 * H(key + i, 1)) / n * Tau; if (H(key + i, 2) < .24) continue; double big = .2 + .3 * h * h, q = r + .12 + .3 * H(key + i, 4);
                Stone(x + Math.Cos(a) * q, z + Math.Sin(a) * q, big, key + i * 7, rock, h > .45 ? crept : -1);
                for (int k = 0, m = (int)(H(key + i, 5) * 3.4); k < m; k++) { double b = a + (k % 2 == 0 ? 1 : -1) * (big * 1.5 + .16 * k) / r, e = q + (H(key + i, 6 + k) - .6) * .4; Stone(x + Math.Cos(b) * e, z + Math.Sin(b) * e, big * (.34 + .2 * H(key + i, 9 + k)), key + i * 7 + k + 1, rock, -1); }
            }
        }
        /// <summary>A stone of eighteen facets, set a little into the ground.</summary>
        void Stone(double x, double z, double w, int seed, int rgb, int cap)
        {
            const int n = 6; double yaw = H(seed, 20) * Tau, tall = w * (.55 + .35 * H(seed, 21)), lx = (H(seed, 22) - .5) * w * .5, lz = (H(seed, 23) - .5) * w * .5; int hue = Look.Times(rgb, .86 + .26 * H(seed, 24));
            double[] P(int row, int i) { i %= n; double a = yaw + (i + (row == 1 ? .5 : 0)) * Tau / n, k = w * (row == 0 ? 1.06 : row == 1 ? .98 : .56) * (.82 + .34 * H(seed + i, 25 + row)); return new[] { x + Math.Cos(a) * k * 1.15 + (row == 2 ? lx : 0), row == 0 ? -.05 : tall * (row == 1 ? .48 : .92 + .14 * H(seed + i, 30)), z + Math.Sin(a) * k + (row == 2 ? lz : 0) }; }
            var top = new[] { x + lx, tall * 1.06, z + lz }; double oy = tall * .3;
            for (int i = 0; i < n; i++)
            {
                double[] a = P(0, i), b = P(0, i + 1), c = P(1, i), d = P(1, i + 1), e = P(2, i), g = P(2, i + 1); int lit = Look.Mix(hue, 0xffffff, .1);
                Stand.Facet(a, b, c, hue, .62, .62, .95, x, oy, z); Stand.Facet(b, d, c, hue, .62, .95, .95, x, oy, z); Stand.Facet(c, g, e, lit, .95, 1, 1, x, oy, z); Stand.Facet(c, d, g, lit, .95, .95, 1, x, oy, z); Stand.Facet(e, g, top, cap < 0 ? lit : cap, 1, 1, 1, x, oy, z);
                if (cap >= 0 && H(seed + i, 31) > .45) { double[] m = { c[0] + (g[0] - c[0]) * .5, c[1] + (g[1] - c[1]) * .5 + .012, c[2] + (g[2] - c[2]) * .5 }; double f = 1.04; m[0] = x + (m[0] - x) * f; m[2] = z + (m[2] - z) * f; Stand.Facet(e, g, m, cap, 1, 1, .95, x, oy, z); } // a tongue of it hangs down the side
            }
        }
        void Shore(double x, double z, double r, int reeds, int lilies)
        {
            R(0, 6); Stones(x, z, r); for (int i = 0; i < reeds; i++) { double a = R(0, Tau), q = r + R(-.1, .5); Set("reeds" + i % 3, x + Math.Cos(a) * q, z + Math.Sin(a) * q, R(0, 6), R(.8, 1.15)); }
            for (int i = 0; i < lilies; i++) { double a = R(0, Tau), q = r * Math.Sqrt(R(.2, .8)); Lily(i, x + Math.Cos(a) * q, z + Math.Sin(a) * q, R(0, 6), R(.8, 1.2), look.Id == "gloom" || look.Id == "glacier" || look.Id == "frost" || look.Id == "volcano" ? Look.Mix(0xffffff, look.Rock, .5) : 0xffffff); } // paler where the sun is pale
        }

        /* ---- water and ice ---- */
        void Waters()
        {
            foreach (var a in f.Fords) // a flooded saddle between the islands, falling off its open sides
            {
                double w = a.X1 - a.X0, l = a.Z1 - a.Z0, cx = (a.X0 + a.X1) / 2, cz = (a.Z0 + a.Z1) / 2; Stand.Box(cx, -7.3, cz, w, 13.6, l, look.Cliff, low: .5); Pools.Add((Saddle(a.X0 + Lip, a.X1 - Lip, a.Z0, a.Z1, -.12, Stream), 0xffffff, false));
                foreach (int s in new[] { -1, 1 }) Falls(a, s, Stream);
                foreach (var c in f.Circles) Beach(c, a);
                for (int k = 0; k < 14; k++) { double x = R(a.X0 + .8, a.X1 - .8), z = R(-2.4, 2.4); Effects.Ball(Stand, x, -.12, z, R(.16, .34), Look.Mix(0xb9b3a6, look.Rock, .4), 0); } // stones one could step on
                for (int k = 0; k < 8; k++) Set("reeds" + k % 3, (k % 2 == 0 ? -1 : 1) * R(5.4, 8.2), R(-3, 3), R(0, 6), 1, 1, 1, -.12);
            }
            foreach (var l in f.Lakes)
            {
                Patch(l.x, l.z, l.r + .7, Sand(0xe6d3a0), .9, .02, .02); Water(l.x, l.z, l.r, Look.Mix(look.Water, 0x8fe6e0, .42), .045, l.deep, Look.Times(look.Water, .8)); Shore(l.x, l.z, l.r, f.Whirl ? 5 : 16, f.Whirl ? 0 : 9);
                if (!f.Whirl) { var lip = Put("lip", Named("lip", () => Riffle(l.deep)), l.x, .065, l.z, 0, 1, Look.Mix(Look.Mix(look.Water, 0x8fe6e0, .42), 0xffffff, .5), null, false); moves.Add((b, t) => lip.Yaw = .07 * Math.Sin(now * .35)); }
            }
            if (f.Whirl)
            {
                var foam = Put("foam", 0, 0, 0, 0, 1, 0xffffff, null, false); Water(0, 0, .9, Look.Times(look.Water, .35), .075); // the eye
                moves.Add((b, t) => { foam.Yaw = -.9 * now; Draught(look.Id == "reef" || look.Bed == 0 ? 0x2f9fc4 : 0x9fe4f6); for (int k = 0; k < 14; k++) { double q = Frac(now * .16 + H(k)), r = 4.8 * (1 - q) + .5, a = -now * .9 - 7 * q * q + H(k, 2) * 6; Blob(Math.Cos(a) * r, .1 - q * .05, Math.Sin(a) * r, .13 * (1 - q * .5), 0xffffff); } });
            }
            foreach (var m in f.Marsh)
            {
                Patch(m.X, m.Z, m.R + .35, Look.Mix(0x5e5236, Look.Times(look.Grass, .55), .35), .7, .02, .05); Water(m.X, m.Z, m.R, Look.Mix(0x4f8a6a, look.Water, Weeds.TryGetValue(look.Id, out var own) && own.Leaf != null ? .8 : .3), .045); Shore(m.X, m.Z, m.R, (int)(m.R * 3), (int)(m.R * 2.2)); if (m.R > 2.8) { double a = R(0, 6); Set("stump", m.X + Math.Cos(a) * m.R * .45, m.Z + Math.Sin(a) * m.R * .45, a, 1.15); }
                int id = (int)(m.X * 7 + m.Z * 3); moves.Add((b, t) => { for (int k = 0; k < 2; k++) { double q = Frac(now * .4 + H(id, k)), i = Math.Floor(now * .4 + H(id, k)), a = H((int)i, id + k) * 6, r = m.R * .8 * H((int)i, k + 4); Blob(m.X + Math.Cos(a) * r, .04 + .05 * q, m.Z + Math.Sin(a) * r, .13 * Math.Sin(q * Math.PI), 0xa9cf8a); } }); // it bubbles
            }
            foreach (var p in f.Bush)
            {
                Patch(p.X, p.Z, p.R, Dim(.74), .7, .02, .05); int n = (int)(p.R * p.R * 1.15); int[] fruit = { 0xe0404e, 0x6a4a9e, 0xffffff };
                for (int k = 0; k < n; k++)
                {
                    double r = Math.Sqrt((k + .5) / n) * (p.R - .35), a = k * 2.39996, s = R(.78, 1.05) * (1.05 - r / p.R * .3), x = p.X + Math.Cos(a) * r, z = p.Z + Math.Sin(a) * r; int col = look.Leaves[k % look.Leaves.Length], from = Stand.Count; Stand.Add(Kit("puffbush"), x, -.05, z, R(0, 6), s, 1, 1, col); if (look.Id == "frost" || look.Id == "glacier" || look.Id == "taiga") for (int v = from; v < Stand.Count; v++) { double up = Stand.Normal[v * 3 + 1] - .55 + .3 * (Stand.Pos[v * 3 + 1] / s - .7); if (up > 0) { int o = v * 4; for (int c = 0; c < 3; c++) Stand.Colour[o + c] = (byte)Math.Min(255, Stand.Colour[o + c] + (0xf0 + c * 6 - Stand.Colour[o + c]) * Math.Min(.95, up * 4)); } } // snow on top
                    for (int j = 0; j < 3; j++) { double q = R(0, 6); Effects.Ball(Stand, x + Math.Cos(q) * s * .6, s * R(.6, 1.05), z + Math.Sin(q) * s * .6, .06, fruit[k % 3], 0); }
                    Stand.Limber(from, .55); // it gives way before whoever pushes through
                }
            }
            foreach (var a in f.Ice) // sea ice between the islands
            {
                double cz = (a.Z0 + a.Z1) / 2; Stand.Box((a.X0 + a.X1) / 2, -7.1, cz, a.X1 - a.X0, 13.9, a.Z1 - a.Z0, 0x9fcfe8, low: .55); Pools.Add((Slab(a.X0, a.X1, a.Z0, a.Z1, -.1), 0xa9dcf0, false)); Lay("floeice", 0, cz, 0, 1, 0xffffff, -.09); foreach (int s in new[] { -1, 1 }) Brink(s > 0 ? a.X1 : a.X0, cz, 5.9, s);
                for (int k = 0; k < 14; k++) { int s = k % 2 == 0 ? -1 : 1; double w = R(.7, 1.8); Stand.Box(s * (a.X1 + R(1.4, 7)), Battle.WaterY + .1, R(-7, 7), w, .4, w * R(.6, 1.1), 0xe6f5fb, R(0, 3)); }
            }
            foreach (var g in f.Geysers)
            {
                Patch(g.x, g.z, g.r + .35, 0xeee5cf, .9, .02, .06, 0xd8c8a2); Lay("sinter", g.x, g.z, R(0, 6), g.r); Water(g.x, g.z, g.r * .58, 0x35a8d8, .05); Pools.Add((Round(g.r * .2, g.x, g.z, .062), 0x1f4a60, false)); bool blew = false; int id = (int)(g.x * 3 + g.z * 5 + 40);
                moves.Add((b, t) =>
                {
                    Wisp(g.x, .15, g.z, 3, 1.8, .2, 2.6, 0xf4f8fa, 0xffffff, id); if (t < 0) { blew = false; return; }
                    double k = (t - g.ph) / Field.GeyserT, since = Frac(k) * Field.GeyserT, till = Field.GeyserT - since; bool past = t >= Field.GeyserT0 && t - since >= Field.GeyserT0 - 1e-6;
                    if (t + till >= Field.GeyserT0 && till < 1.2) for (int i = 0; i < 7; i++) { double q = Frac(now * 2.2 + H(i, id)), a = H(i, id + 1) * 6, r = g.r * .5 * H(i, id + 2); Blob(g.x + Math.Cos(a) * r, .06 + q * .25, g.z + Math.Sin(a) * r, .13 * Math.Sin(q * Math.PI) * (1.6 - till), 0xbfe8f4); Fx?.Wisp(g.x, .3, g.z, g.r * .5, 0xffffff, .45 * (1.2 - till)); }
                    if (past && since < 1.5) // the column of hot water, steam at its head
                    {
                        double up = Math.Min(1, since * 5) * Math.Min(1, (1.5 - since) * 2.2), high = 5.6 * up; for (int i = 0; i < 16; i++) { double q = Frac(now * 2.4 + i / 16.0); Fx?.Wisp(g.x + (H(i, 1) - .5) * .35 * (1 + q), high * q, g.z + (H(i, 2) - .5) * .35 * (1 + q), (.42 + .6 * q) * (.5 + .5 * up), i % 3 == 0 ? 0x9fdcf0 : 0xf4fcff, .95); }
                        for (int i = 0; i < 9; i++) { double a = i * .7 + now, q = Frac(now * 1.3 + H(i, 3)); Fx?.Wisp(g.x + Math.Cos(a) * (.3 + q * 1.5), high * (1 - q * q * .8), g.z + Math.Sin(a) * (.3 + q * 1.5), .5 + .5 * q, 0xffffff, .8 * (1 - q)); }
                        if (!blew) { blew = true; Fx?.Wave(g.x, .08, g.z, g.r * .6, g.r * 1.7, .5, 0xffffff, 0xd6eef6); Fx?.Shock(.18); }
                    }
                    else blew = false;
                });
            }
            foreach (var s in f.Springs)
            {
                Patch(s.X, s.Z, s.R + .55, Look.Mix(Dim(.8), 0x3f9a4a, .35), 1, .02, .03); Water(s.X, s.Z, s.R, 0x36adb4, .045, s.R * .5, 0x1f7f98); Shore(s.X, s.Z, s.R, 6, 10); int[] petals = { 0xffffff, 0xffd1e6, 0xfff1a0, 0xc9b6ff };
                for (int k = 0; k < 26; k++) { double a = R(0, 6.28), r = s.R + R(.7, 1.7); for (int j = 0; j < 3; j++) Effects.Ball(Stand, s.X + Math.Cos(a) * r + R(-.2, .2), .12, s.Z + Math.Sin(a) * r + R(-.2, .2), .07, petals[k % 4], 0); }
                moves.Add((b, t) =>
                {
                    int own = -1; if (b != null) { int n = 0; foreach (var u in b.Fighters) if (!u.Dead && !u.Removed && !u.Under && u.Inside == null && u.Y < .6 && f.InSpring(u.X, u.Z)) n += u.Team == 0 ? 1 : -1; own = n > 0 ? 0 : n < 0 ? 1 : -1; } int lit = own < 0 ? 0xb8fff0 : Side(own); double breath = .5 + .5 * Math.Sin(now * 1.8);
                    if (Fx != null) { Fx.Glow(s.X, s.Z, s.R + 1.35, .3 + .1 * breath, lit, own < 0 ? .4 + .2 * breath : .8 + .2 * breath); if (own >= 0) Fx.Shine(s.X, s.Z, s.R + 1.9, lit, .16 + .08 * breath); } else Arc(Air, s.X, .06, s.Z, s.R + 1.25, s.R + 1.4, 0, Tau, 48, lit); // whose spring it is now
                    for (int k = 0; k < 2; k++) { double q = Frac(now * .32 + k * .5), wide = .25 + q * (s.R * .62); if (Fx != null) Fx.Glow(s.X, s.Z, wide, .05 + .09 * q, 0xdffaf6, .8 * Math.Sin(Math.PI * Math.Sqrt(q))); else if (k == 0) Arc(Air, s.X, .07, s.Z, wide, wide + .07, 0, Tau, 24, 0xdffaf6); } /* rings where it wells up, fainter as they spread */ for (int k = 0; k < 16; k++) { double u = Frac(now * .35 + H(k)), a = H(k, 1) * 6.28, r = s.R * Math.Sqrt(H(k, 2)); Blob(s.X + Math.Cos(a) * r, .1 + u * 1.5, s.Z + Math.Sin(a) * r, .07 * Math.Sin(u * Math.PI), own < 0 ? 0xe8fff4 : 0x9ff5cc, 2); }
                });
            }
            if (f.Tide)
            {
                Strip(-24.9, 24.9, 0, Field.TdW - .2, Look.Mix(Look.Mix(0xe9d6a4, Sand(0xe9d6a4), .6), Dim(1), .15), .9, .018, true); Lay("wrack", 0, 0); var sea = new Shape(); double w = Field.TdW + .1;
                int tide = Look.Mix(look.Water, 0x5fd0dc, .35), pale = Look.Mix(tide, 0xd8f0dc, .34), deep = Look.Times(tide, .82); double Edge(double x, int side) => w + .17 * Math.Sin(x * .7 + side) + .11 * Math.Sin(x * 1.7 + side * 2) + .05 * Math.Sin(x * 3.9); double[] off = { 0, .5, 1.3, w, w * 2 - 1.3, w * 2 - .5, w * 2 }; const int m = 7;
                for (int i = 0; i <= 60; i++) { double x = -25.3 + 50.6 * i / 60; foreach (double o in off) { double z = (o - w) / w * Edge(x, o < w ? -1 : 1), lim = Math.Sqrt(25.4 * 25.4 - z * z), q = Math.Min(o, w * 2 - o); sea.Vertex(Math.Max(-lim, Math.Min(lim, x)), 0, z, 0, 1, 0, q < .1 ? pale : q < 1 ? Look.Mix(pale, tide, .5) : q < 1.6 ? tide : deep, Math.Min(1, q / Brim)); } }
                for (int i = 0; i < 60; i++) for (int k = 0; k + 1 < m; k++) { int a = i * m + k, b = a + m; sea.Tri(a, a + 1, b); sea.Tri(b, a + 1, b + 1); }
                Pools.Add((sea, 0xffffff, false)); int at = Pools.Count - 1; Level[at] = -.3; var threads = new int[Brow.GetLength(0) * 15]; for (int i = 0; i < threads.Length; i++) { int k = i / 15; threads[i] = k < 2 ? Look.Times(tide, k == 0 ? .66 : .76) : Look.Mix(pale, 0xf4fcfd, (.3 + .7 * H(i % 15, 4)) * Math.Min(1, (k - 1) * .4)); }
                moves.Add((b, t) =>
                {
                    double lv = t < 0 ? 0 : Field.TideLv(t), y = -.06 + lv * .24; Level[at] = lv > .01 ? y : -.5; if (lv < .03) return;
                    foreach (int s in new[] { -1, 1 }) { Lace(s, 0, .17 * lv, x => s * Edge(x, s), y + .022, 0xffffff, false); Lace(s, .42, .07 * lv, x => s * Edge(x, s), y + .02, Look.Mix(pale, 0xffffff, .55), true); } // the foam along both its edges
                    foreach (int s in new[] { -1, 1 }) // and over the rim on either side
                    {
                        double half = (w + .1) * (.25 + .75 * Math.Min(1, lv * 1.3)); Pour(Air, s, half, y + .01, .3 - .2 * lv, 14, threads);
                        for (int k = 0; k < 22; k++) { double q = Frac(now * (.55 + .25 * H(k, s + 41)) + H(k, s + 42)), v = (k + .5) / 11 - 1, a = v * .9 * half / 25.5; Down(.15 + .85 * q * (.5 + .5 * q), out double d, out double yy); d += .26; Streak(s * d * Math.Cos(a), yy - .5, d * Math.Sin(a), -s * .05, 1, 0, .9 + 1.4 * q, .03, 0xffffff, 2); }
                        for (int k = 0; k < 7; k++) { double q = Frac(now * .5 + H(k, s + 47)); Blob(s * (27.3 + q * 1.1), Battle.WaterY + .2 + q * 1.3, (H(k, s + 48) * 2 - 1) * half, .65 * Math.Sin(q * Math.PI) * lv, 0xf2fcff); }
                    }
                    for (int k = 0; k < 18; k++)
                    {
                        double u = Frac(now * (.07 + .03 * H(k, 4)) + H(k)), s = k % 2 == 0 ? 1 : -1, swell = Math.Sin(u * Math.PI) * lv, xc = s * (24 - 23 * u), zc = (H(k, 1) - .5) * 2 * (w - 1.1), l = .8 + 1.5 * H(k, 2); if (swell < .05) continue; const int parts = 8; int from = Air.Count;
                        for (int i = 0; i <= parts; i++) { double v = i / (double)parts, body = Math.Sin(Math.PI * v), z = zc + (v - .5) * l, x = xc - s * .34 * l * body + .05 * Math.Sin(v * 9 + k + now), half = (.004 + .05 * body * (.6 + .4 * Math.Sin(v * 13 + k * 2))) * swell; int c = Look.Mix(tide, 0xffffff, (.15 + .6 * body) * swell); Air.Vertex(x - half, y + .02, z, 0, 1, 0, c, 1, 2); Air.Vertex(x + half, y + .02, z, 0, 1, 0, c, 1, 2); }
                        for (int i = 0; i < parts; i++) { int p = from + i * 2; Air.Tri(p, p + 2, p + 1); Air.Tri(p + 2, p + 3, p + 1); }
                    } // crests running in from the sea
                });
            }
            if (f.Thin)
            {
                var under = new Shape(); foreach (int i in Field.ThTiles) { Slab(under, Floe(i, .1), 0, .018, 0, 0xffffff); Slab(Flat, Floe(i, .55), 0, .008, 0, Look.Mix(ground(0, 6), 0xffffff, .75), Shape.Turf); }
                Pools.Add((under, Look.Times(look.Water, .6), false)); Set("pondrim", 0, 0);
                foreach (int i in Field.ThTiles)
                {
                    double x = Field.ThX0 + (i % Field.ThNX + .5) * Field.ThS, z = Field.ThZ0 + (i / Field.ThNX + .5) * Field.ThS; int col = Look.Mix(0xd4ebf6, 0xffffff, H(i) * .7); var floe = Put("floe", Ice(i, x, z), x, .02, z, 0, 1, col, null, false); var crack = Put("crack", x, .02, z, H(i, 1) * 6, 1, 0xffffff, null, false); var bits = Put("icebits", x, .03, z, H(i, 2) * 6, 1, 0xffffff, null, false); int was = 0;
                    moves.Add((b, t) =>
                    {
                        int st = b == null ? 0 : b.ThinState(i); floe.Shown = st < 2; crack.Shown = st == 1; bits.Shown = st == 2; floe.Tint = st == 1 ? 0xb4d2e0 : col; bits.Yaw = H(i, 2) * 6 + now * .15; bits.Y = .03 + .012 * Math.Sin(now * 2 + i);
                        if (st == 2 && was < 2) { Fx?.Wave(x, .06, z, .4, 1.7, .6, 0xffffff, 0xcfe9f6); for (int k = 0; k < 9; k++) Fx?.Bead(x + (H(k) - .5), .1, z + (H(k, 1) - .5), (H(k, 2) - .5) * 3, 2 + H(k, 3) * 2.5, (H(k, 4) - .5) * 3, .7, .14, .05, 0xf4fcff, 0xbfe6f2, 9); } was = st;
                    });
                }
            }
        }
        /// <summary>
        /// A lace of foam along a line of the shore running with x: one ribbon from end to end, its outer side even, its inner side in scallops that crawl along it.
        /// A broken one comes and goes: it is what the last wave has left. Each metre breathes by itself.
        /// </summary>
        void Lace(int side, double back, double wide, Func<double, double> line, double y, int rgb, bool broken)
        {
            const int n = 150; int from = Air.Count;
            for (int i = 0; i <= n; i++)
            {
                double x = -25.3 + 50.6 * i / n, z = line(x), lap = .05 * Math.Sin(now * .9 + x * .8) + .03 * Math.Sin(now * 1.7 - x * 1.9), scallop = Math.Abs(Math.Sin(x * 1.9 + .5 * Math.Sin(x * .7) + now * .12 * side)), w = wide * (.3 + .9 * scallop * scallop + .25 * Math.Sin(x * .9 + now * .6));
                if (broken) w *= Clamp(.9 * Math.Sin(x * 1.1 + now * .25 * side) + .35 * Math.Sin(x * 2.9 - now * .2)); double o = Math.Abs(z) - back + lap + (broken ? .12 * Math.Sin(x * 1.5 + now * .3) : 0), lim = Math.Sqrt(25.4 * 25.4 - z * z), at = Math.Max(-lim, Math.Min(lim, x)), a = Math.Sign(z) * (o - w), b = Math.Sign(z) * o;
                Air.Vertex(at, y, Math.Min(a, b), 0, 1, 0, rgb, 1, 2); Air.Vertex(at, y, Math.Max(a, b), 0, 1, 0, rgb, 1, 2);
            }
            for (int i = 0; i < n; i++) { int p = from + i * 2; Air.Tri(p, p + 1, p + 2); Air.Tri(p + 2, p + 1, p + 3); }
        }
        /// <summary>How high pool i stands now, for those that move (by its place in Pools).</summary>
        public readonly Dictionary<int, double> Level = new Dictionary<int, double>();

        /* ---- fire ---- */
        /// <summary>A fire: one tongue in the middle, smaller ones licking up round it, each bright at the foot and darker towards the tip.</summary>
        void Flame(double x, double y, double z, double size, int outer, int inner)
        {
            int id = (int)(x * 13 + z * 7); if (y < 3) Fx?.Shine(x, z, (2.3 + .14 * Math.Sin(now * 11 + id) + .1 * Math.Sin(now * 17 + id * 2)) * (.6 + size) + y * .6, Look.Mix(inner, outer, .3), (.85 + .08 * Math.Sin(now * 13 + id)) * (1 - y / 6)); Tongue(x, y, z, .62 * size, 1.75 * size * (1 + .1 * Math.Sin(now * 9 + id)), outer, inner, id);
            for (int i = 0; i < 4; i++) { double a = i * Tau / 4 + .5 + id, u = Frac(now * 1.5 + i * .29), r = .4 * size; Tongue(x + Math.Cos(a) * r, y, z + Math.Sin(a) * r, .34 * size * (1.1 - u * .5), size * (.5 + .6 * u), outer, inner, id + i * 2 + 1); }
        }
        void Tongue(double x, double y, double z, double r, double h, int outer, int inner, double id) { if (Fx != null) Fx.Blaze(now, x, y, z, r, h, outer, inner, id); else Sketch.Tongue(Air, now, x, y, z, r, h, outer, inner, id); }
        void Fire()
        {
            foreach (var l in f.Lava)
            {
                Strip(l.X0 - .4, l.X1 - .7, 0, l.Z1 + .1, Look.Mix(Dim(.7), 0xff6a1a, .5), 1.7, .02, true); var q = new Shape(); int row = 0;
                void Row(double x, double y, double w, double nx, double ny) { q.Vertex(x, y, -w, nx, ny, 0, 0xffffff); q.Vertex(x, y, w, nx, ny, 0, 0xffffff); if (row++ > 0) { int a = q.Count - 4; q.Tri(a, a + 1, a + 2); q.Tri(a + 2, a + 1, a + 3); } }
                for (double x = l.X0; x < 25.4; x += 1.5) Row(x, .045, l.Z1 * (x < l.X0 + 1 ? .7 : 1), 0, 1); Row(25.45, .048, l.Z1 * 1.01, 0, 1); Pour(q, 1, 2.2, .05, .22, 8, null); Pools.Add((q, 0xff5a14, true));
                Set("vent", l.X0 - 1.4, 0); for (double x = l.X0 + 2.4; x < 24; x += 5) foreach (int s in new[] { -1, 1 }) Set("bank", x, s * (l.Z1 + .12), s > 0 ? 0 : Math.PI);
                moves.Add((b, t) =>
                {
                    for (int k = 0; k < 12; k++)
                    {   // it swells, bursts and throws up a few gobs; then a ring runs out and it is flat again
                        double v = now * .38 + H(k), n = Math.Floor(v), u = v - n, x = l.X0 + 1 + (l.X1 - l.X0 - 3) * H((int)n, k), z = (H((int)n, k + 40) - .5) * 3.4, big = .16 + .2 * H((int)n, k + 80);
                        if (u < .7) { double e = Math.Sin(u / .7 * Math.PI / 2), shake = u > .5 ? 1 + .05 * Math.Sin(now * 34) : 1; Sketch.Bubble(Air, x, .045, z, big * e, big * .85 * e * shake, Look.Mix(0xffb83a, 0xfff2a8, u / .7), 0xff7a20); continue; }
                        double q = (u - .7) / .3; Fx?.Shine(x, z, big * (1.6 + 1.6 * q), 0xffe890, .75 * (1 - q)); for (int i = 0; i < 3; i++) { double a = i * 2.1 + n + k, far = big * (.6 + 1.5 * q) , y = .06 + q * (1 - q) * (2.2 + H((int)n, i)); Sketch.Bubble(Air, x + Math.Cos(a) * far, y, z + Math.Sin(a) * far, .06 * (1 - q * .6), .09 * (1 - q * .6), 0xffe58a, 0xff8a2a); }
                    }
                    for (int k = 0; k < 9; k++) { double v = now * .3 + H(k, 7), n = Math.Floor(v), u = v - n; Fx?.Ember(l.X0 + 1 + (l.X1 - l.X0 - 3) * H((int)n, k + 120) + Math.Sin(now * 1.3 + k * 2) * .3 * u, .1 + u * 2.6, (H((int)n, k + 160) - .5) * 3.6 + Math.Cos(now + k) * .25 * u, .075 * Math.Min(1, u * 8) * (1 - u * u), Look.Mix(0xffd25a, 0xff6a20, u)); }
                    Wisp(l.X0 - 1.4, 1.3, 0, 5, 3, .38, 3.4, 0x6a5f5a, 0xa89f98, 3); Wisp(27.4, Battle.WaterY + .2, 0, 6, 3.4, .7, 3, 0xffffff, 0xe8f0f2, 5);
                    for (int k = 0; k < 16; k++) // clots, bright and cooling, slide down the fall
                    {
                        double q = Frac(now * (.16 + .06 * H(k, 21)) + H(k, 22)), v = (k + .5) / 8 - 1, e = Math.Min(1, q * 8) * Math.Min(1, (1 - q) * 8); Down(q * q * .55 + q * .45, out double d, out double y); double a = v * 1.85 * (1 - .2 * q) / 25.5, big = (.13 + .12 * H(k, 23)) * e;
                        Effects.Ball(Air, (d + .2 * (1 - v * v) - big * .35) * Math.Cos(a), y + .03, d * Math.Sin(a), big, k % 3 == 0 ? 0x4a2a24 : Look.Mix(0xffe27a, 0xff6a1e, q), k % 3 == 0 ? 0 : 2);
                    }
                });
            }
            if (f.Braz) foreach (var (x, z) in Field.BrP)
                {
                    Patch(x, z, 1.3, Look.Mix(Dim(.8), 0x7a6a58, .5), .8, .02, .05); Set("brazier", x, z, R(0, 6)); Hoop(x, z, Field.BrR, .13, 22, 0xffa040); int id = (int)(x * 3 + z);
                    moves.Add((b, t) => { Flame(x, 1.6, z, 1, 0xf4511a, 0xffe47a); for (int k = 0; k < 5; k++) { double u = Frac(now * .6 + H(k, id)); Blob(x + Math.Sin(now + k * 2 + id) * .35 * u + (H(k, 2) - .5) * .5, 2.1 + u * 2, z + Math.Cos(now + k) * .3 * u, .065 * (1 - u), k % 2 == 0 ? 0xff9a2a : 0xffe06a, 2); } });
                }
            if (f.Altar)
            {
                Patch(0, 0, 2.5, Look.Mix(Dim(.85), 0xa49c90, .5), 1.1, .02, .04); Set("altar", 0, 0); var hoop = Hoop(0, 0, Field.AltR, .14, 0, 0xfff0c0); var runes = Put("runes", 0, 0, 0, 0, 1, 0xffe08a, null, false); int was = -1;
                moves.Add((b, t) =>
                {
                    var (p, own) = b == null ? (0, -1) : b.AltarState; int lit = own < 0 ? 0xffe08a : own == 0 ? 0x5b93ff : 0xff6a55; Flame(0, 2.25, 0, own < 0 ? .8 : 1.15, own < 0 ? 0xffa83a : lit, own < 0 ? 0xfff6c8 : Look.Mix(lit, 0xffffff, .75)); runes.Tint = lit; hoop.Tint = own < 0 ? 0xfff0c0 : lit;
                    if (Math.Abs(p) > .02) Lights(0, 0, Field.AltR, p, p > 0 ? 0x4a86ff : 0xff5a45, 40, .17, own >= 0); // its side fills the ring
                    if (own >= 0 && own != was) { Fx?.Pulse(0, .1, 0, 1, Field.AltR, .6, Look.Mix(lit, 0xffffff, .4), lit); Fx?.Spark(0, 2.9, 0, 1.3, 0xffffff, lit); } was = own;
                    if (own >= 0) foreach (var u in b.Fighters) if (!u.Dead && !u.Removed && u.Team == own && !u.Under && u.Inside == null) { double q = Frac(now * .8 + H(u.GetHashCode() & 1023)); Blob(u.X + Math.Sin(q * 9) * .3, u.Y + Fighter.HeadH(u) * (.4 + q * .8), u.Z + Math.Cos(q * 9) * .3, .06 * (1 - q), Look.Mix(lit, 0xffffff, .4), 2); }
                });
            }
        }

        /* ---- stone, wood and iron ---- */
        void Machines()
        {
            if (f.Wall)
            {
                double r = f.Circles[0].R; Set("arena", 0, 0); int seats = Stand.Count; Crowd.Seats(Stand); Stand.Recolour(seats, c => look.Fit(c, .3)); var crowd = new Crowd(); double left = 0, gone = 0; People = new Shape(); moves.Add((b, t) =>
                {
                    gone += dt; if ((left -= dt) > 0 && People.Count > 0) { Moved = false; return; } left = Calm ? .1 : .03; if (Fx != null) { crowd.Colours[0] = Fx.Colours[0]; crowd.Colours[1] = Fx.Colours[1]; } // thirty times a second is enough for them
                    crowd.Step(b, now, gone); gone = 0; People.Clear(); crowd.Draw(People, now); crowd.Cloths(People, now); Moved = true;
                });
                Floor(r);
            }
            if (f.Wind)
            {
                var sails = new List<Part>(); foreach (var (x, z, yaw) in Mills) { Set("mill", x, z, yaw); sails.Add(Put("sails", x + Math.Sin(yaw) * 1.5, 3.4, z + Math.Cos(yaw) * 1.5, yaw)); } double turn = 0;
                moves.Add((b, t) =>
                {
                    var (dir, s) = t < 0 ? (1, 0) : Field.WindAt(t); turn += dt * (.7 + s * 6); foreach (var q in sails) q.Roll = -turn; Gale = 0; if (s < .05) return;
                    Gale = dir * s; if (Fx == null) return;
                    for (int k = 0; k < 32; k++) { double sp = .55 + .3 * H(k, 5), u = Frac(now * sp + H(k)), n = Math.Floor(now * sp + H(k)) % 997, x = dir * (-19 + 38 * u), z = -21 + 42 * H((int)n, k), y = .7 + 3.2 * H((int)n, k + 50), thick = .85 * s * Math.Min(1, 5 * Math.Min(u, 1 - u)); (x, z) = Fx.Near(x, z, 22); Gust(x, y, z, dir, 4 + 4 * H((int)n, k + 9), .07 + .05 * H(k, 7), thick, k % 3 == 0, k); }
                    for (int k = 0; k < 58; k++) { double sp = .6 + .3 * H(k, 21), u = Frac(now * sp + H(k, 20)), n = Math.Floor(now * sp + H(k, 20)) % 997, x = dir * (-20 + 40 * u), z = -21 + 42 * H((int)n, k + 60) + Math.Sin(u * 9 + k) * .7, y = .25 + 2.6 * H((int)n, k + 80) * (.6 + .4 * Math.Sin(u * 11 + k * 2)); (x, z) = Fx.Near(x, z, 22); Fx.Leaf(x, y, z, now * (5 + 4 * H(k, 22)) + k, .2 * s, look.Leaves[k % look.Leaves.Length]); }
                });
            }
            if (f.Fog)
            {
                moves.Add((b, t) => // banks of fog that crawl over the ground
                {
                    for (int k = 0; k < 32; k++) { double q = now * (.012 + .008 * H(k, 61)) + H(k, 62), u = Frac(q), n = Math.Floor(q), x = -25 + 50 * u, z = -22 + 44 * H((int)n % 97, k + 63), l = f.Circles[0].R - Math.Sqrt(x * x + z * z); Fx?.Wisp(x, .1 + .25 * Math.Sin(now * .3 + k), z, 3 + 2.6 * H(k, 64), 0xdfe8ea, .2 * Math.Min(1, l * .35) * Math.Min(1, 6 * Math.Min(u, 1 - u))); }
                });
                (double x, double z, double cx, double cz) Rim(double deg, double m) { double a = deg * Math.PI / 180, c = Math.Cos(a), s = Math.Sin(a), r = 30; while (r > 5 && !f.Circles.Any(o => (r * c - o.X) * (r * c - o.X) + (r * s - o.Z) * (r * s - o.Z) < (o.R - m) * (o.R - m))) r -= .2; return (r * c, r * s, c, s); }
                foreach (double d in new[] { 145.0, 180, 215, 250, 290, 325 }) { var (x, z, c, s) = Rim(d, 1.8); Set("lamp", x, z, Math.Atan2(s, -c), 1.15); double lx = x - c * .74, lz = z - s * .74; Patch(lx, lz, .3, Look.Mix(Dim(1), 0xffe0a0, .4), 2.2, .02); int id = (int)d; moves.Add((b, t) => { for (int k = 0; k < 4; k++) { double a = now * (.9 + .3 * k) * (k % 2 == 0 ? 1 : -1) + k * 1.6 + id, r = .5 + .25 * Math.Sin(now * 1.3 + k); Blob(lx + Math.Cos(a) * r, 2.05 + .3 * Math.Sin(a * 1.7), lz + Math.Sin(a) * r, .04, 0xfff0b0, 2); } }); }
                for (double d = 8; d < 360; d += 15) { var (x, z, c, s) = Rim(d + R(-4, 4), .7); if (d > 40 && d < 125 && d % 2 < 1) Set("reeds1", x, z, R(0, 6)); else { Set("reeds" + (int)(d / 15) % 3, x, z, R(0, 6), 1.1); Set("reeds2", x + R(-.6, .6), z + R(-.6, .6), R(0, 6)); } }
                foreach (var (x, z, y) in Menhirs) Set("menhir", x, z, y, 1.1);
                moves.Add((b, t) =>
                {
                    for (int k = 0; k < 26; k++) // low mist creeping over the grass: paler in the middle, the ground's own colour at the edge
                    {
                        double u = Frac(now * .02 + H(k)), x = -28 + 56 * u, z = -20 + 40 * H(k, 1) + 2 * Math.Sin(u * 9 + k), l = 2.2 + 2.4 * H(k, 2), w = .7 + .6 * H(k, 3), how = .5 * Math.Sin(u * Math.PI); if (!f.OnGround(x - l, z) || !f.OnGround(x + l, z) || !f.OnGround(x, z - w) || !f.OnGround(x, z + w)) continue;
                        const int n = 16; int mid = Air.Vertex(x, .05 + k * .001, z, 0, 1, 0, Look.Mix(ground(x, z), 0xe8f0f0, how)); for (int i = 0; i < n; i++) { double a = i * Tau / n, q = 1 + .12 * Math.Sin(a * 3 + k), px = x + Math.Cos(a) * l * q, pz = z + Math.Sin(a) * w * q; Air.Vertex(px, .05 + k * .001, pz, 0, 1, 0, ground(px, pz)); }
                        for (int i = 0; i < n; i++) Air.Tri(mid, mid + 1 + (i + 1) % n, mid + 1 + i);
                    }
                });
            }
            for (int g = 0; g < f.Rings.Length; g++) // the land that falls away, ring by ring, arc by arc
            {
                var ring = f.Rings[g]; for (int k = 0; k < Field.CrN; k++)
                {
                    double a0 = ring.off + k * Tau / Field.CrN, a1 = a0 + Tau / Field.CrN, mid = (a0 + a1) / 2, rm = (ring.r0 + ring.r1) / 2, cx = Math.Cos(mid) * rm, cz = Math.Sin(mid) * rm, at = ring.t + k * Field.CrStep; var p = Put("arc", Sector(ring.r0 + .03, ring.r1 - .03, a0 + .004, a1 - .004, cx, cz, g * 7 + k), cx, 0, cz); int id = g * 6 + k; bool fell = false, wet = false;
                    moves.Add((b, t) =>
                    {
                        double left = at - t; p.Shown = true; p.At(cx, 0, cz); p.Tilt = p.Roll = 0; if (t < 0 || left > 2.5) { fell = wet = false; return; }
                        if (left > 0) { double s = .03 * (1 - left / 2.5); p.X += s * Math.Sin(now * 47 + id); p.Z += s * Math.Cos(now * 41 + id); p.Y = -s * 2; if (dt > 0 && H((int)(now * 60), id) < .25) { double a = a0 + (a1 - a0) * H((int)(now * 60), id + 9), r = H((int)(now * 60), id + 5) < .5 ? ring.r0 : ring.r1; Fx?.Smoke(Math.Cos(a) * r, .05, Math.Sin(a) * r, 0, .8, 0, .6, .12, .3, Fx.Dust, Fx.Dust); } return; }
                        if (!fell) { fell = true; Fx?.Shock(.3); for (int i = 0; i < 9; i++) { double a = a0 + (a1 - a0) * (i + .6 * H(i, id)) / 8.6; if (i % 2 == 0) Fx?.Clods(Math.Cos(a) * ring.r0, Math.Sin(a) * ring.r0, 1, .7, .16, look.Cliff); Fx?.Smoke(Math.Cos(a) * ring.r0, 0, Math.Sin(a) * ring.r0, Math.Cos(a) * .8, .5 + H(i, id + 1), Math.Sin(a) * .8, 1 + .5 * H(i, id + 2), .4, .95, Fx.Dust, Fx.Dust, 0, 1.5); } }
                        double q = -left; p.Y = -.5 * 13 * q * q; if (!wet && p.Y < Battle.WaterY + .5) { wet = true; if (Fx != null) { Fx.Wave(cx, Battle.WaterY + .06, cz, 1, 5.5, 1.1, 0xffffff, 0xbfe6f2); for (int i = 0; i < 12; i++) { double a = i * Tau / 12, v = 1.6 + 1.4 * H(i, id); Fx.Smoke(cx + Math.Cos(a) * 1.8, Battle.WaterY + .3, cz + Math.Sin(a) * 1.8, Math.Cos(a) * v, 3 + 4 * H(i, id + 1), Math.Sin(a) * v, .9 + .5 * H(i, id + 2), .5, 1.1, 0xffffff, 0xd6f0f8, 6, .6); } } } double lean = Math.Min(.7, q * .5); p.Roll = -lean * Math.Cos(mid); p.Tilt = lean * Math.Sin(mid); if (p.Y < -17) p.Shown = false;
                    });
                }
            }
            for (int i = 0; i < f.Pads.Length; i++)
            {
                var q = f.Pads[i]; Patch(q.X, q.Z, q.R + .2, Dim(.72), .8, .02, .04); var p = Put("pad" + i % 3, q.X, 0, q.Z, i * 1.3, q.R / 2); double sq = 0;
                moves.Add((b, t) =>
                {
                    if (b != null) foreach (var u in b.Fighters) if (!u.Dead && u.Arc != null && u.Y > .02 && u.Y < 1.6 && sq < .55 && (u.X - q.X) * (u.X - q.X) + (u.Z - q.Z) * (u.Z - q.Z) < q.R * q.R * 1.2) { sq = 1; Fx?.Wave(q.X, .3, q.Z, q.R * .8, q.R * 1.5, .35, 0xffffff, 0xf4e0d0); }
                    sq = Math.Max(0, sq - dt * 2.2); double k = Math.Sin(sq * Math.PI * 2.5) * sq, s = q.R / 2, br = 1 + .015 * Math.Sin(now * 1.8 + q.X); p.SX = p.SZ = s * (1 + k * .12) / br; p.SY = s * (1 - k * .4) * br;
                });
            }
            foreach (var k in f.Kegs)
            {
                var ks = new Part[3]; int i = Array.IndexOf(f.Kegs, k); for (int j = 0; j < 3; j++) { double a = j * 2.094 + i * .9 + .5; ks[j] = Put("keg", k.x + Math.Cos(a) * .5, 0, k.z + Math.Sin(a) * .5, i * 1.9 + j * 2.3); } bool was = false; var bits = Put("staves", Named("staves", () => { var s = new Shape(); for (int q = 0; q < 11; q++) { double a = q * 2.4, d = .9 + 1.5 * H(q, 5); s.Box(Math.Cos(a) * d, .045, Math.Sin(a) * d, .2 + .26 * H(q, 6), .05, .11, q % 3 == 0 ? 0x2a211c : q % 3 == 1 ? 0x5a3c26 : 0x7d5232, H(q, 7) * 6, .25 * (H(q, 8) - .5)); } return s; }), k.x, 0, k.z, i, 1, 0xffffff, null, false); // what is left of the kegs
                moves.Add((b, t) =>
                {
                    bool lit = false, gone = false; if (b != null) foreach (var s in b.KegStacks) if (s.x == k.x && s.z == k.z) { lit = s.lit; gone = s.gone; } bits.Shown = gone; if (gone) Fx?.Char(k.x, k.z, 2.3, .92);
                    for (int j = 0; j < 3; j++) { ks[j].Shown = !gone; ks[j].Size(lit ? 1 + .07 * Math.Sin(now * 40) : 1); ks[j].Tilt = lit ? .06 * Math.Sin(now * 31 + j) : 0; if (lit && !gone) { double a = now * 50 + j * 2; Blob(ks[j].X + .12 * Math.Cos(a), 1.2 + .1 * Math.Sin(a * 1.3), ks[j].Z + .12 * Math.Sin(a), .11, 0xffe070, 2); Streak(ks[j].X, 1.2, ks[j].Z, Math.Cos(a), 1, Math.Sin(a), .28, .03, 0xffa030, 2); } }
                    if (gone && !was) Fx?.Blast(k.x, .2, k.z, Field.KegR * .85, 0xffb02e, 0x6a625a, true); was = gone;
                });
            }
            for (int i = 0; i < f.Traps.Length; i++)
            {
                int n = i; var q = f.Traps[i]; var cov = Put("pitcover", q.x, 0, q.z, i * 1.3, 1, 0xffffff, null, false); var hole = Put("pithole", q.x, 0, q.z, i * 1.3, 1, 0xffffff, null, false); var earth = Put("pitfill", q.x, 0, q.z, i * 2.1, 1, 0xffffff, null, false); bool was = false; double age = 0;
                moves.Add((b, t) => { bool open = b != null && b.PitCovers.ElementAt(n).open; cov.Shown = !open; hole.Shown = open; if (open && !was) { Fx?.Puff(q.x, .2, q.z, 8, 1.7, .2, 0xd9b45a, 1.4); Fx?.Wave(q.x, .08, q.z, .6, 1.9, .4, 0xd9b45a, 0x8a6a42); } was = open;
                    double old = age; age = open ? age + dt : 0; double k = Math.Max(0, Math.Min(1, (age - .6) / .7)); earth.Shown = k > 0; earth.Y = -.45 * (1 - k) * (1 - k); if (old <= .6 && k > 0) { Fx?.Puff(q.x, .1, q.z, 7, 1.1, .2, 0x7a5a3a, .8); for (int j = 0; j < 6; j++) { double a = j * 1.05 + n; Fx?.Smoke(q.x + Math.Cos(a) * .9, .1, q.z + Math.Sin(a) * .9, -Math.Cos(a) * .6, .5, -Math.Sin(a) * .6, .8, .12, .3, 0x7a5a3a, 0x9a7c56); } } }); // the walls cave in after him, and the hole is a scar of loose earth that can be walked on
            }
            for (int i = 0; i < f.Crys.Length; i++)
            {
                int n = i; var q = f.Crys[i]; Patch(q.x, q.z, .5, Look.Mix(Dim(1), 0xffe27a, .55), 1.1, .02, .06); Set("crysrock", q.x, q.z, i * 1.3, 1.2); var gem = Put("crysgem", q.x, 1.3, q.z, 0, 1.25, 0xffffff, null, false); Fighter had = null;
                moves.Add((b, t) =>
                {
                    var by = b == null ? null : b.Crystals.ElementAt(n).by; gem.Yaw = i * 1.3 + now * .9; if (by == null) { gem.Shown = true; gem.Size(1.25); gem.At(q.x, 1.35 + Math.Sin(now * 2 + n) * .1, q.z); for (int k = 0; k < 4; k++) { double u = Frac(now * .4 + H(k, n)), a = H(k, n + 5) * 6 + now; Blob(q.x + Math.Cos(a) * .6, .4 + u * 1.8, q.z + Math.Sin(a) * .6, .055 * Math.Sin(u * Math.PI), 0xfff2a0, 2); } }
                    else { gem.Shown = !by.Dead && !by.Removed && !by.Under && by.Inside == null; gem.Size(.42); gem.At(by.X, by.Y + Fighter.HeadH(by) * 1.2 + .45 + .05 * Math.Sin(now * 3), by.Z); gem.Yaw = now * 2.2; if (had == null) { Fx?.Spark(q.x, 1.4, q.z, 1.2, 0xffffff, 0xffd84a); Fx?.Pulse(q.x, .1, q.z, .4, 2.2, .5, 0xffe27a, 0xffd84a); } }
                    had = by;
                });
            }
            for (int i = 0; i < f.Towers.Length; i++)
            {
                int n = i; var q = f.Towers[i]; double back = q.team == 0 ? Math.PI : 0; Patch(q.x, q.z, 1.4, Look.Mix(Dim(.8), 0x9a9184, .45), .9, .02, .05); Set("tower" + q.team, q.x, q.z, back); Hoop(q.x, q.z, Field.WtR, .1, 44, Side(q.team)); var bow = Put("bow", q.x, 3.5, q.z, back); var bolt = Put("bolt", 0, 0, 0, 0, 1, 0xffffff, null, false); double yaw = back;
                moves.Add((b, t) =>
                {
                    bolt.Shown = false; if (b == null) { bow.Yaw = yaw = back; return; } var s = b.FieldTowers.ElementAt(n); if (s.last == null) return; double tx = s.last.X, tz = s.last.Z, ty = s.last.Y + .9, want = Math.Atan2(tx - q.x, tz - q.z), d = Math.IEEERemainder(want - yaw, Tau); yaw += d * Math.Min(1, dt * 14); bow.Yaw = yaw;
                    double e = (t - s.at) / .2; if (e >= 0 && e < 1) { double sx = q.x + Math.Sin(want) * .7, sz = q.z + Math.Cos(want) * .7; bolt.Shown = true; bolt.At(sx + (tx - sx) * e, 3.6 + (ty - 3.6) * e, sz + (tz - sz) * e); bolt.Yaw = want; bolt.Tilt = Math.Atan2(3.6 - ty, Math.Sqrt((tx - sx) * (tx - sx) + (tz - sz) * (tz - sz))); }
                });
            }
            if (f.Spires) { int i = 0; foreach (var (x, z) in Field.SpP) { Patch(x, z, 1, Look.Mix(Dim(.85), look.Layer(0xb8693c), .5), .9, .02, .06); Set("spire" + i % 4, x, z, i * 1.37, 1, .92 + .2 * H(i)); i++; } }
            if (f.Hives) for (int i = 0; i < Field.HvP.Length; i++)
                {
                    int n = i; var (x, z) = Field.HvP[i]; Patch(x, z, .8, Look.Mix(Dim(.8), 0xc9a24a, .35), .9, .02, .05); Set("hive", x, z, .25 - i * .25); var hoop = Hoop(x, z, Field.HvR, .14, 26, 0xffd23f);
                    moves.Add((b, t) =>
                    {
                        bool mad = b != null && b.HiveSwarming(n); double hot = b == null ? 0 : b.HiveAnger(n); hoop.Tint = mad ? 0xe8402a : hot > .66 ? 0xff8a2a : hot > .33 ? 0xffb035 : 0xffd23f; int bees = mad ? 34 : 6 + (int)(hot * 8); double wide = mad ? Field.HvR : 1.15;
                        for (int j = 0; j < bees; j++)
                        {
                            double r = wide * (mad ? .15 + .85 * Frac(j * .37) : .75 + .25 * Frac(j * .37)), y = mad ? .4 + 1.6 * Frac(j * .61) : 1.2 + .8 * Frac(j * .61); Sketch.Bee(Air, now, x, y, z, r, j, 1);
                        }
                    });
                }
            if (f.Cages) for (int i = 0; i < Field.CgP.Length; i++)
                {
                    int n = i; var (x, z) = Field.CgP[i]; Patch(x, z, 1.5, Look.Mix(Dim(.8), 0x8a6a4a, .45), .9, .02, .05); Set("cage", x, z); var gate = Put("gate", x, 0, z); var open = Put("gateopen", x, 0, z); var hoop = Hoop(x, z, Field.CgR, .14, 0, Pale); int was = -1;
                    moves.Add((b, t) =>
                    {
                        int own = b == null ? -1 : b.CageOpen(n); var (tm, how) = b == null ? (-1, 0) : b.CageMeter(n); gate.Shown = own < 0; open.Shown = own >= 0; hoop.Tint = Side(tm); if (how > .02) Lights(x, z, Field.CgR, -Clamp(how), tm == 0 ? 0x4a86ff : 0xff5a45, 26, .13, own >= 0);
                        if (own >= 0 && was < 0) { Fx?.Puff(x, .2, z + 1.4, 7, 1.6, .18, Fx.Dust); Fx?.Spark(x + .5, 1, z + 1.1, .8, 0xffffff, 0xffd84a); } was = own;
                    });
                }
            if (f.Turn)
            {
                Patch(0, 0, 2.2, Look.Mix(Dim(.8), 0x8d8a84, .4), 1, .02, .04); Set("hub", 0, 0); Rut(9, .42, Look.Mix(Dim(.7), 0x8a6a48, .6)); Lay("turnarrows", 0, 0); var beam = Put("beam", 0, 0, 0); moves.Add((b, t) => beam.Yaw = -Field.VtAng(Math.Max(0, t)));
            }
            if (f.Hglass)
            {
                Patch(0, 0, Field.HgR - .1, Look.Mix(Dim(.92), 0xd8bc84, .5), .6, .012, .02); Paving(1.85, Field.HgR - .22, 5, Look.Mix(Dim(1), 0xf0dcae, .6)); Set("hourglass", 0, 0, .3); int ink = Look.Mix(Dim(.6), 0x6a5030, .4); Lay("clock", 0, 0, 0, 1, ink); var hand = Put("clockhand", 0, 0, 0, 0, 1, ink, null, false); moves.Add((b, t) => { hand.Yaw = -Tau * now / 60; for (int k = 0; k < 7; k++) Blob(0, 2.3 - Frac(now * 1.4 + k / 7.0) * .75, 0, .035, 0xe8ad4c); });
            }
            if (f.Portals) for (int i = 0; i < 2; i++)
                {
                    var (x, z) = Field.PtP[i]; Patch(x, z, 1.9, Look.Mix(Dim(.8), 0x6a4aa8, .4), .9, .02, .04); Set("portal", x, z); var swirl = Put("portalswirl", x, 0, z, 0, 1, 0xffffff, null, false); int id = i;
                    moves.Add((b, t) => { swirl.Yaw = -1.6 * now; for (int k = 0; k < 10; k++) { double u = Frac(now * .4 + H(k, id)), a = k * 2.4 + now * 1.5 + u * 3, r = Field.PtR * (1 - u * .7); Blob(x + Math.Cos(a) * r, .1 + u * 2, z + Math.Sin(a) * r, .09 * Math.Sin(u * Math.PI), k % 2 == 0 ? 0xe4d8ff : 0xb88cff, 2); } });
                }
            if (f.Cannon) for (int i = 0; i < Field.CnP.Length; i++)
                {
                    int n = i; var (x, z) = Field.CnP[i]; Set("gunfloor", x, z, x < 0 ? 0 : Math.PI); double rest = Math.Atan2(-z, -x); var gun = Put("gun", x, .14, z, -rest); var hoop = Hoop(x, z, Field.CnR, .14, 0, 0xb0aca4); double was = -9;
                    moves.Add((b, t) =>
                    {
                        gun.At(x, .14, z); if (b == null) { gun.Yaw = -rest; hoop.Tint = 0xb0aca4; was = -9; return; } var c = b.Cannons.ElementAt(n); hoop.Tint = c.own < 0 ? 0xb0aca4 : Side(c.own); double cos = Math.Cos(c.aim), sin = Math.Sin(c.aim), k = Math.Max(0, 1 - (t - c.fired) / .35), d = Math.IEEERemainder(-c.aim - gun.Yaw, Tau); gun.Yaw += d * Math.Min(1, dt * 10); gun.X -= cos * k * .4; gun.Z -= sin * k * .4;
                        if (c.fired > was && c.fired > 0) { double mx = x + cos * 1.8, mz = z + sin * 1.8; Fx?.Glare(mx + cos, mz + sin, 3.4, .3, 0xffe08a, 0xff8a30); Fx?.Spark(mx, 1.6, mz, .9, 0xfff6c0, 0xffb040); for (int j = 0; j < 9; j++) Fx?.Smoke(mx, 1.6, mz, cos * (1 + H(j) * 3) + (H(j, 1) - .5), .4 + H(j, 2), sin * (1 + H(j) * 3) + (H(j, 3) - .5), .7 + H(j, 4) * .5, .2, .5, 0xffffff, 0xcfcac2, -.5, 2.5); Fx?.Shock(.25); } was = c.fired;
                    });
                }
            if (f.Cannon)
            {
                var balls = Enumerable.Range(0, 4).Select(i => Put("ball", 0, 0, 0)).ToArray(); var fly = new List<(double x, double z)>();
                moves.Add((b, t) =>
                {
                    foreach (var q in balls) q.Shown = false; if (b == null) { fly.Clear(); return; } int i = 0; var on = new List<(double x, double z)>(); foreach (var q in b.CannonBalls) { if (i >= 4) break; double u = Clamp(q.k), l = Math.Sqrt((q.x - q.x0) * (q.x - q.x0) + (q.z - q.z0) * (q.z - q.z0)), h = 1.5 + l * .18; on.Add((q.x, q.z)); var p = balls[i++]; p.Shown = true; p.At(q.x0 + (q.x - q.x0) * u, 1.6 * (1 - u) + 4 * h * u * (1 - u), q.z0 + (q.z - q.z0) * u); Arc(Air, q.x, .06, q.z, Field.CnAoe - .16, Field.CnAoe, 0, Tau, 30, 0xff6a4a, 2); }
                    foreach (var q in fly) if (!on.Contains(q)) Fx?.Blast(q.x, .1, q.z, Field.CnAoe * .8, 0xffb02e, 0x7a7068, true); fly.Clear(); fly.AddRange(on);
                });
            }
            if (f.Rocks)
            {
                Set("ridge", 0, 0); foreach (double lane in new[] { -Field.RkL, 0, Field.RkL })
                {
                    double end = Math.Sqrt(25.5 * 25.5 - lane * lane) - .4; Strip(Field.RkX0, end, lane, 1.05, Look.Mix(0x8f8168, Dim(.9), .35), .7, .02); var wait = Put("boulder", -27, 4.85, lane); double z = lane;
                    moves.Add((b, t) => { double p = b == null ? 0 : b.BoulderComing(z), x = -27 + (Field.RkX0 + 27) * p * p; wait.At(x, Field.RkR + 3.6 * (1 - p * p), z); wait.Roll = -(x + 27) / Field.RkR; if (p > 0) { int col = Math.Sin(now * 14) > 0 ? 0xffb23a : 0xff7a2a; for (double q = -20; q < end - 1; q += 3) { Streak(q, .08, z - .55, 1, 0, .6, .75, .09, col, 2); Streak(q, .08, z + .55, 1, 0, -.6, .75, .09, col, 2); } } });
                }
                var roll = Enumerable.Range(0, 4).Select(i => Put("boulder", 0, 0, 0)).ToArray();
                moves.Add((b, t) =>
                {
                    int i = 0; if (b != null) foreach (var (x, z) in b.Boulders) { if (i >= 4) break; double over = Math.Max(0, x - Math.Sqrt(25.5 * 25.5 - z * z) + Field.RkR * .5); var p = roll[i++]; p.At(x, Field.RkR - over * over * .9, z); p.Roll = -(x - Field.RkX0) / Field.RkR; p.Shown = p.Y > Battle.WaterY - 1; if (dt > 0 && over == 0 && H((int)(now * 60), i) < .5) Fx?.Smoke(x - 1.1, .15, z + (H((int)(now * 60), 7) - .5) * 1.8, -1, .9, 0, .7, .22, .5, Fx.Dust, Fx.Dust, 0, 1.5); }
                    for (; i < 4; i++) roll[i].Shown = false;
                });
            }
            if (f.Draw)
            {
                Set("drawgates", 0, 0); double g = Field.DbGap; foreach (int side in new[] { 1, -1 })
                {
                    int s = side; var leaf = Put("leaf", 0, -.02, s * g, s > 0 ? 0 : Math.PI); var bell = Put("bell", 0, 3.45, s * (g + .35)); var chains = new[] { -1, 1 }.Select(x => (x, p: Put("chain", Named("chain", () => { var c = new Shape(); for (int k = 0; k < 14; k++) c.Box(0, (k + .5) / 14, 0, k % 2 == 0 ? .13 : .05, .085, k % 2 == 0 ? .05 : .13, 0x4a4850); return c; }), 0, 0, 0))).ToArray();
                    moves.Add((b, t) =>
                    {
                        double lift = t < 0 ? 1 : Field.DbLift(t), a = 1.25 * lift; leaf.Tilt = a; double reach = g - .15, ly = -.02 + reach * Math.Sin(a) + .1 * Math.Cos(a), lz = s * g - s * reach * Math.Cos(a);
                        foreach (var (x, p) in chains) { double tx = x * 2.5, ty = 3.15, tz = s * (g + .35), dx = tx - x * 2.4, dy = ty - ly, dz = tz - lz, l = Math.Sqrt(dx * dx + dy * dy + dz * dz); p.At(x * 2.4, ly, lz); p.SY = l; p.Tilt = Math.Acos(Math.Max(-1, Math.Min(1, dy / l))); p.Yaw = Math.Atan2(dx, dz); }
                        double ahead = t < 0 ? 0 : Field.DbLift(t + Field.DbWarn); bell.Tilt = t >= 0 && lift < .01 && ahead > .01 ? .5 * Math.Sin(now * 14 + s) : 0;
                    });
                }
            }
        }
        /// <summary>A piece of the falling land: turf on top, ragged rock below, in the space of (cx, cz).</summary>
        Shape Sector(double r0, double r1, double a0, double a1, double cx, double cz, int id)
        {
            var s = new Shape(); const int n = 20, m = 8; int rock = look.Cliff, soil = Look.Times(Look.Mix(look.Cliff, look.Grass, .4), .5); // neighbours break along the same crooked line, so the pieces fit
            double Along(double r, double a) => r < f.Circles[0].R + .1 ? 0 : .13 * Math.Sin(a * 23 + r) + .1 * Math.Sin(a * 41 - r * 2) + .06 * Math.Sin(a * 71 + r * 3);
            double Across(double a, double r) => (.17 * Math.Sin(r * 2.1 + a * 9) + .11 * Math.Sin(r * 5.3 - a * 5)) / r;
            double[] P(double u, double v, double y) // u along the arc, v across it, both 0..1
            {
                double r = r0 + (r1 - r0) * v + Along(r0, a0 + (a1 - a0) * u) * (1 - v) + Along(r1, a0 + (a1 - a0) * u) * v, a = a0 + (a1 - a0) * u + Across(a0, r) * (1 - u) + Across(Math.Abs(a1 - f.Rings[id / 7].off - Tau) < .02 ? f.Rings[id / 7].off + .004 : a1 + .008, r) * u; return new[] { Math.Cos(a) * r - cx, y, Math.Sin(a) * r - cz };
            }
            double wide = r1 - r0, span = (a1 - a0) * (r0 + r1) / 2; double Cut(int i, int all, double len) => i == 0 ? 0 : i == all ? 1 : i == 1 ? .1 / len : i == all - 1 ? 1 - .1 / len : (i - 1) / (double)(all - 2);
            for (int i = 0; i <= n; i++) for (int k = 0; k <= m; k++) { var p = P(Cut(i, n, span), Cut(k, m, wide), 0); bool rim = i == 0 || i == n || k == 0 || k == m; int col = ground(p[0] + cx, p[2] + cz); s.Vertex(p[0], rim ? -.075 : 0, p[2], 0, 1, 0, rim ? Look.Mix(col, soil, .7) : col, rim ? .7 : 1, Shape.Turf); }
            for (int i = 0; i < n; i++) for (int k = 0; k < m; k++) { int a = i * (m + 1) + k, b = a + m + 1; s.Tri(a, b, a + 1); s.Tri(a + 1, b, b + 1); }
            const int f1 = 12; var c = P(.5, .5, -1);
            void Wall(double[] a, double[] b, double[] a1_, double[] b1_, int col, double up, double low) { s.Facet(a, b, b1_, col, up, up, low, c[0], c[1], c[2]); s.Facet(a, b1_, a1_, col, up, low, low, c[0], c[1], c[2]); }
            for (int i = 0; i < f1; i++) foreach (double v in new[] { 0.0, 1.0 })
            {
                double u0 = i / (double)f1, u1 = (i + 1) / (double)f1, d0 = 1.6 + 1.7 * H(i + id * 13), d1 = 1.6 + 1.7 * H(i + 1 + id * 13); Wall(P(u0, v, -.07), P(u1, v, -.07), P(u0, v, -.4), P(u1, v, -.4), soil, .9, .8); Wall(P(u0, v, -.4), P(u1, v, -.4), P(u0, v + (.5 - v) * .5, -d0), P(u1, v + (.5 - v) * .5, -d1), Look.Times(rock, .88 + .2 * H(i, id)), .9, .45);
            }
            foreach (double u in new[] { 0.0, 1.0 }) for (int k = 0; k < 4; k++) { double v0 = k / 4.0, v1 = (k + 1) / 4.0; Wall(P(u, v0, -.07), P(u, v1, -.07), P(u, v0, -.4), P(u, v1, -.4), soil, .9, .8); Wall(P(u, v0, -.4), P(u, v1, -.4), P(u, v0, -2.2), P(u, v1, -2.2), Look.Times(rock, .95), .85, .5); }
            for (int i = 0; i < 16; i++) // tufts of the same grass as on the core
            {
                var p = P(.06 + .88 * H(i, id + 3), .12 + .76 * H(i, id + 4), 0); int g = ground(p[0] + cx, p[2] + cz), leaf = Scenery.Blade(look.Leaves[i % look.Leaves.Length], g, look.Id);
                for (int k = 0; k < 5; k++) { double q = (k + H(i, k + 20)) * Tau / 5, h = .24 + .26 * H(i, k + 30), w = .045, lean = .12 + .16 * H(i, k + 40), co = Math.Cos(q), si = Math.Sin(q); int foot = Look.Times(g, .8), tip = Look.Mix(leaf, 0xfff6c0, .2), v = s.Vertex(p[0] - si * w, 0, p[2] + co * w, 0, 1, 0, foot, .85, Shape.Turf); s.Vertex(p[0] + si * w, 0, p[2] - co * w, 0, 1, 0, foot, .85, Shape.Turf); s.Vertex(p[0] + co * lean * .35 - si * w * .7, h * .55, p[2] + si * lean * .35 + co * w * .7, 0, 1, 0, Look.Mix(foot, tip, .6), .95, Shape.Turf); s.Vertex(p[0] + co * lean, h, p[2] + si * lean, 0, 1, 0, tip, 1, Shape.Turf); s.Tri(v, v + 2, v + 1); s.Tri(v + 1, v + 2, v + 3); }
            }
            return s;
        }

        /* ---- the sky's doing ---- */
        void Weather()
        {
            foreach (var q in f.Quick)
            {
                Patch(q.X, q.Z, q.R, look.Mire(0xe2c284), .9, .02, .02, look.Mire(0xb48e54)); Bank(q.X, q.Z, q.R); var turn = Put("swirl", Named("swirl" + q.R, () => { var w = Swirl(q.R); w.Recolour(0, look.Mire); return w; }), q.X, .035, q.Z, 0, 1, 0xffffff, null, false); int id = (int)(q.X * 5 + q.Z); moves.Add((b, t) =>
                {
                    turn.Yaw = -now * .35 + id; if (b == null || dt <= 0) return; foreach (var u in b.Fighters) if (!u.Dead && !u.Removed && !u.Def.Has("fly") && u.Mass > 1.2 && u.Y < .2 && (u.X - q.X) * (u.X - q.X) + (u.Z - q.Z) * (u.Z - q.Z) < q.R * q.R && H((int)(now * 60), u.GetHashCode() & 255) < .08) Fx?.Smoke(u.X + (H((int)(now * 60), 1) - .5) * u.R * 2, .1, u.Z + (H((int)(now * 60), 2) - .5) * u.R * 2, 0, 1.2, 0, .5, .12, .3, look.Mire(0xe8c98a), look.Mire(0xf0dcb0), 3);
                });
            }
            if (f.Quick.Length > 2) { var a = f.Quick[0]; Set("wreck", a.X + 1.3, a.Z - 1.1, .4); a = f.Quick[1]; Set("ribs", a.X - 1.2, a.Z + .7, .4); a = f.Quick[2]; Set("ribs", a.X + 1, a.Z - .9, 2.2, .85); }
            if (f.Meteor)
            {
                foreach (var (x, z, r) in Craters) { Patch(x, z, r * 1.25, Look.Mix(Dim(.8), 0x5d5a86, .6), .8, .015, .05); Set("crater", x, z, R(0, 6), r); }
                var stars = Enumerable.Range(0, 3).Select(i => Put("star", 0, 0, 0, 0, 1, 0xffffff, null, false)).ToArray(); var due = new List<(double x, double z)>();
                moves.Add((b, t) =>
                {
                    foreach (var s in stars) s.Shown = false; if (b == null) { due.Clear(); return; } int i = 0; var on = new List<(double x, double z)>();
                    foreach (var s in b.StarsFalling)
                    {
                        if (i >= 3) break; double left = s.t - t, k = Clamp(left / Field.StarWarn), r = Field.StarR; on.Add((s.x, s.z)); double q = r * k; if (Fx != null) { Fx.Glow(s.x, s.z, r, .12, 0xffc23a, 1, 4, now); Fx.Glow(s.x, s.z, q, .1 + .08 * (1 - k), 0xffa040); Fx.Fan(s.x, s.z, 0, 0, r * .98, Math.PI, Look.Mix(0xff6a28, 0xffc050, k), .16 + .4 * (1 - k)); } else { Arc(Air, s.x, .07, s.z, r - .13, r + .05, 0, Tau, 36, 0xffc23a, 2); Arc(Air, s.x, .075, s.z, Math.Max(0, q - .16), q, 0, Tau, 30, 0xfff2b0, 2); } for (int a = 0; a < 4; a++) { double c = a * Tau / 4 + now * 2; Streak(s.x + Math.Cos(c) * (r + .5), .08, s.z + Math.Sin(c) * (r + .5), Math.Cos(c), 0, Math.Sin(c), .3, .08, 0xffc23a, 2); }
                        var p = stars[i++]; if (left < .75) { p.Shown = true; double h = left * 26; p.At(s.x - h * .32, h + .4, s.z - h * .18); p.Roll = .31; p.Tilt = -.17; p.Yaw = 0; }
                    }
                    foreach (var q in due) if (!on.Contains(q)) { Fx?.Blast(q.x, .1, q.z, Field.StarR, 0xffd84a, 0x8a86b0, true); Fx?.Spark(q.x, .8, q.z, 1.6, 0xffffff, 0xffe066); } due.Clear(); due.AddRange(on);
                });
            }
            if (f.Twister) for (int i = 0; i < 2; i++)
                {
                    int n = i; var bits = Put("twistbits", 0, 0, 0, 0, 1, 0xffffff, null, false);
                    moves.Add((b, t) =>
                    {
                        var (x, z) = Field.TwPos(n, Math.Max(0, t)); bits.At(x, .3 + .25 * Math.Sin(now * 2.3), z); bits.Yaw = -now * 3.6; Fx?.Funnel(x, z, now, n, ground(x, z));
                    });
                }
            if (f.Blizzard)
            {
                moves.Add((b, t) =>
                {
                    double puff = .5 + .5 * Math.Sin(now * .9) * Math.Sin(now * .37 + 1); Gale = .3 + .3 * puff; if (Fx != null)
                    {
                        for (int k = 0; k < 320; k++) { double sp = .34 + .22 * H(k, 2), u = Frac(now * sp + H(k)), n = Math.Floor(now * sp + H(k)) % 997, x = -26 + 52 * u, z = -24 + 48 * H((int)n, k) + 7 * u, y = 13 * Frac(H((int)n, k + 7) - u * .5), far = .3 + .55 * H(k, 4); (x, z) = Fx.Near(x, z, 24); Fx.Streak(x, y, z, far, -far * .24, far * .3, .05 + .06 * H(k, 5), 0xffffff, 1.0 * Math.Min(1, 8 * Math.Min(u, 1 - u))); }
                        for (int k = 0; k < 28; k++) { double sp = .16 + .1 * H(k, 31), u = Frac(now * sp + H(k, 30)), n = Math.Floor(now * sp + H(k, 30)) % 997, x = -23 + 46 * u, z = -21 + 42 * H((int)n, k + 33) + 5 * u, thick = (.5 + .4 * puff) * Math.Min(1, 4 * Math.Min(u, 1 - u)); (x, z) = Fx.Near(x, z, 24); for (int i = 0; i < 3; i++) Fx.Streak(x - 2 + i * 1.1, .12 + .04 * i, z + (i - 1) * .3 + .2 * Math.Sin(now * 2.2 + k + i), 3.4, 0, .45, .16 + .12 * H(k + i, 35), 0xffffff, thick); } // the snow runs along the ground
                        for (int k = 0; k < 7; k++) { double q = now * (.07 + .03 * H(k, 41)) + H(k, 42), u = Frac(q), n = Math.Floor(q) % 97; Fx.Wisp(-26 + 52 * u, .8, -18 + 36 * H((int)n, k + 43) + 6 * u, 2.6 + 1.8 * H(k, 44), 0xf4f8fd, .2 * (.5 + puff) * Math.Min(1, 5 * Math.Min(u, 1 - u))); }
                    }
                    if (b != null) foreach (var u in b.Fighters) if (u.Cold && !u.Dead && !u.Removed && u.IceT <= 0) { double y = u.Y + Fighter.HeadH(u) * 1.15 + .4, s = .3 + .04 * Math.Sin(now * 6 + u.X); for (int k = 0; k < 3; k++) { double a = now * 1.5 + k * 1.047; Air.Box(u.X, y, u.Z, s * 2, .06, .08, k == 0 ? 0xd9f1ff : 0x8fd0ff, a, kind: 2); } }
                });
            }
            if (f.Storm)
            {
                for (int k = 0; k < 18; k++) { double a = R(0, Tau), d = R(3, 22), x = Math.Cos(a) * d, z = Math.Sin(a) * d; if (Math.Abs(z) > 2.6 && Math.Abs(z) < 15.5 && Math.Abs(x) < 12.6) continue; double s = R(.7, 1.5); Patch(x, z, s, Look.Times(ground(x, z), .75), .5, .012, .06); Pools.Add((Round(s * .9, x, z, .03, .75, 20), 0x6a86a4, false)); }
                moves.Add((b, t) =>
                {
                    Gale = .16 + .1 * Math.Sin(now * 1.7); Flash = 0;
                    if (Fx != null) for (int k = 0; k < 400; k++) { double sp = 1.5 + .5 * H(k, 2), u = Frac(now * sp + H(k)), n = Math.Floor(now * sp + H(k)) % 997, x = -24 + 48 * H((int)n, k), z = -24 + 48 * H((int)n, k + 300), y = 13 * (1 - u); if (y < .7) { if (k % 5 == 0) { double q = 1 - y / .7; (x, z) = Fx.Near(x, z, 28); Fx.Glow(x, z, .06 + .24 * q, .035, 0xe8f0fa, 1 - q); } continue; } (x, z) = Fx.Near(x, z, 23); Fx.Streak(x - y * .21, y, z, -.36, 1.7, 0, .022 + .014 * H(k, 3), 0xdce8f8, .75); }
                    if (b == null) return; var next = b.LightningNext; if (next != null && !next.Dead) { double r = next.R + .45, q = now * 9; if (Fx != null) { Fx.Glow(next.X, next.Z, r + .06, .1, 0xffe066, 1, 3, now * 2); Fx.Shine(next.X, next.Z, r + 1, 0xffec90, .45); } else Arc(Air, next.X, .07, next.Z, r, r + .13, 0, Tau, 26, 0xffe066, 2); for (int k = 0; k < 3; k++) { double a = q + k * 2.1; Bolt(next.X + Math.Cos(a) * r, .3, next.Z + Math.Sin(a) * r, next.X + Math.Cos(a + 1) * r * .7, Fighter.HeadH(next) * 1.1, next.Z + Math.Sin(a + 1) * r * .7, 4, .25, .03, (int)(now * 18) + k); } }
                    var (hit, at) = b.LightningLast; double e = t - at; if (hit == null || e < 0 || e > .34) return; Fx?.Shine(hit.X, hit.Z, 5, 0xe4f0ff, .95 * (1 - e / .34)); Flash = (1 - e / .34) * (e > .08 && e < .14 ? .3 : 1); double top = hit.Y + Fighter.HeadH(hit); int seed = (int)(at * 100); Bolt(hit.X + 2.2, top + 17, hit.Z - 4, hit.X, top, hit.Z, 10, 1.3, .17 * (1 - e / .34) + .03, seed); Bolt(hit.X + 1.4, top + 10, hit.Z - 2.3, hit.X - 3, top + 4, hit.Z - 3.4, 5, .8, .08 * (1 - e / .34) + .02, seed + 3); if (e < dt * 1.5) { Fx?.Spark(hit.X, top, hit.Z, 1.4, 0xffffff, 0xfff0a0); Fx?.Pulse(hit.X, .08, hit.Z, .4, hit.R + 2.4, .45, 0xffffff, 0x9fc4ff); Fx?.Shock(.45); }
                });
            }
            foreach (var p in f.Poppies) // red poppies as far as the patch goes, on deeper green
            {
                Patch(p.X, p.Z, p.R, Dim(.78), .8, .02, .04); Flat.Add(Kit("poppies"), p.X, 0, p.Z, R(0, 6), p.R / 4.5, 1, 4.5 / p.R); int id = (int)(p.X * 3 + p.Z * 7);
                moves.Add((b, t) => { for (int k = 0; k < 12; k++) { double u = Frac(now * .2 + H(k, id)), a = H(k, id + 1) * 6, r = p.R * Math.Sqrt(H(k, id + 2)); Blob(p.X + Math.Cos(a) * r + Math.Sin(now * .9 + k) * .4, .5 + u * 1.6, p.Z + Math.Sin(a) * r, .055 * Math.Sin(u * Math.PI), 0xffeeb0, 2); } });
            }
        }
        /// <summary>A gust one can see: a long soft line that rides up and down, some with a curl at the end.</summary>
        void Gust(double x, double y, double z, double dir, double far, double w, double thick, bool curl, int id)
        {
            for (int i = 0; i < 8; i++) { double u = i / 7.0; Fx.Via(x - dir * far * (1 - u), y + .3 * Math.Sin(u * 5 + id + now * 1.5), z + .25 * Math.Sin(u * 3 + id)); }
            if (curl) { double y0 = y + .3 * Math.Sin(5 + id + now * 1.5), z0 = z + .25 * Math.Sin(3 + id); for (int i = 1; i < 9; i++) { double a = i * .62, r = .42 * (1 - i * .075); Fx.Via(x + dir * Math.Sin(a) * r, y0 + .42 - Math.Cos(a) * r - .0 * i, z0); } }
            Fx.End(w, 0xffffff, thick, true);
        }
        void Bolt(double x0, double y0, double z0, double x1, double y1, double z1, int n, double wild, double w, int seed) { if (Fx != null) Fx.Bolt(x0, y0, z0, x1, y1, z1, w, 0x9fc4ff, Math.Min(1, .25 + w * 9), seed, n > 6 ? 5 : n > 4 ? 2 : 0); else Sketch.Bolt(Air, x0, y0, z0, x1, y1, z1, n, wild, w, 0xfffbe0, seed); }

        /* ---- the living and the dead ---- */
        void Beasts()
        {
            if (f.Flytrap) for (int i = 0; i < Field.FtP.Length; i++)
                {
                    int n = i; var (x, z) = Field.FtP[i]; Patch(x, z, 1, Look.Mix(Dim(.7), 0x6b5a3a, .5), 1, .02, .05); Set("trapplant", x, z, i); Lay("trapring", x, z); var head = Put("head", new Shape(), x, 2.2, z, 0, 1.45); var up = Put("trapup", -.3, 0, 0, 0, 1, 0xffffff, head); var low = Put("traplow", -.3, 0, 0, 0, 1, 0xffffff, head); double open = .6, bend = 0, lunge = 0, yaw = -Math.PI / 2; bool was = false;
                    moves.Add((b, t) =>
                    {
                        var (shut, face) = b == null ? (false, 0) : b.FlytrapState(n); bool full = b != null && b.FlytrapHolds(n); double want = full ? .34 + .1 * Math.Abs(Math.Sin(now * 9)) : shut ? .04 + .05 * Math.Abs(Math.Sin(now * 5)) : .62 + .06 * Math.Sin(now * 2 + n), way = shut ? face : Math.PI / 2 + 1.2 * Math.Sin(now * .5 + n * 2); open += (want - open) * Math.Min(1, dt * (shut ? 18 : 4)); yaw += Math.IEEERemainder(-way - yaw, Tau) * Math.Min(1, dt * 9); lunge = shut && !was ? .35 : lunge - dt; bend += ((full || lunge > 0 ? 1 : 0) - bend) * Math.Min(1, dt * (full || lunge > 0 ? 12 : 5)); // it chews what it got with its head up, out of the others' way
                        head.Yaw = yaw; head.At(x + Math.Cos(way) * .6 * bend, 2.2 - 1.05 * bend, z + Math.Sin(way) * .6 * bend); up.Roll = open; low.Roll = -open * (full ? .55 : .35); if (shut && !was) Fx?.Puff(head.X, 1.2, head.Z, 5, 1.2, .14, 0x8fd14f); was = shut;
                    });
                }
            if (f.Quake)
            {
                foreach (var (x, z, a, n) in Cracks) Fissure(x, z, a, n, n > 20 ? .3 : .22); double was = -9;
                moves.Add((b, t) =>
                {
                    if (b == null) { was = -9; return; } double at = b.QuakeAt, next = at < 0 ? Field.QkOff + Field.QkWarn : at + Field.QkCd; if (dt > 0 && next - t < Field.QkWarn && next > t) { double a = H((int)(now * 60)) * 6.28, r = 22 * Math.Sqrt(H((int)(now * 60), 1)); Fx?.Smoke(Math.Cos(a) * r, .05, Math.Sin(a) * r, 0, .7, 0, .5, .1, .24, Fx.Dust, Fx.Dust); Fx?.Shock(.12); }
                    if (at > was && at > 0) { Fx?.Shock(1); for (int k = 0; k < 90; k++) { double a = k * 2.4, r = 21 * Math.Sqrt((k + .5) / 90); Fx?.Smoke(Math.Cos(a) * r, .05, Math.Sin(a) * r, (H(k) - .5) * 1.5, 1.6 + 1.6 * H(k, 1), (H(k, 2) - .5) * 1.5, .9, .12, .32, Fx.Dust, Fx.Dust, 0, 1.6); } } was = at;
                });
            }
            if (f.Grave)
            {
                Set("graves", 0, 0); moves.Add((b, t) =>
                {
                    for (int k = 0; k < 14; k++) { double u = Frac(now * .12 + H(k)), n = Math.Floor(now * .12 + H(k)), x = -20 + 40 * H((int)n, k), z = (H((int)n, k + 20) - .5) * 6; Blob(x + Math.Sin(now + k) * .5, .3 + u * 1.5, z + Math.Cos(now * .8 + k) * .4, .075 * Math.Sin(u * Math.PI), 0x9dffcf, 2); }
                    if (b != null) foreach (var c in b.Fighters) if (c.Dead && Battle.Stirs(c)) { double k = Clamp((c.DeadT - .2) / (Field.GvT - .2)), r = .3 + .7 * k; if (Fx != null) { Fx.Glow(c.X, c.Z, r, .09, 0x7dffc0, 1, 3, now); Fx.Shine(c.X, c.Z, r + .5, 0x7dffc0, .5 * k); } else Arc(Air, c.X, .05, c.Z, r - .12, r, 0, Tau, 24, 0x7dffc0, 2); for (int i = 0; i < 5; i++) { double u = Frac(now * 1.2 + H(i)), a = i * 1.26 + now * 2; Blob(c.X + Math.Cos(a) * r * .8, u * 1.3, c.Z + Math.Sin(a) * r * .8, .1 * k * (1 - u), 0xb0ffd8, 2); } }
                });
            }
            if (f.Lair) Dragon();
        }
        void Dragon()
        {
            Patch(0, 0, 3.4, Look.Mix(Dim(.6), 0x4a3a2c, .7), 2.6, .02, .06, 0x3a2e26); Set("lair", 0, 0); var hoop = Hoop(0, 0, Field.DrR, .16, 40, 0xff8a4a); var body = Put("drbody", 0, .92, 0, Math.PI / 2, 1.35); var neck = Put("drneck", 0, .85, 1.05, 0, 1, 0xffffff, body); var head = Put("drhead", 0, .02, 1.42, 0, 1, 0xffffff, neck); var eyes = Put("dreyes", 0, 0, 0, 0, 1, 0xffffff, head, false); var jaw = Put("drjaw", 0, -.13, .22, 0, 1, 0xffffff, head);
            var wing = new[] { 1, -1 }.Select(s => (s, p: Put("drwing", .5 * s, 1, .4, 0, 1, 0xffffff, body))).ToArray(); double span = Math.Acos(Field.DrCone), yaw = Math.PI / 2, nk = .5, hd = -.42, jw = 0, wg = 0, wound = 0; bool burned = false;
            moves.Add((b, t) =>
            {
                var (awake, fx, fz, wind) = b == null ? (false, 1, 0, false) : b.Dragon; double since = b == null ? 99 : t - b.DragonFireAt; bool fire = since >= 0 && since < .55;
                double wy = Math.PI / 2, wn = .5, wh = -.42, wj = 0, ww = 0; if (awake || fire) { wy = Math.Atan2(fx, fz); wn = -.5; wh = .45; ww = .3; if (wind) { wn = -.8; wh = .35; wj = .25; ww = .8; } if (fire) { wn = -.05; wh = .35; wj = .6; ww = 1; } }
                double k = Math.Min(1, dt * (fire ? 14 : 5)); yaw += Math.IEEERemainder(wy - yaw, Tau) * Math.Min(1, dt * 4); nk += (wn - nk) * k; hd += (wh - hd) * k; jw += (wj - jw) * k; wg += (ww - wg) * Math.Min(1, dt * 4); double breath = awake ? 0 : .02 * Math.Sin(now * 1.4);
                body.Yaw = yaw; body.SY = 1.35 * (1 + breath); neck.Tilt = nk + breath; head.Tilt = hd; jaw.Tilt = jw; eyes.Shown = awake; foreach (var (s, p) in wing) { p.SX = s * (.32 + .68 * wg); p.Roll = s * (.2 + .25 * wg + (awake ? .06 * Math.Sin(now * 3) : 0)); p.Yaw = s * .5 * (1 - wg); }
                hoop.Tint = awake ? Math.Sin(now * 8) > 0 ? 0xff6a2a : 0xff9a4a : 0xe8b48a; wound = wind ? wound + dt : 0;
                double reach = 1.35 * (1.05 + Math.Cos(nk) * 1.42 + .85), hx = Math.Sin(yaw) * reach, hz = Math.Cos(yaw) * reach, hy = .92 + 1.35 * (.85 - Math.Sin(nk) * 1.42);
                if (!awake && !fire) { for (int i = 0; i < 3; i++) { double u = Frac(now * .4 + i / 3.0), s = (.1 + u * .17) * Math.Min(1, (1 - u) * 4), x = hx + u * .5 + Math.Sin(u * 6 + i) * .15, y = hy + .6 + u * 1.7; foreach (var (dx, dy, w, r) in new[] { (0, 1, 1.0, 0.0), (0, -1, 1.0, 0.0), (0, 0, 1.3, .8) }) Air.Box(x + dx * s, y + dy * s, hz + u * .2, s * 2 * w, s * .4, .05, 0xffffff, 0, 0, r, 1, 1, 2); } Wisp(hx, hy, hz, 2, .9, .1, 2.4, 0x9a9188, 0xc9c2ba, 11); }
                else if (wind && dt > 0) for (int i = 0; i < 2; i++) Fx?.Tongue(hx + (H((int)(now * 60), i) - .5) * .4, hy, hz + (H((int)(now * 60), i + 2) - .5) * .4, 0, .8, 0, .3, .1, .04, 0xffc24a, 0xff7a1a);
                (double x, double z) To(double a, double d) => ((fx * Math.Cos(a) - fz * Math.Sin(a)) * d, (fx * Math.Sin(a) + fz * Math.Cos(a)) * d); const double near = 2.3;
                if (wind) // where he is about to breathe the ground glows, brighter and brighter, and begins to smoulder
                {
                    double k1 = Clamp(wound / Field.DrWind), beat = .75 + .25 * Math.Sin(now * (9 + 9 * k1)), mid = Math.Atan2(fz, fx); Fx?.Fan(0, 0, mid, near, Field.DrR, span, 0xff6a1a, (.35 + .45 * k1) * beat); double rim = (.4 + .5 * k1) * beat;
                    if (Fx == null) Arc(Air, 0, .06, 0, Field.DrR - .09, Field.DrR, mid - span, span * 2, 18, 0xffa040, 2); else for (int i = 0; i < 14; i++) { double a0 = mid - span + span * 2 * i / 14, a1 = a0 + span * 2 / 14; Fx.Ray(Math.Cos(a0) * Field.DrR, Math.Sin(a0) * Field.DrR, Math.Cos(a1) * Field.DrR, Math.Sin(a1) * Field.DrR, .16, 0xffa040, rim); }
                    foreach (int e in new[] { -1, 1 }) { var (ex, ez) = To(e * span, 1); if (Fx != null) Fx.Ray(ex * near, ez * near, ex * Field.DrR, ez * Field.DrR, .16, 0xffa040, rim); else Streak(ex * (near + Field.DrR) / 2, .06, ez * (near + Field.DrR) / 2, ex, 0, ez, (Field.DrR - near) / 2, .045, 0xffa040, 2); }
                    for (int i = 0; i < 18; i++) { double up = Clamp(k1 * 1.5 - .5 * H(i, 60)); if (up < .05) continue; var (x, z) = To((H(i, 61) * 2 - 1) * span * .9, near + (Field.DrR - near) * Math.Sqrt(H(i, 62))); Tongue(x, -.03, z, .08 * up, .36 * up * (.7 + .6 * H(i, 63)), 0xf0481a, 0xffd05a, i * 2.3); }
                }
                if (since >= 0 && since < 1.1) for (int i = 0; i < 130; i++) // the jet: every puff goes its own way from the jaws, swells, reddens and is gone
                {
                    double born = .5 * (i + H(i, 70)) / 130, u = (since - born) / (.4 + .2 * H(i, 71)); if (u <= 0 || u >= 1) continue; double a = (H(i, 72) * 2 - 1) * span * (.35 + .65 * u), d = near + (Field.DrR + .5 - near) * (1 - (1 - u) * (1 - u)) * (.75 + .3 * H(i, 73)); var (x, z) = To(a, d); var (ox, oz) = To(0, near * .72);
                    double w = Math.Min(1, u * 3), y = hy * (1 - u) * (1 - u) + .25 + .9 * u * u * H(i, 74) + .3 * (H(i, 75) - .5), r = (.08 + .2 * u) * Math.Min(1, (1 - u) * 2.2) * (.45 + 1.1 * H(i, 76) * H(i, 76)), curl = (H(i, 77) - .5) * 1.5 * u + .3 * Math.Sin(now * 9 + i) * u; x = ox + (x - ox) * w; z = oz + (z - oz) * w; double l = Math.Sqrt(x * x + z * z) + 1e-6, rise = .1 + 2.6 * u * u * H(i, 78), m = Math.Sqrt(1 + rise * rise), ux = (x * Math.Cos(curl) - z * Math.Sin(curl)) / l / m, uz = (x * Math.Sin(curl) + z * Math.Cos(curl)) / l / m;
                    if (Fx != null) Fx.Blaze(now * 1.8, x, y, z, r, r * (5 - 1.4 * u), Look.Mix(0xff7a1e, 0xa82a14, u), Look.Mix(0xffe88a, 0xff9a2a, u), i * 1.7, ux, rise / m, uz);
                    else Effects.Comet(Air, x, y, z, ux, rise / m, uz, r, r * (4.6 - 1.4 * u), r * 1.1 * Math.Sin(now * 13 + i), i, Look.Mix(0xffffe0, 0xffc040, u), Look.Mix(0xffe88a, 0xff9a2a, u), Look.Mix(0xffb030, 0xe8501a, u), Look.Mix(0xff7a1e, 0xa82a14, u), 2); if (i % 2 == 0) Fx?.Wisp(x, y, z, .16 + .62 * u, Look.Mix(0xffe27a, 0xf0561a, u * 1.3), .75 * Math.Min(1, (1 - u) * 1.8)); else if (i % 6 == 1 && u > .4) Fx?.Wisp(x, y + .8, z, .6, 0x5c4c44, .5 * (1 - u));
                }
                if (since >= .15 && since < 7) Fx?.Fan(0, 0, Math.Atan2(fz, fx), near - .5, Field.DrR + .3, span * 1.08, 0x2a1f1a, .8 * Clamp((since - .15) * 5) * Clamp((7 - since) / 3), true);
                if (since >= .15 && since < 2.7) for (int i = 0; i < 15; i++) // and the ground burns for a while where it passed
                {
                    double d = near + (Field.DrR - near) * ((i % 5) + .5) / 5, a = span * .72 * (i / 5 - 1), up = Clamp((since - .15) * 5) * Clamp((2.6 - since) / 1.6); var (x, z) = To(a + .08 * (H(i, 80) - .5), d);
                    if (up > .03) for (int j = 0; j < 3; j++) Tongue(x + (H(i, j + 81) - .5) * 1.1, -.1 * up, z + (H(i, j + 85) - .5) * 1.1, (.1 + .13 * H(i, j + 89)) * up, (.3 + .8 * H(i, j + 93)) * up, 0xf0481a, 0xffe06a, i * 3 + j);
                }
                if (fire && !burned) Fx?.Shock(.5); burned = fire;
            });
        }
    }
}
