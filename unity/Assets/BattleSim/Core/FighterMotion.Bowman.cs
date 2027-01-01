using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>The archer on horseback: he turns at the waist to the foe, takes an arrow from the quiver, lays it on the string, draws and lets go.</summary>
    public sealed partial class FighterMotion
    {
        const double UpperArm = .27, LowerArm = .27, Brace = .15; // Brace: from the grip to the string at rest
        double bowAim, bowTurn;

        void Bowman(Fighter f, double dt)
        {
            double cd = f?.Cd ?? 0, CD = f?.Def.Cooldown ?? 1, to = 0, rel = 0, far = .5; bool still = f != null && (f.IceT > 0 || f.StoneT > 0 || f.SleepT > 0);
            if (f?.Target != null && !f.Target.Dead)
            {
                double dx = f.Target.X - f.X, dz = f.Target.Z - f.Z, d = Math.Sqrt(dx * dx + dz * dz); far = Clamp(d / Math.Max(1, f.Def.Range));
                if (d < f.Def.Range + 3) { to = 1; rel = Math.Atan2(dx, dz) - f.Face; rel = Math.Atan2(Sin(rel), Math.Cos(rel)); }
            }
            if (!still) { bowAim = To(bowAim, to, dt, 7); bowTurn = To(bowTurn, Math.Max(-1.3, Math.Min(1.1, rel)), dt, 8); }
            double A = bowAim, gone = Clamp((CD - cd) / CD), twist = .95 * A, pitch = .1 + .24 * far, kick = atk > 0 ? Pulse(1 - atk) : 0;
            double S(double a, double b) => Ease(Clamp((gone - a) / (b - a)));
            double fetch = S(.08, .27) * (1 - S(.33, .5)), nocked = S(.33, .5), pull = S(.52, .86), flick = 1 - S(0, .22); // to the quiver, to the string, the draw; and the hand flying back after the shot
            rider.RY += (float)(bowTurn * A + twist + .06 * kick); rider.RX -= (float)(.1 * A * (.4 + .6 * pull) + .07 * kick); face.RY = (float)(-twist * .92 + look * .3 * (1 - A)); seat.RY = -rider.RY;

            // the way the arrow points, as his trunk sees it
            double yaw = -twist, up = pitch * A + .1 * kick; double[] d3 = { Math.Cos(up) * Sin(yaw), Sin(up), Math.Cos(up) * Math.Cos(yaw) };
            double sway = Sin(phase * 2) * .02 * m; double[] chin = { .03, .53, .25 }, held = new double[3], grasp = new double[3], atRest = { -.3, .27 + sway, .4 }, rein = { .13, .2 + sway, .36 }, quiver = { .3, .72, -.27 };
            for (int i = 0; i < 3; i++) { held[i] = (chin[i] + d3[i] * (Brace + .33)) * A + atRest[i] * (1 - A); }
            double lx = d3[0], ly = d3[1], lz = d3[2]; lance.X = (float)held[0]; lance.Y = (float)held[1]; lance.Z = (float)held[2]; lance.RX = (float)Math.Atan2(-ly, lz); lance.RY = (float)Math.Asin(Clamp(lx, -1, 1)); lance.RZ = (float)(.75 * (1 - A) + .12 * A);
            for (int i = 0; i < 3; i++)
            {
                double onString = held[i] - d3[i] * (Brace + .33 * pull), shot = chin[i] - d3[i] * .1 + (i == 0 ? .1 : 0), hand = onString * nocked + (quiver[i] * fetch + shot * flick * (1 - fetch)) * (1 - nocked), rest = Math.Max(0, 1 - nocked - (1 - nocked) * (fetch + flick * (1 - fetch)));
                grasp[i] = (hand + (onString * .5 + quiver[i] * .5) * rest) * A + rein[i] * (1 - A);
            }
            if (fetch > 0) grasp[0] += .16 * Sin(fetch * Math.PI) * A; // round the shoulder, not through it
            Reach(reachL, foreL, -1, held, -.5, -.9, -.2); Reach(reachR, foreR, 1, grasp, 1, -.45 + .5 * pull * A, -.5);

            // the string goes with his fingers, the arrow with the string
            bool has = f == null ? false : A > .6 && gone > .4 && atk <= .55; if (atk > 0 && grip > .3 && !has) { grip = 0; hum = 0; } if (gone < .2 && grip > .3) { grip = 0; hum = 0; }
            hum += dt; grip = To(grip, has ? 1 : 0, dt, 14); nock.Off = !has; double buzz = hum < .5 ? Math.Exp(-hum * 11) * Sin(hum * 95) * .06 : 0, x = 0, y = 0, z = -Brace;
            if (grip > .001) { double[] ex = Bow(1, 0, 0), ey = Bow(0, 1, 0), ez = Bow(0, 0, 1); double Along(double[] e) => (grasp[0] - held[0]) * e[0] + (grasp[1] - held[1]) * e[1] + (grasp[2] - held[2]) * e[2]; x = Clamp(Along(ex), -.12, .12); y = Clamp(Along(ey), -.12, .12); z = Clamp(Along(ez), -Brace - .42, -Brace); }
            cord.X = (float)(x * grip); cord.Y = (float)(y * grip); cord.Z = (float)(-Brace + (z + Brace) * grip + buzz); nock.RX = (float)Math.Atan2(cord.Y, -cord.Z); nock.RY = (float)Math.Atan2(-cord.X, -cord.Z); Limbs(-Brace - cord.Z);
        }

        static readonly HashSet<string> Marksmen = new HashSet<string> { "archer", "ranger", "hawkeye", "darter" };
        double low; int knee = -1, astride; // how far he is down on one knee; whether he is one who shoots so; how wide he stands

        /// <summary>In a line of bowmen some go down on one knee to shoot and the others stand each in his own way, or the line looks as if it had been copied. He gets up to walk and when a foe comes close.</summary>
        void Kneel(Fighter f, double dt)
        {
            if (!Marksmen.Contains(k) || wolf || soles[0] == null) return; if (knee < 0) { uint lot = unchecked((uint)rnd.Next() * 2654435761u); lot = unchecked((lot ^ lot >> 15) * 2246822519u); lot ^= lot >> 13; knee = lot % 100 < 42 ? 1 : 0; astride = (int)(lot / 100 % 3); } // neighbours are made with numbers next to one another: well shaken, or they all do the same
            var t = f?.Target; bool far = t != null && !t.Dead && Battle.Sq(t.X - f.X, t.Z - f.Z) > 20;
            low = To(low, knee == 1 && far && aim > .6 && m < .12 && !dead && Fit(f) ? 1 : 0, dt, m > .2 ? 9 : 4.5); double wide = aim * (1 - m) * (1 - low) * (.05 + .1 * astride);
            legL.RX -= (float)(1.1 * wide); legR.RX += (float)(1.0 * wide); kneeR.RX += (float)(.2 * wide);
            if (low < .005) return; double thigh = Math.Abs(kneeL.Y), a = Math.Acos(Clamp((thigh + .07 + soles[0][0]) / thigh, -.2, .95)), q = Ease(low);
            legL.RX = Toward(legL.RX, -a - body.RX, q); kneeL.RX = Toward(kneeL.RX, a, q); legR.RX = Toward(legR.RX, .12 - body.RX, q); kneeR.RX = Toward(kneeR.RX, 1.6, q); legL.RZ = Toward(legL.RZ, 0, q); legR.RZ = Toward(legR.RZ, .1, q);
        }

        /// <summary>A way in the space of the bow, as the trunk sees it.</summary>
        double[] Bow(double x, double y, double z) { Carry(lance, ref x, ref y, ref z); return new[] { x - lance.X, y - lance.Y, z - lance.Z }; }

        /// <summary>Thrown off his horse: the one hand keeps the bow, the other lies flung aside.</summary>
        void Slack(double e)
        {
            nock.Off = true; lance.X = -.38f; Reach(reachL, foreL, -1, new double[] { lance.X, lance.Y, lance.Z }, -1, -.4, 0); Reach(reachR, foreR, 1, new[] { .4 + .26 * e, .3 + .35 * e, .22 - .2 * e }, .2, -1, -.2);
        }

        /// <summary>An arm of two bones laid from the shoulder to a point; the elbow bends towards (px, py, pz).</summary>
        void Reach(Pose upper, Pose lower, int side, double[] to, double px, double py, double pz)
        {
            double sx = .25 * side, sy = .5, sz = 0, x = to[0] - sx, y = to[1] - sy, z = to[2] - sz, d = Math.Sqrt(x * x + y * y + z * z), most = (UpperArm + LowerArm) * .998, l = Math.Max(.08, d); x /= l; y /= l; z /= l;
            if (d > most) { double over = d - most; sx += x * over; sy += y * over; sz += z * over; d = most; } // the shoulder goes a little after the hand
            d = Math.Max(.08, d); double cos = Clamp((UpperArm * UpperArm + d * d - LowerArm * LowerArm) / (2 * UpperArm * d), -1, 1), sin = Math.Sqrt(1 - cos * cos), dot = px * x + py * y + pz * z; px -= dot * x; py -= dot * y; pz -= dot * z; double n = Math.Sqrt(px * px + py * py + pz * pz) + 1e-9;
            double ex = sx + UpperArm * (cos * x + sin * px / n), ey = sy + UpperArm * (cos * y + sin * py / n), ez = sz + UpperArm * (cos * z + sin * pz / n);
            Lie(upper, sx, sy, sz, ex, ey, ez); Lie(lower, ex, ey, ez, sx + x * d, sy + y * d, sz + z * d);
        }

        /// <summary>A bone that hangs down in the model, laid from one point to another.</summary>
        static void Lie(Pose p, double ax, double ay, double az, double bx, double by, double bz)
        {
            double x = bx - ax, y = by - ay, z = bz - az, l = Math.Sqrt(x * x + y * y + z * z) + 1e-9; p.X = (float)ax; p.Y = (float)ay; p.Z = (float)az; p.RZ = (float)Math.Asin(Clamp(x / l, -1, 1)); p.RX = (float)Math.Atan2(-z, -y); p.RY = 0;
        }
    }
}
