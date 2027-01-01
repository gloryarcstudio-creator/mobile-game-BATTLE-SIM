using System;

namespace BattleSim.Core
{
    /// <summary>The machines: a shot that shakes the whole cart, and the winch that slowly draws them again.</summary>
    public sealed partial class FighterMotion
    {
        const double Flung = 1.3; // where the padded beam stops the catapult's arm
        double shotT = 99; int shots = -1;

        void Engine(Fighter f, double dt)
        {
            double CD = f?.Def.Cooldown ?? 1; bool still = f != null && (f.IceT > 0 || f.StoneT > 0 || f.SleepT > 0);
            if (f == null) shotT = 99; else { if (shots >= 0 && f.Blows != shots) shotT = 0; else if (!still) shotT += dt; shots = f.Blows; }
            double t = shotT, gone = f == null ? 1 : Clamp(Math.Max(t / CD, t > .6 ? 1 - f.Cd / CD : 0)); double S(double a, double b) => Ease(Clamp((gone - a) / (b - a)));
            flag.RY = (float)(Sin(idle * 1.3) * .12 + .7 * Math.Exp(-t * 2.5) * Sin(t * 13)); body.RZ = (float)(m * Sin(idle * 9) * .02);
            double back = t < 3 ? Math.Exp(-t * 3.2) * Sin(Math.Min(t * 7, Math.PI + t * 2)) : 0, jolt = t < 3 ? Math.Exp(-t * 5) * Sin(t * 22) : 0, wheelR = Math.Max(.2, Model.Bones[Math.Max(0, Model.Find("wheel0"))].Pos[1]); // the cart rolls back a little and comes to rest again
            if (k == "ballista")
            {
                double loose = t < .05 ? t / .05 : 1, hum = Math.Exp(-t * 6) * Sin(t * 70), fetch = S(.12, .26), pull = S(.3, .64), drawn = 1 - loose * (1 - pull); const double far = 1.08; // from the nock to where the string rests
                cord.Z += (float)(far * (1 - drawn) + .09 * hum * loose); double hook = far * (fetch - pull) + 0; if (fetch >= 1 && pull > 0) hook = far * (1 - pull); claw.Z += (float)hook;
                double bend = -.24 * (1 - drawn) - .05 * hum * loose; limbR.RY = (float)bend; limbL.RY = (float)-bend; winch.RX = (float)(-hook * 7);
                double laid = S(.68, .78); stone.Off = f != null && laid <= .02; stone.Y += (float)(.3 * (1 - laid)); stone.Z += (float)(.16 * (1 - laid)); stone.RX = (float)(-.12 * (1 - laid));
                arm.Z -= (float)(.22 * back); arm.RX = (float)(-.09 * back + .02 * jolt - .015 * Sin(pull * 40) * (pull > 0 && pull < 1 ? 1 : 0)); body.Z -= (float)(.13 * back); body.RX -= (float)(.05 * jolt); body.Y += (float)(.03 * Math.Abs(jolt)); foreach (var w in wheel) w.RX -= (float)(.13 * back / wheelR); return;
            }
            double up = t < .11 ? Math.Pow(t / .11, 1.6) : 1 - .16 * Math.Exp(-(t - .11) * 5) * Math.Abs(Sin((t - .11) * 13)), down = S(.16, .6), tick = down > 0 && down < 1 ? Sin(down * 60) * .012 : 0; // it flies up, knocks against the beam, and is wound down tooth by tooth
            arm.RX = (float)(Flung * up * (1 - down) + tick - (f != null && down >= 1 ? .03 * wind : 0)); winch.RX = (float)(-arm.RX * 9);
            double put = S(.64, .72), drop = Math.Max(0, gone - .72) * CD; stone.Off = f != null && put <= .02; stone.Y += (float)(.55 * (1 - put)); stone.RX = (float)(1.5 * (1 - put)); arm.RX -= (float)(put >= 1 && drop < .6 ? .035 * Math.Exp(-drop * 9) * Sin(drop * 26) : 0); // a new stone is laid in the bowl
            double knock = t > .1 && t < 3 ? Math.Exp(-(t - .1) * 5) * Sin((t - .1) * 20) : 0; body.RX += (float)(.13 * knock); body.Y += (float)(.05 * Math.Abs(knock)); body.Z += (float)(-.1 * back + .05 * knock); foreach (var w in wheel) w.RX += (float)((-.1 * back + .05 * knock) / wheelR);
        }
    }
}
