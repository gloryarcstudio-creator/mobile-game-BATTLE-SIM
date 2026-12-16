using UnityEngine;
using BattleSim.Core;

namespace BattleSim
{
    /// <summary>A placeholder low-poly figure: a body in the side's colour, a head, and a sign of what it fights with.</summary>
    sealed class FighterFigure : MonoBehaviour
    {
        Transform body;
        Renderer[] renderers;
        Color team;
        double lastHp;
        float flash, fall;
        Material[] own;
        Transform shell, heart, wings, mark, daze, hush, stink, bow, tail, ward, moon, star, lag, alarm, key, roots, burr, rash, shards, lnk, crystals, frog, moonlit, dust, plane, bubble;
        Transform[] segs;
        bool papered;
        bool wolf;
        int coat; // 0 own colours, 1 stone, 2 ice

        public static FighterFigure Make(Fighter f, Transform parent, Color team)
        {
            var fig = Make(f.Def, parent, team);
            fig.lastHp = f.Hp;
            return fig;
        }

        /// <summary>A figure for a fighter that is only placed, before the battle.</summary>
        public static FighterFigure Make(UnitDef def, Transform parent, Color team)
        {
            var go = new GameObject(def.Name);
            go.transform.SetParent(parent, false);
            var fig = go.AddComponent<FighterFigure>();
            fig.team = team;
            float r = (float)def.Radius, h = 1.2f + r;

            fig.body = new GameObject("Body").transform;
            fig.body.SetParent(go.transform, false);
            if (def.Race == "insect")
            {
                // an insect: a head, a thorax and a big abdomen in the army's colour, low to the ground
                string id = def.Id;
                Color shellC = BattleView.Hex(id == "beetle" ? 0x3a3040 : id == "wasp" ? 0xf2c21a : id == "cicada" ? 0x8a6a3a : id == "mosquito" ? 0x5a5048 : id == "sprayer" ? 0x1e1a22 : 0x7a4a2a);
                float L = r * (id == "queen" ? 2.6f : 2f);
                Part(PrimitiveType.Sphere, fig.body, new Vector3(0, r * .9f, -L * .3f), new Vector3(r * 1.5f, r * 1.2f, L * .8f), team);
                Part(PrimitiveType.Sphere, fig.body, new Vector3(0, r * 1f, L * .1f), new Vector3(r * 1.2f, r * 1.1f, r * 1.1f), shellC);
                Part(PrimitiveType.Sphere, fig.body, new Vector3(0, r * 1.1f, L * .1f + r * .8f), Vector3.one * r * .8f, shellC);
                Part(PrimitiveType.Cube, fig.body, new Vector3(-r * .25f, r * 1.6f, L * .1f + r * 1.1f), new Vector3(.03f, .03f, r * .9f), BattleView.Hex(0x2a2226)).localRotation = Quaternion.Euler(-35, -15, 0);
                Part(PrimitiveType.Cube, fig.body, new Vector3(r * .25f, r * 1.6f, L * .1f + r * 1.1f), new Vector3(.03f, .03f, r * .9f), BattleView.Hex(0x2a2226)).localRotation = Quaternion.Euler(-35, 15, 0);
                if (id == "beetle") Part(PrimitiveType.Cube, fig.body, new Vector3(0, r * 1.5f, L * .1f + r * 1.2f), new Vector3(.14f, .14f, r * 1.3f), BattleView.Hex(0x2a2226)).localRotation = Quaternion.Euler(-40, 0, 0); // the horn
                if (id == "wasp") Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, r * .9f, -L * .3f), new Vector3(r * 1.55f, .06f, r * 1.55f), BattleView.Hex(0x2a2226)).localRotation = Quaternion.Euler(90, 0, 0); // a black stripe
                if (id == "mosquito") Part(PrimitiveType.Cube, fig.body, new Vector3(0, r * .9f, L * .1f + r * 1.5f), new Vector3(.03f, .03f, r * 1.4f), BattleView.Hex(0x2a2226)); // the proboscis
                if (id == "sprayer") Part(PrimitiveType.Sphere, fig.body, new Vector3(0, r * 1.15f, -L * .2f), new Vector3(r * 1.6f, r * .8f, L * .7f), team); // wing cases in the army's colour
                if (def.Has("fly") || def.Stats.ContainsKey("molt"))
                {
                    // clear wings (a cicada's show only once she has molted)
                    var w = new GameObject("Wings").transform; w.SetParent(fig.body, false);
                    Part(PrimitiveType.Cube, w, new Vector3(-r * .9f, r * 1.7f, -L * .15f), new Vector3(r * 1.3f, .04f, L * .6f), BattleView.Hex(0xe8f0f6)).localRotation = Quaternion.Euler(0, 0, 18);
                    Part(PrimitiveType.Cube, w, new Vector3(r * .9f, r * 1.7f, -L * .15f), new Vector3(r * 1.3f, .04f, L * .6f), BattleView.Hex(0xe8f0f6)).localRotation = Quaternion.Euler(0, 0, -18);
                    if (!def.Has("fly")) { fig.wings = w; w.gameObject.SetActive(false); }
                }
            }
            else if (def.Id == "sandworm")
            {
                // a great sandworm rearing out of the dunes: a ringed body bending up to a round maw
                for (int k = 0; k < 4; k++)
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, .5f + k * .55f, -r * .9f + k * r * .45f), Vector3.one * r * (1.5f - k * .15f), BattleView.Hex(k % 2 == 0 ? 0xc9a466 : 0xb08a50));
                Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, .9f, -r * .45f), new Vector3(r * 1.6f, .1f, r * 1.6f), team);
                Part(PrimitiveType.Sphere, fig.body, new Vector3(0, 2.2f, r * .55f), new Vector3(r * .8f, r * .5f, .2f), BattleView.Hex(0x5a2a1a));
            }
            else if (def.Id == "mirage")
            {
                // a shimmering sand warrior: pale gold all over
                Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .4f, 0), new Vector3(r * 1.6f, h * .4f, r * 1.6f), BattleView.Hex(0xffe2a0));
                Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .95f, 0), Vector3.one * r * 1.1f, BattleView.Hex(0xfff0c8));
                Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .5f), new Vector3(.08f, .08f, .9f), BattleView.Hex(0xffe8b0));
            }
            else if (def.Race == "shroom")
            {
                // a mushroom: a pale stem with a sash in the army's colour under a broad cap
                string id = def.Id;
                Color capC = BattleView.Hex(id == "amanita" ? 0xd8322a : id == "puffball" ? 0xeee4c8 : id == "bolete" ? 0x8a5a2e : id == "sprout" ? 0xa8743e : id == "deathcap" ? 0xd8dcb0 : id == "dizzycap" ? 0x8a5ac0 : 0x7a5434);
                float cw = id == "puffball" ? 1.9f : id == "bolete" || id == "tinder" || id == "dizzycap" ? 2.5f : 2.2f, ch = id == "puffball" ? 1.6f : .9f;
                Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .4f, 0), new Vector3(r * 1.4f, h * .4f, r * 1.4f), BattleView.Hex(0xf2ead8));
                Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .45f, 0), new Vector3(r * 1.5f, .12f, r * 1.5f), team);
                Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .9f, 0), new Vector3(r * cw, r * ch, r * cw), capC);
                if (id == "amanita") for (int k = 0; k < 4; k++) Part(PrimitiveType.Sphere, fig.body, new Vector3(Mathf.Sin(k * 1.6f) * r * .6f, h * .9f + r * .4f, Mathf.Cos(k * 1.6f) * r * .6f), Vector3.one * .12f, BattleView.Hex(0xfaf6ee)); // white spots
                if (id == "bolete") Part(PrimitiveType.Cylinder, fig.body, new Vector3(r * 1f, h * .6f, r * .5f), new Vector3(.22f, .7f, .22f), BattleView.Hex(0x6b4a2a)).localRotation = Quaternion.Euler(60, 0, 0); // a log club
                if (id == "tinder") Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .85f, 0), new Vector3(r * 2.55f, .05f, r * 2.55f), BattleView.Hex(0xff8a2a)); // the smouldering rim
            }
            else if (def.Id == "owl")
            {
                // a great owl on the wing: a round brown body, a pale face disk with big amber eyes, broad wings, a sash in the army's colour
                Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .55f, 0), new Vector3(r * 2f, r * 2.4f, r * 1.9f), BattleView.Hex(0x7a5a3a));
                Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .7f, r * .6f), new Vector3(r * 1.4f, r * 1.2f, r * .6f), BattleView.Hex(0xe8dcc0));
                Part(PrimitiveType.Sphere, fig.body, new Vector3(-r * .3f, h * .74f, r * .9f), Vector3.one * r * .35f, BattleView.Hex(0xf2a81a));
                Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .3f, h * .74f, r * .9f), Vector3.one * r * .35f, BattleView.Hex(0xf2a81a));
                Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .4f, 0), new Vector3(r * 2.05f, .08f, r * 2.05f), team);
                Part(PrimitiveType.Cube, fig.body, new Vector3(-r * 1.5f, h * .6f, -r * .2f), new Vector3(r * 1.8f, .06f, r * 1f), BattleView.Hex(0x8a6a48)).localRotation = Quaternion.Euler(0, 0, 22);
                Part(PrimitiveType.Cube, fig.body, new Vector3(r * 1.5f, h * .6f, -r * .2f), new Vector3(r * 1.8f, .06f, r * 1f), BattleView.Hex(0x8a6a48)).localRotation = Quaternion.Euler(0, 0, -22);
            }
            else if (def.Race == "jelly")
            {
                // the jelly folk: a wobbly blob in the team colour with two eyes (the aspic is a block)
                if (def.Id == "studen") Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .45f, 0), new Vector3(r * 1.9f, h * .9f, r * 1.9f), team);
                else Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .4f, 0), new Vector3(r * 2.1f, h * .8f, r * 2.1f), team);
                for (int k = -1; k <= 1; k += 2) Part(PrimitiveType.Sphere, fig.body, new Vector3(k * r * .35f, h * .6f, r * .85f), Vector3.one * Mathf.Max(.08f, r * .22f), BattleView.Hex(0x1e1e24));
            }
            else if (def.Has("pet"))
            {
                // a hound: a low body on four short legs, head forward
                Part(PrimitiveType.Cube, fig.body, new Vector3(0, .45f, 0), new Vector3(.3f, .3f, .8f), BattleView.Hex(0x9a7a5a));
                Part(PrimitiveType.Cube, fig.body, new Vector3(0, .6f, .45f), new Vector3(.25f, .25f, .3f), BattleView.Hex(0x9a7a5a));
                Part(PrimitiveType.Cube, fig.body, new Vector3(0, .62f, 0), new Vector3(.32f, .06f, .3f), team);
            }
            else if (def.Has("mount"))
            {
                // a horse under the rider
                Part(PrimitiveType.Cube, fig.body, new Vector3(0, .75f, 0), new Vector3(.55f, .55f, r * 2.2f), BattleView.Hex(0x8a5a3a));
                Part(PrimitiveType.Cube, fig.body, new Vector3(0, 1.15f, r * 1.1f), new Vector3(.3f, .45f, .45f), BattleView.Hex(0x8a5a3a));
                Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, 1.45f, 0), new Vector3(.5f, .35f, .5f), team);
                Part(PrimitiveType.Sphere, fig.body, new Vector3(0, 1.95f, 0), Vector3.one * .4f, BattleView.Hex(0xf1c9a0));
            }
            else if (def.Id == "treant")
            {
                // a walking tree: a bark trunk and a green crown
                Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .55f, 0), new Vector3(r * 1.3f, h * .55f, r * 1.3f), BattleView.Hex(0x7a5a3a));
                Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * 1.25f, 0), Vector3.one * r * 2.2f, BattleView.Hex(0x4f8a3a));
                Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .7f, 0), new Vector3(r * 1.35f, .12f, r * 1.35f), team);
            }
            else if (def.Kind == "boulder" || def.Kind == "bolt") Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, .08f, 0), new Vector3(r * 2.2f, .08f, r * 2.2f), team); // a machine: a coloured base
            else
            {
                Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .4f, 0), new Vector3(r * 1.6f, h * .4f, r * 1.6f), team);
                Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .95f, 0), Vector3.one * r * 1.1f, BattleView.Hex(def.Race == "dwarf" ? 0xe8b890 : def.Race == "orc" ? 0x7fae5a : def.Race == "demon" ? 0xc8453a : def.Race == "elf" ? 0xf6dcc0 : def.Race == "undead" ? 0xe8e0c8 : def.Race == "lizard" ? 0x7fb04a : def.Race == "sea" ? 0x8fd0d8 : def.Race == "goblin" ? 0x9cc23a : def.Race == "giant" ? 0xb8a890 : def.Race == "ice" ? 0xcfe8f5 : def.Id == "genie" ? 0x6fa8e0 : def.Race == "sand" ? 0xd8b07a : def.Id == "bear" ? 0x6e4b33 : def.Id == "skunk" ? 0x2a2730 : def.Id == "wolverine" ? 0x4a3328 : def.Race == "wild" ? 0x9a7a5a : def.Race == "drake" ? (def.Id == "firetail" ? 0xe8602a : def.Id == "flamepriest" ? 0xf1c9a0 : 0xc84a2a) : def.Race == "star" ? 0xe6e8f4 : def.Race == "gear" ? 0xd8a83a : def.Race == "flora" ? (def.Id == "sunflower" ? 0x6a4a2a : def.Id == "thorn" ? 0x4f7a3a : def.Id == "bamboo" ? 0x8fd16a : def.Id == "burdock" ? 0x7a5a2e : 0x9ad86a) : def.Race == "paper" ? 0xfbf7ee : def.Race == "candy" ? (def.Id == "ginger" ? 0xc8803a : def.Id == "toffee" ? 0xe0a050 : def.Id == "zefir" ? 0xffe4ef : 0xffd6ea) : 0xf1c9a0)); // the paper folk are white paper // the flower folk are green, the sunflower a brown seed head // the clockwork folk are brass // the star folk are pale as starlight // the dragonkin are scaled red // the beast folk have furry heads // orcs are green, demons red, elves pale, the undead bone-white, lizards scaly green
                if (def.Race == "dwarf") Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .78f, r * .45f), new Vector3(r * 1.1f, h * .35f, .2f), BattleView.Hex(0xb8743a)); // a big beard
                if (def.Has("fly")) // wings: the sky folk fly
                {
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * 1.3f, h * .75f, -r * .3f), new Vector3(r * 1.4f, .06f, r * .9f), BattleView.Hex(0xf2ead8)).localRotation = Quaternion.Euler(0, 0, 20);
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * 1.3f, h * .75f, -r * .3f), new Vector3(r * 1.4f, .06f, r * .9f), BattleView.Hex(0xf2ead8)).localRotation = Quaternion.Euler(0, 0, -20);
                }
                if (def.Race == "wild") // the beast folk: ears and a pale muzzle
                {
                    bool round = def.Id == "bear" || def.Id == "skunk" || def.Id == "wolverine";
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * .45f, h * 1.12f, 0), new Vector3(.12f, round ? .12f : .26f, .08f), BattleView.Hex(0x5a4030));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .45f, h * 1.12f, 0), new Vector3(.12f, round ? .12f : .26f, .08f), BattleView.Hex(0x5a4030));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .9f, r * .55f), new Vector3(r * .6f, r * .45f, r * .6f), BattleView.Hex(def.Id == "skunk" ? 0xf2f0ea : 0xd8c3a0));
                }
                if (def.Race == "drake" && def.Id != "flamepriest") // the dragonkin: a snout and a ridge of spines
                {
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .92f, r * .75f), new Vector3(r * .6f, r * .45f, r * .8f), BattleView.Hex(0xc84a2a));
                    for (int k = 0; k < 3; k++) Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * (.95f - k * .25f), -r * (.6f + k * .15f)), new Vector3(.06f, .2f, .14f), BattleView.Hex(0xf2c24a));
                }
                if (def.Race == "demon") // little black horns
                {
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * .4f, h * 1.12f, 0), new Vector3(.07f, .25f, .07f), BattleView.Hex(0x2a2226));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .4f, h * 1.12f, 0), new Vector3(.07f, .25f, .07f), BattleView.Hex(0x2a2226));
                }
            }
            switch (def.Kind)
            {
                case "melee" when def.Race == "insect" || def.Race == "shroom" || def.Id == "sandworm": // an insect, a mushroom or the sandworm has its weapons on it
                case "decoy":
                case "spore":
                case "aura" when def.Race == "insect":
                case "dart" when def.Race == "insect":
                    break;
                case "melee" when def.Stats.ContainsKey("leap"): // the jelly king: a golden crown
                    for (int k = 0; k < 5; k++) Part(PrimitiveType.Cube, fig.body, new Vector3(Mathf.Sin(k * 1.257f) * r * .45f, h * .9f, Mathf.Cos(k * 1.257f) * r * .45f), new Vector3(.12f, .3f, .12f), BattleView.Hex(0xf2c94c));
                    break;
                case "melee" when def.Stats.ContainsKey("jcK"): // the aspic: a cherry on top
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * 1.0f, 0), Vector3.one * .25f, BattleView.Hex(0xd8202a));
                    break;
                case "melee" when def.Stats.ContainsKey("mimic"): // the copycat: a little mirror
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * 1.0f, 0), new Vector3(.4f, .03f, .4f), BattleView.Hex(0xd8e4f0)).localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case "glob": // the slinger: a sling of jelly
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * 1.1f, h * .6f, r * .3f), Vector3.one * .25f, BattleView.Hex(0x9ef07a));
                    break;
                case "melee" when def.Race == "jelly": // a slime, a slimelet or a drop: no weapon
                    break;
                case "melee" when def.Has("pet"): // a hound needs no weapon
                    break;
                case "melee" when def.Has("brace"):
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .45f, r * .9f), new Vector3(r * 1.8f, h * .6f, .12f), BattleView.Hex(0xb8b8c8));
                    break;
                case "melee" when def.Has("pike"): // a long spear held forward
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .9f), new Vector3(.06f, .06f, 2.2f), BattleView.Hex(0xb89a6a));
                    break;
                case "melee" when def.Stats.ContainsKey("roar"): // a chief: a big axe and a golden crown
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .7f, r * .3f), new Vector3(.08f, 1.3f, .08f), BattleView.Hex(0x8a5a2b));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * 1.2f, r * .5f), new Vector3(.1f, .5f, .45f), BattleView.Hex(0xd8d8e0));
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * 1.15f, 0), new Vector3(r * .9f, .1f, r * .9f), BattleView.Hex(0xf2c94c));
                    break;
                case "melee" when def.Stats.ContainsKey("pack"): // a horn at the hip
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .45f, 0), new Vector3(.12f, .12f, .35f), BattleView.Hex(0xe8dcc0));
                    break;
                case "melee" when def.Stats.ContainsKey("rage"): // an orc brute: a spiked club
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .7f, r * .3f), new Vector3(.12f, .9f, .12f), BattleView.Hex(0x6b4423));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * 1.1f, r * .3f), Vector3.one * .3f, BattleView.Hex(0x5a3a1a));
                    break;
                case "melee" when def.Stats.ContainsKey("cull"): // a headsman: a great axe and a dark hood
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .75f, r * .3f), new Vector3(.08f, 1.4f, .08f), BattleView.Hex(0x6b4423));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * 1.3f, r * .55f), new Vector3(.08f, .55f, .5f), BattleView.Hex(0xb8b8c8));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * 1.02f, -r * .1f), Vector3.one * r * 1.2f, BattleView.Hex(0x2e2a30));
                    break;
                case "melee" when def.Stats.ContainsKey("heave"): // a heaver: big leather gloves and a coil of rope on the back
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * 1.1f, h * .5f, 0), Vector3.one * .3f, BattleView.Hex(0x8a5a2b));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(-r * 1.1f, h * .5f, 0), Vector3.one * .3f, BattleView.Hex(0x8a5a2b));
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .6f, -r * .9f), new Vector3(.5f, .08f, .5f), BattleView.Hex(0xc8b080));
                    break;
                case "melee" when def.Stats.ContainsKey("duel"): // a duelist: a cleaver, a round buckler and horns on the helm
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .5f), new Vector3(.08f, .25f, .8f), BattleView.Hex(0xd8d8e0));
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(-r * 1f, h * .55f, r * .3f), new Vector3(.55f, .04f, .55f), BattleView.Hex(0x8c8c96)).localRotation = Quaternion.Euler(0, 0, 90);
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * .55f, h * 1.15f, 0), new Vector3(.08f, .35f, .08f), BattleView.Hex(0xf2ead8));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .55f, h * 1.15f, 0), new Vector3(.08f, .35f, .08f), BattleView.Hex(0xf2ead8));
                    break;
                case "melee" when def.Stats.ContainsKey("devour"): // a devourer: a wide maw and long claws
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .75f, r * .75f), new Vector3(r * 1.1f, r * .35f, .15f), BattleView.Hex(0x3a1020));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * 1f, h * .45f, r * .5f), new Vector3(.12f, .12f, .6f), BattleView.Hex(0xf2ead8));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * 1f, h * .45f, r * .5f), new Vector3(.12f, .12f, .6f), BattleView.Hex(0xf2ead8));
                    break;
                case "melee" when def.Stats.ContainsKey("flare"): // a kindler: a burning torch
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .7f, r * .3f), new Vector3(.08f, .8f, .08f), BattleView.Hex(0x6b4423));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * 1.05f, r * .3f), Vector3.one * .28f, BattleView.Hex(0xffa02a));
                    break;
                case "melee" when def.Stats.ContainsKey("swap"): // a changeling: a mask, white on one side and black on the other
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * .25f, h * .95f, r * .5f), new Vector3(r * .5f, r * .8f, .06f), BattleView.Hex(0xf4f0e8));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .25f, h * .95f, r * .5f), new Vector3(r * .5f, r * .8f, .06f), BattleView.Hex(0x1e1a22));
                    break;
                case "melee" when def.Stats.ContainsKey("lend"): // a lender: a tall black hat and golden scales
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * 1.25f, 0), new Vector3(r * .9f, .3f, r * .9f), BattleView.Hex(0x1e1a22));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * 1f, h * .6f, r * .3f), new Vector3(.45f, .05f, .12f), BattleView.Hex(0xf2c94c));
                    break;
                case "melee" when def.Has("ethereal"): // a ghost: a pale shroud, no weapon
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .5f, 0), new Vector3(r * 2f, h * .7f, r * 2f), BattleView.Hex(0xd9ecf7));
                    break;
                case "melee" when def.Has("curse"): // a black knight: a broad sword and a rusty crown
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .5f), new Vector3(.1f, .1f, 1.1f), BattleView.Hex(0x3a3a42));
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * 1.15f, 0), new Vector3(r * .9f, .1f, r * .9f), BattleView.Hex(0x8a6a3a));
                    break;
                case "melee" when def.Stats.ContainsKey("soul"): // a reaper: a scythe
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .8f, r * .2f), new Vector3(.06f, h * 1.5f, .06f), BattleView.Hex(0x5a4a3a));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * 1.5f, r * .5f), new Vector3(.05f, .12f, .7f), BattleView.Hex(0xc8ccd4));
                    break;
                case "melee" when def.Stats.ContainsKey("pest"): // a plague-bearer: a beaked mask and a censer
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .92f, r * .6f), new Vector3(.12f, .12f, .4f), BattleView.Hex(0xe8dcc0));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * .45f, r * .3f), Vector3.one * .22f, BattleView.Hex(0x9fd84a));
                    break;
                case "melee" when def.Stats.ContainsKey("dig"): // a miner: a pick
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .7f, r * .3f), new Vector3(.06f, .9f, .06f), BattleView.Hex(0x8a5a2b));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * 1.1f, r * .3f), new Vector3(.08f, .08f, .6f), BattleView.Hex(0x8c8c96));
                    break;
                case "melee" when def.Stats.ContainsKey("vent"): // an iron guard: a riveted steam suit with a chimney
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .5f, 0), new Vector3(r * 1.75f, h * .45f, r * 1.75f), BattleView.Hex(0x8c8c96));
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * 1.05f, -r * .6f), new Vector3(.2f, .35f, .2f), BattleView.Hex(0x3a3a42));
                    break;
                case "melee" when def.Stats.ContainsKey("forge"): // a smith: a hammer and an anvil on his back
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .7f, r * .3f), new Vector3(.06f, .7f, .06f), BattleView.Hex(0x8a5a2b));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * 1.0f, r * .3f), new Vector3(.25f, .18f, .18f), BattleView.Hex(0x5a5a62));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .6f, -r * .9f), new Vector3(.4f, .25f, .2f), BattleView.Hex(0x3a3a42));
                    break;
                case "melee" when def.Stats.ContainsKey("bulwark"): // a warden: a great tower shield
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .55f, r * 1f), new Vector3(r * 2.2f, h * .9f, .14f), BattleView.Hex(0x8a6a3a));
                    break;
                case "melee" when def.Stats.ContainsKey("resc"): // a winchman: a winch on his back and a hook on a chain
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .6f, -r * .9f), new Vector3(.4f, .15f, .4f), BattleView.Hex(0x5a5a62)).localRotation = Quaternion.Euler(0, 0, 90);
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .5f, r * .3f), new Vector3(.18f, .18f, .18f), BattleView.Hex(0x4a4a52));
                    break;
                case "melee" when def.Id == "treant":
                    break;
                case "melee" when def.Stats.ContainsKey("dodge"): // a blade dancer: two short curved blades
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .4f), new Vector3(.05f, .05f, .55f), BattleView.Hex(0xe8f0f8));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * .9f, h * .55f, r * .4f), new Vector3(.05f, .05f, .55f), BattleView.Hex(0xe8f0f8));
                    break;
                case "melee" when def.Stats.ContainsKey("stoneskin"): // a troll: a long club
                case "melee" when def.Stats.ContainsKey("grudge"): // an avenger: a maul
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .5f), new Vector3(.16f, .16f, 1.1f), BattleView.Hex(0x6b4423));
                    break;
                case "melee" when def.Stats.ContainsKey("fling"): // a bouncer: big fists
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * 1f, h * .55f, r * .5f), Vector3.one * .4f, BattleView.Hex(0xb8a890));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(-r * 1f, h * .55f, r * .5f), Vector3.one * .4f, BattleView.Hex(0xb8a890));
                    break;
                case "melee" when def.Stats.ContainsKey("topple"): // a colossus: a stone column for a club
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(r * 1f, h * .7f, r * .3f), new Vector3(.3f, h * .5f, .3f), BattleView.Hex(0xd8d0c0));
                    break;
                case "melee" when def.Stats.ContainsKey("fell"): // a woodcutter: a great axe
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .7f, r * .3f), new Vector3(.08f, 1.2f, .08f), BattleView.Hex(0x8a5a2b));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * 1.1f, r * .55f), new Vector3(.06f, .45f, .45f), BattleView.Hex(0xd8d8e0));
                    break;
                case "roll": // a hurler: a boulder in his hand
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * 1f, h * .7f, r * .2f), Vector3.one * .7f, BattleView.Hex(0x8c8478));
                    break;
                case "melee" when def.Texts.ContainsKey("pilot"): // a walker: a tin box on legs with a great saw in front
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .7f, 0), new Vector3(r * 1.7f, h * .6f, r * 1.5f), BattleView.Hex(0x8a9096));
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .6f, r * 1.1f), new Vector3(r * 1.4f, .04f, r * 1.4f), BattleView.Hex(0xd8d8e0)).localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case "melee" when def.Stats.ContainsKey("trap"): // a trapper: an iron trap on his back
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .6f, -r * .8f), new Vector3(r * 1.2f, .06f, r * 1.2f), BattleView.Hex(0x8a8f98)).localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case "melee" when def.Stats.ContainsKey("bribe"): // a huckster: a fat purse of gold
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * .5f, r * .3f), Vector3.one * .3f, BattleView.Hex(0xffd23a));
                    break;
                case "melee" when def.Stats.ContainsKey("jack"): // a card-sharp: a big white die
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .3f), Vector3.one * .22f, BattleView.Hex(0xf6f2ea));
                    break;
                case "melee" when def.Stats.ContainsKey("bounty"): // a bounty hunter: a net bag and a long knife
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .4f), new Vector3(.05f, .05f, .5f), BattleView.Hex(0xd8d8e0));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(-r * .8f, h * .45f, -r * .3f), Vector3.one * .3f, BattleView.Hex(0xc8a060));
                    break;
                case "melee" when def.Stats.ContainsKey("snatch"): // a griffin: a golden beak
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .9f, r * .65f), new Vector3(.18f, .14f, .35f), BattleView.Hex(0xf2c94c));
                    break;
                case "melee" when def.Stats.ContainsKey("disarm"): // a gust-lasher: a long whip of wind
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .6f), new Vector3(.04f, .04f, 1.3f), BattleView.Hex(0xeef4fa));
                    break;
                case "zap": // a stormcaller: a staff with a crackling ball
                case "aura" when def.Stats.ContainsKey("fence"): // a summer-lightning maiden: the same, smaller
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .8f, r * .2f), new Vector3(.06f, h * 1.4f, .06f), BattleView.Hex(0x8a6a4a));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * 1.5f, r * .2f), Vector3.one * (def.Kind == "zap" ? .35f : .25f), BattleView.Hex(0xfff3a0));
                    break;
                case "aura" when def.Stats.ContainsKey("rain"): // a cloud maiden: a little rain cloud over her head
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * 1.6f, 0), new Vector3(.8f, .3f, .6f), BattleView.Hex(0xdde6ee));
                    break;
                case "melee" when def.Stats.ContainsKey("grab"): // a kraken: tentacles all round
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3;
                        Part(PrimitiveType.Cube, fig.body, new Vector3(Mathf.Sin(a) * r * 1.1f, .2f, Mathf.Cos(a) * r * 1.1f), new Vector3(.18f, .18f, r * 1.2f), BattleView.Hex(0x8e3f86)).localRotation = Quaternion.Euler(0, a * Mathf.Rad2Deg, 0);
                    }
                    break;
                case "melee" when def.Stats.ContainsKey("wave"): // a triton: a long trident held forward
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .6f), new Vector3(.05f, .05f, 1.6f), BattleView.Hex(0xd8c070));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .6f + .8f), new Vector3(.35f, .05f, .08f), BattleView.Hex(0xd8c070));
                    break;
                case "melee" when def.Stats.ContainsKey("hideIn"): // a turtle: a great shell on his back and a coral mace
                    fig.shell = Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .55f, -r * .45f), new Vector3(r * 2.1f, h * .8f, r * 1.6f), BattleView.Hex(0x6b8a3a));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .4f), new Vector3(.12f, .12f, .6f), BattleView.Hex(0xe07a6a));
                    break;
                case "aura" when def.Stats.ContainsKey("charm"): // a siren: a pink shell
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * .75f, r * .4f), new Vector3(.35f, .3f, .2f), BattleView.Hex(0xff8fc8));
                    break;
                case "aura" when def.Stats.ContainsKey("vortex"): // a whirlpool priestess: a staff topped by a blue shell
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .8f, r * .2f), new Vector3(.06f, h * 1.4f, .06f), BattleView.Hex(0xe8dcc0));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * 1.5f, r * .2f), Vector3.one * .3f, BattleView.Hex(0x2fa8e8));
                    break;
                case "dart" when def.Stats.ContainsKey("ride"): // a remora: a sucker disc on her crown and a bundle of little harpoons
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * 1.12f, 0), new Vector3(r * .9f, .04f, r * .9f), BattleView.Hex(0xc07a8a));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .8f, h * .7f, r * .2f), new Vector3(.12f, .12f, .5f), BattleView.Hex(0xd8d8e0));
                    break;
                case "melee" when def.Has("stealth"): // a chameleon: a tall casque over the head and a curved dagger
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * 1.15f, -r * .2f), new Vector3(r * .5f, .3f, r * 1.1f), BattleView.Hex(0x5c8a2e));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .4f), new Vector3(.05f, .05f, .45f), BattleView.Hex(0xd8d8e0));
                    break;
                case "melee" when def.Stats.ContainsKey("gaze"): // a basilisk: a crest of spikes and yellow eyes
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * 1.12f, -r * .3f), new Vector3(.12f, .35f, r * 1.4f), BattleView.Hex(0x3e5a1e));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * 1f, r * .5f), new Vector3(r * .8f, .08f, .06f), BattleView.Hex(0xe0f26a));
                    break;
                case "melee" when def.Stats.ContainsKey("warm"): // a varan: a sail along the back
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .9f, -r * .8f), new Vector3(.06f, h * .6f, r * 1.2f), BattleView.Hex(0xe0702a));
                    break;
                case "melee" when def.Stats.ContainsKey("backstab"): // a snaketooth: a dark-red scarf and a dagger in each hand
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .85f, r * .5f), new Vector3(r * 1f, .15f, .08f), BattleView.Hex(0x8a1a20));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .4f), new Vector3(.05f, .05f, .4f), BattleView.Hex(0xd8d8e0));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * .9f, h * .55f, r * .4f), new Vector3(.05f, .05f, .4f), BattleView.Hex(0xd8d8e0));
                    break;
                case "melee" when def.Stats.ContainsKey("coil"): // a boa: a thick coil round his middle
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .45f, 0), new Vector3(r * 2.1f, .12f, r * 2.1f), BattleView.Hex(0x9a8a4a));
                    break;
                case "dart": // a darter: a blowpipe
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .6f, h * .9f, r * .6f), new Vector3(.05f, .05f, .7f), BattleView.Hex(0x6b8a3a));
                    break;
                case "melee" when def.Race == "demon": // an imp: a little trident
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .3f), new Vector3(.05f, .05f, .8f), BattleView.Hex(0x2a2226));
                    break;
                case "melee" when def.Stats.ContainsKey("blink"): // a star knight: silver plate and a star-hilted sword
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .55f, 0), new Vector3(r * 1.7f, h * .2f, r * 1.7f), BattleView.Hex(0xc9d0e0));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .5f), new Vector3(.08f, .08f, 1f), BattleView.Hex(0xe8ecf8));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * .6f, 0), Vector3.one * .16f, BattleView.Hex(0xffe066));
                    break;
                case "comet": // a comet caller: a silver staff topped by a glowing star
                case "melee" when def.Stats.ContainsKey("orbitDmg"): // a moon-keeper: a staff too (his moon goes round him)
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .8f, r * .2f), new Vector3(.06f, h * 1.4f, .06f), BattleView.Hex(0xc9d0e0));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * 1.5f, r * .2f), Vector3.one * .25f, BattleView.Hex(def.Kind == "comet" ? 0xffe066 : 0xdfe8ff));
                    break;
                case "melee" when def.Stats.ContainsKey("ward"): // a star giant: a star-headed mace
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .65f, r * .4f), new Vector3(.1f, .1f, 1.1f), BattleView.Hex(0x8a8ea8));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * .65f, r * .4f + .6f), Vector3.one * .35f, BattleView.Hex(0xffe066));
                    break;
                case "melee" when def.Stats.ContainsKey("cnst"): // a stargazer: a brass telescope on a staff
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .8f, r * .2f), new Vector3(.05f, h * 1.4f, .05f), BattleView.Hex(0x8a5a2b));
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(r * .9f, h * 1.5f, r * .4f), new Vector3(.12f, .3f, .12f), BattleView.Hex(0xd8a83a)).localRotation = Quaternion.Euler(60, 0, 0);
                    break;
                case "melee" when def.Stats.ContainsKey("thread"): // a star spinner: a spindle of starlight
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(r * .9f, h * .6f, r * .4f), new Vector3(.08f, .35f, .08f), BattleView.Hex(0xfff4c0));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(-r * .9f, h * .7f, r * .3f), Vector3.one * .3f, BattleView.Hex(0xdfe8ff));
                    break;
                case "gum": // a gum-blower: a pink bubble at her lips
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .9f, r * .9f), Vector3.one * .3f, BattleView.Hex(0xff8fc8));
                    break;
                case "melee" when def.Stats.ContainsKey("stick"): // a toffee: no weapon, a twisted wrapper
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * 1.05f, 0), new Vector3(.35f, .1f, .1f), BattleView.Hex(0xffd23f));
                    break;
                case "melee" when def.Stats.ContainsKey("dare"): // a gingerbread giant: icing buttons and a candy-cane club
                    for (int k = 0; k < 3; k++) Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * (.35f + .15f * k), r * .8f), Vector3.one * .15f, BattleView.Hex(0xffffff));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .5f), new Vector3(.14f, .14f, 1.2f), BattleView.Hex(0xe8303a));
                    break;
                case "melee" when def.Stats.ContainsKey("pinata"): // a pinata: paper fringes and a ribboned stick
                    for (int k = 0; k < 3; k++) Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * (.3f + .2f * k), 0), new Vector3(r * 2.1f, .06f, r * 2.1f), BattleView.Hex(k == 0 ? 0xff5aa0 : k == 1 ? 0x5ad0ff : 0xffd23f));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .5f), new Vector3(.06f, .06f, .9f), BattleView.Hex(0x9a6a3a));
                    break;
                case "melee" when def.Stats.ContainsKey("softK"): // a marshmallow girl: a marshmallow on a toasting stick
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .6f), new Vector3(.04f, .04f, .9f), BattleView.Hex(0x8a6a3a));
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(r * .9f, h * .6f, r * .6f + .5f), new Vector3(.22f, .15f, .22f), BattleView.Hex(0xfff4f8));
                    break;
                case "melee" when def.Stats.ContainsKey("tortR"): // a surprise cake: two tiers, cream and a cherry
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .4f, 0), new Vector3(r * 2.1f, h * .35f, r * 2.1f), BattleView.Hex(0xf2d8a0));
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .85f, 0), new Vector3(r * 1.4f, h * .15f, r * 1.4f), BattleView.Hex(0xfff6ee));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * 1.05f, 0), Vector3.one * .18f, BattleView.Hex(0xd8202a));
                    break;
                case "melee" when def.Stats.ContainsKey("copyMax"): // a snipper: a huge pair of scissors
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .7f), new Vector3(.06f, .04f, 1.0f), BattleView.Hex(0xc8ccd6)).localRotation = Quaternion.Euler(0, 12, 0);
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .7f), new Vector3(.06f, .04f, 1.0f), BattleView.Hex(0xc8ccd6)).localRotation = Quaternion.Euler(0, -12, 0);
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * .6f, r * .15f), Vector3.one * .18f, BattleView.Hex(0xe0446a));
                    break;
                case "plane": // a plane-thrower: a paper plane in her hand
                    fig.plane = Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .75f, r * .3f), new Vector3(.4f, .03f, .5f), BattleView.Hex(0xfbf7ee));
                    break;
                case "melee" when def.Stats.ContainsKey("segN"): // a paper dragon: a big red head with gold horns (his drums follow his path)
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .55f, r * .2f), new Vector3(r * 1.4f, h * .7f, r * 1.6f), BattleView.Hex(0xd8302a));
                    for (int k = -1; k <= 1; k += 2) Part(PrimitiveType.Cube, fig.body, new Vector3(k * r * .4f, h * 1.0f, 0), new Vector3(.08f, .4f, .08f), BattleView.Hex(0xf2c94c));
                    break;
                case "melee" when def.Stats.ContainsKey("fort"): // a fortune teller: a folded paper fortune teller
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .4f), Vector3.one * .25f, BattleView.Hex(0xffd24a)).localRotation = Quaternion.Euler(45, 45, 0);
                    break;
                case "melee" when def.Stats.ContainsKey("screenK"): // a screen bearer: a great three-panelled paper screen
                    for (int k = -1; k <= 1; k++) Part(PrimitiveType.Cube, fig.body, new Vector3(k * r * .9f, h * .6f, r * 1.1f), new Vector3(r * .9f, h * 1.1f, .04f), BattleView.Hex(0xf6f0e2)).localRotation = Quaternion.Euler(0, k * 20, 0);
                    break;
                case "melee" when def.Stats.ContainsKey("regR"): // a registrar: a clipboard and a big rubber stamp
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * .9f, h * .6f, r * .3f), new Vector3(.3f, .4f, .04f), BattleView.Hex(0x8a6a3a));
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(r * .9f, h * .55f, r * .3f), new Vector3(.25f, .12f, .25f), BattleView.Hex(0xe0446a));
                    break;
                case "melee" when def.Stats.ContainsKey("dazzle"): // a pixie: a glowing wand
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .3f), new Vector3(.04f, .04f, .35f), BattleView.Hex(0xfff2a0));
                    break;
                case "aura" when def.Stats.ContainsKey("hex"): // an enchantress: a staff with a pink crystal
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .8f, r * .2f), new Vector3(.05f, h * 1.4f, .05f), BattleView.Hex(0x8a5a8a));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * 1.5f, r * .2f), Vector3.one * .25f, BattleView.Hex(0xff7ad0));
                    break;
                case "melee" when def.Stats.ContainsKey("moon"): // a moon stag: a white body, silver antlers, a golden crescent
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .55f, 0), new Vector3(r * 1.3f, h * .6f, r * 2.2f), BattleView.Hex(0xf4f6ff));
                    for (int k = -1; k <= 1; k += 2) Part(PrimitiveType.Cube, fig.body, new Vector3(k * r * .35f, h * 1.3f, r * .7f), new Vector3(.06f, .7f, .06f), BattleView.Hex(0xc8d0e0)).localRotation = Quaternion.Euler(0, 0, -k * 25);
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * 1.05f, r * 1.05f), Vector3.one * .18f, BattleView.Hex(0xffe27a));
                    break;
                case "ice" when def.Stats.ContainsKey("shrT"): // a shrinker: a pink toadstool hat and a wand
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * 1.1f, 0), new Vector3(r * 2.4f, .25f, r * 2.4f), BattleView.Hex(0xff8ac8));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .3f), new Vector3(.04f, .04f, .35f), BattleView.Hex(0xffb3ea));
                    break;
                case "melee" when def.Stats.ContainsKey("gate"): // a gatekeeper: a staff crowned by a ring of flowers
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .8f, r * .2f), new Vector3(.05f, h * 1.4f, .05f), BattleView.Hex(0x7a5a3a));
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(r * .9f, h * 1.5f, r * .2f), new Vector3(.45f, .03f, .45f), BattleView.Hex(0x9ef0c8)).localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case "melee" when def.Stats.ContainsKey("nameK"): // a whisperer: a lilac hood and a silver sickle
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * 1.0f, -r * .1f), new Vector3(r * 1.6f, r * 1.4f, r * 1.6f), BattleView.Hex(0xa874ff));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .5f), new Vector3(.04f, .3f, .4f), BattleView.Hex(0xe0e4ec));
                    break;
                case "shard": // a shard-thrower: crystal pauldrons and a shard in his hand
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(-r * .8f, h * .85f, 0), Vector3.one * .25f, BattleView.Hex(0xa66cf0));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .8f, h * .85f, 0), Vector3.one * .25f, BattleView.Hex(0xa66cf0));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .4f), new Vector3(.07f, .07f, .35f), BattleView.Hex(0xd6b8ff));
                    break;
                case "aura" when def.Stats.ContainsKey("link"): // a resonator: a crystal floating over his raised hand
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .7f, h * 1.25f, r * .2f), new Vector3(.22f, .35f, .22f), BattleView.Hex(0xc89bff));
                    break;
                case "melee" when def.Stats.ContainsKey("grow"): // a druse: an amethyst golem, crystals on his shoulders
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .55f, 0), new Vector3(r * 1.8f, h * .9f, r * 1.5f), BattleView.Hex(0x7a4aa8));
                    for (int k = 0; k < 3; k++) Part(PrimitiveType.Cube, fig.body, new Vector3((k - 1) * r * .6f, h * 1.05f, -r * .2f), new Vector3(.18f, .5f, .18f), BattleView.Hex(0xb98cff)).localRotation = Quaternion.Euler(0, 0, (k - 1) * 25);
                    break;
                case "melee" when def.Stats.ContainsKey("refract"): // a prism: a glass prism on her head and a prism shield
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * 1.15f, 0), new Vector3(.3f, .2f, .3f), BattleView.Hex(0xffd6f4));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * .9f, h * .55f, r * .4f), new Vector3(.08f, .6f, .5f), BattleView.Hex(0xe9d6ff));
                    break;
                case "melee" when def.Stats.ContainsKey("spireL"): // a lancer: a long crystal spike
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .9f), new Vector3(.07f, .07f, 1.8f), BattleView.Hex(0xd9c2ff));
                    break;
                case "melee" when def.Stats.ContainsKey("hitCap"): // a diamond: a faceted diamond body
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .6f, 0), new Vector3(r * 1.9f, h * .9f, r * 1.9f), BattleView.Hex(0x9fd8ff));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .4f), new Vector3(.1f, .1f, .7f), BattleView.Hex(0xeaf8ff));
                    break;
                case "seed": // a sunflower: a ring of yellow petals round his head
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .95f, -r * .1f), new Vector3(r * 2.6f, .04f, r * 2.6f), BattleView.Hex(0xffd21a)).localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case "aura" when def.Stats.ContainsKey("bed"): // a gardener: a watering can
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(r * .9f, h * .55f, r * .4f), new Vector3(.3f, .2f, .3f), BattleView.Hex(0x8ab0c8));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .4f + .25f), new Vector3(.05f, .05f, .35f), BattleView.Hex(0x8ab0c8)).localRotation = Quaternion.Euler(-30, 0, 0);
                    break;
                case "melee" when def.Stats.ContainsKey("thorns"): // a bramble bush: a thorny crown and a thorny branch
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .7f, 0), new Vector3(r * 2.1f, h * .8f, r * 2.1f), BattleView.Hex(0x3f6a2e));
                    for (int k = 0; k < 4; k++) Part(PrimitiveType.Sphere, fig.body, new Vector3(Mathf.Sin(k * 1.6f) * r * .9f, h * (.5f + .15f * k), Mathf.Cos(k * 1.6f) * r * .9f), Vector3.one * .16f, BattleView.Hex(0xd83a4a));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .5f), new Vector3(.12f, .12f, 1.1f), BattleView.Hex(0x5a4030));
                    break;
                case "melee" when def.Stats.ContainsKey("tallGap"): // a bamboo man: a bamboo staff
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(r * .9f, h * .7f, r * .3f), new Vector3(.07f, h * .8f, .07f), BattleView.Hex(0x6fa84a));
                    break;
                case "melee" when def.Stats.ContainsKey("hitchDmg"): // a burdock: burrs all over
                    for (int k = 0; k < 6; k++) Part(PrimitiveType.Sphere, fig.body, new Vector3(Mathf.Sin(k * 1.1f) * r * .85f, h * (.3f + .1f * k), Mathf.Cos(k * 1.1f) * r * .85f), Vector3.one * .14f, BattleView.Hex(0x5a3a1e));
                    break;
                case "melee" when def.Stats.ContainsKey("rash"): // a nettle: a long nettle stalk
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .7f), new Vector3(.05f, .05f, 1.4f), BattleView.Hex(0x4f9a3a));
                    break;
                case "melee" when def.Stats.ContainsKey("wind"): // a wind-up soldier: a big key in his back
                    fig.key = Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .6f, -r * 1.3f), new Vector3(.5f, .3f, .06f), BattleView.Hex(0xd8a83a));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .5f), new Vector3(.08f, .08f, .8f), BattleView.Hex(0xd8d8e0));
                    break;
                case "aura" when def.Stats.ContainsKey("turn"): // a clockmaker: a big pocket watch in her hand
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(r * .9f, h * .7f, r * .4f), new Vector3(.4f, .05f, .4f), BattleView.Hex(0xf2c94c)).localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case "melee" when def.Stats.ContainsKey("bell"): // a clock-giant: a clock in his chest and a bell on his back
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .6f, r * .85f), new Vector3(r * .9f, .05f, r * .9f), BattleView.Hex(0xf6f0e2)).localRotation = Quaternion.Euler(90, 0, 0);
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .95f, -r * .9f), new Vector3(r * 1.1f, r * 1.2f, r * 1.1f), BattleView.Hex(0xc8964a));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .4f), new Vector3(.14f, .14f, .9f), BattleView.Hex(0x8a6a3a));
                    break;
                case "melee" when def.Stats.ContainsKey("alarmT"): // an alarm-clock man: a round clock face for a chest with two bells on top
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .5f, r * .8f), new Vector3(r * 1.3f, .05f, r * 1.3f), BattleView.Hex(0xf6f0e2)).localRotation = Quaternion.Euler(90, 0, 0);
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(-r * .5f, h * .8f, r * .4f), Vector3.one * .2f, BattleView.Hex(0xe6b63c));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .5f, h * .8f, r * .4f), Vector3.one * .2f, BattleView.Hex(0xe6b63c));
                    break;
                case "melee" when def.Stats.ContainsKey("pendK"): // a long-case clock: a tall wooden cabinet with a pendulum, a clock hand for a sword
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .55f, 0), new Vector3(r * 1.7f, h * 1.05f, r * 1.5f), BattleView.Hex(0x7a4a2a));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .3f, r * .76f), new Vector3(.25f, .25f, .05f), BattleView.Hex(0xf2c94c));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * 1.1f, h * .6f, r * .5f), new Vector3(.08f, .04f, 1.1f), BattleView.Hex(0x2a2226));
                    break;
                case "melee" when def.Stats.ContainsKey("pastT"): // a second hand: a clock face on her chest and a rapier like a great second hand
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .55f, r * .8f), new Vector3(r * .9f, .05f, r * .9f), BattleView.Hex(0xf6f0e2)).localRotation = Quaternion.Euler(90, 0, 0);
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .6f), new Vector3(.03f, .03f, 1.2f), BattleView.Hex(0xd8402a));
                    break;
                case "melee" when def.Stats.ContainsKey("howl"): // a pack leader: a great stone axe and a grey mane
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .7f, r * .3f), new Vector3(.08f, h * 1.1f, .08f), BattleView.Hex(0x8a6a48));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * 1.15f, r * .5f), new Vector3(.12f, .35f, .4f), BattleView.Hex(0x9a9aa2));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .85f, -r * .3f), new Vector3(r * 1.4f, r * .7f, r * 1.1f), BattleView.Hex(0xc8ccd4));
                    break;
                case "melee" when def.Has("unstop"): // a bear: a shaggy hump, great claws and a torn chain
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .75f, -r * .5f), new Vector3(r * 1.7f, r * 1.1f, r * 1.2f), BattleView.Hex(0x6e4b33));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .95f, h * .5f, r * .5f), new Vector3(.25f, .12f, .3f), BattleView.Hex(0xe8dcc0));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * .95f, h * .5f, r * .5f), new Vector3(.25f, .12f, .3f), BattleView.Hex(0xe8dcc0));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * .95f, h * .35f, r * .3f), new Vector3(.06f, .4f, .06f), BattleView.Hex(0x8a8a92));
                    break;
                case "melee" when def.Stats.ContainsKey("stink"): // a skunk: a great bushy tail raised behind, black with a white stripe
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .8f, -r * 1.3f), new Vector3(r * 1.2f, r * 2.4f, r * 1.1f), BattleView.Hex(0x2a2730)).localRotation = Quaternion.Euler(-20, 0, 0);
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .85f, -r * 1.25f), new Vector3(r * .4f, r * 2.3f, r * 1.15f), BattleView.Hex(0xf2f0ea)).localRotation = Quaternion.Euler(-20, 0, 0);
                    break;
                case "melee" when def.Stats.ContainsKey("corner"): // a wolverine: a bushy tail low behind, a pale band, long pale claws
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .25f, -r * 1.2f), new Vector3(r * .8f, r * .7f, r * 1.6f), BattleView.Hex(0x4a3328));
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .5f, 0), new Vector3(r * 1.65f, .08f, r * 1.65f), BattleView.Hex(0xc8a070));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .95f, h * .45f, r * .5f), new Vector3(.2f, .08f, .3f), BattleView.Hex(0xe8dcc0));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * .95f, h * .45f, r * .5f), new Vector3(.2f, .08f, .3f), BattleView.Hex(0xe8dcc0));
                    break;
                case "hush": // an owl: its talons and its cry are its weapons
                case "breath": // a dragon breathes fire
                    break;
                case "melee" when def.Stats.ContainsKey("tail"): // a spiked tail: a long tail behind with spikes along it
                    fig.tail = Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .25f, -r * 1.8f), new Vector3(.25f, .22f, r * 2.4f), BattleView.Hex(0xa83a22));
                    for (int k = 0; k < 3; k++) Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .25f + .18f, -r * (1.1f + k * .55f)), new Vector3(.06f, .22f, .1f), BattleView.Hex(0xe8dcc0));
                    break;
                case "melee" when def.Stats.ContainsKey("trail"): // a firetail: a long tail with a flame at its tip
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .25f, -r * 1.6f), new Vector3(.16f, .14f, r * 2f), BattleView.Hex(0xe8602a));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .3f, -r * 2.7f), Vector3.one * .3f, BattleView.Hex(0xffb02e));
                    break;
                case "melee" when def.Stats.ContainsKey("reflect"): // a scaled guard: a heavy curved blade and a gold-scaled breastplate
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .55f, r * .1f), new Vector3(r * 1.7f, h * .2f, r * 1.7f), BattleView.Hex(0xd8a83a));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .5f), new Vector3(.1f, .1f, 1f), BattleView.Hex(0xd8d8e0)).localRotation = Quaternion.Euler(-10, 0, 0);
                    break;
                case "melee" when def.Stats.ContainsKey("heat"): // a sun priest: a gold sun disc behind his head
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * 1.0f, -r * .7f), new Vector3(r * 2.2f, .04f, r * 2.2f), BattleView.Hex(0xf2c94c)).localRotation = Quaternion.Euler(90, 0, 0);
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .8f, r * .2f), new Vector3(.06f, h * 1.4f, .06f), BattleView.Hex(0xc8a050));
                    break;
                case "melee":
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .5f), new Vector3(.08f, .08f, .9f), BattleView.Hex(0xd8d8e0));
                    break;
                case "fire" when def.Stats.ContainsKey("flameMend"): // a flame priestess: a staff with a flame on top
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .8f, r * .2f), new Vector3(.06f, h * 1.4f, .06f), BattleView.Hex(0x8a3a1a));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * 1.5f, r * .2f), new Vector3(.22f, .35f, .22f), BattleView.Hex(0xffa02a));
                    break;
                case "fire": // a spitter: a ball of fire in his hand
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * .7f, r * .4f), Vector3.one * .25f, BattleView.Hex(0xffa02a));
                    break;
                case "axe": // a thrower: a hand axe in his fist
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .7f, r * .3f), new Vector3(.06f, .6f, .06f), BattleView.Hex(0x8a5a2b));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .9f, r * .45f), new Vector3(.05f, .25f, .25f), BattleView.Hex(0xd8d8e0));
                    break;
                case "arrow" when def.Has("mount"):
                    Part(PrimitiveType.Cube, fig.body, new Vector3(.3f, 1.6f, .1f), new Vector3(.06f, .9f, .06f), BattleView.Hex(0x8a5a2b));
                    break;
                case "arrow" when def.Texts.ContainsKey("shift"): // a werewolf as a man: a short bow, a fur mantle
                    fig.bow = Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .3f), new Vector3(.06f, .9f, .06f), BattleView.Hex(0x8a5a2b));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * .8f, -r * .2f), new Vector3(r * 1.7f, r * .6f, r * 1.5f), BattleView.Hex(0x8f7458));
                    break;
                case "arrow" when def.Race == "elf": // a longbow, green
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .3f), new Vector3(.05f, 1.4f, .05f), BattleView.Hex(0x4f8a3a));
                    break;
                case "arrow":
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .55f, r * .3f), new Vector3(.06f, 1.1f, .06f), BattleView.Hex(0x8a5a2b));
                    break;
                case "boulder": // a catapult: a cart with a throwing arm
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, .35f, 0), new Vector3(r * 1.6f, .5f, r * 2f), BattleView.Hex(0x8a5a2b));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, 1.1f, -r * .3f), new Vector3(.18f, .18f, r * 1.8f), BattleView.Hex(0x6b4423));
                    break;
                case "charge": // a lance held forward
                    Part(PrimitiveType.Cube, fig.body, new Vector3(.3f, 1.55f, r * .8f), new Vector3(.07f, .07f, 2.4f), BattleView.Hex(0xb89a6a));
                    break;
                case "hook": // a coil of rope with a hook
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .6f, r * .3f), new Vector3(.2f, .2f, .2f), BattleView.Hex(0x4a4a52));
                    break;
                case "bolt": // a ballista: a frame with a great bow across it
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, .5f, 0), new Vector3(.5f, .5f, r * 1.8f), BattleView.Hex(0x8a5a2b));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, .85f, r * .7f), new Vector3(r * 1.9f, .12f, .12f), BattleView.Hex(0x6b4423));
                    break;
                case "stomp": // a horned beast: a long hump and two horns
                    Part(PrimitiveType.Cube, fig.body, new Vector3(0, h * .55f, 0), new Vector3(r * 1.3f, r * .9f, r * 1.9f), BattleView.Hex(0x7a5a3a));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-.35f, h * .75f, r * 1.05f), new Vector3(.12f, .12f, .7f), BattleView.Hex(0xf2ead8));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(.35f, h * .75f, r * 1.05f), new Vector3(.12f, .12f, .7f), BattleView.Hex(0xf2ead8));
                    break;
                case "smash": // a big hammer
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .7f, r * .3f), new Vector3(.08f, 1.1f, .08f), BattleView.Hex(0x8a5a2b));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * 1.2f, r * .3f), new Vector3(.45f, .3f, .3f), BattleView.Hex(0x8c8c96));
                    break;
                case "hive": // a beehive in his hand
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * .65f, r * .4f), new Vector3(.35f, .45f, .35f), BattleView.Hex(0xe0a83a));
                    break;
                case "net": // a rolled net over the shoulder
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .6f, h * .75f, -r * .3f), new Vector3(.5f, .2f, .2f), BattleView.Hex(0xe9dcb4));
                    break;
                case "shot": // a thunderer: a hand cannon
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(r * .9f, h * .65f, r * .5f), new Vector3(.18f, .45f, .18f), BattleView.Hex(0x3a3a42)).localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case "falcon": // a falcon on his fist
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .95f, r * .4f), new Vector3(.18f, .25f, .3f), BattleView.Hex(0x7a5a3a));
                    break;
                case "bomb": // a barrel on his back
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .55f, -r * .9f), new Vector3(r * 1.2f, r * .8f, r * 1.2f), BattleView.Hex(0x6b4423));
                    break;
                case "aura" when def.Id == "drummer":
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(0, h * .45f, r * .9f), new Vector3(r * 1.2f, .25f, r * 1.2f), BattleView.Hex(0xc8a060));
                    break;
                case "aura" when def.Stats.ContainsKey("revive"): // a dawn-maiden: a golden sun disc on a staff
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .8f, r * .2f), new Vector3(.05f, h * 1.4f, .05f), BattleView.Hex(0xe8dcc0));
                    Part(PrimitiveType.Cylinder, fig.body, new Vector3(r * .9f, h * 1.5f, r * .2f), new Vector3(.4f, .03f, .4f), BattleView.Hex(0xffd86a)).localRotation = Quaternion.Euler(90, 0, 0);
                    break;
                case "aura" when def.Stats.ContainsKey("lull"): // a harpist: a golden harp
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * .8f, h * .7f, r * .4f), new Vector3(.08f, .6f, .4f), BattleView.Hex(0xf2c94c));
                    break;
                case "aura" when def.Id == "necro": // a necromancer: a staff with a green light
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .8f, r * .2f), new Vector3(.06f, h * 1.4f, .06f), BattleView.Hex(0x2a2226));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * 1.5f, r * .2f), Vector3.one * .25f, BattleView.Hex(0x9dffcf));
                    break;
                case "aura" when def.Id == "shaman": // a shaman: a bone staff with a skull on top
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .9f, h * .8f, r * .2f), new Vector3(.06f, h * 1.4f, .06f), BattleView.Hex(0xe8dcc0));
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * 1.5f, r * .2f), Vector3.one * .25f, BattleView.Hex(0xf2ead8));
                    break;
                case "aura" when def.Has("mirage"): // a weaver: a veil of gold gauze over her head
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(0, h * 1.02f, -r * .1f), Vector3.one * r * 1.25f, BattleView.Hex(0xf2d79a));
                    break;
                case "spin": // a whirl: a curved blade in each hand
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * 1.1f, h * .55f, r * .4f), new Vector3(.06f, .06f, .8f), BattleView.Hex(0xd8d8e0));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(-r * 1.1f, h * .55f, r * .4f), new Vector3(.06f, .06f, .8f), BattleView.Hex(0xd8d8e0));
                    break;
                case "aura": // a banner on a pole
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .8f, h * .9f, 0), new Vector3(.06f, h * 1.6f, .06f), BattleView.Hex(0x8a5a2b));
                    Part(PrimitiveType.Cube, fig.body, new Vector3(r * .8f, h * 1.5f, -.35f), new Vector3(.04f, .5f, .7f), BattleView.Hex(0xf2c94c));
                    break;
                case "heal":
                    Part(PrimitiveType.Sphere, fig.body, new Vector3(r * .9f, h * .7f, r * .4f), Vector3.one * .3f, BattleView.Hex(0x6ee07a));
                    break;
            }
            fig.renderers = go.GetComponentsInChildren<Renderer>();
            return fig;
        }

        static Transform Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Color c)
        {
            var p = GameObject.CreatePrimitive(type);
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(parent, false);
            p.transform.localPosition = pos;
            p.transform.localScale = scale;
            p.GetComponent<Renderer>().sharedMaterial = Materials.Get(c);
            return p.transform;
        }

        public void Stand(double x, double z, double face)
        {
            transform.position = new Vector3((float)x, 0, (float)z);
            transform.rotation = Quaternion.Euler(0, (float)face * Mathf.Rad2Deg, 0);
        }

        public void Sync(Fighter f, float dt, Color corpse)
        {
            transform.position = new Vector3((float)f.X, (float)f.Y + (f.Def.Has("fly") && !f.Dead ? .5f + Mathf.Sin(Time.time * 4 + f.GetHashCode()) * .08f : 0), (float)f.Z); // a flier hovers
            transform.rotation = Quaternion.Euler(0, (float)f.Face * Mathf.Rad2Deg, 0);
            if (f.QkT > 0 && !f.Dead) // thrown down by a quake: tipped over on his side, up again at the end
                transform.rotation *= Quaternion.Euler(0, 0, (float)f.QkSd * 72 * Mathf.Min(1, (float)(Field.QkT - f.QkT) * 7, (float)f.QkT * 4));
            if (f.Hp < lastHp) flash = .12f;
            lastHp = f.Hp;
            if (f.Dead)
            {
                if (heart != null) heart.gameObject.SetActive(false);
                if (mark != null) mark.gameObject.SetActive(false);
                if (daze != null) daze.gameObject.SetActive(false);
                if (hush != null) hush.gameObject.SetActive(false);
                if (stink != null) stink.gameObject.SetActive(false);
                if (ward != null) ward.gameObject.SetActive(false);
                if (lag != null) lag.gameObject.SetActive(false);
                if (roots != null) roots.gameObject.SetActive(false);
                if (burr != null) burr.gameObject.SetActive(false);
                if (rash != null) rash.gameObject.SetActive(false);
                if (alarm != null) alarm.gameObject.SetActive(false);
                if (moon != null) moon.gameObject.SetActive(false);
                if (star != null) star.gameObject.SetActive(false);
                if (frog != null) { frog.gameObject.SetActive(false); body.gameObject.SetActive(true); } // one who falls under the spell is himself again as he falls
                if (fall == 0) foreach (var r in renderers) if (r.sharedMaterial.color == team) r.sharedMaterial = Materials.Get(corpse);
                fall = Mathf.Min(90, fall + dt * 300);
                body.localRotation = Quaternion.Euler(fall, 0, 0);
                return;
            }
            // a hop on each blow, shot or heal, and a short squash when hit
            float atk = (float)f.Attacking / .3f;
            if (f.BurnT > 0 && Random.value < dt * 12) flash = Mathf.Max(flash, .05f); // on fire: a flicker
            flash = Mathf.Max(0, flash - dt);
            float rage = (f.Raged ? 1.1f : 1) * (1 + .05f * f.Feast); // a raging orc swells up and shakes; a devourer grows with each foe he eats
            body.localScale = new Vector3(1 + flash, 1 - flash * 1.5f + atk * .08f, 1 + flash) * rage;
            body.localRotation = Quaternion.Euler(-atk * 12, 0, f.Raged ? Mathf.Sin(Time.time * 30) * 4 : 0);
            body.gameObject.SetActive(!f.Under && !f.Hidden); // a miner underground or a chameleon in hiding is out of sight
            if (f.Paper && !papered)
            {
                // a paper copy: a flat cut-out of white paper
                papered = true; own = null;
                foreach (var r in renderers) r.sharedMaterial = Materials.Get(BattleView.Hex(0xfbf7ee));
                transform.localScale = new Vector3(1, 1, .45f);
            }
            if (f.Def.Stats.ContainsKey("segN") && f.SegP != null)
            {
                // the paper dragon's drums, each on its own along his path
                if (segs == null) { segs = new Transform[f.SegP.Length]; for (int i = 0; i < segs.Length; i++) { segs[i] = Part(PrimitiveType.Cylinder, transform, Vector3.zero, new Vector3(1.1f, .45f, 1.1f), i % 2 == 0 ? team : BattleView.Hex(0xd8302a)); } }
                for (int i = 0; i < segs.Length; i++)
                {
                    var q = f.SegP[i]; segs[i].gameObject.SetActive(!f.Dead || fall < 90);
                    segs[i].position = new Vector3((float)q[0], .9f, (float)q[1]);
                    segs[i].rotation = Quaternion.LookRotation(new Vector3((float)q[2], 0, (float)q[3])) * Quaternion.Euler(90, 0, 0);
                }
            }
            if (plane != null) plane.gameObject.SetActive(f.PlaneOut == null); // her hand is empty while the plane is out
            if (f.GumT > 0 && bubble == null) bubble = Part(PrimitiveType.Sphere, transform, new Vector3(0, 1, 0), Vector3.one * ((float)f.R * 2.2f + .6f), BattleView.Hex(0xff8fc8)); // afloat in a gum bubble
            if (bubble != null) bubble.gameObject.SetActive(f.GumT > 0);
            gameObject.SetActive(f.TortBy == null); // inside a cake
            int c0 = f.StoneT > 0 ? 1 : f.IceT > 0 ? 2 : 0;
            if (c0 != coat)
            {
                // turned to stone by a basilisk (grey) or frozen solid (pale blue ice) all over until it cracks off
                coat = c0;
                if (own == null) { own = new Material[renderers.Length]; for (int i = 0; i < renderers.Length; i++) own[i] = renderers[i].sharedMaterial; }
                for (int i = 0; i < renderers.Length; i++) renderers[i].sharedMaterial = coat == 1 ? Materials.Get(BattleView.Hex(0xb4b6bd)) : coat == 2 ? Materials.Get(BattleView.Hex(0xbfe6ff)) : own[i];
            }
            if (coat != 0) return; // the pose held
            if (shell != null) body.localScale = f.InShT > 0 ? new Vector3(1.1f, .55f, 1.1f) : body.localScale; // a turtle sinks down under his shell
            if (f.Team0 != null && heart == null) heart = Part(PrimitiveType.Sphere, transform, new Vector3(0, 2.6f, 0), Vector3.one * .3f, BattleView.Hex(0xff8fc8)); // charmed by a siren
            if (heart != null) heart.gameObject.SetActive(f.Team0 != null);
            if (wings != null) wings.gameObject.SetActive(f.Molted); // a cicada out of her old skin has wings
            if (f.MarkT > 0 && mark == null) mark = Part(PrimitiveType.Sphere, transform, new Vector3(0, 2.4f, 0), Vector3.one * .22f, BattleView.Hex(0xffd21a)); // a wasp's mark over the head
            if (mark != null) mark.gameObject.SetActive(f.MarkT > 0);
            if (f.ConfT > 0 && daze == null) daze = Part(PrimitiveType.Sphere, transform, new Vector3(.3f, 2.5f, 0), Vector3.one * .2f, BattleView.Hex(0xc89af0)); // befuddled by a dizzycap
            if (daze != null) { daze.gameObject.SetActive(f.ConfT > 0); daze.localPosition = new Vector3(Mathf.Sin(Time.time * 6) * .35f, 2.5f, Mathf.Cos(Time.time * 6) * .35f); }
            if (f.Shifted && !wolf)
            {
                // the werewolf turns: the bow goes, a long snout and a tail come, and he swells
                wolf = true;
                if (bow != null) bow.gameObject.SetActive(false);
                transform.localScale = Vector3.one * 1.3f;
                float wr = (float)f.Def.Radius / 1.3f, wh = 1.2f + .42f;
                Part(PrimitiveType.Cube, body, new Vector3(0, wh * .92f, wr * .9f), new Vector3(.22f, .2f, .45f), BattleView.Hex(0x7a6048));
                Part(PrimitiveType.Sphere, body, new Vector3(0, wh * .4f, -wr * 1.4f), new Vector3(.25f, .25f, .7f), BattleView.Hex(0x7a6048)).localRotation = Quaternion.Euler(30, 0, 0);
                renderers = GetComponentsInChildren<Renderer>(true); own = null;
            }
            if (f.SilT > 0 && hush == null) hush = Part(PrimitiveType.Sphere, transform, new Vector3(-.3f, 2.45f, 0), Vector3.one * .2f, BattleView.Hex(0x9b8cd8)); // hushed by an owl
            if (hush != null) hush.gameObject.SetActive(f.SilT > 0);
            if (f.StinkT > 0 && stink == null) stink = Part(PrimitiveType.Sphere, transform, new Vector3(.3f, 2.3f, 0), Vector3.one * .22f, BattleView.Hex(0x9ccf3a)); // a skunk's stink: a green puff
            if (stink != null) { stink.gameObject.SetActive(f.StinkT > 0); stink.localPosition = new Vector3(.3f, 2.3f + Mathf.Sin(Time.time * 5) * .1f, 0); }
            if (f.WardHp > 0 && ward == null) ward = Part(PrimitiveType.Cylinder, transform, new Vector3(0, .05f, 0), new Vector3((float)f.R * 2 + 1, .03f, (float)f.R * 2 + 1), BattleView.Hex(0xc9d0ff)); // a star shield: a pale ring under him
            if (ward != null) { ward.gameObject.SetActive(f.WardHp > 0); float wk = (float)(f.WardHp / Mathf.Max(1, (float)f.WardMax)); ward.localScale = new Vector3((float)f.R * 2 + .4f + .6f * wk, .03f, (float)f.R * 2 + .4f + .6f * wk); }
            if (f.Def.Stats.ContainsKey("orbitDmg"))
            {
                // a moon-keeper's little moon on its orbit
                if (moon == null) moon = Part(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * .35f, BattleView.Hex(0xfff6cf));
                float R0 = (float)f.Def.Stat("orbitR"), a0 = (float)f.OrbA - transform.eulerAngles.y * Mathf.Deg2Rad;
                moon.localPosition = new Vector3(Mathf.Sin(a0) * R0, 1.3f, Mathf.Cos(a0) * R0);
            }
            if (f.Rooted && roots == null) roots = Part(PrimitiveType.Cylinder, transform, new Vector3(0, .04f, 0), new Vector3((float)f.R * 2 + 1.2f, .03f, (float)f.R * 2 + 1.2f), BattleView.Hex(0x8a6a3a)); // a sunflower's roots
            if (roots != null) roots.gameObject.SetActive(f.Rooted);
            if (f.HchN > 0 && burr == null) burr = Part(PrimitiveType.Sphere, transform, new Vector3(.25f, 1.3f, .2f), Vector3.one * .18f, BattleView.Hex(0x5a3a1e)); // burrs caught on him
            if (burr != null) burr.gameObject.SetActive(f.HchN > 0);
            if (f.RhT > 0 && rash == null) rash = Part(PrimitiveType.Sphere, transform, new Vector3(-.3f, 2.3f, 0), Vector3.one * .18f, BattleView.Hex(0x9cff4a)); // itching from a nettle
            if (rash != null) rash.gameObject.SetActive(f.RhT > 0);
            if (f.ShN > 0 && shards == null) shards = Part(PrimitiveType.Cube, transform, new Vector3(0, 1.2f, (float)f.R + .08f), new Vector3(.09f, .09f, .32f), BattleView.Hex(0xa66cf0)); // crystal shards stuck in him
            if (shards != null) { shards.gameObject.SetActive(f.ShN > 0); shards.localScale = new Vector3(.09f * f.ShN, .09f, .32f); }
            if (f.Lnk != null && lnk == null) lnk = Part(PrimitiveType.Sphere, transform, new Vector3(0, 2.6f, 0), new Vector3(.18f, .3f, .18f), BattleView.Hex(0xc89bff)); // linked by a resonator
            if (lnk != null) lnk.gameObject.SetActive(f.Lnk != null);
            if (f.gN > 0 && crystals == null) crystals = Part(PrimitiveType.Cube, transform, new Vector3(0, 1.9f, 0), Vector3.one * .3f, BattleView.Hex(0xb98cff)); // a druse's grown crystals
            if (crystals != null) { crystals.gameObject.SetActive(f.gN > 0); float gk = .25f + .12f * f.gN; crystals.localScale = new Vector3(gk, gk * 1.6f, gk); }
            if (f.FrogT > 0 && frog == null) frog = Part(PrimitiveType.Sphere, transform, new Vector3(0, .35f, 0), new Vector3(.8f, .5f, .9f), BattleView.Hex(0x5fbf4a)); // an enchantress's frog
            if (frog != null) { frog.gameObject.SetActive(f.FrogT > 0); frog.localPosition = new Vector3(0, .3f + Mathf.Abs(Mathf.Sin(Time.time * 4.2f)) * .35f, 0); }
            body.gameObject.SetActive(!(f.FrogT > 0));
            if (f.MoonT > 0 && moonlit == null) moonlit = Part(PrimitiveType.Cylinder, transform, new Vector3(0, .05f, 0), new Vector3((float)f.R * 2 + .8f, .03f, (float)f.R * 2 + .8f), BattleView.Hex(0xdfe8ff)); // moonlit: shots pass through
            if (moonlit != null) moonlit.gameObject.SetActive(f.MoonT > 0);
            if (f.DzT > 0 && dust == null) dust = Part(PrimitiveType.Sphere, transform, new Vector3(0, 2.4f, 0), Vector3.one * .2f, BattleView.Hex(0xfff2a0)); // fairy dust round his head
            if (dust != null) { dust.gameObject.SetActive(f.DzT > 0); dust.localPosition = new Vector3(Mathf.Sin(Time.time * 6) * .3f, 2.4f, Mathf.Cos(Time.time * 6) * .3f); }
            if (f.ShrT > 0) body.localScale *= (float)f.ShrS;
            if (f.Budded) body.localScale *= .84f; // a slime that split is a little smaller
            if (f.MrgL > 0) body.localScale *= 1 + (float)f.Def.Stat("mergeS") * f.MrgL; // drops merged into this one
            if (f.Leaping) body.localScale = new Vector3(body.localScale.x * .85f, body.localScale.y * 1.25f, body.localScale.z * .85f); // the jelly king stretched in the air // shrunk by a fairy spark
            if (f.TallN > 0) body.localScale *= 1 + .045f * f.TallN; // a bamboo man grows taller
            if (f.LagT > 0 && lag == null) lag = Part(PrimitiveType.Cylinder, transform, new Vector3(0, .04f, 0), new Vector3((float)f.R * 2 + .8f, .02f, (float)f.R * 2 + .8f), BattleView.Hex(0xe8c878)); // time slowed by a bell: an amber ring under him
            if (lag != null) lag.gameObject.SetActive(f.LagT > 0);
            if (f.AlarmA != null && alarm == null) alarm = Part(PrimitiveType.Cylinder, transform, new Vector3(0, 2.6f, 0), new Vector3(.35f, .06f, .35f), BattleView.Hex(0xe6b63c)); // an alarm clock ticking over his head
            if (alarm != null) { alarm.gameObject.SetActive(f.AlarmA != null); if (f.AlarmA != null) { float k = 1 - (float)(f.AlarmA.T / f.AlarmA.Total); alarm.localRotation = Quaternion.Euler(90, 0, Mathf.Sin(Time.time * (18 + 40 * k)) * 10 * (.5f + k)); } }
            if (key != null) key.localRotation = Quaternion.Euler(0, 0, Time.time * (f.RwT > 0 ? 900 : 60 + 170 * (float)f.Spr)); // the key turns as the spring runs, fast while he winds it
            if (f.CnstT > 0 && star == null) star = Part(PrimitiveType.Sphere, transform, new Vector3(0, 2.6f, 0), Vector3.one * .18f, BattleView.Hex(0xfff3a0)); // a star of a constellation over the head
            if (star != null) star.gameObject.SetActive(f.CnstT > 0);
            if (f.HowlA > 0) body.localRotation = Quaternion.Euler(-30, 0, 0); // the pack leader's howl: head thrown back
            if (f.CnN > 0) body.localRotation = Quaternion.Euler(-atk * 12, 0, Mathf.Sin(Time.time * 18) * 2 * f.CnN); // a cornered wolverine shakes with fury
            if (f.SleepT > 0) body.localRotation = Quaternion.Euler(0, 0, 14); // asleep: leaning a little
            if (f.SunT > 0) body.localRotation = Quaternion.Euler(0, 0, 40); // fainted in the heat
            if (tail != null && f.TailA > 0) body.localRotation = Quaternion.Euler(0, (1 - (float)f.TailA / .4f) * 360, 0); // he spins round as he sweeps
            if (f.SpinT > 0) body.localRotation = Quaternion.Euler(0, Time.time * 860 % 360, 0); // a whirl spinning
            if (f.DodgeT > 0) body.localPosition = new Vector3(Mathf.Sin((float)f.DodgeT / .3f * Mathf.PI) * .35f, 0, 0); else body.localPosition = Vector3.zero; // a dancer's slip aside
            if (f.Arc != null) body.localRotation = Quaternion.Euler(-90 * (float)f.Arc.Progress, 0, 0); // hurled: tumbling head first through the air
        }
    }
}
