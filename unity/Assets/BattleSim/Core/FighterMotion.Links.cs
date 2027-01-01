using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- a weight on a chain in the right hand: the plague doctor's censer, the winchman's hook ---- */

        Pose link0, link1, drum; double linkA, linkB, faced, reeled; Vec knot, bob, knotWas, bobWas, grasp; bool hangs;
        /// <summary>Where the weight hangs from the hand, in the model's measure: to his right, up, ahead.</summary>
        public double BobX => bob.X - grasp.X;
        public double BobY => bob.Y - grasp.Y;
        public double BobZ => bob.Z - grasp.Z;
        /// <summary>How high it is over the ground.</summary>
        public double BobHigh => bob.Y;

        /// <summary>Two weights on one chain: they fall, are held by the chain, stay behind when he starts or turns, fly round with a blow, keep off his body and lie on the ground when he falls.</summary>
        void Links(Fighter f, double dt)
        {
            if (link0 == null)
            {
                Pose P(string n) { int i = Model.Find(n); return i < 0 ? none : Bones[i]; }
                link0 = P("link0"); link1 = P("link1"); drum = P("drum"); if (link0 == none) return; linkA = -Model.Bones[Model.Find("link1")].Pos[1]; linkB = k == "winch" ? .29 : .24;
            }
            if (link0 == none) return;
            var b = Axes.Of(root).Out(Axes.Of(body)); var u = b.Out(Axes.Of(armR)); var fore = u.Out(Axes.Of(elbR)); var hand = fore.Out(Axes.Of(wriR)); var at = Place(root) + Axes.Of(root).Out(Place(body)) + b.Out(Place(armR)) + u.Y * -.27 + fore.Out(Place(wriR));
            double size = Math.Max(.2, Model.Scale), floor = f == null ? .05 : f.InPit || !dead && f.Y < 0 ? -9 : -f.Y / size + .05, turned = f == null ? 0 : Math.IEEERemainder(f.Face - faced, Math.PI * 2), gx = 0, gz = 0;
            if (f != null)
            {   // what he himself has moved and turned: the weight stays where it was
                double dx = f.X - hungX, dz = f.Z - hungZ, c = Math.Cos(f.Face), s = Sin(f.Face); gx = -(dx * c - dz * s) / size; gz = -(dx * s + dz * c) / size; hungX = f.X; hungZ = f.Z; faced = f.Face;
                if (!fought || gx * gx + gz * gz > .5) { gx = gz = turned = 0; fought = true; }
            }
            if (!hangs || (at - grasp).Length > 1.2) { hangs = true; grasp = at; knot = knotWas = at + new Vec(0, -linkA, 0); bob = bobWas = knot + new Vec(0, -linkB, 0); gx = gz = turned = 0; }
            bool stiff = f != null && (f.IceT > 0 || f.StoneT > 0);
            if (stiff) { var d = at - grasp; knot += d; bob += d; knotWas = knot; bobWas = bob; grasp = at; }
            else
            {
                if (turned != 0 || gx != 0 || gz != 0) { double c = Math.Cos(-turned), s = Sin(-turned); Vec Back(Vec p) => new Vec(p.X * c + p.Z * s + gx * .55, p.Y, -p.X * s + p.Z * c + gz * .55); knot = Back(knot); knotWas = Back(knotWas); bob = Back(bob); bobWas = Back(bobWas); } // the air and the chain take him along by half
                int n = Math.Max(1, (int)Math.Ceiling(dt * 120)); double h = dt / n, keep = Math.Exp(-h * (dead ? 5 : f == null ? 6 : 2.6)); var from = grasp; var pull = new Vec(galeX * 7 + .35 * Sin(idle * 1.7), -14, galeZ * 7 + .4 * Sin(idle * 1.3 + 1));
                for (int i = 1; i <= n && dt > 1e-6; i++)
                {
                    grasp = from + (at - from) * ((double)i / n); var a = knot + Slow(knot - knotWas, 5 * h) * keep + pull * (h * h); var e = bob + Slow(bob - bobWas, 6.5 * h) * keep + pull * (h * h); knotWas = knot; bobWas = bob;
                    for (int j = 0; j < 4; j++) { a = Off(a, floor, .1); e = Off(e, floor + .03, .16); a = grasp + (a - grasp).Unit * linkA; var d = e - a; double l = d.Length; var fix = d * ((l - linkB) / (l + 1e-9)); a += fix * .2; e -= fix * .8; }
                    a = grasp + (a - grasp).Unit * linkA; e = a + (e - a).Unit * linkB; knot = a; bob = e;
                }
            }
            var first = Hanging(hand, grasp - knot, ref sideA, out var turn); Set(link0, first, 1); var second = Hanging(turn, knot - bob, ref sideB, out _); Set(link1, second, 1);
            if (drum != none) { bool pulls = special > 0 && !dead; link0.Off = link1.Off = pulls && special > .15; /* it is out with the friend he saves */ reeled += dt * (pulls ? 14 : 0); drum.RX = (float)(reeled % (Math.PI * 2)); }
        }
        static Vec Slow(Vec v, double most) { double l = v.Length; return l > most ? v * (most / l) : v; }
        double hungX, hungZ, carries = 1; bool fought; Vec sideA = new Vec(1, 0, 0), sideB = new Vec(1, 0, 0);

        /// <summary>The winchman is short: he carries his hook with a bent arm, clear of the grass.</summary>
        void Carried(double dt) { if (k != "winch") return; carries = To(carries, atk > 0 || special > 0 || wind > .1 ? 0 : 1, dt, 9); armR.RX -= (float)(.1 * carries); elbR.RX -= (float)(.85 * carries); }

        /// <summary>Kept over the ground and out of his body and legs.</summary>
        static Vec Off(Vec p, double floor, double r)
        {
            if (p.Y > .1 && p.Y < 1.35) { double wide = .24 + r, l = Math.Sqrt(p.X * p.X + p.Z * p.Z); if (l < wide) { double w = wide / (l + 1e-9); p = l < .02 ? new Vec(wide, p.Y, p.Z) : new Vec(p.X * w, p.Y, p.Z * w); } }
            return p.Y < floor ? new Vec(p.X, floor, p.Z) : p;
        }

        /// <summary>A link that hangs along up, as it lies in the space of what holds it. It does not spin about itself: its side goes on from where it was, and comes back to his own side by and by.</summary>
        static Axes Hanging(Axes holder, Vec up, ref Vec side, out Axes world)
        {
            up = up.Unit; side = (side + new Vec(.06, 0, 0)).Across(up); world = new Axes(side, up, Vec.Cross(side, up)); return holder.In(world);
        }
    }
}
