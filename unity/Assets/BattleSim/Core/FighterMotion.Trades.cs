using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- what people do while they wait, each after his trade ---- */

        static readonly Dictionary<string, Fidget[]> Trades = Shared(
            (new[] { Fidget.Whet }, "headsman lumber brawler goblin headhunter snaketooth duelist whirl"), (new[] { Fidget.Whet, Fidget.Twirl }, "dancer"), (new[] { Fidget.Whet, Fidget.Oath }, "knight blackknight scale mirage"),
            (new[] { Fidget.Oath }, "titan windup spire prism iron"), (new[] { Fidget.Stroke }, "miner smith winch warden stargazer chief"), (new[] { Fidget.Brush }, "sharper clerk changeling snipper planer duster"),
            (new[] { Fidget.Swat }, "brute troll heaver trapper sunflower nettle"), (new[] { Fidget.Swat, Fidget.Stomp }, "hurler avenger"), (new[] { Fidget.Squat, Fidget.Stomp }, "bouncer colossus icegolem"), (new[] { Fidget.Stomp }, "ginger bolete diamond druse chimer spike"),
            (new[] { Fidget.Squat }, "axer shield spear bomber hammer skater kindler devourer triton frostmason"), (new[] { Fidget.Bless }, "healer dawn sunpriest tidepriest flamepriest necro shaman comet luna weaver icewitch tuner enchant gatekeeper reaper"),
            (new[] { Fidget.March }, "banner secondhand alarm pendulum"), (new[] { Fidget.Howl }, "were werewolf alpha wolverine bear"),
            (new[] { Fidget.Hum }, "drummer tort gummer toffee pinata zefir amanita puffball sprout deathcap dizzycap tinder slinger pixie shrinker whisper bamboo burdock imp teller huckster lender"));

        static Dictionary<string, Fidget[]> Shared(params (Fidget[] What, string Who)[] all) { var d = new Dictionary<string, Fidget[]>(); foreach (var q in all) foreach (string id in q.Who.Split(' ')) d[id] = q.What; return d; }

        /// <summary>How long one of these takes, in seconds.</summary>
        static double Lasts(Fidget h) => h == Fidget.Whet ? 4.2 : h == Fidget.Stroke ? 3.6 : h == Fidget.Brush ? 3.2 : h == Fidget.Swat ? 3.6 : h == Fidget.Squat ? 3.9 : h == Fidget.Stomp ? 3.4 : h == Fidget.Oath ? 3 : h == Fidget.Bless ? 4.2 : h == Fidget.March ? 3.4 : h == Fidget.Howl ? 3 : h == Fidget.Hum ? 4.2 : h == Fidget.Fan ? Fans : 0;

        /// <summary>One moment of it; false if this is not one of them.</summary>
        bool Ply(double t)
        {
            if (Lasts(habit) <= 0) return false; if (chest < 0) Girth(); if (brow < 0) Skull();
            double y = armR.Y, neck = head.Y; bool hands = !Busy.Contains(k), left = hands && !laden;
            switch (habit)
            {
                case Fidget.Whet:
                {   // the blade across before him, a whetstone along it again and again
                    if (!sought) Shaft(); if (wriR == none || ahead < .4) goto case Fidget.Stomp;
                    Vec d = new Vec(-.84, .36, .38).Unit, hand = new Vec(.14, y - .42, chest + .16); var e = Hand(armR, elbR, hand, new Vec(1, -.7, -.3), 1); var way = e.In(d); var turn = Laid(way, e.In(new Vec(0, 0, 1)).Across(way)); Set(wriR, turn, 1); var off = turn.Out(inHand); wriR.X -= (float)off.X; wriR.Y -= (float)off.Y; wriR.Z -= (float)off.Z;
                    double u = t / .7 - Math.Floor(t / .7), s = u < .6 ? Ease(u / .6) : 1 - Ease((u - .6) / .4), lift = u < .6 ? 0 : .06 * Sin((u - .6) / .4 * Math.PI), at = .16 + (Math.Min(ahead * .8, .5) - .16) * s;
                    if (left) { Hand(armL, elbL, hand + d * at + new Vec(0, .05 + lift, .03), new Vec(-1, -.6, -.1), 1); clutch = 1; }
                    head.RX = (float)(.34 - .05 * s); head.RY = (float)(-.1 - .22 * s); head.RZ = .05f; body.RX += .05f; Footed(.05, 0); body.RY += (float)(.05 * s); break;
                }
                case Fidget.Oath:
                {   // a fist to the heart, and the head goes down
                    double q = Ease(t / .5), bow = Ease((t - .7) / .5) * (1 - Ease((t - 2) / .5)), beat = t > .38 && t < .62 ? Sin((t - .38) / .24 * Math.PI) : 0; if (left) { Hand(armL, elbL, new Vec(-.04, y - .2, chest + .07 + .05 * beat), new Vec(-1, -.55, .05), 1); clutch = 1; } body.RX += (float)(.14 * bow - .05 * q * (1 - bow)); Footed(.14 * bow - .05 * q * (1 - bow), 0); head.RX = (float)(.42 * bow - .1 * q * (1 - bow)); head.RY = 0; break;
                }
                case Fidget.Stroke:
                {   // down the beard, from the chin to its end
                    double u = t / 1.1 - Math.Floor(t / 1.1), s = u < .68 ? Ease(u / .68) : 1 - Ease((u - .68) / .32), off = u < .68 ? 0 : .07 * Sin((u - .68) / .32 * Math.PI); if (left) { Hand(armL, elbL, new Vec(-.05, neck + .05 - .26 * s, Math.Max(chest + .12, .33 - .02 * s) + off), new Vec(-1, -.8, .05), 1); clutch = .5; } head.RX = (float)(-.06 + .1 * s); head.RY = (float)(.3 * Sin(t * .9)); head.RZ = .1f; break;
                }
                case Fidget.Brush:
                {   // crumbs off the shoulder, then off the breast
                    double low = Ease((t - 1.4) / .25), u = t / .42 - Math.Floor(t / .42), s = u < .45 ? Ease(u / .45) : 1 - Ease((u - .45) / .55); body.RY += .16f; if (left) Hand(armL, elbL, new Vec(-.02 + .12 * s, y - .24 - .08 * s, chest + .07 + .04 * s) * low + new Vec(.17 + .1 * s, y - .05 * s, .17 + .06 * s) * (1 - low), new Vec(-.8, -.9, .2), 1); head.RX = (float)(.22 + .14 * low); head.RY = (float)(.5 - .5 * low); head.RZ = (float)(-.12 + .17 * low); break;
                }
                case Fidget.Swat:
                {   // a fly about his head: he follows it, waves it off, and hits himself
                    double chase = Ease(t / .3) * (1 - Ease((t - 1.75) / .15)), hit = Ease((t - 1.95) / .1) * (1 - Ease((t - 2.45) / .3)), dazed = t > 2.1 ? Math.Exp(-(t - 2.1) * 3) * Sin((t - 2.1) * 15) : 0, a = t * 3.4;
                    head.RY = (float)(.6 * Sin(a) * chase + .2 * hit); head.RX = (float)(-.18 * chase + .2 * Sin(a * 1.7) * chase); head.RZ = (float)(-.3 * hit + .16 * dazed); body.RY += (float)(.18 * Sin(a) * chase);
                    if (left) { Vec wave = new Vec(-.14 + .2 * Sin(t * 10), neck + .3 + .07 * Sin(t * 7), brow + .28), slap = new Vec(-brow - .05, neck + .26, .1); double w = Ease((t - 1.75) / .25); Hand(armL, elbL, wave * (1 - w) + (slap + new Vec(-.14, 0, .05) * (1 - hit)) * w, new Vec(-1, -.35, .1), 1 - Ease((t - 2.7) / .4)); } break;
                }
                case Fidget.Squat:
                {   // down and up, to warm the knees
                    double u = t / 1.3 - Math.Floor(t / 1.3), d = Ease(u / .45) * (1 - Ease((u - .5) / .4)); double lean = (gowned ? .1 : .3) * d; body.RX += (float)lean; Footed(lean, 0); Knees((gowned ? 1 : 1.9) * d); if (left) { armL.RX = (float)(armL.RX + (-1.35 - lean - armL.RX) * d); elbL.RX *= (float)(1 - .7 * d); } head.RX = (float)(-.5 * lean); legL.RZ -= (float)(.1 * d); legR.RZ += (float)(.1 * d); break;
                }
                case Fidget.Stomp:
                {   // a leg up to the side and down with all his weight, then the other one
                    double one = t / 1.5, u = one - Math.Floor(one), sd = ((int)one & 1) == 0 ? 1 : -1, up = Ease(u / .4) * (1 - Ease((u - .47) / .1)), land = Ease((u - .5) / .08) * Math.Exp(-Math.Max(0, u - .58) * 9); if (one >= 2) up = land = 0; double by = -.17 * sd * up; body.RZ += (float)by; Footed(0, by); var leg = sd > 0 ? legL : legR; var kn = sd > 0 ? kneeL : kneeR; leg.RZ -= (float)((gowned ? .3 : .75) * sd * up); leg.RX -= (float)(.35 * up); kn.RX += (float)(.75 * up); legL.RZ -= .07f; legR.RZ += .07f; Knees(.8 * land); head.RZ = (float)(-.6 * by); head.RX = (float)(.14 * land);
                    if (left) { armL.RZ -= (float)(.5 * up); elbL.RX -= (float)(.4 * up); } break;
                }
                case Fidget.Bless:
                {   // the open hand up to the sky, and back to the heart
                    double up = Ease(t / 1.2) * (1 - Ease((t - 2.3) / .8)), back = Ease((t - 2.3) / .8); if (left) Hand(armL, elbL, new Vec(-.34, neck + .42, .3) * up + new Vec(-.06, y - .22, chest + .08) * (1 - up), new Vec(-1, -.5, -.1), 1); head.RX = (float)(-.34 * up + .26 * back); head.RY = (float)(-.3 * up); body.RX += (float)(-.06 * up); Footed(-.06 * up, 0); break;
                }
                case Fidget.March:
                {   // on the spot, in time
                    double s = Sin(t * 5.6), a = Math.Pow(Math.Max(0, s), .7), b = Math.Pow(Math.Max(0, -s), .7), h = gowned ? .45 : 1; legL.RX -= (float)(.8 * h * a); kneeL.RX += (float)(1.15 * h * a); legR.RX -= (float)(.8 * h * b); kneeR.RX += (float)(1.15 * h * b); if (left) { armL.RX = (float)(-.1 - .75 * b + .3 * a); elbL.RX = (float)(-.3 - .4 * b); } head.RX = -.06f; head.RY = 0; break;
                }
                case Fidget.Howl:
                {   // drawn in, then the throat up to the sky
                    double draw = Ease(t / .5) * (1 - Ease((t - .6) / .3)), sing = Ease((t - .65) / .35) * (1 - Ease((t - 2.1) / .5)), lean = .2 * draw - .14 * sing; body.RX += (float)lean; Footed(lean, 0); head.RX = (float)(.25 * draw - (.72 + .03 * Sin(t * 31)) * sing); head.RY = (float)(.12 * Sin(t * 2.2) * sing); yawn = sing; if (left) { armL.RX += (float)(.3 * sing); armL.RZ -= (float)(.3 * sing); } break;
                }
                default: // Hum: he dances a little to a tune of his own
                {
                    double s = Sin(t * 5.2), b = Math.Abs(Sin(t * 5.2)); body.RZ += (float)(.085 * s); Footed(0, .085 * s); body.RY += (float)(.16 * Sin(t * 2.6)); head.RZ = (float)(-.17 * s); head.RX = (float)(-.05 + .07 * b); Knees(.42 * b); if (left) { Arm(armL, elbL, -.75 - .25 * s, 1.5); armL.RZ = -.42f; } break;
                }
            }
            return true;
        }
    }
}
