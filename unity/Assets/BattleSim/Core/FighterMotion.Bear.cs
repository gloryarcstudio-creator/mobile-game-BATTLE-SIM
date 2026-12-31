using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the bear ---- */

        /// <summary>How far he is down on all fours: 0 he stands like a man, 1 he runs like a bear.</summary>
        public double Fours { get; private set; }
        const double BearStand = .38;
        static readonly double[] BearBeat = { 0, .13, .45, .57 }; // the hind feet one after the other, then the fore paws; then he is in the air for a moment, gathered up

        /// <summary>He drops on all fours to run and rears up before the foe: the back goes level, the feet and paws strike the ground in turn, the back rocks between them.</summary>
        void Bear(Fighter f, double dt)
        {
            bool run = f != null && Fit(f) && v > 1 && atk <= 0 && special <= 0 && f.Arc == null && f.FearT <= 0 && f.Daze <= 0; if (run && f.Target != null) { double dx = f.Target.X - f.X, dz = f.Target.Z - f.Z; run = Math.Sqrt(dx * dx + dz * dz) - f.R - f.Target.R > f.Def.Range + (Fours > .5 ? .75 : 1.5); }
            Fours = To(Fours, run ? 1 : 0, dt, run ? 6 : 9); if (Fours < .01) return;
            double e = Ease(Fours), turn = phase / (Math.PI * 2), rock = Math.Cos((turn - .22) * Math.PI * 2), hipY = legL.Y, back = 1.53 - .13 * rock - .1 * worn, high = .6 - .035 * rock, far = -.5; // the hind feet are on the ground at rock 1: the shoulders are up then
            double cb = Math.Cos(back), sb = Sin(back), reach = Math.Min(.37, BearStand * Math.PI / (3.3 * way.Pace * each)), armY = armL.Y - hipY, sy = high + armY * cb, sz = far + armY * sb;
            void Mix(Pose p, double rx, double ry, double rz) { p.RX += (float)((rx - p.RX) * e); p.RY += (float)((ry - p.RY) * e); p.RZ += (float)((rz - p.RZ) * e); }
            void Limb(Pose upper, Pose lower, double a, double b, double y, double z, double beat, bool fore, double sole)
            {
                double p = Part(turn - beat), t = (p - BearStand) / (1 - BearStand), fz = p < BearStand ? reach * (1 - 2 * p / BearStand) : reach * (2 * Ease(t) - 1), fy = p < BearStand ? 0 : (fore ? .17 : .2) * Sin(Math.PI * Math.Pow(t, .75));
                double first = 0, then = 0, dz = fz + (fore ? .06 : -.02), tip = 0;
                for (int i = 0; i < (fore ? 1 : 3); i++) // a foot that is not level stands on its toes or its heel: the leg is that much shorter
                {
                    double dy = y - sole - fy - tip, d = Math.Min(Math.Sqrt(dy * dy + dz * dz), (a + b) * .995), lean = Math.Atan2(-dz, dy), hip = Math.Acos(Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1)), knee = Math.PI - Math.Acos(Clamp((a * a + b * b - d * d) / (2 * a * b), -1, 1));
                    first = fore ? lean + hip : lean - hip; then = fore ? -knee : knee; double s = Sin(first + then); if (soles[0] != null) tip = Math.Max(soles[0][2] * s, soles[0][1] * s);
                }
                Mix(upper, first - back, 0, 0); Mix(lower, then, 0, 0);
                if (fore) Mix(lower == elbL ? wriL : wriR, -(first + then) + (p < BearStand ? 0 : .9 * Sin(Math.PI * t)), 0, 0); // the paw lies flat, and hangs as it is carried forward
            }
            // the body first: its hips stay where the hind legs want them
            Mix(body, back, 0, .03 * Sin(turn * Math.PI * 2)); body.X *= (float)(1 - e); body.Y += (float)((high - hipY * cb - body.Y) * e + .09 * Math.Sin(Math.PI * e) * (1 - e)); body.Z += (float)((far - hipY * sb - body.Z) * e);
            Limb(legL, kneeL, .36, .36, high, far, BearBeat[0], false, .0); Limb(legR, kneeR, .36, .36, high, far, BearBeat[1], false, .0);
            Limb(armL, elbL, .27, .28, sy, sz, BearBeat[2], true, .125); Limb(armR, elbR, .27, .28, sy, sz, BearBeat[3], true, .125);
            Mix(head, -back + .16 + .1 * rock, look * .3, 0); head.Z += (float)(.1 * e); head.Y -= (float)(.04 * e); // the head low, the nose at the foe
            double low = Sole(); if (low < 0) body.Y -= (float)low;
        }
    }
}
