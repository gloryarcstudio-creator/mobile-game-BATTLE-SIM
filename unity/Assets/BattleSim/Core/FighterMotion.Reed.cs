using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the blowpipe: carried in the right hand, lifted to the mouth with both when a foe is in reach ---- */

        double lifted, carried = 1, pipeLow;
        /// <summary>How far the end of the blowpipe is before his feet, in the model's measure, and 0 to 1 how far it is at his mouth.</summary>
        public double PipeAhead { get; private set; } = double.NaN;
        public double PipeUp => lifted;

        /// <summary>On the march it lies level in the hand. Before a foe it goes to the mouth; if he is at arm's length it is turned down to his belly, for it would go through his head.</summary>
        void Pipe(Fighter f, double dt, double z)
        {
            if (!sought) Shaft(); PipeAhead = double.NaN; if (ahead < .5) return; double size = Math.Max(.2, Model.Scale), room = 9, high = 1, gap = 9, lng = ahead + behind; var t = f?.Target; bool fit = f == null || !joyful && Fit(f) && f.FearT <= 0 && f.Daze <= 0 && f.Arc == null && !(f.GrabT > 0);
            if (t != null && !t.Dead) { double dx = t.X - f.X, dz = t.Z - f.Z, l = Math.Sqrt(dx * dx + dz * dz); gap = l - f.R - t.R; room = (l - t.R * .7) / size; high = Fighter.HeadH(t) * .55 / size; }
            lifted = f == null ? 0 : To(lifted, fit && gap < f.Def.Range + .8 ? 1 : 0, dt, 9); carried = f == null ? 1 : To(carried, fit ? 1 : 0, dt, 9); double q = Ease(lifted), c = Math.Max(q, Ease(carried));
            var b = Axes.Of(body); var h = Axes.Of(head); var mouth = Place(head) + h.Out(new Vec(0, .2, .35)); double free = Math.Max(.35 * lng, room - .35); pipeLow = To(pipeLow, free < lng ? Math.Acos(free / lng) * (mouth.Y > high ? 1 : -.6) : 0, dt, 10);
            if (q > .01)
            {
                double low = pipeLow - .07 * z + .03 * Sin(idle * 1.9); head.RX += (float)(low * .45 * q); h = Axes.Of(head); mouth = Place(head) + h.Out(new Vec(0, .2, .35)); var d = h.Out(new Vec(0, -Sin(low * .55), Math.Cos(low * .55)));
                Hand(armR, elbR, mouth + d * .05, new Vec(.7, -1, 0), q); Hand(armL, elbL, mouth + d * .17, new Vec(-.7, -1, 0), q);
                Hold(d, q); if (q > .99) PipeAhead = b.Out(mouth + d * lng).Z + body.Z;
            }
            else if (c > .01) Hold(b.In(new Vec(-.06, .3 + .05 * Sin(phase * 2) * m, 1).Unit), 0);

            void Hold(Vec d, double up)
            {
                var fore = Axes.Of(armR).Out(Axes.Of(elbR)); if (up > 0 && up < 1) d = (b.In(new Vec(-.06, .3, 1).Unit) * (1 - up) + d * up).Unit; var way = fore.In(d); var turn = Laid(way, fore.In(new Vec(1, 0, 0)).Across(way));
                Set(wriR, turn, c); var off = turn.Out(inHand - along * ((behind - .05) * up)) * c; wriR.X -= (float)off.X; wriR.Y -= (float)off.Y; wriR.Z -= (float)off.Z;
            }
        }
    }
}
