using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>What a fighter is made of is seen when he is struck: feathers and petals sail down, sheets of paper turn over, little cogs roll out, bones and splinters bounce.</summary>
    public sealed partial class Effects
    {
        enum Stuff : byte { Steel, Rag, Fur, Feather, Petal, Sheet, Scale, Bone, Shard, Cog, Splinter, Sprinkle, Rock, Spore, Drop, Glint, Cinder, Wisp }

        static readonly Dictionary<string, Stuff> stuffs = new Dictionary<string, Stuff>
        {
            // whoever wears no plate loses threads and dust, not sparks
            ["archer"] = Stuff.Rag, ["healer"] = Stuff.Rag, ["bomber"] = Stuff.Rag, ["bee"] = Stuff.Rag, ["netter"] = Stuff.Rag, ["banner"] = Stuff.Rag, ["houndsman"] = Stuff.Rag, ["drummer"] = Stuff.Rag, ["hooker"] = Stuff.Rag, ["steppe"] = Stuff.Rag, ["brawler"] = Stuff.Rag,
            ["shaman"] = Stuff.Rag, ["headsman"] = Stuff.Rag, ["heaver"] = Stuff.Rag, ["ranger"] = Stuff.Rag, ["dancer"] = Stuff.Rag, ["dawn"] = Stuff.Rag, ["hawkeye"] = Stuff.Rag, ["harpist"] = Stuff.Rag, ["miner"] = Stuff.Rag, ["smith"] = Stuff.Rag,
            ["necro"] = Stuff.Rag, ["trapper"] = Stuff.Rag, ["goblin"] = Stuff.Rag, ["headhunter"] = Stuff.Rag, ["huckster"] = Stuff.Rag, ["sharper"] = Stuff.Rag, ["troll"] = Stuff.Rag, ["hurler"] = Stuff.Rag, ["avenger"] = Stuff.Rag, ["lumber"] = Stuff.Rag, ["skater"] = Stuff.Rag, ["angler"] = Stuff.Rag, ["mirage"] = Stuff.Rag, ["weaver"] = Stuff.Rag, ["sunpriest"] = Stuff.Rag,
            ["falcon"] = Stuff.Feather, ["owl"] = Stuff.Feather, ["harpy"] = Stuff.Feather, ["griffin"] = Stuff.Feather, ["cloudmaid"] = Stuff.Wisp, ["storm"] = Stuff.Wisp, ["gustlash"] = Stuff.Wisp, ["zarnica"] = Stuff.Glint, ["ghost"] = Stuff.Wisp, ["genie"] = Stuff.Wisp, ["whirl"] = Stuff.Wisp,
            ["hound"] = Stuff.Fur, ["beast"] = Stuff.Fur, ["rider"] = Stuff.Fur, ["mammoth"] = Stuff.Fur, ["stag"] = Stuff.Fur,
            ["catapult"] = Stuff.Splinter, ["ballista"] = Stuff.Splinter, ["treant"] = Stuff.Splinter, ["walker"] = Stuff.Splinter, ["pinata"] = Stuff.Sheet, ["bamboo"] = Stuff.Splinter,
            ["blackknight"] = Stuff.Steel, ["knight"] = Stuff.Steel, ["titan"] = Stuff.Rock, ["gatekeeper"] = Stuff.Rock, ["colossus"] = Stuff.Rock, ["bouncer"] = Stuff.Steel, ["duster"] = Stuff.Rag, ["frostmason"] = Stuff.Shard,
        };
        static Stuff StuffOf(Fighter f)
        {
            if (stuffs.TryGetValue(f.Def.Id, out var own)) return own;
            switch (f.Def.Race)
            {
                case "undead": return Stuff.Bone; case "demon": return Stuff.Cinder; case "lizard": case "drake": case "insect": return Stuff.Scale; case "sea": return Stuff.Drop; case "sky": return Stuff.Feather; case "shroom": return Stuff.Spore; case "ice": case "gem": return Stuff.Shard;
                case "sand": return Stuff.Rock; case "wild": return Stuff.Fur; case "star": return Stuff.Glint; case "gear": return Stuff.Cog; case "flora": return Stuff.Petal; case "fae": return Stuff.Glint; case "paper": return Stuff.Sheet; case "candy": return Stuff.Sprinkle;
            }
            return Stuff.Steel;
        }
        /// <summary>The colours of what flies off a fighter when he is struck, by his id: they are those of his model (checked by a test).</summary>
        public static IReadOnlyDictionary<string, int[]> Hues => hues;
        static readonly Dictionary<string, int[]> hues = new Dictionary<string, int[]>
        {
            ["hound"] = new[] { 0x9a6a40, 0x6e4a2c }, ["beast"] = new[] { 0x8a5a38, 0x5e3c26 }, ["rider"] = new[] { 0x8a5c3a, 0x4a3020 }, ["mammoth"] = new[] { 0x9fb1c3, 0x8a9db1 }, ["stag"] = new[] { 0xf4f7fc, 0xd4dcec }, ["bear"] = new[] { 0x7a4c2e, 0x5a3620 }, ["skunk"] = new[] { 0x2c2a30, 0xf4f0ea }, ["wolverine"] = new[] { 0x5c4030, 0xc8a070 }, ["were"] = new[] { 0x8f7458, 0x64513e }, ["werewolf"] = new[] { 0x8f7458, 0x64513e }, ["alpha"] = new[] { 0x5a5c66, 0x9a9ca6 },
            ["owl"] = new[] { 0xb08a5c, 0xf0e2c8, 0x7a5a38 }, ["falcon"] = new[] { 0x9a7048, 0xe8d8bc }, ["griffin"] = new[] { 0xf4ead4, 0xc89a54 }, ["wasp"] = new[] { 0xf2c230, 0x3a2e28 }, ["sprayer"] = new[] { 0x2a2a30, 0x9ac01a },
            ["sunflower"] = new[] { 0xffc83a, 0xffe07a, 0x7ec04a }, ["thorn"] = new[] { 0x4c8a34, 0x2b5a24, 0x8ab85a }, ["nettle"] = new[] { 0x6cb044, 0x9ad06a }, ["burdock"] = new[] { 0xb060c0, 0x7eb04a }, ["pinata"] = new[] { 0xff5a78, 0xffd23f, 0x4fc3f7, 0x7ed957, 0xb98cff }, ["diamond"] = new[] { 0xe8faff, 0xb8ecff },
            // each of these folk has a hide, a stem or a stone of his own
            ["darter"] = new[] { 0x4e9c80, 0xe0703a }, ["chameleon"] = new[] { 0x7fbf3f, 0xa8d46a }, ["basilisk"] = new[] { 0x3f8a6a, 0xe0b04a }, ["varan"] = new[] { 0xc09a52, 0xc8402e, 0x7f6636 }, ["snaketooth"] = new[] { 0x7a62a8, 0xf0c23a }, ["boa"] = new[] { 0x9a8a4a, 0xe8dcb0 },
            ["scale"] = new[] { 0xc8402e, 0xe8b04a }, ["dragon"] = new[] { 0xa8322a, 0xe8b04a }, ["drakeling"] = new[] { 0xf0923a, 0xf9e3ae }, ["spike"] = new[] { 0x7f9440, 0xf0e0a8 }, ["flamepriest"] = new[] { 0x83407c, 0xf2b25a }, ["firetail"] = new[] { 0xd2582a, 0xffb04a },
            ["amanita"] = new[] { 0xf8ecd2, 0xe0543a }, ["puffball"] = new[] { 0xd2ccc2, 0xb08a5a }, ["bolete"] = new[] { 0xe8bd78, 0xc8b548 }, ["sprout"] = new[] { 0xf0cd90, 0xd4c25a }, ["deathcap"] = new[] { 0xc8de90, 0xf4f6e4 }, ["dizzycap"] = new[] { 0xdcc6f0, 0x9a66b8 }, ["tinder"] = new[] { 0xa98460, 0xff8a2a },
            ["shard"] = new[] { 0xff9ccc, 0xe2409a }, ["tuner"] = new[] { 0x88e8e0, 0x14a4b0 }, ["druse"] = new[] { 0xcaaddd, 0x9a5ae0 }, ["prism"] = new[] { 0xf6e6f2, 0xc8b4ea, 0xffd2ec }, ["spire"] = new[] { 0x82e29e, 0x14994e },
            ["spitter"] = new[] { 0xe8702a, 0x713614 }, ["devourer"] = new[] { 0x86304f, 0x411727 }, ["changeling"] = new[] { 0x9b4f92, 0x4c2747 }, ["lender"] = new[] { 0xb04a68, 0x552432 }, ["ginger"] = new[] { 0xc57c3e, 0x8a4d23, 0xffffff }, ["toffee"] = new[] { 0xd98326, 0xffd29c },
        };
        int[] HuesOf(Fighter f, Stuff what)
        {
            if (hues.TryGetValue(f.Def.Id, out var own)) return own; var side = Colours[f.Team];
            switch (what)
            {
                case Stuff.Rag: return new[] { side[0], side[2] }; case Stuff.Feather: return new[] { 0xf8f4ea, side[2], 0xe4dccb }; case Stuff.Petal: return new[] { 0xff9ac4, 0x8fcf5a, 0xffd86a }; case Stuff.Sheet: return new[] { 0xfaf6ea, 0xece4d0, side[2] }; case Stuff.Bone: return new[] { 0xf2ead4, 0xdccfb0 };
                case Stuff.Scale: return f.Def.Id == "beetle" ? new[] { side[0], side[1] } : f.Def.Race == "insect" ? new[] { 0x9ab83a, 0xd6e070 } : f.Def.Race == "drake" ? new[] { 0xe0683a, 0xf2b04a } : new[] { 0x5aa84a, 0xa8d46a }; case Stuff.Shard: return f.Def.Race == "gem" ? new[] { 0xb98af0, 0xe6d0ff, 0x8a5cd8 } : new[] { 0xcdeeff, 0xf4fcff, 0x9ad6f4 };
                case Stuff.Cog: return new[] { 0xd8a63c, 0xb0b6c0, 0xb87a34 }; case Stuff.Splinter: return new[] { 0xc08a50, 0x8e5e34 }; case Stuff.Sprinkle: return party; case Stuff.Rock: return f.Def.Race == "sand" ? new[] { 0xe6c888, 0xc89c58 } : new[] { 0xb4aea4, 0x8c867c }; case Stuff.Spore: return new[] { 0xf4e2c8, 0xe0785a };
                case Stuff.Drop: return new[] { 0xa8e4f4 }; case Stuff.Cinder: return new[] { 0x5a3430, 0x8a4438 }; case Stuff.Wisp: return new[] { 0xf0f4ff, 0xc8d4f0 }; default: return new[] { 0xffe08a };
            }
        }

        /// <summary>He is struck at (x, y, z) and it flies off along (dx, dz), or (both nought) all round him when he falls.</summary>
        static readonly int[] gold = { 0xffd23f, 0xf2b01e };
        int[] leaves0 = { 0x6f9f3a };
        /// <summary>He pushes through a bush: torn leaves fly up before him and sail down.</summary>
        void Rustle(double x, double z, double wide, double sin, double cos)
        {
            for (int i = 0; i < 3; i++) { double a = R(0, 6.283), v = R(.3, 1.2); int c = Look.Times(leaves0[rnd.Next(leaves0.Length)], R(.85, 1.1)); Put(Form.Scrap, x + sin * wide * .6 + Math.Cos(a) * .3, R(.4, .9), z + cos * wide * .6 + Math.Sin(a) * .3, sin * 1.1 + Math.Cos(a) * v, R(1.4, 2.8), cos * 1.1 + Math.Sin(a) * v, R(1, 1.7), R(.15, .22), R(.13, .18), c, c, 5, 2.2, 0, R(0, 6.283), (int)Stuff.Petal); }
        }
        void Shed(Fighter f, double x, double y, double z, double dx, double dz, double hard)
        {
            var what = StuffOf(f); var cols = HuesOf(f, what); bool all = dx == 0 && dz == 0; double big = Math.Min(1.7, .8 + f.Mass * .16); int n = all ? 8 : 2 + (int)(hard * 6); if (what == Stuff.Drop) { Gobs(x, y, z, dx, dz, n + 1, 2.2 + hard * 2, .085 * big, cols[0]); return; }
            if (!all && (what == Stuff.Steel || what == Stuff.Cog)) Chips(x, y, z, dx, dz, what == Stuff.Steel ? n + 2 : 4, 2.8 + hard * 2.4, .12 + .07 * hard, 0xffe08a, 2); else if (what == Stuff.Steel) { Chips(x, y, z, 0, 1, 4, 2, .09, 0xffe08a, 0); Chips(x, y, z, 0, -1, 4, 2, .09, 0xffe08a, 0); }
            if (all && (f.Def.Id == "goblin" || f.Def.Id == "huckster" || f.Def.Id == "sharper")) Spray(x, y, z, 7, 1.3, 3.8, .1, gold, 1, 1.3); // his loot rolls out of the sack
            if (what == Stuff.Steel) return;
            if (what == Stuff.Wisp || what == Stuff.Spore || what == Stuff.Rag || what == Stuff.Cinder) for (int i = 0; i < (what == Stuff.Wisp ? n : all || hard > .2 ? 1 : 0); i++) { double a = all ? R(0, 6.283) : Math.Atan2(dz, dx) + R(-1, 1), v = R(.6, 1.8); int c = what == Stuff.Rag ? Look.Mix(Dust, 0xffffff, .45) : what == Stuff.Cinder ? 0x5a4a48 : cols[0]; Smoke(x, y, z, Math.Cos(a) * v, R(.1, .9), Math.Sin(a) * v, R(.4, .8), .1 * big, .26 * big, c, Look.Mix(c, 0xffffff, .3), -.2, 2.4); }
            if (what == Stuff.Wisp) return; if (what == Stuff.Cinder) Chips(x, y, z, all ? 1 : dx, dz, 3, 2.6, .1, 0xffa03a, 2);
            if (what == Stuff.Glint) { for (int i = 0; i < n + 1; i++) { double a = all ? i * 2.4 : Math.Atan2(dz, dx) + R(-1.1, 1.1), v = R(.8, 2.6); Put(Form.Star, x, y, z, Math.Cos(a) * v, R(.4, 2.6), Math.Sin(a) * v, R(.4, .8), R(.16, .26) * big, .05, f.Def.Race == "fae" ? 0xffe0f6 : 0xfff6c8, f.Def.Race == "fae" ? 0xff9ade : 0xffc84a, 5, 1, 2, R(0, 1.5)); } return; }
            bool sails = Sails(what); if (what == Stuff.Rag) n = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {
                double a = all ? i * 2.4 + R(0, 1) : Math.Atan2(dz, dx) + R(-1.1, 1.1), v = (sails ? 1.6 + hard * 1.6 : 2 + hard * 2.2) * R(.4, 1.25), size = big * R(.75, 1.2) * (what == Stuff.Feather ? .3 : what == Stuff.Sheet ? .17 : what == Stuff.Cog ? .15 : what == Stuff.Bone ? .17 : what == Stuff.Splinter ? .23 : what == Stuff.Fur ? .16 : what == Stuff.Sprinkle ? .095 : what == Stuff.Rock ? .12 : what == Stuff.Shard ? .19 : what == Stuff.Petal ? .17 : what == Stuff.Rag ? .105 : .15);
                Put(Form.Scrap, x, y, z, Math.Cos(a) * v, R(1, 3.2), Math.Sin(a) * v, sails ? R(1.1, 1.9) : R(.7, 1.2), size, size, cols[i % cols.Length], cols[i % cols.Length], sails ? 5 : 9.5, sails ? 2.4 : .6, what == Stuff.Cog ? 1 : what == Stuff.Shard && f.Def.Race == "ice" ? 6 : 0, R(0, 6.283), (int)what);
            }
        }
        /// <summary>Light flat things sail down from side to side.</summary>
        static bool Sails(Stuff q) => q == Stuff.Feather || q == Stuff.Petal || q == Stuff.Sheet || q == Stuff.Rag || q == Stuff.Fur;

        /// <summary>On its way: what is light sways, and all of it comes to lie where it lands.</summary>
        void Fall(ref Bit q, double dt)
        {
            bool sails = Sails((Stuff)(int)q.Arc); if (q.Pull > 0 && sails && q.VY < 0) { q.X += Math.Cos(q.Turn) * Math.Sin(q.Age * 6 + q.Turn * 3) * .9 * dt; q.Z += Math.Sin(q.Turn) * Math.Sin(q.Age * 6 + q.Turn * 3) * .9 * dt; }
            if (q.VY >= 0 || q.Y > Floor + .05 || q.Y < -.4 || q.Pull == 0 || !Battle.OnGround(q.X, q.Z)) return; q.Y = Floor + .05; if (!sails && q.VY < -1.2) { q.VY *= -.35; q.VX *= .55; q.VZ *= .55; return; } q.VX = q.VY = q.VZ = q.Pull = 0; q.S1 = q.Age; q.Life = Math.Max(q.Life, q.Age + .45);
        }

        static readonly double[][] vane = { new[] { -1, 0.0 }, new[] { -.35, .2 }, new[] { .35, .26 }, new[] { .82, .15 }, new[] { 1.05, 0 }, new[] { .78, -.17 }, new[] { .3, -.24 }, new[] { -.3, -.17 } }, petal = { new[] { -.9, 0.0 }, new[] { -.4, .42 }, new[] { .3, .58 }, new[] { .85, .34 }, new[] { .95, 0 }, new[] { .85, -.34 }, new[] { .3, -.58 }, new[] { -.4, -.42 } }, sheet = { new[] { -.8, -1.0 }, new[] { .1, -1 }, new[] { .8, -1 }, new[] { .8, 1 }, new[] { .05, 1 }, new[] { -.8, 1 } }, scale = { new[] { -.8, .5 }, new[] { 0, .62 }, new[] { .7, .4 }, new[] { 1, 0.0 }, new[] { .7, -.4 }, new[] { 0, -.62 }, new[] { -.8, -.5 } }, rag = { new[] { -.9, -.5 }, new[] { -.1, -.7 }, new[] { .8, -.35 }, new[] { .55, .1 }, new[] { 1, .5 }, new[] { 0, .6 }, new[] { -.8, .75 } };
        /// <summary>One flat scrap: a fan about its middle, bent along its length; its middle is a little darker (a quill, a vein, a fold).</summary>
        static void Flat(Shape s, double[][] rim, in Bit q, double size, double bend, double ax, double ay, double az, double bx, double by, double bz, double nx, double ny, double nz, int mid)
        {
            int m = s.Vertex(q.X, q.Y, q.Z, nx, ny, nz, mid, 1, q.Kind), at = s.Count;
            foreach (var p in rim) { double u = p[0] * size, v = p[1] * size, h = -bend * p[0] * p[0] * size; s.Vertex(q.X + ax * u + bx * v + nx * h, q.Y + ay * u + by * v + ny * h, q.Z + az * u + bz * v + nz * h, nx + ax * p[0] * bend, ny + ay * p[0] * bend, nz + az * p[0] * bend, q.C0, 1, q.Kind); }
            for (int i = 0; i < rim.Length; i++) s.Tri(m, at + i, at + (i + 1) % rim.Length);
        }
        void Scrap(Shape s, in Bit q, double k)
        {
            var what = (Stuff)(int)q.Arc; double size = q.S0 * Math.Min(1, (1 - k) * 4); if (size < .006) return; bool lies = q.Pull == 0; double t = lies ? q.S1 : q.Age, spin = q.Turn + t * (Sails(what) ? 2.2 : 8), tip = Math.Sin(t * (Sails(what) ? 6 : 11) + q.Turn * 3) * 1.1; if (lies) tip *= Math.Max(0, .15 - (q.Age - q.S1)) * 3;
            double cs = Math.Cos(spin), sn = Math.Sin(spin), ct = Math.Cos(tip), st = Math.Sin(tip), ax = cs * ct, ay = st, az = sn * ct, bx = -sn, by = 0, bz = cs, nx = -cs * st, ny = ct, nz = -sn * st; // along, across, and out of its face
            switch (what)
            {
                case Stuff.Feather: Flat(s, vane, q, size, .22, ax, ay, az, bx, by, bz, nx, ny, nz, Look.Times(q.C0, .8)); break;
                case Stuff.Petal: Flat(s, petal, q, size, .4, ax, ay, az, bx, by, bz, nx, ny, nz, Look.Times(q.C0, .86)); break;
                case Stuff.Sheet: Flat(s, sheet, q, size, .3, ax, ay, az, bx, by, bz, nx, ny, nz, Look.Times(q.C0, .9)); break;
                case Stuff.Rag: Flat(s, rag, q, size * 1.1, .35, ax, ay, az, bx, by, bz, nx, ny, nz, Look.Times(q.C0, .85)); break;
                case Stuff.Scale: Flat(s, scale, q, size, .35, ax, ay, az, bx, by, bz, nx, ny, nz, Look.Mix(q.C0, 0xffffff, .25)); break;
                case Stuff.Fur: for (int i = -1; i < 2; i++) Dart(s, q.X + bx * i * size * .28, q.Y + Math.Abs(i) * -size * .1, q.Z + bz * i * size * .28, ax + bx * i * .35, ay, az + bz * i * .35, size * (i == 0 ? 1 : .8), size * .13, i == 0 ? q.C0 : Look.Times(q.C0, .88), q.Kind); break;
                case Stuff.Splinter: Dart(s, q.X, q.Y, q.Z, ax, ay, az, size, size * .16, q.C0, q.Kind); break;
                case Stuff.Shard: Dart(s, q.X, q.Y, q.Z, ax, ay, az, size, size * .36, q.C0, q.Kind); break;
                case Stuff.Sprinkle: Dart(s, q.X, q.Y, q.Z, ax, ay, az, size * 1.25, size * .5, q.C0, q.Kind); break;
                case Stuff.Bone: Dart(s, q.X, q.Y, q.Z, ax, ay, az, size * 1.05, size * .2, q.C0, 0); for (int i = -1; i < 2; i += 2) for (int j = -1; j < 2; j += 2) Dart(s, q.X + (ax * i * .88 + bx * j * .17) * size, q.Y + ay * i * .88 * size, q.Z + (az * i * .88 + bz * j * .17) * size, nx, ny, nz, size * .22, size * .24, q.C0, 0); break;
                case Stuff.Cog:
                    {
                        const int n = 7 * 3; int m = s.Vertex(q.X, q.Y, q.Z, nx, ny, nz, Look.Times(q.C0, .35), 1, q.Kind), at = s.Count; // one leaf of metal, seen from both sides
                        for (int ring = 0; ring < 2; ring++) for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n, w = size * (ring == 0 ? .34 : i % 3 == 2 ? .7 : 1), c = Math.Cos(a) * w, e = Math.Sin(a) * w; s.Vertex(q.X + ax * c + bx * e, q.Y + ay * c + by * e, q.Z + az * c + bz * e, nx, ny, nz, ring == 0 ? Look.Times(q.C0, .45) : q.C0, 1, q.Kind); }
                        for (int i = 0; i < n; i++) { int j = (i + 1) % n; s.Tri(m, at + j, at + i); s.Tri(at + i, at + j, at + n + i); s.Tri(at + j, at + n + j, at + n + i); }
                        break;
                    }
                default: Dart(s, q.X, q.Y, q.Z, ax, ay, az, size, size * .8, q.C0, q.Kind); break; // a lump
            }
        }

        /// <summary>What is left of a keg that went off: staves and bits of its hoops, all round.</summary>
        void Staves(double x, double y, double z)
        {
            for (int i = 0; i < 13; i++) { double a = i * .4833 + R(-.2, .2), v = R(2.2, 5.5); int c = i % 4 == 3 ? 0x3a3330 : Look.Times(0xb07444, R(.75, 1.1)); Put(Form.Scrap, x + Math.Cos(a) * .25, y + R(-.3, .3), z + Math.Sin(a) * .25, Math.Cos(a) * v, R(2.5, 7), Math.Sin(a) * v, R(1.3, 2.2), i % 4 == 3 ? .2 : R(.3, .42), .2, c, c, 9.5, .5, 0, R(0, 6.283), (int)Stuff.Splinter); }
        }
    }
}
