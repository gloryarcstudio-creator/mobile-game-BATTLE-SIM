using System;

namespace BattleSim.Core
{
    /// <summary>The man on the deck of a catapult or a ballista: he winds it, lays the stone or the bolt, gives the sign to let fly, ducks from a blow, and is thrown clear when the machine breaks.</summary>
    public sealed partial class FighterMotion
    {
        Pose crew, crewT, crewH, crewAL, crewEL, crewAR, crewER; double crewM, crewLow, crewSign;

        void FindCrew()
        {
            Pose P(string n) { int i = Model.Find(n); return i < 0 ? none : Bones[i]; }
            crew = P("crew"); crewT = P("crewT"); crewH = P("crewH"); crewAL = P("crewAL"); crewEL = P("crewEL"); crewAR = P("crewAR"); crewER = P("crewER");
        }

        /// <summary>A point of the cart told in the space of his chest, where his arms hang.</summary>
        Vec AtChest(Vec p) => Axes.Of(crewT).In(Axes.Of(crew).In(p - Place(crew)) - Place(crewT));
        /// <summary>A point of the machine's moving part told in the cart's space.</summary>
        Vec OnArm(double x, double y, double z) => Place(arm) + Axes.Of(arm).Out(new Vec(x, y, z));
        static Vec Mixed(Vec a, Vec b, double share) => a * (1 - share) + b * share;
        /// <summary>A hand on a crank: half a turn it pulls, half a turn it goes back for the next spoke. turn is how far the winch has come round.</summary>
        static Vec Cranked(Vec hub, double turn, double reach, double from, double to) { double u = turn / Math.PI; u -= Math.Floor(u); double a = u < .5 ? from + (to - from) * Ease(u * 2) : to + (from - to) * Ease(u * 2 - 1), r = reach * (u < .5 ? 1 : 1 + .25 * Sin((u * 2 - 1) * Math.PI)); return hub + new Vec(0, Math.Cos(a) * r, Sin(a) * r); }

        /// <summary>t: seconds since the last shot, gone: the share of the wait for the next one that is over. Runs after the machine has been posed.</summary>
        void Gunner(Fighter f, double dt, double t, double gone)
        {
            if (crew == none) return; bool cat = k == "catapult"; double S(double a, double b) => Ease(Clamp((gone - a) / (b - a)));
            double calm = f == null ? 1 : 0, br = Sin(idle * 1.9 + born), live = Math.Sin(born * 12.9898) * 43758.5453; live -= Math.Floor(live);
            double crank = cat ? S(.13, .19) * (1 - S(.5, .55)) : S(.08, .14) * (1 - S(.575, .64)), fetch = cat ? S(.53, .585) * (1 - S(.6, .66)) : S(.58, .665) * (1 - S(.685, .76)), lay = cat ? S(.6, .66) * (1 - S(.74, .8)) : S(.685, .76) * (1 - S(.8, .87));
            if (f == null) crank = fetch = lay = 0; double busy = Math.Min(1, crank + fetch + lay), free = 1 - busy, flinch = t < 2 ? Ease(t / .16) * (1 - Ease((t - .3) / .35)) : 0;
            crewM = To(crewM, m, dt, 6); crewLow = To(crewLow, Hit > .25 ? 1 : 0, dt, Hit > .25 ? 7.5 : 3.5); crewSign = To(crewSign, wind > .5 && t > .6 ? 1 : 0, dt, t < .2 ? 10 : 7); double roll = crewM * free, hide = Math.Max(crewLow, flinch * .8), ready = free * aim * (1 - crewM) * (1 - hide);
            double spy = Math.Max(0, Math.Min(1, Sin(idle * .42 + live * 6) * 4 - 2.6)) * free * (1 - crewM) * (1 - aim) * (1 - hide); // now and then he looks out from under his hand

            // where he stands, which way he faces, how low he bends
            double yaw = cat ? 2.5 * crank + .12 * fetch - 2.62 * lay : -1.75 * crank + .35 * fetch - .75 * lay, stoop = cat ? 1.12 * crank + 1.12 * fetch + .62 * lay : .2 * crank + 1.3 * fetch + .3 * lay;
            double tug = Sin(winch.RX * 2) * crank; yaw += free * (look * .35 + (cat ? 0 : -.3 * ready)); stoop += free * (.08 + .1 * roll) + .1 * tug + .55 * hide * free + .1 * ready + .03 * br * free;
            crew.RY = (float)yaw; crew.X += (float)((cat ? 0 : .06) * crank); crew.Z += (float)((cat ? -.03 * crank - .05 * lay : .04 * fetch));
            crewT.Y -= (float)(.05 * hide + .05 * busy + .02 * roll * Math.Abs(Sin(idle * 9))); crewT.RX = (float)stoop; crewT.RZ = (float)(-body.RZ * 1.5 + free * (.05 * Sin(idle * .55 + born) + .05 * roll * Sin(idle * 4.5))); crewT.RY = (float)(.1 * tug - .12 * spy);
            crewH.RX = (float)(-stoop * (.55 - .1 * hide) + .25 * busy + .3 * hide); crewH.RY = (float)(free * (look * .6) + .25 * spy * Sin(idle * 1.1)); crewH.RZ = (float)(free * (cat ? .03 * br : .16 * ready) + .05 * tug);

            // his hands: at his sides, on the rail while it rolls, over his hat, and on whatever the work asks for
            var L = new Vec(-.29, -.1 + .01 * br, .07 + .05 * stoop); var R = new Vec(.29, -.1 + .01 * br, .07 + .05 * stoop); double hip = (live > .5 ? 1 : .6) * (1 - spy); L = Mixed(L, new Vec(-.235, .03, .1), hip);
            var rail = AtChest(new Vec(Model.Bones[Model.Find("wheel1")].Pos[0] - .12, Model.Bones[Model.Find("wheel1")].Pos[1] + .57, crew.Z + .2)); R = Mixed(R, rail, Math.Max(roll, .8 * calm * free * (1 - spy)));
            L = Mixed(L, new Vec(-.08, .84, .3), spy);
            if (!cat) { L = Mixed(L, AtChest(OnArm(.13, .1, -.42)), ready); } else L = Mixed(L, new Vec(-.2, .06, .24), ready); // one hand on the stock
            R = Mixed(R, new Vec(.34, .93 + .03 * Sin(idle * 14), .06), crewSign * free * (1 - hide)); // his arm is up: wait for it
            L = Mixed(L, new Vec(-.2, .93, .1), hide * free); R = Mixed(R, new Vec(.2, .93, .1), hide * free);
            if (crank > 0)
            {
                Vec a, b; if (cat) { var hub = new Vec(Model.Bones[Model.Find("wheel1")].Pos[0] - .1, winch.Y, winch.Z); a = Cranked(hub + new Vec(-.05, 0, 0), winch.RX, .3, .75, -.6); b = Cranked(hub + new Vec(.05, 0, 0), winch.RX + Math.PI / 2, .3, .75, -.6); }
                else { var hub = OnArm(.235, winch.Y, winch.Z); a = Cranked(hub, winch.RX, .16, 1.1, -.9); b = Cranked(hub, winch.RX + Math.PI / 2, .16, 1.1, -.9); }
                L = Mixed(L, AtChest(a), crank); R = Mixed(R, AtChest(b), crank);
            }
            double held = Math.Min(1, fetch + lay); if (held > 0)
            {
                Vec a, b; if (cat) { var c = OnArm(stone.X, stone.Y, stone.Z); var side = Axes.Of(crew).X * .2; a = c - side; b = c + side; } else { a = OnArm(stone.X + .03, stone.Y - .02, stone.Z - .32); b = OnArm(stone.X + .03, stone.Y - .02, stone.Z + .02); }
                L = Mixed(L, AtChest(a), held); R = Mixed(R, AtChest(b), held);
            }
            Hand(crewAL, crewEL, L, new Vec(-.8, -.6, -.35), 1); Hand(crewAR, crewER, R, new Vec(.8, -.6, -.35), 1);
        }

        /// <summary>How far the shot is on its way from the heap to its place in the machine (0 to 1), and whether it can be seen yet.</summary>
        void Loaded(double gone)
        {
            bool cat = k == "catapult"; double u = cat ? Ease(Clamp((gone - .6) / .13)) : Ease(Clamp((gone - .685) / .125)), v = 1 - u, hop = Math.Sin(u * Math.PI); stone.Off = gone < (cat ? .585 : .665);
            if (cat) { double x = .31, y = crew.Y + .36, z = -.38; stone.X += (float)((x - stone.X) * v + .3 * hop); stone.Y += (float)((y - arm.Y - stone.Y) * v + .34 * hop); stone.Z += (float)((z - arm.Z - stone.Z) * v); stone.RX = (float)(1.5 * v); }
            else { double x = .44, y = crew.Y + .05, z = .1; stone.X += (float)((x - stone.X) * v); stone.Y += (float)((y - arm.Y - stone.Y) * v + .38 * hop); stone.Z += (float)((z - arm.Z - stone.Z) * v); stone.RX = (float)(-.3 * hop); }
        }

        /// <summary>The battle is won: he hops on the deck with both fists up.</summary>
        void CrewCheer(double t)
        {
            if (crew == none) return; double beat = Math.Abs(Sin(t * 5.4)), pump = Sin(t * 10.8); crew.Y += (float)(.16 * beat); crew.RY = (float)(.5 * Sin(t * 1.35)); crewT.RX = (float)(-.08 + .1 * (1 - beat)); crewT.RZ = (float)(.08 * Sin(t * 2.7)); crewH.RX = -.18f; crewH.RY = (float)(.3 * Sin(t * 1.7)); crewH.RZ = (float)(.1 * Sin(t * 5.4));
            Hand(crewAL, crewEL, new Vec(-.4, .88 + .07 * pump, .04), new Vec(-1, -.2, -.1), 1); Hand(crewAR, crewER, new Vec(.4, .88 - .07 * pump, .04), new Vec(1, -.2, -.1), 1);
        }

        /// <summary>Asleep or stunned he hangs his head, by share.</summary>
        void CrewNods(double share)
        {
            if (crew == none) return; double b = Sin(idle * 1.9); crewT.RX = (float)(crewT.RX + (.42 + .03 * b - crewT.RX) * share); crewH.RX = (float)(crewH.RX + (.45 + .04 * b - crewH.RX) * share); crewH.RZ = (float)(crewH.RZ + (.2 - crewH.RZ) * share); crew.RY *= (float)(1 - share); crewAL.RX = (float)(crewAL.RX * (1 - share) - .35 * share); crewAR.RX = (float)(crewAR.RX * (1 - share) - .35 * share); crewAL.RY *= (float)(1 - share); crewAR.RY *= (float)(1 - share); crewAL.RZ *= (float)(1 - share); crewAR.RZ *= (float)(1 - share); crewEL.RX = (float)(crewEL.RX * (1 - share) - .3 * share); crewER.RX = (float)(crewER.RX * (1 - share) - .3 * share);
        }

        /// <summary>The machine breaks and tips over: he is thrown clear over its side and lies apart from it.</summary>
        void CrewFlung(double side, double dt)
        {
            if (crew == none) return; if (offT <= 0) offSpin = (rnd.NextDouble() - .5) * .9; offT += dt; const double air = .6; double u = Math.Min(1, offT / air), slide = 1 - Math.Exp(-Math.Max(0, offT - air) * 7), way = u * .86 + slide * .14, e = Ease(u), from = crew.Y, back = hitZ > .25 ? -1 : 1, bump = offT > air ? Math.Max(0, Sin(Math.Min(Math.PI, (offT - air) * 13))) * .08 : 0;
            Parted(crew, crew.X * (1 - way) - side * 1.75 * way, from + (.16 - from) * u * u + 2.8 * u * (1 - u) + bump, crew.Z + .5 * offSpin * way, back * Math.PI / 2 * Ease(Math.Min(1, u * 1.06)), (-side * 1.45 + offSpin) * way + (back < 0 ? Math.PI * way : 0));
            double flail = Sin(offT * 20) * (1 - e); crewT.RX = (float)(-.06 * back * e + .2 * (1 - e)); crewH.RX = (float)(back * -.3 * e); crewH.RY = (float)(.5 * e * Math.Sign(offSpin)); crewAL.RX = (float)(-2.7 * e + .5 * flail); crewAR.RX = (float)(-2.2 * e - .5 * flail); crewAL.RZ = (float)(-.75 * e); crewAR.RZ = (float)(.7 * e); crewEL.RX = (float)(-.3 * e); crewER.RX = (float)(-.5 * e);
        }
    }
}
