using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- where his body is just now: for what is thrown over him ---- */

        /// <summary>A scatter of points of a model's skin, each in the space of the bone it hangs on.</summary>
        sealed class Skin { public byte[] Bone; public double[] At; }
        static readonly ConditionalWeakTable<ModelData, Skin> skins = new ConditionalWeakTable<ModelData, Skin>();

        /// <summary>A turn, a size and a place, one after the other: three rows of four numbers in a long list.</summary>
        static void Lay(double[] all, int i, int under, double x, double y, double z, double a, double b, double c, double d, double sx, double sy, double sz)
        {
            double r0 = (1 - 2 * (b * b + c * c)) * sx, r1 = 2 * (a * b - d * c) * sy, r2 = 2 * (a * c + d * b) * sz, r4 = 2 * (a * b + d * c) * sx, r5 = (1 - 2 * (a * a + c * c)) * sy, r6 = 2 * (b * c - d * a) * sz, r8 = 2 * (a * c - d * b) * sx, r9 = 2 * (b * c + d * a) * sy, r10 = (1 - 2 * (a * a + b * b)) * sz; i *= 12;
            if (under < 0) { all[i] = r0; all[i + 1] = r1; all[i + 2] = r2; all[i + 3] = x; all[i + 4] = r4; all[i + 5] = r5; all[i + 6] = r6; all[i + 7] = y; all[i + 8] = r8; all[i + 9] = r9; all[i + 10] = r10; all[i + 11] = z; return; }
            under *= 12; for (int k = 0; k < 12; k += 4)
            {
                double p = all[under + k], q = all[under + k + 1], s = all[under + k + 2], t = all[under + k + 3];
                all[i + k] = p * r0 + q * r4 + s * r8; all[i + k + 1] = p * r1 + q * r5 + s * r9; all[i + k + 2] = p * r2 + q * r6 + s * r10; all[i + k + 3] = p * x + q * y + s * z + t;
            }
        }
        /// <summary>The places of all bones, at rest or as they are now; the last twelve numbers are a spare.</summary>
        static void Spread(ModelData m, Pose[] poses, double[] all)
        {
            int spare = m.Bones.Length; for (int i = 0; i < spare; i++)
            {
                var b = m.Bones[i]; int under = b.Parent; if (b.Pre != null) { Lay(all, spare, under, b.Pre[0], b.Pre[1], b.Pre[2], b.Pre[3], b.Pre[4], b.Pre[5], b.Pre[6], b.Pre[7], b.Pre[8], b.Pre[9]); under = spare; }
                if (poses == null) { Turn(b.Rot[0], b.Rot[1], b.Rot[2], out float x, out float y, out float z, out float w); Lay(all, i, under, b.Pos[0], b.Pos[1], b.Pos[2], x, y, z, w, b.Scl[0], b.Scl[1], b.Scl[2]); }
                else { var p = poses[i]; Turn(p.RX, p.RY, p.RZ, out float x, out float y, out float z, out float w); Lay(all, i, under, p.X, p.Y, p.Z, x, y, z, w, p.SX, p.SY, p.SZ); }
            }
        }

        /// <summary>One point of the skin in every dozen centimetres; what he holds in his hands is left out.</summary>
        static Skin Sample(ModelData m)
        {
            var held = new bool[m.Bones.Length]; for (int i = 0; i < held.Length; i++) { var b = m.Bones[i]; held[i] = b.Hidden || b.Name == "wristL" || b.Name == "wristR" || b.Parent >= 0 && held[b.Parent]; }
            var rest = new double[(held.Length + 1) * 12]; Spread(m, null, rest); var seen = new HashSet<(int, int, int, int)>(); var bone = new List<byte>(); var at = new List<double>(); var mesh = m.Plain; double grain = .13 / Math.Max(.5, m.Scale);
            for (int v = 0; v < mesh.Count; v++)
            {
                int n = mesh.Bone0[v]; if (held[n]) continue; double x = mesh.Pos[v * 3], y = mesh.Pos[v * 3 + 1], z = mesh.Pos[v * 3 + 2]; if (!seen.Add((n, (int)Math.Floor(x / grain), (int)Math.Floor(y / grain), (int)Math.Floor(z / grain)))) continue;
                int o = n * 12; double a = rest[o], b = rest[o + 1], c = rest[o + 2], d = rest[o + 4], e = rest[o + 5], f = rest[o + 6], g = rest[o + 8], h = rest[o + 9], i = rest[o + 10], D = a * (e * i - f * h) - b * (d * i - f * g) + c * (d * h - e * g); if (Math.Abs(D) < 1e-9) continue; x -= rest[o + 3]; y -= rest[o + 7]; z -= rest[o + 11];
                bone.Add((byte)n); at.Add(((e * i - f * h) * x + (c * h - b * i) * y + (b * f - c * e) * z) / D); at.Add(((f * g - d * i) * x + (a * i - c * g) * y + (c * d - a * f) * z) / D); at.Add(((d * h - e * g) * x + (b * g - a * h) * y + (a * e - b * d) * z) / D);
            }
            return new Skin { Bone = bone.ToArray(), At = at.ToArray() };
        }

        double[] where;
        /// <summary>A scatter of points of his skin as he stands just now, in metres about his feet, turned the way he looks (x, y, z one after another). Gives their number.</summary>
        public int Hull(double face, ref double[] to)
        {
            if (!skins.TryGetValue(Model, out var skin)) skins.Add(Model, skin = Sample(Model)); where ??= new double[(Model.Bones.Length + 1) * 12]; Spread(Model, Bones, where);
            int n = 0; if (to == null || to.Length < skin.At.Length) to = new double[skin.At.Length]; double c = Math.Cos(face), s = Math.Sin(face), big = Model.Scale;
            for (int i = 0; i < skin.Bone.Length; i++)
            {
                int b = skin.Bone[i], o = b * 12; if (Bones[b].Off) continue; double x = skin.At[i * 3], y = skin.At[i * 3 + 1], z = skin.At[i * 3 + 2];
                double px = where[o] * x + where[o + 1] * y + where[o + 2] * z + where[o + 3], py = where[o + 4] * x + where[o + 5] * y + where[o + 6] * z + where[o + 7], pz = where[o + 8] * x + where[o + 9] * y + where[o + 10] * z + where[o + 11];
                to[n++] = (c * px + s * pz) * big; to[n++] = py * big; to[n++] = (c * pz - s * px) * big;
            }
            return n / 3;
        }
    }
}
