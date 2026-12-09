using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>
    /// The level screen: set up the army on your half of the island (tap or paint a line, within the gold budget),
    /// press «В бой!», watch the battle of the C# core, get the stars, and go again with the same army.
    /// Builds everything it needs at start (island, sea, light, camera, placeholder low-poly fighters).
    /// Real models and the proper HUD come in later steps; the controls are IMGUI for now.
    /// </summary>
    public sealed class BattleView : MonoBehaviour
    {
        [Tooltip("Seed of the first battle; each new battle takes the next one.")]
        public uint seed = 1;
        [Range(0.25f, 4f)] public float speed = 1f;

        static readonly Color Blue = Hex(0x3d6fd6), Red = Hex(0xd6463d), Corpse = Hex(0x6b6b6b);
        static readonly Color GhostOk = Hex(0x3fae5a), GhostBad = Hex(0xd6463d), GhostErase = Hex(0xf2b632);

        enum Mode { Place, Battle }
        Mode mode;
        Level level;
        Army army;
        string selected;
        bool erase;
        readonly Stack<List<Placement>> undo = new Stack<List<Placement>>();
        List<Placement> stroke;
        Vector2? lastPaint;
        string toast; float toastFor;

        Battle battle;
        double acc;
        float overFor;
        readonly Dictionary<Fighter, FighterFigure> figures = new Dictionary<Fighter, FighterFigure>();
        readonly List<FighterFigure> placed = new List<FighterFigure>();
        int placedFor = -1;
        readonly List<Transform> arrowPool = new List<Transform>();
        Transform root, ghost, zoneMark;
        GUIStyle big, small, button;

        void Start()
        {
            Application.targetFrameRate = 60;
            var data = GameDataLoader.Data;
            level = Level.First(data);
            army = new Army(data, level.Budget);
            army.Units.AddRange(level.Enemy);
            selected = level.Unlock[0];
            BuildWorld();
            ToPlacement();
        }

        void ToPlacement()
        {
            mode = Mode.Place;
            ClearBattle();
            placedFor = -1;
            zoneMark.gameObject.SetActive(true);
        }

        void StartBattle()
        {
            if (army.Units.All(u => u.Team != 0)) { Toast("Поставь хотя бы одного бойца"); return; }
            mode = Mode.Battle;
            foreach (var f in placed) Destroy(f.gameObject);
            placed.Clear();
            ghost.gameObject.SetActive(false);
            zoneMark.gameObject.SetActive(false);
            ClearBattle();
            battle = new Battle(GameDataLoader.Data, seed++);
            foreach (var p in army.Units) battle.Add(p);
            acc = 0; overFor = 0;
        }

        void ClearBattle()
        {
            if (root != null) Destroy(root.gameObject);
            root = new GameObject("Battle").transform;
            figures.Clear();
            arrowPool.Clear();
            battle = null;
        }

        void Update()
        {
            if (toastFor > 0) toastFor -= Time.deltaTime;
            if (mode == Mode.Place) { SyncPlaced(); return; }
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

        /// <summary>Placed fighters stand as figures, rebuilt whenever the army changes.</summary>
        void SyncPlaced()
        {
            int version = army.Units.Count;
            foreach (var u in army.Units) version = unchecked(version * 31 + u.X.GetHashCode() * 7 + u.Z.GetHashCode());
            if (version == placedFor) return;
            placedFor = version;
            foreach (var f in placed) Destroy(f.gameObject);
            placed.Clear();
            var data = GameDataLoader.Data;
            foreach (var u in army.Units)
            {
                var fig = FighterFigure.Make(data.Unit(u.Type), root, u.Team == 0 ? Blue : Red);
                fig.Stand(u.X, u.Z, u.Team == 0 ? Mathf.PI : 0);
                placed.Add(fig);
            }
        }

        // ---- placing by tap or by painting a line (the prototype's paintAt) ----

        /// <summary>Where a screen point (GUI coordinates) meets the ground, if it does.</summary>
        bool Ground(Vector2 gui, out Vector2 at)
        {
            at = default;
            var ray = Camera.main.ScreenPointToRay(new Vector3(gui.x, Screen.height - gui.y, 0));
            if (ray.direction.y >= -1e-4f) return false;
            float t = -ray.origin.y / ray.direction.y;
            var p = ray.origin + ray.direction * t;
            at = new Vector2(p.x, p.z);
            return true;
        }

        void PaintAt(Vector2 at, bool first)
        {
            if (first) { stroke = new List<Placement>(); lastPaint = null; }
            if (erase)
            {
                army.EraseAt(0, at.x, at.y);
                return;
            }
            if (lastPaint.HasValue && Vector2.Distance(lastPaint.Value, at) < army.PaintGap(selected)) return;
            var why = army.Place(0, selected, at.x, at.y);
            if (why == PlaceCheck.Ok) { stroke.Add(army.Units[army.Units.Count - 1]); lastPaint = at; }
            else if (first) Toast(why == PlaceCheck.Gold ? "Не хватает золота" : why == PlaceCheck.Busy ? "Тут уже кто-то стоит" : "Ставь бойцов на своей половине");
        }

        void EndPaint()
        {
            if (stroke != null && stroke.Count > 0) undo.Push(stroke);
            stroke = null;
        }

        void Undo()
        {
            if (undo.Count == 0) return;
            foreach (var p in undo.Pop()) army.Units.Remove(p);
        }

        void ShowGhost(Vector2 at)
        {
            var why = erase ? (army.InZone(0, at.x, at.y) ? PlaceCheck.Ok : PlaceCheck.Zone) : army.Check(0, selected, at.x, at.y);
            float s = erase ? .7f : (float)GameDataLoader.Data.Unit(selected).Radius * 1.3f;
            ghost.gameObject.SetActive(true);
            ghost.position = new Vector3(at.x, .09f, at.y);
            ghost.localScale = new Vector3(s * 2, .02f, s * 2);
            ghost.GetComponent<Renderer>().sharedMaterial = Materials.Get(erase ? GhostErase : why == PlaceCheck.Ok ? GhostOk : GhostBad);
        }

        void Toast(string text) { toast = text; toastFor = 1.6f; }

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
            if (big == null)
            {
                int fs = Mathf.RoundToInt(Mathf.Min(Screen.height, Screen.width * 1.6f) / 30f);
                big = new GUIStyle(GUI.skin.label) { fontSize = fs, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = true, wordWrap = true };
                small = new GUIStyle(big) { fontSize = fs * 2 / 3, fontStyle = FontStyle.Normal };
                button = new GUIStyle(GUI.skin.button) { fontSize = fs * 2 / 3, richText = true, wordWrap = true };
            }
            float h = Screen.height / 14f, W = Screen.width, H = Screen.height;
            if (toastFor > 0) GUI.Label(new Rect(0, H * .22f, W, h), toast, small);
            if (mode == Mode.Place) PlaceGUI(W, H, h); else BattleGUI(W, H, h);
        }

        void PlaceGUI(float W, float H, float h)
        {
            var data = GameDataLoader.Data;
            int spent = army.Spent;
            GUI.Label(new Rect(0, h * .2f, W, h), $"{level.Name}   золото {spent} / {level.Budget}", big);
            GUI.Label(new Rect(W * .05f, h * 1.1f, W * .9f, h * .9f), $"★★ если потратишь ≤ {level.Stars[0]} · ★★★ ≤ {level.Stars[1]}", small);

            // the cards: one per fighter the level allows, then the eraser
            var cards = level.Unlock;
            float cw = W / (cards.Length + 1.4f), top = H - h * 2.9f;
            for (int i = 0; i < cards.Length; i++)
            {
                var d = data.Unit(cards[i]);
                bool on = !erase && selected == cards[i];
                string label = (on ? "<b>▶ " : "") + d.Name + (on ? "</b>" : "") + $"\n{d.Cost} зол.";
                if (GUI.Button(new Rect(i * cw + 4, top, cw - 8, h * 1.3f), label, button)) { selected = cards[i]; erase = false; }
            }
            if (GUI.Button(new Rect(cards.Length * cw + 4, top, W - cards.Length * cw - 8, h * 1.3f), erase ? "<b>▶ Стереть</b>" : "Стереть", button)) erase = !erase;

            float bw = W / 3.3f, y = H - h * 1.4f;
            if (GUI.Button(new Rect(W * .03f, y, bw * .8f, h), "Отменить", button)) Undo();
            if (GUI.Button(new Rect(W * .03f + bw * .85f, y, bw * .8f, h), "Очистить", button)) { army.Units.RemoveAll(u => u.Team == 0); undo.Clear(); }
            if (GUI.Button(new Rect(W * .97f - bw * 1.2f, y, bw * 1.2f, h), "<b>В бой!</b>", button)) { StartBattle(); return; }

            // a press on the field, below the title and above the cards, places (or erases) fighters
            var e = Event.current;
            bool field = e.mousePosition.y > h * 2 && e.mousePosition.y < top - 4;
            if (!field) { if (e.type == EventType.MouseUp) EndPaint(); return; }
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag || e.type == EventType.MouseMove) && Ground(e.mousePosition, out var at))
            {
                ShowGhost(at);
                if (e.type == EventType.MouseDown) { PaintAt(at, true); e.Use(); }
                else if (e.type == EventType.MouseDrag && stroke != null) { PaintAt(at, false); e.Use(); }
            }
            if (e.type == EventType.MouseUp) { EndPaint(); ghost.gameObject.SetActive(false); }
        }

        void BattleGUI(float W, float H, float h)
        {
            int b = battle.Alive(0).Count, r = battle.Alive(1).Count;
            GUI.Label(new Rect(0, h * .3f, W, h), $"<color=#3d6fd6>{b}</color>  :  <color=#d6463d>{r}</color>   {battle.Time:F0} с", big);
            float bw = W / 3.2f, y = H - h * 1.3f;
            if (battle.Over && overFor > .5f)
            {
                bool won = b > 0 && r == 0;
                int stars = level.StarsFor(won, army.Spent);
                string text = won ? "Победа!" : r > 0 && b == 0 ? "Поражение" : "Ничья";
                string starLine = won ? new string('★', stars) + new string('☆', 3 - stars) + $"\nпотрачено {army.Spent} золота" : "Попробуй другую расстановку";
                GUI.Label(new Rect(0, H * .36f, W, h * 1.3f), text, big);
                GUI.Label(new Rect(0, H * .36f + h * 1.3f, W, h * 1.6f), starLine, small);
                if (GUI.Button(new Rect(W * .5f - bw * .6f, y, bw * 1.2f, h), "<b>К расстановке</b>", button)) ToPlacement();
                return;
            }
            if (GUI.Button(new Rect(W * .05f, y, bw, h), "Сдаться", button)) ToPlacement();
            if (GUI.Button(new Rect(W * .95f - bw, y, bw, h), $"Скорость ×{speed:0.#}", button)) speed = speed >= 2 ? 1 : 2;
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

            ghost = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
            ghost.name = "Ghost";
            Destroy(ghost.GetComponent<Collider>());
            ghost.gameObject.SetActive(false);

            // the blue set-up zone, a pale square on the grass
            var z = Army.IslandZones[0];
            zoneMark = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            zoneMark.name = "Zone";
            Destroy(zoneMark.GetComponent<Collider>());
            zoneMark.localScale = new Vector3((float)(z.X1 - z.X0), .02f, (float)(z.Z1 - z.Z0));
            zoneMark.position = new Vector3((float)(z.X0 + z.X1) / 2, .01f, (float)(z.Z0 + z.Z1) / 2);
            zoneMark.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0x9bd67e));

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
