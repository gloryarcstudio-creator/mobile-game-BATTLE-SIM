using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- what he held flies out of his hands when he falls: the weapon, the bow, the shield ---- */

        /// <summary>A thing in a hand: how it lies there, and how it flies once it is let go.</summary>
        sealed class Loss
        {
            public int Side; public Pose Wrist, Arm, Elbow, Head; public bool None; // 1 the right hand, -1 the left one
            public Vec Mid, Along, Thin; public double Half, Rest, Tilt; // in the wrist's own space: its middle, its length, the way it is thinnest; half its length; how high its middle is when it lies; how far its thick head lifts that end
            public double T = -1, Long, Pitch, PitchTo, Yaw, YawTo, Roll, RollTo; public Vec At, By; // since when; how long it flies; how it lies in the air and at last; from where, how fast
        }
        Loss lostR, lostL, lostH, lostT;
        /// <summary>His weapon has left his hand; his shield, or his bow.</summary>
        public bool Dropped => lostR != null && lostR.T >= 0;
        public bool DroppedLeft => lostL != null && (lostL.T >= 0 || lostH.T >= 0);
        /// <summary>His hat or his helmet has come off.</summary>
        public bool DroppedHat => lostT != null && lostT.T >= 0;
        public double DropLowHat { get; private set; }
        /// <summary>How high the lower end of it is over the ground, in the model's measure.</summary>
        public double DropLow { get; private set; }
        public double DropLowLeft { get; private set; }

        /// <summary>A turn that lays the length of a thing along d and its thin side along o.</summary>
        static Axes Laid(Vec along, Vec own, Vec d, Vec o)
        {
            var third = Vec.Cross(along, own); return new Axes(d, o, Vec.Cross(d, o)).Out(new Axes(new Vec(along.X, own.X, third.X), new Vec(along.Y, own.Y, third.Y), new Vec(along.Z, own.Z, third.Z)));
        }
        Axes Laid(Vec d, Vec o) => Laid(along, new Vec(1, 0, 0).Across(along), d, o);

        Loss RightHand()
        {
            if (!sought && wriR != none) Shaft(); var g = new Loss { Side = 1, Wrist = wriR, Arm = armR, Elbow = elbR, None = wriR == none || bow != none || ahead < .45, Mid = inHand + along * (ahead * .5), Along = along, Thin = ahead > 0 ? new Vec(1, 0, 0).Across(along) : default, Half = ahead * .5, Rest = .045 };
            if (g.None) return g; // a club or a mace lies on its head and the end of its handle
            int w = Model.Find("wristR"); var m = Model.Fine; var b = Model.Bones[Model.Find("armR")]; var turn = Axes.Of(new Pose { RX = b.Rot[0], RY = b.Rot[1], RZ = b.Rot[2] }); var wrist = new Vec(b.Pos[0], b.Pos[1], b.Pos[2]) + turn.Y * -.55; double thick = 0;
            for (int i = 0; i < m.Count; i++) { int n = m.Bone0[i]; while (n > w) n = Model.Bones[n].Parent; if (n != w) continue; var v = turn.In(new Vec(m.Pos[i * 3], m.Pos[i * 3 + 1], m.Pos[i * 3 + 2]) - wrist) - inHand; if (Vec.Dot(v, along) > ahead * .5) thick = Math.Max(thick, Math.Abs(Vec.Dot(v, g.Thin))); }
            g.Tilt = Math.Asin(Clamp((thick - g.Rest) / (1.8 * g.Half), 0, .5)); return g;
        }

        /// <summary>What is in the left hand: measured once.</summary>
        Loss LeftHand()
        {
            var g = new Loss { Side = -1, Wrist = wriL, Arm = armL, Elbow = elbL, None = true }; int w = Model.Find("wristL"), a = Model.Find("armL"); if (w < 0 || a < 0 || wriL == none || !(bow != none || k == "shield" || k == "warden" || k == "skeleton" || k == "dancer" || k == "snaketooth" || k == "siren" || k == "huckster")) return g;
            var b = Model.Bones[a]; var turn = Axes.Of(new Pose { RX = b.Rot[0], RY = b.Rot[1], RZ = b.Rot[2] }); var wrist = new Vec(b.Pos[0], b.Pos[1], b.Pos[2]) + turn.Y * -.55; return Measure(g, w, turn, wrist);
        }

        /// <summary>The harp before her, the keg on his head: each on a bone of its own.</summary>
        Loss Harp() { string what = k == "bomber" ? "keg" : "harp"; int w = Model.Find(what); var on = w < 0 ? harp : Bones[w]; var g = new Loss { Side = 0, Wrist = on, None = true }; return w < 0 ? g : Measure(g, w, new Axes(new Vec(1, 0, 0), new Vec(0, 1, 0), new Vec(0, 0, 1)), new Vec(on.X, on.Y, on.Z)); }

        /// <summary>The hat on his head: a bone of its own, with hair beneath it.</summary>
        Loss Hat()
        {
            int w = Model.Find("hat"); var g = new Loss { Head = head, Wrist = w < 0 ? null : Bones[w], None = true }; if (w < 0) return g;
            Vec at = default; for (int i = w; i >= 0; i = Model.Bones[i].Parent) at += new Vec(Model.Bones[i].Pos[0], Model.Bones[i].Pos[1], Model.Bones[i].Pos[2]);
            Measure(g, w, new Axes(new Vec(1, 0, 0), new Vec(0, 1, 0), new Vec(0, 0, 1)), at); if (g.None) return g;
            if (g.Thin.Y < 0) g.Thin *= -1; var m = Model.Fine; double y0 = 9, y1 = -9; for (int i = 0; i < m.Count; i++) if (m.Bone0[i] == w) { double u = Vec.Dot(new Vec(m.Pos[i * 3], m.Pos[i * 3 + 1], m.Pos[i * 3 + 2]) - at - g.Mid, g.Thin); y0 = Math.Min(y0, u); y1 = Math.Max(y1, u); }
            g.Mid += g.Thin * ((y0 + y1) * .5); return g;
        }

        Loss Measure(Loss g, int w, Axes turn, Vec wrist)
        {
            var m = Model.Fine; bool Held(int n) { while (n > w) n = Model.Bones[n].Parent; return n == w; }
            Vec At(int i) => turn.In(new Vec(m.Pos[i * 3], m.Pos[i * 3 + 1], m.Pos[i * 3 + 2]) - wrist);
            Vec mid = default, tip = default; int many = 0; for (int i = 0; i < m.Count; i++) if (Held(m.Bone0[i])) { mid += At(i); many++; } if (many == 0) return g; mid *= 1.0 / many;
            double far = 0; for (int i = 0; i < m.Count; i++) if (Held(m.Bone0[i])) { var p = At(i) - mid; if (p.Length > far) { far = p.Length; tip = p; } } if (far < .15) return g;
            g.Along = tip.Unit; double best = 9; for (int e = 0; e < 12; e++)
            {   // the way it is thinnest, across its length
                double c = Math.Cos(e * Math.PI / 12), s = Sin(e * Math.PI / 12); Vec one = (Math.Abs(g.Along.X) < .8 ? new Vec(1, 0, 0) : new Vec(0, 1, 0)).Across(g.Along), way = one * c + Vec.Cross(g.Along, one) * s; double low = 9, high = -9; for (int i = 0; i < m.Count; i++) if (Held(m.Bone0[i])) { double u = Vec.Dot(At(i) - mid, way); low = Math.Min(low, u); high = Math.Max(high, u); }
                if (high - low < best) { best = high - low; g.Thin = way; }
            }
            double y0 = 9, y1 = -9; for (int i = 0; i < m.Count; i++) if (Held(m.Bone0[i])) { double u = Vec.Dot(At(i) - mid, g.Along); y0 = Math.Min(y0, u); y1 = Math.Max(y1, u); }
            g.Mid = mid + g.Along * ((y0 + y1) * .5); g.Half = (y1 - y0) * .5; g.Rest = Math.Max(.045, best * .5); g.None = false; return g;
        }

        void Drop(Fighter f, double dt)
        {
            if (rig != "human") return; if (lostR == null) { lostR = RightHand(); lostL = LeftHand(); lostH = Harp(); lostT = Hat(); }
            if (bow != none) nock.Off = true; // no arrow on the string any more
            if (k == "bomber") { int e = Model.Find("ember"); if (e >= 0) Bones[e].Off = true; } // the spark is out: this one will not go off
            if (!lostR.None) { double low = DropLow; Drop(f, dt, lostR, ref low); DropLow = low; } if (!lostL.None) { double low = DropLowLeft; Drop(f, dt, lostL, ref low); DropLowLeft = low; } if (!lostH.None) { double low = DropLowLeft; Drop(f, dt, lostH, ref low); DropLowLeft = low; } if (!lostT.None) { double low = DropLowHat; Drop(f, dt, lostT, ref low); DropLowHat = low; }
        }

        /// <summary>It tumbles once in the air, strikes the ground, jumps a little and lies flat beside him.</summary>
        void Drop(Fighter f, double dt, Loss g, ref double low)
        {
            if (g.T < -1.5) return; const double G = 9.8;
            var r = Axes.Of(root); var b = r.Out(Axes.Of(body)); var fore = b; var elbow = Place(root) + r.Out(Place(body)); if (g.Arm != null) { var u = b.Out(Axes.Of(g.Arm)); fore = u.Out(Axes.Of(g.Elbow)); elbow += b.Out(Place(g.Arm)) + u.Y * -.27; } else if (g.Head != null) { fore = b.Out(Axes.Of(g.Head)); elbow += b.Out(Place(g.Head)); } double size = Math.Max(.2, Model.Scale), over = f.Y / size; // he himself may be in the air
            if (g.T < 0)
            {
                double h = Sin(born * 78.233 + k.Length * 3.7 + k[0] + (g.Side < 0 ? 5.1 : g.Head != null ? 2.9 : 0)) * 43758.5453, h2; h -= Math.Floor(h); h2 = h * 97 - Math.Floor(h * 97);
                if (h < .25 && k != "bomber" || f.InPit || f.Inside != null || f.WaterHere > 0 || f.MireHere > 0 || f.LavaHere || f.Def.Has("fly")) { g.T = -2; return; }
                var w = fore.Out(Axes.Of(g.Wrist)); g.At = elbow + fore.Out(Place(g.Wrist)) + w.Out(g.Mid) + new Vec(0, over, 0); Vec d = w.Out(g.Along), o = w.Out(g.Thin);
                g.By = new Vec((.7 + .9 * h2) * (g.Side != 0 ? g.Side : h2 < .5 ? -1 : 1), 1.6 + 1.5 * h, fallBack < 0 ? .5 * h2 : -.5 * h2); g.Long = (g.By.Y + Math.Sqrt(g.By.Y * g.By.Y + 2 * G * Math.Max(0, g.At.Y - g.Rest))) / G;
                double lx = (g.At.X + g.By.X * g.Long) * size, lz = (g.At.Z + g.By.Z * g.Long) * size, s = Sin(f.Face), c = Math.Cos(f.Face); if (!Battle.Map.OnGround(f.X + lx * c + lz * s, f.Z - lx * s + lz * c)) { g.T = -2; return; } // not over the edge
                g.Pitch = Math.Asin(Clamp(d.Y, -1, 1)); g.Yaw = Math.Atan2(d.X, d.Z); g.PitchTo = g.Pitch > 0 ? Math.PI : -Math.PI; g.PitchTo -= g.Tilt; if (h2 < .35) g.PitchTo = g.Tilt; g.YawTo = g.Yaw + (h - .5) * 1.6;
                Vec side = new Vec(Math.Cos(g.Yaw), 0, -Sin(g.Yaw)), up = Vec.Cross(d, side); g.Roll = Math.Atan2(Vec.Dot(o, up), Vec.Dot(o, side)); g.RollTo = g.Roll >= 0 ? Math.PI / 2 : -Math.PI / 2; if (g.Head != null && g.Thin.Y > .7) g.RollTo = Math.Abs(g.PitchTo) > 1 ? -Math.PI / 2 : Math.PI / 2; g.T = 0; // a hat comes down on its brim
            }
            g.T += dt; double q = Math.Min(1, g.T / g.Long), t = q * g.Long, hop = Clamp((g.T - g.Long) / .22), pitch = g.Pitch + (g.PitchTo - g.Pitch) * q + .12 * Sin(hop * Math.PI), yaw = g.Yaw + (g.YawTo - g.Yaw) * (q + .15 * Ease(hop)), roll = g.Roll + (g.RollTo - g.Roll) * Ease(q);
            double cp = Math.Cos(pitch), sp = Sin(pitch); Vec dir = new Vec(cp * Sin(yaw), sp, cp * Math.Cos(yaw)), wide = new Vec(Math.Cos(yaw), 0, -Sin(yaw)), flat = wide * Math.Cos(roll) + Vec.Cross(dir, wide) * Sin(roll);
            var at = g.At + new Vec(g.By.X, 0, g.By.Z) * (t + .07 * Ease(hop)); double y = g.At.Y + g.By.Y * t - G * t * t / 2 + .06 * Sin(hop * Math.PI); y = Math.Max(y, g.Rest + g.Half * Math.Abs(sp)); at = new Vec(at.X, y - over, at.Z); low = y - g.Half * Math.Abs(sp);
            var lie = Laid(g.Along, g.Thin, dir, flat); Set(g.Wrist, fore.In(lie), 1); var p = fore.In(at - lie.Out(g.Mid) - elbow); g.Wrist.X = (float)p.X; g.Wrist.Y = (float)p.Y; g.Wrist.Z = (float)p.Z;
        }
    }
}
