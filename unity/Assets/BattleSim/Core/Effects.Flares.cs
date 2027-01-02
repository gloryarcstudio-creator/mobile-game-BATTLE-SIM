using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>What someone's art looks like the moment it is used: each of Battle.Flares by its name.</summary>
    public sealed partial class Effects
    {
        static readonly int[] party = { 0xff5a78, 0xffd23f, 0x4fc3f7, 0x7ed957, 0xb98cff, 0xff9a3a };

        /// <summary>Bits thrown out all round from (x, y, z): solid shards, sweets, coins.</summary>
        void Spray(double x, double y, double z, int n, double speed, double up, double size, int[] cols, int kind, double life = .8, double pull = 9)
        {
            for (int i = 0; i < n; i++) { double a = (i + R(0, .8)) * 6.283 / n, v = speed * R(.55, 1.2); int c = cols[i % cols.Length]; Put(kind == 2 ? Form.Chip : Form.Clod, x, y, z, Math.Cos(a) * v, up * R(.5, 1.2), Math.Sin(a) * v, life * R(.7, 1.2), size * R(.7, 1.2), size * .7, c, c, pull, .7, kind, R(0, 6.283)); }
        }
        /// <summary>Motes that climb round someone.</summary>
        void Motes(double x, double y, double z, double wide, double head, int n, int from, int to, double up = 1.4, double size = .07)
        {
            for (int i = 0; i < n; i++) { double a = i * 2.4, q = wide * R(.7, 1.25); Put(Form.Star, x + Math.Cos(a) * q, y + head * R(.05, .7), z + Math.Sin(a) * q, 0, up * R(.6, 1.3), 0, R(.45, .85), size * 2.4, size, from, to, kind: 2, turn: R(0, 1.5)); }
        }
        /// <summary>Sound made visible: rings that run out one behind another.</summary>
        void Rings(double x, double y, double z, double r, int n, int from, int to, int kind = 2, double life = .5, double arc = 0)
        {
            for (int i = 0; i < n; i++) Put(Form.Ring, x, y + .02 * i, z, 0, 0, 0, life + .13 * i, r * .12, r * (1 - .2 * i), from, to, kind: kind, arc: arc);
        }
        /// <summary>He cries out: a wave of it runs over the ground as far as it is heard, and short arcs leave his mouth (pitch: how far up he holds his head).</summary>
        void Cry(double x, double y, double z, double r, double h, double face, double wide, int n, double lobes, int from, int to, double pitch, double size, double life = .5, double gap = 0)
        {
            for (int i = 0; i < n; i++) { wait = gap * i; Put(Form.Ring, x, y + .08 + .02 * i, z, 0, 0, 0, life + .13 * i, r * .12, r * (1 - .2 * i), from, to, kind: 2, arc: lobes); } wait = 0;
            Put(Form.Call, x + Math.Sin(face) * wide, y + h * .9, z + Math.Cos(face) * wide, 0, 0, 0, .75, size * .25, size, Look.Mix(from, 0xffffff, .4), to, kind: 2, turn: face, arc: pitch);
        }
        /// <summary>A puff of magic smoke that swallows someone up.</summary>
        void Poof(double x, double y, double z, double wide, double head, int from, int to, int n = 7, int kind = 0)
        {
            for (int i = 0; i < n; i++) { double a = i * 2.4, v = R(.5, 1.3); Put(Form.Cloud, x + Math.Cos(a) * wide * .5, y + head * (i + .5) / n, z + Math.Sin(a) * wide * .5, Math.Cos(a) * v, R(.2, .9), Math.Sin(a) * v, R(.45, .8), (wide + .2) * R(.3, .45), (wide + .2) * R(.5, .75), from, to, -.4, 3, kind, R(0, 6.283)); }
        }

        /// <summary>A werewolf turns: his coat bursts out in tufts that sail down about him, the grass is blown flat, moonlight runs up his back. Low and narrow, so that the fight round him stays in sight.</summary>
        void Turned(Fighter f, double x, double y, double z, double h, bool land)
        {
            var fur = f != null ? HuesOf(f, Stuff.Fur) : new[] { 0x8a6a4a, 0x6a4e36 };
            for (int i = 0; i < 26; i++)
            {
                double a = i * 2.4 + R(0, .8), v = R(.9, 2.9), at = R(.25, .95), s = R(.15, .26); int c = i % 5 == 0 ? Look.Mix(fur[0], 0xffffff, .4) : fur[i % fur.Length];
                Put(Form.Scrap, x + Math.Cos(a) * .28, y + h * at, z + Math.Sin(a) * .28, Math.Cos(a) * v, R(1.4, 3.6), Math.Sin(a) * v, R(1, 1.9), s, s, c, c, 5, 2.4, 0, R(0, 6.283), (int)Stuff.Fur);
            }
            if (land) { for (int i = 0; i < 12; i++) { double a = i * .524 + R(-.15, .15), v = R(2.2, 3.2); Smoke(x + Math.Cos(a) * .35, .12, z + Math.Sin(a) * .35, Math.Cos(a) * v, R(.1, .4), Math.Sin(a) * v, R(.45, .75), .16, .38, Dust, Look.Mix(Dust, 0xffffff, .3), -.2, 3.4); } Clods(x, z, 5, 1, .09, Torn); }
            Put(Form.Glare, x, y + h * .6, z, 0, 0, 0, .28, .5, 1.3, 0xe8f0ff, 0x8fb0ff, kind: 2); Motes(x, y, z, .5, h * 1.2, 9, 0xffffff, 0xa8c4ff, 1.5); jolt = Math.Max(jolt, .3);
        }

        readonly List<(double t, Battle.Flare q)> late = new List<(double, Battle.Flare)>();
        /// <summary>A felled giant takes his time to come down: the dust waits for him.</summary>
        void Due(in Battle.Flare q) { if (q.What == "topple") late.Add((.5, q)); else Show(q); }
        void Late(double dt) { for (int i = late.Count - 1; i >= 0; i--) { var (t, q) = late[i]; if (t > dt) late[i] = (t - dt, q); else { late.RemoveAt(i); Show(q); } } }

        void Show(in Battle.Flare q)
        {
            double x = q.X, y = q.Y, z = q.Z, r = q.R, h = q.Head, sin = Math.Sin(q.Face), cos = Math.Cos(q.Face); bool land = y < .3 && Battle.OnGround(x, z);
            switch (q.What)
            {
                case "blast": Blast(x, y, z, Math.Max(1.2, r), 0xffb02e, 0xb4aaa2, true); Staves(x, y + 1.6, z); break;
                case "fire": Blast(x, y, z, Math.Max(.9, r * .7), 0xffc93a, 0xa89a90, true); break;
                case "steam": Blast(x, y, z, Math.Max(1.2, r * .8), 0xffd89a, 0xe6e8ea, true); Billow(x, y + 1, z, 6, r * .9, 0xffffff, 0xf0f4f6, 3, 1.4); Spray(x, y + 1, z, 9, 4, 5, .13, new[] { 0x8a8f98, 0xc8964a }, 1, 1.2); break;
                case "star": // a falling star strikes
                    Blast(x, 0, z, Math.Max(1.2, r * .75), 0xffe98a, 0x9a94c0, true); Rings(x, .08, z, r * 1.25, 2, 0xfff6c0, 0xffd23f); Spray(x, .4, z, 14, 5, 5, .13, new[] { 0xfff6c0, 0xffd23f }, 2, .9); break;
                case "shards": Spray(x, y + h * .55, z, 16, 2.6 + r, 3.4, .15, new[] { 0xb67cff, 0xe0c4ff, 0x8a50d8, 0xf4ecff }, 1, .9); Put(Form.Star, x, y + h * .6, z, 0, 0, 0, .18, .7, 1.3, 0xffffff, 0xd8b0ff, kind: 2, turn: R(0, 1)); Rings(x, .06, z, r, 1, 0xf0e0ff, 0xb67cff); break;
                case "ice": // frozen fast (r = 1), or the ice about him bursts
                    if (land) Leave(Trace.Frost, x, z, r + .75, 2.6, R(0, 6.283)); Spray(x, y + h * .5, z, r > .9 ? 7 : 13, r > .9 ? 1.6 : 3.4, 3, .13, new[] { 0xcdeeff, 0xf4fcff, 0x8fd4f4 }, 1, .8); Puff(x, y + .2, z, 4, 1.1, .16, 0xe8f8ff); break;
                case "slam": if (!land) break; Leave(Trace.Cracks, x, z, r, 4, R(0, 6.283)); Clods(x, z, 6, r, .12, Torn); Puff(x, .05, z, 6, 2.6, .2, Dust, .8); Put(Form.Ring, x, .06, z, 0, 0, 0, .3, .3, r * 1.3, Look.Mix(Dust, 0xffffff, .3), Dust); jolt = Math.Max(jolt, .45); break;
                case "topple": // a giant falls full length
                    for (int i = 0; i < 4; i++) { double d = r * (i + .7) / 4.2, X = x + sin * d, Z = z + cos * d; if (!Battle.OnGround(X, Z)) break; Billow(X, 0, Z, 5, 1.5, Look.Mix(Dust, 0x8a7458, .2), Look.Mix(Dust, 0xffffff, .2), .8, 1.1); Clods(X, Z, 4, 1.4, .17, Torn); if (i % 2 == 1) Leave(Trace.Cracks, X, Z, 1.7, 6, R(0, 6.283)); } jolt = 1; break;
                case "roar": Cry(x, y, z, r, h, q.Face, .35, 2, 3, 0xfff4d8, 0xff9a3a, .15, 1.5); if (land) { Rings(x, .06, z, r, 1, Look.Mix(Dust, 0xffffff, .4), Dust, 0); Billow(x, 0, z, 8, r * .5, Dust, Look.Mix(Dust, 0xffffff, .3), .4, .8); } jolt = Math.Max(jolt, .5); break;
                case "dare": Cry(x, y, z, r, h, q.Face, .5, 2, 4, 0xfff0c0, 0xff7a4a, .1, 1.5); Put(Form.Star, x + sin * .5, y + h, z + cos * .5, 0, 0, 0, .2, .4, .8, 0xffffff, 0xff9a4a, kind: 2, turn: R(0, 1)); break;
                case "howl": Cry(x, y, z, r, h, q.Face, .3, 3, 2, 0xe6e0ff, 0x7a6ad0, 1.15, 1.35, .7, .16); break;
                case "chime": Rings(x, y + .08, z, r, 2, 0xfff6c0, 0xf2c94c, 2, .55, -4); foreach (double side in new[] { -1.57, 1.57 }) Put(Form.Call, x, y + h * .7, z, 0, 0, 0, .7, .35, 1.25, 0xfffbe0, 0xf2c94c, kind: 2, turn: q.Face + side); Motes(x, y, z, .5, h, 5, 0xfff6c0, 0xffd23f); break;
                case "moon": Rings(x, .08, z, r, 2, 0xffffff, 0x7090ff, 2, .8, -5); Motes(x, y, z, r * .5, h, 12, 0xffffff, 0xc8d4ff, 1.1); break;
                case "hush": Rings(x, y + .08, z, r, 2, 0xd8d0ff, 0x8a7ac8, 2, .5); Poof(x, y + h * .4, z, .4, h * .5, 0xc8c0e8, 0xe8e4f8, 4); break;
                case "bless": Put(Form.Ribbon, x, y, z, 0, 0, 0, .9, r + .36, h, 0xffd23f, 0xfff6c0, kind: 2, turn: R(0, 6.283)); Motes(x, y, z, r + .2, h, 8, 0xfffbe0, 0xffd23f); break;
                case "charm": Put(Form.Ribbon, x, y, z, 0, 0, 0, .9, r + .36, h, 0xff6fb5, 0xffd0e6, kind: 2, turn: R(0, 6.283)); Motes(x, y, z, r + .2, h, 6, 0xffe0f0, 0xff6fb5); break;
                case "turn": Turned(q.By, x, y, z, h, land); break;
                case "curse": Put(Form.Ribbon, x, y, z, 0, 0, 0, .9, r + .36, h, 0x6a4ab0, 0xb8a0f0, kind: 2, turn: R(0, 6.283)); Poof(x, y, z, r, h, 0x4a3a78, 0x9a8ac8, 5); break;
                case "rage": // fire bursts from his shoulders, steam from his ears
                    for (int i = 0; i < 12; i++) { double a = i * 2.4, c = Math.Cos(a), s = Math.Sin(a), g = r * R(.7, 1.05); Tongue(x + c * g, y + h * R(.35, .7), z + s * g, c * R(.5, 1.2), R(1.2, 2.6), s * R(.5, 1.2), R(.32, .55), R(.2, .32), .05, 0xffd24a, 0xe8301a); }
                    for (int i = 0; i < 8; i++) { double e = i % 2 == 0 ? 1 : -1; wait = i / 2 * .07; Smoke(x + e * r * .5, y + h * .86, z, e * R(1.4, 2.2), R(.5, 1), R(-.2, .2), R(.4, .6), .06, R(.2, .3), 0xffffff, 0xf0e8e4, 0, 3); } wait = 0;
                    Motes(x, y + h * .3, z, r + .2, h * .6, 9, 0xffe27a, 0xff5a1a, 2.2); Rings(x, y + h * .6, z, r + 1.3, 2, 0xffe0a0, 0xe8401a, 2, .35); Glare(x, z, r + 1.6, .7, 0xffa040, 0xe8301a); break;
                case "hex": Poof(x, y, z, r + .1, h, 0xff8fd0, 0xffd6f0); Motes(x, y, z, r + .3, h, 8, 0xffffff, 0xff8fd0); break;
                case "fairy": Motes(x, y, z, r + .2, h, 7, 0xffffff, 0xffb3ea, .8); Poof(x, y, z, r * .8, h, 0xffc8ee, 0xffeaf8, 4); break;
                case "blink": Poof(x, y, z, r, h, 0x8fa8ff, 0xe0e8ff, 6); Motes(x, y, z, r + .2, h, 7, 0xffffff, 0x9fb8ff, 2); if (land) Rings(x, .07, z, r + .8, 1, 0xffffff, 0x9fb8ff, 2, .35); break;
                case "gate": Rings(x, .07, z, r + 1, 2, 0xf4ffd8, 0x8fd45a, 2, .6, -4); Motes(x, y, z, r + .5, h, 10, 0xf8ffe0, 0x9fe06a, 1.8); break;
                case "mirage": Poof(x, y, z, r, h, 0xe8cf98, 0xf8ecd0, 7); break;
                case "pop": Poof(x, y, z, r * .8, h * .8, Look.Mix(Dust, 0xffffff, .2), 0xffffff, 5); if (land) Leave(Trace.Husk, x, z, r / .42, 14, q.Face); Spray(x, y + h * .5, z, 9, 2.6, 3.4, .12, new[] { 0xb87a38, 0xe2b878, 0x8a5226 }, 0, 1); Pulse(x, y + h * .45, z, .3, 1.3, .25, 0xf0fff4, 0xb4ecd0); break;
                case "goo": Gobs(x, y + .5, z, 0, 0, 14, 1.4 + r, .15, Goo(q.By)); if (land) Put(Form.Gob, x, Floor + .02, z, 0, 0, 0, R(2, 2.6), .45 + r * .3, .1, Goo(q.By), 0, kind: 1, turn: R(0, 6.283)); break;
                case "ward": Spray(x, y + h * .5, z, 12, 3, 1.8, .11, new[] { 0xdfe4ff, 0xffe9a0, 0xffffff }, 0, .55); Pulse(x, y + h * .5, z, .5, 1.6, .3, 0xffffff, 0xb8c4ff); break;
                case "bubble": Spray(x, y + h * .5, z, 9, 2.4, 1.6, .1, new[] { 0xff8fc8, 0xffc8e6 }, 0, .5); break;
                case "plague": Poof(x, y, z, r * .45, 1.4, 0x9ab82a, 0xd6e88a, 9); Spray(x, .5, z, 10, r * 1.3, 3.5, .13, new[] { 0xa5d43c, 0x7fae2a }, 0, .8); break;
                case "confetti": for (int i = 0; i < 2; i++) Spray(x, y + h * .7, z, 13, 2 + 1.4 * i, 5.5, .1, party, 0, 1.3, 6); Put(Form.Star, x, y + h * .8, z, 0, 0, 0, .16, .5, 1.1, 0xffffff, 0xffe066, kind: 2, turn: R(0, 1)); break;
                case "coins": Spray(x, y + h, z, 9, 1.6, 4.4, .1, new[] { 0xffd23f, 0xf2b01e }, 1, 1); break;
                case "gust": Puff(x, y + .3, z, 6, 2.4, .16, 0xf4f8fb); Rings(x, y + .3, z, 1.9, 2, 0xffffff, 0xd6e6f0, 0, .4, -3); break;
                case "lance": Put(Form.Star, x - sin * r, y + h * .6, z - cos * r, 0, 0, 0, .2, .8, 1.7, 0xffffff, 0xffd060, kind: 2, turn: R(0, 1)); Chips(x, y + h * .6, z, sin, cos, 14, 7, .2, 0xffe08a, 2); if (land) Puff(x, .05, z, 5, 2.6, .2, Dust); jolt = Math.Max(jolt, .3); break;
                case "cull": Put(Form.Star, x, y + h * .7, z, 0, 0, 0, .2, .6, 1.4, 0xffffff, 0xff5a4a, kind: 2, turn: R(0, 1)); Chips(x, y + h * .6, z, sin, cos, 7, 4, .14, 0xff7a5a, 2); break;
                case "sweep": // a tail lashes round: the dust runs after it, not all at once
                    for (int i = 0; i < 17; i++) { double a = q.Face + Math.PI + (i / 16.0 - .5) * 2.8 + R(-.06, .06), d = r * R(.5, 1), v = R(1.2, 3.2); wait = i * .007; Put(Form.Cloud, x + Math.Sin(a) * d, R(.03, .16), z + Math.Cos(a) * d, Math.Sin(a) * v + Math.Cos(a) * 1.6, R(.2, 1), Math.Cos(a) * v - Math.Sin(a) * 1.6, R(.35, .75), .09, R(.18, .44), Dust, Look.Mix(Dust, 0xffffff, .2), -.3, 3, 0, R(0, 6.283)); }
                    wait = 0; Clods(x - sin * r * .7, z - cos * r * .7, 5, r * .4, .09, Torn); jolt = Math.Max(jolt, .25); break;
                case "flames": { bool old = h > 4; double on = old ? 1.9 : 1; Jet(x + sin * on, y + h * (old ? .83 : .7), z + cos * on, q.Face, .36, r * (old ? .85 : .9), Math.Min(1.5, .6 + r * .14)); break; } // from the jaws of the big one or of the young
            }
        }

        /// <summary>Fire blown from jaws for a third of a second: soft burning clouds make its body, tongues dart out of them, smoke comes last. reach: how far, m.</summary>
        void Jet(double x, double y, double z, double face, double spread, double reach, double big)
        {
            double fall = Math.Max(0, y - .5) * 2.1;
            for (int i = 0; i < 44; i++)
            {
                wait = .34 * i / 44; double off = R(-1, 1), a = face + spread * off, v = reach * R(1.5, 2.5) * (1 - .25 * Math.Abs(off)), sin = Math.Sin(a), cos = Math.Cos(a), aside = R(-1, 1), life = R(.32, .6);
                if (i % 5 < 2) Put(Form.Cloud, x, y, z, sin * v, R(-.5, .5) - fall, cos * v, life, .1 * big, R(.24, .42) * big, 0xffdc6a, 0xe2431a, -1.6, 1.7, 2, R(0, 6.283));
                else Tongue(x + sin * .2, y, z + cos * .2, sin * v + cos * aside, R(-.8, .8) - fall, cos * v - sin * aside, life, R(.05, .09) * big, R(.08, .2) * big, i % 3 == 0 ? 0xfff0a0 : 0xffb63a, 0xe8401a, -2, 1.7);
            }
            for (int i = 0; i < 5; i++) { wait = .2 + .07 * i; double a = face + R(-.3, .3), v = reach * R(1.1, 1.7); Put(Form.Cloud, x + Math.Sin(a), y, z + Math.Cos(a), Math.Sin(a) * v, R(.4, 1.2) - fall * .5, Math.Cos(a) * v, R(.8, 1.2), .1, .34 * big, 0x6a605a, 0xa8a09a, -.6, 2, 0, R(0, 6.283)); }
            wait = 0;
        }
    }
}
