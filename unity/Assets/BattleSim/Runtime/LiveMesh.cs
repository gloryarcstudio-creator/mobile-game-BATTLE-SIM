using System.Collections.Generic;
using BattleSim.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BattleSim
{
    /// <summary>A mesh written anew every frame, always into the same lists, so that nothing is thrown away while the battle runs.</summary>
    sealed class LiveMesh
    {
        readonly List<Vector3> pos = new List<Vector3>(), nor = new List<Vector3>(); readonly List<Color32> col = new List<Color32>(); readonly List<Vector2> what = new List<Vector2>();
        readonly string name; readonly bool solid, soft, under; Mesh mesh; GameObject body;
        /// <summary>solid: it casts shadows and catches them. soft: seen through, like dust; under: and below all the rest of it.</summary>
        public LiveMesh(string name, bool solid = false, bool soft = false, bool under = false) { this.name = name; this.solid = solid; this.soft = soft; this.under = under; }

        public void Show(Shape s)
        {
            if (body == null)
            {
                mesh = new Mesh { name = name }; mesh.MarkDynamic(); body = new GameObject(name); body.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = body.AddComponent<MeshRenderer>(); r.sharedMaterial = under ? Materials.Tracks() : soft ? Materials.Dust() : Materials.Body(); r.shadowCastingMode = solid ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = solid || soft;
            }
            bool was = pos.Count > 0; pos.Clear(); nor.Clear(); col.Clear(); what.Clear(); if (was) mesh.Clear(); if (s.Count == 0) return;
            for (int i = 0; i < s.Count; i++)
            {
                pos.Add(new Vector3(s.Pos[i * 3], s.Pos[i * 3 + 1], s.Pos[i * 3 + 2])); nor.Add(new Vector3(s.Normal[i * 3], s.Normal[i * 3 + 1], s.Normal[i * 3 + 2]));
                col.Add(new Color32(s.Colour[i * 4], s.Colour[i * 4 + 1], s.Colour[i * 4 + 2], s.Colour[i * 4 + 3])); what.Add(new Vector2(s.Kind[i] & 15, (s.Kind[i] >> 4) / 15f));
            }
            mesh.indexFormat = s.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16; mesh.SetVertices(pos); mesh.SetNormals(nor); mesh.SetColors(col); mesh.SetUVs(3, what); mesh.SetTriangles(s.Index, 0, false); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
        }

        public void Destroy() { if (body != null) Object.Destroy(body); if (mesh != null) Object.Destroy(mesh); body = null; mesh = null; pos.Clear(); }
    }
}
