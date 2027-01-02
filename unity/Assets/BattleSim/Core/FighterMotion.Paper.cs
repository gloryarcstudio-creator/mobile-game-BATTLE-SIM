using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the paper folk ---- */

        Pose[] petals;
        double oracleT, oracleIn = 1, oracleLeft;

        /// <summary>The folded oracle on the fortune-teller's head: it opens now one way, now the other; a few beats now and then, faster while she casts.</summary>
        void Petals(Fighter f, double dt)
        {
            if (petals == null) { petals = new Pose[Model.Find("petal0") < 0 ? 0 : 4]; for (int k = 0; k < petals.Length; k++) petals[k] = Bones[Model.Find("petal" + k)]; }
            if (petals.Length == 0) return;
            bool still = dead || f != null && (f.IceT > 0 || f.StoneT > 0 || f.SleepT > 0), casts = !still && (atk > 0 || special > 0);
            if (!still) { if ((oracleIn -= dt) < 0) { oracleIn = 2.5 + rnd.NextDouble() * 3; oracleLeft = 4; } double pace = casts ? 2.4 : oracleLeft > 0 ? 1.5 : 0; if (pace == 0) oracleT = Math.Ceiling(oracleT - 1e-9) > oracleT + 1e-9 ? Math.Min(Math.Ceiling(oracleT), oracleT + dt * 1.5) : oracleT; oracleT += dt * pace; oracleLeft = Math.Max(0, oracleLeft - dt * 1.5); }
            double beat = Sin(oracleT * Math.PI), one = .42 * Math.Max(0, beat) - .1 * Math.Max(0, -beat), two = .42 * Math.Max(0, -beat) - .1 * Math.Max(0, beat); // a whole number of beats: shut
            for (int k = 0; k < 4; k++) { petals[k].RZ -= (float)((k == 0 || k == 3 ? 1 : -1) * one); petals[k].RX += (float)((k < 2 ? 1 : -1) * two); }
        }
    }
}
