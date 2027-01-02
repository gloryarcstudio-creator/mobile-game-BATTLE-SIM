using System;

namespace BattleSim.Core
{
    /// <summary>A gulp that can be seen: the foe flies head first into the sandworm's jaws, goes down its throat as a lump, wriggles there and comes tumbling out. And the hunter who swells into a werewolf.</summary>
    public partial class FighterMotion
    {
        static readonly double[] Along = { 0, .16, .48, .86 }, Stoop = { 0, .1, .3, .56 };
        double bitten, trapX, trapZ; // in a flytrap's mouth, and where that flytrap stands
        double ate, spat = 1, wasX, wasZ, grown;
        double lump, meal, down = 4.6, jaws, jawsAt; // the worm's: how thick the lump is, how long it has been there, at which ring

        /// <summary>He has gone down the throat: nothing of him is to be seen.</summary>
        public bool Swallowed(Fighter f) => f.Inside != null && ate >= 1;

        /// <summary>Where to draw him: where the battle has him, or, while he is being swallowed, on his way into the jaws.</summary>
        public void Place(Fighter f, out double x, out double y, out double z)
        {
            x = f.X; y = f.Y; z = f.Z; if (bitten > 0) { double k = Ease(bitten), r = Math.Sqrt((f.X - trapX) * (f.X - trapX) + (f.Z - trapZ) * (f.Z - trapZ)), to = r < .01 ? 1 : 1 + (1.55 + Fighter.HeadH(f) * .16 - r) / r * k; x = trapX + (f.X - trapX) * to; z = trapZ + (f.Z - trapZ) * to; y += (1.2 - Fighter.HeadH(f) * .5) * k; return; }
            var w = f.Inside; if (w == null || dead) return;
            double u = Ease(ate), far = 1.25 * w.R; x = wasX + (w.X + Math.Sin(w.Face) * far - wasX) * u; z = wasZ + (w.Z + Math.Cos(w.Face) * far - wasZ) * u; y = 1.65 * u + .35 * Sin(ate * Math.PI);
        }

        void Maw(Fighter f, double dt)
        {
            if (f.Inside != null)
            {
                ate = Math.Min(1, ate + dt / .34); spat = 0; double u = Ease(ate), s = 1 - .5 * ate * ate; Tumble(1.35 * u, Fighter.HeadH(f) * .5 / Math.Max(.2, Model.Scale)); Swell(s, s);
                if (rig == "human" && k != "bomber" && k != "hammer" && k != "banner") { armL.RX = Toward(armL.RX, -2.7 + .3 * Sin(idle * 26), u); armR.RX = Toward(armR.RX, -2.7 - .3 * Sin(idle * 26), u); legL.RX += (float)(.6 * Sin(idle * 24) * u); legR.RX -= (float)(.6 * Sin(idle * 24) * u); }
                return;
            }
            ate = 0; wasX = f.X; wasZ = f.Z; if (Caught(f, dt)) return;
            if (spat < 1) { spat = Math.Min(1, spat + dt / .5); double s = .45 + .55 * Ease(spat * 2); Tumble(Math.PI * 2 * (1 - Ease(spat)), Fighter.HeadH(f) * .5 / Math.Max(.2, Model.Scale)); Swell(s, s); }
            if (k == "sandworm") Digest(f, dt);
            if (k == "were" && wolf && grown < 1) { grown = Math.Min(1, grown + dt / .7); double s = .86 + .14 * Spring(grown), shiver = .05 * Sin(grown * 70) * (1 - grown); Swell(s * (1 + shiver), s * (1 - shiver)); head.RX -= (float)(.75 * Sin(Math.PI * Clamp(grown * 1.1))); } // he swells, shivering, and howls at the sky
        }

        /// <summary>A flytrap has him: it lifts him head first between its jaws and chews, his legs kick outside. Freed, he drops back on his feet.</summary>
        bool Caught(Fighter f, double dt)
        {
            if (f.FtV && bitten <= 0) { double best = 1e9; foreach (var (x, z) in Field.FtP) { double d = (f.X - x) * (f.X - x) + (f.Z - z) * (f.Z - z); if (d < best) { best = d; trapX = x; trapZ = z; } } }
            Loose(f, f.FtV ? 1 : 0, dt); if (bitten <= 0) return false; double u = Ease(bitten); spat = 1; Tumble(1.42 * u, Fighter.HeadH(f) * .5 / Math.Max(.2, Model.Scale)); root.RZ += (float)(.12 * Sin(idle * 9) * u);
            if (rig == "human") { armL.RX = Toward(armL.RX, -2.7 + .3 * Sin(idle * 23), u); armR.RX = Toward(armR.RX, -2.7 - .3 * Sin(idle * 23), u); legL.RX += (float)(.75 * Sin(idle * 21) * u); legR.RX -= (float)(.75 * Sin(idle * 21) * u); }
            return true;
        }
        void Loose(Fighter f, double to, double dt) => bitten = to > bitten ? Math.Min(to, bitten + dt / .22) : Math.Max(to, bitten - dt / .28);

        /// <summary>The straw gave way under him: down he goes, feet first, his arms flung up, and is seen no more.</summary>
        void Pitfall(Fighter f, double dt)
        {
            dropT = Math.Min(1.2, dropT + dt); double deep = Fighter.HeadH(f) + 1.1, u = Clamp(dropT * 7); Sunk = (float)Math.Min(deep, 5.5 * dropT * dropT); Stand(f, dt); head.RX -= (float)(.35 * u); root.RZ += (float)(.1 * Sin(dropT * 11) * u);
            if (rig == "human") { armL.RX = Toward(armL.RX, -2.9 + .25 * Sin(idle * 24), u); armR.RX = Toward(armR.RX, -2.9 - .25 * Sin(idle * 24), u); legL.RX += (float)(.7 * Sin(idle * 22) * u); legR.RX -= (float)(.7 * Sin(idle * 22) * u); }
        }
        double dropT;

        /// <summary>Turns him forward about his middle, h above his feet.</summary>
        void Tumble(double a, double h) { root.RX += (float)a; root.Y += (float)(h * (1 - Math.Cos(a))); root.Z -= (float)(h * Sin(a)); }

        Pose[] lips;
        /// <summary>The worm's three jaws: ajar while he looks about, wide open as he draws back, shut on what he has bitten; when he swallows someone they open as far as they go.</summary>
        void Lips(double z)
        {
            if (lips == null) { lips = new Pose[3]; for (int i = 0; i < 3; i++) { int b = Model.Find("lip" + i); lips[i] = b < 0 ? none : Bones[b]; } }
            double open = dead ? .5 : Math.Max(Math.Max(.2 + .1 * Sin(idle * 1.5), .95 * wind) * (1 - Ease(Clamp(z * 1.6))), 1.15 * Sin(Math.PI * jaws)); if (lump > .1) open *= 1 - .8 * lump * (1 - Sin(Math.PI * jaws));
            for (int i = 0; i < 3; i++) { double a = i * Math.PI * 2 / 3; lips[i].RX = (float)(-open * Math.Cos(a)); lips[i].RY = (float)(open * Sin(a)); }
        }

        void Digest(Fighter f, double dt)
        {
            var v = f.Gulp; if (v != null && meal <= 0) { jaws = 1; double a = Math.IEEERemainder(Math.Atan2(v.X - f.X, v.Z - f.Z) - f.Face, Math.PI * 2); jawsAt = Clamp(a, -.6, .6); }
            meal = v == null ? 0 : meal + dt; jaws = Math.Max(0, jaws - dt / .5); lump = To(lump, v != null && meal > .22 ? 1 : 0, dt, v != null ? 14 : 7);
            double to = v == null ? 4.6 : Math.Min(4.6 - 3 * Ease((meal - .25) / 1.3), 4.6) + (v.InT < .5 ? 3 * Ease(1 - v.InT / .5) : 0); down = To(down, Math.Min(4.6, to), dt, v == null ? 30 : 16);
            for (int i = 0; i < 5; i++)
            {
                var ring = i < 4 ? leg[i] : headP; double near = (i - down) * (i - down), swell = lump * (.36 * Math.Exp(-near / .7) - .05 * Math.Exp(-(i - down - 1.6) * (i - down - 1.6))); // the throat shuts behind him
                ring.SX *= (float)(1 + swell + .03 * lump * Math.Exp(-near) * Sin(idle * 13)); double thick = 1 + swell - .03 * lump * Math.Exp(-near) * Sin(idle * 13); if (i < 2) ring.SZ *= (float)thick; else ring.SY *= (float)thick; // the lower rings stand upright
                ring.RZ += (float)(.07 * lump * Math.Exp(-near) * Sin(idle * 9 + i));
            }
            double up = Sin(Math.PI * jaws); headP.SX *= (float)(1 + .16 * up); headP.SY *= (float)(1 + .16 * up); headP.RX -= (float)(.3 * up); leg[3].RX -= (float)(.16 * up); // the jaws open wide, and up goes the head to let him slide down
        }
    }
}
