using System;

namespace BattleSim.Core
{
    /// <summary>Asleep, fainted, dizzy, frightened or caught in a net: every such pose comes on and passes off softly, by its own share.</summary>
    public partial class FighterMotion
    {
        double asleep, faint, giddy, afraid, caught, choked, muddled, sick, slippery, plunged, bought;

        Pose[] limbs; float[] hung;
        /// <summary>Remembers how he holds his arms and his trunk.</summary>
        void Hold()
        {
            limbs = limbs ?? new[] { body, armL, armR, elbL, elbR, wriR }; hung = hung ?? new float[limbs.Length * 3]; for (int i = 0; i < limbs.Length; i++) { hung[i * 3] = limbs[i].RX; hung[i * 3 + 1] = limbs[i].RY; hung[i * 3 + 2] = limbs[i].RZ; }
        }
        /// <summary>From what he held to the pose he should be in, by share.</summary>
        void Loosen(double share)
        {
            for (int i = 0; i < limbs.Length; i++) { var p = limbs[i]; p.RX = Toward(hung[i * 3], p.RX, share); p.RY = Toward(hung[i * 3 + 1], p.RY, share); p.RZ = Toward(hung[i * 3 + 2], p.RZ, share); }
        }

        static float Toward(float from, double to, double share) => (float)(from + (to - from) * share);

        void Plight(Fighter f, double dt)
        {
            bool human = rig == "human", hands = k != "bomber" && k != "hammer" && k != "banner"; double t = idle;
            double Come(double now, bool on, double quick, double slow) => on ? Math.Min(1, now + dt / quick) : Math.Max(0, now - dt / slow);
            asleep = Come(asleep, f.SleepT > 0, .55, .22); faint = Come(faint, f.SunT > 0, .4, .45); giddy = Come(giddy, f.Daze > 0, .12, .3); afraid = Come(afraid, f.FearT > 0 && f.BribeT <= 0, .16, .3); caught = Come(caught, f.Net > 0, .15, .2); Ail(f, dt);
            if (caught > 0)
            {   // he tugs at the meshes, elbows close, and shakes himself
                double q = Ease(caught), jerk = Sin(t * 29), pull = Sin(t * 13); root.RY += (float)(jerk * .1 * q); root.RZ += (float)(Sin(t * 21) * .05 * q);
                if (human)
                {
                    if (hands) { armL.RX = Toward(armL.RX, -1.15 + .5 * pull, q); armR.RX = Toward(armR.RX, -1.15 - .5 * pull, q); armL.RZ = Toward(armL.RZ, .12, q); armR.RZ = Toward(armR.RZ, -.12, q); elbL.RX = Toward(elbL.RX, -1.25 + .3 * pull, q); elbR.RX = Toward(elbR.RX, -1.25 - .3 * pull, q); }
                    body.RX += (float)(.2 * q); body.RY += (float)(.2 * pull * q); head.RX += (float)(.12 * q); head.RZ += (float)(.1 * jerk * q); Squat(.32 * q);
                }
                else headP.RZ += (float)(.25 * pull * q);
            }
            if (giddy > 0)
            {   // his head goes round, his knees give, his arms hang
                double q = Ease(giddy); head.RZ += (float)(Sin(t * 5) * .24 * q); head.RX += (float)((.12 + Math.Cos(t * 5) * .16) * q); headP.RZ += (float)(Sin(t * 5) * .16 * q); body.RZ += (float)(Sin(t * 2.7) * .1 * q); body.RX += (float)(Math.Cos(t * 2.7) * .06 * q);
                if (human && hands) { armL.RX = Toward(armL.RX, .1 + .12 * Sin(t * 2.7 + 1), .7 * q); armR.RX = Toward(armR.RX, .1 - .12 * Sin(t * 2.7 + 1), .7 * q); }
            }
            if (afraid > 0)
            {   // his hands fly up over his head, he shrinks and trembles
                double q = Ease(afraid), shake = Sin(t * 34); root.RZ += (float)(shake * .014 * q);
                if (human)
                {
                    if (hands) { armL.RX = Toward(armL.RX, -2.35 + Sin(t * 15) * .22, q); armR.RX = Toward(armR.RX, -2.35 - Sin(t * 15) * .22, q); armL.RZ = Toward(armL.RZ, .1, q); armR.RZ = Toward(armR.RZ, -.1, q); elbL.RX = Toward(elbL.RX, -.95 + .06 * shake, q); elbR.RX = Toward(elbR.RX, -.95 - .06 * shake, q); }
                    body.RX += (float)(.1 * q); head.RX += (float)(.18 * q); head.RY += (float)(.25 * Sin(t * 3.1) * q);
                }
                else { headP.RX += (float)(.3 * q); headP.RZ += (float)(.05 * shake * q); }
            }
            if (asleep > 0)
            {   // down on his knees, chin on his chest, breathing slowly; four legs doze where they stand
                double q = Ease(asleep), breath = Sin(t * 1.9); if (human)
                {
                    double nod = Math.Max(0, Sin(t * .8)) * .12; body.Y -= (float)(.35 * q); kneeL.RX = Toward(kneeL.RX, 1.55, q); kneeR.RX = Toward(kneeR.RX, 1.55, q); legL.RX = Toward(legL.RX, 0, q); legR.RX = Toward(legR.RX, 0, q); legL.RZ = Toward(legL.RZ, -.1, q); legR.RZ = Toward(legR.RZ, .1, q);
                    body.RX = Toward(body.RX, .2 + .03 * breath, q); body.RY = Toward(body.RY, 0, q); body.RZ = Toward(body.RZ, .06 + .02 * Sin(t * .95), q); head.RX = Toward(head.RX, .5 + nod + .03 * breath, q); head.RZ = Toward(head.RZ, .2, q); head.RY = Toward(head.RY, .1, q);
                    if (hands) { armL.RX = Toward(armL.RX, -.28, q); armR.RX = Toward(armR.RX, -.28, q); armL.RZ = Toward(armL.RZ, -.1, q); armR.RZ = Toward(armR.RZ, .1, q); armL.RY = Toward(armL.RY, 0, q); armR.RY = Toward(armR.RY, 0, q); elbL.RX = Toward(elbL.RX, -.35, q); elbR.RX = Toward(elbR.RX, -.35, q); if (wriR != none) wriR.RX = Toward(wriR.RX, .5, q); }
                }
                else if (rider != none)
                {   // the horse dozes with a hanging head, its rider sinks forward over its neck
                    headP.RX += (float)((.72 + .05 * breath) * q); rider.RX += (float)(((k == "steppe" ? .42 : .62) + .03 * breath) * q); rider.RZ += (float)(((k == "steppe" ? .13 : 0) + .03 * Sin(t * .95)) * q); rider.RY = Toward(rider.RY, 0, q); face.RX += (float)(.35 * q); lance.RX = Toward(lance.RX, -.75, k == "steppe" ? 0 : q);
                }
                else { Couch(q); headP.RX += (float)((.42 + .05 * breath) * q); headP.RZ += (float)(.14 * q); CrewNods(q); }
                body.SY *= (float)(1 + breath * .022 * q); body.SZ *= (float)(1 + breath * .03 * q);
            }
            if (faint > 0)
            {   // flat on his back, one knee up, his arms flung out
                double q = Ease(faint), breath = Sin(t * 3.4); if (human)
                {
                    root.RX = Toward(root.RX, -Math.PI / 2, q); root.RZ = Toward(root.RZ, .12, q); root.Y += (float)(.13 * Sin(q * Math.PI / 2)); body.RX = Toward(body.RX, .1, q); body.RY = Toward(body.RY, 0, q); body.RZ = Toward(body.RZ, 0, q); head.RX = Toward(head.RX, -.12 + .04 * breath, q); head.RZ = Toward(head.RZ, .3, q); head.RY = Toward(head.RY, 0, q);
                    armL.RX = Toward(armL.RX, -.12, q); armR.RX = Toward(armR.RX, -.1, q); armL.RZ = Toward(armL.RZ, -1.35, q); armR.RZ = Toward(armR.RZ, 1.1, q); armL.RY = Toward(armL.RY, 0, q); armR.RY = Toward(armR.RY, 0, q); elbL.RX = Toward(elbL.RX, -.15, q); elbR.RX = Toward(elbR.RX, -.12, q);
                    legL.RX = Toward(legL.RX, -.6, q); kneeL.RX = Toward(kneeL.RX, 1.05, q); legR.RX = Toward(legR.RX, .05, q); kneeR.RX = Toward(kneeR.RX, .12, q); if (wriR != none) Point(Math.PI, q);
                }
                else { root.RZ += (float)(.2 * q); headP.RX += (float)(.5 * q); }
                body.SZ *= (float)(1 + breath * .03 * q);
            }
        }
        double worn;
        /// <summary>How worn a fighter is by his wounds: 0 above half his health, 1 at a seventh of it. Read by his pose, his coat and the drops that fall from him.</summary>
        public static double Worn(Fighter f) => f == null || f.Dead || f.MaxHp <= 0 || f.Def.Has("decoy") ? 0 : Clamp((.5 - f.Hp / f.MaxHp) / .36);
        /// <summary>A worn beast hangs its head, sinks a little and spares a paw.</summary>
        void Spent()
        {
            if (worn < .01) return; double q = worn * (1 - .6 * (atk > 0 ? 1 : wind)), pant = Sin(idle * 7) * worn; body.SX *= (float)(1 + .02 * pant); body.SY *= (float)(1 + .015 * pant); (headP != none ? headP : head).RX += (float)(.3 * q); tail.RX -= (float)(.35 * q);
            if (shin[0] == none || leg[0] == none) return; leg[0].RX *= (float)(1 - .5 * worn * m); shin[0].RX -= (float)(.35 * worn * m); if (atk <= 0) Couch(.1 * q * (1 - m));
        }
        /// <summary>A beast lies down on its belly, its legs folded under it.</summary>
        void Couch(double q)
        {
            if (shin[0] == none || leg[0] == none) { root.RZ += (float)(.05 * q); return; }
            double low = 0; for (int i = 0; i < 4; i++)
            {
                double thigh = Math.Abs(shin[i].Y), hip = leg[i].Y + body.Y, shank = Math.Max(.05, hip - thigh), a = i < 2 ? .95 : -1.05, b = i < 2 ? -1.5 : 1.35; low += Math.Max(0, hip - thigh * Math.Cos(a) - shank * Math.Cos(b) - .06 * hip) / 4; // elbows back and paws before him; hind knees forward
                leg[i].RX = Toward(leg[i].RX, a, q); shin[i].RX = Toward(shin[i].RX, b - a, q); leg[i].RZ = Toward(leg[i].RZ, i % 2 == 0 ? -.12 : .12, q);
            }
            body.Y -= (float)(low * q); body.RX = Toward(body.RX, 0, q);
        }
        /// <summary>Bends his knees by share and lowers him as far, so that his feet stay on the ground.</summary>
        void Squat(double bend)
        {
            double shank = Math.Abs(kneeL.Y) > .05 ? Math.Abs(kneeL.Y) : .3; legL.RX -= (float)bend; legR.RX -= (float)bend; kneeL.RX += (float)(bend * 2); kneeR.RX += (float)(bend * 2); body.Y -= (float)(shank * 2 * (1 - Math.Cos(bend)));
        }
    }
}
