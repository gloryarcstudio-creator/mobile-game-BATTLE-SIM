using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- a weapon goes round his own head, not through it ---- */

        double brow = -1, ribs = 1; // how wide his head is, with the helmet and the hair

        void Skull()
        {
            int n = Model.Find("headB"), hat = Model.Find("hat"); var m = Model.Fine; brow = .2; if (n < 0) return; double foot = Model.Bones[n].Pos[1] + Model.Bones[Math.Max(0, Model.Bones[n].Parent)].Pos[1];
            for (int i = 0; i < m.Count; i++) if (m.Bone0[i] == n || hat >= 0 && m.Bone0[i] == hat) { double y = m.Pos[i * 3 + 1] - foot; if (y > .08 && y < .5) brow = Math.Max(brow, Math.Min(Math.Abs(m.Pos[i * 3]), Math.Abs(m.Pos[i * 3 + 2]) + .1)); } brow = Math.Min(brow, .36);
        }

        /// <summary>The way a shaft held at grip may point, in the body's space: the way it does, or as far beside it as his head needs.</summary>
        Vec Clear(Vec grip, Vec d)
        {
            if (brow < 0) Skull(); double s = Vec.Dot(Place(head) + Axes.Of(head).Y * .31 - grip, d); return Floor(grip, Past(grip, d, ahead, brow + .04 + .6 * broadHead * Clamp((s - ahead * .5) / (ahead * .35))));
        }

        /// <summary>Nor does its point go into the ground: a blow stops on it.</summary>
        Vec Floor(Vec grip, Vec d)
        {
            var b = Axes.Of(body); var o = b.Out(d); double floor = (.02 + Math.Min(.4, broadHead * .9) - Place(body).Y - b.Out(grip).Y) / ahead; if (floor > -.05 || o.Y >= floor) return d;
            double flat = Math.Sqrt(o.X * o.X + o.Z * o.Z), k = Math.Sqrt(Math.Max(0, 1 - floor * floor)) / Math.Max(flat, .02); return b.In(new Vec(o.X * k, floor, o.Z * k + (flat < .02 ? .3 : 0)).Unit);
        }

        /// <summary>The same for a shaft of any length that must stay so far from the middle of his head.</summary>
        Vec Past(Vec grip, Vec d, double length, double need)
        {
            var c = Place(head) + Axes.Of(head).Y * .31; double s = Clamp(Vec.Dot(c - grip, d), 0, length), w = Clamp((s - .06) / .18); if (w <= 0) return d;
            var off = grip + d * s - c; double l = off.Length; if (l >= need) return d;
            var n = (off + new Vec(.6 * (need - l), 0, 0)).Unit; return (d + ((c + n * need - grip).Unit - d) * w).Unit; // he brings it past on the side of the hand that holds it
        }

        /// <summary>Axes turned the shortest way that brings a to b.</summary>
        static Axes Veer(in Axes q, Vec a, Vec b)
        {
            var w = Vec.Cross(a, b); double k = 1 / (1 + Math.Max(-.98, Vec.Dot(a, b))); Vec On(Vec v) { var u = Vec.Cross(w, v); return v + u + Vec.Cross(w, u) * k; } return new Axes(On(q.X), On(q.Y), On(q.Z));
        }

        /// <summary>An elbow that would be inside his ribs swings out to the side; the hand and what it holds stay where they are.</summary>
        void Ribs(Pose upper, Pose lower, double side)
        {
            if (chest < 0) Girth(); var u = Axes.Of(upper); var elbow = Place(upper) + u.Y * -.27; double x = elbow.X / (waist + .03), z = elbow.Z / (bulk + .02), deep = (1 - Math.Sqrt(x * x + z * z)) * Clamp((upper.Y - .02 - elbow.Y) / .1) * ribs; if (deep < .001) return;
            var fore = u.Out(Axes.Of(lower)); var hand = elbow + fore.Y * -.28; bool right = side > 0 && wriR != none; var held = right ? fore.Out(Axes.Of(wriR)) : default; var pole = elbow - (Place(upper) + hand) * .5 + new Vec(side * .6 * deep, 0, 0); double share = Clamp(deep * 8) * Clamp((.54 - (hand - Place(upper)).Length) / .05); if (share <= 0) return; /* a straight arm has no elbow to turn */
            Hand(upper, lower, hand, pole, share); if (right) Set(wriR, Axes.Of(upper).Out(Axes.Of(lower)).In(held), 1);
        }

        void Clear(Fighter f)
        {
            if (wriR == none) return; if (!sought) Shaft(); if (ahead < .45) return;
            var upper = Axes.Of(armR); var fore = upper.Out(Axes.Of(elbR)); var all = fore.Out(Axes.Of(wriR)); var grip = Place(armR) + upper.Y * -.27 + fore.Out(Place(wriR)); var d = all.Out(along).Unit; var to = Clear(grip, d); if (!heftedNow) to = Lift(f, grip, to);
            if (Vec.Dot(d, to) > .99999) return; Set(wriR, fore.In(Veer(all, d, to)), 1);
        }
    }
}
