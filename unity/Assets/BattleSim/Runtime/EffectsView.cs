using System.Collections.Generic;
using BattleSim.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BattleSim
{
    /// <summary>Draws the battle's Effects: all the sparks, dust and flames as one mesh, written anew each frame into the same lists.</summary>
    sealed class EffectsView
    {
        public readonly Effects Effects = new Effects();
        readonly List<Vector3> pos = new List<Vector3>(), nor = new List<Vector3>(); readonly List<Color32> col = new List<Color32>(); readonly List<Vector2> what = new List<Vector2>();
        Mesh mesh; GameObject body;

        public void Step(Battle b, float dt, Vector3 eye)
        {
            if (body == null)
            {
                mesh = new Mesh { name = "Effects" }; mesh.MarkDynamic(); body = new GameObject("Effects"); body.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = body.AddComponent<MeshRenderer>(); r.sharedMaterial = Materials.Body(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            }
            if (dt > 0) Effects.Step(b, Mathf.Min(dt, .1f)); Effects.Draw(eye.x, eye.y, eye.z); Fill();
        }

        public void Clear() { if (Effects.Count == 0 && pos.Count == 0) return; Effects.Clear(); if (mesh != null) mesh.Clear(); pos.Clear(); }
        public void Destroy() { if (body != null) Object.Destroy(body); if (mesh != null) Object.Destroy(mesh); body = null; mesh = null; }

        void Fill()
        {
            var s = Effects.Shape; pos.Clear(); nor.Clear(); col.Clear(); what.Clear();
            for (int i = 0; i < s.Count; i++)
            {
                pos.Add(new Vector3(s.Pos[i * 3], s.Pos[i * 3 + 1], s.Pos[i * 3 + 2])); nor.Add(new Vector3(s.Normal[i * 3], s.Normal[i * 3 + 1], s.Normal[i * 3 + 2]));
                col.Add(new Color32(s.Colour[i * 4], s.Colour[i * 4 + 1], s.Colour[i * 4 + 2], s.Colour[i * 4 + 3])); what.Add(new Vector2(s.Kind[i], 0));
            }
            mesh.Clear(); if (s.Count == 0) return;
            mesh.SetVertices(pos); mesh.SetNormals(nor); mesh.SetColors(col); mesh.SetUVs(3, what); mesh.SetTriangles(s.Index, 0, false); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
        }
    }
}
