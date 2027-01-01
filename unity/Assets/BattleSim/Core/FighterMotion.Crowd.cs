using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the second rank: his foe is near, but his own people stand in the way ---- */

        Fighter heFaces; double pent, pentT, lastGap, nearing, peer, shove, brandish, bounce; // how far he is held up; for how long; where he has got to in each of the four things he does about it

        /// <summary>How far he is held up behind his own people: 0 to 1.</summary>
        public double HeldUp => pent;

        /// <summary>Who cannot get at his foe does not stand like a post: he looks for a way round, leans on those ahead, shakes his weapon over their heads, hops to see.</summary>
        void Crowd(Fighter f, double dt)
        {
            Queued(f, dt);
            // one thing after another, each for a second and a half; no two men at the same time
            double at = idle / 1.5 + born * .377, n = Math.Floor(at), h = Math.Sin(n * 12.9898 + born * 78.233) * 43758.5453; h -= Math.Floor(h); bool free = !heavy && !gowned && !Afloat.Contains(k) && !Prowls.ContainsKey(k);
            bool arm = k != "hammer" && k != "bomber" && k != "banner" && !Pikes(k) && !Hafts(k); int what = h < .25 ? 0 : h < .45 ? 1 : h < .84 && arm ? 2 : free ? 3 : 0; if (pent <= 0 && peer + shove + brandish + bounce < .01) return;
            peer = To(peer, pent > .1 && what == 0 ? 1 : 0, dt, 6); shove = To(shove, pent > .1 && what == 1 ? 1 : 0, dt, 6); brandish = To(brandish, pent > .1 && what == 2 ? 1 : 0, dt, 8); bounce = To(bounce, pent > .1 && what == 3 ? 1 : 0, dt, 9);
            double side = Math.Sin(n * 4.1 + born) > 0 ? 1 : -1, still = 1 - .6 * m, a = peer * pent * still, b = shove * pent * still, c = brandish * pent, low = gowned ? .4 : 1;
            if (a > .01) { double lean = .26 * a * side; body.RZ -= (float)lean; Footed(0, -lean); body.RY -= (float)(.2 * a * side); head.RY += (float)(.3 * a * Sin(idle * 3.1)); head.RZ -= (float)(.16 * a * side); } // out to one side, past their shoulders
            if (b > .01) { double push = .5 + .5 * Sin(idle * 7 * each); body.RX += (float)((.14 + .1 * push) * b); Footed((.14 + .1 * push) * b, 0); Knees(.35 * b * low); if (arm && k != "shield" && k != "warden") { armL.RX = (float)(armL.RX + (-1.35 - .15 * push - armL.RX) * b); elbL.RX = (float)(elbL.RX + (-.75 + .5 * push - elbL.RX) * b); armL.RZ = (float)(armL.RZ + (.1 - armL.RZ) * b); } } // a hand on the back before him
            if (c > .01) { double shake = Sin(idle * 13 * each); armR.RX = (float)(armR.RX + (-2.5 + .22 * shake - armR.RX) * c); elbR.RX = (float)(elbR.RX + (-.35 - .3 * shake - elbR.RX) * c); armR.RZ = (float)(armR.RZ + (.18 - armR.RZ) * c); Point(-.1 + .1 * shake, c); head.RX -= (float)(.14 * c); body.RX -= (float)(.05 * c); Footed(-.05 * c, 0); }
        }

        /// <summary>He is held up when the gap to his foe does not close, though he wants it to. His own pace does not tell it: a jostled man moves all the time.</summary>
        void Queued(Fighter f, double dt)
        {
            var t = f?.Target; bool held = false;
            if (t != null && !t.Dead && t.Team != f.Team && Fit(f) && !f.Hold && !joyful && atk <= 0 && special <= 0 && f.FearT <= 0 && f.Daze <= 0 && f.Arc == null && !(f.GrabT > 0) && f.Def.Range < 2.5)
            { double dx = t.X - f.X, dz = t.Z - f.Z, gap = Math.Sqrt(dx * dx + dz * dz) - f.R - t.R; if (t == heFaces && dt > 0) nearing += ((lastGap - gap) / dt - nearing) * Math.Min(1, dt * 4); else { heFaces = t; nearing = v; } lastGap = gap; held = gap > f.Def.Range + .25 && gap < 7 && nearing < f.Def.Speed * (pentT > 0 ? .5 : .3); }
            pentT = held ? pentT + dt : Math.Max(0, pentT - dt * 3); if (pentT > 1e3) pentT = 1; pent = To(pent, pentT > .3 ? 1 : 0, dt, pentT > .3 ? 4 : 7);
        }

        double paws, tosses, sways;
        /// <summary>Beasts and horses in the second rank scrape the ground with a hoof, toss their heads, shift from side to side and lash their tails.</summary>
        void Stamp(Fighter f, double dt)
        {
            Queued(f, dt); double at = idle / 1.9 + born * .377, n = Math.Floor(at), h = Math.Sin(n * 12.9898 + born * 78.233) * 43758.5453; h -= Math.Floor(h); if (pent <= 0 && paws + tosses + sways < .01) return;
            paws = To(paws, pent > .1 && h < .45 ? 1 : 0, dt, 7); tosses = To(tosses, pent > .1 && h >= .35 && h < .75 ? 1 : 0, dt, 7); sways = To(sways, pent > .1 && h >= .7 ? 1 : 0, dt, 6);
            double a = paws * pent, b = tosses * pent, c = sways * pent, u = idle * 1.5 * each; u -= Math.Floor(u); int w = Math.Sin(n * 4.1 + born) > 0 ? 1 : 0;
            if (a > .01) { double up = u < .45 ? Sin(u / .45 * Math.PI) : 0, drag = u < .3 ? 0 : u < .6 ? (u - .3) / .3 : 1 - Ease((u - .6) / .4), fore = u < .3 ? Ease(u / .3) : Math.Max(0, 1 - (u - .3) / .3); leg[w].RX += (float)((-.45 * fore - .2 * up + .4 * drag) * a); shin[w].RX += (float)((.95 * up + .12 * drag) * a); body.RX += (float)(.05 * a); headP.RX += (float)(.22 * a); } // the hoof goes out, strikes and rakes back
            if (b > .01) { double s = Sin(idle * 5.2 * each); headP.RX += (float)((-.16 + .3 * s * Math.Abs(s)) * b); headP.RY += (float)(.16 * Sin(idle * 2.6) * b); }
            if (c > .01) { double s = Sin(idle * 3.4 * each); body.RZ += (float)(.045 * s * c); body.X += (float)(.05 * s * c); for (int i = 0; i < 4; i++) leg[i].RZ -= (float)(.045 * s * c); headP.RY -= (float)(.25 * s * c); }
            tail.RZ += (float)(.45 * pent * Sin(idle * 6.3));
        }

        /// <summary>The hop comes after the feet were set on the ground.</summary>
        void Bounce() { double d = bounce * pent * (1 - .5 * m) * (1 - air); if (d < .01) return; double hop = Math.Abs(Sin(idle * 5.4 * each)); body.Y += (float)(.13 * d * hop); Knees(.3 * d * (1 - hop)); head.RX += (float)(.1 * d * hop); }
    }
}
