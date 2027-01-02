using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- how beasts rejoice: each after its own kind ---- */

        /// <summary>The whole figure turns about its own long or cross axis, so high over the ground, and not about the ground under it.</summary>
        void Rolled(double turn, double middle) { root.RZ += (float)turn; root.X += (float)(middle * Sin(turn)); root.Y += (float)(middle * (1 - Math.Cos(turn))); }
        void Tumbled(double turn, double middle) { root.RX += (float)turn; root.Z -= (float)(middle * Sin(turn)); root.Y += (float)(middle * (1 - Math.Cos(turn))); }
        /// <summary>The legs of one who runs on the spot, leaps or dances: how far each swings, how fast.</summary>
        void Trots(double t, double rate, double wide, bool pairs = false) { for (int i = 0; i < 4; i++) { double a = t * rate + (pairs ? i > 1 ? Math.PI : 0 : i == 1 || i == 2 ? Math.PI : 0), up = Math.Max(0, Math.Cos(a)); leg[i].RX += (float)(wide * Sin(a)); shin[i].RX += (float)((i > 1 ? -1.1 : 1.3) * wide * up); } }

        /// <summary>Beasts, mounts, dragons, insects and jellies.</summary>
        void Prance(double t, double dt)
        {
            tick = dt; for (int i = 0; i < 4; i++) stepZ[i] = 0; double side = Sin(born * 2.7 + 1) > 0 ? 1 : -1; double Part01(double u, double from, double to, double soft) => Ease((u - from) / soft) * Ease((to - u) / soft);
            switch (k)
            {
                case "slime": case "slimelet": case "jking": case "droplet": case "mimic": case "studen":
                {   // hops, and every third time high up with a full turn
                    double n = Math.Floor(t / .95), u = t / .95 - n, j = u < .55 ? Sin(u / .55 * Math.PI) : 0, sq = u >= .55 ? Sin((u - .55) / .45 * Math.PI) : 0; bool high = (long)n % 3 == 2; root.Y += (float)((high ? .95 : .5) * j); body.Size(1 - .13 * j + (high ? .3 : .22) * sq, 1 + .22 * j - (high ? .33 : .25) * sq, 1 - .13 * j + (high ? .3 : .22) * sq); skirt.SX *= (float)(1 - .3 * j); skirt.SZ *= (float)(1 - .3 * j);
                    root.RY += (float)(Sin(t * 1.65) * .35 + (high ? Ease(u / .55) * Math.PI * 2 * side : 0)); return;
                }
                case "rider": case "steppe": case "stag":
                {   // up on the hind legs, pawing the air; then he dances on the spot, every leg high
                    double u = t % 4.6, r = u < 1.5 ? Math.Pow(Sin(u / 1.5 * Math.PI), .8) : 0, d = Part01(u, 1.6, 4.5, .35), s = Sin(t * 7.2); for (int i = 0; i < 4; i++) { double paw = Sin(t * 10 + i * Math.PI) * .3; leg[i].RX += (float)(i < 2 ? -r * (.75 + paw) : r * .5); shin[i].RX += (float)(i < 2 ? r * (1.35 + paw) : 0); double up = Math.Max(0, i == 0 || i == 3 ? s : -s) * d; leg[i].RX -= (float)((i < 2 ? .8 : -.35) * up); shin[i].RX += (float)((i < 2 ? 1.35 : -.85) * up); }
                    body.Y += (float)(r * .32 * (k == "stag" ? .8 : 1) + .05 * d * Math.Abs(s)); body.RX -= (float)(.52 * r); headP.RX -= (float)(.35 * r - (.16 + .1 * Sin(t * 14.4)) * d); headP.RZ += (float)(.1 * s * d); tail.RX += (float)(.4 * r + .5 * d); tail.RZ += (float)(.3 * s * d); rider.RX += (float)(.42 * r); rider.RZ += (float)(Sin(t * 5) * .06); root.RY += (float)(side * .55 * Sin((u - 1.6) / 2.9 * Math.PI * 2) * d); // and turns from side to side as he goes
                    if (k == "stag") return; if (k != "steppe") lance.RX = (float)(-1.0 - .35 * r - .12 * d * Math.Abs(s)); else lance.RX -= (float)(.25 * r); return;
                }
                case "hound":
                {   // round and round after his own tail, a leap, and then he sits and howls
                    double u = t % 5.6, run = Part01(u, 0, 2.1, .25), leap = u > 2.1 && u < 2.75 ? Sin((u - 2.1) / .65 * Math.PI) : 0, howl = Part01(u, 2.95, 5.5, .4); root.RY += (float)(side * Ease(u / 2.1) * Math.PI * 4); body.RZ -= (float)(.16 * side * run); headP.RY += (float)(.85 * side * run); for (int i = 0; i < 3; i++) tl[i].RY -= (float)(.3 * side * run * Gladly); Trots(t, 17, .62 * run); root.Y += (float)(.05 * run * Math.Abs(Sin(t * 17)) + .42 * leap);
                    if (leap > 0) { body.RX -= (float)(.35 * Sin((u - 2.1) / .65 * Math.PI * 2)); for (int i = 0; i < 4; i++) { leg[i].RX += (float)((i < 2 ? -.8 : .8) * leap); shin[i].RX += (float)((i < 2 ? .9 : -.5) * leap); } Gapes(.5 * leap); }
                    if (howl > 0) { double tip = Sits(howl, Ease(howl * 3)); headP.RX += (float)((tip - 1.05 + .04 * Sin(t * 22)) * howl); Gapes(.55 * howl); Ear(-.4 * howl); } Wags(.25 * Sin(t * 13) * (1 - howl) * (1 - run)); return;
                }
                case "beast":
                {   // tosses his head, stamps, and kicks out behind him
                    double u = t % 3.4, r = u < .9 ? Sin(u / .9 * Math.PI) : 0, kick = u > 1.25 && u < 1.95 ? Sin((u - 1.25) / .7 * Math.PI) : 0, again = u > 2.2 && u < 2.9 ? Sin((u - 2.2) / .7 * Math.PI) : 0; for (int i = 0; i < 2; i++) { leg[i].RX -= (float)(.85 * r); shin[i].RX += (float)(1.0 * r); }
                    body.RX -= (float)(.2 * r); body.Y += (float)(.17 * r); headP.RX -= (float)(.5 * r); kick += again; double high = Model.Bones[Model.Find("leg0")].Pos[1]; if (kick > 0) { stepZ[2] = stepZ[3] = 0; Stances(.27 * kick, .12 * high * kick, 0, Ease(kick * 4)); for (int i = 2; i < 4; i++) { leg[i].RX += (float)((1.25 - leg[i].RX) * kick); shin[i].RX += (float)((-.25 - shin[i].RX) * kick); } headP.RX += (float)(.3 * kick); } headP.RZ += (float)(.14 * Sin(t * 4)); tail.RX += (float)(.9 * kick); tail.RZ += (float)(.4 * Sin(t * 7)); return;
                }
                case "mammoth":
                {   // rears and trumpets; then from foot to foot, the trunk swinging over his head
                    double u = t % 4.4, r = u < 1.7 ? Math.Pow(Sin(u / 1.7 * Math.PI), .7) : 0, d = Part01(u, 1.8, 4.3, .35), s = Sin(t * 5); for (int i = 0; i < 2; i++) { leg[i].RX -= (float)((.8 + .1 * Sin(t * 8 + i * 2)) * r); shin[i].RX += (float)(1.0 * r); } body.RX -= (float)(.24 * r); body.Y += (float)(.2 * r); headP.RX -= (float)(.35 * r + .1 * d); wingL.RX -= (float)(1.7 * r + 1.35 * d); wingL.RZ += (float)(.5 * s * d); nose2.RX += (float)(.5 * (r + d)); nose1.RZ += (float)(.35 * Sin(t * 5 - .8) * d); Ear(.8 * r + (.4 + .4 * Sin(t * 10)) * d);
                    body.RZ += (float)(.06 * s * d); for (int i = 0; i < 4; i++) { double up = Math.Max(0, i % 2 == 0 ? -s : s) * d * (i < 2 ? 1 : .5); leg[i].RX -= (float)((i < 2 ? .65 : -.2) * up); shin[i].RX += (float)((i < 2 ? 1.0 : -.6) * up); } tail.RZ += (float)(.4 * Sin(t * 5)); return;
                }
                case "basilisk":
                {   // rises and roars, then rolls right over like a crocodile
                    double u = t % 4.4, roar = Part01(u, .1, 1.9, .3), roll = Ease((u - 2.1) / 1.3), on = Part01(u, 1.95, 3.55, .3), q = Sin(t * 27) * .03 * roar; body.RX -= (float)(.17 * roar); headP.RX -= (float)(.45 * roar - q); headP.RZ += (float)(q * 2); Gapes(1.1 * roar); for (int i = 0; i < 2; i++) { leg[i].RX += (float)(.17 * roar); } Wags(.22 * roar * Sin(t * 9) + .12 * Sin(t * 5));
                    double over = roll * Math.PI * 2, cr = Math.Cos(over); Rolled(side * over, .5); root.Y += (float)(on * (-.15 * Math.Max(0, cr) + .36 * Math.Max(0, -cr) + .28 * Math.Abs(Sin(over)))); // his back has a comb, his sides are broad
                    for (int i = 0; i < 4; i++) { double kicks = Math.Max(0, -cr) * on, lies = on * (1 - Math.Max(0, -cr)); leg[i].RX += (float)((i < 2 ? 1.25 : 1.1) * lies + .4 * Sin(t * 17 + i * 1.7) * kicks); leg[i].RZ += (float)((i % 2 == 0 ? -.3 : .3) * kicks); } return;
                }
                case "griffin": case "dragon": case "wasp": case "mosquito":
                {   // once round in the air, leaning into the turn, with a cry at the top
                    double u = t % 3, turn = Ease(u / 1.5), s = u < 1.5 ? Sin(u / 1.5 * Math.PI) : 0, cry = Part01(u, 1.5, 2.8, .25), small = k == "wasp" || k == "mosquito" ? 1 : 0, wide = k == "dragon" ? .3 : .6; root.RY += (float)(side * turn * Math.PI * 2); double a = side * turn * Math.PI * 2; root.X += (float)(wide * (1 - Math.Cos(a)) * side * s); root.Z += (float)(wide * Sin(a) * side * s); root.Y += (float)((k == "dragon" ? .35 : .6) * s + .07 * small * Sin(t * 9)); body.RZ -= (float)(.45 * side * s);
                    headP.RX -= (float)(.5 * cry); body.RX -= (float)(.25 * cry); Gapes(.9 * cry); wingL.RZ -= (float)(.35 * cry); wingR.RZ += (float)(.35 * cry); if (small > 0) body.RZ += (float)(.25 * Sin(t * 7) * (1 - s)); else if (shin[0] != none) for (int i = 0; i < 2; i++) leg[i].RX -= (float)(.5 * cry * (1 + .5 * Sin(t * 12 + i * Math.PI))); return;
                }
                case "drakeling":
                {   // turns a somersault, and is so pleased with it that he bounces
                    double u = t % 2.9, s = u < 1.1 ? Sin(u / 1.1 * Math.PI) : 0; root.Y += (float)(.55 * s); Tumbled(-Ease(u / 1.1) * Math.PI * 2, .55); double b = Part01(u, 1.15, 2.8, .2); root.Y += (float)(.16 * b * Math.Abs(Sin(t * 8))); headP.RZ += (float)(.28 * b * Sin(t * 8)); headP.RX -= (float)(.25 * b); Gapes(.6 * b); wingL.RZ -= (float)(.3 * b * Math.Abs(Sin(t * 16))); wingR.RZ += (float)(.3 * b * Math.Abs(Sin(t * 16))); return;
                }
                case "ant": case "beetle": case "sprayer": case "queen": case "cicada":
                {   // up on the hind legs, the fore legs beat the air; then round on the spot with quick little steps
                    double u = t % 3.2, r = Part01(u, 0, 1.6, .3) * (k == "queen" ? .55 : 1), d = Part01(u, 1.6, 3.2, .25), tip = (k == "ant" ? .5 : .32) * r, beat = Sin(t * 17); body.RX -= (float)tip; body.Y += (float)(.07 * r + .05 * r * Math.Abs(Sin(t * 8.5))); leg[2].RX += (float)tip; leg[3].RX += (float)tip; if (k == "ant" || k == "beetle" || k == "queen") { wingL.RX += (float)tip; wingR.RX += (float)tip; } for (int i = 0; i < 2; i++) leg[i].RX -= (float)((.4 + .32 * (i == 0 ? beat : -beat)) * r); headP.RX += (float)((.35 * tip + .1 * beat) * r);
                    root.RY += (float)(side * Ease((u - 1.6) / 1.5) * Math.PI * 2); root.Y += (float)(.04 * d * Math.Abs(Sin(t * 15))); for (int i = 0; i < 4; i++) leg[i].RY += (float)(.34 * Sin(t * 30 + (i == 1 || i == 2 ? Math.PI : 0)) * d); if (k == "cicada") { wingL.RZ -= (float)(.35 * r * Math.Abs(Sin(t * 21))); wingR.RZ += (float)(.35 * r * Math.Abs(Sin(t * 21))); } return;
                }
                case "kraken":
                {   // all his arms go up one after another, and he sways with them
                    for (int i = 0; i < 4; i++) leg[i].RX -= (float)(.5 * Math.Max(0, Sin(t * 3.4 - i * Math.PI / 2))); for (int i = 0; i < 8; i++) { double w = Sin(t * 3.4 - i * Math.PI / 4); tip[i].RX -= (float)(.7 * Math.Max(0, w)); tip[i].RY += (float)(.4 * Sin(t * 7 + i)); } double b = Math.Abs(Sin(t * 3.4)); headP.RZ += (float)(.16 * Sin(t * 3.4)); headP.SY *= (float)(1 + .1 * b); headP.SX *= (float)(1 - .05 * b); headP.SZ *= (float)(1 - .05 * b); root.Y += (float)(.14 * b); root.RY += (float)(.5 * Sin(t * 1.3)); return;
                }
                case "sandworm":
                {   // rears up, sways like a snake to a flute and snaps at the sky; his hole stays where it is, so he turns to nobody
                    double s = Sin(t * 2.4), up = .5 + .5 * Sin(t * 1.2 - 1.5); for (int i = 0; i < 4; i++) { leg[i].X += (float)(.5 * Along[i] * s); leg[i].RY += (float)(.12 * (i + 1) * s); } headP.X += (float)(.5 * s); headP.RY += (float)(.5 * s); headP.RX -= (float)(.55 * up); headP.RZ -= (float)(.3 * s); headP.Y += (float)(.3 * up); return;
                }
                default:
                { double u = t % 1.2, j = u < .55 ? Sin(u / .55 * Math.PI) : 0, turn = Sin(t * 2.6); headP.RX -= (float)(.42 * j); root.Y += (float)(j * .24); root.RY += (float)(turn * .3); body.RZ += (float)(.08 * Sin(t * 5.2)); wingL.RZ -= (float)(.25 * j); wingR.RZ += (float)(.25 * j); return; }
            }
        }
    }
}
