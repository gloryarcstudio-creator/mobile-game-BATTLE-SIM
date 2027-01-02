using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the harpist plays with both hands, one on each side of the strings ---- */

        double playing = .25, strum, atHarp = 1;
        /// <summary>How far each hand is from the strings, in the model's measure: the right one, the left one; NaN while she does something else with them.</summary>
        public double HandOnStrings { get; private set; } = double.NaN;

        /// <summary>At ease and on the march she plucks softly; as her lullaby grows, with each beat of it, more and more; and the last chord goes over all the strings.</summary>
        void Harp(Fighter f, double dt, double z)
        {
            bool fit = f == null || !joyful && Fit(f) && f.FearT <= 0 && f.Daze <= 0 && f.Arc == null && !(f.GrabT > 0); double lull = f?.Def.Stats.ContainsKey("lull") == true ? f.Def.Stat("lull") : 2.5, song = f != null ? Clamp(f.LulT / lull) : 0;
            playing = f == null ? .25 : To(playing, song > 0 ? .6 + .6 * song : .25, dt, 6); strum = f == null ? 0 : To(strum, Math.Max(z, f.LulT > 0 && song > .96 ? 1 : 0), dt, 12);
            double beat = song > 0 ? song * 5 * Math.PI : idle * 2.6, r = Math.Pow(Math.Abs(Sin(beat)), 3), l = Math.Pow(Math.Abs(Math.Cos(beat)), 3); // the hands take turns: to the string, and off it
            head.RZ += (float)(.07 * Sin(idle * 1.4) + .06 * playing * Sin(beat)); head.RX += .1f; body.RZ += (float)(.03 * playing * Sin(beat)); HandOnStrings = double.NaN; atHarp = f == null ? 1 : To(atHarp, fit ? 1 : 0, dt, 9); double q = Ease(atHarp); if (q < .01) return;
            const double turn = -.38; double s = Sin(turn), c = Math.Cos(turn); Vec At(double u, double y, double o) => new Vec(u * s + o * c, .7 + y, .2 + u * c - o * s);
            double offR = .075 + .11 * playing * r + .12 * strum, offL = .075 + .11 * playing * l, u0 = .17 + .05 * Sin(idle * .9) + .16 * strum * Sin(idle * 9), u1 = .2 + .05 * Math.Cos(idle * .7);
            Hand(armR, elbR, At(u0, .38 + .05 * r * playing, offR), new Vec(.9, -.7, -.3), q); Hand(armL, elbL, At(u1, .3 + .05 * l * playing, -offL), new Vec(-.9, -.7, -.3), q); if (q > .99) HandOnStrings = Math.Min(offR, offL);
        }
    }
}
