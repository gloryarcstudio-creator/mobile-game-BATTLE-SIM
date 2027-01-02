using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>What he does in a battle between one throw and the next: fetches the next axe and tosses it, lifts a boulder, hauls his rope in, folds a new plane; and what those do who only look on.</summary>
    public sealed partial class FighterMotion
    {
        enum Chore { Axe, Boulder, Net, Haul, Knead, Gather, Puff, Hive, Fold, Falconry, Gum }
        static readonly Dictionary<string, Chore> Chores = new Dictionary<string, Chore>
        {
            ["axer"] = Chore.Axe, ["hurler"] = Chore.Boulder, ["netter"] = Chore.Net, ["hooker"] = Chore.Haul, ["slinger"] = Chore.Knead, ["comet"] = Chore.Gather, ["flamepriest"] = Chore.Gather, ["puffball"] = Chore.Puff, ["spitter"] = Chore.Puff,
            ["bee"] = Chore.Hive, ["planer"] = Chore.Fold, ["falcon"] = Chore.Falconry, ["gummer"] = Chore.Gum
        };
        static readonly HashSet<string> Onlookers = new HashSet<string> { "healer", "enchant", "gardener", "tuner", "tidepriest", "dawn", "necro", "shaman", "weaver", "sunpriest", "clock", "gatekeeper", "icewitch" }; // those with a free left hand who stand behind the others

        double cdTop, cdLast, chore, watching, urge, show, fret; int choreKind = -1;
        /// <summary>How much of him is given to getting ready for the next throw: 0 to 1.</summary>
        public double Readying { get; private set; }

        /// <summary>A point over the ground told in the space of his leaning body.</summary>
        Vec InBody(Vec p) => Axes.Of(body).In(p - Place(body));
        /// <summary>The same way in the space of his right forearm.</summary>
        Vec AtHand(Vec way) => Axes.Of(armR).Out(Axes.Of(elbR)).In(Axes.Of(body).In(way));

        void Between(Fighter f, double dt)
        {
            Readying = 0; if (f.Cd > cdLast + .05) cdTop = f.Cd; cdLast = f.Cd;
            if (choreKind == -1) choreKind = Chores.TryGetValue(k, out var c) ? (int)c : Onlookers.Contains(k) ? 100 : 101; if (choreKind == 101) return;
            bool able = Fit(f) && !joyful && !dead && atk <= 0 && special <= 0 && f.FearT <= 0 && f.Daze <= 0 && f.Arc == null && !(f.GrabT > 0) && !f.Hold;
            if (choreKind == 100) { Onlook(f, able, dt); return; }
            bool line = choreKind == (int)Chore.Haul && f.HookOut; chore = Clamp(chore + (able && v < .5 && (cdTop > 1.5 || line) ? dt : -dt) * 2.8);
            double late = choreKind == (int)Chore.Gum || choreKind == (int)Chore.Puff || choreKind == (int)Chore.Falconry ? .7 * Math.Abs(Math.Sin(born * 7.7)) * Clamp(cdTop - 1.9) : 0, gone = cdTop - f.Cd - late, left = f.Cd, e = Ease(chore) * (line ? Ease(gone / .25) : Ease((gone - .25) / .3) * Ease((left - .32) / .33)), u = Clamp((gone - .25) / Math.Max(.4, cdTop - late - .57)); if (e < .002) return;
            Readying = e; Keep(); Turns(0); Prepare((Chore)choreKind, gone, u, line); Turns(4); Mix(e); Blend(armL, 0, e); Blend(elbL, 1, e); if (choreKind != (int)Chore.Axe && choreKind != (int)Chore.Net) { Blend(armR, 2, e); Blend(elbR, 3, e); } /* over the shoulder it is the long way */ Plant();
        }

        readonly float[] turns = new float[32];
        /// <summary>The turns of both arms, kept before and after: an arm brought to a point must go the short way, or it whips round.</summary>
        void Turns(int at)
        {
            Turn(armL.RX, armL.RY, armL.RZ, out turns[at * 4], out turns[at * 4 + 1], out turns[at * 4 + 2], out turns[at * 4 + 3]); at++; Turn(elbL.RX, elbL.RY, elbL.RZ, out turns[at * 4], out turns[at * 4 + 1], out turns[at * 4 + 2], out turns[at * 4 + 3]); at++;
            Turn(armR.RX, armR.RY, armR.RZ, out turns[at * 4], out turns[at * 4 + 1], out turns[at * 4 + 2], out turns[at * 4 + 3]); at++; Turn(elbR.RX, elbR.RY, elbR.RZ, out turns[at * 4], out turns[at * 4 + 1], out turns[at * 4 + 2], out turns[at * 4 + 3]);
        }
        void Blend(Pose p, int n, double share)
        {
            if (share > .999) return; int a = n * 4, b = a + 16; double dot = 0; for (int i = 0; i < 4; i++) dot += turns[a + i] * turns[b + i]; double v = dot < 0 ? -share : share, o = 1 - share, x = turns[a] * o + turns[b] * v, y = turns[a + 1] * o + turns[b + 1] * v, z = turns[a + 2] * o + turns[b + 2] * v, w = turns[a + 3] * o + turns[b + 3] * v, l = 1 / Math.Sqrt(x * x + y * y + z * z + w * w + 1e-12); x *= l; y *= l; z *= l; w *= l;
            Set(p, new Axes(new Vec(1 - 2 * (y * y + z * z), 2 * (x * y + w * z), 2 * (x * z - w * y)), new Vec(2 * (x * y - w * z), 1 - 2 * (x * x + z * z), 2 * (y * z + w * x)), new Vec(2 * (x * z + w * y), 2 * (y * z - w * x), 1 - 2 * (x * x + y * y))), 1);
        }

        /// <summary>t: seconds since the last throw, u: how far he has got with getting ready (0 to 1). The new one is in his hand from about .4 on.</summary>
        void Prepare(Chore what, double t, double u, bool line)
        {
            double high = Model.Bones[Model.Find("armR")].Pos[1], z = .36; double S(double a, double b) => Ease((u - a) / (b - a));
            switch (what)
            {
                case Chore.Axe:
                {   // over his shoulder for the next one; it goes once round in the air and back into his hand
                    double back = S(0, .22) * (1 - S(.26, .47)), v = Clamp((u - .46) / .3), air = 4 * v * (1 - v), ready = S(.36, .46); Arm(armR, elbR, -.9 - 3.9 * back, 1.1 + 1.0 * back); armR.RZ = (float)(.12 - .2 * back); body.RY += (float)(-.3 * back + .1 * ready); head.RY += (float)(.35 * back); head.RX -= (float)(.35 * air); Knees(.5 * Math.Max(0, .3 - v) * ready + .3 * Ease((v - .75) * 4) * (1 - Ease((u - .78) * 8)));
                    armR.RX -= (float)(.25 * air * (v < .5 ? 1 : .6)); Point(.2, ready); var d = AtHand(new Vec(0, .62 * air, 0)); wriR.X += (float)d.X; wriR.Y += (float)d.Y; wriR.Z += (float)d.Z; wriR.RX -= (float)(Math.PI * 2 * v); if (v >= 1) wriR.RX += (float)(Math.PI * 2); Arm(armL, elbL, -.45, .9); break;
                }
                case Chore.Boulder:
                {   // he stoops for the next rock, lifts it to his chest and weighs it
                    double down = S(0, .3) * (1 - S(.4, .66)), bob = S(.66, .76) * Math.Abs(Sin(t * 6)) * .05; body.RX += (float)(.95 * down); Footed(.95 * down, 0); Knees(1.5 * down); head.RX -= (float)(.25 * down); Set1(new Vec(.16, .18, .62), new Vec(.13, high - .2 + bob, z + .1), down, out var at); Hand(armR, elbR, at, new Vec(.9, -.3, -.5), 1); Hand(armL, elbL, at + new Vec(-.34, 0, .03), new Vec(-.9, -.3, -.5), 1); break;
                }
                case Chore.Net:
                {   // over his shoulder for a new net; he shakes it out between his hands
                    double back = S(0, .18) * (1 - S(.28, .46)), open = S(.4, .56), shake = Sin(t * 17) * .05 * open; Arm(armR, elbR, -.8 - 4.0 * back, 1 + 1.1 * back); armR.RZ = (float)(.1 - .2 * back); body.RY -= (float)(.28 * back); head.RY += (float)(.3 * back); head.RX += (float)(.2 * open);
                    Hand(armR, elbR, new Vec(.27 + .04 * open, high - .2 + shake, z + .04), new Vec(.9, -.5, -.3), open); Hand(armL, elbL, new Vec(-.3, high - .2 - shake, z + .04), new Vec(-.9, -.5, -.3), Math.Max(open, .5 * back)); break;
                }
                case Chore.Haul:
                {   // hand over hand he takes the rope in
                    double swing = line ? 1 : 1 - S(.5, .7), p = t * 1.7; Vec Pull(double a, double side) { a -= Math.Floor(a); bool on = a < .5; double q = on ? Ease(a * 2) : Ease(2 - a * 2); return new Vec(side * (.05 + .1 * q), high - .12 - .12 * q + (on ? 0 : .13 * Sin((a * 2 - 1) * Math.PI)), .55 - .4 * q); }
                    Hand(armR, elbR, Pull(p, 1), new Vec(.8, -.6, -.5), swing); Hand(armL, elbL, Pull(p + .5, -1), new Vec(-.8, -.6, -.5), swing); double rock = Sin(p * Math.PI * 2) * swing; body.RX -= (float)(.1 * swing - .05 * rock); Footed(-.1 * swing + .05 * rock, 0); body.RY += (float)(.14 * rock); Knees(.55 * swing); head.RX += (float)(.08 * swing); break;
                }
                case Chore.Knead:
                {   // a new glob rolled between the palms
                    double a = t * 8.5, r = .065, gaze = .28; Hand(armR, elbR, new Vec(.07 + r * Math.Cos(a), high - .17 + .03 * u, z - .02 + r * Sin(a)), new Vec(.9, -.5, -.3), 1); Hand(armL, elbL, new Vec(-.07 - r * Math.Cos(a), high - .19 - .03 * u, z - .02 - r * Sin(a)), new Vec(-.9, -.5, -.3), 1); body.RZ += (float)(.045 * Math.Cos(a * .5)); body.RY += (float)(.05 * Sin(a * .5)); head.RX += (float)gaze; head.RZ += (float)(.07 * Sin(a * .5)); Knees(.2 + .2 * Math.Abs(Sin(a * .5))); break;
                }
                case Chore.Gather:
                {   // the free hand draws power out of the air, wider and wider, and lifts it
                    double a = t * 5.2, r = .06 + .1 * u, up = S(.45, 1); var at = new Vec(-.24 + r * Math.Cos(a), high - .06 + .3 * up, z + .06 + r * Sin(a)); Hand(armL, elbL, at, new Vec(-.9, -.6, -.2), 1); head.RY -= (float)(.28 * (1 - up)); head.RX += (float)(.14 - .36 * up); body.RX -= (float)(.07 * up); Footed(-.07 * up, 0); body.RZ += (float)(.035 * Math.Cos(a)); break;
                }
                case Chore.Puff:
                {   // he draws breath, gasp after gasp, until he is round
                    double n = u * 3, gasp = Math.Floor(n), full = Math.Min(1, (gasp + Ease((n - gasp) * 2.2)) / 3), pull = Ease((n - gasp) * 2.2) * (1 - Ease((n - gasp - .45) * 2.5)); body.SX *= (float)(1 + .15 * full); body.SZ *= (float)(1 + .17 * full); body.SY *= (float)(1 + .035 * full + .02 * pull); Arm(armL, elbL, -.15 - .25 * pull, .35); Arm(armR, elbR, -.15 - .25 * pull, .35); armL.RZ = (float)(-.15 - .5 * full); armR.RZ = (float)(.15 + .5 * full); body.RX -= (float)(.1 * full + .06 * pull); Footed(-.1 * full - .06 * pull, 0); head.RX -= (float)(.2 * pull); break;
                }
                case Chore.Hive:
                {   // a new hive from his back; he puts his ear to it, then wakes them with a shake
                    double back = S(0, .18) * (1 - S(.36, .44)), ear = S(.42, .5) * (1 - S(.64, .72)), stir = S(.66, .74), shake = Sin(t * 24) * .045 * stir; Arm(armR, elbR, -.6 + 1.15 * back, .7 + .5 * back); armR.RZ = (float)(.1 + .2 * back); body.RY -= (float)(.32 * back);
                    double held = S(.38, .46); Hand(armR, elbR, new Vec(.3 * ear + .15 * (1 - ear), high + .12 * ear - .18 * (1 - ear) + shake, .2 * ear + (z + .04) * (1 - ear)), new Vec(.9, -.5, -.3), held); Hand(armL, elbL, new Vec(-.15 - .05 * ear, high - .2 + shake, z + .02), new Vec(-.9, -.5, -.3), stir); head.RZ -= (float)(.3 * ear); head.RX += (float)(.1 * ear + .16 * stir); head.RY += (float)(.3 * ear + .1 * back); body.RZ -= (float)(.06 * ear); break;
                }
                case Chore.Fold:
                {   // crease after crease in the next sheet, then a breath on its nose
                    double n = t * 2.3, s = n - Math.Floor(n), run = Ease(s * 1.6), blow = S(.72, .82) * (1 - S(.94, 1)), side = Math.Floor(n) % 2 < 1 ? 1 : -1; var page = new Vec(.02, high - .2 + .2 * blow, z); Hand(armL, elbL, page + new Vec(-.1 + .03 * side * (1 - blow), 0, 0), new Vec(-.9, -.5, -.3), 1); Hand(armR, elbR, page + new Vec(.08, .03, (-.1 + .2 * run) * side * (1 - blow)), new Vec(.9, -.5, -.3), 1); head.RX += (float)(.34 - .22 * blow); head.RZ += (float)(.08 * side * (1 - blow)); body.RX += (float)(.06 - .1 * blow * (1 - Ease((u - .85) * 9))); break;
                }
                case Chore.Falconry:
                {   // he follows his bird from under his hand, and strokes it when it is back
                    double off = 1 - S(.42, .54), seek = Sin(t * 1.9); head.RX -= (float)(.3 * off); head.RY += (float)(.5 * seek * off); body.RY += (float)(.14 * seek * off); var glove = Place(armR) + Axes.Of(armR).Out(Place(elbR) + Axes.Of(elbR).Out(new Vec(0, -.28, 0))); double pet = 1 - off; Hand(armL, elbL, new Vec(-.1, high + .44, .3) * off + (glove + new Vec(-.13, .2 + .06 * Sin(t * 5.5), -.06)) * pet, new Vec(-1, -.2 - .4 * pet, .1 - .2 * pet), 1); head.RY += (float)(.3 * pet); head.RZ -= (float)(.12 * pet); armR.RX += (float)(.2 * pet); break;
                }
                case Chore.Gum:
                {   // hands on his hips, chewing, tapping a foot; he leans back as the bubble grows
                    double big = S(.55, 1); armL.RX = armR.RX = .1f; armL.RZ = -.95f; armR.RZ = .95f; elbL.RX = elbR.RX = -.35f; elbL.RZ = 1.75f; elbR.RZ = -1.75f; head.RZ += (float)(.09 * Sin(t * 6) * (1 - big)); head.RX += (float)(.04 * Sin(t * 12) - .2 * big); body.RZ += (float)(.06 * Sin(t * 3) * (1 - big)); body.RX -= (float)(.1 * big); Footed(-.1 * big, 0); legL.RX -= (float)(.14 * Math.Max(0, Sin(t * 12)) * (1 - big)); break;
                }
            }
            void Set1(Vec ground, Vec chestHigh, double low, out Vec at) => at = InBody(ground) * low + chestHigh * (1 - low);
        }

        /// <summary>A helper with nobody to help for the moment does not stand like a post: he urges the others on, points out the foe, or cannot bear to look.</summary>
        void Onlook(Fighter f, bool able, double dt)
        {
            watching = able && v < .4 && wind < .1 ? watching + dt : 0; double at = idle / 1.9 + born * .377, n = Math.Floor(at), h = Math.Sin(n * 12.9898 + born * 78.233) * 43758.5453; h -= Math.Floor(h); bool on = watching > .7;
            urge = To(urge, on && h < .28 ? 1 : 0, dt, 5); show = To(show, on && h >= .28 && h < .5 ? 1 : 0, dt, 5); fret = To(fret, on && h >= .5 && h < .7 ? 1 : 0, dt, 5); double most = Math.Max(urge, Math.Max(show, fret)); if (most < .01) return;
            double high = Model.Bones[Model.Find("armL")].Pos[1], beat = Sin(idle * 9 * each), sway = Sin(idle * 2.1); clutch *= 1 - most;
            if (urge > .01) { double e = Ease(urge); Hand(armL, elbL, new Vec(-.36, high + .34 + .09 * beat, .16), new Vec(-.9, -.4, -.1), e); body.RX += (float)(.05 * e * beat); Footed(.05 * e * beat, 0); head.RX -= (float)(.1 * e); Readying = e; } // the fist goes up and down
            if (show > .01) { double e = Ease(show); Hand(armL, elbL, new Vec(-.18 + .12 * sway, high + .04, .58), new Vec(-.6, -.8, 0), e); body.RY += (float)(.12 * e); head.RY += (float)(.16 * sway * e - .1 * e); body.RX += (float)(.06 * e); Footed(.06 * e, 0); Readying = Math.Max(Readying, e); } // there they are
            if (fret > .01) { double e = Ease(fret); Hand(armL, elbL, new Vec(-.1, high + .17, .31), new Vec(-.7, -.9, 0), e); head.RZ += (float)(.13 * e); head.RY += (float)(.12 * Sin(idle * 5.5) * e); body.RZ += (float)(.03 * sway * e); Readying = Math.Max(Readying, e); } // a hand to the cheek, shaking his head
        }
    }
}
