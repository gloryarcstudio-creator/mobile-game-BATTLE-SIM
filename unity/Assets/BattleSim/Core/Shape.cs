using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace BattleSim.Core
{
    /// <summary>A mesh being put together: places, normals, colours with the baked soft shadow, what each surface is (0 plain, 1 metal, 2 glowing, 3 drawn as it is, 4 turf) and how far the wind bends it.</summary>
    public sealed class Shape
    {
        public readonly List<float> Pos = new List<float>(), Normal = new List<float>();
        /// <summary>Four to a vertex: r, g, b, and how much of the sky the place sees (255: all of it).</summary>
        public readonly List<byte> Colour = new List<byte>();
        public readonly List<byte> Kind = new List<byte>();
        public readonly List<int> Index = new List<int>();
        public const int Turf = 4;
        /// <summary>The foot of a blade of grass or of a stalk: it does not move, but burns and is rimed with the rest.</summary>
        public const int Rooted = 16;
        /// <summary>How far the wind moves a place, 0 to 15, kept above its kind: the tip of a blade of grass 15, its foot 0.</summary>
        public static int Bent(double k, int kind = 0) => kind + 16 * (int)Math.Max(0, Math.Min(15, Math.Round(k * 15)));
        /// <summary>All that was added since then bends in the wind and before feet as grass does, the more the higher it stands (much: at one metre).</summary>
        public void Limber(int from, double much) { for (int i = from; i < Count; i++) if (Kind[i] < 3) Kind[i] = (byte)Math.Max(Rooted + Kind[i], Bent(much * Math.Min(1, Math.Max(0, Pos[i * 3 + 1])), Kind[i])); }
        public int Count => Kind.Count;
        public int Triangles => Index.Count / 3;

        public void Clear() { Pos.Clear(); Normal.Clear(); Colour.Clear(); Kind.Clear(); Index.Clear(); }
        /// <summary>Empties it for good, giving the memory back.</summary>
        public void Free() { Clear(); Pos.TrimExcess(); Normal.TrimExcess(); Colour.TrimExcess(); Kind.TrimExcess(); Index.TrimExcess(); }

        static byte B(double v) => (byte)Math.Max(0, Math.Min(255, Math.Round(v)));

        public int Vertex(double x, double y, double z, double nx, double ny, double nz, int rgb, double shade = 1, int kind = 0)
        {
            Pos.Add((float)x); Pos.Add((float)y); Pos.Add((float)z); Normal.Add((float)nx); Normal.Add((float)ny); Normal.Add((float)nz);
            Colour.Add((byte)(rgb >> 16)); Colour.Add((byte)(rgb >> 8)); Colour.Add((byte)rgb); Colour.Add(B(shade * 255)); Kind.Add((byte)kind);
            return Kind.Count - 1;
        }
        public void Tri(int a, int b, int c) { Index.Add(a); Index.Add(b); Index.Add(c); }

        /// <summary>A flat facet with corners of its own; it faces away from (ox, oy, oz).</summary>
        public void Facet(double[] a, double[] b, double[] c, int rgb, double sa, double sb, double sc, double ox, double oy, double oz, int kind = 0) =>
            Facet(a[0], a[1], a[2], b[0], b[1], b[2], c[0], c[1], c[2], rgb, sa, sb, sc, ox, oy, oz, kind);
        public void Facet(double ax, double ay, double az, double bx, double by, double bz, double cx, double cy, double cz, int rgb, double sa, double sb, double sc, double ox, double oy, double oz, int kind = 0)
        {
            double ux = bx - ax, uy = by - ay, uz = bz - az, vx = cx - ax, vy = cy - ay, vz = cz - az, nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx, l = Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (l < 1e-9) return; nx /= l; ny /= l; nz /= l;
            bool turned = nx * (ax + bx + cx - 3 * ox) + ny * (ay + by + cy - 3 * oy) + nz * (az + bz + cz - 3 * oz) < 0; if (turned) { nx = -nx; ny = -ny; nz = -nz; }
            int i = Vertex(ax, ay, az, nx, ny, nz, rgb, sa, kind), j = Vertex(bx, by, bz, nx, ny, nz, rgb, sb, kind), k = Vertex(cx, cy, cz, nx, ny, nz, rgb, sc, kind);
            if (turned) Tri(i, k, j); else Tri(i, j, k);
        }

        double[] box; // the corners of the box being made: kept, as hundreds may be made in a frame
        static readonly int[] walls = { 0, 1, 3, 2, 4, 5, 7, 6, 0, 1, 5, 4, 2, 3, 7, 6, 0, 2, 6, 4, 1, 3, 7, 5 };
        /// <summary>A box with its middle at (x, y, z), turned about the upright by yaw and leaning by tilt (about its own x after the turn).</summary>
        public void Box(double x, double y, double z, double w, double h, double d, int rgb, double yaw = 0, double tilt = 0, double roll = 0, double shade = 1, double low = .75, int kind = 0)
        {
            double cy = Math.Cos(yaw), sy = Math.Sin(yaw), ct = Math.Cos(tilt), st = Math.Sin(tilt), cr = Math.Cos(roll), sr = Math.Sin(roll);
            var v = box ??= new double[24];
            for (int i = 0; i < 8; i++)
            {
                double a = (i & 1) != 0 ? w / 2 : -w / 2, b = (i & 2) != 0 ? h / 2 : -h / 2, c = (i & 4) != 0 ? d / 2 : -d / 2, x1 = a * cr - b * sr, y1 = a * sr + b * cr, y2 = y1 * ct - c * st, z2 = y1 * st + c * ct;
                v[i * 3] = x + x1 * cy + z2 * sy; v[i * 3 + 1] = y + y2; v[i * 3 + 2] = z - x1 * sy + z2 * cy;
            }
            double S(int i) => (i & 2) != 0 ? shade : shade * low;
            void Half(int i, int j, int k) => Facet(v[i * 3], v[i * 3 + 1], v[i * 3 + 2], v[j * 3], v[j * 3 + 1], v[j * 3 + 2], v[k * 3], v[k * 3 + 1], v[k * 3 + 2], rgb, S(i), S(j), S(k), x, y, z, kind);
            for (int q = 0; q < 24; q += 4) { Half(walls[q], walls[q + 1], walls[q + 2]); Half(walls[q], walls[q + 2], walls[q + 3]); }
        }

        /// <summary>Gives everything laid down from this corner on another colour; what glows keeps its own.</summary>
        public void Recolour(int from, Func<int, int> to)
        {
            for (int v = from; v < Count; v++) { if (Kind[v] % 16 == 2) continue; int o = v * 4, n = to(Colour[o] << 16 | Colour[o + 1] << 8 | Colour[o + 2]); Colour[o] = (byte)(n >> 16); Colour[o + 1] = (byte)(n >> 8); Colour[o + 2] = (byte)n; }
        }
        /// <summary>Something made elsewhere, set down here. tint: its colours multiplied so; paint: a colour for what was left white.</summary>
        public void Add(ModelData.Mesh m, double x, double y, double z, double yaw, double size, double tint = 1, double tall = 1, int paint = 0xffffff, double sway = 0)
        {
            double c = Math.Cos(yaw), s = Math.Sin(yaw); int from = Count; // sway: how far its crown moves in the wind
            for (int i = 0; i < m.Count; i++)
            {
                double px = m.Pos[i * 3] * size, py = m.Pos[i * 3 + 1] * size * tall, pz = m.Pos[i * 3 + 2] * size, nx = m.Normal[i * 3], ny = m.Normal[i * 3 + 1], nz = m.Normal[i * 3 + 2]; var p = m.Palette[m.Colour[i]];
                int rgb = p[0] << 16 | p[1] << 8 | p[2]; if (tint != 1 && p[4] != 2) rgb = Look.Times(rgb, tint);
                if (paint != 0xffffff) rgb = (rgb >> 16 & 255) * (paint >> 16 & 255) / 255 << 16 | (rgb >> 8 & 255) * (paint >> 8 & 255) / 255 << 8 | (rgb & 255) * (paint & 255) / 255;
                Vertex(x + px * c + pz * s, y + py, z - px * s + pz * c, nx * c + nz * s, ny, -nx * s + nz * c, rgb, m.Shade[i], sway > 0 && p[4] < 3 ? Bent(sway * Math.Max(0, Math.Min(1, (py - .7) / 3)), p[4]) : Plain(p[4]));
            }
            foreach (var i in m.Index) Index.Add(from + i);
        }
        static int Plain(int kind) => kind == 7 ? 0 : kind; // the film of a wing: in the scenery 7 is something else
        /// <summary>The same, turned every way (about the upright, then its own x, then its own z) and stretched along each of its sides.</summary>
        public void Put(ModelData.Mesh m, double x, double y, double z, double yaw, double tilt, double roll, double sx, double sy, double sz, int paint = 0xffffff)
        {
            double cy = Math.Cos(yaw), sn = Math.Sin(yaw), ct = Math.Cos(tilt), st = Math.Sin(tilt), cr = Math.Cos(roll), sr = Math.Sin(roll); int from = Count; int pr = paint >> 16 & 255, pg = paint >> 8 & 255, pb = paint & 255;
            for (int i = 0; i < m.Count; i++)
            {
                double a = m.Pos[i * 3] * sx, b = m.Pos[i * 3 + 1] * sy, c = m.Pos[i * 3 + 2] * sz, x1 = a * cr - b * sr, y1 = a * sr + b * cr, y2 = y1 * ct - c * st, z2 = y1 * st + c * ct;
                double u = m.Normal[i * 3] / sx, v = m.Normal[i * 3 + 1] / sy, w = m.Normal[i * 3 + 2] / sz, l = 1 / Math.Sqrt(u * u + v * v + w * w + 1e-12), u1 = (u * cr - v * sr) * l, v1 = (u * sr + v * cr) * l, v2 = v1 * ct - w * l * st, w2 = v1 * st + w * l * ct; var p = m.Palette[m.Colour[i]];
                Vertex(x + x1 * cy + z2 * sn, y + y2, z - x1 * sn + z2 * cy, u1 * cy + w2 * sn, v2, -u1 * sn + w2 * cy, paint == 0xffffff ? p[0] << 16 | p[1] << 8 | p[2] : p[0] * pr / 255 << 16 | p[1] * pg / 255 << 8 | p[2] * pb / 255, m.Shade[i], Plain(p[4]));
            }
            if (sx * sy * sz >= 0) foreach (var i in m.Index) Index.Add(from + i); else for (int i = 0; i < m.Index.Length; i += 3) { Index.Add(from + m.Index[i]); Index.Add(from + m.Index[i + 2]); Index.Add(from + m.Index[i + 1]); } // a mirrored one is turned inside out again
        }
    }

    /// <summary>The things of one look (Resources/BattleSim/props/*.bytes, written by tools/unity/export-props.js): trees, ground cover, far scenery, ruins.</summary>
    public sealed class PropData
    {
        public readonly List<ModelData.Mesh> Trees = new List<ModelData.Mesh>(), Patches = new List<ModelData.Mesh>(), Ruins = new List<ModelData.Mesh>();
        public ModelData.Mesh Far;
        /// <summary>All of them by name.</summary>
        public readonly Dictionary<string, ModelData.Mesh> All = new Dictionary<string, ModelData.Mesh>();

        public static PropData Read(byte[] file)
        {
            using (var gz = new GZipStream(new MemoryStream(file), CompressionMode.Decompress))
            using (var all = new MemoryStream())
            {
                gz.CopyTo(all); all.Position = 0;
                using (var r = new BinaryReader(all))
                {
                    if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BSP1") throw new FormatException("not a look's scenery");
                    var d = new PropData();
                    for (int n = r.ReadByte(); n > 0; n--)
                    {
                        string name = Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())); var m = ModelData.ReadMesh(r); d.All[name] = m;
                        if (name == "far") d.Far = m; else (name.StartsWith("tree", StringComparison.Ordinal) ? d.Trees : name.StartsWith("patch", StringComparison.Ordinal) ? d.Patches : d.Ruins).Add(m);
                    }
                    return d;
                }
            }
        }
    }
}
