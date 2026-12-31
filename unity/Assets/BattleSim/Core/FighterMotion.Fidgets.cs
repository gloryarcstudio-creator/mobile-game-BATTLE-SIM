using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>What he does with himself while he waits for the battle: scratches his head, tries his blade, nods off, looks into the distance.</summary>
    public sealed partial class FighterMotion
    {
        enum Fidget { Scratch, Peer, Test, Swing, Stretch, Tap, Crack, Doze, Hop, Twirl, Sniff, Rattle, Reel }

        static readonly Dictionary<string, Fidget[]> Habits = new Dictionary<string, Fidget[]>
        {
            ["people"] = new[] { Fidget.Scratch, Fidget.Peer, Fidget.Test, Fidget.Stretch, Fidget.Tap, Fidget.Swing }, ["orc"] = new[] { Fidget.Crack, Fidget.Swing, Fidget.Stretch, Fidget.Crack }, ["demon"] = new[] { Fidget.Crack, Fidget.Tap, Fidget.Test },
            ["elf"] = new[] { Fidget.Peer, Fidget.Test, Fidget.Twirl }, ["undead"] = new[] { Fidget.Rattle, Fidget.Rattle, Fidget.Doze }, ["dwarf"] = new[] { Fidget.Tap, Fidget.Doze, Fidget.Crack, Fidget.Stretch }, ["lizard"] = new[] { Fidget.Sniff, Fidget.Peer, Fidget.Stretch },
            ["sea"] = new[] { Fidget.Stretch, Fidget.Peer, Fidget.Hop }, ["sky"] = new[] { Fidget.Peer, Fidget.Stretch }, ["goblin"] = new[] { Fidget.Scratch, Fidget.Hop, Fidget.Peer, Fidget.Crack }, ["giant"] = new[] { Fidget.Doze, Fidget.Scratch, Fidget.Crack, Fidget.Stretch },
            ["insect"] = new[] { Fidget.Sniff, Fidget.Peer }, ["shroom"] = new[] { Fidget.Doze, Fidget.Hop, Fidget.Stretch }, ["ice"] = new[] { Fidget.Peer, Fidget.Test, Fidget.Swing }, ["sand"] = new[] { Fidget.Twirl, Fidget.Peer, Fidget.Stretch },
            ["wild"] = new[] { Fidget.Sniff, Fidget.Scratch, Fidget.Stretch }, ["drake"] = new[] { Fidget.Stretch, Fidget.Swing, Fidget.Crack }, ["star"] = new[] { Fidget.Peer, Fidget.Test, Fidget.Twirl }, ["gear"] = new[] { Fidget.Reel, Fidget.Swing, Fidget.Reel, Fidget.Test },
            ["flora"] = new[] { Fidget.Stretch, Fidget.Twirl, Fidget.Peer }, ["gem"] = new[] { Fidget.Test, Fidget.Crack, Fidget.Swing }, ["fae"] = new[] { Fidget.Twirl, Fidget.Hop, Fidget.Peer }, ["jelly"] = new[] { Fidget.Hop, Fidget.Stretch }, ["paper"] = new[] { Fidget.Test, Fidget.Hop, Fidget.Peer }, ["candy"] = new[] { Fidget.Hop, Fidget.Twirl, Fidget.Scratch }
        };
        static readonly HashSet<string> Busy = new HashSet<string> { "banner", "bomber", "hammer", "drummer", "harpist", "harpy", "owl", "storm", "gustlash", "zarnica", "cloudmaid", "ghost", "genie", "boa", "turtle", "walker", "siren", "tort", "screener", "falcon", "thunder", "houndsman" }; // their hands or wings have work enough

        Random whim; Fidget habit; double restIn, restT = -1, restLen; bool laden; // laden: there is something in his left hand

        /// <summary>Does the left hand hold a shield or a second blade?</summary>
        bool Laden()
        {
            int w = Model.Find("wristL"), e = Model.Find("elbowL"), a = Model.Find("armL"), b = Model.Find("body"); if (a < 0 || e < 0 || b < 0) return false;
            double y = Model.Bones[b].Pos[1] + Model.Bones[a].Pos[1] + Model.Bones[e].Pos[1], x = Model.Bones[b].Pos[0] + Model.Bones[a].Pos[0]; var m = Model.Fine; double far = 0;
            for (int i = 0; i < m.Count; i++) if (m.Bone0[i] == w || m.Bone0[i] == e) { double dx = m.Pos[i * 3] - x, dy = Math.Max(0, Math.Abs(m.Pos[i * 3 + 1] - y + .15) - .2), dz = m.Pos[i * 3 + 2]; far = Math.Max(far, dx * dx + dy * dy + dz * dz); }
            return far > .075;
        }

        /// <summary>Now and then he does something, each at his own time.</summary>
        void Wait(double dt)
        {
            if (whim == null) { whim = new Random(rnd.Next()); restIn = 1.5 + whim.NextDouble() * 6; laden = rig == "human" && (bow != none || Laden()); }
            if (dt <= 0 || rig == "engine" || rig == "human" && Busy.Contains(k)) return;
            if (restT < 0)
            {
                if (Ordered || (restIn -= dt) > 0) return; restT = 0; // on guard nobody fidgets
                if (rig == "human")
                {
                    if (!Habits.TryGetValue(race ?? "people", out var list)) list = Habits["people"]; habit = list[whim.Next(list.Length)];
                    if (laden && (habit == Fidget.Scratch || habit == Fidget.Crack || habit == Fidget.Tap || habit == Fidget.Peer)) habit = whim.Next(2) == 0 ? Fidget.Test : Fidget.Swing;
                    if (gowned && habit == Fidget.Sniff) habit = Fidget.Peer;
                }
                restLen = rig != "human" ? 2.2 : habit == Fidget.Doze ? 5 : habit == Fidget.Swing ? 1.9 : habit == Fidget.Twirl ? 1.5 : habit == Fidget.Hop || habit == Fidget.Crack ? 2.2 : 3;
            }
            restT += dt; if (restT >= restLen) { restT = -1; restIn = 3 + whim.NextDouble() * 7; return; }
            double t = restT, e = Ease(t / .35) * (1 - Ease((t - restLen + .4) / .4));
            if (rig != "human") { Beastly(t, e); return; }
            Keep(); Fuss(t); if (habit != Fidget.Twirl) Mix(e); Plant(); if (habit == Fidget.Hop) body.Y += (float)(.1 * e * Math.Pow(Math.Max(0, Sin(t * 9)), 2));
        }

        void Fuss(double t)
        {
            switch (habit)
            {
                case Fidget.Scratch: // the back of his head
                    Arm(armL, elbL, -3.75 + .09 * Sin(t * 17), 2.25); armL.RZ = -.5f; head.RX = .22f; head.RZ = (float)(-.16 + .02 * Sin(t * 17)); head.RY = .25f; body.RZ += .03f; break;
                case Fidget.Peer: // the hand over his eyes, from one side to the other
                    Arm(armL, elbL, -3.0, .95); armL.RZ = -.3f; elbL.RZ = 1.0f; head.RY = (float)(.65 * Sin(t * 2.3)); body.RY += (float)(.2 * Sin(t * 2.3)); head.RX = -.02f; body.RX += .06f; Footed(.06, 0); break;
                case Fidget.Test: // looks along what he holds, turning it
                    Arm(armR, elbR, -1.55, .95); armR.RZ = -.12f; Point(.25, 1); wriR.RY += (float)(.7 * Sin(t * 2.6)); head.RY = .3f; head.RX = (float)(-.05 + .1 * Sin(t * 1.8)); head.RZ = -.1f; Arm(armL, elbL, -.7, 1.1); armL.RZ = .05f; break;
                case Fidget.Swing:
                {   // a blow of his own at nobody
                    var s = Swings.Of(k, 1); if (s == Swing.Leap || s == Swing.Twirl) s = Swing.Down; Poses(s, .9, out var from, out var to); var p = t < .7 ? Stance.Mix(from, from, 0) : Stance.Mix(from, to, Ease((t - .7) / .16)); if (laden) p.Both = 0; Lay(p); break;
                }
                case Fidget.Stretch:
                {   // up to the sky and back, with a yawn
                    double q = Ease(t / 1.1) * (1 - Ease((t - 2) / .6)), sh = .02 * Sin(t * 23) * q; Arm(armL, elbL, -.6 - 2.45 * q, .9 - .7 * q); Arm(armR, elbR, -.6 - 2.45 * q, .9 - .7 * q); armL.RZ = (float)(-.12 - .35 * q); armR.RZ = (float)(.12 + .35 * q); Point(-.3, q); body.RX = (float)(-.2 * q + sh); Footed(body.RX, 0); head.RX = (float)(-.35 * q); body.SY *= (float)(1 + .03 * q); yawn = Ease((t - .35) / .7) * (1 - Ease((t - 1.9) / .4)); break;
                }
                case Fidget.Tap: // a hand on his hip, a foot that cannot wait
                    armL.RX = .1f; armL.RZ = -.95f; elbL.RX = -.35f; elbL.RZ = 1.75f; legL.RZ = -.1f; legL.RX -= (float)(.1 + .16 * Math.Max(0, Sin(t * 13))); head.RY = (float)(.35 * Math.Sign(Sin(t * 2.1)) * Ease(Math.Abs(Sin(t * 2.1)) * 3)); head.RZ = .1f; body.RZ += .04f; break;
                case Fidget.Crack:
                {   // the fist into the palm, twice
                    double q = t % .75 / .75, hit = q < .5 ? 1 - Ease(q / .5) : Ease((q - .5) / .14), far = 1 - hit; Arm(armL, elbL, -1.45, 1.0); armL.RZ = .35f; Arm(armR, elbR, -1.45 + .25 * far, 1.0 + .6 * far); armR.RZ = (float)(-.35 + .75 * far); Point(.1, .9); body.RY += (float)(.12 * far); head.RX = .08f; body.RX += (float)(.05 * hit); break;
                }
                case Fidget.Doze:
                {   // his head sinks, sinks, and up with a start
                    double q = Ease(t / 2.9) * (1 - Ease((t - 3.1) / .12)), wake = t > 3.1 ? Math.Exp(-(t - 3.1) * 5) * Sin(Math.Min(1, (t - 3.1) * 12) * Math.PI / 2) : 0; head.RX = (float)(.62 * q + .03 * Sin(t * 2.4) * q - .25 * wake); head.RZ = (float)(.22 * q); head.RY = (float)(t > 3.3 ? .5 * Sin((t - 3.3) * 5) : 0); body.RX += (float)(.13 * q - .06 * wake); Footed(.13 * q - .06 * wake, 0); Knees(.5 * q); drowsy = q; break;
                }
                case Fidget.Hop: // warms himself up on his toes
                    Arm(armL, elbL, -.9 + .25 * Sin(t * 18), 1.3); Arm(armR, elbR, -.9 - .25 * Sin(t * 18), 1.3); armL.RZ = -.25f; armR.RZ = .25f; Knees(.45 * Math.Pow(Math.Max(0, -Sin(t * 9)), 2)); head.RZ = (float)(.08 * Sin(t * 9)); break;
                case Fidget.Twirl:
                {   // once round, arms wide
                    double q = Sin(Clamp(t / restLen) * Math.PI), al = armL.RX, ar = armR.RX; spun += Ease((t - .15) / (restLen - .35)) * Math.PI * 2; body.RY += (float)(Ease((t - .15) / (restLen - .35)) * Math.PI * 2); armL.RX = (float)(al - .4 * q); armR.RX = (float)(ar - .4 * q); armL.RZ -= (float)(1.0 * q); armR.RZ += (float)(1.0 * q); legR.RX += (float)(.45 * q); kneeR.RX += (float)(.7 * q); head.RX = (float)(-.12 * q); break;
                }
                case Fidget.Sniff: // low over the ground, then up into the wind
                {
                    double q = Ease(t / .7) * (1 - Ease((t - 1.6) / .4)), up = Ease((t - 1.8) / .3); body.RX += (float)(.55 * q); Footed(.55 * q, 0); Knees(1.5 * q); head.RX = (float)(.25 * q - .4 * up + .05 * Sin(t * 19)); head.RY = (float)(.4 * Sin(t * 2.8)); Arm(armL, elbL, -.55 - .5 * q, .7); Arm(armR, elbR, -.55 - .5 * q, .7); break;
                }
                case Fidget.Rattle:
                {   // his head slips aside and he sets it straight
                    double q = Ease(t / .5) * (1 - Ease((t - 1.6) / .18)), hand = Ease((t - .8) / .5) * (1 - Ease((t - 2) / .4)); head.RZ = (float)(-.75 * q + .1 * Sin(t * 26) * (t > 1.7 ? Math.Exp(-(t - 1.7) * 5) : 0)); head.X += (float)(.05 * q); if (!laden) { double a = armL.RX, b = elbL.RX; Arm(armL, elbL, -2.75, 1.7); armL.RX = (float)(a + (armL.RX - a) * hand); elbL.RX = (float)(b + (elbL.RX - b) * hand); armL.RZ = (float)(armL.RZ + (-.45 - armL.RZ) * hand); } break;
                }
                default: // clockwork: the head goes all the way round, click by click
                    head.RY = t < restLen - .5 ? (float)Ticked(t / (restLen - .5) * Math.PI * 2, Math.PI / 4) : 0; head.RX = 0; body.Y -= .01f; break;
            }
        }

        double drowsy; // his eyes close with it

        void Beastly(double t, double e)
        {
            if (k == "slime" || k == "slimelet" || k == "jking" || k == "droplet" || k == "mimic" || k == "studen")
            {   // a hop on the spot
                double u = t % 1.1 / 1.1, j = u < .5 ? Sin(u / .5 * Math.PI) : 0, q = u >= .5 ? Sin((u - .5) / .5 * Math.PI) : 0; root.Y += (float)(.22 * j * e); body.SX *= (float)(1 + (.12 * q - .07 * j) * e); body.SZ *= (float)(1 + (.12 * q - .07 * j) * e); body.SY *= (float)(1 + (.12 * j - .14 * q) * e); return;
            }
            if (gait != null)
            {   // paws the ground and tosses his head
                double q = t % .8 / .8, lift = Sin(q * Math.PI); leg[0].RX -= (float)((.55 * lift - .25 * q) * e); shin[0].RX += (float)(.9 * lift * e); headP.RX += (float)((.18 + .12 * Sin(t * 5.5)) * e); headP.RZ += (float)(.08 * Sin(t * 7) * e); tail.RZ += (float)(.35 * Sin(t * 6) * e); return;
            }
            double sh = Sin(t * 24) * Math.Exp(-Math.Pow((t - .9) * 2.2, 2)); body.RZ += (float)(.07 * sh * e); headP.RZ -= (float)(.16 * sh * e); headP.RX -= (float)(.25 * Ease((t - 1.3) / .3) * e); // shakes himself like a wet dog
        }
    }
}
