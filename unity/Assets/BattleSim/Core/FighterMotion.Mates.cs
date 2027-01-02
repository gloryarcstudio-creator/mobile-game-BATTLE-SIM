using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- in a press a weapon goes up, not through the back of a friend, and between two blows it does not stay in the foe ---- */

        readonly Fighter[] mates = new Fighter[6]; int mateCount, mateTick = -1; double spared, spareTo; bool heftedNow;
        /// <summary>How far he has lifted his weapon out of the way of his own people and of the foe before him: 0 to 1.</summary>
        public double Spared => spared;

        /// <summary>Who stands within reach of his weapon, friend or foe; once in four steps.</summary>
        void Mates(Fighter f, double dt)
        {
            spared = spareTo > spared ? Math.Min(spareTo, spared + dt * 4) : Math.Max(spareTo, spared - dt * (atk > .4 ? 7 : 3)); spareTo = 0; heftedNow = false; if (f == null || dead || !Fit(f)) { mateCount = 0; return; }
            if (!sought) Shaft(); if (ahead < .45) { mateCount = 0; return; } if (mateTick < 0) mateTick = (int)(born * 5) & 3; if (++mateTick % 4 != 0) return; mateCount = f.Beside(mates, (ahead + .55) * Math.Max(.2, Model.Scale));
        }

        /// <summary>Is a shaft held so clear of them all? grip and d in the body's space; the margin is what it must stay away.</summary>
        bool Free(Fighter f, Vec grip, Vec d, in Axes b, double length, double margin)
        {
            double size = Math.Max(.2, Model.Scale), s = Sin(f.Face), c = Math.Cos(f.Face); var root = Place(body); var from = b.Out(grip) + root; var way = b.Out(d);
            for (int i = 0; i < mateCount; i++)
            {
                var o = mates[i]; if (o == null || o.Dead) continue; double dx = o.X - f.X, dz = o.Z - f.Z, x = (dx * c - dz * s) / size, z = (dx * s + dz * c) / size, foot = (o.Y - f.Y) / size, top = foot + Fighter.HeadH(o) * 1.12 / size, wide = (Math.Min(.155 * Fighter.HeadH(o), o.R * .6) + margin) / size; if (x * x + z * z < wide * wide * .5) continue; // they are jammed into each other: no way out
                for (int k = 2; k <= 6; k++) { var p = from + way * (length * k / 6); double ax = p.X - x, az = p.Z - z; if (p.Y > foot + .25 && p.Y < top && ax * ax + az * az < wide * wide) return false; }
            }
            return true;
        }

        /// <summary>The way the shaft points, lifted as far as his friends need; a blow that has begun goes its way.</summary>
        Vec Lift(Fighter f, Vec grip, Vec d)
        {
            if (f == null || mateCount == 0 && spared <= 0) return d; var b = Axes.Of(body); var up = b.In(new Vec(.16, 1, .12).Unit); double need = 0;
            if (mateCount > 0 && atk <= .4 && special <= 0) { while (need < 1 && !Free(f, grip, (d * (1 - need) + up * need).Unit, b, ahead, .05)) need += .2; spareTo = Math.Min(1, need); }
            if (spared <= 0) return d; double e = Ease(spared); return Past(grip, (d * (1 - e) + up * e).Unit, ahead, brow + .04);
        }
    }
}
