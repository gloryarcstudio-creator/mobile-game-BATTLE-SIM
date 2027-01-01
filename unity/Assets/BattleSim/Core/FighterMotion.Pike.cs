using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- a long shaft in both hands: the spearman, the crystal and the sea guard, the imp with his fork ---- */

        static bool Pikes(string k) => k == "spear" || k == "spire" || k == "triton" || k == "imp" || k == "bamboo";
        double[] along, inHand; double ahead, lowered, choke = -1, rise, twoHands, pushed; // the shaft in the wrist's own space: its way, the point of it nearest to the hand, how far the tip is from there; how far it is levelled; how far it is drawn back through the hands
        /// <summary>How far before his own feet the tip of the shaft is, and how high, in the model's measure; NaN for those who have none.</summary>
        public double TipAhead { get; private set; } = double.NaN;
        public double TipHigh { get; private set; }

        /// <summary>Finds the shaft in the mesh: from its farthest point through the hand.</summary>
        void Shaft()
        {
            int w = Model.Find("wristR"), a = Model.Find("armR"); along = new double[3]; inHand = new double[3]; if (w < 0 || a < 0) return;
            var m = Model.Fine; var b = Model.Bones[a]; double c = Math.Cos(b.Rot[0]), s = Sin(b.Rot[0]), hy = b.Pos[1] - .55 * c, hz = b.Pos[2] - .55 * s, hx = b.Pos[0], far = 0; double[] tip = new double[3], butt = new double[3];
            double[] At(int i) { double x = m.Pos[i * 3] - hx, y = m.Pos[i * 3 + 1] - hy, z = m.Pos[i * 3 + 2] - hz; return new[] { x, y * c + z * s, -y * s + z * c }; }
            for (int i = 0; i < m.Count; i++) if (m.Bone0[i] == w) { var p = At(i); double l = p[0] * p[0] + p[1] * p[1] + p[2] * p[2]; if (l > far) { far = l; tip = p; } }
            far = 0; for (int i = 0; i < m.Count; i++) if (m.Bone0[i] == w) { var p = At(i); double x = p[0] - tip[0], y = p[1] - tip[1], z = p[2] - tip[2], l = x * x + y * y + z * z; if (l > far) { far = l; butt = p; } }
            far = Math.Sqrt(far); if (far < .5) return; tip[0] = butt[0] = 0; for (int i = 0; i < 3; i++) along[i] = (tip[i] - butt[i]) / far;
            ahead = Dot(tip, along); for (int i = 0; i < 3; i++) inHand[i] = tip[i] - along[i] * ahead;
        }

        static double Dot(double[] a, double[] b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
        static double[] Cross(double[] a, double[] b) => new[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };
        static double[] Unit(double x, double y, double z) { double l = Math.Sqrt(x * x + y * y + z * z) + 1e-9; return new[] { x / l, y / l, z / l }; }
        static double[] Cut(double[] v, double[] n) { double d = Dot(v, n); return Unit(v[0] - d * n[0], v[1] - d * n[1], v[2] - d * n[2]); }
        /// <summary>The three axes of a turn, as columns: x, y, z.</summary>
        static double[][] Axes(Pose p) { double[] A(double x, double y, double z) { Turn(p.RX, p.RY, p.RZ, out float qx, out float qy, out float qz, out float qw); double tx = 2 * (qy * z - qz * y), ty = 2 * (qz * x - qx * z), tz = 2 * (qx * y - qy * x); return new[] { x + qw * tx + qy * tz - qz * ty, y + qw * ty + qz * tx - qx * tz, z + qw * tz + qx * ty - qy * tx }; } return new[] { A(1, 0, 0), A(0, 1, 0), A(0, 0, 1) }; }
        static double[] Into(double[][] a, double[] v) => new[] { Dot(a[0], v), Dot(a[1], v), Dot(a[2], v) };
        /// <summary>A bone turned so that its axes lie there, by share.</summary>
        static void Set(Pose p, double[] x, double[] y, double[] z, double share)
        {
            double ry = Math.Asin(Clamp(z[0], -1, 1)), rx = Math.Atan2(-z[1], z[2]), rz = Math.Atan2(-y[0], x[0]); p.RX += (float)(Round(rx - p.RX) * share); p.RY += (float)(Round(ry - p.RY) * share); p.RZ += (float)(Round(rz - p.RZ) * share);
        }

        /// <summary>A hand brought to a point of the body's space, the elbow towards pole. Gives the axes of the forearm.</summary>
        static double[][] Hand(Pose upper, Pose lower, double[] to, double[] pole, double share)
        {
            const double a = .27, b = .28; double x = to[0] - upper.X, y = to[1] - upper.Y, z = to[2] - upper.Z, l = Math.Sqrt(x * x + y * y + z * z), d = Clamp(l, .1, (a + b) * .995); var way = Unit(x, y, z);
            if (l > d) { double o = (l - d) * share; upper.X += (float)(way[0] * o); upper.Y += (float)(way[1] * o); upper.Z += (float)(way[2] * o); } // the shoulder goes a little after the hand
            double cos = Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1), sin = Math.Sqrt(1 - cos * cos); var side = Cut(pole, way);
            double[] up = new double[3], low = new double[3]; for (int i = 0; i < 3; i++) { up[i] = cos * way[i] + sin * side[i]; low[i] = (way[i] * d - up[i] * a) / b; }
            var uz = Cut(low, up); var uy = new[] { -up[0], -up[1], -up[2] }; var ux = Cross(uy, uz); Set(upper, ux, uy, uz, share);
            double bend = Math.Acos(Clamp(Dot(low, up), -1, 1)); lower.RX += (float)((-bend - lower.RX) * share); lower.RY *= (float)(1 - share); lower.RZ *= (float)(1 - share);
            var ly = new[] { -low[0], -low[1], -low[2] }; return new[] { ux, ly, Cross(ux, ly) };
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
            if (along == null) Shaft(); if (ahead < .8) return;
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
            var b = Axes(body); double[] In(double x, double y, double zz) => Into(b, new[] { x - body.X, y - body.Y, zz - body.Z });
            var d = Into(b, Unit(inward, se, ce)); var right = In(hx, hy, hz); double lead = Clamp(ahead - choke - .2, .16, .46); double[] left;
            for (; ; lead -= .06) { left = new[] { right[0] + d[0] * lead, right[1] + d[1] * lead, right[2] + d[2] * lead }; double x = left[0] - armL.X, y = left[1] - armL.Y, w = left[2] - armL.Z; if (lead < .2 || x * x + y * y + w * w < .3) break; }
            var e = Hand(armR, elbR, right, new[] { .55, -1, -.5 }, q); Hand(armL, elbL, left, new[] { -.6, -1, .1 }, q);
            // the shaft in the forearm's space
            var way = Into(e, d); var flat = Cut(Into(e, Into(b, new double[] { 1, 0, 0 })), way); var own = Cut(new double[] { 1, 0, 0 }, along); double[] up = Cross(way, flat), mine = Cross(along, own), X = new double[3], Y = new double[3], Z = new double[3];
            for (int i = 0; i < 3; i++) { X[i] = way[i] * along[0] + flat[i] * own[0] + up[i] * mine[0]; Y[i] = way[i] * along[1] + flat[i] * own[1] + up[i] * mine[1]; Z[i] = way[i] * along[2] + flat[i] * own[2] + up[i] * mine[2]; }
            Set(wriR, X, Y, Z, q); double gx = inHand[0] + along[0] * choke, gy = inHand[1] + along[1] * choke, gz = inHand[2] + along[2] * choke;
            wriR.X -= (float)((X[0] * gx + Y[0] * gy + Z[0] * gz) * q); wriR.Y -= (float)((X[1] * gx + Y[1] * gy + Z[1] * gz) * q); wriR.Z -= (float)((X[2] * gx + Y[2] * gy + Z[2] * gz) * q);
        }
    }
}
