using UnityEngine;
using UnityEngine.Rendering;
using BattleSim.Core;

namespace BattleSim
{
    /// <summary>A fighter on the field: his model moved by FighterMotion, what covers him (ice, stone, ash), and the signs of what has been done to him.</summary>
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
        string type;
        float top, late;
        int turn;
        static int turns;
        // the signs over his head and round his feet, each made when first needed
        Transform heart, mark, daze, hush, stink, ward, moon, star, lag, alarm, roots, burr, rash, shards, lnk, crystals, frog, moonlit, dust, bubble;

        public string Type => type;
        /// <summary>Whose colours he wears (ArmyColours.Key).</summary>
        public int Army { get; private set; }

        public static FighterFigure Make(Fighter f, Transform parent, ArmyColours army) => Make(f.Def, parent, army);

        /// <summary>A figure for a fighter in a battle, or one that is only placed before it.</summary>
        public static FighterFigure Make(UnitDef def, Transform parent, ArmyColours army)
        {
            var go = new GameObject(def.Name);
            go.transform.SetParent(parent, false);
            var fig = go.AddComponent<FighterFigure>();
            fig.type = def.Id; fig.turn = turns++; fig.Army = army.Key;
            fig.Build(army);
            return fig;
        }

        void Build(ArmyColours army)
        {
            kit = FighterModels.Get(type, army);
            top = 1.8f;
            if (kit == null) return;
            var m = kit.Data; motion = new FighterMotion(m, type, turn); top = kit.Height;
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
        public void Stand(double x, double z, double face)
        {
            transform.position = new Vector3((float)x, 0, (float)z);
            transform.rotation = Quaternion.Euler(0, (float)face * Mathf.Rad2Deg, 0);
        }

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
            var to = new Vector3((float)f.X, (float)f.Y, (float)f.Z); var face = Quaternion.Euler(0, (float)f.Face * Mathf.Rad2Deg, 0); float glide = 1 - Mathf.Exp(-dt * 34);
            bool jump = !placedOnce || (to - transform.position).sqrMagnitude > 4; placedOnce = true;
            transform.position = jump ? to : Vector3.Lerp(transform.position, to, glide);
            transform.rotation = jump ? face : Quaternion.Slerp(transform.rotation, face, glide);
            if (kit == null) return;
            bool frozen = f.StoneT > 0 || f.IceT > 0;
            Detail();
            if (!frozen || f.Dead) Move(f, dt, won); // else the pose is held
            float k = kit.Data.Scale * Size(f);
            rig.localScale = new Vector3(k, k, f.Paper ? k * .45f : k); // a paper copy is a flat cut-out
            bool seen = f.Dead || !(f.Under || f.Hidden || f.FrogT > 0 || f.TortBy != null || f.Inside != null); // underground, in hiding, a frog, in a cake, swallowed
            if (rig.gameObject.activeSelf != seen) rig.gameObject.SetActive(seen);
            skin.sharedMaterial = Cover(f);
            if (f.Dead) Bare(); else Signs(f);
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
            float hit = motion.Hit;
            if (f.Dead) return Materials.Body(f.Paper ? Coat.Paper : Coat.Ash, f.Paper ? 1 : motion.Fallen, motion.Fallen < .4f ? hit : 0);
            if (f.StoneT > 0) return Materials.Body(Coat.Stone);
            if (f.IceT > 0) return Materials.Body(Coat.Ice, 1, hit);
            if (f.Def.Has("decoy")) return Materials.Body(Coat.Gold, 1, hit, .55f); // a mirage shimmers
            if (f.BurnT > 0) return Materials.Body(Coat.Fire, .35f + .65f * Mathf.PerlinNoise(Time.time * 9, turn * 3.7f), hit);
            if (f.Paper) return Materials.Body(Coat.Paper, 1, hit);
            return Materials.Body(Coat.None, 1, hit, f.MoonT > 0 ? .8f : type == "ghost" ? .8f : 1);
        }

        /* ---- signs ---- */

        /// <summary>A small shape that shows while on; made the first time.</summary>
        bool Sign(ref Transform t, bool on, PrimitiveType shape, int colour, Vector3 at, Vector3 size)
        {
            if (t == null)
            {
                if (!on) return false;
                t = GameObject.CreatePrimitive(shape).transform; Destroy(t.GetComponent<Collider>());
                t.SetParent(transform, false); t.localPosition = at; t.localScale = size;
                var r = t.GetComponent<Renderer>(); r.sharedMaterial = Materials.Get(BattleView.Hex(colour)); r.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
            return on;
        }

        static Vector3 Disc(float r) => new Vector3(r * 2, .015f, r * 2);

        void Signs(Fighter f)
        {
            float t = Time.time, r = (float)f.R, head = top + (f.Def.Has("fly") ? 1.1f : 0) + .3f;
            Sign(ref heart, f.Team0 != null, PrimitiveType.Sphere, 0xff8fc8, new Vector3(0, head + .1f, 0), Vector3.one * .3f); // charmed by a siren
            Sign(ref mark, f.MarkT > 0, PrimitiveType.Sphere, 0xffd21a, new Vector3(0, head, 0), Vector3.one * .22f); // a wasp's mark
            if (Sign(ref daze, f.ConfT > 0, PrimitiveType.Sphere, 0xc89af0, Vector3.zero, Vector3.one * .2f)) daze.localPosition = new Vector3(Mathf.Sin(t * 6) * .35f, head, Mathf.Cos(t * 6) * .35f); // befuddled by a dizzycap
            Sign(ref hush, f.SilT > 0, PrimitiveType.Sphere, 0x9b8cd8, new Vector3(-.3f, head, 0), Vector3.one * .2f); // hushed by an owl
            if (Sign(ref stink, f.StinkT > 0, PrimitiveType.Sphere, 0x9ccf3a, Vector3.zero, Vector3.one * .22f)) stink.localPosition = new Vector3(.3f, head - .1f + Mathf.Sin(t * 5) * .1f, 0); // a skunk's stink
            if (Sign(ref ward, f.WardHp > 0, PrimitiveType.Cylinder, 0xc9d0ff, new Vector3(0, .05f, 0), Vector3.one)) ward.localScale = Disc(r + .2f + .3f * (float)f.WardHp / Mathf.Max(1, (float)f.WardMax)); // a star shield
            if (Sign(ref moon, f.Def.Stats.ContainsKey("orbitDmg"), PrimitiveType.Sphere, 0xfff6cf, Vector3.zero, Vector3.one * .35f))
            {
                float far = (float)f.Def.Stat("orbitR"), a = (float)(f.OrbA - f.Face); // a moon-keeper's little moon on its orbit
                moon.localPosition = new Vector3(Mathf.Sin(a) * far, 1.3f, Mathf.Cos(a) * far);
            }
            Sign(ref roots, f.Rooted, PrimitiveType.Cylinder, 0x8a6a3a, new Vector3(0, .04f, 0), Disc(r + .6f)); // a sunflower's roots
            Sign(ref burr, f.HchN > 0, PrimitiveType.Sphere, 0x5a3a1e, new Vector3(.25f, top * .6f, .2f), Vector3.one * .18f); // burrs caught on him
            Sign(ref rash, f.RhT > 0, PrimitiveType.Sphere, 0x9cff4a, new Vector3(-.3f, head - .1f, 0), Vector3.one * .18f); // itching from a nettle
            if (Sign(ref shards, f.ShN > 0, PrimitiveType.Cube, 0xa66cf0, new Vector3(0, top * .55f, r + .08f), Vector3.one)) shards.localScale = new Vector3(.09f * f.ShN, .09f, .32f); // crystal shards stuck in him
            Sign(ref lnk, f.Lnk != null, PrimitiveType.Sphere, 0xc89bff, new Vector3(0, head + .1f, 0), new Vector3(.18f, .3f, .18f)); // linked by a resonator
            if (Sign(ref crystals, f.gN > 0, PrimitiveType.Cube, 0xb98cff, new Vector3(0, top, 0), Vector3.one)) { float g = .25f + .12f * f.gN; crystals.localScale = new Vector3(g, g * 1.6f, g); } // a druse's grown crystals
            if (Sign(ref frog, f.FrogT > 0, PrimitiveType.Sphere, 0x5fbf4a, Vector3.zero, new Vector3(.8f, .5f, .9f))) frog.localPosition = new Vector3(0, .3f + Mathf.Abs(Mathf.Sin(t * 4.2f)) * .35f, 0); // an enchantress's frog
            Sign(ref moonlit, f.MoonT > 0, PrimitiveType.Cylinder, 0xdfe8ff, new Vector3(0, .05f, 0), Disc(r + .4f)); // moonlit: shots pass through
            if (Sign(ref dust, f.DzT > 0, PrimitiveType.Sphere, 0xfff2a0, Vector3.zero, Vector3.one * .2f)) dust.localPosition = new Vector3(Mathf.Sin(t * 6) * .3f, head, Mathf.Cos(t * 6) * .3f); // fairy dust round his head
            Sign(ref lag, f.LagT > 0, PrimitiveType.Cylinder, 0xe8c878, new Vector3(0, .04f, 0), Disc(r + .4f)); // time slowed by a bell
            if (Sign(ref alarm, f.AlarmA != null, PrimitiveType.Cylinder, 0xe6b63c, new Vector3(0, head + .1f, 0), new Vector3(.35f, .06f, .35f))) { float k = 1 - (float)(f.AlarmA.T / f.AlarmA.Total); alarm.localRotation = Quaternion.Euler(90, 0, Mathf.Sin(t * (18 + 40 * k)) * 10 * (.5f + k)); } // an alarm clock ticking
            Sign(ref star, f.CnstT > 0, PrimitiveType.Sphere, 0xfff3a0, new Vector3(0, head + .1f, 0), Vector3.one * .18f); // a star of a constellation
            if (Sign(ref bubble, f.GumT > 0, PrimitiveType.Sphere, 0xff8fc8, new Vector3(0, top * .5f, 0), Vector3.one * (r * 2.2f + top * .7f))) bubble.GetComponent<Renderer>().sharedMaterial = Bubble; // afloat in a gum bubble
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

        bool bare, placedOnce;
        /// <summary>The fallen carry no signs.</summary>
        void Bare()
        {
            if (bare) return; bare = true;
            foreach (var t in new[] { heart, mark, daze, hush, stink, ward, moon, star, lag, alarm, roots, burr, rash, shards, lnk, crystals, frog, moonlit, dust, bubble }) if (t != null) t.gameObject.SetActive(false);
        }
    }
}
