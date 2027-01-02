using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- on all fours: the bear, the wolverine, the skunk, and the werewolf once he has turned ---- */

        /// <summary>How far he is down on all fours: 0 he stands like a man, 1 he runs like a beast.</summary>
        public double Fours { get; private set; }
        /// <summary>How each of them goes: the height of the hips, how far the back is from upright, how much it rocks, how much of the stride a foot stands, how high the feet are carried, how high the wrist is over a standing paw, how far the hand is bent back so that the paw lies flat, how far the tail is let down.</summary>
        sealed class Prowl { public double Hips = .6, Back = 1.53, Rock = .13, Stand = .38, Lift = .19, Wrist = .125, Flat, Tail = 1; public double[] Beat = { 0, .13, .45, .57 }; }
        static readonly Dictionary<string, Prowl> Prowls = new Dictionary<string, Prowl>
        {
            ["bear"] = new Prowl(),
            ["were"] = new Prowl { Hips = .52, Back = 1.5, Rock = .2, Stand = .36, Lift = .24, Wrist = .07, Flat = 1.15, Beat = new[] { 0, .08, .48, .58 } },
            ["wolverine"] = new Prowl { Hips = .54, Back = 1.42, Rock = .15, Wrist = .137 },
            ["skunk"] = new Prowl { Hips = .54, Back = 1.42, Rock = .15, Wrist = .125, Tail = .5 },
        };
        Prowl prowl;
        // the beat: the hind feet one after the other, then the fore paws; then he is in the air for a moment, gathered up

        /// <summary>He drops on all fours to run and rears up before the foe: the back goes level, the feet and paws strike the ground in turn, the back rocks between them.</summary>
        void OnFours(Fighter f, double dt)
        {
            if (prowl == null) prowl = Prowls[k]; var g = prowl;
            bool run = f != null && (k != "were" || wolf) && Fit(f) && v > 1 && atk <= 0 && special <= 0 && f.Arc == null && f.FearT <= 0 && f.Daze <= 0; if (run && f.Target != null) { double dx = f.Target.X - f.X, dz = f.Target.Z - f.Z; run = Math.Sqrt(dx * dx + dz * dz) - f.R - f.Target.R > f.Def.Range + (Fours > .5 ? .75 : 1.5); }
            Fours = To(Fours, run ? 1 : 0, dt, 9); if (Fours < .01) return;
            double e = Ease(Fours), turn = phase / (Math.PI * 2), rock = Math.Cos((turn - .22) * Math.PI * 2), hipY = legL.Y, back = g.Back - g.Rock * rock - .1 * worn, armY = armL.Y - hipY, high = g.Hips - .035 * rock, far = -.53 * armY; // the hind feet are on the ground at rock 1: the shoulders are up then
            double cb = Math.Cos(back), sb = Sin(back), reach = Math.Min(.37, g.Stand * Math.PI / (3.3 * way.Pace * each)), sy = high + armY * cb, sz = far + armY * sb;
            void Mix(Pose p, double rx, double ry, double rz) { p.RX += (float)((rx - p.RX) * e); p.RY += (float)((ry - p.RY) * e); p.RZ += (float)((rz - p.RZ) * e); }
            void Limb(Pose upper, Pose lower, double a, double b, double y, double z, double beat, bool fore, double sole)
            {
                double p = Part(turn - beat), t = (p - g.Stand) / (1 - g.Stand), fz = p < g.Stand ? reach * (1 - 2 * p / g.Stand) : reach * (2 * Ease(t) - 1), fy = p < g.Stand ? 0 : g.Lift * (fore ? .9 : 1) * Sin(Math.PI * Math.Pow(t, .75));
                double first = 0, then = 0, dz = fz + (fore ? .06 : -.02), tip = 0;
                for (int i = 0; i < (fore ? 1 : 3); i++) // a foot that is not level stands on its toes or its heel: the leg is that much shorter
                {
                    double dy = y - sole - fy - tip, d = Math.Min(Math.Sqrt(dy * dy + dz * dz), (a + b) * .995), lean = Math.Atan2(-dz, dy), hip = Math.Acos(Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1)), knee = Math.PI - Math.Acos(Clamp((a * a + b * b - d * d) / (2 * a * b), -1, 1));
                    first = fore ? lean + hip : lean - hip; then = fore ? -knee : knee; double s = Sin(first + then); if (soles[0] != null) tip = Math.Max(soles[0][2] * s, soles[0][1] * s);
                }
                Mix(upper, first - back, 0, 0); Mix(lower, then, 0, 0);
                if (fore) Mix(lower == elbL ? wriL : wriR, -(first + then) - g.Flat + (p < g.Stand ? 0 : .9 * Sin(Math.PI * t)), 0, 0); // the paw lies flat, and hangs as it is carried forward
            }
            // the body first: its hips stay where the hind legs want them
            Mix(body, back, 0, .03 * Sin(turn * Math.PI * 2)); body.X *= (float)(1 - e); body.Y += (float)((high - hipY * cb - body.Y) * e + .09 * Math.Sin(Math.PI * e) * (1 - e)); body.Z += (float)((far - hipY * sb - body.Z) * e);
            Limb(legL, kneeL, .36, .36, high, far, g.Beat[0], false, .0); Limb(legR, kneeR, .36, .36, high, far, g.Beat[1], false, .0);
            Limb(armL, elbL, .27, .28, sy, sz, g.Beat[2], true, g.Wrist); Limb(armR, elbR, .27, .28, sy, sz, g.Beat[3], true, g.Wrist);
            Mix(head, -back + .16 + .1 * rock, look * .3, 0); head.Z += (float)(.1 * e); head.Y -= (float)(.04 * e); // the head low, the nose at the foe
            if (tl[0] != none) tl[0].RX -= (float)(g.Tail * e);
            double low = Sole(); if (low < 0) body.Y -= (float)low;
        }
    }
}
