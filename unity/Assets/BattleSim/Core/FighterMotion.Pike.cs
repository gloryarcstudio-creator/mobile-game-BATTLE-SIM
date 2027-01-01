using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- a long shaft in both hands: the spearman, the crystal and the sea guard, the imp with his fork ---- */

        static bool Pikes(string k) => k == "spear" || k == "spire" || k == "triton" || k == "imp" || k == "bamboo";
        bool sought; Vec along, inHand; double ahead, lowered, choke = -1, rise, twoHands, pushed; // the shaft in the wrist's own space: its way, the point of it nearest to the hand, how far the tip is from there; how far it is levelled; how far it is drawn back through the hands
        /// <summary>How far before his own feet the tip of the shaft is, and how high, in the model's measure; NaN for those who have none.</summary>
        public double TipAhead { get; private set; } = double.NaN;
        public double TipHigh { get; private set; }

        /// <summary>Finds the shaft in the mesh: from its farthest point through the hand.</summary>
        void Shaft()
        {
            sought = true; int w = Model.Find("wristR"), a = Model.Find("armR"); if (w < 0 || a < 0) return;
            var m = Model.Fine; var b = Model.Bones[a]; double c = Math.Cos(b.Rot[0]), s = Sin(b.Rot[0]), hy = b.Pos[1] - .55 * c, hz = b.Pos[2] - .55 * s, hx = b.Pos[0]; Vec tip = default, butt = default;
            Vec At(int i) { double y = m.Pos[i * 3 + 1] - hy, z = m.Pos[i * 3 + 2] - hz; return new Vec(m.Pos[i * 3] - hx, y * c + z * s, -y * s + z * c); }
            for (int i = 0; i < m.Count; i++) if (m.Bone0[i] == w) { var p = At(i); if (p.Length > tip.Length) tip = p; }
            double far = 0; for (int i = 0; i < m.Count; i++) if (m.Bone0[i] == w) { var p = At(i); double l = (p - tip).Length; if (l > far) { far = l; butt = p; } }
            if (far < .5) return; tip = new Vec(0, tip.Y, tip.Z); butt = new Vec(0, butt.Y, butt.Z); along = (tip - butt) * (1 / far); ahead = Vec.Dot(tip, along); inHand = tip - along * ahead;
        }

        /// <summary>How he stands with it: the left shoulder and foot before, the body into the thrust.</summary>
        void PikeStance(double z)
        {
            pushed = z; double q = .25 + .75 * lowered; body.RY += (float)((.5 - .34 * z + .12 * wind) * q); body.RX += (float)(.16 * z - .07 * wind); body.Z += (float)(.2 * z - .06 * wind);
            double set = lowered * (1 - m); legL.RX -= (float)(.2 * set + .25 * z); kneeL.RX += (float)(.22 * set + .2 * z); legR.RX += (float)(.16 * set + .2 * z); kneeR.RX += (float)(.12 * set);
        }

        /// <summary>Both hands on the shaft. Far from a foe it is carried aslant; before him it is levelled at his chest, and drawn back through the hands as far as he is near: it never goes through him.</summary>
        void Pike(Fighter f, double dt)
        {
            if (!sought) Shaft(); if (ahead < .8) return;
            double size = Math.Max(.2, Model.Scale), room = 9, aimed = 0, near = 0; var t = f?.Target;
            if (t != null && !t.Dead && t.Team != f.Team)
            {
                double dx = t.X - f.X, dz = t.Z - f.Z, s = Sin(f.Face), c = Math.Cos(f.Face), fore = dx * s + dz * c, side = Math.Abs(dx * c - dz * s), gap = Math.Sqrt(dx * dx + dz * dz) - f.R - t.R;
                near = gap < f.Def.Range + 2.6 ? 1 : 0; if (fore > 0 && side < t.R + .5) { room = (fore - t.R * .62) / size; aimed = Clamp(Math.Atan2(t.Y + Fighter.HeadH(t) * .66 - f.Y - .95 * size, Math.Max(.6, fore)), -.45, .6); }
            }
            bool want = f == null || !joyful && Fit(f) && f.FearT <= 0 && f.Daze <= 0 && f.Arc == null && !(f.GrabT > 0); twoHands = f == null ? 1 : To(twoHands, want ? 1 : 0, dt, 10);
            lowered = f == null ? 0 : To(lowered, near, dt, 7); rise = To(rise, aimed, dt, 8); double q = Ease(twoHands) * (k == "triton" && special > 0 ? 1 - Sin(Math.Min(1, special) * Math.PI) : 1), z = pushed;
            double beat = Sin(phase * 2) * m * .03 + Sin(idle * 1.7) * .012, hx = .25 - .05 * lowered, hy = .84 + .05 * lowered + beat + .06 * z, hz = .06 - .1 * lowered + .36 * z - .13 * wind * (1 - z);
            double reach = room - hz + .16 * z, slide = Clamp(ahead - reach, ahead * .26, ahead - .5); if (choke < 0 || f == null) choke = slide; else choke = To(choke, slide, dt, slide > choke ? 30 : 9);
            double close = Clamp((choke - ahead * .5) / (ahead * .3)), el = .98 * (1 - lowered) + (rise + .3 * close) * lowered + beat, ce = Math.Cos(el), se = Sin(el), inward = -.5 * (1 - lowered) - .04;
            TipAhead = hz + (ahead - choke) * ce; TipHigh = hy + (ahead - choke) * se; if (q < .01) return;
            var b = Axes.Of(body); var d = b.In(new Vec(inward, se, ce).Unit); var right = b.In(new Vec(hx, hy, hz) - Place(body)); double lead = Clamp(ahead - choke - .2, .16, .46);
            while (lead >= .2 && (right + d * lead - Place(armL)).Length > .548) lead -= .06;
            var e = Hand(armR, elbR, right, new Vec(.55, -1, -.5), q); Hand(armL, elbL, right + d * lead, new Vec(-.6, -1, .1), q);
            // the shaft in the forearm's space
            Vec way = e.In(d), flat = e.In(b.In(new Vec(1, 0, 0))).Across(way), own = new Vec(1, 0, 0).Across(along);
            var turn = new Axes(way, flat, Vec.Cross(way, flat)).Out(new Axes(new Vec(along.X, own.X, Vec.Cross(along, own).X), new Vec(along.Y, own.Y, Vec.Cross(along, own).Y), new Vec(along.Z, own.Z, Vec.Cross(along, own).Z)));
            Set(wriR, turn, q); var off = turn.Out(inHand + along * choke) * q; wriR.X -= (float)off.X; wriR.Y -= (float)off.Y; wriR.Z -= (float)off.Z;
        }
    }
}
