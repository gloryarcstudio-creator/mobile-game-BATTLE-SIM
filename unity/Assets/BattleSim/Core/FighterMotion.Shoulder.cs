using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- how a weapon is carried while there is nobody to strike ---- */

        static readonly HashSet<string> Shouldered = new HashSet<string> { "brute", "bones", "troll", "headsman", "lumber", "alpha", "smith", "druse", "chimer", "avenger", "miner", "blackknight", "diamond", "colossus", "titan", "burdock", "ginger", "secondhand", "pendulum", "pinata", "zefir" };
        double shouldered = 1;
        /// <summary>How far his weapon lies on his shoulder: 1 on the march and while he waits, 0 before a foe.</summary>
        public double Shouldering => Shouldered.Contains(k) && ahead >= .5 ? Ease(shouldered) : 0;

        /// <summary>Clubs, axes and hammers lie on the shoulder while there is nobody to strike; a few steps before the foe they come down into the hand.</summary>
        void Shoulder(Fighter f, double dt)
        {
            if (!sought) Shaft(); if (ahead < .5) return; var t = f?.Target; bool near = false; if (t != null && !t.Dead) { double dx = t.X - f.X, dz = t.Z - f.Z; near = Math.Sqrt(dx * dx + dz * dz) - f.R - t.R < f.Def.Range + 2.6; }
            bool want = f == null ? !Ordered : !near && !f.Hold && !f.Under && !joyful && Fit(f) && f.FearT <= 0 && f.Daze <= 0 && f.Arc == null && !(f.GrabT > 0) && atk <= 0 && special <= 0 && wind < .1 && air < .3 && brandish < .05; shouldered = To(shouldered, want ? 1 : 0, dt, want ? 4 : atk > 0 ? 24 : 8); double q = Ease(shouldered); if (q < .01) return;
            double step = m * Math.Abs(Sin(phase)), breath = (1 - m) * Sin(idle * 1.5), before = Math.Min(.4, ahead * .42); var joint = Place(armR);
            Vec on = joint + new Vec(.03, .13 + .012 * step, -.03), d = new Vec(.2, .62 + .03 * step + .015 * breath, -.8).Unit, hand = on - d * before; var e = Hand(armR, elbR, hand, new Vec(.55, -1, -.15), q);
            var way = e.In(d); var turn = Laid(way, e.In(new Vec(1, 0, 0)).Across(way)); Set(wriR, turn, q); var off = turn.Out(inHand) * q; wriR.X -= (float)off.X; wriR.Y -= (float)off.Y; wriR.Z -= (float)off.Z;
        }

        static readonly HashSet<string> Planted = new HashSet<string> { "knight", "windup", "brawler", "scale", "prism", "mirage", "amanita", "nettle", "bolete" };
        static readonly HashSet<string> Low = new HashSet<string> { "duelist", "skeleton", "whirl", "genie", "remora", "shield", "warden", "duster", "chameleon", "sharper", "amanita", "nettle", "dancer", "tinder", "whisper", "knight", "windup", "brawler", "scale", "prism", "mirage", "bolete", "headhunter", "snaketooth", "changeling", "deathcap", "trapper", "goblin" };
        double planted = -1, lowBlade = 1;
        /// <summary>How high the point of his blade is over the ground, in the model's measure, while he waits; NaN before a foe.</summary>
        public double PointHigh { get; private set; } = double.NaN;

        /// <summary>Waiting for the battle, a swordsman stands with both hands on the hilt, the point on the ground. On the march a blade hangs low, and rises before the foe.</summary>
        void Blade(Fighter f, double dt)
        {
            if (!sought) Shaft(); PointHigh = double.NaN; if (ahead < .3) return; var t = f?.Target; bool near = false; if (t != null && !t.Dead) { double dx = t.X - f.X, dz = t.Z - f.Z; near = Math.Sqrt(dx * dx + dz * dz) - f.R - t.R < f.Def.Range + 2.2; }
            bool want = f == null ? !Ordered : !near && !f.Hold && !f.Under && !joyful && Fit(f) && f.FearT <= 0 && f.Daze <= 0 && f.Arc == null && !(f.GrabT > 0) && atk <= 0 && special <= 0 && wind < .1 && air < .3 && brandish < .05; lowBlade = To(lowBlade, want ? 1 : 0, dt, want ? 4 : atk > 0 ? 24 : 9);
            bool stand = f == null && want && Planted.Contains(k) && ahead > .7; planted = f == null ? planted < 0 ? stand ? 1 : 0 : To(planted, stand ? 1 : 0, dt, 6) : 0; double q = Ease(lowBlade), p = Ease(planted); var b = Axes.Of(body);
            if (q > .01)
            {   // the point low ahead, never in the ground
                var fore = Axes.Of(armR).Out(Axes.Of(elbR)); var hand = Place(body) + b.Out(Place(armR) + Axes.Of(armR).Y * -.27 + fore.Out(Place(wriR))); double down = Clamp((hand.Y - .12) / ahead, .1, .66) - .16 * m * (1 + Sin(phase)); Vec d = b.In(new Vec(.16, -down, Math.Sqrt(Math.Max(.2, .97 - down * down)))).Unit, way = fore.In(d); Set(wriR, Laid(way, fore.In(new Vec(1, 0, 0)).Across(way)), q); if (q > .99) PointHigh = (hand + b.Out(d) * ahead).Y;
            }
            if (p > .01)
            {   // both hands on the hilt before him
                double top = Math.Min(ahead - .03, Place(armR).Y - .16), far = Math.Sqrt(Math.Max(0, ahead * ahead - (top - .02) * (top - .02))); Vec hand = new Vec(.02, top + .008 * Sin(idle * 1.5), .3), foot = new Vec(.0, .02, .3 + far), d = (foot - hand).Unit;
                var e = Hand(armR, elbR, b.In(hand - Place(body)), new Vec(.9, -.7, -.3), p); var way = e.In(b.In(d)); var turn = Laid(way, e.In(b.In(new Vec(0, 0, 1))).Across(way)); Set(wriR, turn, p); var off = turn.Out(inHand) * p; wriR.X -= (float)off.X; wriR.Y -= (float)off.Y; wriR.Z -= (float)off.Z;
                Hand(armL, elbL, b.In(hand - d * .07 + new Vec(-.05, 0, .02) - Place(body)), new Vec(-.9, -.7, -.3), p); clutch = Math.Max(clutch, p); if (p > .99) PointHigh = (hand + d * ahead).Y;
            }
        }
    }
}
