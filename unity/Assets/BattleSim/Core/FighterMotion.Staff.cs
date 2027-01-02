using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- a wizard's staff: he leans on it, and walks with it ---- */

        static readonly HashSet<string> Staffs = new HashSet<string> { "healer", "tidepriest", "flamepriest", "necro", "shaman", "weaver", "icewitch", "sunpriest", "clock", "comet", "dawn", "stargazer", "tuner", "gatekeeper", "enchant" };
        double leaning, standing, standY;
        /// <summary>How high the foot of his staff is over the ground, in the model's measure; NaN while he does something else with it.</summary>
        public double StaffFoot { get; private set; } = double.NaN;

        /// <summary>While he casts nothing the staff stands on the ground beside him; as he walks it is set down before him with every other step, left behind and brought forward again.</summary>
        void Lean(Fighter f, double dt)
        {
            if (!sought) Shaft(); StaffFoot = double.NaN; standing = 0; if (ahead < .5 || ahead + behind < 1.3) return; var t = f?.Target; bool near = false;
            if (t != null && !t.Dead && f.Def.Kind == "melee") { double dx = t.X - f.X, dz = t.Z - f.Z; near = Math.Sqrt(dx * dx + dz * dz) - f.R - t.R < f.Def.Range + 1.5; }
            bool want = f == null || !near && !joyful && Fit(f) && f.FearT <= 0 && f.Daze <= 0 && f.Arc == null && !(f.GrabT > 0) && atk <= 0 && special <= 0 && wind < .1 && air < .3; leaning = f == null ? 1 : To(leaning, want ? 1 : 0, dt, want ? 5 : 14);
            double q = Ease(leaning); if (q < .01) return;
            double p = Part(phase / (Math.PI * 2) + .1), far = p < .5 ? .4 - 1.6 * p : -.4 + .8 * Ease((p - .5) * 2), lift = p < .5 ? 0 : .13 * Sin((p - .5) * 2 * Math.PI), walk = Math.Min(1, m * 1.1);
            double hy = 1 + .02 * Sin(idle * 1.3) * (1 - walk) + .03 * walk * lift / .13, hz = .2 + .1 * far * walk; Vec foot = new Vec(.43, lift * walk, .2 + .03 * (1 - walk) + far * walk), hand = new Vec(.48 + .36 * broadHead, hy, hz), up = hand - foot; double high = Math.Min(up.Length, (ahead + behind) * .72); up = up.Unit; hand = foot + up * high;
            var b = Axes.Of(body); var d = b.In(up); var e = Hand(armR, elbR, b.In(hand - Place(body)), new Vec(.7, -.7, -.5), q); Vec way = e.In(d), flat = e.In(b.In(new Vec(1, 0, 0))).Across(way);
            var turn = Laid(way, flat); Set(wriR, turn, q); var off = turn.Out(inHand + along * (high - behind)) * q; wriR.X -= (float)off.X; wriR.Y -= (float)off.Y; wriR.Z -= (float)off.Z; standing = q; standY = foot.Y; if (q > .99) StaffFoot = foot.Y;
        }

        /// <summary>The ankles have let him down and his breath has moved him: the staff slides in the hand until its foot is on the ground again.</summary>
        void Rested()
        {
            if (!(standing > 0) || dead) return; var b = Axes.Of(body); var upper = Axes.Of(armR); var fore = upper.Out(Axes.Of(elbR)); var own = Axes.Of(wriR); var all = fore.Out(own);
            var low = Place(armR) + upper.Y * -.27 + fore.Out(Place(wriR)) + all.Out(inHand - along * behind); double y = Place(body).Y + b.Out(low).Y, steep = b.Out(all.Out(along)).Y; if (steep < .5) return;
            var by = own.Out(along) * (Math.Max(-.2, Math.Min(.2, (standY - y) / steep)) * standing); wriR.X += (float)by.X; wriR.Y += (float)by.Y; wriR.Z += (float)by.Z;
        }
    }
}
