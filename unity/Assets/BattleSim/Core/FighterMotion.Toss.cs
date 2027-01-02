using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- hats in the air: a winner takes his hat by the brim, throws it up, looks after it, catches it and puts it on again ---- */

        const double Took = .38, Threw = .66, Catches = 1.52, Donned = 1.92, Tosses = 2.9; // the beats of one throw
        int hatAt = -2; double tossFrom; // not all at once
        /// <summary>How high his hat flies over his head, in the model's measure; 0 while he wears it.</summary>
        public double HatUp { get; private set; }

        /// <summary>He has a hat that comes off and a hand free to throw it. About two of three do.</summary>
        bool Throws(Fighter f)
        {
            if (hatAt == -2) hatAt = rig == "human" ? Model.Find("hat") : -1; if (hatAt < 0 || armL == none || k == "shield" || k == "banner" || k == "drummer" || k == "lumber") return false;
            double h = Sin(born * 41.37 + k.Length * 5.1 + k[0]) * 43758.5453; h -= Math.Floor(h); return h < .67;
        }

        /// <summary>Where the brim is taken, on his head; and where the hand lets it go, in the body's space.</summary>
        Vec Brimmed(int side) => new Vec(side * .3, .36, .1);
        static Vec High(int side) => new Vec(side * .36, 1.84, .2);

        /// <summary>The trunk, the knees, the head and the throwing hand, t since he began.</summary>
        void Toss(double t)
        {
            double u = t % Tosses; bool right = bow != none; int side = right ? 1 : -1; Pose arm = right ? armR : armL, elb = right ? elbR : elbL, other = right ? armL : armR, otherE = right ? elbL : elbR;
            double dip = u > Took - .1 && u < Threw ? Sin((u - Took + .1) / (Threw - Took + .1) * Math.PI) : 0, up = u > Threw - .08 && u < Threw + .3 ? Sin((u - Threw + .08) / .38 * Math.PI) : 0, get = u > Catches && u < Catches + .25 ? Sin((u - Catches) / .25 * Math.PI) : 0, after = Ease((u - Threw) / .2) * (1 - Ease((u - Catches + .05) / .2)), on = u > Donned ? Sin(Clamp((u - Donned) / (Tosses - Donned)) * Math.PI) : 0;
            Knees(.9 * dip + .5 * get + .3 * on * Math.Abs(Sin(t * 9))); root.Y += (float)(.14 * up); body.RX = (float)(.1 * dip - .12 * after); head.RX = (float)(-.5 * after); legL.RZ -= .09f; legR.RZ += .09f;
            Arm(other, otherE, -.45 - 1.9 * on, 1.1 - .7 * on); other.RZ = (float)(-side * (.35 + .1 * on)); body.RZ = (float)(.05 * Sin(t * 9) * on);
            Vec brim = Place(head) + Brimmed(side), high = High(side), low = high + new Vec(side * .06, -.38, .06), to = u < Took ? brim : u < Threw ? brim + (high - brim) * Ease((u - Took) / (Threw - Took)) : u < Catches ? high + (low - high) * Sin((u - Threw) / (Catches - Threw) * Math.PI) : brim + (high - brim) * (1 - Ease((u - Catches) / (Donned - Catches)));
            double held = Ease(u / (Took - .05)) * (1 - Ease((u - Donned) / .3)); Arm(arm, elb, -.3, .5); arm.RZ = (float)(side * .25); Hand(arm, elb, to, new Vec(side, -.5, -.2), held);
        }

        /// <summary>The hat itself, once the head is where it will be: in the hand, in the air, on the head.</summary>
        void Tossed()
        {
            HatUp = 0; if (!joyful || joy != Joy.Toss || glad < 1 || hatAt < 0) return; double u = Math.Max(0, cheerT - tossFrom) % Tosses; if (u <= Took || u >= Donned) return;
            bool right = bow != none; int side = right ? 1 : -1; var p = Bones[hatAt]; var h = Axes.Of(head); Vec worn = Place(p), own = Place(head) + h.Out(worn), brim = Place(head) + Brimmed(side), high = High(side), off = worn - Brimmed(side); const double long_ = Catches - Threw;
            double a = u - Threw, fly = a > 0 && u < Catches ? 4.9 * a * (long_ - a) : 0, q = u < Threw ? Ease((u - Took) / (Threw - Took)) : u < Catches ? 1 : 1 - Ease((u - Catches) / (Donned - Catches)), flip = a <= 0 ? 0 : u < Catches ? a / long_ : 1;
            var at = brim + (high - brim) * q + off + new Vec(0, fly, 0); double free = Math.Min(1, Math.Min((u - Took) / .1, (Donned - u) / .1)); at = own + (at - own) * free; HatUp = at.Y - own.Y;
            double s = Sin(-flip * Math.PI * 2), c = Math.Cos(flip * Math.PI * 2); var lie = new Axes(new Vec(1, 0, 0), new Vec(0, c, s), new Vec(0, -s, c)); Set(p, h.In(lie), free); var to = h.In(at - Place(head)); p.X = (float)to.X; p.Y = (float)to.Y; p.Z = (float)to.Z;
        }
    }
}
