using System.Collections.Generic;
using BattleSim.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BattleSim
{
    /// <summary>Draws a field's own things (Core/Fixtures): what stands still as two meshes, the pools, each moving piece as an object of its own, and one live mesh for rain, steam and flames.</summary>
    sealed class FixturesView
    {
        readonly List<Mesh> made = new List<Mesh>(); readonly LiveMesh air = new LiveMesh("Air"), people = new LiveMesh("People");
        readonly List<Transform> pools = new List<Transform>(), parts = new List<Transform>(); readonly List<Renderer> skins = new List<Renderer>(); readonly List<int> tints = new List<int>();
        /// <summary>The onlookers move less often, to spare a slow device.</summary>
        public bool Calm;
        /// <summary>How brightly lightning lights the field up now.</summary>
        public float Flash { get; private set; }
        Transform root; Fixtures things; string shown; float clock;

        /// <summary>Builds the field's things in this look; nothing happens if they stand already.</summary>
        public void Show(Field f, Look look, Scenery scenery, Effects fx)
        {
            string key = f.Id + "/" + look.Id; if (key == shown && root != null) return;
            Clear(); shown = key; root = new GameObject("Fixtures " + key).transform; things = new Fixtures(f, look, GameDataLoader.Props("fixtures"), scenery.GroundAt) { Fx = fx };
            Piece("Standing", root, Made(things.Stand, "Standing"), Materials.Standing(Color.white), true, true); Piece("Flat", root, Made(things.Flat, "Flat"), Materials.Body(), false, true);
            foreach (var (s, rgb, molten) in things.Pools) pools.Add(Piece("Pool", root, Made(s, "Pool"), Materials.Water(BattleView.Hex(rgb), molten ? Materials.Wet.Lava : Materials.Wet.Pool), false, false));
            var meshes = new Dictionary<Shape, Mesh>(); var at = new Dictionary<Fixtures.Part, Transform>();
            foreach (var p in things.Parts)
            {
                if (!meshes.TryGetValue(p.Shape, out var m)) meshes[p.Shape] = m = Made(p.Shape, p.Name);
                var t = Piece(p.Name, p.On != null ? at[p.On] : root, m, Materials.Standing(BattleView.Hex(p.Tint)), p.Casts, true); at[p] = t; parts.Add(t); skins.Add(t.GetComponent<Renderer>()); tints.Add(p.Tint);
            }
            things.Stand.Free(); things.Flat.Free(); foreach (var q in things.Pools) q.shape.Free(); foreach (var s in meshes.Keys) s.Free(); // the meshes hold it now
        }

        /// <summary>Everything where the battle has it now (none: while placing).</summary>
        public void Step(Battle b, float dt)
        {
            if (root == null) return; clock += dt; things.Calm = Calm; things.Pose(b, clock, dt);
            for (int i = 0; i < parts.Count; i++)
            {
                var p = things.Parts[i]; var t = parts[i]; if (t.gameObject.activeSelf != p.Shown) t.gameObject.SetActive(p.Shown); if (!p.Shown) continue;
                t.localPosition = new Vector3((float)p.X, (float)p.Y, (float)p.Z); t.localRotation = Quaternion.Euler((float)p.Tilt * Mathf.Rad2Deg, (float)p.Yaw * Mathf.Rad2Deg, (float)p.Roll * Mathf.Rad2Deg); t.localScale = new Vector3((float)p.SX, (float)p.SY, (float)p.SZ);
                if (tints[i] != p.Tint) { tints[i] = p.Tint; skins[i].sharedMaterial = Materials.Standing(BattleView.Hex(p.Tint)); }
            }
            foreach (var q in things.Level) pools[q.Key].localPosition = new Vector3(0, (float)q.Value, 0);
            air.Show(things.Air); if (things.People != null && things.Moved) people.Show(things.People); Flash = (float)things.Flash; Materials.Gale((float)things.Gale); FighterMotion.Gale = things.Gale;
        }

        public void Clear()
        {
            if (root != null) Object.Destroy(root.gameObject); foreach (var m in made) Object.Destroy(m);
            made.Clear(); pools.Clear(); parts.Clear(); skins.Clear(); tints.Clear(); air.Destroy(); people.Destroy(); Flash = 0; Materials.Gale(0); FighterMotion.Gale = 0; root = null; things = null; shown = null;
        }

        Mesh Made(Shape s, string name) { var m = SceneryView.MeshOf(s, name); made.Add(m); return m; }
        static Transform Piece(string name, Transform on, Mesh mesh, Material skin, bool casts, bool catches)
        {
            var g = new GameObject(name); g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = skin; r.shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off; r.receiveShadows = catches; return g.transform;
        }
    }
}
