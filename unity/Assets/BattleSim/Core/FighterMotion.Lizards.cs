using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the lizards: tongue, frill, rattle ---- */

        Pose tongue, frillL, frillR, rattle;
        double frill, frillV, lick, lickIn = 1.4;

        /// <summary>A forked tongue flicks out now and then; a frill lies folded back along the neck and springs open before a blow, at a hit and in joy; the rattle at the end of the boa's tail shakes when it means it.</summary>
        void Lizard(Fighter f, double dt, bool won = false)
        {
            if (tongue == null) { Pose Bone(string n) { int i = Model.Find(n); return i < 0 ? none : Bones[i]; } tongue = Bone("tongue"); frillL = Bone("frillL"); frillR = Bone("frillR"); rattle = Bone("rattle"); }
            if (tongue == none && frillL == none) return; Turrets(f, dt);
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0), limp = dead || f != null && f.SleepT > 0;
            if (!still)
            {
                if ((lickIn -= dt) < 0) { lickIn = limp ? 1 : 1.1 + rnd.NextDouble() * 2.2; lick = limp ? 0 : 1; }
                lick = Math.Max(0, lick - dt * 2.4);
                double show = Clamp((Sin(idle * .9 + 2) - .35) / .3), want = limp ? .1 : f == null ? show : Math.Max(Math.Max(guard * .8, wind), Math.Max(atk > 0 ? 1 : 0, Math.Max(Hit, won ? 1 : 0))); // on the placing screen it shows off now and then
                for (double left = dt; left > 1e-6; left -= .01) { double h = Math.Min(.01, left); frillV += ((want - frill) * 190 - frillV * 17) * h; frill += frillV * h; }
            }
            if (frillL != none) { double back = 1.38 * (1 - Clamp(frill, -.05, 1.15)), small = .72 + .28 * Clamp(frill), tremble = still || limp ? 0 : .05 * Clamp(frill) * Sin(idle * 31); frillL.RY -= (float)(back + tremble); frillR.RY += (float)(back + tremble); frillL.SX *= (float)small; frillL.SY *= (float)small; frillR.SX *= (float)small; frillR.SY *= (float)small; }
            if (tongue != none) { double q = Sin(Clamp(lick) * Math.PI), wave = Sin(lick * 22) * q; tongue.SZ *= (float)Math.Max(.02, q); tongue.SX *= (float)Math.Max(.02, Clamp(q * 3)); tongue.RX += (float)(.22 * wave); }
            if (rattle != none) { double how = still || limp ? 0 : f == null ? .25 * Clamp((Sin(idle * .9) - .5) * 4) : .25 + .75 * Math.Max(guard, atk > 0 ? 1 : 0); rattle.RZ += (float)(.32 * how * Sin(idle * 38)); rattle.RX += (float)(.12 * how * Sin(idle * 38 + 1)); }
        }

        Pose turretL, turretR, lidL, lidR;
        /// <summary>The chameleon's eyes look each where it likes, with quick turns and long stares; before a blow both look ahead.</summary>
        void Turrets(Fighter f, double dt)
        {
            if (turretL == null) { int a = Model.Find("turretL"), b = Model.Find("turretR"); turretL = a < 0 ? none : Bones[a]; turretR = b < 0 ? none : Bones[b]; a = Model.Find("lidL"); b = Model.Find("lidR"); lidL = a < 0 ? none : Bones[a]; lidR = b < 0 ? none : Bones[b]; } if (turretL == none) return;
            aimed = To(aimed, f != null && !f.Dead && f.Target != null && (wind > .05 || atk > 0 || guard > .5) ? 1 : 0, dt, 7); bool still = f != null && (f.Dead || f.SleepT > 0 || f.IceT > 0 || f.StoneT > 0);
            for (int i = 0; i < 2; i++)
            {
                double t = idle * (i == 0 ? .62 : .47) + i * 3.7 + born % 17; long n = (long)Math.Floor(t); double k = Ease(Clamp((t - n) / .13)), free = still ? 0 : 1 - aimed, sg = i == 0 ? -1 : 1; var p = i == 0 ? turretL : turretR; // a quick turn, then a stare
                double was = Sin((n - 1) * 12.9898 + i * 37.7), now = Sin(n * 12.9898 + i * 37.7), up0 = Sin((n - 1) * 12.9898 + 78.2 + i * 37.7), up1 = Sin(n * 12.9898 + 78.2 + i * 37.7);
                p.RY += (float)((.62 * (was + (now - was) * k)) * free - sg * .55 * aimed); p.RX += (float)((.42 * (up0 + (up1 - up0) * k)) * free + (still ? .35 : 0));
            }
        }
        double aimed;
    }
}
