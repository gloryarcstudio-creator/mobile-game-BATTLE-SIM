using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace BattleSim.Core
{
    /// <summary>
    /// A fighter's model as tools/unity/export-models.js writes it (Resources/BattleSim/models/*.bytes): bones, and two meshes hung on
    /// them, a fine one and a plainer one for a crowd seen from afar. The numbers are the prototype's own (it is right-handed, Unity left-handed:
    /// the whole world, field and fighters together, is seen as in a mirror, so nothing needs turning about and triangles keep their order).
    /// </summary>
    public sealed class ModelData
    {
        public sealed class Bone
        {
            public string Name;
            public int Parent;
            /// <summary>Not drawn at rest (a horn that comes to the lips, a wolf's head).</summary>
            public bool Hidden;
            /// <summary>Place, turn (about x, then y, then z of what is already turned) and size at rest.</summary>
            public float[] Pos = new float[3], Rot = new float[3], Scl = new float[3];
            /// <summary>A fixed offset between the parent bone and this one (place, quaternion, size), or null.</summary>
            public float[] Pre;
        }

        public sealed class Mesh
        {
            /// <summary>The colours used: r, g, b, whose (0 its own, 1 the army's, 2 its dark shade, 3 its light one), surface (0 cloth or skin, 1 metal, 2 glowing).</summary>
            public byte[][] Palette;
            public float[] Pos, Normal, Shade, Share;
            public byte[] Colour, Bone0, Bone1;
            public ushort[] Index;
            public int Count => Colour.Length;
        }

        public float Scale;
        public Bone[] Bones;
        public Mesh Fine, Plain;

        public int Find(string name) { for (int i = 0; i < Bones.Length; i++) if (Bones[i].Name == name) return i; return -1; }

        public static ModelData Read(byte[] file)
        {
            using (var gz = new GZipStream(new MemoryStream(file), CompressionMode.Decompress))
            using (var all = new MemoryStream())
            {
                gz.CopyTo(all); all.Position = 0;
                using (var r = new BinaryReader(all))
                {
                    if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "BSM1") throw new FormatException("not a fighter's model");
                    var m = new ModelData { Scale = r.ReadSingle(), Bones = new Bone[r.ReadByte()] };
                    for (int i = 0; i < m.Bones.Length; i++)
                    {
                        var b = m.Bones[i] = new Bone { Name = Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())), Parent = r.ReadSByte() };
                        int flags = r.ReadByte(); b.Hidden = (flags & 1) != 0;
                        Floats(r, b.Pos); Floats(r, b.Rot); Floats(r, b.Scl);
                        if ((flags & 2) != 0) Floats(r, b.Pre = new float[10]);
                    }
                    m.Fine = ReadMesh(r); m.Plain = ReadMesh(r);
                    return m;
                }
            }
        }

        static void Floats(BinaryReader r, float[] a) { for (int i = 0; i < a.Length; i++) a[i] = r.ReadSingle(); }

        internal static Mesh ReadMesh(BinaryReader r)
        {
            var m = new Mesh { Palette = new byte[r.ReadByte()][] };
            for (int i = 0; i < m.Palette.Length; i++) m.Palette[i] = r.ReadBytes(5);
            float[] lo = new float[3], ext = new float[3]; Floats(r, lo); Floats(r, ext);
            int n = r.ReadUInt16(); var v = r.ReadBytes(n * 14);
            m.Pos = new float[n * 3]; m.Normal = new float[n * 3]; m.Shade = new float[n]; m.Share = new float[n];
            m.Colour = new byte[n]; m.Bone0 = new byte[n]; m.Bone1 = new byte[n];
            for (int i = 0; i < n; i++)
            {
                for (int a = 0; a < 3; a++)
                {
                    m.Pos[i * 3 + a] = lo[a] + (v[n * a * 2 + i] | v[n * (a * 2 + 1) + i] << 8) / 4095f * ext[a];
                    m.Normal[i * 3 + a] = (sbyte)v[n * (6 + a) + i] / 124f;
                }
                m.Colour[i] = v[n * 9 + i]; m.Shade[i] = v[n * 10 + i] / 248f; m.Bone0[i] = v[n * 11 + i]; m.Bone1[i] = v[n * 12 + i]; m.Share[i] = v[n * 13 + i] / 255f;
            }
            int k = (int)r.ReadUInt32(); var x = r.ReadBytes(k * 2); m.Index = new ushort[k]; int at = 0;
            for (int i = 0; i < k; i++) m.Index[i] = (ushort)(at = at + (x[i] | x[k + i] << 8) & 0xffff);
            return m;
        }
    }
}
