using System.Collections.Generic;
using UnityEngine;
using BattleSim.Core;

namespace BattleSim
{
    /// <summary>An army's colours: the main one, its dark shade and its light one.</summary>
    public struct ArmyColours
    {
        public Color32 Main, Dark, Light;
        public ArmyColours(uint main, uint dark, uint light) { Main = Of(main); Dark = Of(dark); Light = Of(light); }
        static Color32 Of(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        /// <summary>Main, dark and light as plain numbers.</summary>
        public int[] Rgb => new[] { Key, Dark.r << 16 | Dark.g << 8 | Dark.b, Light.r << 16 | Light.g << 8 | Light.b };
        public int Key => Main.r << 16 | Main.g << 8 | Main.b;
    }

    /// <summary>The fighters' models (Resources/BattleSim/models), made into meshes once for each kind and army colour.</summary>
    static class FighterModels
    {
        public sealed class Kit
        {
            public ModelData Data;
            /// <summary>The fine mesh, and the plainer one for a crowd or for afar.</summary>
            public Mesh Fine, Plain;
            /// <summary>How high he stands, in metres.</summary>
            public float Height;
        }

        static readonly Dictionary<string, ModelData> files = new Dictionary<string, ModelData>();
        static readonly Dictionary<(string, int), Kit> kits = new Dictionary<(string, int), Kit>();

        public static Kit Get(string type, ArmyColours army)
        {
            if (kits.TryGetValue((type, army.Key), out var kit) && kit.Fine != null) return kit;
            if (!files.TryGetValue(type, out var data))
            {
                var file = Resources.Load<TextAsset>("BattleSim/models/" + type);
                if (file == null) { Debug.LogError("No model for " + type); return null; }
                files[type] = data = ModelData.Read(file.bytes);
                Resources.UnloadAsset(file);
            }
            var binds = Binds(data);
            kit = new Kit { Data = data, Fine = Build(type, data.Fine, binds, army), Plain = Build(type + " from afar", data.Plain, binds, army) };
            kit.Height = kit.Fine.bounds.max.y * data.Scale;
            return kits[(type, army.Key)] = kit;
        }

        /// <summary>A colour's meshes are let go when the army changes its colour in the shop.</summary>
        public static void Forget(ArmyColours army)
        {
            foreach (var key in new List<(string, int)>(kits.Keys)) if (key.Item2 == army.Key) { Object.Destroy(kits[key].Fine); Object.Destroy(kits[key].Plain); kits.Remove(key); }
        }

        /// <summary>From the model's space into each bone's, as they stand at rest.</summary>
        static Matrix4x4[] Binds(ModelData m)
        {
            var at = new Matrix4x4[m.Bones.Length]; var inv = new Matrix4x4[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                var b = m.Bones[i];
                var own = Matrix4x4.TRS(new Vector3(b.Pos[0], b.Pos[1], b.Pos[2]), Turn(b.Rot[0], b.Rot[1], b.Rot[2]), new Vector3(b.Scl[0], b.Scl[1], b.Scl[2]));
                if (b.Pre != null) own = Matrix4x4.TRS(new Vector3(b.Pre[0], b.Pre[1], b.Pre[2]), new Quaternion(b.Pre[3], b.Pre[4], b.Pre[5], b.Pre[6]), new Vector3(b.Pre[7], b.Pre[8], b.Pre[9])) * own;
                at[i] = b.Parent < 0 ? own : at[b.Parent] * own;
                inv[i] = at[i].inverse;
            }
            return inv;
        }

        public static Quaternion Turn(double x, double y, double z) { FighterMotion.Turn(x, y, z, out float a, out float b, out float c, out float d); return new Quaternion(a, b, c, d); }

        static Mesh Build(string name, ModelData.Mesh m, Matrix4x4[] binds, ArmyColours army)
        {
            int n = m.Count; var pal = new Color32[m.Palette.Length]; var kind = new float[pal.Length];
            for (int i = 0; i < pal.Length; i++) { var p = m.Palette[i]; pal[i] = p[3] == 1 ? army.Main : p[3] == 2 ? army.Dark : p[3] == 3 ? army.Light : new Color32(p[0], p[1], p[2], 255); kind[i] = p[4] == 7 ? 30 : p[4] + (p[3] > 3 ? (p[3] - 3) * 10 : 0); } // skin and hair: + 10, + 20, a wing's film 30 (BsKin in the shader)
            var pos = new Vector3[n]; var nor = new Vector3[n]; var col = new Color32[n]; var what = new Vector2[n]; var hang = new BoneWeight[n];
            for (int i = 0; i < n; i++)
            {
                pos[i] = new Vector3(m.Pos[i * 3], m.Pos[i * 3 + 1], m.Pos[i * 3 + 2]); nor[i] = new Vector3(m.Normal[i * 3], m.Normal[i * 3 + 1], m.Normal[i * 3 + 2]).normalized;
                var c = pal[m.Colour[i]]; c.a = (byte)(m.Shade[i] * 255); col[i] = c; what[i] = new Vector2(kind[m.Colour[i]], 0);
                hang[i] = new BoneWeight { boneIndex0 = m.Bone0[i], weight0 = m.Share[i], boneIndex1 = m.Bone1[i], weight1 = 1 - m.Share[i] };
            }
            var mesh = new Mesh { name = name, vertices = pos, normals = nor, colors32 = col };
            mesh.SetUVs(3, what); mesh.boneWeights = hang; mesh.bindposes = binds;
            mesh.SetTriangles(m.Index, 0); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
