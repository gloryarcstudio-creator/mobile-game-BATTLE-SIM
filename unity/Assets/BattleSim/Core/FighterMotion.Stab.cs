using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- a stab goes as deep as the foe is near ---- */

        double depth = 1; bool stabs;
        /// <summary>How much of a full thrust there is room for: the point goes into the foe, not out of his back.</summary>
        void Depth(Fighter f)
        {
            stabs = false; var t = f?.Target; if (along == null) Shaft(); if (atk > 0 && atk < .9) return; // once it has begun it goes its way
            depth = 1; if (t == null || ahead < .3) return; double dx = t.X - f.X, dz = t.Z - f.Z, far = Math.Sqrt(dx * dx + dz * dz), size = Math.Max(.2, Model.Scale); depth = Clamp(((far + t.R * .35) / size - ahead) / 1.09);
        }

        /// <summary>A shorter stab: the elbow stays bent, the body does not go after it; and the less room there is, the farther back it is drawn.</summary>
        void Shorten(ref Stance from, ref Stance to)
        {
            stabs = true; if (depth > .98) return; double less = 1 - depth, rise = Math.Asin(Clamp(-(.03 + .52 * depth - .279) / .27, -1, 1));
            to.Bend = Math.Max(0, rise - to.Arm); to.Push = -.1 + .38 * depth; to.Lean = .04 + .16 * depth; from.Push -= .2 * less; from.Lean -= .1 * less; from.Arm -= .15 * less;
        }

        /// <summary>Where the point is now, before his feet.</summary>
        void Pointed()
        {
            TipAhead = double.NaN; if (!stabs || ahead < .3) return; var upper = Axes(armR); var fore = Out(upper, Axes(elbR)); var all = Out(fore, Axes(wriR));
            var p = Plus(Plus(Plus(Plus(new double[] { armR.X, armR.Y, armR.Z }, upper[1], -.27), Out(fore, new double[] { wriR.X, wriR.Y, wriR.Z })), Out(all, inHand)), Out(all, along), ahead); p = Out(Axes(body), p); TipAhead = p[2] + body.Z; TipHigh = p[1] + body.Y;
        }
    }
}
