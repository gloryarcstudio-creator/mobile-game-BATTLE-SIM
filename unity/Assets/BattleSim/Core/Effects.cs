using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>
    /// What flies about in a battle: sparks and chips of a blow, the sweep of a blade, dust underfoot, a puff where someone falls, splashes in the
    /// sea, flames, smoke, a healer's crosses. It only watches the battle and never touches it (its chance is its own, not the battle's dice).
    /// Everything is solid and shrinks away instead of fading, so there is nothing to sort and little to draw.
    /// </summary>
    public sealed partial class Effects
    {
        enum Form : byte { Ball, Cloud, Chip, Ring, Cross, Star, Slash, Flame, Thrust, Clod, Ribbon, Glare, Gob, Scrap, Ripple, Call }
        struct Bit { public double X, Y, Z, VX, VY, VZ, Pull, Drag, Life, Age, S0, S1, Turn, Arc; public int C0, C1; public Form Form; public byte Kind; }
        sealed class Seen { public double Hp, Attacking, X, Y, Z, Far, Burn, Heal, Snort, Beat, Cold, Ember, Drip, Trod, Sear, Rustle; public bool Odd, Dead, Gone, Left, Ice, Stone, Hole; }

        /// <summary>No more than so many at once: a phone's worth.</summary>
        public const int Most = 420;
        /// <summary>How many of them there may be now: fewer on a slow phone.</summary>
        public int Room = Most;
        /// <summary>The dust of this ground.</summary>
        public int Dust = 0xd8cfae, Turf = 0x8fc04a, Soil = 0x6e4a2e; // Turf: the top of a clod turned up, Soil: what comes to light beneath it
        int Torn => Soil == 0x6e4a2e ? Look.Mix(Dust, 0x5a4028, .6) : Look.Mix(Dust, Soil, .7);
        int Earth => Look.Mix(Dust, Soil, Soil == 0x6e4a2e ? .62 : .8);
        public static int DustOf(Look look) => Look.Times(Look.Mix(Look.Mix(look.Grass, look.Rock, .4), look.Id == "frost" || look.Id == "glacier" ? 0xf2f7fc : look.Id == "volcano" || look.Id == "gloom" ? 0xb4a8a4 : look.Id == "candy" ? 0xfff0f2 : look.Id == "crystal" || look.Id == "starfall" ? 0xdcd2f0 : 0xe6d6b4, .62), .9);
        /// <summary>How hard the ground was shaken since it was last asked, 0 to 1.</summary>
        public double Jolt { get { double j = jolt; jolt = 0; return j; } }
        public int Count => bits.Count;
        /// <summary>All of them as one mesh, after Draw.</summary>
        public readonly Shape Shape = new Shape();
        /// <summary>Dust and smoke, seen through and soft at the edges (kind 7), burnt earth (8), fire within the smoke (9): a second mesh, drawn last, the farthest puff first. A corner's fourth number is how thick it is there.</summary>
        public readonly Shape Mist = new Shape();

        double jolt, flame, cloud; readonly List<Bit> bits = new List<Bit>(Most); readonly Dictionary<Fighter, Seen> seen = new Dictionary<Fighter, Seen>(); readonly List<Arrow> flying = new List<Arrow>(); readonly Random rnd = new Random(5);
        double R(double a, double b) => a + rnd.NextDouble() * (b - a);

        public void Clear() { bits.Clear(); seen.Clear(); flying.Clear(); marks.Clear(); Shafts.Clear(); late.Clear(); foams.Clear(); heaps.Clear(); Sweep(); Shape.Clear(); Mist.Clear(); jolt = 0; }

        /// <summary>What is thrown now is seen only after so many seconds.</summary>
        double wait;
        void Put(Form form, double x, double y, double z, double vx, double vy, double vz, double life, double s0, double s1, int c0, int c1, double pull = 0, double drag = 0, int kind = 0, double turn = 0, double arc = 0)
        {
            if (bits.Count >= Room) return; bits.Add(new Bit { Age = -wait, Form = form, X = x, Y = y, Z = z, VX = vx, VY = vy, VZ = vz, Life = life, S0 = s0, S1 = s1, C0 = c0, C1 = c1, Pull = pull, Drag = drag, Kind = (byte)kind, Turn = turn, Arc = arc });
        }

        /* ---- what there is to throw about ---- */
        /// <summary>One solid round bit on its way: a flame, a drop, a wisp of steam.</summary>
        internal void Bead(double x, double y, double z, double vx, double vy, double vz, double life, double s0, double s1, int c0, int c1, double pull = 0, double drag = 0, int kind = 0) => Put(Form.Ball, x, y, z, vx, vy, vz, life, s0, s1, c0, c1, pull, drag, kind);
        /// <summary>One soft puff of dust, smoke or spray.</summary>
        internal void Smoke(double x, double y, double z, double vx, double vy, double vz, double life, double s0, double s1, int c0, int c1, double pull = 0, double drag = 0) => Put(Form.Cloud, x, y, z, vx, vy, vz, life, s0, s1, c0, c1, pull, drag, 0, R(0, 6.283));
        /// <summary>One tongue of fire: a bright round foot and a red tip that points where it flies.</summary>
        internal void Tongue(double x, double y, double z, double vx, double vy, double vz, double life, double s0, double s1, int c0, int c1, double pull = 0, double drag = 0) => Put(Form.Flame, x, y, z, vx, vy, vz, life, s0, s1, c0, c1, pull, drag, 2, R(0, 6.283));
        internal void Spark(double x, double y, double z, double size, int c0, int c1) => Put(Form.Star, x, y, z, 0, 0, 0, .18, size, size * 1.6, c0, c1, kind: 2, turn: R(0, 1));
        /// <summary>A ring of light that runs outwards, soft: see Front.</summary>
        internal void Pulse(double x, double y, double z, double r0, double r1, double life, int c0, int c1) => Put(Form.Ring, x, y, z, 0, 0, 0, life, r0, r1, c0, c1, kind: 2, arc: -4);
        internal void Wave(double x, double y, double z, double r0, double r1, double life, int c0, int c1) => Put(Form.Ring, x, y, z, 0, 0, 0, life, r0, r1, c0, c1, arc: -4);
        internal void Shock(double how) => jolt = Math.Max(jolt, how);
        internal void Puff(double x, double y, double z, int n, double wide, double size, int col, double up = .6)
        {
            for (int i = 0; i < n; i++) { double a = R(0, 6.283), v = wide * R(.5, 1.3); Put(Form.Cloud, x + Math.Cos(a) * .12, y + R(.02, .18), z + Math.Sin(a) * .12, Math.Cos(a) * v, R(.2, 1) * up, Math.Sin(a) * v, R(.4, .8), size * R(.6, 1.1), size * R(1.1, 1.8), Look.Mix(col, 0xffffff, R(0, .12)), Look.Mix(col, 0xffffff, .12), -.3, 3.2, 0, R(0, 6.283)); }
        }
        void Chips(double x, double y, double z, double dx, double dz, int n, double speed, double size, int col, int kind)
        {
            for (int i = 0; i < n; i++) { double a = Math.Atan2(dz, dx) + R(-1.1, 1.1), v = speed * R(.5, 1.25); Put(Form.Chip, x, y, z, Math.Cos(a) * v, R(.8, 3.4), Math.Sin(a) * v, R(.22, .46), size * R(.7, 1.2), size * .5, col, Look.Mix(col, 0xff9a3a, kind == 2 ? .5 : 0), 9, .6, kind); }
        }
        internal void Blast(double x, double y, double z, double r, int hot, int cold, bool fire)
        {
            Put(Form.Ring, x, .06, z, 0, 0, 0, .32, r * .3, r * 1.15, Look.Mix(Dust, 0xffffff, .25), Dust);
            if (fire && y < 2) Glare(x, z, r * 3, .6, 0xffdc8a, 0xff7a2a);
            if (fire) { Put(Form.Cloud, x, y + r * .3, z, 0, .6, 0, .19, r * .36, r * .68, 0xfffbe2, 0xffa63a, 0, 0, 2, R(0, 6.283)); Put(Form.Star, x, y + .6, z, 0, 0, 0, .12, r * .75, r * 1.1, 0xffffff, 0xffe080, kind: 2, turn: R(0, 1)); for (int i = 0; i < 9; i++) { double a = R(0, 6.283), v = r * R(.8, 2.1); Tongue(x, y + .2, z, Math.Cos(a) * v, R(1.2, 3.4), Math.Sin(a) * v, R(.28, .55), r * R(.13, .21), r * .09, hot, 0xe0401a, -.6, 3); } }
            bool land = y < .5; if (land) { Leave(fire ? Trace.Scorch : Trace.Crater, x, z, r * (fire ? .68 : .52), fire ? 7 : 6, R(0, 6.283)); Clods(x, z, fire ? 6 : 10, r, .1 + .035 * r, fire ? Look.Times(Torn, .8) : Torn); }
            int smoke = Look.Mix(cold, 0x8a7458, fire ? .1 : .22); if (fire) Billow(x, y, z, 6, r * .95, Look.Mix(hot, 0xffe890, .35), Look.Mix(cold, 0x4a403c, .8), .9, .75, 2); else Billow(x, y, z, 6, r, smoke, Look.Mix(cold, 0xffffff, .25), .7, .9); if (fire) Billow(x, y + r * .35, z, 3, r * .75, 0x6a605a, 0xb0a8a0, 2.6, 1.35); // the smoke climbs, the dust rolls out
            jolt = Math.Max(jolt, Math.Min(1, .25 + r * .14));
        }
        int sea; // what lies round the islands: see Look.Sea
        /// <summary>Someone falls into the sea of this world: water, lava, cloud or cream.</summary>
        void Splash(double x, double z)
        {
            double y = Battle.WaterY;
            if (sea == 3)
            {
                Put(Form.Ring, x, y + .15, z, 0, 0, 0, 1, .4, 2.6, 0xfff0a0, 0xff7a1a, kind: 2);
                for (int i = 0; i < 16; i++) { double a = R(0, 6.283), v = R(.4, 2), c = Math.Cos(a), s = Math.Sin(a); if (i % 3 == 0) Tongue(x + c * .5, y + .2, z + s * .5, c * v * .4, R(2, 5), s * v * .4, R(.5, .9), R(.4, .7), .1, 0xffd24a, 0xe8401a); else Put(Form.Ball, x, y + .1, z, c * v, R(3, 7), s * v, R(.7, 1.2), R(.14, .3), .08, 0xffe27a, 0xf0501a, 11, 0, 2); }
                Billow(x, y + .5, z, 5, 1.2, 0x5c544e, 0xa0968e, 2.4, 1.6); return;
            }
            if (sea == 4) { Billow(x, y - .2, z, 9, 1.6, 0xffffff, 0xf2f6ff, 1.6, 1.8); return; } // into the clouds without a sound Put(Form.Ring, x, y + .15, z, 0, 0, 0, .8, .4, 2.6, 0xffffff, 0xcfeaf2, arc: -4); Put(Form.Ring, x, y + .12, z, 0, 0, 0, 1.1, .2, 1.5, 0xe6f6fa, 0xbfe2ec, arc: -3);
            for (int i = 0; i < 14; i++) { double a = R(0, 6.283), v = R(.4, 2.2); Put(Form.Ball, x, y + .1, z, Math.Cos(a) * v, R(3, 7.5), Math.Sin(a) * v, R(.6, 1.1), R(.12, .28), .08, sea == 8 ? 0xffe8f0 : 0xf4fcff, sea == 8 ? 0xff9ac4 : 0xbfe6f2, 11); }
        }
        /// <summary>Water thrown up where one treads, lands or falls in it: rings running out over it, and drops. k: how much, 1 a man's step.</summary>
        void Wash(double x, double z, double top, double k, int drops, double dx = 0, double dz = 0)
        {
            if (mired)
            {   // sand slides in round his legs: a low puff and a few grains
                Put(Form.Ring, x, top + .02, z, 0, 0, 0, .9 + .2 * k, .3 * k, .5 * k + .15, Mire(0xf6e6bc), Mire(0xd9b878));
                for (int i = 0; i < 3 + drops / 2; i++) { double a = R(0, 6.283), v = R(.25, .7) * Math.Sqrt(k); Smoke(x + Math.Cos(a) * .2 * k, top, z + Math.Sin(a) * .2 * k, Math.Cos(a) * v + dx, R(.5, 1.1), Math.Sin(a) * v + dz, R(.35, .6), .07, .2 * Math.Sqrt(k), Mire(0xe8c98a), Mire(0xf0dcb0), 3); }
                return;
            }
            if (molten)
            {   // lava is thick: a glowing ring that does not go far, a few heavy gobs
                Put(Form.Ring, x, top + .03, z, 0, 0, 0, .8 + .2 * k, .25 * k, .5 * k + .15, 0xfff0a0, 0xff7a1a, kind: 2); Glare(x, z, .7 * k + .3, .5, 0xffd060, 0xff6a1a);
                for (int i = 0; i < (drops + 1) / 2 + 1; i++) { double a = R(0, 6.283), v = R(.3, .9) * Math.Sqrt(k); Put(Form.Ball, x, top + .04, z, Math.Cos(a) * v + dx, R(1.3, 2.6) * Math.Sqrt(k), Math.Sin(a) * v + dz, R(.35, .6), R(.06, .11) * Math.Sqrt(k), .03, 0xffe27a, 0xf0501a, 9, 0, 2); }
                return;
            }
            Put(Form.Ripple, x, top + .025, z, 0, 0, 0, 1 + .3 * k, .3 * k, .75 * k + .35, 0xeefbfc, 0xc4e8ec); if (k > 1.2) Put(Form.Ripple, x, top + .02, z, 0, 0, 0, 1.5, .1 * k, 1.1 * k, 0xeefbfc, 0xc4e8ec);
            for (int i = 0; i < drops; i++) { double a = R(0, 6.283), v = R(.3, 1.1) * Math.Sqrt(k); Put(Form.Ball, x, top + .04, z, Math.Cos(a) * v + dx, R(1.1, 2.5) * Math.Sqrt(k), Math.Sin(a) * v + dz, R(.3, .55), R(.05, .09) * Math.Sqrt(k), .02, 0xf6fdff, 0xc4e8f0, 9); }
        }
        /// <summary>Whoever wades the lava: flames lick at his legs, smoke goes up; the dragonkin only stir it.</summary>
        void Sear(Fighter f, double wide, double vx, double vz)
        {
            double a = R(0, 6.283), c = Math.Cos(a), s = Math.Sin(a), q = wide * R(.8, 1.15) + .06; if (f.Def.Race == "drake") { if (R(0, 1) < .2) Put(Form.Chip, f.X + c * q, .1, f.Z + s * q, c * .3, R(1, 1.8), s * .3, R(.4, .7), .04, .01, 0xffe27a, 0xff6a1a, -.4, 1.2, 2); return; }
            Tongue(f.X + c * q, .04, f.Z + s * q, vx * .5, R(.7, 1.3), vz * .5, R(.3, .5), (.13 + .05 * Math.Min(3, wide)) * R(.8, 1.35), .04, 0xffe07a, 0xf0401a);
            double what = R(0, 1); if (what < .16) Smoke(f.X + c * q, .5, f.Z + s * q, vx * .3, R(.9, 1.5), vz * .3, R(.7, 1.1), .1, R(.22, .36), f.Def.Race == "ice" ? 0xffffff : 0x5c544e, f.Def.Race == "ice" ? 0xe8f4fa : 0x9c948c, -.4, 1.2);
            else if (what < .4) Put(Form.Chip, f.X + c * q, .12, f.Z + s * q, vx * .4 + c * R(.2, .7), R(1.4, 2.6), vz * .4 + s * R(.2, .7), R(.4, .8), .035, .01, 0xffe27a, 0xff6a1a, -.5, 1.3, 2);
        }
        /// <summary>The armies' colours: what is made of jelly splashes in its own.</summary>
        public readonly int[][] Colours = { new[] { 0x3d6fd6, 0x274a9a, 0x8fb0f0 }, new[] { 0xd6463d, 0x9a2f28, 0xf09a8f } };
        int Goo(Fighter f) => f == null || f.Def.Race != "jelly" || f.Def.Id == "slinger" ? 0x7fe05a : Look.Mix(Colours[f.Team][0], Colours[f.Team][2], .4);
        static bool Runny(Fighter f) => f.Def.Race == "jelly";
        /// <summary>Drops of jelly, thrown all round or along (dx, dz): they stretch as they fly and lie as flat blots where they come down.</summary>
        void Gobs(double x, double y, double z, double dx, double dz, int n, double speed, double size, int col)
        {
            bool all = dx == 0 && dz == 0; for (int i = 0; i < n; i++) { double a = all ? (i + R(0, .8)) * 6.283 / n : Math.Atan2(dz, dx) + R(-1, 1), v = speed * R(.4, 1.2); Put(Form.Gob, x, y, z, Math.Cos(a) * v, R(1.4, 3.8), Math.Sin(a) * v, 1.5, size * R(.45, 1.1), 0, Look.Mix(col, 0xffffff, R(0, .25)), 0, 10.5, .5, 0, R(0, 6.283)); }
        }
        /// <summary>One of them: a drop drawn out along its way, or (kind 1) a blot that dries up from the rim.</summary>
        void Gob(Shape s, in Bit q, double k)
        {
            if (q.Kind == 1)
            {
                double r = q.S0 * Math.Min(1, .55 + q.Age * 7) * Math.Pow(1 - k, .4), h = Math.Min(.07, q.S0 * .3) * (1 - k * .7) * (1 + .5 * Math.Exp(-q.Age * 9) * Math.Cos(q.Age * 40)); if (r < .015) return; const int n = 14; int rim = Look.Mix(q.C0, 0xffffff, .22), top = s.Vertex(q.X, q.Y + h, q.Z, 0, 1, 0, q.C0, 1, 5), at = s.Count;
                for (int ring = 0; ring < 2; ring++) for (int i = 0; i < n; i++) { double a = q.Turn + i * 2 * Math.PI / n, w = r * (ring == 0 ? .66 : 1) * (1 + .13 * Math.Sin(a * 3 + q.Turn * 5) + .08 * Math.Sin(a * 5 + q.Turn * 9)), c = Math.Cos(a), e = Math.Sin(a), lean = ring == 0 ? .35 : .85; s.Vertex(q.X + c * w, q.Y + (ring == 0 ? h * .8 : 0), q.Z + e * w, c * lean, Math.Sqrt(1 - lean * lean), e * lean, ring == 0 ? q.C0 : rim, 1, 5); }
                for (int i = 0; i < n; i++) { int j = (i + 1) % n; s.Tri(top, at + j, at + i); s.Tri(at + i, at + j, at + n + i); s.Tri(at + j, at + n + j, at + n + i); }
                return;
            }
            double v = Math.Sqrt(q.VX * q.VX + q.VY * q.VY + q.VZ * q.VZ) + 1e-6, dx = q.VX / v, dy = q.VY / v, dz = q.VZ / v, pull = Math.Min(.8, v * .13) * (.85 + .15 * Math.Sin(q.Age * 30 + q.Turn)), thin = q.S0 * (1 - pull * .3), way = q.S0 * pull; int at0 = s.Count;
            foreach (var p in ico) { double d = p[0] * dx + p[1] * dy + p[2] * dz, on = d * way - (d < 0 ? way * .6 * d * d : 0); s.Vertex(q.X + p[0] * thin + dx * on, q.Y + p[1] * thin + dy * on, q.Z + p[2] * thin + dz * on, p[0], p[1], p[2], q.C0, 1, 5); }
            for (int i = 0; i < faces.Length; i += 3) s.Tri(at0 + faces[i], at0 + faces[i + 1], at0 + faces[i + 2]);
        }
        bool molten, mired; // the wet he stands in is lava, or quicksand
        static int ChipOf(Fighter f, out int kind)
        {
            kind = 0; if ((f.Def.Race == "gem" || f.Def.Race == "shroom" || f.Def.Id == "ginger" || f.Def.Id == "toffee") && hues.TryGetValue(f.Def.Id, out var own)) return own[0];
            switch (f.Def.Race)
            {
                case "undead": return 0xefe6cf; case "gem": return 0xb98af0; case "jelly": return 0x8ee89a; case "candy": return 0xff9ac0; case "paper": return 0xf6f1e4; case "ice": return 0xcdeeff; case "flora": return 0x8fcf5a;
                case "sand": return 0xe6c888; case "shroom": return 0xf0d8b8; case "insect": return 0xc8e060;
            }
            if (f.Def.Id == "treant") return 0x8fcf5a; kind = 2; return 0xffe08a; // steel on steel
        }

        /// <summary>What comes off a fighter near his end: sweat, smoke from an engine, crumbs of what he is made of.</summary>
        void Drip(Fighter f, double head, double wide, double big)
        {
            double a = R(0, 6.283), c = Math.Cos(a), s = Math.Sin(a); int col = ChipOf(f, out int kind);
            if (f.Def.Race == "gear" || Engines.Contains(f.Def.Id)) { for (int i = 0; i < 2; i++) Smoke(f.X + c * wide * .3, f.Y + head * .75, f.Z + s * wide * .3, R(-.15, .15), R(.7, 1.2), R(-.15, .15), R(.7, 1.1), .1 * big, .3 * big, 0x57504a, 0x9a928a, -.3, 1.2); return; }
            if (Runny(f)) { Gobs(f.X + c * wide * .7, f.Y + head * R(.3, .6), f.Z + s * wide * .7, c, s, 1, .6, .09 * big, Goo(f)); return; }
            if (kind == 0) { Put(Form.Chip, f.X + c * wide * .6, f.Y + head * R(.45, .8), f.Z + s * wide * .6, c * .6, R(.4, 1), s * .6, .6, .07 * big, .05 * big, col, col, 7, .4); return; }
            for (int i = 0; i < 2; i++) { double q = a + i * 2.4; Put(Form.Ball, f.X + Math.Cos(q) * wide * .45, f.Y + head * .93, f.Z + Math.Sin(q) * wide * .45, Math.Cos(q) * R(.7, 1.1), R(1.1, 1.7), Math.Sin(q) * R(.7, 1.1), .5, .04 * big, .026 * big, 0xd8f2ff, 0x8fd0ff, 6, .3); }
        }
        static readonly HashSet<string> Engines = new HashSet<string> { "catapult", "ballista", "iron", "walker" };

        /* ---- watching the battle ---- */
        public void Step(Battle b, double dt)
        {
            if (b.Flares == null) b.Flares = new List<Battle.Flare>(); foreach (var q in b.Flares) Due(q); b.Flares.Clear(); Late(dt); // from now on the battle notes for us what is to be seen
            foreach (var s in seen.Values) s.Left = true; foams.Clear(); heaps.Clear(); foamT += dt;
            foreach (var f in b.Fighters)
            {
                if (!seen.TryGetValue(f, out var s)) { seen[f] = new Seen { Hp = f.Hp, X = f.X, Y = f.Y, Z = f.Z, Dead = f.Dead, Attacking = f.Attacking, Far = R(0, .8) }; if (f.Comes != Coming.None && b.Time > .1) Arrive(f); continue; }
                s.Left = false; bool here = !(f.Under || f.Hidden || f.Inside != null), land = Battle.OnGround(f.X, f.Z); double head = Fighter.HeadH(f), wide = f.Def.Radius, big = Math.Min(2.2, .7 + f.Mass * .3), sin = Math.Sin(f.Face), cos = Math.Cos(f.Face); // big: a mammoth's dust is not a man's
                double lost = s.Hp - f.Hp, dx = f.X - s.X, dz = f.Z - s.Z, far = Math.Sqrt(dx * dx + dz * dz); s.Hp = f.Hp; s.Heal -= dt;
                if (lost > f.MaxHp * .012 && lost > .8 && here && !s.Dead)
                {
                    double l = Math.Sqrt(f.KX * f.KX + f.KZ * f.KZ), kx = l > .1 ? f.KX / l : -sin, kz = l > .1 ? f.KZ / l : -cos, y = f.Y + head * R(.58, .88); double hard = Math.Min(1, lost / f.MaxHp * 2.5);
                    if (Runny(f)) Gobs(f.X - kx * wide * .7, y, f.Z - kz * wide * .7, kx, kz, 3 + (int)(hard * 7), 2.2 + hard * 2.4, .1 + .08 * hard, Goo(f)); else Shed(f, f.X - kx * wide * .7, y, f.Z - kz * wide * .7, kx, kz, hard); if (hard > .12) Put(Form.Star, f.X - kx * wide * .9, y, f.Z - kz * wide * .9, 0, 0, 0, .14, .3 + .3 * hard, .55 + .5 * hard, 0xffffff, 0xffe9a0, kind: 2, turn: R(0, 1.5));
                }
                else if (lost < -Math.Max(1.5, f.MaxHp * .01) && here && !f.Dead && s.Heal <= 0) { s.Heal = .45; if (Gift(b, f, head, out wait) || -lost > f.MaxHp * .025) { s.Heal = .8; Put(Form.Ribbon, f.X, f.Y, f.Z, 0, 0, 0, .8, wide + .34, head * .95, 0x4ee07a, 0xc8ffd2, kind: 2, turn: R(0, 6.283)); Put(Form.Ring, f.X, f.Y + .05, f.Z, 0, 0, 0, .55, wide * .5, wide + .75, 0xc8ffd2, 0x4ee07a, kind: 2); } for (int i = 0; i < 2; i++) Put(Form.Cross, f.X + R(-.35, .35), f.Y + head * R(.6, 1), f.Z + R(-.35, .35), 0, R(.7, 1.1), 0, R(.7, 1), .25, .17, 0x35d868, 0x9af5ae, kind: 2); wait = 0; }
                double top = 0; bool wet = here && land && f.Y < .1 && !f.Def.Has("fly") && b.WaterAt(f.X, f.Z, out top) > .05; molten = !wet && here && land && f.Y < .1 && !f.Def.Has("fly") && f.LavaHere; if (molten) { wet = true; top = .045; if (!f.Dead && (s.Sear -= dt) <= 0) { s.Sear = R(.06, .1); Sear(f, wide, dt > 0 && far < 2 ? dx / dt : 0, dt > 0 && far < 2 ? dz / dt : 0); } if (!f.Dead) Shine(f.X, f.Z, wide + .75, 0xffd070, .5); } mired = !wet && here && land && f.Y < .1 && !f.Def.Has("fly") && f.MireHere > 0; if (mired) { wet = true; top = .045; }
                if (here && !f.Dead && f.Y < .1 && Battle.Map.Bush.Length > 0 && far > 1e-4 && far < 2 && !f.Def.Has("fly") && Battle.Map.InBush(f.X, f.Z) && (s.Rustle += far) > .45) { s.Rustle = R(-.1, .1); Rustle(f.X, f.Z, wide, dx / far, dz / far); }
                if (f.Def.Id == "sandworm" && here && land && !f.Dead) heaps.Add((f.X, f.Z, f.Face));
                if (wet && !molten && !mired && !f.Under) Foam(f, top, wide, far < 2 && dt > 0 ? dx / dt : 0, far < 2 && dt > 0 ? dz / dt : 0);
                if (f.Dead && !s.Dead && f.Y > -.5) { if (wet) Wash(f.X, f.Z, top, 1.3 + big * .5, 10); else Puff(f.X, f.Y + .1, f.Z, 7, (1 + wide) * 1.6, .1 + .1 * big, Dust); if (Runny(f)) Gobs(f.X, f.Y + head * .5, f.Z, 0, 0, 10 + (int)(big * 3), 2 + wide, .1 + .05 * big, Goo(f)); else Shed(f, f.X, f.Y + head * .5, f.Z, 0, 0, .4); }
                s.Dead = f.Dead;
                if ((s.Beat -= dt) <= 0 && here && !f.Dead && Cheers.TryGetValue(f.Def.Id, out var cheer) && (f.Def.Id == "banner" || f.Attacking > s.Attacking + .05)) { s.Beat = 1.1; if (Cheer(b, f, cheer.near, cheer.far) && f.Def.Id == "banner") s.Beat = 2.1; }
                if (f.Attacking > s.Attacking + .05 && !f.Dead && here) Blow(f, head, wide, big, sin, cos); s.Attacking = f.Attacking;
                if (s.Y > .3 && f.Y < .08 && wet) { Wash(f.X, f.Z, top, .9 + big * .7, 12); if (f.Mass > 2) jolt = Math.Max(jolt, .3); }
                else if (s.Y > .3 && f.Y < .08 && land) { Puff(f.X, .05, f.Z, 5, 1.8 * big, .17 * big, Dust); if (f.Mass > 2) { Put(Form.Ring, f.X, .05, f.Z, 0, 0, 0, .3, wide, wide * 3, Dust, Dust); jolt = Math.Max(jolt, .3); } }
                if (s.Y > Battle.WaterY + .6 && f.Y <= Battle.WaterY + .6) { Splash(f.X, f.Z); s.Gone = true; }
                if (Print >= 0 && !f.Dead && here && !wet && f.Y < .1 && far > 1e-4 && far < 2 && far < dt * 9) Go(f, s, dx, dz, far);
                if (wet && !f.Dead) { if (far < 2 && (s.Far += far + dt * .2) > (f.Mass > 2.5 ? 1 : .75)) { s.Far = R(-.1, .1); bool goes = far / dt > .8; Wash(f.X, f.Z, top, (goes ? .55 : .4) + big * .4, goes ? f.Mass > 2.5 ? 6 : 3 : 0, dx / dt * .25, dz / dt * .25); } } // rings about his legs, drops when he runs
                else if (!f.Dead && here && f.Y < .1 && land && !f.Def.Has("fly") && f.Def.Id != "ghost" && f.Def.Id != "genie" && f.Def.Id != "siren" && far > 0 && far < 2 && far / dt > 1.7 && (s.Far += far) > (f.Mass > 2.5 ? .8 : 1.5)) { s.Far = R(-.3, .2); if (Runny(f) && f.Def.Id != "slinger") Put(Form.Gob, f.X - dx / far * wide * .5 + R(-.1, .1), Floor + .012, f.Z - dz / far * wide * .5 + R(-.1, .1), 0, 0, 0, R(1.1, 1.6), wide * R(.4, .6), 0, Goo(f), 0, kind: 1, turn: R(0, 6.283)); else for (int i = 0; i < 3; i++) Put(Form.Cloud, f.X - dx / far * wide + R(-.16, .16), .06, f.Z - dz / far * wide + R(-.16, .16), dx / dt * R(.05, .3), R(.5, 1.2), dz / dt * R(.05, .3), R(.3, .55), R(.07, .12) * big, R(.05, .2) * big, Look.Mix(Dust, 0xffffff, .14), Look.Mix(Dust, 0xffffff, .36), .4, 2.6, 0, R(0, 6.283)); } // light, carried along a little, up and gone: lumps that lay where they fell looked like stones
                if (f.BurnT > 0 && !f.Dead && here && (s.Burn -= dt) <= 0) { s.Burn = .055; Alight(f, head, wide, far < 2 && dt > 0 ? dx / dt : 0, far < 2 && dt > 0 ? dz / dt : 0); }
                else if (f.VenomT > 0 && !f.Dead && here && (s.Burn -= dt) <= 0) { s.Burn = .13; Bilious(f, head, wide, far < 2 && dt > 0 ? dx / dt : 0, far < 2 && dt > 0 ? dz / dt : 0); }
                Held(f, s, dt, head, wide, here);
                if (!f.Dead && here && f.IceT <= 0 && f.StoneT <= 0 && FighterMotion.Worn(f) is double worn && worn > .3 && (s.Drip -= dt * worn) <= 0) { s.Drip = R(.35, .8); Drip(f, head, wide, big); }
                if (f.Def.Id == "dragon" && !f.Dead && here && f.IceT <= 0 && f.StoneT <= 0 && (s.Snort -= dt) <= 0) { s.Snort = R(0, 1) < .72 ? .13 : R(1.1, 2.2); for (int i = -1; i < 2; i += 2) Put(Form.Cloud, f.X + sin * 1.95 + cos * .13 * i, f.Y + 2.55, f.Z + cos * 1.95 - sin * .13 * i, sin * .3 + cos * .25 * i + dx / dt * .5, R(.25, .5), cos * .3 - sin * .25 * i + dz / dt * .5, R(.6, .95), .06, R(.17, .25), 0x5c5450, 0xb8b0aa, -.5, 1.6, 0, R(0, 6.283)); } // smoke from the old dragon's nostrils, in short snorts
                s.X = f.X; s.Y = f.Y; s.Z = f.Z;
            }
            foreach (var gone in seen.Where(q => q.Value.Left).Select(q => q.Key).ToList()) { var s = seen[gone]; if (s.Y < -3 && !s.Gone) Splash(s.X, s.Z); seen.Remove(gone); }
            Shafting(dt);
            for (int i = flying.Count - 1; i >= 0; i--) if (!b.Arrows.Contains(flying[i])) { Lands(flying[i]); flying.RemoveAt(i); }
            foreach (var p in b.Arrows) if (!flying.Contains(p)) flying.Add(p); else if ((p.Fire || p.Kind == "fire") && rnd.NextDouble() < dt * 24) { double t = p.Progress; Tongue(p.SX + (p.TX - p.SX) * t, p.SY * (1 - t) + p.Peak * 4 * t * (1 - t), p.SZ + (p.TZ - p.SZ) * t, 0, .5, 0, .3, .1, .03, 0xffc04a, 0xe0401a); }
            foreach (var q in b.Rolls) if (rnd.NextDouble() < dt * 16) Put(Form.Cloud, q.X - q.UX * .5, .08, q.Z - q.UZ * .5, R(-.5, .5), R(.3, .9), R(-.5, .5), R(.4, .7), .12, R(.24, .36), Dust, Look.Mix(Dust, 0xffffff, .2), -.2, 2, 0, R(0, 6.283));
            if (b.Flames.Count > 0 && (flame -= dt) <= 0) { flame = .05; foreach (var q in b.Flames) { double a = R(0, 6.283), r = Math.Sqrt(R(0, 1)) * q.R * .9; Tongue(q.X + Math.Cos(a) * r, .04, q.Z + Math.Sin(a) * r, 0, R(.4, 1.1), 0, R(.4, .7), R(.17, .28), .06, 0xffc93a, 0xf0401a); } }
            if (b.Clouds.Count > 0 && (cloud -= dt) <= 0) { cloud = .07; foreach (var q in b.Clouds) { double a = R(0, 6.283), r = Math.Sqrt(R(0, 1)) * q.R * .85; Put(Form.Cloud, q.X + Math.Cos(a) * r, R(.2, .6), q.Z + Math.Sin(a) * r, R(-.2, .2), R(.1, .4), R(-.2, .2), R(.7, 1.1), .22, .42, 0xe6d8b0, 0xf4ecd2, -.1, 1); } }
            Prune(dt); Fly(dt);
        }

        /// <summary>All that is in the air already goes on its way: enough by itself while there is no battle.</summary>
        public void Fly(double dt)
        {
            Wear(dt); for (int i = bits.Count - 1; i >= 0; i--)
            {
                var q = bits[i]; q.Age += dt; if (q.Age < 0) { bits[i] = q; continue; } if (q.Age >= q.Life) { bits[i] = bits[bits.Count - 1]; bits.RemoveAt(bits.Count - 1); continue; }
                double k = Math.Exp(-q.Drag * dt); q.VX *= k; q.VZ *= k; q.VY = q.VY * k - q.Pull * dt; q.X += q.VX * dt; q.Y += q.VY * dt; q.Z += q.VZ * dt;
                if ((q.Form == Form.Chip || q.Form == Form.Clod) && q.Y < .04 && q.Y > -1 && q.VY < 0) { q.Y = .04; q.VY *= -.4; q.VX *= .6; q.VZ *= .6; } if (q.Form == Form.Scrap) Fall(ref q, dt); else if (q.Form == Form.Gob && q.Kind == 0 && q.VY < 0 && q.Y < .05 && q.Y > -.4 && Battle.OnGround(q.X, q.Z)) { q.Kind = 1; q.Y = Floor + .015; q.VX = q.VY = q.VZ = q.Pull = 0; q.S0 *= 1.7; q.Age = 0; q.Life = R(1.3, 2.2); } bits[i] = q;
            }
        }

        /// <summary>Someone is put on the field: dust, or a splash where he stands in water (top: how high it is there, 0 where it is dry).</summary>
        public void Set(double x, double z, double wide, double mass, bool flies, double top)
        {
            double big = Math.Min(2.2, .7 + mass * .3); if (top > 0) { if (!flies) Wash(x, z, top, .7 + big * .6, 9); return; }
            if (flies) { Puff(x, .04, z, 4, 1.1 * big, .1 * big, Dust, .3); return; }
            Puff(x, .05, z, 5 + (int)(big * 2), (1 + wide) * 1.25, .1 + .06 * big, Dust, .5); Put(Form.Ring, x, .05, z, 0, 0, 0, .3, wide, wide * 1.7 + .5, Look.Mix(Dust, 0xffffff, .5), Dust);
            if (mass > 2) { Clods(x, z, 6, wide * 1.2, .1, Look.Mix(Dust, 0x5a4028, .6)); jolt = Math.Max(jolt, Math.Min(.35, .08 * mass)); }
        }
        /// <summary>Someone is taken off the field: a little cloud stays in his place.</summary>
        public void Unset(double x, double z, double wide, double high)
        {
            for (int i = 0; i < 9; i++) { double a = i * 2.4 + R(-.3, .3), far = wide * Math.Sqrt(i / 9.0) * .75; Put(Form.Cloud, x + Math.Cos(a) * far, high * R(.3, .75), z + Math.Sin(a) * far, Math.Cos(a) * .8, R(.1, .7), Math.Sin(a) * .8, R(.3, .55), .14 + .2 * wide, .24 + .42 * wide, Look.Mix(Dust, 0xffffff, .55), Look.Mix(Dust, 0xffffff, .75), -.3, 3.4); }
        }

        enum Cut { None, Down, Across, Back, Up, Round, Thrust, Claws }
        /// <summary>What his blow draws in the air; for those who strike in the common way it is the blow of the figure (see Swings).</summary>
        static Cut CutOf(Fighter f)
        {
            switch (f.Def.Id)
            {
                case "spear": case "angler": case "spire": case "bamboo": case "triton": case "wasp": case "mosquito": case "rider": return Cut.Thrust;
                case "werewolf": case "griffin": case "harpy": return Cut.Claws;
                case "kraken": return Cut.Across;
                case "stag": return f.Blows % 2 == 0 ? Cut.Up : Cut.Across; // tossed up, or swept aside: as FighterMotion.Beast moves
                case "ghost": case "iron": case "bouncer": case "icegolem": case "walker": case "ant": case "beetle": case "cicada": case "sandworm": case "basilisk": case "hound": case "devourer": case "slime": case "slimelet": case "jking": case "droplet": case "mimic": case "studen": case "pdragon": case "boa": case "turtle": case "toffee": case "tort": return Cut.None;
                default:
                    switch (Swings.Of(f.Def.Id, f.Blows)) { case Swing.Across: return Cut.Across; case Swing.Back: return Cut.Back; case Swing.Up: return Cut.Up; case Swing.Stab: return Cut.Thrust; case Swing.Rake: return Cut.Claws; case Swing.Twirl: return Cut.Round; case Swing.Punch: return Cut.None; default: return Cut.Down; }
            }
        }

        void Blow(Fighter f, double head, double wide, double big, double sin, double cos)
        {
            bool land = f.Y < .3; double fx = f.X + sin * (wide + .55), fz = f.Z + cos * (wide + .55), y = f.Y + head * .6;
            switch (f.Def.Kind)
            {
                case "stomp": case "smash":
                    Put(Form.Ring, fx, .06, fz, 0, 0, 0, .36, .4, 1.9 * big, Look.Mix(Dust, 0xffffff, .4), Dust); Puff(fx, .05, fz, 8, 2.6 * big, .2 * big, Dust, 1); Chips(fx, .2, fz, sin, cos, 6, 3, .12, Look.Times(Dust, .7), 0); if (land) { Leave(Trace.Cracks, fx, fz, 1.15 * big, 4.5, R(0, 6.283)); Clods(fx, fz, 5, 1.2 * big, .11 * big, Look.Times(Dust, .62)); } jolt = Math.Max(jolt, .45); break;
                case "breath": break; // the fire itself is noted by the battle (Jet)
                case "melee": case "charge": case "spin":
                {
                    var cut = CutOf(f); if (cut == Cut.None) break; double reach = (wide + Math.Max(.7, f.Def.Range * .6)) * 1.1, w = .16 + .07 * big, sy = f.Y + head * .68;
                    if (cut == Cut.Thrust) Put(Form.Thrust, f.X + sin * (wide + reach * .5), f.Y + head * (f.Def.Has("fly") ? .7 : .52), f.Z + cos * (wide + reach * .5), 0, 0, 0, .16, reach * .7, .05 + .02 * big, 0xffffff, 0xfff0c4, kind: 2, turn: f.Face);
                    else if (cut == Cut.Claws) for (int i = -1; i <= 1; i++) Put(Form.Slash, f.X, sy + i * .15 * big, f.Z, 0, 0, 0, .22, reach, w * .5, 0xffffff, 0xffe2c0, kind: 2, turn: f.Face, arc: (Swings.Of(f.Def.Id, f.Blows) == Swing.Rake ? Swings.Left(f.Def.Id, f.Blows) : f.Blows % 2 == 1) ? -2 : 2);
                    else Put(Form.Slash, f.X, sy, f.Z, 0, 0, 0, .22, reach, w, 0xffffff, 0xfff0c4, kind: 2, turn: f.Face, arc: cut == Cut.Down ? 1 : cut == Cut.Up ? -1 : cut == Cut.Round ? 3 : cut == Cut.Back ? -2 : 2);
                    if (cut == Cut.Down && f.Mass >= 3.5 && land) { double px = f.X + sin * (wide + .9), pz = f.Z + cos * (wide + .9); Leave(Trace.Cracks, px, pz, .8 + .1 * big, 3.5, R(0, 6.283)); Clods(px, pz, 4, 1.1, .11, Torn); Puff(px, .05, pz, 4, 1.8, .16, Dust); jolt = Math.Max(jolt, .25); } // a tree trunk or a pillar comes down
                    break;
                }
                case "shot": case "bolt": case "boulder":
                    if (f.Def.Kind == "shot") { if (f.Y < 1) Glare(fx + sin, fz + cos, 1.7, .16, 0xffe08a, 0xffb040); Put(Form.Star, fx + sin * .4, f.Y + .95, fz + cos * .4, 0, 0, 0, .1, .5, .75, 0xfff6c0, 0xffb040, kind: 2, turn: R(0, 1)); }
                    for (int i = 0; i < 4; i++) Put(Form.Cloud, fx + sin * .4, f.Y + .95, fz + cos * .4, sin * R(.6, 2.4) + R(-.4, .4), R(.2, .8), cos * R(.6, 2.4) + R(-.4, .4), R(.5, .9), .1, R(.22, .34), 0xe8e4dc, 0xffffff, -.5, 2.6, 0, R(0, 6.283)); break;
            }
        }

        void Lands(Arrow p)
        {
            if (p.Progress < .9) return; double x = p.TX, z = p.TZ;
            switch (p.Kind)
            {
                case "boulder": Blast(x, 0, z, Math.Max(1.2, p.Aoe), 0xffc04a, Dust, false); break;
                case "bomb": Blast(x, 0, z, Math.Max(1.2, p.Aoe), 0xffb02e, 0xb4aaa2, true); break;
                case "fire": Blast(x, .1, z, Math.Max(.7, p.Aoe * .7), 0xffb02e, 0xc9bfb6, true); break;
                case "arrow": case "dart": Lodge(p, x, z); break; // it stands quivering where it fell, or in him whom it hit
                case "ice": Leave(Trace.Frost, x, z, .75, 2.6, R(0, 6.283)); Chips(x, .5, z, 1, 0, 5, 2.6, .12, 0xcdeeff, 0); Chips(x, .5, z, -1, 0, 5, 2.6, .12, 0xe8f8ff, 0); Puff(x, .2, z, 3, 1, .16, 0xe4f6ff); break;
                case "hive": Puff(x, .3, z, 5, 1.6, .14, 0xf2c94c); break;
                default: Puff(x, .02, z, 2, .7, .09, Dust, .5); break;
            }
        }

        /* ---- drawing ---- */
        /// <summary>Puts them all into Shape, stars and crosses turned to the eye.</summary>
        public void Draw(double ex, double ey, double ez)
        {
            var s = Shape; s.Clear(); Mist.Clear(); puffs.Clear(); int fine = 0; eyeX = ex; eyeY = ey; eyeZ = ez; Traces(s); // light thrown on the ground comes after what lies there
            foreach (var q in bits)
            {
                if (q.Age < 0) continue; double k = q.Age / q.Life, ease = 1 - (1 - k) * (1 - k), size = q.S0 + (q.S1 - q.S0) * ease; int col = Look.Mix(q.C0, q.C1, k);
                switch (q.Form)
                {
                    case Form.Ball:
                        {
                            if (q.Kind == 2) { double X = q.X - ex, Y = q.Y - ey, Z = q.Z - ez; fronts.Add((q, k, size * Math.Min(1, (1 - k) * 2.6))); puffs.Add(new Haze { Kind = 99 + fronts.Count, Far = X * X + Y * Y + Z * Z }); break; } // a mote of light
                            double r = size * Math.Min(1, (1 - k) * 2.6), dx = ex - q.X, dy = ey - q.Y, dz = ez - q.Z; bool near = r * r > 3e-4 * (dx * dx + dy * dy + dz * dz) && fine < Round; // a puff before the very eye must be round, one far off may have corners
                            if (near) { fine++; Ball(s, q.X, q.Y, q.Z, r, col, q.Kind, smooth, smoothFaces, q.Kind == 0); } else Ball(s, q.X, q.Y, q.Z, r, col, q.Kind, ico, faces, q.Kind == 0); break;
                        }
                    case Form.Cloud:
                        {
                            double r = size * Math.Min(1.3, .7 + k * 4), dx = ex - q.X, dy = ey - q.Y, dz = ez - q.Z; int kind = (int)(Math.Abs(q.Turn) * 7) % clouds.Length; if (q.Kind == 2) col = Look.Mix(q.C0, q.C1, Math.Min(1, k * 1.6)); if (r < .01) break; bool near = r * r > 1.2e-3 * (dx * dx + dy * dy + dz * dz) && fine < Round - 3;
                            if (near) fine += 4; Cloud(near ? finer[kind] : clouds[kind], near ? finestFaces : smoothFaces, q.X, q.Y, q.Z, r, q.Turn + k * .5, col, .9 * Math.Min(1, (1 - k) * 1.7), dx * dx + dy * dy + dz * dz, q.Kind == 2 ? 9 : 7); break;
                        }
                    case Form.Thrust: { double X = q.X - ex, Y = q.Y - ey, Z = q.Z - ez; fronts.Add((q, k, 0)); puffs.Add(new Haze { Kind = 99 + fronts.Count, Far = X * X + Y * Y + Z * Z }); break; }
                    case Form.Gob: Gob(s, q, k); break;
                    case Form.Scrap: Scrap(s, q, k); break;
                    case Form.Ripple: Ripple(q, size, col, (1 - k) * Math.Sqrt(1 - k) * .6); break;
                    case Form.Ribbon: Ribbons(q, k, col); break;
                    case Form.Glare: if (glares.Count < MostGlares) glares.Add((q.X, q.Z, size, col, .85 * (1 - k) * (1 - k * .5))); break;
                    case Form.Clod: { double w = size * Math.Min(1, (1 - k) * 3.5), a = q.Turn + Math.Min(q.Age, .9) * 9; Dart(s, q.X, q.Y, q.Z, Math.Cos(a), Math.Sin(a) * .7, Math.Sin(q.Turn * 3), w, w * .8, col, 0); break; }
                    case Form.Flame: Flame(s, q, k, size * Math.Min(Math.Min(1, .35 + k * 6), (1 - k) * 2.2)); break;
                    case Form.Chip: { double l = Math.Sqrt(q.VX * q.VX + q.VY * q.VY + q.VZ * q.VZ) + 1e-6, w = size * Math.Min(1, (1 - k) * 2.2); Dart(s, q.X, q.Y, q.Z, q.VX / l, q.VY / l, q.VZ / l, w * (q.Kind == 2 ? 1.9 : 1), w * (q.Kind == 2 ? .32 : .6), col, q.Kind); break; }
                    case Form.Ring: Ring(s, ex, ey, ez, q, k, size, (q.Kind == 2 || q.Arc != 0 ? Math.Min(q.Arc == 2 ? .11 : .32, (q.S1 - q.S0) * .16) : (q.S1 - q.S0) * .3) * (1 - k) + .01, col); break;
                    default:
                        {
                            double fx = ex - q.X, fy = ey - q.Y, fz = ez - q.Z, l = Math.Sqrt(fx * fx + fy * fy + fz * fz) + 1e-6; fx /= l; fy /= l; fz /= l; double rx = fz, rz = -fx, rl = Math.Sqrt(rx * rx + rz * rz) + 1e-6; rx /= rl; rz /= rl; double ux = fy * rz, uy = fz * rx - fx * rz, uz = -fy * rx; // across and up, as the eye sees it
                            if (q.Form == Form.Slash || q.Form == Form.Star || q.Form == Form.Cross || q.Form == Form.Call) { fronts.Add((q, k, size)); puffs.Add(new Haze { Kind = 99 + fronts.Count, Far = l * l }); break; } // drawn among the puffs: see Front
                            break;
                        }
                }
            }
            for (int i = 0; i < threads.Count; i++) { int m = threads[i].at + threads[i].n / 2 * 3; double X = places[m] - ex, Y = places[m + 1] - ey, Z = places[m + 2] - ez; puffs.Add(new Haze { Kind = Threads + i, Far = X * X + Y * Y + Z * Z }); }
            Glares(); Heaps(); Foams(); Whirls(ex, ey, ez); Blazes(ex, ey, ez); Surfing(ex, ey, ez); Mists(); Driven();
        }

        static readonly double[][] ico = Scenery.Ico(); static readonly int[] faces = Scenery.IcoFaces;
        /// <summary>The same ball with every face cut in four, and how many such may be drawn at once.</summary>
        static readonly double[][] smooth; static readonly int[] smoothFaces; const int Round = 70;
        static Effects()
        {
            var v = new List<double[]>(ico); var f = new List<int>(); var mid = new Dictionary<(int, int), int>();
            int Mid(int a, int b) { var key = a < b ? (a, b) : (b, a); if (mid.TryGetValue(key, out int at)) return at; var m = new double[3]; for (int i = 0; i < 3; i++) m[i] = v[a][i] + v[b][i]; double l = Math.Sqrt(m[0] * m[0] + m[1] * m[1] + m[2] * m[2]); for (int i = 0; i < 3; i++) m[i] /= l; v.Add(m); return mid[key] = v.Count - 1; }
            for (int i = 0; i < faces.Length; i += 3) { int a = faces[i], b = faces[i + 1], c = faces[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a); f.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca }); }
            smooth = v.ToArray(); smoothFaces = f.ToArray(); var f2 = new List<int>(); mid.Clear();
            for (int i = 0; i < smoothFaces.Length; i += 3) { int a = smoothFaces[i], b = smoothFaces[i + 1], c = smoothFaces[i + 2], ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a); f2.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca }); }
            finestFaces = f2.ToArray(); for (int i = 0; i < clouds.Length; i++) { clouds[i] = Lumps(smooth, smoothFaces, i); finer[i] = Lumps(v.ToArray(), finestFaces, i); }
        }
        /// <summary>Puffs of dust: several lumps grown together, six numbers to a corner (its place and its normal), made once.</summary>
        static readonly double[][][] clouds = new double[4][][], finer = new double[4][][]; static readonly int[] finestFaces;
        static double[][] Lumps(double[][] ball, int[] faces, int seed)
        {
            var rnd = new Random(seed * 131 + 5); var lumps = new double[6][];
            for (int i = 0; i < lumps.Length; i++) { double a = i * 1.2566 + rnd.NextDouble() * .7, d = i == 5 ? .1 : .42 + rnd.NextDouble() * .14; lumps[i] = new[] { Math.Cos(a) * d, i == 5 ? .34 : -.12 + rnd.NextDouble() * .3, Math.Sin(a) * d, i == 5 ? .62 : .4 + rnd.NextDouble() * .16 }; }
            var o = new double[ball.Length][];
            for (int i = 0; i < o.Length; i++)
            {
                var v = ball[i]; double far = .3; foreach (var q in lumps) { double b = v[0] * q[0] + v[1] * q[1] + v[2] * q[2], e = b * b - q[0] * q[0] - q[1] * q[1] - q[2] * q[2] + q[3] * q[3]; if (e > 0) far = Math.Max(far, b + Math.Sqrt(e)); }
                o[i] = new[] { v[0] * far, v[1] * far, v[2] * far, 0, 0, 0 };
            }
            for (int i = 0; i < faces.Length; i += 3)
            {
                var a = o[faces[i]]; var b = o[faces[i + 1]]; var c = o[faces[i + 2]]; double ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2], vx = c[0] - a[0], vy = c[1] - a[1], vz = c[2] - a[2], nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
                if (nx * a[0] + ny * a[1] + nz * a[2] < 0) { nx = -nx; ny = -ny; nz = -nz; }
                foreach (var q in new[] { a, b, c }) { q[3] += nx; q[4] += ny; q[5] += nz; }
            }
            foreach (var q in o) { double l = Math.Sqrt(q[3] * q[3] + q[4] * q[4] + q[5] * q[5]) + 1e-9, x = q[3] / l, y = q[4] / l, z = q[5] / l; q[3] = x; q[4] = y; q[5] = z; }
            return o;
        }
        struct Haze { public double[][] Form; public int[] Faces; public double X, Y, Z, R, Turn, Thick, Far; public int Col, Kind; }
        readonly List<Haze> puffs = new List<Haze>(); static readonly Comparison<Haze> farFirst = (a, b) => b.Far.CompareTo(a.Far);
        /// <summary>Notes one puff; Mists draws them when all are known. thick: 0 to 1, far: how far from the eye, squared.</summary>
        void Cloud(double[][] form, int[] faces, double x, double y, double z, double r, double turn, int col, double thick, double far, int kind = 7) => puffs.Add(new Haze { Form = form, Faces = faces, X = x, Y = y, Z = z, R = r, Turn = turn, Col = col, Thick = thick, Far = far, Kind = kind });
        readonly List<(double x, double z, double t, int n, int rgb)> funnels = new List<(double, double, double, int, int)>();
        /// <summary>A whirlwind stands here in this frame: to be said anew for each. t: seconds, n: which one, rgb: the ground it feeds on.</summary>
        public void Funnel(double x, double z, double t, int n, int rgb) { if (funnels.Count < 4) funnels.Add((x, z, t, n, rgb)); }
        /// <summary>Something here blows without a battle too.</summary>
        public bool Blowing => funnels.Count + wisps.Count + fans.Count + glows.Count + glares.Count + threads.Count + spells.Count + embers.Count + streaks.Count + leaves.Count + films.Count + licks.Count + rollers.Count > 0;
        readonly List<(double x, double y, double z, double r, int rgb, double thick)> wisps = new List<(double, double, double, double, int, double)>();
        /// <summary>One soft puff of steam, smoke or fog in this frame: to be said anew for each.</summary>
        public void Wisp(double x, double y, double z, double r, int rgb, double thick = .7) { if (wisps.Count < 110 && r > .01 && thick > .02) wisps.Add((x, y, z, r, rgb, thick)); }
        const double Tall = 7.6;
        static (double x, double z, double r) Throat(double u, double t, int n) => (.5 * u * Math.Sin(t * 1.3 + n * 2 - u * 2.6), .5 * u * Math.Cos(t * 1.1 + n - u * 2.2), .34 + .7 * u + 2.1 * u * u * u + .1 * Math.Sin(u * 15 - t * 5));
        /// <summary>Two shells of dust, one within the other, with bands that wind up them; at its foot the earth flies.</summary>
        void Whirls(double ex, double ey, double ez)
        {
            foreach (var (x, z, t, n, rgb) in funnels)
            {
                int low = Look.Mix(rgb, Dust, .55); double far = (ex - x) * (ex - x) + (ey - 3) * (ey - 3) + (ez - z) * (ez - z);
                for (int shell = 0; shell < 2; shell++) puffs.Add(new Haze { X = x, Z = z, Turn = t, Y = shell, Kind = n, Col = low, Far = far - (shell == 0 ? 0 : 4) });
                for (int k = 0; k < 22; k++)
                {
                    double u = t * (.5 + .25 * Sketch.H(k, n)) + Sketch.H(k, n + 7); u -= Math.Floor(u); double a = k * 2.4 - t * (3.4 - u), d = .5 + u * (1.4 + 1.2 * Sketch.H(k, n + 3)), y = .1 + u * u * 1.3, X = x + Math.Cos(a) * d, Z = z + Math.Sin(a) * d;
                    Cloud(clouds[k % clouds.Length], smoothFaces, X, y, Z, .24 + .4 * u, a, Look.Mix(low, 0xffffff, .1 + .2 * Sketch.H(k, n + 5)), .8 * Math.Sin(Math.PI * u), (ex - X) * (ex - X) + (ey - y) * (ey - y) + (ez - Z) * (ez - Z));
                }
            }
            funnels.Clear(); int own = 0;
            foreach (var (x, y, z, r, rgb) in embers) { double X = x - ex, Y = y - ey, Z = z - ez; puffs.Add(new Haze { Kind = 98, X = x, Y = y, Z = z, R = r, Col = rgb, Far = X * X + Y * Y + Z * Z }); }
            foreach (var (x, y, z, share, rgb) in spells) { double X = x - ex, Y = y - ey, Z = z - ez; puffs.Add(new Haze { Kind = 98, X = x, Y = y, Z = z, R = .06 + .15 * share, Col = rgb, Far = X * X + Y * Y + Z * Z - 1 }); } spells.Clear(); embers.Clear();
            foreach (var (x, y, z, r, rgb, thick) in wisps)
            {
                double far = (ex - x) * (ex - x) + (ey - y) * (ey - y) + (ez - z) * (ez - z); int kind = own++ % clouds.Length; bool near = r * r > 1.2e-3 * far && own < 12;
                Cloud(near ? finer[kind] : clouds[kind], near ? finestFaces : smoothFaces, x, y, z, r, own * 2.4 + y * .3, rgb, thick, far);
            }
            wisps.Clear();
            foreach (var (x, y, z, wide, tall, rgb, thick) in films) { double X = x - ex, Y = y - ey, Z = z - ez, l = Math.Sqrt(X * X + Y * Y + Z * Z); puffs.Add(new Haze { Kind = 97, X = x, Y = y, Z = z, R = wide, Turn = tall, Col = rgb, Thick = thick, Far = Math.Pow(Math.Max(0, l - wide * .8), 2) }); } films.Clear();
        }
        void Shell(Haze q)
        {
            const int rows = 15, n = 22; var s = Mist; int at = s.Count; double t = q.Turn, wide = q.Y > 0 ? 1.3 : .84, spin = q.Y > 0 ? 2.6 : 4.4;
            for (int j = 0; j <= rows; j++)
            {
                double u = j / (double)rows; var (cx, cz, r) = Throat(u, t, q.Kind); double lean = -(.7 + 6.3 * u * u) / Tall, l = Math.Sqrt(1 + lean * lean), end = Math.Min(1, u * 9) * Math.Min(1, (1 - u) * 3.4); int col = Look.Mix(q.Col, 0xeef0f2, .15 + .7 * u);
                for (int i = 0; i < n; i++)
                {
                    double a = i * 2 * Math.PI / n, band = .5 + .5 * Math.Sin(3 * a + u * 11 + t * spin + q.Kind * 2), fine = .5 + .5 * Math.Sin(2 * a - u * 23 + t * spin * 1.7), thick = (q.Y > 0 ? .14 + .6 * band * band : .55 + .42 * band * (.5 + .5 * fine)) * end;
                    s.Vertex(q.X + cx + Math.Cos(a) * r * wide, .05 + u * Tall, q.Z + cz + Math.Sin(a) * r * wide, Math.Cos(a) / l, lean / l, Math.Sin(a) / l, Look.Mix(col, Look.Times(q.Col, .68), .62 * (1 - band)), thick, 7);
                }
            }
            for (int j = 0; j < rows; j++) for (int i = 0; i < n; i++) { int a = at + j * n + i, b = at + j * n + (i + 1) % n; s.Tri(a, a + n, b); s.Tri(b, a + n, b + n); }
        }
        /// <summary>Rain, driven snow and leaves in the wind, in this frame. To be said anew for each, as Wisp.</summary>
        readonly List<(double x, double y, double z, double dx, double dy, double dz, double w, int rgb, double thick)> streaks = new List<(double, double, double, double, double, double, double, int, double)>(); readonly List<Bit> leaves = new List<Bit>();
        /// <summary>The middle of what the eye sees of the field, about; and a place brought within so many metres of it, so that a few drops fill the view.</summary>
        public (double x, double z) Near(double x, double z, double wide)
        {
            double cx = eyeX * .4, cz = eyeZ * .4; x = (x - cx) / wide + .5; z = (z - cz) / wide + .5; return (cx + (x - Math.Floor(x) - .5) * wide, cz + (z - Math.Floor(z) - .5) * wide);
        }
        /// <summary>One soft streak from (x, y, z) by (dx, dy, dz), clear in its middle.</summary>
        public void Streak(double x, double y, double z, double dx, double dy, double dz, double w, int rgb, double thick) { if (streaks.Count < 420 && thick > .02) streaks.Add((x, y, z, dx, dy, dz, w, rgb, thick)); }
        /// <summary>A leaf that tumbles by.</summary>
        public void Leaf(double x, double y, double z, double turn, double size, int rgb) { if (leaves.Count < 60) leaves.Add(new Bit { X = x, Y = y, Z = z, Turn = turn, S0 = size, C0 = rgb, Pull = 1, Arc = (int)Stuff.Petal }); }
        void Driven()
        {
            foreach (var q in leaves) Scrap(Shape, q, 0); leaves.Clear(); var s = Mist;
            foreach (var q in streaks)
            {
                double fx = eyeX - q.x, fy = eyeY - q.y, fz = eyeZ - q.z, ax = q.dy * fz - q.dz * fy, ay = q.dz * fx - q.dx * fz, az = q.dx * fy - q.dy * fx, al = Math.Sqrt(ax * ax + ay * ay + az * az) + 1e-6, l = Math.Sqrt(fx * fx + fy * fy + fz * fz) + 1e-6; fx /= l; fy /= l; fz /= l; double w = q.w * Math.Min(1, l / 6) / al; ax *= w; ay *= w; az *= w; // very near ones do not cover the view
                double mx = q.x + q.dx * .5, my = q.y + q.dy * .5, mz = q.z + q.dz * .5; int a = s.Vertex(q.x, q.y, q.z, fx, fy, fz, q.rgb, 0, 9), b = s.Vertex(mx - ax, my - ay, mz - az, fx, fy, fz, q.rgb, 0, 9), m = s.Vertex(mx, my, mz, fx, fy, fz, q.rgb, q.thick, 9), c = s.Vertex(mx + ax, my + ay, mz + az, fx, fy, fz, q.rgb, 0, 9), d = s.Vertex(q.x + q.dx, q.y + q.dy, q.z + q.dz, fx, fy, fz, q.rgb, 0, 9);
                s.Tri(a, m, b); s.Tri(a, c, m); s.Tri(b, m, d); s.Tri(m, c, d);
            }
            streaks.Clear();
        }
        void Mists()
        {
            puffs.Sort(farFirst); var s = Mist;
            foreach (var q in puffs)
            {
                if (q.Form == null) { if (q.Kind == 98) { Mote(q.X, q.Y, q.Z, q.Col, q.R, .22); continue; } if (q.Kind == 97) { Film(q); continue; } if (q.Kind == Surfs) { Roll(rollers[(int)q.R]); continue; } if (q.Kind == Licks) { Blaze(licks[(int)q.R]); continue; } if (q.Kind >= Threads) Thread(threads[q.Kind - Threads]); else if (q.Kind > 99) Front(fronts[q.Kind - 100]); else Shell(q); continue; } int at = s.Count; double c = Math.Cos(q.Turn), e = Math.Sin(q.Turn);
                foreach (var v in q.Form) s.Vertex(q.X + (v[0] * c + v[2] * e) * q.R, q.Y + v[1] * q.R * .85, q.Z + (v[2] * c - v[0] * e) * q.R, v[3] * c + v[5] * e, v[4], v[5] * c - v[3] * e, q.Col, q.Thick, q.Kind);
                for (int i = 0; i < q.Faces.Length; i += 3) s.Tri(at + q.Faces[i], at + q.Faces[i + 1], at + q.Faces[i + 2]);
            }
            fronts.Clear(); threads.Clear(); places.Clear(); licks.Clear(); rollers.Clear();
        }
        internal static void Ball(Shape s, double x, double y, double z, double r, int col, int kind) => Ball(s, x, y, z, r, col, kind, ico, faces);
        static void Ball(Shape s, double x, double y, double z, double r, int col, int kind, double[][] ico, int[] faces, bool soft = false)
        {
            if (r < .004) return; int at = s.Count; foreach (var v in ico) { double up = soft ? .4 : 0, l = Math.Sqrt(1 + 2 * up * v[1] + up * up); s.Vertex(x + v[0] * r, y + v[1] * r, z + v[2] * r, v[0] / l, (v[1] + up) / l, v[2] / l, col, v[1] < -.3 ? .9 : 1, kind); } for (int i = 0; i < faces.Length; i += 3) s.Tri(at + faces[i], at + faces[i + 1], at + faces[i + 2]);
        }
        internal static void Dart(Shape s, double x, double y, double z, double dx, double dy, double dz, double len, double w, int col, int kind)
        {
            double ax = Math.Abs(dy) > .9 ? 1 : 0, ay = ax > 0 ? 0 : 1, rx = ay * dz, ry = -ax * dz, rz = ax * dy - ay * dx, l = Math.Sqrt(rx * rx + ry * ry + rz * rz) + 1e-6; rx /= l; ry /= l; rz /= l; double ux = dy * rz - dz * ry, uy = dz * rx - dx * rz, uz = dx * ry - dy * rx;
            int a = s.Vertex(x + dx * len, y + dy * len, z + dz * len, dx, dy, dz, col, 1, kind), b = s.Vertex(x - dx * len, y - dy * len, z - dz * len, -dx, -dy, -dz, col, 1, kind), m = s.Count;
            for (int i = 0; i < 4; i++) { double c = i == 0 ? 1 : i == 2 ? -1 : 0, e = i == 1 ? 1 : i == 3 ? -1 : 0; s.Vertex(x + (rx * c + ux * e) * w, y + (ry * c + uy * e) * w, z + (rz * c + uz * e) * w, rx * c + ux * e, ry * c + uy * e, rz * c + uz * e, col, 1, kind); }
            for (int i = 0; i < 4; i++) { int j = m + (i + 1) % 4; s.Tri(a, m + i, j); s.Tri(b, j, m + i); }
        }
        readonly List<(Bit q, double k, double r)> fronts = new List<(Bit, double, double)>();
        static readonly double[] crest = { .3, 0, -.32, -.95, -1.9 }, veil = { 0, 1, .74, .3, 0 };
        /// <summary>A wave of light or sound: a clear crest with a veil behind it that thins out towards the middle. With Arc above 0 it is a voice: it trembles, so many lobes to it. It runs along the ground, under the feet of those who fight: higher up it would hide them.</summary>
        void Front((Bit q, double k, double r) f)
        {
            if (f.q.Form == Form.Call) { Call(f.q, f.k); return; } if (f.q.Form == Form.Slash) { Slash(f.q, f.k); return; } if (f.q.Form == Form.Star) { Gleam(f.q, f.k, f.r); return; } if (f.q.Form == Form.Thrust) { Stab(f.q, f.k); return; } if (f.q.Form == Form.Ball) { Mote(f.q, f.k, f.r); return; } if (f.q.Form == Form.Cross) { Plus(f.q, f.k, f.r); return; }
            var (q, k, r) = f; bool voice = q.Arc > 0; int n = voice ? 72 : r < 3 ? 36 : 54; var s = Mist; int at = s.Count, rows = crest.Length; double m = voice ? q.Arc : q.Arc < 0 ? -q.Arc : 3, own = q.X * 7 + q.Z * 5 + q.S1, w = Math.Min(.2 + r * .2, .85), left = Math.Pow(1 - k, .8) * Math.Min(1, .3 + k * 8);
            int bright = Look.Mix(q.C0, q.C1, .12 + .3 * k), deep = Look.Mix(q.C0, q.C1, .7 + .3 * k);
            for (int i = 0; i < n; i++)
            {
                double a = i * 2 * Math.PI / n, beat = .5 + .5 * Math.Sin(a * m + own + (voice ? k * 5 : -k * 3)), far = voice ? r * (1 + .024 * Math.Sin(a * m * 2 + own + k * 14) + .012 * Math.Sin(a * m * 3 - own - k * 9)) : r, thick = left * (voice ? .62 + .38 * beat : .3 + .7 * beat), c = Math.Cos(a), e = Math.Sin(a);
                for (int j = 0; j < rows; j++) { double d = Math.Max(0, far + crest[j] * w); s.Vertex(q.X + c * d, q.Y, q.Z + e * d, 0, 1, 0, j < 2 ? bright : deep, veil[j] * thick, 8); }
            }
            for (int i = 0; i < n; i++) for (int j = 0; j + 1 < rows; j++) { int a = at + i * rows + j, b = at + (i + 1) % n * rows + j; s.Tri(a, b, a + 1); s.Tri(b, b + 1, a + 1); }
        }
        /// <summary>A wave that runs outwards. Light and sound (Kind 2): see Front. Water (Arc given): crescents that turn as they go, -Arc of them. Dust (Kind 0): a bank of small clouds that rolls out and melts, the smaller ones first.</summary>
        void Ring(Shape s, double ex, double ey, double ez, Bit q, double k, double r, double w, int col)
        {
            double own = q.X * 7 + q.Z * 5 + q.S1;
            if (q.Kind == 2) { double X = q.X - ex, Y = q.Y - ey, Z = q.Z - ez; fronts.Add((q, k, r)); puffs.Add(new Haze { Kind = 99 + fronts.Count, Far = q.Y < .2 ? 1e9 : X * X + Y * Y + Z * Z }); return; } // what runs along the ground lies under all the dust
            if (q.Arc != 0)
            {
                int m = q.Arc < 0 ? (int)-q.Arc : 3, lobes = (int)Math.Max(0, q.Arc), n = Math.Max(14, lobes * 7); double step = 2 * Math.PI / m, fat = Math.Min(w * 2.1, r * .24), span = step * (1.28 - .5 * k); int edge = col;
                for (int i = 0; i < m; i++) Sketch.Sickle(s, q.X, q.Y, q.Z, r, fat, own + k * 1.1 + i * step, span, n, edge, Look.Mix(q.C0, col, k * .5), q.Kind, Math.Min(.22, fat * .5), lobes > 0 ? Math.Min(.17, r * .07) * (1 - k * .4) : 0, lobes, k * 9);
                return;
            }
            int heaps = (int)Math.Min(12, 5 + r * 2.2); w = Math.Min(w, .8); col = Look.Mix(col, Dust, .5);
            for (int i = 0; i < heaps; i++)
            {
                double size = Sketch.H(i, (int)(own * 3)), a = (i + .6 * (size - .5)) * 2 * Math.PI / heaps + own, left = Math.Max(0, Math.Min(1, (size - k * 1.2 + .45) * 2.2)), g = (w * (.6 + .5 * size) + .03) * (.6 + .4 * left), d = Math.Max(0, r - w * .5); if (g < .015 || left < .03) continue;
                double X = q.X + Math.Cos(a) * d, Y = q.Y + g * .3, Z = q.Z + Math.Sin(a) * d; Cloud(clouds[i % clouds.Length], smoothFaces, X, Y, Z, g, own * 3 + i * 2.1 + k * 2, col, .85 * left, (ex - X) * (ex - X) + (ey - Y) * (ey - Y) + (ez - Z) * (ez - Z));
            }
        }
        /// <summary>A tongue of fire on its way: bright at the foot, red at the tip, the tip swaying and leaning the way it flies.</summary>
        void Flame(Shape s, Bit q, double k, double r)
        {
            double dx = q.VX * .45, dy = 1 + Math.Abs(q.VY) * .2, dz = q.VZ * .45, l = Math.Sqrt(dx * dx + dy * dy + dz * dz); int hot = Look.Mix(q.C0, 0xfff6c8, .55 * (1 - k)); dx /= l; dy /= l; dz /= l;
            if (licks.Count < 300) { if (r > .01) licks.Add(new Lick { X = q.X - dx * r, Y = q.Y - dy * r, Z = q.Z - dz * r, R = r, H = r * 4.4, Now = q.Age * 1.6, Id = q.Turn, Outer = Look.Mix(q.C0, q.C1, .35 + .65 * k), Inner = hot, DX = dx, DY = dy, DZ = dz }); return; } // it burns as the fire on the ground does
            Comet(s, q.X, q.Y, q.Z, dx, dy, dz, r, r * 3.5, r * .8 * Math.Sin(q.Age * 13 + q.Turn), q.Turn, hot, Look.Mix(hot, q.C0, .6), Look.Mix(q.C0, q.C1, .25 + k * .6), Look.Mix(q.C0, q.C1, .8 + k * .2), q.Kind);
        }
        /// <summary>A drop of fire: a round foot r wide and a tip so long towards d (of length one), in four colours from the foot to the tip.</summary>
        internal static void Comet(Shape s, double x, double y, double z, double dx, double dy, double dz, double r, double tall, double sway, double turn, int hot, int belly, int mid, int tip, int kind)
        {
            if (r < .008) return; const int n = 6; bool up = Math.Abs(dy) > .9; double ax = up ? dy : dz, ay = up ? -dx : 0, az = up ? 0 : -dx, al = Math.Sqrt(ax * ax + ay * ay + az * az); ax /= al; ay /= al; az /= al; double bx = dy * az - dz * ay, by = dz * ax - dx * az, bz = dx * ay - dy * ax; // a and b lie across it
            int foot = s.Vertex(x - dx * r, y - dy * r, z - dz * r, -dx, -dy, -dz, hot, 1, kind), at = s.Count;
            for (int ring = 0; ring < 3; ring++)
            {
                double h = ring == 0 ? -r * .45 : ring == 1 ? r * .45 : r + (tall - r) * .34, w = r * (ring == 0 ? .86 : ring == 1 ? .97 : .56), o = sway * (ring == 2 ? .3 : 0); int col = ring == 0 ? hot : ring == 1 ? belly : mid;
                for (int i = 0; i < n; i++) { double a = turn + (i + ring * .5) * 2 * Math.PI / n, c = Math.Cos(a), e = Math.Sin(a), nx = ax * c + bx * e, ny = ay * c + by * e, nz = az * c + bz * e; s.Vertex(x + dx * h + nx * w + ax * o, y + dy * h + ny * w + ay * o, z + dz * h + nz * w + az * o, nx, ny, nz, col, 1, kind); }
            }
            int end = s.Vertex(x + dx * tall + ax * sway, y + dy * tall + ay * sway, z + dz * tall + az * sway, dx, dy, dz, tip, 1, kind);
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; s.Tri(foot, at + j, at + i); for (int k = 0; k < 2; k++) { int p = at + k * n; s.Tri(p + i, p + j, p + n + i); s.Tri(p + j, p + n + j, p + n + i); } s.Tri(at + 2 * n + i, at + 2 * n + j, end); }
        }
        double eyeX, eyeY, eyeZ;
        /// <summary>Threads of light in the air in this frame: where each begins among the places, how many it has, how wide, its colour, how thick, and whether it thins out towards its beginning.</summary>
        readonly List<(int at, int n, double w, int rgb, double thick, bool tail)> threads = new List<(int, int, double, int, double, bool)>(); readonly List<double> places = new List<double>(); const int Threads = 1000;
        /// <summary>One more place of the thread that End will close. To be said anew for each frame, as Wisp.</summary>
        public void Via(double x, double y, double z) { places.Add(x); places.Add(y); places.Add(z); }
        /// <summary>Closes the thread begun with the last End: a soft ribbon through all places since, turned to the eye. tail: it thins out towards its beginning.</summary>
        public void End(double w, int rgb, double thick = 1, bool tail = false)
        {
            int from = threads.Count == 0 ? 0 : threads[threads.Count - 1].at + threads[threads.Count - 1].n * 3, n = (places.Count - from) / 3; if (n < 2 || threads.Count >= 150 || thick < .02) { places.RemoveRange(from, places.Count - from); return; }
            threads.Add((from, n, w, rgb, thick, tail));
        }
        /// <summary>A stroke of lightning: a jagged white core in a halo, with forks that lose themselves in the air. seed: which shape it has at this moment.</summary>
        public void Bolt(double x0, double y0, double z0, double x1, double y1, double z1, double w, int glow, double left, int seed, int forks = 2)
        {
            double dx = x1 - x0, dy = y1 - y0, dz = z1 - z0, l = Math.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-6; dx /= l; dy /= l; dz /= l; double ax = Math.Abs(dy) > .9 ? 1 : dz, az = Math.Abs(dy) > .9 ? 0 : -dx, al = Math.Sqrt(ax * ax + az * az) + 1e-6; ax /= al; az /= al; double bx = -dy * az, by = dx * az - dz * ax, bz = dy * ax; // two ways across it
            int n = (int)Math.Max(4, Math.Min(16, 3 + l * 1.1)); double wild = Math.Min(.42, l * .07);
            (double x, double y, double z) At(int i) { double k = i / (double)n, q = i == 0 || i == n ? 0 : wild, u = ((i % 2) * 2 - 1) * (.35 + .65 * Sketch.H(seed, i)) * q, v = (Sketch.H(seed, i + 40) - .5) * 1.5 * q; return (x0 + dx * l * k + ax * u + bx * v, y0 + dy * l * k + by * v + (ax == 1 ? 0 : u * .3), z0 + dz * l * k + az * u + bz * v); }
            for (int pass = 0; pass < 2; pass++) { for (int i = 0; i <= n; i++) { var p = At(i); Via(p.x, p.y, p.z); } End(pass == 0 ? w * 5 : w, pass == 0 ? glow : 0xffffff, (pass == 0 ? .42 : 1) * left); }
            for (int f = 0; f < forks; f++)
            {
                int i = 1 + (int)(Sketch.H(seed, f + 70) * (n - 2)); var p = At(i); double side = Sketch.H(seed, f + 80) < .5 ? -1 : 1, up = Sketch.H(seed, f + 90) - .55, far = Math.Min(1.7, l * .22) * (.6 + .6 * Sketch.H(seed, f + 95)); // told from its tip, so that it thins out there
                for (int j = 3; j >= 0; j--) { double k = j / 3.0, jag = (j % 2 == 0 ? .12 : -.12) * far * k; Via(p.x + (dx * .75 + ax * side * .8) * far * k + bx * jag, p.y + (dy * .75 + up * .8) * far * k + jag, p.z + (dz * .75 + az * side * .8) * far * k + bz * jag); } End(w * 1.6, Look.Mix(glow, 0xffffff, .55), .95 * left, true);
            }
        }
        void Thread((int at, int n, double w, int rgb, double thick, bool tail) f)
        {
            var s = Mist; int at = s.Count; int core = Look.Mix(f.rgb, 0xffffff, .15);
            for (int i = 0; i < f.n; i++)
            {
                int c = f.at + i * 3, a = f.at + Math.Max(0, i - 1) * 3, b = f.at + Math.Min(f.n - 1, i + 1) * 3; double x = places[c], y = places[c + 1], z = places[c + 2], dx = places[b] - places[a], dy = places[b + 1] - places[a + 1], dz = places[b + 2] - places[a + 2], fx = eyeX - x, fy = eyeY - y, fz = eyeZ - z, l = Math.Sqrt(fx * fx + fy * fy + fz * fz) + 1e-6; fx /= l; fy /= l; fz /= l;
                double ax = dy * fz - dz * fy, ay = dz * fx - dx * fz, az = dx * fy - dy * fx, al = Math.Sqrt(ax * ax + ay * ay + az * az) + 1e-6, k = i / (double)(f.n - 1), head = f.tail && f.n > 5 && i == f.n - 1 ? .2 : 1, w = f.w * (f.tail ? .25 + .75 * k : 1) * head, thick = f.thick * (f.tail ? k : 1) * head; /* a point at both ends, not a cut edge */ ax /= al; ay /= al; az /= al;
                for (int e = -1; e <= 1; e++) s.Vertex(x + ax * e * w, y + ay * e * w, z + az * e * w, fx, fy, fz, e == 0 ? core : f.rgb, e == 0 ? thick : 0, 9);
            }
            for (int i = 0; i + 1 < f.n; i++) for (int e = 0; e < 2; e++) { int a = at + i * 3 + e; s.Tri(a, a + 3, a + 1); s.Tri(a + 1, a + 3, a + 4); }
        }
        /// <summary>A glint: eight rays that thin out to nothing, four long and four short, in a soft halo; turned to the eye.</summary>
        void Gleam(Bit q, double k, double size)
        {
            double fx = eyeX - q.X, fy = eyeY - q.Y, fz = eyeZ - q.Z, l = Math.Sqrt(fx * fx + fy * fy + fz * fz) + 1e-6; fx /= l; fy /= l; fz /= l; double rl = Math.Sqrt(fx * fx + fz * fz) + 1e-6, rx = fz / rl, rz = -fx / rl, ux = fy * rz, uy = fz * rx - fx * rz, uz = -fy * rx, w = size * (1 - k * k) * 1.12, left = Math.Min(1, (1 - k) * 2); var s = Mist; int core = Look.Mix(q.C0, q.C1, k * .5), rim = Look.Mix(q.C0, q.C1, .5 + .5 * k);
            int P(double a, double d, double near, int rgb, double thick) => s.Vertex(q.X + (rx * Math.Cos(a) + ux * Math.Sin(a)) * d + fx * near, q.Y + uy * Math.Sin(a) * d + fy * near, q.Z + (rz * Math.Cos(a) + uz * Math.Sin(a)) * d + fz * near, fx, fy, fz, rgb, thick * left, 9);
            int m = P(0, 0, .08, rim, .6), at = s.Count; for (int i = 0; i < 12; i++) P(i * Math.PI / 6, w * .62, .08, rim, 0); for (int i = 0; i < 12; i++) s.Tri(m, at + i, at + (i + 1) % 12);
            m = P(0, 0, .1, core, 1); at = s.Count; for (int i = 0; i < 16; i++) { bool ray = i % 2 == 0; double far = i % 4 == 0 ? 1 : .66; P(q.Turn + i * Math.PI / 8, ray ? w * far : w * .17, .1, ray ? rim : core, ray ? .1 : .95); } for (int i = 0; i < 16; i++) s.Tri(m, at + i, at + (i + 1) % 16);
        }
        static readonly double[] brim = { -1, -.1, .25, 1 }, loud = { 0, 1, .9, 0 };
        /// <summary>A cry: three short arcs, one behind another, that leave the mouth the way it is turned (Turn: round, Arc: up) and widen as they go; flat to the eye.</summary>
        void Call(Bit q, double k)
        {
            Card(q); double c = Math.Cos(q.Arc), dx = Math.Sin(q.Turn) * c, dy = Math.Sin(q.Arc), dz = Math.Cos(q.Turn) * c, u = dx * crx + dz * crz, v = dx * cux + dy * cuy + dz * cuz, way = Math.Atan2(v, u); const int n = 10; var s = Mist;
            for (int i = 0; i < 3; i++)
            {
                double t = k * 1.5 - i * .25; if (t <= 0 || t >= 1) continue; double d = q.S0 + (q.S1 - q.S0) * (1 - (1 - t) * (1 - t)), w = (.03 + .05 * q.S1) * (1 - .4 * t), left = Math.Min(1, t * 7) * Math.Min(1, (1 - t) * 1.7); int at = s.Count, rows = brim.Length, col = Look.Mix(q.C0, q.C1, t);
                for (int j = 0; j <= n; j++) { double o = j * 2.0 / n - 1, a = way + o * .62, thin = Math.Sqrt(Math.Max(0, 1 - o * o)); for (int e = 0; e < rows; e++) Set(Math.Cos(a) * (d + brim[e] * w * thin), Math.Sin(a) * (d + brim[e] * w * thin), .15, col, loud[e] * left * Math.Min(1, thin * 1.6)); }
                for (int j = 0; j < n; j++) for (int e = 0; e + 1 < rows; e++) { int a = at + j * rows + e, b = a + rows; s.Tri(a, a + 1, b); s.Tri(b, a + 1, b + 1); }
            }
        }
        /// <summary>The trail of a spear or a sting: three streaks of light the way it went, clear at the point and thinning out behind it.</summary>
        void Stab(Bit q, double k)
        {
            double t = Math.Min(1, .7 + k * 1.6), back = Math.Max(0, k * 1.5 - .5), sx = Math.Sin(q.Turn), sz = Math.Cos(q.Turn), long_ = q.S0 * (t - back), fade = Math.Min(1, (1 - k) * 2); if (long_ < .04) return; var s = Mist;
            double fx = eyeX - q.X, fy = eyeY - q.Y, fz = eyeZ - q.Z, l = Math.Sqrt(fx * fx + fy * fy + fz * fz) + 1e-6; fx /= l; fy /= l; fz /= l; double ax = -sz * fy, ay = sz * fx - sx * fz, az = sx * fy, al = Math.Sqrt(ax * ax + ay * ay + az * az) + 1e-6; ax /= al; ay /= al; az /= al; // across it, as the eye sees it
            for (int i = -1; i <= 1; i++)
            {
                double o = i * q.S1 * 2.4, part = i == 0 ? 1 : .68, from = q.S0 * back, w = q.S1 * (i == 0 ? 1.7 : 1) * (1 - k * .5); int at = s.Count;
                for (int j = 0; j < 4; j++) for (int e = -1; e <= 1; e++) { double d = from + long_ * part * (j == 0 ? 0 : j == 1 ? .45 : j == 2 ? .82 : 1), h = e * w * (j == 0 ? .3 : j == 1 ? .75 : j == 2 ? 1 : .05); s.Vertex(q.X + sx * d + sz * o + ax * h, q.Y - i * i * .05 + ay * h, q.Z + sz * d - sx * o + az * h, fx, fy, fz, e == 0 ? q.C0 : q.C1, (e != 0 ? 0 : j == 0 ? 0 : j == 1 ? .55 : 1) * fade * part, 9); }
                for (int j = 0; j < 3; j++) for (int e = 0; e < 2; e++) { int a = at + j * 3 + e; s.Tri(a, a + 3, a + 1); s.Tri(a + 1, a + 3, a + 4); }
            }
        }
        double cX, cY, cZ, cfx, cfy, cfz, crx, crz, cux, cuy, cuz;
        /// <summary>A flat piece at this place, turned to the eye; Set puts a corner of it so far across and up. No list or delegate is made for it: there may be hundreds in a frame.</summary>
        void Card(Bit q) => Card(q.X, q.Y, q.Z);
        void Card(double x, double y, double z)
        {
            cX = x; cY = y; cZ = z; cfx = eyeX - cX; cfy = eyeY - cY; cfz = eyeZ - cZ; double l = Math.Sqrt(cfx * cfx + cfy * cfy + cfz * cfz) + 1e-6; cfx /= l; cfy /= l; cfz /= l; double rl = Math.Sqrt(cfx * cfx + cfz * cfz) + 1e-6; crx = cfz / rl; crz = -cfx / rl; cux = cfy * crz; cuy = cfz * crx - cfx * crz; cuz = -cfy * crx;
        }
        int Set(double a, double b, double near, int rgb, double thick) => Mist.Vertex(cX + crx * a + cux * b + cfx * near, cY + cuy * b + cfy * near, cZ + crz * a + cuz * b + cfz * near, cfx, cfy, cfz, rgb, thick, 9);
        readonly List<(double x, double y, double z, double wide, double tall, int rgb, double thick)> films = new List<(double, double, double, double, double, int, double)>();
        /// <summary>A bubble round somebody in this frame: hardly to be seen in the middle, bright at its edge, a glint where the sun strikes it. To be said anew for each.</summary>
        public void Bubble(double x, double y, double z, double wide, double tall, int rgb, double thick = 1) { if (films.Count < 24 && wide > .05 && thick > .02) films.Add((x, y, z, wide, tall, rgb, Math.Min(1, thick))); }
        void Film(Haze q)
        {
            const int n = 22; Card(q.X, q.Y, q.Z); double near = q.R * .8; int light = Look.Mix(q.Col, 0xffffff, .42), m = Set(0, 0, near, q.Col, .13 * q.Thick), at = Mist.Count;
            for (int ring = 0; ring < 4; ring++) for (int i = 0; i < n; i++) { double a = i * 2 * Math.PI / n, d = ring == 0 ? .68 : ring == 1 ? .88 : ring == 2 ? .975 : 1.03; Set(Math.Cos(a) * d * q.R, Math.Sin(a) * d * q.Turn, near, ring > 1 ? light : q.Col, q.Thick * (ring == 0 ? .17 : ring == 1 ? .42 : ring == 2 ? .72 + .2 * Math.Sin(a * 2 + q.X) : 0)); }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; Mist.Tri(m, at + i, at + j); for (int ring = 0; ring < 3; ring++) { int p = at + ring * n; Mist.Tri(p + i, p + n + i, p + j); Mist.Tri(p + j, p + n + i, p + n + j); } }
            void Glint(int parts, double from, double over, double d, double wide, double how) // soft at its sides and ends, curved as the film is
            {
                int o = Mist.Count;
                for (int i = 0; i <= parts; i++) { double v = i / (double)parts, body = Math.Sin(Math.PI * v), a = from + over * v, w = wide * (.25 + .75 * body); for (int e = -1; e <= 1; e++) Set(Math.Cos(a) * (d + w * e) * q.R, Math.Sin(a) * (d + w * e) * q.Turn, near + .02, 0xffffff, e == 0 ? how * body * q.Thick : 0); }
                for (int i = 0; i < parts; i++) for (int e = 0; e < 2; e++) { int p = o + i * 3 + e; Mist.Tri(p, p + 1, p + 3); Mist.Tri(p + 3, p + 1, p + 4); }
            }
            Glint(8, 1.95, 1.05, .8, .1, .95); Glint(2, 3.18, .2, .8, .07, .8); Glint(5, 4.9, 1, .86, .07, .4); // the sun in it, and its light come through on the other side
        }
        readonly List<(double x, double y, double z, double r, int rgb)> embers = new List<(double, double, double, double, int)>();
        /// <summary>A soft spark hangs here in this frame. To be said anew for each.</summary>
        public void Ember(double x, double y, double z, double r, int rgb) { if (embers.Count < 140 && r > .01) embers.Add((x, y, z, r, rgb)); }
        readonly List<(double x, double y, double z, double share, int rgb)> spells = new List<(double, double, double, double, int)>();
        /// <summary>Light gathers here for a spell in this frame, share of the way: a bright drop that grows, and wisps that wind into it. To be said anew for each.</summary>
        public void Gather(double x, double y, double z, double share, int rgb, double time)
        {
            if (share < .04 || spells.Count >= 30) return; spells.Add((x, y, z, Math.Min(1, share), rgb)); if (spells.Count > 14) return;
            for (int i = 0; i < 3; i++)
            {
                double t = time * 1.5 + i / 3.0 + x * .3; t -= Math.Floor(t); double from = .62 * (1 - t); const int n = 5;
                for (int j = 0; j <= n; j++) { double u = j / (double)n, r = from + .34 * (1 - u) * (1 - t * .4), a = i * 2.1 + t * 5 + u * 1.5, up = Math.Sin(i * 1.9 + 1) * r * .8; Via(x + Math.Cos(a) * r, y + up, z + Math.Sin(a) * r); }
                End(.1 * share, rgb, 1.2 * share * Math.Min(1, 4 * t * (1 - t) + .15), true);
            }
        }
        static readonly double[] drop = { .8, 1.05, 2.1 }, dew = { 1, .42, 0 };
        /// <summary>A mote of light: a clear drop in a halo.</summary>
        void Mote(Bit q, double k, double r) => Mote(q.X, q.Y, q.Z, Look.Mix(q.C0, q.C1, k), r, .02);
        void Mote(double x, double y, double z, int glow, double r, double near)
        {
            if (r < .004) return; int n = r < .05 ? 6 : r < .1 ? 8 : 10; Card(x, y, z); var s = Mist; int m = Set(0, 0, near, Look.Mix(glow, 0xffffff, .5), 1), at = s.Count;
            for (int e = 0; e < 3; e++) for (int i = 0; i < n; i++) Set(Math.Cos(i * 2 * Math.PI / n) * r * drop[e], Math.Sin(i * 2 * Math.PI / n) * r * drop[e], near, glow, dew[e]);
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; s.Tri(m, at + i, at + j); for (int ring = 0; ring < 2; ring++) { int a = at + ring * n; s.Tri(a + i, a + n + i, a + j); s.Tri(a + j, a + n + i, a + n + j); } }
        }
        static readonly (double x, double y)[] plus = { (.3, .3), (.3, 1), (-.3, 1), (-.3, .3), (-1, .3), (-1, -.3), (-.3, -.3), (-.3, -1), (.3, -1), (.3, -.3), (1, -.3), (1, .3) };
        /// <summary>The cross that says someone was healed: light at its heart, with a soft edge that glows.</summary>
        void Plus(Bit q, double k, double size)
        {
            double w = size * Math.Min(1, .5 + k * 6), left = Math.Min(1, (1 - k) * 2.2); if (w < .01) return; Card(q); var s = Mist; int glow = Look.Mix(q.C0, q.C1, k * .6), m = Set(0, 0, .12, Look.Mix(glow, 0xffffff, .75), left), at = s.Count, n = plus.Length;
            foreach (var (x, y) in plus) Set(x * w * .88, y * w * .88, .12, Look.Mix(glow, 0xffffff, .3), left); foreach (var (x, y) in plus) Set((x + Math.Sign(x) * .34) * w * .9, (y + Math.Sign(y) * .34) * w * .9, .1, glow, 0);
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; s.Tri(m, at + i, at + j); s.Tri(at + i, at + n + i, at + j); s.Tri(at + j, at + n + i, at + n + j); }
        }
        static readonly double[] deep = { 0, .1, .42, 1 }, clear = { .2, 1, .66, 0 };
        /// <summary>The trail of a blade: a crescent of light before him, clear along the edge that cuts, thinning out inwards and towards its tail. arc: 1 down from above, 2 and -2 across.</summary>
        void Slash(Bit q, double k)
        {
            const int n = 14; bool down = Math.Abs(q.Arc) == 1, round = q.Arc == 3; double lead = Math.Min(1, .74 + k * 1.1), rest = Math.Max(0, k * 1.2 - .25), from = down ? q.Arc > 0 ? 1.4 : -1.1 : round ? 2.6 : 1.2, to = down ? q.Arc > 0 ? -.8 : 1.3 : round ? -3 : -1.05, r = q.S0, fx = Math.Sin(q.Turn), fz = Math.Cos(q.Turn), side = q.Arc < 0 ? -1 : 1, fade = Math.Min(1, (1 - k) * 2.2); var s = Mist; int at = s.Count, m = deep.Length; if (lead - rest < .02) return;
            double ex = eyeX - q.X, ey = eyeY - q.Y, ez = eyeZ - q.Z, el = Math.Sqrt(ex * ex + ey * ey + ez * ez) + 1e-6; ex /= el; ey /= el; ez /= el;
            for (int i = 0; i <= n; i++)
            {
                double t = i / (double)n, a = from + (to - from) * (rest + (lead - rest) * t), w = q.S1 * 1.7 * (.25 + .75 * Math.Sin(Math.Min(1, t * 1.12) * Math.PI * .5)) * (t > .86 ? Math.Sqrt(Math.Max(0, 1 - (t - .86) * (t - .86) / .0196)) : 1), c = Math.Cos(a), e = Math.Sin(a); // round at the head
                double rx, ry, rz, px, py, pz; // out from the shoulder, and across the crescent
                if (down) { double lean = .28; rx = fx * c - fz * e * lean; ry = e; rz = fz * c + fx * e * lean; px = fz; py = 0; pz = -fx; } else { double o = e * side; rx = fx * c - fz * o; ry = -.12 + .2 * e; rz = fz * c + fx * o; px = 0; py = 1; pz = 0; }
                for (int j = 0; j < m; j++) { double d = r - w * deep[j], h = w * .3 * Math.Sin(deep[j] * Math.PI); s.Vertex(q.X + rx * d + px * h, q.Y + ry * d + py * h, q.Z + rz * d + pz * h, ex, ey, ez, j < 2 ? q.C0 : q.C1, clear[j] * fade * Math.Min(1, .08 + 1.25 * t), 9); }
            }
            for (int i = 0; i < n; i++) for (int j = 0; j + 1 < m; j++) { int a = at + i * m + j; s.Tri(a, a + m, a + 1); s.Tri(a + 1, a + m, a + m + 1); }
        }
    }
}
