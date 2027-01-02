using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>Every folk has its own way to walk and to stand: goblins scurry bent double, dwarves waddle, the dead drag a foot, clockwork moves by ticks.</summary>
    public sealed partial class FighterMotion
    {
        sealed class Manner
        {
            public double Pace = 1, Reach = 1, Knee = 1, Bob = 1; // steps for a metre, how far the legs swing, how high the knees, how much he bounces
            public double Rock, Hunch, Crouch, Spread, Hang; // from side to side at a walk; bent forward; knees bent; elbows out; hands held forward
            public double Sway, SwayRate = 1, Wobble, Nod, Loll; // moving where he stands; a soft body; the head with the steps; the head hanging aside
            public double Heft = 1, Loose, Skip; // how much of himself he puts into a blow; how far it carries him after it; how high he jumps for it
            public bool Tick, Limp, Quick; // by jerks; dragging a foot; looking about sharply
        }

        static readonly Dictionary<string, Manner> Manners = new Dictionary<string, Manner>
        {
            ["orc"] = new Manner { Pace = .95, Reach = 1.05, Rock = .05, Hunch = .15, Crouch = .3, Spread = .2, Hang = .15, Heft = 1.25 },
            ["demon"] = new Manner { Hunch = .1, Crouch = .3, Spread = .16, Sway = .02, SwayRate = 1.7, Nod = .04 },
            ["elf"] = new Manner { Reach = 1.08, Knee = .9, Bob = 1.15, Hunch = -.05, Heft = .85 },
            ["undead"] = new Manner { Pace = .9, Reach = .85, Knee = .6, Hunch = .16, Hang = .45, Loll = .2, Sway = .03, SwayRate = .8, Limp = true, Loose = 1 },
            ["dwarf"] = new Manner { Pace = 1.2, Reach = .8, Rock = .085, Spread = .14, Heft = 1.2 },
            ["lizard"] = new Manner { Pace = 1.05, Reach = 1.1, Hunch = .16, Crouch = .5, Spread = .1, Hang = .2, Quick = true },
            ["sea"] = new Manner { Sway = .035, SwayRate = 1.6, Rock = .04 },
            ["sky"] = new Manner { Bob = 1.3, Reach = 1.05, Hunch = -.03, Quick = true },
            ["goblin"] = new Manner { Pace = 1.3, Reach = .85, Knee = 1.15, Bob = 1.25, Hunch = .22, Crouch = .5, Spread = .16, Nod = .07, Quick = true, Skip = .1 },
            ["insect"] = new Manner { Pace = 1.2, Reach = .9, Hunch = .1, Crouch = .3, Quick = true },
            ["shroom"] = new Manner { Pace = 1.15, Reach = .8, Rock = .09, Wobble = .035, Sway = .02, Loose = .4 },
            ["ice"] = new Manner { Knee = .7, Reach = .95, Bob = .8, Hunch = -.02 },
            ["sand"] = new Manner { Pace = .9, Reach = 1.12, Bob = .7, Hunch = .07, Sway = .02 },
            ["wild"] = new Manner { Reach = 1.1, Hunch = .22, Crouch = .45, Spread = .18, Hang = .3, Sway = .015, SwayRate = 1.8, Heft = 1.15 },
            ["drake"] = new Manner { Pace = .95, Hunch = -.06, Rock = .06, Spread = .2 },
            ["star"] = new Manner { Pace = .9, Knee = .7, Bob = .5, Hunch = -.05, Sway = .02, SwayRate = .7 },
            ["gear"] = new Manner { Knee = .75, Hunch = -.02, Tick = true, Heft = .8 },
            ["flora"] = new Manner { Sway = .05, SwayRate = .9, Rock = .05, Bob = 1.1, Loose = .4 },
            ["gem"] = new Manner { Pace = .92, Reach = .95, Knee = .65, Rock = .045, Hunch = -.03 },
            ["fae"] = new Manner { Pace = 1.15, Reach = .8, Bob = 1.7, Hunch = .04, Sway = .025, SwayRate = 1.5, Skip = .1 },
            ["jelly"] = new Manner { Wobble = .07, Bob = 1.3, Sway = .02, Loose = .5 },
            ["paper"] = new Manner { Bob = 1.35, Reach = .9, Sway = .035, SwayRate = 2.1, Rock = .03, Heft = .85, Skip = .06 },
            ["candy"] = new Manner { Wobble = .045, Bob = 1.8, Knee = 1.25, Pace = .95, Skip = .14, Loose = .4 }
        };
        static readonly HashSet<string> Apart = new HashSet<string> { "siren", "ghost", "genie", "skater", "boa", "turtle", "walker", "whirl", "gustlash", "zarnica", "cloudmaid", "storm" }; // they float, glide or creep in their own way
        static readonly HashSet<string> Afloat = new HashSet<string> { "siren", "ghost", "genie", "boa" }; // no feet to stand on
        static readonly Manner Plain = new Manner();

        Manner way; double each = 1, lean; // each: no two of a folk step quite alike
        string race;
        /// <summary>The folk he belongs to; a figure in a battle learns it from its fighter.</summary>
        public string Race
        {
            get => race;
            set { race = value; way = value == null || rig != "human" || Apart.Contains(k) || !Manners.TryGetValue(value, out var w) ? Plain : w; each = .95 + rnd.NextDouble() * .1; lean = (rnd.NextDouble() - .5) * .05; }
        }

        /// <summary>A clock's hand: the same way round, but by jerks.</summary>
        static double Ticked(double x, double step) { double q = x / step, n = Math.Floor(q); return (n + Ease((q - n) * 2.2)) * step; }

        /// <summary>His folk's way of holding himself, laid over the pose; what the hands hold keeps its place in the world.</summary>
        void Hold(double s, bool spin)
        {
            if (rig != "human" || k == "were" && wolf || spin) return;
            double still = 1 - m, calm = 1 - .45 * guard, h = (way.Hunch + lean) * (1 - .3 * m), sw = way.Sway * still * calm * Sin(idle * 1.9 * way.SwayRate) + way.Rock * m * Math.Cos(phase);
            if (way.Limp) { h += m * .07 * Math.Max(0, s); sw += m * .06 * s; head.RZ += (float)(way.Loll * (.75 + .25 * Sin(idle * .8))); head.RX += .06f; }
            if (way.Tick) { sw += .02 * still * calm * Math.Sign(Sin(idle * 2.4)) * Ease(Math.Abs(Sin(idle * 2.4)) * 4); }
            body.RX += (float)h; body.RZ += (float)sw; Footed(h, sw);
            if (k != "hammer") { armL.RX -= (float)h; armR.RX -= (float)h; }
            if (way.Crouch > 0) Knees(way.Crouch * (1 - .5 * m) * .6);
            if (way.Nod > 0) head.RX += (float)(way.Nod * m * Sin(phase * 2));
            if (way.Wobble > 0) { double w = way.Wobble * (m * Sin(phase * 2 + .8) + still * .35 * Sin(idle * 3)); body.SX *= (float)(1 - .6 * w); body.SZ *= (float)(1 - .6 * w); body.SY *= (float)(1 + w); }
        }

        /* ---- the feet and the ground ---- */

        readonly double[][] soles = new double[2][]; // for each foot, in its shin's space: how deep the sole lies, where the heel and the toe are, how far aside

        void FindSoles()
        {
            var fine = Model.Fine; int b = Model.Find("body");
            for (int e = 0; e < 2; e++)
            {
                int l = Model.Find(e == 0 ? "legL" : "legR"), n = Model.Find(e == 0 ? "kneeL" : "kneeR"), g = Model.Find(e == 0 ? "footL" : "footR"); if (b < 0 || l < 0 || n < 0) continue;
                double[] o = new double[3]; for (int a = 0; a < 3; a++) o[a] = Model.Bones[b].Pos[a] + Model.Bones[l].Pos[a] + Model.Bones[n].Pos[a];
                double low = 9, heel = 9, toe = -9, side = 0; int many = 0;
                for (int i = 0; i < fine.Count; i++) if ((fine.Bone0[i] == n || fine.Bone0[i] == g)) low = Math.Min(low, fine.Pos[i * 3 + 1]);
                for (int i = 0; i < fine.Count; i++) if ((fine.Bone0[i] == n || fine.Bone0[i] == g) && fine.Pos[i * 3 + 1] < low + .04) { heel = Math.Min(heel, fine.Pos[i * 3 + 2]); toe = Math.Max(toe, fine.Pos[i * 3 + 2]); side += fine.Pos[i * 3]; many++; }
                if (many > 0) soles[e] = new[] { low - o[1], heel - o[2], toe - o[2], side / many - o[0] };
            }
        }

        static void Carry(Pose p, ref double x, ref double y, ref double z)
        {
            x *= p.SX; y *= p.SY; z *= p.SZ; Turn(p.RX, p.RY, p.RZ, out float qx, out float qy, out float qz, out float qw);
            double tx = 2 * (qy * z - qz * y), ty = 2 * (qz * x - qx * z), tz = 2 * (qx * y - qy * x), nx = x + qw * tx + qy * tz - qz * ty, ny = y + qw * ty + qz * tx - qx * tz, nz = z + qw * tz + qx * ty - qy * tx;
            x = nx + p.X; y = ny + p.Y; z = nz + p.Z;
        }

        Pose footL, footR; readonly double[] trodX = new double[2], trodZ = new double[2];

        /// <summary>The feet lie flat under him when he stands; on the run the heel comes down first and he rolls off over the toes; in the air and when he lies they hang.</summary>
        void Tread()
        {
            if (footL == none) return; footL.RX = footR.RX = footL.RZ = footR.RZ = 0; bool stands = !dead && air < .5 && soles[0] != null; double stiff = stands ? Sole() : 0; // the poses set a stiff foot on the ground: he sinks or rises by as much as the ankle gives
            for (int e = 0; e < 2; e++)
            {
                Pose leg = e == 0 ? legL : legR, shin = e == 0 ? kneeL : kneeR, foot = e == 0 ? footL : footR; double pitch = Math.IEEERemainder(body.RX + leg.RX + shin.RX, Math.PI * 2), flat = (1 - .5 * m) * (1 - Clamp(air));
                double to = dead ? .3 : Clamp(-pitch * flat * (1 - (1 - .4 * m) * Clamp((pitch - 1.3 + .3 * m) / .4)), -.75, .45) + .4 * Clamp(air); double side = dead ? 0 : Clamp(-(leg.RZ + body.RZ) * flat, -.3, .3);
                foot.RX = (float)(trodX[e] + Clamp(to - trodX[e], -.22, .22)); foot.RZ = (float)(trodZ[e] + Clamp(side - trodZ[e], -.12, .12)); trodX[e] = foot.RX; trodZ[e] = foot.RZ; // never with a jerk
            }
            if (stands) body.Y -= (float)Clamp((Sole() - stiff) * (1 - air), -.12, .12);
        }

        /// <summary>The lowest point of his soles, over the ground he stands on.</summary>
        double Sole()
        {
            double low = 9;
            for (int e = 0; e < 2; e++) { var q = soles[e]; if (q == null) continue; for (int i = 1; i < 3; i++) { double x = q[3], y = q[0], z = q[i]; var g = e == 0 ? footL : footR; if (g != none) { y -= g.Y; Carry(g, ref x, ref y, ref z); } Carry(e == 0 ? kneeL : kneeR, ref x, ref y, ref z); Carry(e == 0 ? legL : legR, ref x, ref y, ref z); Carry(body, ref x, ref y, ref z); low = Math.Min(low, y); } }
            return low;
        }

        /// <summary>Lifts him until no foot is under the ground, and sets him down on it when he stands; between the steps of a run he may leave it.</summary>
        void Plant()
        {
            if (soles[0] == null || air > .5) return; double y = Sole(); if (y > 8) return;
            body.Y -= (float)(y < 0 ? y : Math.Max(0, y - .07 * m) * (1 - air));
        }
    }
}
