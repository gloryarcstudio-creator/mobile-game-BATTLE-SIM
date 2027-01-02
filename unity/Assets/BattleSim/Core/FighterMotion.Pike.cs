using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- a long shaft in both hands: the spearman, the crystal and the sea guard, the imp with his fork ---- */

        static bool Pikes(string k) => k == "spear" || k == "spire" || k == "triton" || k == "imp" || k == "bamboo";
        bool sought; Vec along, inHand; double behind, broadHead, ahead, lowered, choke = -1, rise, twoHands, pushed; // the shaft in the wrist's own space: its way, the point of it nearest to the hand, how far the tip is from there; how far it is levelled; how far it is drawn back through the hands
        /// <summary>How far before his own feet the tip of the shaft is, and how high, in the model's measure; NaN for those who have none.</summary>
        public double TipAhead { get; private set; } = double.NaN;
        public double TipHigh { get; private set; }

        /// <summary>Finds the shaft in the mesh: from its farthest point through the hand.</summary>
        void Shaft()
        {
            sought = true; int w = Model.Find("wristR"), a = Model.Find("armR"); if (w < 0 || a < 0) return;
            var m = Model.Fine; var b = Model.Bones[a]; double c = Math.Cos(b.Rot[0]), s = Sin(b.Rot[0]), hy = b.Pos[1] - .55 * c, hz = b.Pos[2] - .55 * s, hx = b.Pos[0]; Vec tip = default, butt = default;
            Vec At(int i) { double y = m.Pos[i * 3 + 1] - hy, z = m.Pos[i * 3 + 2] - hz; return new Vec(m.Pos[i * 3] - hx, y * c + z * s, -y * s + z * c); }
            bool own = false; for (int i = 0; i < m.Count && !own; i++) own = m.Bone0[i] == w; // else what he holds hangs on a bone of its own there
            bool Held(int n) { if (own) return n == w; while (n > w) n = Model.Bones[n].Parent; return n == w; }
            for (int i = 0; i < m.Count; i++) if (Held(m.Bone0[i])) { var p = At(i); if (p.Length > tip.Length) tip = p; }
            double far = 0; for (int i = 0; i < m.Count; i++) if (Held(m.Bone0[i])) { var p = At(i); double l = (p - tip).Length; if (l > far) { far = l; butt = p; } }
            if (far < .5) return; if (own) { tip = new Vec(0, tip.Y, tip.Z); butt = new Vec(0, butt.Y, butt.Z); }
            else
            {   // a staff with a wide head: through the middle of its foot and the middle of its head
                Vec low = default, high = default; int n0 = 0, n1 = 0; for (int i = 0; i < m.Count; i++) if (Held(m.Bone0[i])) { var p = At(i); double l = (p - butt).Length; if (l < .09) { low += p; n0++; } else if (l > far * .8) { high += p; n1++; } }
                butt = low * (1.0 / n0); tip = butt + (high * (1.0 / n1) - butt).Unit * far;
            }
            along = (tip - butt) * (1 / (tip - butt).Length); ahead = Vec.Dot(tip, along); behind = -9; for (int i = 0; i < m.Count; i++) if (Held(m.Bone0[i])) behind = Math.Max(behind, -Vec.Dot(At(i), along));
            for (int i = 0; i < m.Count; i++) if (Held(m.Bone0[i])) { var v = At(i) - butt; double l = Vec.Dot(v, along); if (l > far * .6) broadHead = Math.Max(broadHead, (v - along * l).Length); } inHand = tip - along * ahead;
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
            if (chest < 0) Girth(); double beat = Sin(phase * 2) * m * .03 + Sin(idle * 1.7) * .012, hx = .25 - .05 * lowered,  hy = .84 + .05 * lowered + beat + .06 * z, hz = .06 - .1 * lowered + .36 * z - .13 * wind * (1 - z);
            { double side = (.1 * (1 - m) + .58 * lowered * (1 - .35 * m)) * q; body.RY += (float)side; head.RY -= (float)(side * .9); } // side on to the foe, the left shoulder ahead: so the left hand gets to the shaft
            var b = Axes.Of(body); var right = b.In(new Vec(hx, hy, hz) - Place(body)); { double x = right.X / (waist + .05), y = right.Z / (bulk + .05), e2 = Math.Sqrt(x * x + y * y); if (e2 < 1) { right = new Vec(right.X / (e2 + 1e-6), right.Y, right.Z / (e2 + 1e-6)); var o = b.Out(right) + Place(body); hx = o.X; hz = o.Z; } } // beside the trunk, not in it
            double reach = room - hz + .16 * z, slide = Clamp(ahead - reach, ahead * .26, ahead - .5); if (choke < 0 || f == null) choke = slide; else choke = To(choke, slide, dt, slide > choke ? 30 : 9);
            double close = Clamp((choke - ahead * .5) / (ahead * .3)), el = .98 * (1 - lowered) + (rise + .3 * close) * lowered + beat, inward = -.5 * (1 - lowered) - .04;
            if (mateCount > 0 && atk <= .4 && special <= 0) { double up = 0; while (up < 1 && !Free(f, right, b.In(new Vec(inward, Sin(el + 1.1 * up), Math.Cos(el + 1.1 * up)).Unit), b, ahead - choke, .05)) up += .2; spareTo = Math.Min(1, up); } // over the shoulders of those before him
            el = Math.Min(1.45, el + 1.1 * Ease(spared)); double ce = Math.Cos(el), se = Sin(el);
            TipAhead = hz + (ahead - choke) * ce; TipHigh = hy + (ahead - choke) * se; if (q < .01) return;
            var d = b.In(new Vec(inward, se, ce).Unit); double lead = Clamp(ahead - choke - .2, .16, .46);
            while (lead >= .2 && (right + d * lead - Place(armL)).Length > .548) lead -= .06;
            var e = Hand(armR, elbR, right, new Vec(.55, -1, -.5), q); Hand(armL, elbL, right + d * lead, new Vec(-.6, -1, .1), q); clutch = Math.Max(clutch, q);
            // the shaft in the forearm's space
            Vec way = e.In(d), flat = e.In(b.In(new Vec(1, 0, 0))).Across(way);
            var turn = Laid(way, flat);
            Set(wriR, turn, q); var off = turn.Out(inHand + along * choke) * q; wriR.X -= (float)off.X; wriR.Y -= (float)off.Y; wriR.Z -= (float)off.Z;
        }
    }
}
