using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BattleSim
{
    /// <summary>Draws a Scenery: one mesh each for the ground, the grass, what stands on it and the far scenery; the sea with foam at the shores, the sky, drifting clouds.</summary>
    sealed class SceneryView
    {
        readonly List<Mesh> made = new List<Mesh>();
        Transform root, clouds, dome, sea;
        string shown;
        /// <summary>What stands now (its shapes are emptied once their meshes are made; the ground's colours can still be asked for).</summary>
        public Scenery Scenery { get; private set; }

        /// <summary>Builds the field in this look; nothing happens if it stands already. stage: as the menu shows it.</summary>
        public void Show(Field f, Look look, bool stage = false)
        {
            string key = f.Id + "/" + look.Id + (stage ? "/menu" : ""); if (key == shown && root != null) return;
            Clear(); shown = key;
            var s = Scenery = new Scenery(f, look, GameDataLoader.Props(look.Id), stage ? Diorama.Open : (System.Func<double, double, bool>)null); root = new GameObject("Scenery " + key).transform; var own = Materials.Body();
            Part("Ground", s.Ground, own, false, true); Part("Grass", s.Cover, own, false, true); Part("Trees", s.Stand, Materials.Standing(Color.white), true, true); Part("Far", s.Far, own, false, false);
            clouds = Part("Clouds", s.Clouds, own, false, false); dome = Part("Sky", s.Dome, own, false, false);
            sea = GameObject.CreatePrimitive(PrimitiveType.Plane).transform; sea.name = "Sea"; Object.Destroy(sea.GetComponent<Collider>()); sea.SetParent(root);
            sea.localScale = new Vector3(60, 1, 60); sea.position = new Vector3(0, (float)Battle.WaterY, 0);
            var r = sea.GetComponent<Renderer>(); r.sharedMaterial = Materials.Water(BattleView.Hex(look.Water), (Materials.Wet)look.Sea); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            Materials.Shores(f.Circles.Select(c => new Vector4((float)c.X, (float)c.Z, (float)(c.R * Core.Scenery.Foot), 0)).ToArray());
            foreach (var q in new[] { s.Ground, s.Cover, s.Stand, s.Far, s.Clouds, s.Dome }) q.Free();
        }

        public void Clear()
        {
            if (root != null) Object.Destroy(root.gameObject);
            foreach (var m in made) Object.Destroy(m); made.Clear(); root = null; shown = null;
        }

        /// <summary>The sky and the sea go with the camera, the clouds with the wind.</summary>
        public void Tick(Vector3 eye)
        {
            if (root == null) return;
            var at = new Vector3(eye.x, (float)Battle.WaterY, eye.z); if (dome) dome.position = at;
            if (clouds) clouds.rotation = Quaternion.Euler(0, Time.time * .35f % 360, 0);
        }

        Transform Part(string name, Shape s, Material m, bool casts, bool catches)
        {
            if (s.Count == 0) return null;
            var g = new GameObject(name); g.transform.SetParent(root); var mesh = MeshOf(s, name); made.Add(mesh); g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = catches;
            return g.transform;
        }

        public static Mesh MeshOf(Shape s, string name)
        {
            int n = s.Count; var pos = new Vector3[n]; var nor = new Vector3[n]; var col = new Color32[n]; var what = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                pos[i] = new Vector3(s.Pos[i * 3], s.Pos[i * 3 + 1], s.Pos[i * 3 + 2]); nor[i] = new Vector3(s.Normal[i * 3], s.Normal[i * 3 + 1], s.Normal[i * 3 + 2]);
                col[i] = new Color32(s.Colour[i * 4], s.Colour[i * 4 + 1], s.Colour[i * 4 + 2], s.Colour[i * 4 + 3]); what[i] = new Vector2(s.Kind[i] & 15, (s.Kind[i] >> 4) / 15f);
            }
            var mesh = new Mesh { name = name, indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = pos, normals = nor, colors32 = col };
            mesh.SetUVs(3, what); mesh.SetTriangles(s.Index, 0); mesh.RecalculateBounds(); mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
