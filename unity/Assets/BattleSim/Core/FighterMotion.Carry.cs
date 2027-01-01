using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- what hangs from a hand: the gardener's watering can, the huckster's purse; the siren's conch goes to her lips ---- */

        double pouring, pourT = 9, slungA, slungV, blows, loose1;
        /// <summary>How far the can is tilted to pour, 0 to 1; how near the conch is to her lips, 0 to 1.</summary>
        public double Pouring => pouring;
        public double Blown => blows;

        /// <summary>The bone hangs upright from the hand whichever way the arm points, turned by pitch about the way he faces across.</summary>
        void Hang(Pose what, Pose upper, Pose lower, Pose wrist, double pitch, double share)
        {
            var b = Axes.Of(body); var w = b.Out(Axes.Of(upper)).Out(Axes.Of(lower)).Out(Axes.Of(wrist)); double c = Math.Cos(pitch), s = Sin(pitch); Set(what, w.In(new Axes(new Vec(1, 0, 0), new Vec(0, c, s), new Vec(0, -s, c))), share);
        }

        /// <summary>It lags behind the hand that carries it, and swings out.</summary>
        void Lag(double to, double dt)
        {
            dt = Math.Min(dt, .03); slungV += ((to - slungA) * 60 - slungV * 5) * dt; slungA = Clamp(slungA + slungV * dt, -1.2, 1.2);
        }

        /// <summary>A bed sown, she waters it: the can goes forward in her hand and tilts, drops fall from its rose.</summary>
        void Can(Fighter f, double dt, double sw)
        {
            bool fit = f == null || !joyful && Fit(f) && f.FearT <= 0 && f.Daze <= 0 && f.Arc == null && !(f.GrabT > 0); if ((special > .7 || atk > .5) && pourT > 1) pourT = 0; pourT += dt; pouring = f == null ? 0 : To(pouring, fit && pourT < 1.5 ? 1 : 0, dt, 7); double q = Ease(pouring);
            Arm(armL, elbL, -.15 - sw * .7 - .35 * q, .25 + .3 * q); armL.RZ -= (float)(.35 * q); Arm(armR, elbR, -.2 + sw * .4, .2); Lag(.35 * sw - .1 * m, dt); body.RX += (float)(.05 * q); head.RX += (float)(.24 * q);
            if (q > .01) Hand(armR, elbR, new Vec(.2 + .07 * Sin(idle * 2.6), 1.02, .42), new Vec(.9, -.4, -.5), q);
            double tilt = .72 * q + .05 * q * Sin(idle * 9); Hang(can, armR, elbR, wriR, tilt + slungA * (1 - q), 1);
            // the drops fall from the rose, straight down, one shower after another
            var b = Axes.Of(body); var u = b.Out(Axes.Of(armR)); var w = u.Out(Axes.Of(elbR)); var at = Place(body) + b.Out(Place(armR)) + u.Y * -.27 + w.Out(Place(wriR)); w = w.Out(Axes.Of(wriR)); double c = Math.Cos(tilt), s = Sin(tilt); var rose = new Vec(0, -.1 * c - .335 * s, -.1 * s + .335 * c);
            for (int i = 0; i < 2; i++)
            {
                var d = i == 0 ? rain0 : rain1; if (d == none) continue; double fall = Part(idle * 1.9 + i * .5); d.Off = q < .7; var p = w.In(rose + new Vec(0, -.85 * fall * fall - .1 * fall, .12 * fall)); d.X = (float)p.X; d.Y = (float)p.Y; d.Z = (float)p.Z; double size = Math.Min(1, fall * 6) * Math.Min(1, (1 - fall) * 8 + .01); d.Size(size, size * (1 + .8 * fall), size); Set(d, w.In(new Axes(new Vec(1, 0, 0), new Vec(0, 1, 0), new Vec(0, 0, 1))), 1);
            }
        }

        /// <summary>He strikes with it: then it flies round with his arm; else it hangs and swings.</summary>
        void Purse(double dt) { loose1 = To(loose1, atk > 0 || wind > .3 || joyful ? 0 : 1, dt, 12); Lag(-.45 * Sin(phase) * m, dt); Hang(purse, armL, elbL, wriL, slungA, Ease(loose1)); }

        /// <summary>Her song is blown on the conch: its tip at her lips, its mouth ahead and up.</summary>
        void Conch(Fighter f, double dt, double cast)
        {
            blows = f == null ? 0 : To(blows, cast > .05 && !joyful ? 1 : 0, dt, cast > .05 ? 16 : 5); double q = Ease(blows); if (q < .01) return; var h = Axes.Of(head); var lips = Place(head) + h.Out(new Vec(0, .17, .27)); double up = .3 + .07 * Sin(idle * 7); var d = h.Out(new Vec(0, Sin(up), Math.Cos(up))); var side = h.X;
            Hand(armL, elbL, lips + d * .16, new Vec(-.9, -.8, .1), q); Hand(armR, elbR, lips + d * .2 + side * .1, new Vec(.9, -.8, .1), q); var w = Axes.Of(armL).Out(Axes.Of(elbL)).Out(Axes.Of(wriL)); Set(conch, w.In(new Axes(side, Vec.Cross(d, side), d)), q);
        }
    }
}
