using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>Blows. Each is two poses, drawn back and struck home; everything between is the way from guard to the one, through the other and back to guard.</summary>
    public sealed partial class FighterMotion
    {
        /// <summary>A pose in a blow: where the right arm points (straight down is 0, forward -1.57, up -3.14), how far out, how bent; the same of the left and how much of it takes part; the wrist; how much what he holds is turned to point at Way; the trunk's turn and lean; a step forward; bent knees; one foot out; how high he is off the ground.</summary>
        struct Stance
        {
            public double Arm, Side, Bend, Both, ArmL, SideL, BendL, Wrist, Way, Aim, Twist, Lean, Push, Crouch, Step, Hop;

            public static Stance Mix(in Stance a, in Stance b, double q) => new Stance
            {
                Arm = a.Arm + (b.Arm - a.Arm) * q, Side = a.Side + (b.Side - a.Side) * q, Bend = a.Bend + (b.Bend - a.Bend) * q, Both = a.Both + (b.Both - a.Both) * q, ArmL = a.ArmL + (b.ArmL - a.ArmL) * q, SideL = a.SideL + (b.SideL - a.SideL) * q,
                BendL = a.BendL + (b.BendL - a.BendL) * q, Wrist = a.Wrist + (b.Wrist - a.Wrist) * q, Way = a.Way + (b.Way - a.Way) * q, Aim = a.Aim + (b.Aim - a.Aim) * q, Twist = a.Twist + (b.Twist - a.Twist) * q, Lean = a.Lean + (b.Lean - a.Lean) * q,
                Push = a.Push + (b.Push - a.Push) * q, Crouch = a.Crouch + (b.Crouch - a.Crouch) * q, Step = a.Step + (b.Step - a.Step) * q, Hop = a.Hop + (b.Hop - a.Hop) * q
            };
            /// <summary>The same with the other hand.</summary>
            public Stance Other() { var o = this; o.Arm = ArmL; o.Side = -SideL; o.Bend = BendL; o.ArmL = Arm; o.SideL = -Side; o.BendL = Bend; o.Twist = -Twist; return o; }
        }

        /// <summary>Drawn back (from) and struck home (to).</summary>
        static void Poses(Swing s, double big, out Stance from, out Stance to)
        {
            switch (s)
            {
                case Swing.Across: // from the right to the left
                    from = new Stance { Arm = -1.5, Side = 1.25, Bend = .6, Wrist = -.25, Twist = .55, Lean = -.06 }; to = new Stance { Arm = -1.5, Side = -.7, Bend = .1, Wrist = .3, Twist = -.55, Lean = .16, Push = .12, Step = 1 }; break;
                case Swing.Back: // back again: the hand starts at the other shoulder
                    from = new Stance { Arm = -1.45, Side = -.95, Bend = 1, Wrist = -.25, Twist = -.6, Lean = .02 }; to = new Stance { Arm = -1.5, Side = 1.05, Bend = .05, Wrist = .2, Twist = .5, Lean = .1, Push = .12, Step = 1 }; break;
                case Swing.Up: // from the knee to the sky
                    from = new Stance { Arm = .7, Side = .3, Bend = .35, Way = Math.PI + .5, Aim = .8, Twist = .4, Lean = .16, Crouch = 1 }; to = new Stance { Arm = -2.35, Side = -.3, Bend = .05, Way = Math.PI - 2.5, Aim = .8, Twist = -.4, Lean = -.1, Push = .14, Step = .8, Hop = .05 }; break;
                case Swing.Stab: // the elbow far behind, then the whole arm behind the point
                    from = new Stance { Arm = -1.3, Side = .14, Bend = 1.6, Way = Math.PI / 2, Aim = 1, Twist = .5, Lean = -.05, Push = -.08, Crouch = .4 }; to = new Stance { Arm = -1.5, Side = -.1, Way = Math.PI / 2, Aim = 1, Twist = -.5, Lean = .2, Push = .28, Step = 1.35 }; break;
                case Swing.Leap: // comes down on the foe with the blow
                    from = new Stance { Arm = -2.7 * big, Side = .2, Bend = .9, Both = .6, ArmL = -1.9, SideL = -.5, BendL = .4, Wrist = -.45, Twist = .25, Lean = -.12, Crouch = 1.3, Hop = .42 }; to = new Stance { Arm = .1, Side = 0, Bend = .08, Both = .6, ArmL = .5, SideL = -.5, BendL = .3, Wrist = .3, Twist = -.35, Lean = .34, Push = .2, Crouch = 1.5, Step = .6 }; break;
                case Swing.Both: // both hands on the haft, the back behind it
                    from = new Stance { Arm = -2.75 * big, Side = -.3, Bend = .75, Both = 1, ArmL = -2.65 * big, SideL = .42, BendL = .8, Wrist = -.6, Twist = .15, Lean = -.24 }; to = new Stance { Arm = -.3, Side = -.42, Bend = .06, Both = 1, ArmL = -.4, SideL = .5, BendL = .1, Wrist = .15, Twist = -.1, Lean = .4, Push = .16, Crouch = 1.1, Step = 1 }; break;
                case Swing.Twirl: // right round with the arm out
                    from = new Stance { Arm = -1.1, Side = 1.05, Bend = .4, Both = .5, ArmL = -.9, SideL = -.9, BendL = .4, Wrist = -.2, Twist = .8, Crouch = .5 }; to = new Stance { Arm = -1.2, Side = 1.25, Bend = .05, Both = .5, ArmL = -.9, SideL = -1.1, BendL = .1, Wrist = .1, Twist = 0, Lean = .08, Push = .08, Hop = .05 }; break;
                case Swing.Rake: // claws, slantwise
                    from = new Stance { Arm = -2.25, Side = .85, Bend = .9, Both = 1, ArmL = -1, SideL = -.25, BendL = 1, Twist = .5, Lean = 0, Crouch = .5 }; to = new Stance { Arm = -.5, Side = -.6, Bend = .1, Both = 1, ArmL = -.9, SideL = -.3, BendL = 1.1, Twist = -.55, Lean = .3, Push = .22, Crouch = .5, Step = 1 }; break;
                case Swing.Punch:
                    from = new Stance { Arm = -1.3, Side = .2, Bend = 1.75, Both = 1, ArmL = -1.45, SideL = .1, BendL = 1.2, Twist = .55, Lean = -.02, Crouch = .3 }; to = new Stance { Arm = -1.5, Side = -.15, Both = 1, ArmL = -1.3, SideL = .1, BendL = 1.5, Twist = -.6, Lean = .18, Push = .22, Step = 1.1 }; break;
                case Swing.Slam: // both fists
                    from = new Stance { Arm = -2.85, Side = .05, Bend = .5, Both = 1, ArmL = -2.85, SideL = -.05, BendL = .5, Lean = -.26, Hop = .06 }; to = new Stance { Arm = -.55, Side = -.12, Bend = .05, Both = 1, ArmL = -.55, SideL = .12, BendL = .05, Lean = .46, Push = .2, Crouch = 1.4, Step = .3 }; break;
                default: // from above
                    from = new Stance { Arm = -2.6 * big, Side = .06, Bend = .95, Wrist = -.45, Twist = .3, Lean = -.1 }; to = new Stance { Arm = .3, Side = .06, Bend = .08, Wrist = .3, Twist = -.42, Lean = .16, Push = .12, Step = 1 }; break;
            }
        }

        Stance held; bool holds; double waited, spun; // the pose of his blow, eased; how long he has held it drawn back; how far a whirl has carried him round

        /// <summary>A blow with what is in his hands: drawn back as it comes due, struck home, back to guard; which blow, his table says.</summary>
        void Strike(double dt, double sw, double rest = -.42, double heavy = 1)
        {
            double u = 1 - atk; int n = atk > 0 ? blow : blow + 1; var s = Swings.Of(k, n); Poses(s, heavy, out var from, out var to); if (s == Swing.Stab) Shorten(ref from, ref to); if (Swings.Left(k, n)) { from = from.Other(); to = to.Other(); }
            var guarding = new Stance { Arm = rest, Side = .06, Bend = .58, ArmL = to.ArmL, SideL = to.SideL, BendL = to.BendL, Way = to.Way };
            Stance want;
            if (atk > 0)
            {
                double back = (u - .38) / .62; back = way.Tick ? Ticked(Clamp(back), 1 / 3.0) : Ease(back); want = Stance.Mix(Stance.Mix(from, to, Ease(u / .2)), guarding, back); waited = 0;
                if (way.Loose > 0) { double q = way.Loose * Sin(Clamp((u - .15) / .6) * Math.PI); want.Twist += Math.Sign(to.Twist) * .35 * q; want.Lean += .2 * q; } // the blow carries him after it
            }
            else
            {
                waited = wind > .4 ? waited + dt : 0; double w = way.Tick ? Ticked(wind, .5) : wind; from.Hop *= 1 - Ease((waited - .25) / .2);
                want = Stance.Mix(guarding, from, w); want.Arm += sw * .55 * (1 - w); { double up = Math.Max(brace, .62 * wary) * (1 - w); if (up > .01) want = Stance.Mix(want, Parry(s), up); } // up before him, not through the foe if (m > .3) want.Hop *= .6;
            }
            want.Lean *= way.Heft; want.Twist *= way.Heft; want.Hop += way.Skip * (atk > 0 ? 1 - Ease(u / .25) : Ease(wind * 1.6 - .6) * (1 - Ease((waited - .2) / .2)));
            Take(dt, want); if (s == Swing.Twirl && atk > 0) spun -= Ease(u / .62) * Math.PI * 2;
        }

        /// <summary>Goes over into this pose, quickly in a blow.</summary>
        void Take(double dt, in Stance want)
        {
            held = holds ? Stance.Mix(held, want, Math.Min(1, dt * (atk > 0 ? 38 : 16))) : want; holds = true; aR = held.Arm;
            if (atk > 0) held.Way = want.Way;
            Lay(held);
        }

        /// <summary>Lays such a pose over the one he stands in.</summary>
        void Lay(in Stance held)
        {
            Arm(armR, elbR, held.Arm, held.Bend); armR.RZ = (float)held.Side;
            if (held.Both > .01) { double e = held.Both, al = armL.RX, el = elbL.RX; Arm(armL, elbL, held.ArmL, held.BendL); armL.RX = (float)(al + (armL.RX - al) * e); elbL.RX = (float)(el + (elbL.RX - el) * e); armL.RZ += (float)((held.SideL - armL.RZ) * e); }
            wriR.RX = (float)held.Wrist; body.RY += (float)held.Twist; body.RX += (float)held.Lean; Footed(held.Lean * .8, 0); body.Z += (float)held.Push;
            if (held.Aim > .01) Point(held.Way, held.Aim);
            if (held.Crouch > .01) Knees(held.Crouch * .7);
            legL.RX -= (float)(.28 * held.Step); kneeL.RX += (float)(.25 * held.Step); legR.RX += (float)(.22 * held.Step);
        }

        /* ---- throws ---- */

        enum Hurl { Over, Net, Bowl, Dart, Flick, Nod }

        static readonly Dictionary<string, Hurl> Hurls = new Dictionary<string, Hurl>
        {
            ["axer"] = Hurl.Over, ["bee"] = Hurl.Over, ["puffball"] = Hurl.Over, ["slinger"] = Hurl.Over, ["remora"] = Hurl.Over, ["netter"] = Hurl.Net, ["hurler"] = Hurl.Bowl, ["planer"] = Hurl.Dart, ["shard"] = Hurl.Flick, ["sunflower"] = Hurl.Nod
        };
        double raised; // how far an archer leans back to shoot high

        double grip, hum = 9; // how firmly he holds the string; how long ago he let go

        /// <summary>The string goes with his hand, the arrow lies on it and points past the bow; let go, the string snaps back and hums.</summary>
        void Bowstring(Fighter f, double dt)
        {
            if (cord == none) return; int at = Model.Find("string"); double rest = Model.Bones[at].Pos[2], cd = f?.Cd ?? 0, CD = f?.Def.Cooldown ?? 1, gone = (CD - cd) / CD; bool ready = f != null && !dead && !wolf && aim > .5 && (atk > 0 ? 1 - atk > .55 && CD < 1.1 : gone > (CD < 1.1 ? .3 : .6));
            if (atk > 0 && grip > .3 && !ready) { grip = 0; hum = 0; } hum += dt; grip = To(grip, ready ? 1 : 0, dt, 11); nock.Off = !ready;
            double hx = 0, hy = -.29, hz = .03; Carry(elbR, ref hx, ref hy, ref hz); Carry(armR, ref hx, ref hy, ref hz); // his hand, as the trunk sees it
            (double x, double y, double z) o = Off(0, 0, 0), ex = Off(1, 0, 0), ey = Off(0, 1, 0), ez = Off(0, 0, 1); double Along((double x, double y, double z) e) => (hx - o.x) * (e.x - o.x) + (hy - o.y) * (e.y - o.y) + (hz - o.z) * (e.z - o.z);
            double x = Clamp(Along(ex), -.12, .12), y = Clamp(Along(ey), -.12, .12), z = Clamp(Along(ez), rest - .5, rest), buzzing = hum < .5 ? Math.Exp(-hum * 11) * Sin(hum * 95) * .06 : 0;
            cord.X = (float)(x * grip); cord.Y = (float)(y * grip); cord.Z = (float)(rest + (z - rest) * grip + buzzing); nock.RX = (float)Math.Atan2(cord.Y, -cord.Z); nock.RY = (float)Math.Atan2(-cord.X, -cord.Z); Limbs(rest - cord.Z);
        }

        Pose limbUp, limbLow;

        /// <summary>The limbs of the bow bend as the string is drawn back so far, and spring past their rest when it is let go.</summary>
        void Limbs(double drawn)
        {
            if (limbUp == null) { int a = Model.Find("bowT"), b = Model.Find("bowB"); limbUp = a < 0 ? none : Bones[a]; limbLow = b < 0 ? none : Bones[b]; }
            if (limbUp == none) return; float bend = (float)Clamp(drawn * .6, -.05, .26); limbUp.RX -= bend; limbLow.RX += bend;
        }

        /// <summary>A point of the bow, as the trunk sees it.</summary>
        (double x, double y, double z) Off(double x, double y, double z)
        {
            for (int i = Model.Find("bow"), b = Model.Find("body"); i > b && i >= 0; i = Model.Bones[i].Parent) Carry(Bones[i], ref x, ref y, ref z);
            return (x, y, z);
        }

        /// <summary>Something thrown: the other hand points at the foe, the whole body goes after the arm.</summary>
        void Fling(double dt, double sw, double rest = -.42)
        {
            Stance from, to; Hurls.TryGetValue(k, out var way);
            switch (way)
            {
                case Hurl.Net: // both hands, spun out from the hip
                    from = new Stance { Arm = -.9, Side = .75, Bend = .7, Both = 1, ArmL = -1.1, SideL = .45, BendL = .5, Twist = .75, Lean = .05, Crouch = .9 }; to = new Stance { Arm = -1.75, Side = .3, Bend = .05, Both = 1, ArmL = -1.7, SideL = -.35, BendL = .05, Twist = -.35, Lean = .2, Push = .2, Step = 1.2, Hop = .04 }; break;
                case Hurl.Bowl: // rolled along the ground
                    from = new Stance { Arm = .85, Side = .2, Bend = .1, Both = 1, ArmL = -1.35, SideL = -.2, BendL = .1, Twist = .5, Lean = .16, Crouch = .9 }; to = new Stance { Arm = -1.75, Side = .02, Bend = .05, Both = 1, ArmL = .45, SideL = -.7, BendL = .2, Twist = -.3, Lean = .48, Push = .3, Crouch = 1.5, Step = 1.3 }; break;
                case Hurl.Dart: // a paper plane wants a light hand
                    from = new Stance { Arm = -2.35, Side = .3, Bend = 1.35, Both = .7, ArmL = -1.45, SideL = -.2, BendL = .1, Twist = .4, Lean = -.12 }; to = new Stance { Arm = -1.6, Side = .02, Both = .7, ArmL = .35, SideL = -.45, BendL = .2, Twist = -.35, Lean = .16, Push = .16, Step = 1, Hop = .05 }; break;
                case Hurl.Flick: // from the other shoulder, right and left in turn
                    from = new Stance { Arm = -1.7, Side = -.75, Bend = 1.6, Both = 1, ArmL = -.9, SideL = -.2, BendL = 1, Twist = -.5, Lean = .02, Crouch = .4 }; to = new Stance { Arm = -1.5, Side = .75, Bend = .02, Both = 1, ArmL = -.6, SideL = -.35, BendL = 1, Twist = .4, Lean = .12, Push = .1, Step = .9 }; if (blow % 2 == (atk > 0 ? 1 : 0)) { from = from.Other(); to = to.Other(); } break;
                case Hurl.Nod: // the seeds fly out of the flower's face
                    from = new Stance { Arm = -.15, Side = .5, Bend = .5, Both = 1, ArmL = -.15, SideL = -.5, BendL = .5, Lean = -.28, Crouch = .3 }; to = new Stance { Arm = .55, Side = .6, Bend = .3, Both = 1, ArmL = .55, SideL = -.6, BendL = .3, Lean = .3, Push = .08, Crouch = .6 }; break;
                default: // over the shoulder
                    from = new Stance { Arm = -3.35, Side = .3, Bend = 1.35, Both = 1, ArmL = -1.6, SideL = -.12, BendL = .05, Twist = .65, Lean = -.22, Push = -.06, Crouch = .3 }; to = new Stance { Arm = -.8, Side = -.2, Bend = .05, Both = 1, ArmL = .5, SideL = -.35, BendL = .5, Twist = -.6, Lean = .36, Push = .25, Step = 1.5 }; break;
            }
            double u = 1 - atk; var guarding = new Stance { Arm = rest + sw * .55, Side = .07, Bend = .55, ArmL = atk > 0 ? to.ArmL : from.ArmL, SideL = atk > 0 ? to.SideL : from.SideL, BendL = atk > 0 ? to.BendL : from.BendL };
            Take(dt, atk > 0 ? Stance.Mix(Stance.Mix(from, to, Ease(u / .24)), guarding, Ease((u - .45) / .55)) : Stance.Mix(guarding, from, wind));
            if (special > 0) { double p = Sin(Math.Min(1, special) * Math.PI); Arm(armL, elbL, armL.RX + elbL.RX + (-2.3 - armL.RX - elbL.RX) * p, .3 * (1 - p)); Arm(armR, elbR, armR.RX + elbR.RX + (-2.3 - armR.RX - elbR.RX) * p, .3 * (1 - p)); body.RX -= (float)(.12 * p); }
        }

        /* ---- spells ---- */

        enum Spell { Lift, Thump, Sweep, Offer, Claw, Stir, Throw }

        static Spell SpellOf(string k)
        {
            switch (k)
            {
                case "shaman": case "tuner": return Spell.Thump;
                case "icewitch": case "shrinker": return Spell.Sweep;
                case "healer": case "dawn": case "gardener": case "sunpriest": return Spell.Offer;
                case "necro": return Spell.Claw;
                case "enchant": case "weaver": case "clock": case "tidepriest": case "gatekeeper": return Spell.Stir;
                case "flamepriest": case "comet": return Spell.Throw;
                default: return Spell.Lift;
            }
        }

        /// <summary>A spell with a staff or a wand: gathered while it comes due, then let go. A great one (special) takes longer and is held.</summary>
        void Chant(double dt, double sway, double rest = -.32)
        {
            double g, go, back; // gathered, let go, over
            if (special > 0) { double t = 1 - special; g = Ease(t / .25); go = Ease((t - .3) / .15); back = Ease((t - .75) / .25); }
            else if (atk > 0) { double u = 1 - atk; g = 1; go = Ease(u / .22); back = Ease((u - .45) / .55); }
            else { g = wind; go = back = 0; }
            Gathered = Math.Max(Math.Max(soon, g) * (1 - go), .55 * go * (1 - back) * (1 - back)); if (Magic.TryGetValue(k, out int hue)) Hue = hue; else Gathered = 0;
            Stance from, to; double turn = idle * 9;
            switch (SpellOf(k))
            {
                case Spell.Thump: // the staff's foot is brought down on the ground
                    from = new Stance { Arm = -1.95, Side = .15, Bend = 1, Aim = 1, Both = .8, ArmL = -1.2, SideL = -.7, BendL = .5, Lean = -.12, Hop = .06 }; to = new Stance { Arm = -.95, Side = .15, Bend = .7, Aim = 1, Both = .8, ArmL = -.5, SideL = -.9, BendL = .3, Lean = .16, Crouch = 1 }; break;
                case Spell.Sweep: // cast from the side, like seed or snow
                    from = new Stance { Arm = -1.35, Side = 1.15, Bend = .8, Way = .7, Aim = .8, Both = .5, ArmL = -1.1, SideL = .2, BendL = .9, Twist = .6, Lean = -.06, Crouch = .4 }; to = new Stance { Arm = -1.55, Side = -.6, Bend = .1, Way = 1.25, Aim = .8, Both = .5, ArmL = -.3, SideL = -.9, BendL = .2, Twist = -.55, Lean = .16, Push = .12, Step = 1 }; break;
                case Spell.Offer: // gathered to the breast, then the arms open to the sky
                    from = new Stance { Arm = -1, Side = -.2, Bend = 1.1, Way = .15, Aim = 1, Both = 1, ArmL = -1.15, SideL = .3, BendL = 1.2, Lean = .16, Crouch = .6 }; to = new Stance { Arm = -2.25, Side = .6, Bend = .15, Way = .1, Aim = 1, Both = 1, ArmL = -2.3, SideL = -.75, BendL = .15, Lean = -.16, Hop = .05 }; break;
                case Spell.Claw: // something is pulled up out of the ground
                    from = new Stance { Arm = -.75, Side = .35, Bend = .5, Way = .9, Aim = .8, Both = 1, ArmL = -.6, SideL = -.35, BendL = .2, Lean = .42, Crouch = 1.3 }; to = new Stance { Arm = -2, Side = .4, Bend = .5, Way = .1, Aim = .8, Both = 1, ArmL = -2.05, SideL = -.45, BendL = .7, Lean = -.12, Hop = .03 }; break;
                case Spell.Stir: // rings in the air with the tip, then a thrust
                    from = new Stance { Arm = -1.75 + .22 * Sin(turn), Side = .1 + .4 * Math.Cos(turn), Bend = .7, Way = .75 + .3 * Sin(turn), Aim = 1, Both = .7, ArmL = -1.25 - .15 * Sin(turn), SideL = -.35, BendL = .8, Twist = .2 * Math.Cos(turn), Lean = .02 }; to = new Stance { Arm = -1.6, Side = -.05, Bend = .05, Way = 1.25, Aim = 1, Both = .7, ArmL = -1.2, SideL = -.8, BendL = .2, Twist = -.35, Lean = .14, Push = .14, Step = 1 }; break;
                case Spell.Throw: // flung from behind the head
                    from = new Stance { Arm = -2.7, Side = .25, Bend = .8, Way = -.6, Aim = .8, Both = .7, ArmL = -1.5, SideL = -.1, BendL = .1, Twist = .4, Lean = -.18 }; to = new Stance { Arm = -1.25, Side = -.05, Bend = .05, Way = 1.45, Aim = .8, Both = .7, ArmL = .2, SideL = -.4, BendL = .4, Twist = -.4, Lean = .24, Push = .18, Step = 1.2 }; break;
                default: // up and out
                    from = new Stance { Arm = -1.3, Side = .1, Bend = .7, Way = .2, Aim = .8, Both = .6, ArmL = -.6, SideL = -.2, BendL = .5, Lean = .05 }; to = new Stance { Arm = -2.3, Side = .1, Bend = .05, Way = .6, Aim = .8, Both = .8, ArmL = -1.2, SideL = -.5, BendL = .1, Lean = -.1, Hop = .03 }; break;
            }
            var guarding = new Stance { Arm = rest + sway, Side = .07, Bend = .45, ArmL = go > 0 ? to.ArmL : from.ArmL, SideL = go > 0 ? to.SideL : from.SideL, BendL = go > 0 ? to.BendL : from.BendL, Way = go > 0 ? to.Way : from.Way };
            Take(dt, Stance.Mix(Stance.Mix(guarding, Stance.Mix(from, to, go), g), guarding, back));
        }
    }
}
