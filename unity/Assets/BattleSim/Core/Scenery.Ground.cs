using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>What lies on the ground of a look: rippled sand, glowing cracks, snowdrifts, puddles and ice with soft edges.</summary>
    public sealed partial class Scenery
    {
        /// <summary>Which way the wind has always blown here: ripples and drifts lie across it.</summary>
        const double Wind = .55;
        /// <summary>The snow a blizzard lays on the ground (BsSnowed in LowPolyLook.hlsl paints it there).</summary>
        const int Snow = 0xd2e1f3;

        void Lie(Circle c, double area)
        {
            (double x, double z) Spot(double rim) { double a = Rnd(0, 6.2832), r = Math.Sqrt(Rnd()) * Math.Max(0, c.R - rim); return (c.X + Math.Cos(a) * r, c.Z + Math.Sin(a) * r); }
            if (f.Blizzard) for (int i = 0; i < 22; i++) { var (x, z) = Spot(3); if (Math.Abs(z) > 14 || Math.Abs(z) < 2 || Math.Abs(x) > 11) Drift(x, z, Rnd(1.8, 2.8)); } // high drifts where nobody is placed
            if (look.Id == "desert" && !f.Blizzard) { for (int i = 0; i < 28 * area + 1; i++) { var (x, z) = Spot(2); Ripples(x, z); } return; }
            if (look.Id == "volcano") { for (int i = 0; i < 34 * area + 1; i++) { var (x, z) = Spot(1.5); Crack(x, z, Rnd(0, 6.283), Rnd(.09, .16), 6 + (int)(Rnd() * 4), true, 2); } return; }
            if (look.Id == "crags") for (int i = 0; i < 14 * area + 1; i++) { var (x, z) = Spot(1.5); Crack(x, z, Rnd(0, 6.283), Rnd(.04, .07), 5 + (int)(Rnd() * 4), false, 2); }
            if (look.Id == "frost" || look.Id == "glacier") for (int i = 0; i < (look.Id == "frost" ? 32 : 10) * area + 1; i++) { var (x, z) = Spot(1.6); Drift(x, z, Rnd(.7, 1.7)); }
            if (look.Id == "desert") return;
            Floors(c, area);
            if (props.Patches.Count == 0) return;
            for (int i = 0; i < 26 * area + 1; i++) // a look's own ground cover
            {
                var (x, z) = Spot(Math.Min(4.4, c.R * .6)); bool ok = Plain(x, z); for (int k = 0; k < 8 && ok; k++) ok = Plain(x + Math.Cos(k * .785) * 3.4, z + Math.Sin(k * .785) * 3.4) && Plain(x + Math.Cos(k * .785) * 1.7, z + Math.Sin(k * .785) * 1.7);
                if (!ok || f.Hills.Any(q => Near(x, z, q.x, q.z, q.rb + 4))) continue;
                var (rest, flat) = Sorted(props.Patches[(int)(Rnd() * props.Patches.Count)]); double yaw = Rnd(0, 6.283), co = Math.Cos(yaw), si = Math.Sin(yaw); Cover.Add(rest, x, 0, z, yaw, 1);
                foreach (var b in flat) { double bx = x + b.x * co + b.z * si, bz = z - b.x * si + b.z * co; if (Snowy(b.rgb)) Drift(bx, bz, Math.Min(1.7, b.rx * 1.3)); else Blot(bx, bz, b.rx, b.rz, b.turn - yaw, b.rgb, i % 5); }
            }
        }

        /* ---- flat blots of a patch, told from the things that stand on it ---- */
        readonly Dictionary<ModelData.Mesh, (ModelData.Mesh rest, List<(double x, double z, double rx, double rz, double turn, int rgb)> flat)> sorted = new Dictionary<ModelData.Mesh, (ModelData.Mesh, List<(double, double, double, double, double, int)>)>();
        (ModelData.Mesh rest, List<(double x, double z, double rx, double rz, double turn, int rgb)> flat) Sorted(ModelData.Mesh m)
        {
            if (sorted.TryGetValue(m, out var known)) return known;
            var flat = new List<(double, double, double, double, double, int)>(); var own = new int[m.Count]; var at = new Dictionary<(int, int, int), int>(); // corners of one piece hang together by their places
            int Head(int i) { while (own[i] != i) i = own[i] = own[own[i]]; return i; }
            for (int i = 0; i < m.Count; i++) { own[i] = i; var key = ((int)Math.Round(m.Pos[i * 3] * 500), (int)Math.Round(m.Pos[i * 3 + 1] * 500), (int)Math.Round(m.Pos[i * 3 + 2] * 500)); if (at.TryGetValue(key, out int j)) own[i] = Head(j); else at[key] = i; }
            for (int k = 0; k < m.Index.Length; k += 3) { own[Head(m.Index[k + 1])] = Head(m.Index[k]); own[Head(m.Index[k + 2])] = Head(m.Index[k]); }
            var gone = new HashSet<int>();
            foreach (var g in Enumerable.Range(0, m.Count).GroupBy(Head))
            {
                double top = -9, mx = 0, mz = 0; int n = 0, best = g.Key; foreach (int i in g) { n++; mx += m.Pos[i * 3]; mz += m.Pos[i * 3 + 2]; if (m.Pos[i * 3 + 1] > top) { top = m.Pos[i * 3 + 1]; best = i; } } mx /= n; mz /= n; var p = m.Palette[m.Colour[best]]; if (top > (Snowy(p[0] << 16 | p[1] << 8 | p[2]) ? .4 : .1)) continue;
                double xx = 0, xz = 0, zz = 0; foreach (int i in g) { double dx = m.Pos[i * 3] - mx, dz = m.Pos[i * 3 + 2] - mz; xx += dx * dx; xz += dx * dz; zz += dz * dz; } double turn = .5 * Math.Atan2(2 * xz, xx - zz), co = Math.Cos(turn), si = Math.Sin(turn), rx = 0, rz = 0;
                foreach (int i in g) { double dx = m.Pos[i * 3] - mx, dz = m.Pos[i * 3 + 2] - mz; rx = Math.Max(rx, Math.Abs(dx * co + dz * si)); rz = Math.Max(rz, Math.Abs(dz * co - dx * si)); } if (rz < .24 || rx > rz * 4) continue;
                if (p[4] == 2) continue; flat.Add((mx, mz, rx, rz, turn, p[0] << 16 | p[1] << 8 | p[2])); gone.Add(g.Key);
            }
            var rest = new ModelData.Mesh { Palette = m.Palette, Pos = m.Pos, Normal = m.Normal, Shade = m.Shade, Share = m.Share, Colour = m.Colour, Bone0 = m.Bone0, Bone1 = m.Bone1, Index = Enumerable.Range(0, m.Index.Length).Where(k => !gone.Contains(Head(m.Index[k]))).Select(k => m.Index[k]).ToArray() };
            return sorted[m] = (Packed(rest), flat);
        }
        bool Snowy(int rgb) => look.Id == "glacier" && (rgb >> 16 & 255) > 225;
        /// <summary>Without the corners no face uses.</summary>
        static ModelData.Mesh Packed(ModelData.Mesh m)
        {
            var keep = m.Index.Select(i => (int)i).Distinct().OrderBy(i => i).ToArray(); var to = new Dictionary<int, int>(); for (int i = 0; i < keep.Length; i++) to[keep[i]] = i; float[] Three(float[] a) => keep.SelectMany(i => new[] { a[i * 3], a[i * 3 + 1], a[i * 3 + 2] }).ToArray();
            return new ModelData.Mesh { Palette = m.Palette, Pos = Three(m.Pos), Normal = Three(m.Normal), Shade = keep.Select(i => m.Shade[i]).ToArray(), Colour = keep.Select(i => m.Colour[i]).ToArray(), Index = m.Index.Select(i => (ushort)to[i]).ToArray() };
        }

        int pools; // two pools that overlap lie one clearly above the other
        /// <summary>A stain on the ground, uneven at the rim, that passes into the grass about it; water and ice have a sharper edge and a pale brim.</summary>
        void Blot(double x, double z, double rx, double rz, double turn, int rgb, int layer)
        {
            bool wet = look.Id == "bog" || look.Id == "glacier"; const int n = 16; double y = wet ? .012 + pools++ % 8 * .0042 : .012 + layer * .0025, p = Rnd(0, 6.283), q = Rnd(0, 6.283), co = Math.Cos(turn), si = Math.Sin(turn); rgb = Look.Times(rgb, .92); var s = Cover;
            (double x, double z) At(double a, double k) { double w = k * (1.04 + .11 * Math.Sin(2 * a + p) + .08 * Math.Sin(3 * a + q)), u = Math.Cos(a) * rx * w, v = Math.Sin(a) * rz * w; return (x + u * co - v * si, z + u * si + v * co); }
            var rings = wet ? new[] { .55, .84, .93, 1.1 } : new[] { .5, .8, 1.15 }; int m = s.Vertex(x, y, z, 0, 1, 0, wet ? Look.Times(rgb, .86) : rgb, 1, wet ? 0 : Shape.Turf), prev = 0;
            for (int j = 0; j < rings.Length; j++)
            {
                int row = s.Count; bool last = j == rings.Length - 1;
                for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n; var (px, pz) = At(a, rings[j]); if (!f.OnGround(px, pz)) (px, pz) = (x, z); int g = GroundAt(px, pz), col = last ? g : wet ? j == 2 ? Look.Mix(g, look.Id == "glacier" ? 0xffffff : 0x3a4a2a, .55) : j == 1 ? Look.Mix(rgb, 0xffffff, .12) : rgb : j == 1 ? Look.Mix(g, rgb, .72) : rgb; s.Vertex(px, last ? .007 : y, pz, 0, 1, 0, col, 1, wet ? 0 : Shape.Turf); }
                for (int i = 0; i < n; i++) { int k = (i + 1) % n; if (j == 0) s.Tri(m, row + k, row + i); else { s.Tri(prev + i, prev + k, row + i); s.Tri(prev + k, row + k, row + i); } }
                prev = row;
            }
        }

        /// <summary>A strip along a path; across gives each corner of its section: how far to the side (times the width there), how high, its colour (-1: the ground's) and its lean.</summary>
        void Strip(List<(double x, double z, double w)> path, (double o, double y, int rgb, double lean)[] across, int kind, double floor)
        {
            if (path.Count < 2) return; int at = Cover.Count, m = across.Length;
            for (int i = 0; i < path.Count; i++)
            {
                var a = path[Math.Max(0, i - 1)]; var b = path[Math.Min(path.Count - 1, i + 1)]; var p = path[i]; double dx = b.x - a.x, dz = b.z - a.z, l = Math.Sqrt(dx * dx + dz * dz) + 1e-9, nx = dz / l, nz = -dx / l;
                foreach (var c in across) { double x = p.x + nx * c.o * p.w, z = p.z + nz * c.o * p.w, up = Math.Sqrt(1 + c.lean * c.lean); Cover.Vertex(x, floor + c.y * p.w, z, nx * c.lean / up, 1 / up, nz * c.lean / up, c.rgb < 0 ? GroundAt(x, z) : c.rgb, 1, kind); }
            }
            for (int i = 0; i < path.Count - 1; i++) for (int j = 0; j < m - 1; j++) { int a = at + i * m + j, b = a + m; Cover.Tri(a, b, a + 1); Cover.Tri(b, b + 1, a + 1); }
        }

        /// <summary>Sand blown into a few long low waves, each with a bright brow and a shaded lee side.</summary>
        void Ripples(double x, double z)
        {
            double turn = Wind + Rnd(-.22, .22), co = Math.Cos(turn), si = Math.Sin(turn), wave = Rnd(0, 6.283), curl = Rnd(.12, .3); int n = 4 + (int)(Rnd() * 4), g = GroundAt(x, z), light = Look.Mix(g, 0xfff6d8, .42), lee = Look.Times(g, .8);
            for (int k = 0; k < n; k++)
            {
                double half = Rnd(1, 2.1) * (1 - .45 * Math.Abs(k - (n - 1) / 2.0) / n * 2), off = (k - (n - 1) / 2.0) * .52, shift = Rnd(-.5, .5); var path = new List<(double, double, double)>(); const int m = 11;
                for (int i = 0; i <= m; i++)
                {
                    double t = i / (double)m, u = (t * 2 - 1) * half + shift, v = off + curl * Math.Sin(u * 1.7 + wave + k * .35) + .07 * Math.Sin(u * 4.1 + k), px = x + u * co - v * si, pz = z + u * si + v * co; if (!Plain(px, pz) || f.HillY(px, pz) > 0) { if (path.Count > 2) break; path.Clear(); continue; }
                    path.Add((px, pz, .02 + .2 * Math.Pow(Math.Sin(Math.PI * t), .6)));
                }
                if (path.Count > 1) { path[0] = (path[0].Item1, path[0].Item2, .004); path[path.Count - 1] = (path[path.Count - 1].Item1, path[path.Count - 1].Item2, .004); }
                Strip(path, new[] { (-1.25, 0, -1, -.1), (-.1, .24, light, -.25), (.22, .16, lee, .75), (.95, 0.0, -1, .2) }, 0, .008);
            }
        }

        /// <summary>A jagged crack with branches, charred at the brim; hot: molten rock shows in it.</summary>
        void Crack(double x, double z, double way, double w, int n, bool hot, int forks, int[] vein = null)
        {
            var path = new List<(double x, double z, double w)>(); double px = x, pz = z; int g = GroundAt(x, z), burnt = vein != null ? Look.Mix(g, 0x4a3a78, .6) : Look.Mix(g, 0x1c1418, hot ? .72 : .6), dull = vein == null ? 0xc8320c : vein[0], warm = vein == null ? 0xff8a1e : vein[1], core = vein == null ? 0xffd75a : vein[2];
            for (int i = 0; i <= n; i++)
            {
                if (!Plain(px, pz) || f.HillY(px, pz) > 0) break; double t = i / (double)n; path.Add((px, pz, w * (.12 + Math.Pow(Math.Sin(Math.PI * Math.Min(1, .12 + t * .88)), .7)) * Rnd(.75, 1.2)));
                double turn = way + Rnd(-.75, .75), l = Rnd(.35, .75); px += Math.Cos(turn) * l; pz += Math.Sin(turn) * l;
            }
            if (path.Count < 4) return; var end = path[path.Count - 1]; path[path.Count - 1] = (end.x, end.z, .006); var first = path[0]; path[0] = (first.x, first.z, forks > 0 ? .006 : first.w);
            if (hot) { Strip(path, new (double, double, int, double)[] { (-2.8, 0, -1, 0), (-1.25, 0, burnt, 0), (1.25, 0, burnt, 0), (2.8, 0.0, -1, 0) }, 0, .011); Strip(path, new (double, double, int, double)[] { (-1.0, 0, dull, 0), (-.34, 0, warm, 0), (.1, 0, core, 0), (.45, 0, warm, 0), (1.0, 0.0, dull, 0) }, 2, .019); }
            else Strip(path, new (double, double, int, double)[] { (-2.2, 0, -1, 0), (-.7, 0, burnt, 0), (.7, 0, burnt, 0), (2.2, 0.0, -1, 0) }, 0, .02);
            for (int k = 0; k < forks; k++) { var o = path[1 + (int)(Rnd() * (path.Count - 2))]; Crack(o.x, o.z, way + (k % 2 == 0 ? 1 : -1) * Rnd(.7, 1.3), o.w * .7, 3 + (int)(Rnd() * 3), hot, 0, vein); }
        }

        /// <summary>A low drift of snow, long across the wind and bent by it: a gentle back that comes out of the ground, a crisp brow, a short steep lee side in blue shade; often with a smaller one behind it.</summary>
        void Drift(double x, double z, double r)
        {
            double turn = Wind + Rnd(-.3, .3), co = Math.Cos(turn), si = Math.Sin(turn), p = Rnd(0, 6.283), bow = Rnd(.16, .34); for (int k = 0; k < 8; k++) if (!Plain(x + Math.Cos(k * .785) * r * 1.2, z + Math.Sin(k * .785) * r * 1.2) || f.HillY(x + Math.Cos(k * .785) * r, z + Math.Sin(k * .785) * r) > 0) return;
            void Lay(double half, double off, double side, int m)
            {
                var path = new List<(double, double, double)>(); bool fresh = f.Blizzard; int g = fresh ? Snow : GroundAt(x, z), rim = fresh ? Snow : -1, brow = Look.Mix(g, 0xffffff, .75), back = Look.Mix(g, 0xffffff, .3), lee = Look.Mix(g, 0x93aed4, .5), foot = Look.Mix(g, 0xa8bedc, .28);
                for (int i = 0; i <= m; i++)
                {
                    double t = i / (double)m * 2 - 1, u = side + t * half, v = off + bow * half * t * t - .3 * r + .05 * half * Math.Sin(t * 4 + p); // the ends run ahead with the wind
                    path.Add((x + u * co - v * si, z + u * si + v * co, .006 + .5 * half * Math.Pow(1 - t * t, .8) * (1 + .12 * Math.Sin(t * 5 + p * 2))));
                }
                Strip(path, new[] { (-.85, 0, rim, 0), (-.46, .006, foot, -.2), (-.24, .06, lee, -.75), (-.05, .22, lee, -.8), (0, .235, brow, -.05), (.2, .2, brow, .2), (.62, .09, back, .16), (1.15, 0.0, rim, .04) }, 0, .012);
            }
            Lay(r * 1.15, 0, 0, 12); if (Rnd() < .6) Lay(r * Rnd(.4, .6), r * Rnd(.55, .75), r * Rnd(-.7, .7), 8);
        }
    }
}
