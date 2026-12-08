using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>
    /// u3 demo: plays a battle of the C# core on screen. Builds everything it needs at start (island, sea, light, camera,
    /// placeholder low-poly fighters), steps the battle at 60 steps a second and moves the figures to match.
    /// Real models, the HUD and placing the army come in later steps.
    /// </summary>
    public sealed class BattleView : MonoBehaviour
    {
        [Tooltip("Seed of the first battle; each «Новый бой» takes the next one.")]
        public uint seed = 1;
        [Range(0.25f, 4f)] public float speed = 1f;

        static readonly Color Blue = Hex(0x3d6fd6), Red = Hex(0xd6463d), Corpse = Hex(0x6b6b6b);

        Battle battle;
        double acc;
        float overFor;
        readonly Dictionary<Fighter, FighterFigure> figures = new Dictionary<Fighter, FighterFigure>();
        readonly List<Transform> arrowPool = new List<Transform>();
        Transform root;
        GUIStyle big;

        void Start()
        {
            Application.targetFrameRate = 60;
            BuildWorld();
            NewBattle();
        }

        /// <summary>The demo armies: blue brawlers and archers against red shields, brawlers and herbalists.</summary>
        static IEnumerable<Placement> DemoSetup()
        {
            for (int i = 0; i < 8; i++) yield return new Placement("brawler", 0, -7 + i * 2, 6);
            for (int i = 0; i < 4; i++) yield return new Placement("archer", 0, -3 + i * 2, 11);
            for (int i = 0; i < 3; i++) yield return new Placement("shield", 1, -2 + i * 2, -6);
            for (int i = 0; i < 5; i++) yield return new Placement("brawler", 1, -4 + i * 2, -8);
            for (int i = 0; i < 2; i++) yield return new Placement("healer", 1, -1 + i * 2, -11);
        }

        void NewBattle()
        {
            if (root != null) Destroy(root.gameObject);
            root = new GameObject("Battle").transform;
            figures.Clear();
            arrowPool.Clear();
            battle = new Battle(GameDataLoader.Data, seed++);
            foreach (var p in DemoSetup()) battle.Add(p);
            acc = 0; overFor = 0;
        }

        void Update()
        {
            if (battle == null) return;
            if (!battle.Over || battle.Time < .1)
            {
                acc += Time.deltaTime * speed;
                int steps = 0;
                while (acc >= Battle.Step && steps < 8) { battle.Tick(); acc -= Battle.Step; steps++; }
                if (steps == 8) acc = 0; // a long frame: let the battle fall behind rather than stall the phone
            }
            else overFor += Time.deltaTime;
            SyncFighters();
            SyncArrows();
        }

        void SyncFighters()
        {
            foreach (var f in battle.Fighters)
            {
                if (!figures.TryGetValue(f, out var fig)) figures[f] = fig = FighterFigure.Make(f, root, f.Team == 0 ? Blue : Red);
                fig.Sync(f, Time.deltaTime, Corpse);
            }
            foreach (var gone in figures.Keys.Where(f => f.Removed).ToList())
            {
                Destroy(figures[gone].gameObject);
                figures.Remove(gone);
            }
        }

        void SyncArrows()
        {
            var arrows = battle.Arrows;
            while (arrowPool.Count < arrows.Count)
            {
                var a = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(a.GetComponent<Collider>());
                a.name = "Arrow";
                a.transform.SetParent(root, false);
                a.transform.localScale = new Vector3(.06f, .06f, .7f);
                a.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0x8a5a2b));
                arrowPool.Add(a.transform);
            }
            for (int i = 0; i < arrowPool.Count; i++)
            {
                bool on = i < arrows.Count;
                arrowPool[i].gameObject.SetActive(on);
                if (!on) continue;
                var p = arrows[i];
                // the prototype's arc: from bow height down to the ground, with a peak that grows with the distance
                float s = (float)p.Progress, dist = (float)Battle.Hypot(p.TX - p.SX, p.TZ - p.SZ), peak = dist * .24f + 1;
                Vector3 At(float t) => new Vector3(Mathf.Lerp((float)p.SX, (float)p.TX, t), 1.35f * (1 - t) + peak * 4 * t * (1 - t), Mathf.Lerp((float)p.SZ, (float)p.TZ, t));
                var pos = At(s);
                arrowPool[i].position = pos;
                var ahead = At(Mathf.Min(1, s + .02f)) - pos;
                if (ahead.sqrMagnitude > 1e-6f) arrowPool[i].rotation = Quaternion.LookRotation(ahead);
            }
        }

        void OnGUI()
        {
            if (big == null) big = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height / 28f), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = true };
            float h = Screen.height / 14f, w = Screen.width / 3.2f;
            int b = battle.Alive(0).Count, r = battle.Alive(1).Count;
            GUI.Label(new Rect(0, h * .3f, Screen.width, h), $"<color=#3d6fd6>{b}</color>  :  <color=#d6463d>{r}</color>   {battle.Time:F0} с", big);
            if (battle.Over && overFor > .5f)
            {
                string text = b > 0 && r == 0 ? "Победа синих!" : r > 0 && b == 0 ? "Победа красных!" : "Ничья";
                GUI.Label(new Rect(0, Screen.height * .4f, Screen.width, h * 1.5f), text, big);
            }
            var bs = new GUIStyle(GUI.skin.button) { fontSize = big.fontSize * 2 / 3 };
            if (GUI.Button(new Rect(Screen.width * .05f, Screen.height - h * 1.3f, w, h), "Новый бой", bs)) NewBattle();
            if (GUI.Button(new Rect(Screen.width * .95f - w, Screen.height - h * 1.3f, w, h), $"Скорость ×{speed:0.#}", bs)) speed = speed >= 2 ? 1 : 2;
        }

        void BuildWorld()
        {
            var island = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            island.name = "Island";
            float d = (float)Battle.IslandRadius * 2;
            island.transform.localScale = new Vector3(d, 1.5f, d);
            island.transform.position = new Vector3(0, -1.5f, 0);
            island.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0x7cc35a));

            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "Sea";
            sea.transform.localScale = new Vector3(40, 1, 40);
            sea.transform.position = new Vector3(0, (float)Battle.WaterY, 0);
            sea.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0x2f8fd0));

            if (FindAnyObjectByType<Light>() == null)
            {
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = 1.2f;
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            }

            var cam = Camera.main;
            if (cam == null) cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex(0x9fd6f2);
            cam.fieldOfView = 45;
            // the blue side (z > 0) is the player's: it stands nearest the camera, at the bottom of the screen
            bool portrait = Screen.height > Screen.width;
            cam.transform.position = portrait ? new Vector3(0, 62, 46) : new Vector3(0, 38, 34);
            cam.transform.LookAt(new Vector3(0, 0, 1));
        }

        internal static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}
