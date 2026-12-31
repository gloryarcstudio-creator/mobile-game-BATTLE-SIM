using System;

namespace BattleSim.Core
{
    /// <summary>What comes off a fighter who burns, freezes, thaws or turns to stone and back.</summary>
    public sealed partial class Effects
    {
        /// <summary>One lick of the fire on him: it starts at his skin, goes along with him, leans back as he runs and leaves smoke and sparks behind.</summary>
        void Alight(Fighter f, double head, double wide, double vx, double vz)
        {
            double a = R(0, 6.283), up = R(0, 1), y = head * (.12 + .8 * up), q = Math.Max(Math.Min(wide, .3 + wide * .4), wide * .95) * (1.05 - .4 * up), size = (.13 + .05 * Math.Min(3, wide)) * R(.75, 1.25), c = Math.Cos(a), s = Math.Sin(a);
            Tongue(f.X + c * q, f.Y + y, f.Z + s * q, vx * .72 + c * .12, R(.9, 1.6), vz * .72 + s * .12, R(.28, .48), size, size * .35, 0xffd24a, 0xf0401a);
            double what = R(0, 1); if (what < .15) Smoke(f.X + c * q * .5, f.Y + head * .95, f.Z + s * q * .5, vx * .35, R(.9, 1.4), vz * .35, R(.6, 1), .1, R(.2, .32), 0x6e665f, 0xa79f98, -.4, 1.2);
            else if (what < .3) Put(Form.Chip, f.X + c * q, f.Y + y, f.Z + s * q, vx * .5 + c * R(.3, .9), R(1.4, 2.6), vz * .5 + s * R(.3, .9), R(.4, .8), .035, .01, 0xffe27a, 0xff6a1a, -.6, 1.4, 2); // a spark
        }

        void Held(Fighter f, Seen s, double dt, double head, double wide, bool here)
        {
            bool ice = f.IceT > 0, stone = f.StoneT > 0; double size = .8 + .35 * Math.Min(2.5, wide);
            if (here && ice != s.Ice)
            {
                if (ice) { for (int i = 0; i < 6; i++) { double a = i * 1.05 + R(0, .5); Smoke(f.X + Math.Cos(a) * wide * .6, f.Y + head * R(.1, .8), f.Z + Math.Sin(a) * wide * .6, Math.Cos(a) * .7, R(-.2, .3), Math.Sin(a) * .7, R(.45, .8), .12 * size, .34 * size, 0xf2fbff, 0xd4ecf8, 0, 2.4); } }
                else { Burst(f, head, wide, 16, .13 * size, 0xc4ebfb, 0xeefaff, 6); for (int i = 0; i < 4; i++) { double a = i * 1.57 + R(0, 1); Smoke(f.X + Math.Cos(a) * wide * .5, f.Y + head * R(.1, .6), f.Z + Math.Sin(a) * wide * .5, Math.Cos(a) * .9, R(.1, .5), Math.Sin(a) * .9, R(.4, .7), .1 * size, .3 * size, 0xf4fbff, 0xdceff8, 0, 2.4); } }
            }
            if (here && stone != s.Stone)
            {
                Puff(f.X, f.Y + .1, f.Z, stone ? 5 : 8, 1.1 + wide, .13 * size, 0xa9abb2);
                if (!stone) Burst(f, head, wide, 14, .12 * size, 0x9da0a8, 0xb9bbc2, 0);
            }
            if (here && f.PlgT > 0 != s.Hole) { Wash(f.X, f.Z, .06, s.Hole ? .9 : 1.5 * size, s.Hole ? 5 : 14); if (!s.Hole) Burst(f, head * .3, wide * 1.4, 9, .16, 0xe4f6fd, 0xffffff, 6); }
            s.Ice = ice; s.Stone = stone; s.Hole = f.PlgT > 0; if (!here || f.Dead) return;
            if (f.Raged && f.TdT <= 0 && (s.Ember -= dt) <= 0) // he snorts steam, sparks fly off him
            {
                s.Ember = R(.12, .3); double c = Math.Cos(f.Face), e = Math.Sin(f.Face), side = R(0, 1) < .5 ? 1 : -1; if (R(0, 1) < .5) Smoke(f.X + e * wide * .6, f.Y + head * .74, f.Z + c * wide * .6, e * 1.1 + c * side * .7, R(-.1, .3), c * 1.1 - e * side * .7, R(.3, .5), .04, R(.12, .19), 0xffffff, 0xeee6e2, 0, 2.6);
                else { double a = R(0, 6.283); Put(Form.Chip, f.X + Math.Cos(a) * wide * .8, f.Y + head * R(.3, .8), f.Z + Math.Sin(a) * wide * .8, 0, R(.9, 1.6), 0, R(.4, .7), .04, .012, 0xffd24a, 0xff4a1a, -.4, 1, 2); }
            }
            if (f.TdT > 0 && (s.Ember -= dt) <= 0) // tinder smoulders in his clothes
            {
                s.Ember = .15; double a = R(0, 6.283), q = wide * R(.7, 1), y = head * R(.15, .8), x = f.X + Math.Cos(a) * q, z = f.Z + Math.Sin(a) * q; if (R(0, 1) < .6) Smoke(x, f.Y + y, z, 0, R(.5, .9), 0, R(.7, 1), .07, R(.24, .36), 0xa39b93, 0xd2ccc5, -.3, 1); Put(Form.Ball, x, f.Y + y, z, 0, R(.05, .3), 0, R(.3, .5), .04, .015, 0xffc24a, 0xe0401a, kind: 2);
            }
            if ((ice || f.FrostT > 0) && (s.Cold -= dt) <= 0) // cold comes off him: a breath of mist that sinks, now and then a flake
            {
                s.Cold = ice ? .16 : .22; double a = R(0, 6.283), q = wide * R(.5, 1); Smoke(f.X + Math.Cos(a) * q, f.Y + head * R(.1, .5), f.Z + Math.Sin(a) * q, Math.Cos(a) * .15, -R(.35, .6), Math.Sin(a) * .15, R(.45, .7), .03, R(.07, .12) * size, 0xf2faff, 0xd8ecf8, 0, .6);
                if (R(0, 1) < .5) Put(Form.Star, f.X + Math.Cos(a) * q * 1.2, f.Y + head * R(.3, 1), f.Z + Math.Sin(a) * q * 1.2, 0, -.2, 0, .35, .02, .1, 0xffffff, 0xbfe8ff, kind: 2, turn: R(0, 1.5));
            }
        }
        /// <summary>Poison works in him: bubbles that rise and burst, a drop that falls.</summary>
        void Bilious(Fighter f, double head, double wide, double vx, double vz)
        {
            double a = R(0, 6.283), q = wide * R(.75, 1.05), x = f.X + Math.Cos(a) * q, z = f.Z + Math.Sin(a) * q; if (R(0, 1) < .7) Put(Form.Ball, x, f.Y + head * R(.45, .95), z, vx * .6, R(.35, .7), vz * .6, R(.4, .7), .025, R(.06, .1), 0x86c93a, 0xd0f58a, kind: 5);
            else Put(Form.Ball, x, f.Y + head * R(.3, .6), z, vx * .5, 0, vz * .5, R(.3, .45), .05, .03, 0x6fae2a, 0x86c93a, 6);
        }
        /// <summary>What flies up where someone joins the battle.</summary>
        void Arrive(Fighter f)
        {
            double head = Fighter.HeadH(f), wide = f.Def.Radius; void Rise(int n, int c0, int c1) { for (int i = 0; i < n; i++) { double a = i * 2.4, q = wide * R(.5, 1.5); Put(Form.Star, f.X + Math.Cos(a) * q, f.Y + R(.05, .4), f.Z + Math.Sin(a) * q, 0, R(.8, 1.7), 0, R(.6, 1), .05, R(.12, .2), c0, c1, -.2, .6, 2, R(0, 1.5)); } }
            switch (f.Comes)
            {
                case Coming.Body when f.Revived: Rise(12, 0xfff4b8, 0xffc94a); Put(Form.Ring, f.X, f.Y + .05, f.Z, 0, 0, 0, .7, wide * .5, wide + 1, 0xfff4b8, 0xffc94a, kind: 2); break; // the dawn-maiden's light
                case Coming.Body: for (int i = 0; i < 7; i++) { double a = i * .9; Smoke(f.X + Math.Cos(a) * wide, f.Y + .1, f.Z + Math.Sin(a) * wide, -Math.Sin(a) * .8, R(.4, .9), Math.Cos(a) * .8, R(.6, 1), .1, R(.22, .34), 0x7fe0a0, 0x4a7a68, -.3, 1.4); } break; // cold green mist that turns about him
                case Coming.Grave: Clods(f.X, f.Z, 14, 1.5, .1, Dust); Puff(f.X, f.Y + .05, f.Z, 9, 1.4, .16, Dust); break;
                case Coming.Egg: Burst(f, head * .6, wide, 14, .13, 0xf6efd8, 0xffffff, 0); break;
                case Coming.Sprout: Clods(f.X, f.Z, 7, 1.1, .07, Dust); Puff(f.X, f.Y + .05, f.Z, 5, 1, .11, Dust); break;
                case Coming.Mirage: Rise(10, 0xffe9b0, 0xffc66a); Puff(f.X, f.Y + .05, f.Z, 6, 1.2, .13, 0xe8cf96); break;
                case Coming.Paper: Burst(f, head, wide, 16, .1, 0xffffff, 0xf2ecdc, 0); break;
            }
        }
        /// <summary>His shell breaks: pieces of it fly from all over him.</summary>
        void Burst(Fighter f, double head, double wide, int n, double size, int c0, int c1, int kind)
        {
            for (int i = 0; i < n; i++) { double a = i * 2.4 + R(0, .6), y = (i + .5) / n, v = R(1.2, 2.8), c = Math.Cos(a), s = Math.Sin(a); Put(Form.Chip, f.X + c * wide * .75, f.Y + .1 + head * .9 * y, f.Z + s * wide * .75, c * v + f.KX * .3, R(.6, 2.8), s * v + f.KZ * .3, R(.4, .75), size * R(.6, 1.3), size * .4, c0, c1, 9, .5, kind); }
        }
    }
}
