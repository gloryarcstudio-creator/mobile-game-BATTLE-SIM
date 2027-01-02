using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- hats in the air: a winner takes his hat by the brim, throws it up, looks after it, catches it and puts it on again ---- */

        const double Took = .38, Threw = .66, Catches = 1.52, Donned = 1.92, Tosses = 2.9; // the beats of one throw
        int hatAt = -2; double tossFrom; bool doffs; // not all at once; he does not throw it but bows with it in his hand
        /// <summary>How high his hat flies over his head, in the model's measure; 0 while he wears it.</summary>
        public double HatUp { get; private set; }

        /// <summary>He has a hat that comes off and a hand free to take it.</summary>
        bool Hatless()
        {
            if (hatAt == -2) hatAt = rig == "human" ? Model.Find("hat") : -1; return hatAt >= 0 && armL != none && k != "shield" && k != "banner" && k != "drummer" && k != "lumber" && k != "lender";
        }

        /// <summary>About two of three throw it.</summary>
        bool Throws(Fighter f)
        {
            if (!Hatless()) return false; doffs = k == "huckster" || k == "gardener"; if (doffs) return true;
            double h = Sin(born * 41.37 + k.Length * 5.1 + k[0]) * 43758.5453; h -= Math.Floor(h); return h < .67;
        }

        /// <summary>Where the brim is taken, on his head; and where the hand lets it go, in the body's space.</summary>
        Vec Brimmed(int side) => new Vec(side * .3, .36, .1);
        static Vec High(int side) => new Vec(side * .36, 1.84, .2);
        /// <summary>Where a polite one holds his hat as he bows.</summary>
        static Vec Aside(int side) => new Vec(side * .66, 1.2, .3);
        bool OnRight => bow != none || k == "huckster"; // the other hand is full
        const double Bares = .85, Covering = 1.75, Hatted = 2.2;

        /// <summary>The trunk, the knees, the head and the throwing hand, t since he began.</summary>
        void Toss(double t)
        {
            if (doffs) { Doff(t); return; } double u = t % Tosses; bool right = OnRight; int side = right ? 1 : -1; Pose arm = right ? armR : armL, elb = right ? elbR : elbL, other = right ? armL : armR, otherE = right ? elbL : elbR;
            double dip = u > Took - .1 && u < Threw ? Sin((u - Took + .1) / (Threw - Took + .1) * Math.PI) : 0, up = u > Threw - .08 && u < Threw + .3 ? Sin((u - Threw + .08) / .38 * Math.PI) : 0, get = u > Catches && u < Catches + .25 ? Sin((u - Catches) / .25 * Math.PI) : 0, after = Ease((u - Threw) / .2) * (1 - Ease((u - Catches + .05) / .2)), on = u > Donned ? Sin(Clamp((u - Donned) / (Tosses - Donned)) * Math.PI) : 0;
            Knees(.9 * dip + .5 * get + .3 * on * Math.Abs(Sin(t * 9))); root.Y += (float)(.14 * up); body.RX = (float)(.1 * dip - .12 * after); head.RX = (float)(-.5 * after); legL.RZ -= .09f; legR.RZ += .09f;
            Arm(other, otherE, -.45 - 1.9 * on, 1.1 - .7 * on); other.RZ = (float)(-side * (.35 + .1 * on)); body.RZ = (float)(.05 * Sin(t * 9) * on);
            Vec brim = Place(head) + Brimmed(side), high = High(side), low = high + new Vec(side * .06, -.38, .06), to = u < Took ? brim : u < Threw ? brim + (high - brim) * Ease((u - Took) / (Threw - Took)) : u < Catches ? high + (low - high) * Sin((u - Threw) / (Catches - Threw) * Math.PI) : brim + (high - brim) * (1 - Ease((u - Catches) / (Donned - Catches)));
            double held = Ease(u / (Took - .05)) * (1 - Ease((u - Donned) / .3)); Arm(arm, elb, -.3, .5); arm.RZ = (float)(side * .25); Hand(arm, elb, to, new Vec(side, -.5, -.2), held);
        }

        /// <summary>He takes his hat off, bows low with it held aside, and puts it on again.</summary>
        void Doff(double t)
        {
            double u = t % Tosses; bool right = OnRight; int side = right ? 1 : -1; Pose arm = right ? armR : armL, elb = right ? elbR : elbL, other = right ? armL : armR, otherE = right ? elbL : elbR;
            double bow = Ease((u - .7) / .35) * (1 - Ease((u - 1.5) / .35)), q = Ease((u - Took) / (Bares - Took)) * (1 - Ease((u - Covering) / (Hatted - Covering))), held = Ease(u / (Took - .05)) * (1 - Ease((u - Hatted) / .3));
            body.RX = (float)(.62 * bow); head.RX = (float)(.12 * bow - .15 * held * (1 - bow)); legL.RX = (float)(-.25 * bow); kneeR.RX = (float)(.25 * bow); Arm(other, otherE, -.35 - .3 * bow, .9 + .5 * bow); other.RZ = (float)(-side * (.15 - .4 * bow));
            Vec brim = Place(head) + Brimmed(side); Arm(arm, elb, -.3, .5); arm.RZ = (float)(side * .25); Hand(arm, elb, Over(brim, Aside(side), q), new Vec(side * .4, -1, -.2), held);
        }

        /// <summary>The hat in the hand of one who bows.</summary>
        void Doffed(double u)
        {
            if (u <= Took || u >= Hatted) return; int side = OnRight ? 1 : -1; double q = Ease((u - Took) / (Bares - Took)) * (1 - Ease((u - Covering) / (Hatted - Covering))), a = -side * 1.1 * Tips(q), c = Math.Cos(a), s = Sin(a);
            Carried(q, Aside(side), new Axes(new Vec(c, s, 0), new Vec(-s, c, 0), new Vec(0, 0, 1)), Math.Min(u - Took, Hatted - u) / .1); Bared = q;
        }

        /// <summary>The way of the hand from the brim to there: up first, so that the hat clears his head.</summary>
        static Vec Over(Vec brim, Vec there, double q) => brim + (there - brim) * q + new Vec(0, .26, .05) * Sin(q * Math.PI);
        static double Tips(double q) => Ease((q - .3) / .7);

        /// <summary>The hat held by its brim, q of the way from his head to there, turned so.</summary>
        void Carried(double q, Vec there, in Axes lie, double free)
        {
            int side = OnRight ? 1 : -1; var p = Bones[hatAt]; var h = Axes.Of(head); free = Clamp(free); Vec worn = Place(p), own = Place(head) + h.Out(worn), brim = Place(head) + Brimmed(side), at = Over(brim, there, q) + lie.Out(worn - Brimmed(side));
            at = own + (at - own) * free; Set(p, h.In(lie), free); var to = h.In(at - Place(head)); p.X = (float)to.X; p.Y = (float)to.Y; p.Z = (float)to.Z;
        }

        /* while he waits: he takes it off and fans himself with it */
        const double Fans = 4.6, Cooled = 3.35, Back = 3.95;
        static double Off(double t) => Ease((t - .42) / .5) * (1 - Ease((t - Cooled) / (Back - Cooled)));
        Vec Before(int side, double t) => new Vec(side * (k == "gardener" ? .8 : .66), 1.24 + .02 * Sin(t * 13), .4 + .07 * Sin(t * 13));
        void Fan(double t)
        {
            bool right = OnRight; int side = right ? 1 : -1; Pose arm = right ? armR : armL, elb = right ? elbR : elbL; double q = Off(t), held = Ease(t / .36) * (1 - Ease((t - Back) / .3));
            head.RX = (float)(-.2 * q); head.RZ = (float)(side * -.08 * q); head.RY = (float)(side * .12 * q); Vec brim = Place(head) + Brimmed(side); Arm(arm, elb, -.3, .5); arm.RZ = (float)(side * .25); Hand(arm, elb, Over(brim, Before(side, t), q), new Vec(side * .6, -1, 0), held);
        }
        void Fanned(double t)
        {
            if (t <= .42 || t >= Back) return; int side = OnRight ? 1 : -1; double q = Off(t), a = (1.15 + .32 * Sin(t * 13 + .6)) * Tips(q), c = Math.Cos(a), s = Sin(a); Carried(q, Before(side, t), new Axes(new Vec(1, 0, 0), new Vec(0, c, s), new Vec(0, -s, c)), Math.Min(t - .42, Back - t) / .1); Bared = q;
        }

        /// <summary>How far he has his hat off, to bow or to fan himself: 0 to 1.</summary>
        public double Bared { get; private set; }

        /// <summary>The hat itself, once the head is where it will be: in the hand, in the air, on the head.</summary>
        void Tossed(double dt, bool waits = false)
        {
            HatUp = Bared = 0; if (!Hatless()) return; var p = Bones[hatAt]; float x = p.X, y = p.Y, z = p.Z, rx = p.RX, ry = p.RY, rz = p.RZ; Airborne(waits); double off = Math.Abs(p.X - x) + Math.Abs(p.Y - y) + Math.Abs(p.Z - z);
            if (off > .001) { hatX = p.X - x; hatY = p.Y - y; hatZ = p.Z - z; hatRX = Near(p.RX - rx); hatRY = Near(p.RY - ry); hatRZ = Near(p.RZ - rz); hatOn = 1; return; }
            if (hatOn <= 0) return; hatOn = Math.Max(0, hatOn - dt / .22); double l = Ease(hatOn); p.X += (float)(hatX * l); p.Y += (float)(hatY * l); p.Z += (float)(hatZ * l); p.RX += (float)(hatRX * l); p.RY += (float)(hatRY * l); p.RZ += (float)(hatRZ * l); // called away: he claps it on again
        }
        double hatX, hatY, hatZ, hatRX, hatRY, hatRZ, hatOn;

        void Airborne(bool waits)
        {
            if (waits && restT >= 0 && habit == Fidget.Fan) { Fanned(restT); return; } if (!joyful || joy != Joy.Toss || glad < 1 || hatAt < 0) return; double u = Math.Max(0, cheerT - tossFrom) % Tosses; if (doffs) { Doffed(u); return; } if (u <= Took || u >= Donned) return;
            int side = OnRight ? 1 : -1; var p = Bones[hatAt]; var h = Axes.Of(head); Vec worn = Place(p), own = Place(head) + h.Out(worn), brim = Place(head) + Brimmed(side), high = High(side), off = worn - Brimmed(side); const double long_ = Catches - Threw;
            double a = u - Threw, fly = a > 0 && u < Catches ? 4.9 * a * (long_ - a) : 0, q = u < Threw ? Ease((u - Took) / (Threw - Took)) : u < Catches ? 1 : 1 - Ease((u - Catches) / (Donned - Catches)), flip = a <= 0 ? 0 : u < Catches ? a / long_ : 1;
            var at = brim + (high - brim) * q + off + new Vec(0, fly, 0); double free = Math.Min(1, Math.Min((u - Took) / .1, (Donned - u) / .1)); at = own + (at - own) * free; HatUp = at.Y - own.Y;
            double s = Sin(-flip * Math.PI * 2), c = Math.Cos(flip * Math.PI * 2); var lie = new Axes(new Vec(1, 0, 0), new Vec(0, c, s), new Vec(0, -s, c)); Set(p, h.In(lie), free); var to = h.In(at - Place(head)); p.X = (float)to.X; p.Y = (float)to.Y; p.Z = (float)to.Z;
        }
    }
}
