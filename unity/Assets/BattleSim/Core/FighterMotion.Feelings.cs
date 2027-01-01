using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>What shows how he feels: how he reels from a blow, how he rejoices, and the ways he may go down.</summary>
    public sealed partial class FighterMotion
    {
        /* ---- a blow runs through him: the trunk gives way, swings back and settles; the head comes after ---- */

        double joltX, joltZ, joltXV, joltZV, whipX, whipZ, whipXV, whipZV, squash, squashV, wasAir;

        /// <summary>A push in his own space, as strong as the share of health it cost.</summary>
        void Jolt(double share) { double p = Math.Min(1.25, .35 + share * 2.2) * (heavy ? 2.6 : 5.2); joltXV += hitX * p; joltZV += hitZ * p; }

        void Reel(double dt)
        {
            for (double left = dt; left > 1e-6; left -= .01)
            {
                double h = Math.Min(.01, left); const double stiff = 210, slow = 11, loose = 120, drag = 7;
                joltXV += (-joltX * stiff - joltXV * slow) * h; joltX += joltXV * h; joltZV += (-joltZ * stiff - joltZV * slow) * h; joltZ += joltZV * h;
                whipXV += ((joltX - whipX) * loose - whipXV * drag) * h; whipX += whipXV * h; whipZV += ((joltZ - whipZ) * loose - whipZV * drag) * h; whipZ += whipZV * h;
                squashV += (-squash * 260 - squashV * 15) * h; squash += squashV * h;
            }
            if (wasAir > .5 && air < .5) squashV += 5.5; wasAir = air; // back on his feet after a flight: he lands with bent knees
        }

        /// <summary>Lays the reel over the pose he stands in.</summary>
        void Shaken()
        {
            double x = Clamp(joltX, -.6, .6), z = Clamp(joltZ, -.6, .6), wx = Clamp(whipX - joltX, -.5, .5), wz = Clamp(whipZ - joltZ, -.5, .5), q = Clamp(squash, -.2, .35);
            if (rig == "human")
            {
                body.RX += (float)z; body.RZ -= (float)x; body.RY += (float)(x * .5); head.RX -= (float)(wz * 1.1 + z * .25); head.RZ += (float)(wx * 1.1 + x * .2);
                Footed(z, -x); // the feet stay where they are
                if (z < 0) { legR.RX += (float)(-z * 1.0); kneeR.RX += (float)(-z * .9); } else kneeL.RX += (float)(z * .9); // a foot goes out to catch him
                if (k != "banner" && k != "bomber" && k != "hammer") { double fling = Math.Sqrt(x * x + z * z); armL.RZ -= (float)(.9 * fling); if (atk <= 0) armR.RZ += (float)(.7 * fling); }
                if (q > 0) { body.Y -= (float)(.5 * q); legL.RX -= (float)(1.5 * q); legR.RX -= (float)(1.5 * q); kneeL.RX += (float)(2.9 * q); kneeR.RX += (float)(2.9 * q); body.RX += (float)(.9 * q); }
            }
            else if (rig == "rider") { body.RZ -= (float)(x * .25); rider.RX += (float)(z * .8); rider.RZ -= (float)(x * .8); headP.RX -= (float)(Math.Abs(z) * .5); body.Y -= (float)(.25 * q); }
            else if (rig == "engine") { body.RX += (float)(z * .22); body.RZ -= (float)(x * .22); }
            else { body.RX += (float)(z * .3); body.RZ -= (float)(x * .4); headP.RX += (float)(-wz * .8 - Math.Abs(joltZ) * .3); headP.RZ += (float)(wx * .8); body.SY *= (float)(1 - .5 * Math.Max(0, q)); }
        }

        /* ---- joy ---- */

        enum Joy { Hop, Pump, Jig, Spin, Laugh, Salute, Flex, Howl, Loop, March, Drum, Wave, Sway }

        static readonly Dictionary<string, Joy[]> Folk = new Dictionary<string, Joy[]>
        {
            ["people"] = new[] { Joy.Pump, Joy.Hop, Joy.Pump, Joy.Jig }, ["orc"] = new[] { Joy.Flex, Joy.Pump, Joy.Howl }, ["demon"] = new[] { Joy.Laugh, Joy.Jig, Joy.Flex }, ["elf"] = new[] { Joy.Salute, Joy.Spin, Joy.Salute },
            ["undead"] = new[] { Joy.Jig, Joy.Laugh }, ["dwarf"] = new[] { Joy.Pump, Joy.Laugh, Joy.Jig }, ["lizard"] = new[] { Joy.Howl, Joy.Pump }, ["sea"] = new[] { Joy.Pump, Joy.Hop }, ["sky"] = new[] { Joy.Loop },
            ["goblin"] = new[] { Joy.Jig, Joy.Laugh, Joy.Hop }, ["giant"] = new[] { Joy.Laugh, Joy.Flex }, ["shroom"] = new[] { Joy.Jig, Joy.Hop }, ["ice"] = new[] { Joy.Salute, Joy.Pump }, ["sand"] = new[] { Joy.Spin, Joy.Pump },
            ["wild"] = new[] { Joy.Howl, Joy.Flex }, ["drake"] = new[] { Joy.Howl, Joy.Pump }, ["star"] = new[] { Joy.Salute, Joy.Spin }, ["gear"] = new[] { Joy.March }, ["flora"] = new[] { Joy.Jig, Joy.Spin }, ["gem"] = new[] { Joy.Salute, Joy.Pump },
            ["fae"] = new[] { Joy.Spin, Joy.Jig }, ["jelly"] = new[] { Joy.Jig }, ["paper"] = new[] { Joy.Salute, Joy.Hop }, ["candy"] = new[] { Joy.Jig, Joy.Hop }
        };
        static readonly Dictionary<string, Joy> Own = new Dictionary<string, Joy>
        {
            ["drummer"] = Joy.Drum, ["banner"] = Joy.Wave, ["bomber"] = Joy.Hop, ["hammer"] = Joy.Hop, ["dancer"] = Joy.Spin, ["whirl"] = Joy.Spin, ["harpist"] = Joy.Sway, ["boa"] = Joy.Sway, ["siren"] = Joy.Sway, ["ghost"] = Joy.Sway, ["genie"] = Joy.Sway,
            ["walker"] = Joy.March, ["skater"] = Joy.Spin, ["chief"] = Joy.Howl, ["treant"] = Joy.Sway, ["tort"] = Joy.Jig, ["pixie"] = Joy.Spin, ["mirage"] = Joy.Salute, ["shield"] = Joy.Pump, ["warden"] = Joy.Laugh, ["blackknight"] = Joy.Salute, ["lender"] = Joy.Salute, ["huckster"] = Joy.Salute
        };

        Joy joy; bool joyful; double glad; // glad: how far he has gone over into his joy
        float[] kept;

        void Keep() { kept = kept ?? new float[Bones.Length * 9]; for (int i = 0, n = 0; i < Bones.Length; i++) { var p = Bones[i]; kept[n++] = p.X; kept[n++] = p.Y; kept[n++] = p.Z; kept[n++] = p.RX; kept[n++] = p.RY; kept[n++] = p.RZ; kept[n++] = p.SX; kept[n++] = p.SY; kept[n++] = p.SZ; } }
        /// <summary>Bones with a motion of their own that never breaks off (faces, ears, tails, cloaks): it is laid on after the blend, so blending them too would count it twice.</summary>
        static bool SelfMoved(string bone) => Burning(bone) || bone == "googL" || bone == "googR" || bone == "footL" || bone == "footR" || bone == "fingL" || bone == "fingR" || bone == "tipL" || bone == "tipR" || bone == "browL" || bone == "browR" || bone == "link0" || bone == "link1" || bone == "drum" || bone == "fl0" || bone == "fl1" || bone == "fl2" || bone == "eyes" || bone == "brim" || bone == "tongue" || bone == "turretL" || bone == "gazeL" || bone == "gazeR" || bone == "turretR" || bone == "lidL" || bone == "lidR" || bone == "crest" || bone == "bloom" || bone == "orbit" || bone == "sac" || bone == "belly" || bone == "blaze" || bone == "soul" || bone == "halo" || bone == "disc" || bone == "swirl" || bone == "quillL" || bone == "quillR" || bone == "hair0" || bone == "hair1" || bone == "rattle" || bone == "skirt" || bone == "coil0" || bone == "coil1" || bone.StartsWith("frill", StringComparison.Ordinal) || bone.StartsWith("petal", StringComparison.Ordinal) || bone == "mouth" || bone == "jaw" || bone == "smile" || bone == "beard" || bone == "cape" || bone == "earL" || bone == "earR" || bone == "nose1" || bone == "nose2" || bone == "vaneL" || bone == "vaneR" || bone.StartsWith("tl") || bone.StartsWith("feel") || bone.StartsWith("man");
        void Mix(double share)
        {
            float a = (float)share, b = 1 - a;
            for (int i = 0, n = 0; i < Bones.Length; i++) { if (SelfMoved(Model.Bones[i].Name)) { n += 9; continue; } var p = Bones[i]; p.X = p.X * a + kept[n++] * b; p.Y = p.Y * a + kept[n++] * b; p.Z = p.Z * a + kept[n++] * b; p.RX = p.RX * a + kept[n++] * b; p.RY = p.RY * a + kept[n++] * b; p.RZ = p.RZ * a + kept[n++] * b; p.SX = p.SX * a + kept[n++] * b; p.SY = p.SY * a + kept[n++] * b; p.SZ = p.SZ * a + kept[n++] * b; }
        }

        void Knees(double q) { body.Y -= (float)(.085 * q); legL.RX -= (float)(.42 * q); legR.RX -= (float)(.42 * q); kneeL.RX += (float)(.84 * q); kneeR.RX += (float)(.84 * q); }

        /// <summary>The battle is won. Each folk has its own way to show it, each fighter his own beat.</summary>
        void Cheer(Fighter f, double dt)
        {
            if (!joyful) { joyful = true; glad = 0; if (!Own.TryGetValue(k, out joy)) { Folk.TryGetValue(f.Def.Race ?? "people", out var list); if (list == null) list = Folk["people"]; joy = list[rnd.Next(list.Length)]; } }
            cheerT += dt; if (cheerT < .25) return; glad = Math.Min(1, glad + dt / .35); double t = cheerT - .25;
            Keep(); if (rig == "human") Rejoice(t); else if (rig == "engine") { double r = Math.Max(0, Sin(t * 5.4)); body.Y += (float)(r * .07); body.RZ += (float)(Sin(t * 2.7) * .035); flag.RY = (float)(Sin(t * 8) * .55); } else Prance(t); Mix(Ease(glad));
            if (rig == "human" && turning > .02) { double l = Math.Max(0, Sin(cheerT * 15)) * turning, r = Math.Max(0, -Sin(cheerT * 15)) * turning; legL.RX -= (float)(.5 * l); kneeL.RX += (float)(.9 * l); legR.RX -= (float)(.5 * r); kneeR.RX += (float)(.9 * r); } // he steps round
        }

        double about, turning; // how far a winner has turned to the watcher, and how briskly he is turning now (0 to 1)
        /// <summary>Which way he is to be seen facing: where he looks in the battle, and once it is won, more and more towards whoever watches from (eyeX, eyeZ). Call it once a frame.</summary>
        public double Facing(Fighter f, double dt, bool won, double eyeX, double eyeZ)
        {
            const double Brisk = 4.2; double want = 0; if (bitten > 0 && !f.Dead) { about = Round(Math.Atan2(trapX - f.X, trapZ - f.Z) - f.Face) * Ease(bitten); return f.Face + about; } if (won && !f.Dead && rig != "engine" && f.SegP == null) { if (cheerT < .25) return f.Face + about; want = Round(Math.Atan2(eyeX - f.X, eyeZ - f.Z) - f.Face) * .88; }
            else if (about == 0) return f.Face;
            double by = Math.Max(-Brisk * dt, Math.Min(Brisk * dt, Round(want - about) * (1 - Math.Exp(-5 * dt)))); about = Round(about + by); if (want == 0 && Math.Abs(about) < .002) about = 0;
            turning = dt > 0 ? Math.Min(1, Math.Abs(by) / dt / Brisk * 1.4) : 0; return f.Face + about;
        }
        static double Round(double a) => Math.Atan2(Sin(a), Math.Cos(a));

        /// <summary>The trunk turns about the ground between his feet: this turns it about the hips instead, and lets the legs hang straight from them, so that a bow or a lean leaves the feet where they stand.</summary>
        void Footed(double rx, double rz)
        {
            double h = legL.Y; body.Z -= (float)(h * Sin(rx)); body.X += (float)(h * Sin(rz)); body.Y += (float)(h * (2 - Math.Cos(rx) - Math.Cos(rz))); legL.RX -= (float)rx; legR.RX -= (float)rx; legL.RZ -= (float)rz; legR.RZ -= (float)rz;
        }

        void Free() { legL.RX = legR.RX = legL.RZ = legR.RZ = 0; kneeL.RX = kneeR.RX = 0; body.RX = body.RY = body.RZ = 0; head.RX = head.RY = head.RZ = 0; }

        void Rejoice(double t)
        {
            bool hands = k != "banner" && k != "hammer" && k != "bomber"; Free();
            switch (joy)
            {
                case Joy.Hop:
                {
                    double u = t % 1.15, j = u < .5 ? Sin(u / .5 * Math.PI) : 0, land = u >= .5 && u < .72 ? Sin((u - .5) / .22 * Math.PI) : 0, set = u > .9 ? Sin((u - .9) / .25 * Math.PI) * .7 : 0, w = Sin(t * 12) * .2; root.Y += (float)(j * .42);
                    if (hands) { Arm(armL, elbL, -2.75 + w + .5 * land, .25 + .5 * land); Arm(armR, elbR, -2.75 - w + .5 * land, .25 + .5 * land); armL.RZ = -.35f; armR.RZ = .35f; }
                    legL.RX = (float)(-.55 * j); legR.RX = (float)(.15 * j); kneeL.RX = (float)(1.1 * j); kneeR.RX = (float)(.7 * j); Knees(land + set); head.RX = (float)(-.22 + .25 * land); break;
                }
                case Joy.Pump:
                {   // the weapon thrust at the sky, again and again
                    double u = t % .62 / .62, up = u < .3 ? Ease(u / .3) : 1 - Ease((u - .3) / .7), side = Sin(t * 1.3) * .25; Knees(.75 * (1 - up)); root.Y += (float)(.05 * Math.Max(0, up - .6));
                    Arm(armR, elbR, -2.2 - .7 * up, 1.25 * (1 - up) + .05); armR.RZ = (float)(.32 - .15 * up); Point(-.1, 1); Arm(armL, elbL, -.35 - .25 * up, 1.75); armL.RZ = -.4f; body.RY = (float)(.22 + side); body.RX = (float)(-.1 * up); head.RX = (float)(-.32 * up - .05); head.RY = (float)(-.12 - side * .6); legL.RZ -= .1f; legR.RZ += .1f; break;
                }
                case Joy.Jig:
                {   // from foot to foot, elbows out
                    double s = Sin(t * 7.4), a = Math.Max(0, s), b = Math.Max(0, -s); root.Y += (float)(.13 * Math.Sqrt(Math.Abs(s))); legL.RX = (float)(-.85 * a); kneeL.RX = (float)(1.25 * a + .15); legR.RX = (float)(-.85 * b); kneeR.RX = (float)(1.25 * b + .15); body.RZ = (float)(-.13 * s); body.RY = (float)(.42 * Sin(t * 1.85)); head.RZ = (float)(.2 * s); head.RX = -.08f;
                    Arm(armL, elbL, -1.35 - .7 * a, 1.35); Arm(armR, elbR, -1.35 - .7 * b, 1.35); armL.RZ = (float)(-.65 - .25 * b); armR.RZ = (float)(.65 + .25 * a); break;
                }
                case Joy.Spin:
                {   // a leap with a full turn, then a flourish
                    double u = t % 1.9, j = u < .7 ? Sin(u / .7 * Math.PI) : 0, turn = Ease(u / .7), land = u >= .7 && u < .95 ? Sin((u - .7) / .25 * Math.PI) : 0, pose = u > .8 ? Sin(Clamp((u - .8) / .9) * Math.PI) : 0; root.Y += (float)(.4 * j); root.RY += (float)(turn * Math.PI * 2);
                    legL.RX = (float)(-.75 * j); kneeL.RX = (float)(1.35 * j); legR.RX = (float)(.12 * j); Knees(land); Arm(armL, elbL, -.5 - 1.6 * pose, .3); Arm(armR, elbR, -.5 - 2.1 * pose, .2); armL.RZ = (float)(-1.25 * j - .3 - .5 * pose); armR.RZ = (float)(1.25 * j + .3 + .1 * pose); Point(-.1, pose); body.RZ = (float)(.1 * pose); head.RX = (float)(-.2 * pose); head.RZ = (float)(.14 * pose); break;
                }
                case Joy.Laugh:
                {   // hands on his hips, shaking with it; now and then he stamps
                    double u = t % 2.6, roar = Math.Min(1, Math.Min(u / .3, Math.Max(0, 1.7 - u) / .3)), sh = Sin(t * 21) * roar, lift = u > 1.75 && u < 2.2 ? Sin((u - 1.75) / .45 * Math.PI) : 0, stamp = u >= 2.2 && u < 2.4 ? Sin((u - 2.2) / .2 * Math.PI) : 0; roar = Math.Max(0, roar);
                    body.RX = (float)(-.2 * roar + .03 * sh + .12 * stamp); body.Y += (float)(.015 * sh); head.RX = (float)(-.38 * roar + .07 * sh + .15 * stamp); legL.RZ = -.12f; legR.RZ = .12f; legR.RX = (float)(-.95 * lift); kneeR.RX = (float)(1.1 * lift); body.RZ = (float)(-.12 * lift); Knees(.6 * stamp);
                    armL.RX = .1f; armL.RZ = -.95f; elbL.RX = -.35f; elbL.RZ = 1.75f; Arm(armR, elbR, -.5 - 1.7 * lift, .8 * (1 - lift)); armR.RZ = (float)(.35 + .04 * sh); break;
                }
                case Joy.Salute:
                {   // the blade upright before the face, then a bow
                    double u = t % 3.4, hold = Ease(u / .35) * (1 - Ease((u - 1.25) / .3)), bow = Ease((u - 1.35) / .4) * (1 - Ease((u - 2.35) / .45)), high = Ease((u - 2.55) / .35) * (1 - Ease((u - 3.1) / .3));
                    Arm(armR, elbR, -.25 - 1.0 * hold - 2.55 * high - .25 * bow, .25 + 1.3 * hold - .1 * high); armR.RZ = (float)(.1 - .5 * hold + 1.15 * bow); elbR.RZ = 0; Point(0, Math.Max(hold, high)); Arm(armL, elbL, -.15 - .75 * bow - .3 * high, .2 + 1.35 * bow); armL.RZ = (float)(-.1 + .3 * bow - .5 * high);
                    body.RX = (float)(.72 * bow - .06 * high); legL.RX = (float)(-.3 * bow); kneeL.RX = (float)(.08 * bow); legR.RX = (float)(.12 * bow); kneeR.RX = (float)(.3 * bow); body.Y -= (float)(.025 * bow); body.Z -= (float)(.06 * bow); head.RX = (float)(.1 * bow - .25 * high + .06 * hold); break;
                }
                case Joy.Flex:
                {   // one arm, then the other
                    double sd = Clamp(Sin(t / 2.4 * Math.PI * 2) * 4, -1, 1), beat = .5 + .5 * Sin(t * 10), l = .5 + .5 * sd, r = 1 - l; body.RY = (float)(-.4 * sd); head.RY = (float)(.62 * sd); body.RZ = (float)(.06 * sd); Knees(.25 + .15 * beat); legL.RZ -= .13f; legR.RZ += .13f;
                    armL.RX = (float)(-.12); armL.RZ = (float)(-1.45 * l - .55 * r); elbL.RX = (float)(-.5 * r); elbL.RZ = (float)(-(1.55 + .3 * beat) * l + 1.0 * r); armR.RX = (float)(-.12); armR.RZ = (float)(1.45 * r + .55 * l); elbR.RX = (float)(-.5 * l); elbR.RZ = (float)((1.55 + .3 * beat) * r - .3 * l); head.RX = -.12f; break;
                }
                case Joy.Howl:
                {   // drawn in, then thrown open to the sky
                    double u = t % 2.3, gather = u < .5 ? Sin(u / .5 * Math.PI / 2) : 1 - Ease((u - .5) / .22), open = Ease((u - .5) / .25) * (1 - Ease((u - 1.8) / .45)), tr = Sin(t * 34) * .02 * open; Knees(1.0 * gather + .2 * open); body.RX = (float)(.42 * gather - .34 * open + tr); head.RX = (float)(.3 * gather - .62 * open + tr);
                    Arm(armL, elbL, -.5 * gather - .1 * open, 1.5 * gather + .35 * open); Arm(armR, elbR, -.5 * gather - .1 * open, 1.5 * gather + .35 * open); armL.RZ = (float)(-.1 - 1.15 * open - .1 * gather); armR.RZ = (float)(.1 + 1.15 * open + .1 * gather); legL.RZ -= (float)(.14 * open); legR.RZ += (float)(.14 * open); break;
                }
                case Joy.Loop:
                {   // those who fly circle upward and turn over the field
                    double u = t % 2.8, turn = Ease(u / 1.1), s = Sin(Clamp(u / 1.3) * Math.PI); root.Y += (float)(.65 * s); root.RY += (float)(turn * Math.PI * 2); body.RZ = (float)(-.3 * s); legL.RX = (float)(.25 + .2 * s); legR.RX = (float)(.4 + .2 * s); kneeL.RX = .5f; kneeR.RX = .7f; head.RX = (float)(-.2 * s);
                    double fl = Sin(t * 9) * .2; hook.RZ -= (float)(fl * s); maul.RZ += (float)(fl * s); if (k != "harpy") { Arm(armR, elbR, -2.7, .1 + .3 * (1 - s)); armR.RZ = .25f; Arm(armL, elbL, -1.2 - 1.3 * s, .3); armL.RZ = -.6f; } break;
                }
                case Joy.March:
                {   // clockwork: every move has an end stop
                    double beat = t * 2.6, n = Math.Floor(beat), u = beat - n, snap = Ease(u / .36) + (u > .36 ? .08 * Sin((u - .36) * 24) * Math.Exp(-(u - .36) * 9) : 0); bool odd = ((long)n & 1) == 1; double a = odd ? snap : 1 - snap, b = 1 - a, trn = ((long)n % 4) < 2 ? 1 : -1; Arm(armL, elbL, -2.6 * a - .2, .9 * b); Arm(armR, elbR, -2.6 * b - .2, .9 * a); armL.RZ = -.18f; armR.RZ = .18f;
                    legL.RX = (float)(-.7 * Math.Max(0, b)); kneeL.RX = (float)(.9 * Math.Max(0, b)); legR.RX = (float)(-.7 * Math.Max(0, a)); kneeR.RX = (float)(.9 * Math.Max(0, a)); head.RY = (float)(.5 * (a - b)); body.RY = (float)(.12 * trn * (b - a)); body.Y += (float)(.02 * Sin(u * Math.PI)); break;
                }
                case Joy.Drum:
                {
                    double b = Sin(t * 17), s = Sin(t * 4.25); Arm(armL, elbL, -.95 - b * .75, .35); Arm(armR, elbR, -.95 + b * .75, .35); armL.RZ = .1f; armR.RZ = -.1f; legL.RX = (float)(-.6 * Math.Max(0, s)); kneeL.RX = (float)(.9 * Math.Max(0, s)); legR.RX = (float)(-.6 * Math.Max(0, -s)); kneeR.RX = (float)(.9 * Math.Max(0, -s)); root.Y += (float)(.06 * Math.Abs(s)); head.RX = (float)(-.1 + .12 * Math.Abs(b)); head.RZ = (float)(.16 * s); break;
                }
                case Joy.Wave:
                {   // the flag swung from side to side over the heads
                    double s = Sin(t * 3.6), c = Math.Cos(t * 3.6); hook.RY = (float)(Sin(t * 10) * .22 - c * .4); armR.RX = -.75f; armR.RZ = (float)(-.15 - .22 * s); armL.RX = -.95f; armL.RZ = (float)(.5 - .22 * s); elbL.RX = elbR.RX = 0; body.RZ = (float)(-.17 * s); body.RX = -.06f; Knees(.3 * c * c); head.RX = -.2f; head.RZ = (float)(.1 * s); break;
                }
                default:
                {   // swaying to a tune of his own
                    double s = Sin(t * 3.1), c = Math.Cos(t * 3.1); body.RZ = (float)(.16 * s); body.RY = (float)(.3 * c); head.RZ = (float)(-.2 * s); head.RX = -.12f; if (k == "ghost" || k == "genie") body.Y += (float)(.14 * Math.Abs(s) + .1); if (k == "harpist") { armR.RX = (float)(-.9 + .35 * Sin(t * 9)); break; }
                    Arm(armL, elbL, -2.45 + .3 * c, .35); Arm(armR, elbR, -2.45 - .3 * c, .35); armL.RZ = (float)(-.45 + .3 * s); armR.RZ = (float)(.45 + .3 * s); break;
                }
            }
            if (joy != Joy.Loop) Footed(body.RX, body.RZ);
        }

        /// <summary>Beasts, mounts, dragons, insects and jellies.</summary>
        void Prance(double t)
        {
            bool jelly = k == "slime" || k == "slimelet" || k == "jking" || k == "droplet" || k == "mimic" || k == "studen";
            if (jelly) { double u = t % .95 / .95, j = u < .55 ? Sin(u / .55 * Math.PI) : 0, sq = u >= .55 ? Sin((u - .55) / .45 * Math.PI) : 0; root.Y += (float)(.55 * j); body.Size(1 - .13 * j + .24 * sq, 1 + .22 * j - .27 * sq, 1 - .13 * j + .24 * sq); root.RY += (float)(Sin(t * 1.65) * .35); return; }
            if (rig == "rider" || k == "stag")
            {   // up on the hind legs, pawing the air
                double u = t % 2.7, r = u < 1.5 ? Math.Pow(Sin(u / 1.5 * Math.PI), .8) : 0; for (int i = 0; i < 4; i++) { double paw = Sin(t * 10 + i * Math.PI) * .3; leg[i].RX += (float)(i < 2 ? -r * (.75 + paw) : r * .5); shin[i].RX += (float)(i < 2 ? r * (1.35 + paw) : 0); }
                body.Y += (float)(r * .32 * (k == "stag" ? .8 : 1)); body.RX -= (float)(.52 * r); headP.RX -= (float)(.35 * r + .1 * Sin(t * 6) * (1 - r)); tail.RX += (float)(.4 * r); rider.RX += (float)(.42 * r); rider.RZ += (float)(Sin(t * 5) * .06); if (k != "steppe") lance.RX = (float)(-1.0 - .35 * r); else lance.RX -= (float)(.25 * r); return;
            }
            if (k == "hound") { double u = t % 2.4, h = Ease(u / .3) * (1 - Ease((u - 1.6) / .3)), wg = Sin(t * 22); headP.RX = (float)(-.75 * h + .03 * h * wg);  root.Y += (float)(.1 * Math.Abs(Sin(t * 8)) * (1 - h)); return; }
            if (gait != null)
            {   // a great beast tosses its head and stamps
                double u = t % 2.2, r = u < .9 ? Sin(u / .9 * Math.PI) : 0, st = u >= .9 && u < 1.15 ? Sin((u - .9) / .25 * Math.PI) : 0; for (int i = 0; i < 2; i++) { leg[i].RX -= (float)(.85 * r); shin[i].RX += (float)(1.0 * r); } body.RX -= (float)(.2 * r - .05 * st); body.Y += (float)(.17 * r - .05 * st); headP.RX -= (float)(.5 * r - .2 * st); headP.RZ += (float)(.12 * Sin(t * 4)); tail.RZ += (float)(.4 * Sin(t * 5)); wingL.RX -= (float)(.6 * r); return;
            }
            { double u = t % 1.2, j = u < .55 ? Sin(u / .55 * Math.PI) : 0, turn = Sin(t * 2.6); headP.RX -= (float)(.42 * j); root.Y += (float)(j * .24); root.RY += (float)(turn * .3); body.RZ += (float)(.08 * Sin(t * 5.2)); wingL.RZ -= (float)(.25 * j); wingR.RZ += (float)(.25 * j); for (int i = 0; i < 2; i++) tip[i].RX -= (float)(.5 * j); }
        }

        /* ---- the ways down ---- */

        /// <summary>A giant comes down like a tree, his full length to the side d, and turns his face that way: Y(d) * X(a) * Y(-d * what is left), told as X, Y, Z.</summary>
        void Fell(double d, double a, double e)
        {
            d = Math.Atan2(Sin(d), Math.Cos(d)); double g = -d * (1 - e), sd = Sin(d), cd = Math.Cos(d), sa = Sin(a), ca = Math.Cos(a), sg = Sin(g), cg = Math.Cos(g);
            double xz = cd * sg + sd * ca * cg, yz = -sa * cg, zz = -sd * sg + cd * ca * cg, xx = cd * cg - sd * ca * sg, xy = sd * sa; // the turned axes, as far as they are needed
            root.RX = (float)Math.Atan2(-yz, zz); root.RY = (float)Math.Asin(Clamp(xz, -1, 1)); root.RZ = (float)Math.Atan2(-xy, xx);
        }

        /// <summary>X(rx) * Y(ry) * Z(rz) as three rows.</summary>
        static double[] Turned(double rx, double ry, double rz)
        {
            double a = Math.Cos(rx), A = Sin(rx), b = Math.Cos(ry), B = Sin(ry), c = Math.Cos(rz), C = Sin(rz);
            return new[] { b * c, -b * C, B, a * C + A * B * c, a * c - A * B * C, -A * b, A * C - a * B * c, A * c + a * B * C, a * b };
        }

        double offT, offSpin; // how long the horseman has been out of the saddle
        /// <summary>The horse goes down and its rider flies on over its head or shoulder, turns over in the air and lies apart from it. Told in the fighter's own space, then in that of the falling horse.</summary>
        void Thrown(double side, double dt)
        {
            if (offT <= 0) offSpin = (rnd.NextDouble() - .5) * .8; offT += dt; const double air = .62; double u = Math.Min(1, offT / air), slide = 1 - Math.Exp(-Math.Max(0, offT - air) * 7), way = u * .86 + slide * .14, over = hitZ <= .25 && fast < .35 ? -1 : 1; // over: 1 face down over the head, -1 on his back
            double x = -side * ((over > 0 ? 1.7 : 2.4) * way), z = -.08 + (over > 0 ? 1.7 + fast : .25) * way, bump = offT > air ? Math.Max(0, Sin(Math.Min(Math.PI, (offT - air) * 13))) * .1 : 0, y = 1.5 + (.2 - 1.5) * u * u + 1.5 * u * (1 - u) + bump, pitch = over * Math.PI / 2 * Ease(Math.Min(1, u * 1.06)), yaw = (-side * .75 + offSpin) * way;
            double[] w = Turned(0, yaw, 0), p = Turned(pitch, 0, 0), h = Turned(root.RX, root.RY, root.RZ), d = new double[9], r = new double[9];
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) { double s = 0; for (int n = 0; n < 3; n++) s += w[i * 3 + n] * p[n * 3 + j]; d[i * 3 + j] = s; }
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) { double s = 0; for (int n = 0; n < 3; n++) s += h[n * 3 + i] * d[n * 3 + j]; r[i * 3 + j] = s; } // the horse's turn undone
            y -= root.Y; rider.X = (float)(h[0] * x + h[3] * y + h[6] * z); rider.Y = (float)(h[1] * x + h[4] * y + h[7] * z); rider.Z = (float)(h[2] * x + h[5] * y + h[8] * z);
            rider.RX = (float)Math.Atan2(-r[5], r[8]); rider.RY = (float)Math.Asin(Clamp(r[2], -1, 1)); rider.RZ = (float)Math.Atan2(-r[1], r[0]);
            double e = Ease(u); lance.RX = (float)(-.06 + (-1.45 + .06) * e); lance.Z += (float)((over > 0 ? .02 - lance.Z : .1 - lance.Z) * e); // what he held lies along the ground
        }

        double kneel, flung; // kneel: he sinks to his knees before he falls, for so long; flung: how high the blow throws him

        /// <summary>Chosen when he dies: a hard blow throws him, a light one may bring him to his knees first.</summary>
        void ChooseFall(double share)
        {
            kneel = flung = 0; if (rig != "human" || k == "ghost" || k == "genie" || k == "boa" || k == "siren" || k == "walker" || k == "pendulum") return;
            if (share > .45 && !heavy) { flung = Math.Min(.5, .15 + .5 * (share - .3)); fallV = 2.6; } else if (rnd.NextDouble() < (heavy ? .6 : .4)) { kneel = heavy ? .75 : .55; fallBack = 1; fallRoll *= .5; fallV = .5; }
        }
    }
}
