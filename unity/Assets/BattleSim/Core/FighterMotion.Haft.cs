using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- a heavy haft: one hand carries it, two hands strike with it ---- */

        static bool Hafts(string k) => k == "headsman" || k == "lumber" || k == "reaper" || k == "troll" || k == "avenger" || k == "miner" || k == "alpha" || k == "chimer" || k == "druse";
        double joined; // how far the left hand is on the haft
        /// <summary>How far the left hand is from the haft it holds, in the model's measure; NaN while he holds it in one hand.</summary>
        public double HandOff { get; private set; } = double.NaN;

        /// <summary>Before a foe the left hand takes the haft too: the blow keeps its way, the hands come together before the chest, and the left one slides down to the right one as it falls.</summary>
        void Haft(Fighter f, double dt)
        {
            if (!sought) Shaft(); HandOff = double.NaN; if (ahead < .6) return; var t = f?.Target; bool near = false;
            if (t != null && !t.Dead && t.Team != f.Team) { double dx = t.X - f.X, dz = t.Z - f.Z; near = Math.Sqrt(dx * dx + dz * dz) - f.R - t.R < f.Def.Range + 2.4; }
            joined = To(joined, near && !joyful && Fit(f) && f.FearT <= 0 && f.Daze <= 0 && f.Arc == null && !(f.GrabT > 0) ? 1 : 0, dt, 8); double q = Ease(joined); if (f == null || q < .01) return;
            // where the hand and the haft are now, in the body's space
            var upper = Axes.Of(armR); var elbow = Place(armR) + upper.Y * -.27; var fore = upper.Out(Axes.Of(elbR)); var to = elbow + fore.Out(Place(wriR)); var all = fore.Out(Axes.Of(wriR)); var d = all.Out(along); var pole = elbow - (Place(armR) + to) * .5 + new Vec(0, -.02, 0);
            double fall = atk > 0 ? Ease((1 - atk) / .2) * (1 - Ease((1 - atk - .4) / .5)) : 0, lead = .3 - .15 * fall; to = new Vec(to.X * (1 - .72 * q), to.Y, to.Z); var shoulder = Place(armL);
            for (int i = 0; i < 8; i++)
            {   // nearer to the left shoulder until the left arm is long enough
                var v = to + d * lead - shoulder; double l = v.Length, over = l - .56; if (over <= 0) break; v *= (over + .01) * .6 / l * q; to -= new Vec(v.X, v.Y, v.Z * .6);
            }
            if (chest < 0) Girth(); { var two = to + d * lead; double Out(Vec h) => (bulk + .06 - h.Z) * Clamp((armR.Y + .1 - h.Y) / .2) * Clamp((h.Y - .45) / .15); double o = Math.Max(0, Math.Max(Out(to), Out(two))); o = Math.Max(o, Math.Min(o + .1, Out(to - d * Math.Max(0, behind)) - .03)) * q; to += new Vec(0, 0, o); } // before the trunk, not in it
            { var aside = Lift(f, to, Clear(to, d)); heftedNow = true; all = Veer(all, d, aside); d = aside; }
            var e = Hand(armR, elbR, to, pole, 1); Set(wriR, e.In(all), 1);
            var other = to + d * lead; Hand(armL, elbL, other, new Vec(-.7, -1, -.1), q); clutch = Math.Max(clutch, q); if (q > .99) { var a = Axes.Of(armL); HandOff = (Place(armL) + a.Y * -.27 + a.Out(Axes.Of(elbL)).Y * -.28 - other).Length; }
        }
    }
}
