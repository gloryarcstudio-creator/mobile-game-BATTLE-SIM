using System;

namespace BattleSim.Core
{
    /// <summary>Face to face with a foe: between the blows he never stands still, and he sees the other's blow coming.</summary>
    public sealed partial class FighterMotion
    {
        double wary, brace; bool warned; int dodge = -1; double aside = 1; // how close a foe is; how far he has drawn himself up for the blow; which way he takes it: 0 back, 1 aside, 2 down

        static bool Fit(Fighter f) => !f.Dead && f.IceT <= 0 && f.StoneT <= 0 && f.SleepT <= 0 && f.SunT <= 0 && f.FrogT <= 0 && !(f.Net > 0);
        static bool Hands(Fighter f) => f.Def.Kind == "melee" || f.Def.Kind == "charge";

        /// <summary>A light bounce from foot to foot with a foe at arm's length; when that one draws back to strike him he leans away, ducks or slips aside, and what he holds comes up before him (Strike).</summary>
        void Wary(Fighter f, double dt)
        {
            var t = f?.Target; bool near = false, danger = false;
            if (t != null && !dead && t.Team != f.Team && Fit(f) && !t.Dead && Hands(t))
            {
                double dx = t.X - f.X, dz = t.Z - f.Z, gap = Math.Sqrt(dx * dx + dz * dz) - f.R - t.R; near = gap < 2.2;
                danger = near && t.Target == f && t.Cd < .26 && t.Cd >= 0 && gap < t.Def.Range + .4 && Fit(t);
            }
            bool can = atk <= 0 && special <= 0 && wind < .5;
            if (danger && can && !warned) { warned = true; dodge = dodge < 0 ? rnd.Next(3) : (dodge + 1 + rnd.Next(2)) % 3; aside = rnd.Next(2) == 0 ? -1 : 1; } else if (!danger || !can) warned = false;
            brace = To(brace, warned ? 1 : 0, dt, warned ? 13 : 7); wary = To(wary, near && can ? 1 : 0, dt, 5);
            double w = wary * (1 - m) * (1 - brace) * (1 - .7 * worn), b = brace * (1 - .6 * m) * (heavy ? .5 : 1), low = gowned ? .4 : 1; if (w < .01 && b < .01) return;
            double beat = idle * (way.Quick ? 6.2 : heavy ? 3 : 4.6) * each, roll = .06 * w * Sin(beat * .5), lean = 0, knees = .3 * w * (.5 + .5 * Sin(beat));
            if (dodge == 0) lean = -.27 * b; else if (dodge == 1) { roll += .27 * b * aside; knees += .4 * b; body.RY += (float)(.25 * b * aside); } else { lean = .1 * b; knees += 1.15 * b; }
            body.RX += (float)lean; body.RZ += (float)roll; Footed(lean, roll); Knees(knees * low);
        }

        /// <summary>What he holds before him: the blade upright, the haft in both hands, the fists before his face.</summary>
        static Stance Parry(Swing s) => s == Swing.Both || s == Swing.Punch || s == Swing.Rake || s == Swing.Slam
            ? new Stance { Arm = -1.75, Side = -.3, Bend = 1.25, Both = 1, ArmL = -1.65, SideL = .3, BendL = 1.2, Wrist = s == Swing.Both ? .5 : 0, Twist = .12 }
            : new Stance { Arm = -1.5, Side = -.5, Bend = 1.05, Wrist = -.1, Twist = .22 };
    }
}
