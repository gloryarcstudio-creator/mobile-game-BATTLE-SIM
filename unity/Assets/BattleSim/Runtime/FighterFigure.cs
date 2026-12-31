using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using BattleSim.Core;

namespace BattleSim
{
    /// <summary>A fighter on the field: his model moved by FighterMotion, and what covers him (ice, stone, ash, a bubble of gum).</summary>
    sealed class FighterFigure : MonoBehaviour
    {
        /// <summary>How many stand on the field: past CrowdSize everyone who is small on the screen is drawn plainer.</summary>
        public static int Crowd;
        const int CrowdSize = 36;
        const float Sharp = .16f; // a figure taller than this share of the screen always gets the fine mesh

        FighterModels.Kit kit;
        FighterMotion motion;
        Transform rig;
        Transform[] bones;
        Vector3[] sizes;
        SkinnedMeshRenderer skin;
        string type, race;
        float top, late;
        int turn;
        static int turns;
        Transform bubble; // of gum; every other sign on him is drawn by Core/Conjured

        public string Type => type;
        /// <summary>Whose colours he wears (ArmyColours.Key).</summary>
        public int Army { get; private set; }

        public static FighterFigure Make(Fighter f, Transform parent, ArmyColours army) { var fig = Make(f.Def, parent, army); fig.Differ(f.Seed); return fig; }

        /// <summary>A figure for a fighter in a battle, or one that is only placed before it.</summary>
        public static FighterFigure Make(UnitDef def, Transform parent, ArmyColours army)
        {
            if (resting.TryGetValue((def.Id, army.Key), out var idle)) while (idle.Count > 0) { var old = idle.Pop(); rest--; if (old != null) { old.Wake(parent); return old; } } // the scene he rested in may be gone
            var go = new GameObject(def.Name);
            go.transform.SetParent(parent, false);
            var fig = go.AddComponent<FighterFigure>();
            fig.type = def.Id; fig.race = def.Race; fig.turn = turns++; built++; fig.Army = army.Key;
            fig.Build(army);
            return fig;
        }

        /// <summary>Those who have left the field wait behind the scenes to be called again: a figure is half a hundred objects, and an army built anew in one frame is a jerk on a phone.</summary>
        static readonly Dictionary<(string, int), Stack<FighterFigure>> resting = new Dictionary<(string, int), Stack<FighterFigure>>(); static Transform wings; static int rest; const int MostAtRest = 160;

        /// <summary>He leaves the field: behind the scenes, or for good if enough wait there.</summary>
        public void Retire()
        {
            if (kit == null || rest >= MostAtRest) { Destroy(gameObject); return; }
            if (wings == null) { wings = new GameObject("Behind the scenes").transform; wings.gameObject.SetActive(false); }
            transform.SetParent(wings, false); if (!resting.TryGetValue((type, Army), out var idle)) resting[(type, Army)] = idle = new Stack<FighterFigure>(); idle.Push(this); rest++;
        }

        /// <summary>He is called again, as good as new.</summary>
        void Wake(Transform parent)
        {
            transform.SetParent(parent, false); transform.localPosition = Vector3.zero; transform.localRotation = Quaternion.identity; turn = turns++; late = 0; placedOnce = false; seed = 0; kin = Kin.Plain;
            rig.gameObject.SetActive(true); rig.localScale = Vector3.one * kit.Data.Scale; if (bubble != null) bubble.gameObject.SetActive(false); skin.SetPropertyBlock(null);
            skin.sharedMesh = Crowd > CrowdSize ? kit.Plain : kit.Fine; skin.sharedMaterial = Materials.Body(); motion = new FighterMotion(kit.Data, type, turn) { Race = race }; motion.Step(null, 0); Pose();
        }

        /// <summary>An army has changed its colour: those who wait in the old one are not wanted any more.</summary>
        public static void Forget(int army)
        {
            foreach (var q in resting) if (q.Key.Item2 == army) while (q.Value.Count > 0) { var old = q.Value.Pop(); rest--; if (old != null) Destroy(old.gameObject); }
        }
        /// <summary>How many have been built in all, and how many wait.</summary>
        public static (int built, int waiting) Census => (built, rest); static int built;

        Kin kin = Kin.Plain; int seed;
        static MaterialPropertyBlock tint;
        static readonly int SkinId = Shader.PropertyToID("_Skin"), HairId = Shader.PropertyToID("_Hair");

        /// <summary>His own skin, hair, height and breadth, so that a crowd of one kind is not a crowd of twins. The same place gives the same man before the battle and in it.</summary>
        void Differ(int who)
        {
            if (kit == null || who == seed) return; seed = who; kin = Kin.Of(race, type, who, kit.Data);
            if (tint == null) tint = new MaterialPropertyBlock(); tint.Clear();
            tint.SetVector(SkinId, new Vector4(kin.Skin[0], kin.Skin[1], kin.Skin[2], 1)); tint.SetVector(HairId, new Vector4(kin.Hair[0], kin.Hair[1], kin.Hair[2], 1)); skin.SetPropertyBlock(tint);
            rig.localScale = new Vector3(kin.Broad, kin.Tall, kin.Broad) * kit.Data.Scale;
        }

        void Build(ArmyColours army)
        {
            kit = FighterModels.Get(type, army);
            top = 1.8f;
            if (kit == null) return;
            var m = kit.Data; motion = new FighterMotion(m, type, turn) { Race = race }; top = kit.Height;
            rig = new GameObject("Rig").transform; rig.SetParent(transform, false); rig.localScale = Vector3.one * m.Scale;
            bones = new Transform[m.Bones.Length]; sizes = new Vector3[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                var b = m.Bones[i]; var at = b.Parent < 0 ? rig : bones[b.Parent];
                if (b.Pre != null)
                {
                    var p = new GameObject(b.Name + " at").transform; p.SetParent(at, false);
                    p.localPosition = new Vector3(b.Pre[0], b.Pre[1], b.Pre[2]); p.localRotation = new Quaternion(b.Pre[3], b.Pre[4], b.Pre[5], b.Pre[6]); p.localScale = new Vector3(b.Pre[7], b.Pre[8], b.Pre[9]);
                    at = p;
                }
                bones[i] = new GameObject(b.Name).transform; bones[i].SetParent(at, false); sizes[i] = Vector3.one;
            }
            skin = new GameObject("Skin").AddComponent<SkinnedMeshRenderer>();
            skin.transform.SetParent(rig, false);
            skin.bones = bones; skin.rootBone = rig; skin.quality = SkinQuality.Bone2; skin.updateWhenOffscreen = false; skin.skinnedMotionVectors = false;
            skin.lightProbeUsage = LightProbeUsage.Off; skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var box = kit.Fine.bounds; box.Expand(new Vector3(2.4f, 1.6f, 2.4f)); // arms, wings and weapons swing out of the rest pose
            if (type == "pdragon") box.Expand(new Vector3(9, 1, 9)); // his drums trail far behind
            skin.localBounds = box;
            skin.sharedMesh = Crowd > CrowdSize ? kit.Plain : kit.Fine;
            skin.sharedMaterial = Materials.Body();
            motion.Step(null, 0); Pose();
        }

        /// <summary>The bones as FighterMotion has them.</summary>
        void Pose()
        {
            var poses = motion.Bones;
            for (int i = 0; i < bones.Length; i++)
            {
                var p = poses[i]; var b = bones[i];
                b.localPosition = new Vector3(p.X, p.Y, p.Z);
                b.localRotation = FighterModels.Turn(p.RX, p.RY, p.RZ);
                var s = p.Off ? Vector3.zero : new Vector3(p.SX, p.SY, p.SZ);
                if (s != sizes[i]) b.localScale = sizes[i] = s;
            }
        }

        /// <summary>Moves on by dt; a plain figure in a crowd is posed every other frame.</summary>
        void Move(Fighter f, float dt, bool won)
        {
            late += dt;
            if (skin.sharedMesh == kit.Plain && Crowd > CrowdSize && (Time.frameCount + turn & 1) != 0) return;
            motion.Step(f, late, won); late = 0;
            Pose();
        }

        /// <summary>Placed before the battle: stands and looks about.</summary>
        public void Stand(double x, double z, double face, double sunk = 0)
        {
            Differ(Kin.Seed(x, z, face > 1 ? 0 : 1));
            transform.position = new Vector3((float)x, -(float)sunk, (float)z);
            transform.rotation = Quaternion.Euler(0, (float)face * Mathf.Rad2Deg, 0);
        }

        /// <summary>Put on the field just now, or after so many seconds: drops down and lands.</summary>
        public void Land(UnitDef def, float after) { if (motion == null) return; motion.Land(def.Mass, def.Has("fly"), after); motion.Step(null, 0); Pose(); }
        /// <summary>The battle begins: he who stood here before it goes into it as he is. False if this is not he.</summary>
        public bool Enlist(Fighter f, Transform parent)
        {
            var p = transform.position; if (type != f.Def.Id || Mathf.Abs(p.x - (float)f.X) + Mathf.Abs(p.z - (float)f.Z) > .01f) return false;
            transform.SetParent(parent, true); Differ(f.Seed); motion?.Wade(-p.y); placedOnce = true; return true;
        }
        /// <summary>Taken off the field: hops up and is gone; destroy him once Left is true.</summary>
        public void Leave() => motion?.Leave();
        /// <summary>He is to stand and wait for the foe.</summary>
        public bool Ordered { set { if (motion != null) motion.Ordered = value; } }
        public bool Left => motion == null || motion.Left;
        public float Tall => top;
        /// <summary>True once, when his feet come down.</summary>
        public bool Touched => motion != null && motion.Touched;
        /// <summary>Something heavy came down beside him.</summary>
        public void Start(double how, double after) => motion?.Start(how, after);

        public void Idle(float dt)
        {
            if (kit == null) return;
            Detail(); Move(null, dt, false);
        }

        /// <summary>The fine mesh for whoever is big enough on the screen, or while few stand on the field.</summary>
        void Detail()
        {
            if ((Time.frameCount + turn) % 15 != 0) return;
            bool fine = Crowd <= CrowdSize;
            var cam = Camera.main;
            if (!fine && cam != null) fine = top / (2 * Vector3.Distance(cam.transform.position, transform.position) * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad)) > Sharp;
            var mesh = fine ? kit.Fine : kit.Plain;
            if (skin.sharedMesh != mesh) skin.sharedMesh = mesh;
        }

        public void Sync(Fighter f, float dt, bool won)
        {
            // the battle runs in steps of its own: glide between them, but jump where he was sent or blinked away
            double px = f.X, py = f.Y, pz = f.Z; motion?.Place(f, out px, out py, out pz); var to = new Vector3((float)px, (float)py - (motion == null ? 0 : motion.Sunk), (float)pz); double looks = f.Face; if (motion != null) { var eye = won && Camera.main != null ? Camera.main.transform.position : Vector3.zero; looks = motion.Facing(f, dt, won, eye.x, eye.z); }
            var face = Quaternion.Euler(0, (float)looks * Mathf.Rad2Deg, 0); float glide = 1 - Mathf.Exp(-dt * 34);
            bool jump = !placedOnce || (to - transform.position).sqrMagnitude > 4; placedOnce = true;
            transform.position = jump ? to : Vector3.Lerp(transform.position, to, glide);
            transform.rotation = jump ? face : Quaternion.Slerp(transform.rotation, face, glide);
            if (kit == null) return;
            bool frozen = f.StoneT > 0 || f.IceT > 0;
            Detail();
            if (!frozen || f.Dead) Move(f, dt, won); // else the pose is held
            float k = kit.Data.Scale * Size(f);
            rig.localScale = new Vector3(k * kin.Broad, k * kin.Tall, k * kin.Broad * (f.Paper ? .45f : 1)); // a paper copy is a flat cut-out
            bool seen = f.Dead || !(f.Under && f.Inside == null || f.Hidden || f.FrogT > 0 || f.TortBy != null || motion.Swallowed(f)); // underground, in hiding, a frog, in a cake, swallowed
            if (rig.gameObject.activeSelf != seen) rig.gameObject.SetActive(seen);
            skin.sharedMaterial = Cover(f);
            Afloat(f);
        }

        /// <summary>The light that gathers at the head of his staff before a spell.</summary>
        public void Conjure(Effects to, float time)
        {
            if (motion == null || motion.Gathered < .04 || !rig.gameObject.activeSelf || skin.sharedMesh == kit.Plain || !motion.StaffHead(out double x, out double y, out double z)) return;
            var p = rig.TransformPoint(new Vector3((float)x, (float)y, (float)z)); to.Gather(p.x, p.y, p.z, motion.Gathered, motion.Hue, time);
        }

        /// <summary>How big he is just now.</summary>
        static float Size(Fighter f)
        {
            float k = (f.Raged ? 1.08f : 1) * (1 + .05f * f.Feast); // a raging orc swells up; a devourer grows with each foe he eats
            if (f.ShrT > 0) k *= (float)f.ShrS; // shrunk by a fairy spark
            if (f.Budded) k *= .84f; // a slime that split is a little smaller
            if (f.MrgL > 0) k *= 1 + (float)f.Def.Stat("mergeS") * f.MrgL; // drops merged into this one
            if (f.TallN > 0) k *= 1 + .045f * f.TallN; // a bamboo man grows taller
            if (f.Shifted) k *= 1.15f; // a werewolf turned
            return k;
        }

        Material Cover(Fighter f)
        {
            float hit = motion.Flash;
            if (f.Dead) return Materials.Body(f.Paper ? Coat.Paper : Coat.Ash, f.Paper ? 1 : Mathf.Max(.5f, motion.Fallen), motion.Fallen < .4f ? hit : 0);
            if (f.StoneT > 0) return Materials.Body(Coat.Stone);
            if (f.IceT > 0) return Materials.Body(Coat.Ice, 1, hit);
            if (f.Def.Has("decoy")) return Materials.Body(Coat.Gold, 1, hit, .55f); // a mirage shimmers
            if (f.BurnT > 0) return Materials.Body(Coat.Fire, .35f + .65f * Mathf.PerlinNoise(Time.time * 9, turn * 3.7f), hit);
            if (f.Paper) return Materials.Body(Coat.Paper, 1, hit);
            if (f.VenomT > 0) return Materials.Body(Coat.Venom, 1, hit); // green about the gills
            if (f.Raged) return Materials.Body(Coat.Rage, motion.Flush, hit); // red with rage
            double worn = f.MoonT > 0 || type == "ghost" ? 0 : FighterMotion.Worn(f); if (worn > .05) return Materials.Body(Coat.Worn, (float)worn, hit); // dust and soot of the fight
            return Materials.Body(Coat.None, 1, hit, f.MoonT > 0 ? .8f : type == "ghost" ? .8f : 1);
        }

        /// <summary>The see-through bubble a gum-thrower lifts him in.</summary>
        void Afloat(Fighter f)
        {
            bool on = !f.Dead && f.GumT > 0;
            if (bubble == null)
            {
                if (!on) return;
                bubble = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform; Destroy(bubble.GetComponent<Collider>()); bubble.SetParent(transform, false);
                var r = bubble.GetComponent<Renderer>(); r.sharedMaterial = Bubble; r.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (bubble.gameObject.activeSelf != on) bubble.gameObject.SetActive(on); if (!on) return;
            float size = (float)f.R * 2.2f + top * .7f, t = Time.time * 5 + turn; bubble.localPosition = new Vector3(0, top * .5f, 0); bubble.localScale = new Vector3(size * (1 + .04f * Mathf.Sin(t)), size * (1 - .04f * Mathf.Sin(t)), size * (1 + .04f * Mathf.Sin(t)));
        }

        static Material bubbleM;
        static Material Bubble
        {
            get
            {
                if (bubbleM != null) return bubbleM;
                bubbleM = new Material(Materials.Get(BattleView.Hex(0xff8fc8)));
                if (bubbleM.HasProperty("_Fade")) { bubbleM.SetFloat("_Fade", .4f); bubbleM.EnableKeyword("_FADE_ON"); }
                return bubbleM;
            }
        }

        bool placedOnce;
    }
}
