using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- what he held flies out of his hand when he falls ---- */

        double lostT = -1, dropLong, dropPitch, dropPitchTo, dropYaw, dropYawTo, dropRoll, dropRollTo; Vec dropAt, dropBy; // since when; how long it flies; how it lies in the air and at last; from where, how fast
        /// <summary>His weapon has left his hand.</summary>
        public bool Dropped => lostT >= 0;
        /// <summary>The height of the weapon's two ends over the ground, in the model's measure.</summary>
        public double DropLow { get; private set; }

        /// <summary>A turn that lays the shaft along d and its flat side along o.</summary>
        Axes Laid(Vec d, Vec o)
        {
            var own = new Vec(1, 0, 0).Across(along); var third = Vec.Cross(along, own); return new Axes(d, o, Vec.Cross(d, o)).Out(new Axes(new Vec(along.X, own.X, third.X), new Vec(along.Y, own.Y, third.Y), new Vec(along.Z, own.Z, third.Z)));
        }

        /// <summary>It tumbles once in the air, strikes the ground, jumps a little and lies flat beside him.</summary>
        void Drop(Fighter f, double dt)
        {
            if (lostT < -1.5) return; if (!sought) { if (wriR == none || rig != "human") { lostT = -2; return; } Shaft(); }
            const double G = 9.8, Flat = .045; double half = ahead * .5;
            var r = Axes.Of(root); var b = r.Out(Axes.Of(body)); var u = b.Out(Axes.Of(armR)); var fore = u.Out(Axes.Of(elbR)); var elbow = Place(root) + r.Out(Place(body)) + b.Out(Place(armR)) + u.Y * -.27; double size = Math.Max(.2, Model.Scale), over = f.Y / size; // he himself may be in the air
            if (lostT < 0)
            {
                double h = Sin(born * 78.233 + k.Length * 3.7 + k[0]) * 43758.5453, h2; h -= Math.Floor(h); h2 = h * 97 - Math.Floor(h * 97);
                if (ahead < .45 || bow != none || h < .25 || f.InPit || f.Inside != null || f.WaterHere > 0 || f.MireHere > 0 || f.LavaHere || f.Def.Has("fly")) { lostT = -2; return; }
                var w = fore.Out(Axes.Of(wriR)); dropAt = elbow + fore.Out(Place(wriR)) + w.Out(inHand + along * half) + new Vec(0, over, 0); Vec d = w.Out(along), o = w.Out(new Vec(1, 0, 0).Across(along));
                dropBy = new Vec(.7 + .9 * h2, 1.6 + 1.5 * h, fallBack < 0 ? .5 * h2 : -.5 * h2); dropLong = (dropBy.Y + Math.Sqrt(dropBy.Y * dropBy.Y + 2 * G * Math.Max(0, dropAt.Y - Flat))) / G;
                double lx = (dropAt.X + dropBy.X * dropLong) * size, lz = (dropAt.Z + dropBy.Z * dropLong) * size, s = Sin(f.Face), c = Math.Cos(f.Face); if (!Battle.Map.OnGround(f.X + lx * c + lz * s, f.Z - lx * s + lz * c)) { lostT = -2; return; } // not over the edge
                dropPitch = Math.Asin(Clamp(d.Y, -1, 1)); dropYaw = Math.Atan2(d.X, d.Z); dropPitchTo = dropPitch > 0 ? Math.PI : -Math.PI; if (h2 < .35) dropPitchTo = 0; dropYawTo = dropYaw + (h - .5) * 1.6;
                Vec side = new Vec(Math.Cos(dropYaw), 0, -Sin(dropYaw)), up = Vec.Cross(d, side); dropRoll = Math.Atan2(Vec.Dot(o, up), Vec.Dot(o, side)); dropRollTo = dropRoll >= 0 ? Math.PI / 2 : -Math.PI / 2; lostT = 0;
            }
            lostT += dt; double q = Math.Min(1, lostT / dropLong), t = q * dropLong, hop = Clamp((lostT - dropLong) / .22), pitch = dropPitch + (dropPitchTo - dropPitch) * q + .12 * Sin(hop * Math.PI), yaw = dropYaw + (dropYawTo - dropYaw) * (q + .15 * Ease(hop)), roll = dropRoll + (dropRollTo - dropRoll) * Ease(q);
            double cp = Math.Cos(pitch), sp = Sin(pitch); Vec dir = new Vec(cp * Sin(yaw), sp, cp * Math.Cos(yaw)), wide = new Vec(Math.Cos(yaw), 0, -Sin(yaw)), flat = wide * Math.Cos(roll) + Vec.Cross(dir, wide) * Sin(roll);
            var at = dropAt + new Vec(dropBy.X, 0, dropBy.Z) * (t + .07 * Ease(hop)); double y = dropAt.Y + dropBy.Y * t - G * t * t / 2 + .06 * Sin(hop * Math.PI); y = Math.Max(y, Flat + half * Math.Abs(sp)); at = new Vec(at.X, y - over, at.Z); DropLow = y - half * Math.Abs(sp);
            var lie = Laid(dir, flat); Set(wriR, fore.In(lie), 1); var p = fore.In(at - lie.Out(inHand + along * half) - elbow); wriR.X = (float)p.X; wriR.Y = (float)p.Y; wriR.Z = (float)p.Z;
        }
    }
}
