using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- what beasts do while they wait: each after its own kind ---- */

        static readonly Dictionary<string, Fidget[]> Ways = new Dictionary<string, Fidget[]>
        {
            ["hound"] = new[] { Fidget.Sit, Fidget.Itch, Fidget.Bow, Fidget.Track, Fidget.Sit, Fidget.Shake },
            ["rider"] = new[] { Fidget.Graze, Fidget.Nip, Fidget.Paw, Fidget.Graze }, ["steppe"] = new[] { Fidget.Graze, Fidget.Nip, Fidget.Paw, Fidget.Graze },
            ["stag"] = new[] { Fidget.Graze, Fidget.Listen, Fidget.Nip, Fidget.Paw, Fidget.Graze },
            ["beast"] = new[] { Fidget.Kneel, Fidget.Paw, Fidget.Shake, Fidget.Kneel }, ["mammoth"] = new[] { Fidget.Dust, Fidget.Trumpet, Fidget.Shake, Fidget.Dust },
            ["basilisk"] = new[] { Fidget.Bask, Fidget.Yawn, Fidget.Bask, Fidget.Shake }, ["griffin"] = new[] { Fidget.Preen, Fidget.Spread, Fidget.Sit, Fidget.Preen, Fidget.Shake },
            ["dragon"] = new[] { Fidget.Spread, Fidget.Shake }, ["drakeling"] = new[] { Fidget.Spread, Fidget.Shake },
            ["ant"] = new[] { Fidget.Clean, Fidget.Rear, Fidget.Clean }, ["beetle"] = new[] { Fidget.Clean, Fidget.Rear }, ["queen"] = new[] { Fidget.Clean }, ["cicada"] = new[] { Fidget.Clean }, ["sprayer"] = new[] { Fidget.Clean, Fidget.Rear },
            ["wasp"] = new[] { Fidget.Clean, Fidget.Dart }, ["mosquito"] = new[] { Fidget.Clean, Fidget.Dart }, ["kraken"] = new[] { Fidget.Wave }, ["sandworm"] = new[] { Fidget.Listen },
            ["slime"] = new[] { Fidget.Bob, Fidget.Tall, Fidget.Melt }, ["slimelet"] = new[] { Fidget.Bob, Fidget.Tall }, ["jking"] = new[] { Fidget.Bob, Fidget.Tall, Fidget.Melt }, ["droplet"] = new[] { Fidget.Bob, Fidget.Tall, Fidget.Melt }, ["mimic"] = new[] { Fidget.Bob }, ["studen"] = new[] { Fidget.Bob, Fidget.Tall, Fidget.Melt },
        };
        static readonly Dictionary<Fidget, double> Spells = new Dictionary<Fidget, double>
        {
            [Fidget.Sit] = 6, [Fidget.Itch] = 3.6, [Fidget.Bow] = 2.8, [Fidget.Track] = 4, [Fidget.Graze] = 6.5, [Fidget.Nip] = 3, [Fidget.Listen] = 3.2, [Fidget.Kneel] = 4.4, [Fidget.Dust] = 4.2, [Fidget.Trumpet] = 2.8,
            [Fidget.Bask] = 7, [Fidget.Yawn] = 2.8, [Fidget.Preen] = 4, [Fidget.Spread] = 3, [Fidget.Clean] = 4, [Fidget.Rear] = 3, [Fidget.Dart] = 2.6, [Fidget.Wave] = 3.6, [Fidget.Tall] = 2.8, [Fidget.Melt] = 5,
        };

        readonly int[] legAt = { -2, -2, -2, -2 }; readonly double[] stepZ = new double[4]; static readonly Dictionary<string, double[][]> Hoofs = new Dictionary<string, double[][]>(); double[][] hoof; readonly double[] edge = new double[4]; double tick;

        /// <summary>How far below the end of a lower leg its foot reaches when the leg is turned so far from upright: a hoof on its edge, a paw on its toes.</summary>
        double Hoof(int i, double turn)
        {
            if (hoof == null && !Hoofs.TryGetValue(k, out hoof)) // reckoned once for all of a kind
            {
                hoof = new double[4][]; var m = Model.Fine; for (int l = 0; l < 4; l++)
                {
                    int b = Model.Find("shin" + l), a = Model.Find("leg" + l); double y0 = Model.Bones[a].Pos[1] + Model.Bones[b].Pos[1], z0 = Model.Bones[a].Pos[2] + Model.Bones[b].Pos[2]; hoof[l] = new double[33];
                    for (int j = 0; j < 33; j++) { double q = (j - 16) * .125, c = Math.Cos(q), s = Sin(q), far = 0; for (int v = 0; v < m.Count; v++) if (m.Bone0[v] == b) far = Math.Max(far, (y0 - m.Pos[v * 3 + 1]) * c + (m.Pos[v * 3 + 2] - z0) * s); hoof[l][j] = far - y0 * c; }
                    double level = hoof[l][16]; for (int j = 0; j < 33; j++) hoof[l][j] -= level;
                }
                Hoofs[k] = hoof;
            }
            double at = Clamp(turn / .125 + 16, 0, 31.999); int n = (int)at; return hoof[i][n] + (hoof[i][n + 1] - hoof[i][n]) * (at - n);
        }

        /// <summary>The body of a beast is tipped (nose down), raised and moved ahead, and its feet stay where they stand, or stepZ from there: every leg folds as far as it must. sits: the hind knees go forward, as on a dog that sits down.</summary>
        void Stances(double tip, double up, double ahead, double share, bool sits = false)
        {
            body.RX += (float)tip; body.Y += (float)up; body.Z += (float)ahead; if (shin[0] == none) return;
            double turn = body.RX, c = Math.Cos(turn), s = Sin(turn), by = body.Y, bz = body.Z;
            for (int i = 0; i < 4; i++)
            {
                if (legAt[i] < -1) legAt[i] = Model.Find("leg" + i); var hip = Model.Bones[legAt[i]].Pos; double u = -Model.Bones[Model.Find("shin" + i)].Pos[1], w = hip[1] - u;
                double y = by + hip[1] * c - hip[2] * s, dz = hip[2] + stepZ[i] - (bz + hip[1] * s + hip[2] * c), dy = Math.Max(.3 * w, y - edge[i]), d = Clamp(Math.Sqrt(dy * dy + dz * dz), Math.Abs(u - w) + .25 * w, (u + w) * .9999), lean = Math.Atan2(-dz, dy); bool back = i > 1 && !sits;
                double at = Math.Acos(Clamp((u * u + d * d - w * w) / (2 * u * d), -1, 1)), knee = Math.PI - Math.Acos(Clamp((u * u + w * w - d * d) / (2 * u * w), -1, 1)), first = back ? lean + at : lean - at, then = back ? -knee : knee;
                edge[i] = To(edge[i], i < 2 && (sits || k == "griffin") ? 0 : Math.Min(Hoof(i, first + then), .4 * w) * share, tick, 14); // the foot is not level when the leg is folded: so much the less is left for the leg
                leg[i].RX += (float)((first - turn - leg[i].RX) * share); shin[i].RX += (float)((then - shin[i].RX) * share);
            }
        }

        /// <summary>He sits down on his hind quarters, the fore legs straight under him. Gives how far he is tipped back.</summary>
        double Sits(double e, double share)
        {
            var fore = Model.Bones[Model.Find("leg0")].Pos; double high = fore[1], zf = fore[2], zr = Model.Bones[Model.Find("leg2")].Pos[2], tip = Math.Asin(Math.Min(.7, .7 * high / (zf - zr))), c = Math.Cos(tip), s = Sin(tip); stepZ[2] = stepZ[3] = .3 * high * e;
            Stances(-tip * e, (.985 * high - high * c - zf * s) * e, (zf + high * s - zf * c) * e, share, true); return tip;
        }

        double Gladly => joyful ? Ease(glad) : 1; // these bones have a motion of their own and are left out of the blend into his joy: they come into it here
        void Gapes(double open) { open *= Gladly; if (jaw != null && jaw != none) jaw.RX += (float)(.75 * open); }
        void Wags(double by) { by *= Gladly; if (tl[0] != none) for (int i = 0; i < 3; i++) tl[i].RY += (float)by; else tail.RZ += (float)(2 * by); }

        void Beastly(double t, double dt)
        {
            tick = dt; if (t <= dt) for (int i = 0; i < 4; i++) edge[i] = 0;
            double L = restLen, e = Ease(t / .6) * Ease((L - t) / .6), firm = Ease(e * 3), side = Sin(born * 2.7 + 1) > 0 ? 1 : -1; for (int i = 0; i < 4; i++) stepZ[i] = 0;
            double At(double from, double to, double soft) => Ease((t - from) / soft) * Ease((to - t) / soft); // a part of the time
            switch (habit)
            {
                case Fidget.Sit:
                {   // sits down, looks about with his head aside, sweeps the ground with his tail
                    double tip = Sits(e, firm); leg[2].RZ -= (float)(.16 * e); leg[3].RZ += (float)(.16 * e);
                    double tilt = At(1.4, 2.8, .25) - At(3.4, 4.8, .25); headP.RX += (float)(.88 * tip * e - .06 * Sin(t * 1.6) * e); headP.RZ += (float)(.34 * tilt * side); headP.RY += (float)(.3 * tilt * side); Wags(.3 * e * Sin(t * 9) * (k == "hound" ? 1 : .3)); if (k == "hound") Gapes(e * (.28 + .1 * Sin(t * 15)) * (1 - Math.Abs(tilt))); return; // pants, and shuts his mouth to listen
                }
                case Fidget.Itch:
                {   // sits and scratches himself behind the ear with a hind leg
                    double up = At(.5, L - .5, .42), beat = Sin(t * 30); int w = side > 0 ? 3 : 2; Sits(e, firm);
                    leg[w].RX += (float)((-2.45 + .12 * beat - leg[w].RX) * up); shin[w].RX += (float)((.15 + .4 * beat - shin[w].RX) * up); leg[w].RZ += (float)(.2 * side * up); body.RZ -= (float)(.16 * side * up); headP.RX += (float)((.54 + .24 * up) * e); headP.RZ -= (float)((.55 + .05 * beat) * side * up); headP.RY += (float)(.35 * side * up); drowsy = .9 * up; return;
                }
                case Fidget.Bow:
                {   // stretches: the breast to the ground, the rump high, and a yawn
                    double high = Model.Bones[Model.Find("leg0")].Pos[1], q = e * (.9 + .1 * Sin(t * 2.2)), wide = At(.7, L - .7, .5); stepZ[0] = stepZ[1] = .42 * high * e; Stances(.42 * q, -.1 * high * q, -.25 * high * q, firm); headP.RX -= (float)(.75 * q + .2 * wide); Gapes(1.2 * wide); drowsy = wide; Wags(.18 * Sin(t * 8) * e); return;
                }
                case Fidget.Track:
                {   // the nose to the ground, along a trail
                    double high = Model.Bones[Model.Find("leg0")].Pos[1], sweep = Sin(t * 2.3); stepZ[0] = .2 * high * e; Stances(.16 * e, -.07 * high * e, 0, firm); headP.RX += (float)((.62 + .07 * Sin(t * 19) * (sweep > 0 ? 1 : .2)) * e); headP.RY += (float)(.5 * sweep * e); body.RY += (float)(.08 * sweep * e); Wags(.12 * Sin(t * 5) * e); return;
                }
                case Fidget.Graze:
                {   // one fore leg set ahead, the neck down; he plucks, chews, lifts his head to look, and goes on
                    double high = Model.Bones[Model.Find("leg0")].Pos[1], look = At(3.1, 4.5, .45), q = e * (1 - .55 * look), pluck = Math.Max(0, Sin(t * 5.2)) * (1 - look); int w = side > 0 ? 0 : 1; stepZ[w] = .3 * high * e; stepZ[1 - w] = -.14 * high * e;
                    Stances(.2 * e, -.04 * high * e, -.04 * high * e, firm); rider.RX -= (float)(.17 * e); headP.RX += (float)((1.42 - .09 * pluck) * q); headP.RZ += (float)(.12 * pluck * side * q); headP.RY += (float)(.35 * look * side * e); Gapes(e * (.16 + .16 * Sin(t * (look > .5 ? 13 : 10)))); Wags(.5 * e * Sin(t * 7) * Math.Max(0, Sin(t * 1.3))); return;
                }
                case Fidget.Nip:
                {   // bites at a fly on his flank
                    double q = Ease(t / .5) * Ease((L - t) / .5), n = At(.5, L - .6, .15) * Sin(t * 22); headP.RY += (float)(1.35 * side * q); headP.RX += (float)((.5 + .07 * n) * q); headP.RZ += (float)(.2 * side * q); body.RY += (float)(.1 * side * q); Wags(.4 * q * Sin(t * 11)); Gapes(.3 * q * (1 + n)); return;
                }
                case Fidget.Listen:
                {
                    if (k == "sandworm") { body.Y += (float)(.25 * e); headP.Y += (float)(.35 * e); headP.RX -= (float)(.35 * e); headP.RY += (float)(.9 * Sin(t * 2) * e); return; } // rises and turns its blind head to and fro
                    double a = At(.4, 1.5, .18), b = At(1.7, 2.8, .18); headP.RX -= (float)(.2 * e); headP.RY += (float)(.62 * side * (a - b)); body.Y += (float)(.0 * e); Ear(-.5 * e); leg[side > 0 ? 0 : 1].RX -= (float)(.5 * e); shin[side > 0 ? 0 : 1].RX += (float)(.95 * e); return; // stock-still, a hoof in the air
                }
                case Fidget.Kneel:
                {   // down on his fore knees, rubs his horns on the ground
                    double high = Model.Bones[Model.Find("leg0")].Pos[1], rub = At(.8, L - .8, .3) * Sin(t * 6.5); stepZ[0] = stepZ[1] = -.1 * high * e; Stances(.34 * e, -.16 * high * e, -.08 * high * e, firm); headP.RX += (float)(.34 * e); headP.RZ += (float)(.3 * rub); headP.RY += (float)(.24 * rub); body.RZ += (float)(.03 * rub); Wags(.2 * Sin(t * 5) * e); return;
                }
                case Fidget.Dust:
                {   // takes up dust with his trunk and throws it over his back
                    double dip = At(0, 1.9, .5), toss = At(1.7, 3.3, .35); headP.RX += (float)(.2 * dip - .34 * toss); wingL.RX += (float)((.35 + .12 * Sin(t * 7)) * dip - 2.5 * toss); nose1.RX += (float)(.25 * dip + .1 * toss); nose2.RX += (float)((.7 + .3 * Sin(t * 7)) * dip + .1 * toss); Ear(.5 * toss); body.RZ += (float)(.03 * Sin(t * 3) * e); drowsy = .9 * toss; return;
                }
                case Fidget.Trumpet:
                {
                    double q = At(.1, L - .1, .5), ring = q * Sin(t * 26) * .05; headP.RX -= (float)(.42 * q); wingL.RX -= (float)(1.9 * q + ring); nose2.RX += (float)(.5 * q + ring); Ear(.95 * q); leg[1].RX -= (float)(.75 * q); shin[1].RX += (float)(1.05 * q); return; // a fore leg up, ears wide
                }
                case Fidget.Bask:
                {   // lies down flat in the sun, his eyes shut, only the tail stirs
                    double high = Model.Bones[Model.Find("leg0")].Pos[1], q = Ease(t / .9) * Ease((L - t) / .9), br = Sin(t * 2.4) * q; body.Y -= (float)(.31 * high * q); for (int i = 0; i < 4; i++) { leg[i].RZ += (float)((i % 2 == 0 ? -.95 : .95) * q); leg[i].RX += (float)((i < 2 ? -.3 : .25) * q); shin[i].RX += (float)((i < 2 ? .2 : -.2) * q); } headP.RX += (float)(.1 * q); body.SY *= (float)(1 + .02 * br); body.SX *= (float)(1 + .025 * br); Wags(.14 * Sin(t * 1.5) * q); drowsy = Math.Max(0, q * 1.1 - .1) * (1 - At(3.4, 4.3, .2)); return;
                }
                case Fidget.Yawn:
                {
                    double q = At(.3, L - .3, .6); Stances(-.1 * q, 0, .03 * q, firm); headP.RX -= (float)(.42 * q); headP.RZ += (float)(.12 * Sin(t * 4) * q); Gapes(1.15 * q); drowsy = q; return;
                }
                case Fidget.Preen:
                {   // the beak under a half-lifted wing, feather by feather
                    double q = At(.1, L - .1, .5), n = At(.6, L - .7, .2) * Sin(t * 17); var wing = side > 0 ? wingR : wingL; wing.RZ += (float)(.3 * side * q); wing.RY -= (float)(.3 * side * q); headP.RY += (float)(2.05 * side * q); headP.RX += (float)((.12 + .09 * n + .2 * Sin(t * 1.7)) * q); headP.RZ += (float)(.2 * side * q); Gapes(.25 * q * (1 + n)); drowsy = .5 * q; return;
                }
                case Fidget.Spread:
                {   // opens his wings as far as they go, shakes them and lays them together again
                    double q = At(.1, L - .5, .6), n = At(.9, L - 1, .2) * Sin(t * 20); wingL.RY += (float)(.95 * q); wingR.RY -= (float)(.95 * q); wingL.RZ -= (float)((.3 + .09 * n) * q); wingR.RZ += (float)((.3 + .09 * n) * q); headP.RX -= (float)(.3 * q); Gapes(.8 * q); drowsy = .7 * q; if (shin[0] != none) Stances(-.08 * q, 0, .02 * q, firm); else body.RX -= (float)(.05 * q); return;
                }
                case Fidget.Clean:
                {   // draws his feelers through his fore legs; a flier rubs them together
                    double s = Sin(t * 8), c = Math.Cos(t * 8); bool flies = k == "wasp" || k == "mosquito";
                    if (flies) { leg[0].RX += (float)((-.75 + .22 * s) * e); leg[1].RX += (float)((-.75 - .22 * s) * e); leg[0].RZ += (float)(.3 * e); leg[1].RZ -= (float)(.3 * e); headP.RX += (float)((.2 + .05 * s) * e); return; }
                    bool one = At(0, L / 2, .25) > .5; double l = At(.1, L / 2, .3), r = At(L / 2, L - .1, .3), low = k == "queen" ? .5 : 1; body.RX += (float)(.05 * e);
                    Wipe(0, l * low, s); Wipe(1, r * low, s); headP.RZ += (float)(.3 * (l - r)); headP.RX += (float)((.12 + .05 * s) * e); headP.RY -= (float)(.2 * (l - r)); wipeL = l * (.5 + .25 * s); wipeR = r * (.5 + .25 * s); return;
                }
                case Fidget.Rear:
                {   // up on the hind legs to look out over the others
                    double q = At(0, L, .5), tip = (k == "beetle" || k == "sprayer" ? .24 : .4) * q; body.RX -= (float)tip; body.Y += (float)(.06 * q); leg[2].RX += (float)tip; leg[3].RX += (float)tip; if (k != "sprayer") { wingL.RX += (float)tip; wingR.RX += (float)tip; } for (int i = 0; i < 2; i++) leg[i].RX -= (float)((.3 + .16 * Sin(t * 6 + i * 2.2)) * q); headP.RX += (float)(.6 * tip); headP.RY += (float)(.5 * Sin(t * 2.2) * q); return;
                }
                case Fidget.Dart:
                {   // hangs in the air, and is suddenly somewhere else
                    double a = Ease((t - .2) / .16) - Ease((t - 1) / .16), b = Ease((t - 1) / .16) - Ease((t - 1.9) / .2), go = Math.Exp(-Math.Pow((t - .28) * 9, 2)) - 2 * Math.Exp(-Math.Pow((t - 1.08) * 9, 2)) + Math.Exp(-Math.Pow((t - 2) * 8, 2)); body.X += (float)(.3 * side * (a - b)); body.Y += (float)(.14 * a - .08 * b); body.RZ -= (float)(.4 * side * go); return;
                }
                case Fidget.Wave:
                {   // one arm after the other goes up and curls
                    for (int i = 0; i < 2; i++) { double q = At(i * 1.2, 2.3 + i * 1.2, .5); leg[i].RX -= (float)(.75 * q); tip[i].RX -= (float)((.5 + .35 * Sin(t * 5)) * q); tip[i].RY += (float)(.5 * Sin(t * 6) * q); } headP.RZ += (float)(.1 * Sin(t * 3) * e); headP.SY *= (float)(1 + .06 * e); return;
                }
                case Fidget.Bob:
                {   // a hop on the spot
                    double u = t % 1.1 / 1.1, j = u < .5 ? Sin(u / .5 * Math.PI) : 0, q = u >= .5 ? Sin((u - .5) / .5 * Math.PI) : 0, f = Ease(t / .35) * (1 - Ease((t - L + .4) / .4)); root.Y += (float)(.22 * j * f); body.SX *= (float)(1 + (.12 * q - .07 * j) * f); body.SZ *= (float)(1 + (.12 * q - .07 * j) * f); body.SY *= (float)(1 + (.12 * j - .14 * q) * f); return;
                }
                case Fidget.Tall:
                {   // draws himself up thin and looks round, then drops back and trembles
                    double q = At(.1, 1.9, .4), down = t > 1.8 ? Sin((t - 1.8) * 19) * Math.Exp(-(t - 1.8) * 4.5) * Ease((L - t) / .2) : 0; body.SY *= (float)(1 + .3 * q - .12 * down); body.SX *= (float)(1 - .13 * q + .08 * down); body.SZ *= (float)(1 - .13 * q + .08 * down); body.RY += (float)(.55 * Sin((t - .3) * 3.6) * q); return;
                }
                case Fidget.Melt:
                {   // runs out flat and dozes; bubbles of breath lift him
                    double q = Ease(t / 1.4) * Ease((L - t) / .45), br = .03 * Sin(t * 3) * q; body.SY *= (float)(1 - .34 * q + br); body.SX *= (float)(1 + .2 * q - .5 * br); body.SZ *= (float)(1 + .2 * q - .5 * br); drowsy = q; return;
                }
                case Fidget.Paw:
                {   // paws the ground and tosses his head
                    double f = Ease(t / .35) * (1 - Ease((t - L + .4) / .4)), q = t % .8 / .8, lift = Sin(q * Math.PI); leg[0].RX -= (float)((.55 * lift - .25 * q) * f); shin[0].RX += (float)(.9 * lift * f); headP.RX += (float)((.18 + .12 * Sin(t * 5.5)) * f); headP.RZ += (float)(.08 * Sin(t * 7) * f); tail.RZ += (float)(.35 * Sin(t * 6) * f); return;
                }
                default:
                {   // shakes himself like a wet dog, from the head to the tail
                    double sh = Sin(t * 24) * Math.Exp(-Math.Pow((t - .9) * 2.2, 2)), late = Sin(t * 24 - 1.4) * Math.Exp(-Math.Pow((t - 1.1) * 2.2, 2)), f = Ease(t / .35) * (1 - Ease((t - L + .4) / .4)); double roll = k == "beast" || k == "mammoth" ? .045 : .09; body.RZ += (float)(roll * late * f); headP.RZ -= (float)((k == "dragon" || k == "drakeling" ? .15 : .24) * sh * f); headP.RX -= (float)(.25 * Ease((t - 1.3) / .3) * f); Wags(.2 * late * f); if (gait != null) for (int i = 0; i < 4; i++) leg[i].RZ -= (float)(roll * late * f); return;
                }
            }
        }

        void Wipe(int i, double q, double s) { int sg = i == 0 ? 1 : -1; leg[i].RX -= (float)((.55 + .2 * s) * q); leg[i].RY -= (float)(.7 * sg * q); leg[i].RZ += (float)(.1 * sg * q); }
        void Ear(double open) { open *= Gladly; if (earL == null || earL == none) return; earL.RY += (float)(open * .8); earR.RY -= (float)(open * .8); earL.RZ -= (float)(open * .3); earR.RZ += (float)(open * .3); }
    }
}
