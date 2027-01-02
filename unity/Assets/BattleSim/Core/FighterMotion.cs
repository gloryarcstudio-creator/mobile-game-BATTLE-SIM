using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>
    /// How a fighter moves: from what the battle says about him (his steps, blows, wounds, skills) it works out the pose of every bone of
    /// his model, frame by frame. It only draws: nothing here touches the battle or its dice. Angles are the prototype's: about x,
    /// a minus swings a hanging limb forward. Poses for each kind of fighter follow the prototype's Unit.animate(), with knees and elbows,
    /// a wind-up before the blow, a flinch when struck and a proper fall added.
    /// </summary>
    public sealed partial class FighterMotion
    {
        public sealed class Pose
        {
            public float X, Y, Z, RX, RY, RZ, SX = 1, SY = 1, SZ = 1;
            public bool Off;
            internal void Rot(double x, double y, double z) { RX = (float)x; RY = (float)y; RZ = (float)z; }
            internal void Size(double x, double y, double z) { SX = (float)x; SY = (float)y; SZ = (float)z; }
        }

        public readonly ModelData Model;
        /// <summary>One for each bone of the model, in its order. Bone 0 is the whole figure, standing where the fighter stands.</summary>
        public readonly Pose[] Bones;
        /// <summary>How hard he was just hit, 1 to 0 (the figure flashes by it).</summary>
        public float Hit { get; private set; }
        /// <summary>How pale the blow leaves him: bright at once, gone in a blink.</summary>
        public float Flash => Hit * Hit;
        /// <summary>How deep he stands in water: draw him so much lower. The dead lie higher in it.</summary>
        public float Sunk { get; private set; }
        /// <summary>How far he has fallen, 0 to 1.</summary>
        public float Fallen { get; private set; }

        readonly string k;
        readonly string rig;
        readonly Random rnd;
        readonly Pose none = new Pose();
        readonly Pose root, body, head, legL, legR, kneeL, kneeR, armL, armR, elbL, elbR, wriL, wriR, hook, maul, bow, cord, nock, harp, can, rain0, rain1, conch, purse;
        readonly Pose[] leg = new Pose[4], shin = new Pose[4], seg = new Pose[6], stepL = new Pose[6], stepR = new Pose[6], tip = new Pose[8], wheel = new Pose[4], tl = new Pose[3], vane = new Pose[2];
        readonly Pose skirt, coil0, coil1, winch, claw, limbL, limbR, face, glass, seat, reachL, reachR, foreL, foreR, cape, eyes, headP, wingL, wingR, arm, stone, flag, tail, rider, lance;
        readonly bool beastly;

        double phase, idle, v, m, atk, atkD = .4, atkLen, lastAtk, wind, lastHp = double.NaN, hitX, hitZ, aim, guard, cheerT, look, lookTo, lookIn, buzz, wing, lanceA = -1, air, special, castLen, turnA, dip;
        double? lx, lz;
        double rolled; // how far the wheels have turned
        double blown, blownV, swayed, swayedV; // how far a cloak has been carried back and aside, and how fast it goes on
        int blow; double lastShare;
        bool dead, wolf; double kneltAt, gone = 1, soft = 1;
        double fallBack = 1, fallRoll, fallTwist, fallV, fall;
        double aR = double.NaN;

        public FighterMotion(ModelData model, string type, int seed = 0)
        {
            Model = model; k = type; born = seed; rnd = new Random(seed * 7919 + type.Length * 31 + 17);
            Bones = new Pose[model.Bones.Length];
            for (int i = 0; i < Bones.Length; i++) Bones[i] = new Pose();
            Pose P(string n) { int i = model.Find(n); return i < 0 ? none : Bones[i]; }
            FindCrew(); root = P("root"); body = P("body"); head = P("headB"); eyes = P("eyes"); blinkIn = 1 + rnd.NextDouble() * 4; legL = P("legL"); legR = P("legR"); kneeL = P("kneeL"); kneeR = P("kneeR");
            armL = P("armL"); armR = P("armR"); elbL = P("elbowL"); elbR = P("elbowR"); wriL = P("wristL"); wriR = P("wristR"); hook = P("hook"); maul = P("maul"); bow = P("bow"); cord = P("string"); nock = P("nock"); harp = P("harp"); can = P("can"); rain0 = P("rain0"); rain1 = P("rain1"); conch = P("conch"); purse = P("purse");
            for (int i = 0; i < 4; i++) { leg[i] = P("leg" + i); shin[i] = P("shin" + i); }
            for (int i = 0; i < 6; i++) { seg[i] = P("seg" + i); stepL[i] = P("stepL" + i); stepR[i] = P("stepR" + i); } for (int i = 0; i < 8; i++) tip[i] = P("tip" + i);
            skirt = P("skirt"); glass = P("glass"); coil0 = P("coil0"); coil1 = P("coil1"); headP = P("headP"); wingL = P("wingL"); wingR = P("wingR"); arm = P("arm"); stone = P("stone"); flag = P("flag"); tail = P("tail"); rider = P("rider"); lance = P("lance"); cape = P("cape"); winch = P("winch"); claw = P("claw"); limbL = P("limbL"); limbR = P("limbR"); face = P("face"); seat = P("seat"); reachL = P("reachL"); reachR = P("reachR"); foreL = P("foreL"); foreR = P("foreR"); for (int i = 0; i < 3; i++) tl[i] = P("tl" + i); if (tl[0] != none) { float[] a = Model.Bones[model.Find("tl1")].Pos, b = Model.Bones[model.Find("tl2")].Pos; droop = -Math.PI / 2 - Math.Atan2(a[1] + b[1], -a[2] - b[2]); } for (int i = 0; i < 4; i++) wheel[i] = P("wheel" + i); vane[0] = P("vaneL"); vane[1] = P("vaneR");
            rig = model.Find("rider") > 0 ? "rider" : model.Find("legL") > 0 ? "human" : model.Find("arm") > 0 ? "engine" : "beast";
            beastly = rig == "beast";
            phase = rnd.NextDouble() * 6; idle = rnd.NextDouble() * 6; cheerT = rnd.NextDouble() * .8; blow = rnd.Next(2);
            heavy = Heavy.Contains(type); gowned = Gowned.Contains(type);
            tipR = Tip(model.Find("wristR"), model.Find("armR"));
            if (Paces.TryGetValue(type, out var g) && shin[0] != none) gait = g;
            if (rig != "human") { var fine = model.Fine; int b = model.Find("body"); var w = new List<double>(); for (int i = 0; i < fine.Count; i++) if (fine.Bone0[i] == b) w.Add(Math.Abs(fine.Pos[i * 3])); if (w.Count > 0) { w.Sort(); broad = w[(int)(w.Count * .8)]; } }
            if (rig == "human" && !Afloat.Contains(type)) FindSoles(); { int a = Model.Find("footL"), b = Model.Find("footR"); bool two = a >= 0 && b >= 0; footL = two ? Bones[a] : none; footR = two ? Bones[b] : none; } Race = null; Rest();
        }

        static readonly HashSet<string> Heavy = new HashSet<string> { "troll", "hurler", "bouncer", "avenger", "colossus", "lumber", "icegolem", "druse", "titan", "iron", "walker", "treant", "bolete", "chimer", "thorn", "brute", "heaver", "devourer" };
        static readonly HashSet<string> Gowned = new HashSet<string> { "luna", "stargazer", "flamepriest", "prism", "teller", "enchant", "dawn", "harpist" }; // skirts down to the ground
        readonly bool heavy, gowned;
        /// <summary>On the placing screen: he has the order «Стоять» (in the battle Fighter.Hold says so).</summary>
        public bool Ordered; double watch;
        readonly double tipR, broad = .28;
        /// <summary>Which way the thing in a hand points when the arm hangs straight: 0 up along the arm, a quarter turn forward, half a turn down.</summary>
        double Tip(int wrist, int arm)
        {
            if (wrist < 0 || arm < 0) return 0; var m = Model.Fine; var a = Model.Bones[arm]; double best = 0, y = 1, z = 0, c = Math.Cos(a.Rot[0]), s = Sin(a.Rot[0]), hy = a.Pos[1] - .55 * c, hz = a.Pos[2] - .55 * s;
            for (int i = 0; i < m.Count; i++) if (m.Bone0[i] == wrist) { double dy = m.Pos[i * 3 + 1] - hy, dz = m.Pos[i * 3 + 2] - hz, l = dy * dy + dz * dz; if (l > best) { best = l; y = dy; z = dz; } }
            return Math.Atan2(z, y) - a.Rot[0];
        }

        /// <summary>Turns the right wrist so that what it holds points at way (0 up, a quarter turn forward), by share.</summary>
        void Point(double way, double share) { double d = way - tipR - armR.RX - elbR.RX - wriR.RX - body.RX; d -= Math.Round((d - pointed) / (Math.PI * 2)) * Math.PI * 2; if (Math.Abs(d) > Math.PI * 2.2) d -= Math.Sign(d) * Math.PI * 2; pointed = d; wriR.RX += (float)(d * share); }
        double fast; // how fast he went when he fell, 0 to 1
        double pointed; // the turn it had last: he never spins it round the other way

        void Rest()
        {
            none.X = none.Y = none.Z = none.RX = none.RY = none.RZ = 0; none.SX = none.SY = none.SZ = 1; // what is added to a bone he has not must not pile up
            for (int i = 0; i < Bones.Length; i++)
            {
                var b = Model.Bones[i]; var p = Bones[i];
                p.X = b.Pos[0]; p.Y = b.Pos[1]; p.Z = b.Pos[2]; p.RX = b.Rot[0]; p.RY = b.Rot[1]; p.RZ = b.Rot[2]; p.SX = b.Scl[0]; p.SY = b.Scl[1]; p.SZ = b.Scl[2]; p.Off = b.Hidden;
            }
            rain0.Off = rain1.Off = true; // it only falls as she waters
            if (k == "were" && wolf) { maul.Off = false; hook.Off = true; }
        }

        static double Clamp(double x, double a = 0, double b = 1) => x < a ? a : x > b ? b : x;
        static double Ease(double x) { x = Clamp(x); return x * x * (3 - 2 * x); }
        static double Sin(double x) => Math.Sin(x);
        /// <summary>A quick rise and a slow fall over a blow: u from 0 to 1, the peak at .22.</summary>
        static double Pulse(double u) => u <= 0 || u >= 1 ? 0 : u < .22 ? Sin(u / .22 * Math.PI / 2) : Math.Cos((u - .22) / .78 * Math.PI / 2);
        static double To(double from, double to, double dt, double rate) => from + (to - from) * Math.Min(1, dt * rate);

        /// <summary>An arm bent at the elbow; what the hand holds points as it would on a straight arm turned by total.</summary>
        static void Arm(Pose arm, Pose elbow, double total, double bend) { arm.RX = (float)(total + bend); elbow.RX = (float)-bend; }

        /// <summary>One frame. f: the fighter, or null for a figure that only stands (the placing screen); won: his side has won the battle.</summary>
        public void Step(Fighter f, double dt, bool won = false)
        {
            dt = Clamp(dt, 0, .1); if (f != null && race == null) Race = f.Def.Race ?? "people";
            if (f != null && f.Dead && !dead) { root.RY = (float)Math.IEEERemainder(root.RY, Math.PI * 2); Keep(); gone = 0; soft = 1; } // he goes down from the pose the blow found him in
            else if (f != null && !dead && soft >= 1 && rig == "human") Hold();
            if (f != null && idled) { idled = false; if (!dead && !f.Dead) { Keep(); ready = 0; } setT = 9; goT = -1; } // the battle begins: from the pose he waited in
            stepNo++; Gathered = 0; double struck = atk, drawn = wind; Rest();
            if (f == null) { idled |= dt > 0; idle += dt; watch = To(watch, Ordered ? 1 : 0, dt, 6); guard = watch; atk = 0; m = 0; Stand(null, dt); Drape(dt, .05 + .9 * Placing(dt), 0); Wag(null, dt); Vanes(null, dt); Ears(null, dt); Feelers(null, dt); Petals(null, dt); Brim(null, dt); Lizard(null, dt); Sea(null, dt); Hair(null, dt); Laps(null, dt); Flags(null, dt); Links(null, dt); Quills(null, dt); Hell(null, dt); Paunch(null, dt); Grave(null, dt); Sand(null, dt); Fae(null, dt); Flora(null, dt); Gems(null, dt); Look(null, dt, false); Tossed(dt, true); return; }
            Follow(f, dt); Edge(f, dt);
            double wet = f.Y > .1 || f.Def.Has("fly") || f.Under || f.Inside != null ? 0 : f.LavaHere ? .34 : Math.Max(f.WaterHere, f.MireHere); bool water = wet > 0 && !f.LavaHere && f.MireHere <= 0; double top = water ? f.WaterTop : 0; /* no deeper than his knees, and the fallen float, rocking a little */ bool melts = dead && wet > 0 && (f.LavaHere || f.MireHere > 0); Sunk = (float)To(Sunk, f.PlgT > 0 && !dead ? Fighter.HeadH(f) * .36 : melts ? f.Def.Radius * 1.5 + .2 : water ? dead ? Clamp(wet * 6) * Math.Max(0, f.Def.Radius * .3 + .04 - top + .035 * Sin(f.DeadT * 1.7 + f.X * 2)) : Math.Min(wet * 1.38, Fighter.HeadH(f) * .24 - top) : Math.Min(wet, Fighter.HeadH(f) * .17) * (dead ? .45 : 1), dt, melts ? .7 : f.MireHere > 0 ? 2.5 : 9); // lava and quicksand swallow the fallen by and by; // in an ice hole he stands to the waist
            double stair = f.Y > .1 || f.Def.Has("fly") || f.Under || f.Inside != null ? 0 : Battle.Map.Stair(f.X, f.Z); if (stair > 0 || Sunk < 0) Sunk = (float)To(Sunk, -stair, dt, 14);
            if (dead && bitten > 0) Loose(f, 0, dt);
            if (dead && f.InPit) { Pitfall(f, dt); Drape(dt, 1, 0); Hair(f, dt); Laps(f, dt); Smoulder(dt); return; }
            if (dead && (plungeT <= 0 || limp)) { Fall(f, dt); Plunge(f); if (gone < 1) { gone = Math.Min(1, gone + dt / .2); Mix(Ease(gone)); } Lie(false, dt); if (plungeT <= 0) Drop(f, dt); Drape(dt, 0, 0); Wag(f, dt); Vanes(f, dt); Ears(f, dt); Feelers(f, dt); Petals(f, dt); Brim(f, dt); Lizard(f, dt); Sea(f, dt); Hair(f, dt); Laps(f, dt); Flags(f, dt); Links(f, dt); Quills(f, dt); Hell(f, dt); Paunch(f, dt); Grave(f, dt); Sand(f, dt); Fae(f, dt); Flora(f, dt); Gems(f, dt); Look(f, dt, false); Lie(true, dt); return; }
            if (!dead && lostR != null) lostR.T = lostL.T = lostH.T = lostT.T = -1;
            worn = To(worn, Worn(f) * (won ? .35 : 1), dt, 2.5);
            Reel(dt); Stand(f, dt); if (rig != "human") { Heed(f, dt); Shield(); }
            if (won) Cheer(f, dt); else joyful = false;
            if (f.IceT <= 0 && f.StoneT <= 0) Shaken();
            WarCry(f, dt); Rage(f, dt); State(f, dt); Plunge(f);
            if (soft >= 1 && struck <= 0 && atk > 0 && drawn < .5 && rig == "human") soft = 0; // a blow he had no time to draw back for: the arm goes there, it does not jump there
            if (soft < 1) { soft = Math.Min(1, soft + dt / .1); Loosen(Ease(soft)); }
            if (entered < 1) Enter(f, dt);
            if (ready < 1) { ready = Math.Min(1, ready + dt / (f.Def.Has("fly") ? .7 : Planted.Contains(k) ? .4 : .3)); Mix(Ease(ready)); }
            Settle(f, dt);
            Maw(f, dt); Grasp(f, dt); Weather(f, dt);
            Drape(dt, .05 + m * (.16 + .085 * v) + Math.Max(0, -body.RX) + .5 * air, -(body.RY - spun) * .5 - body.RZ); Wag(f, dt); Vanes(f, dt); Ears(f, dt, won); Feelers(f, dt); Petals(f, dt); Brim(f, dt); Lizard(f, dt, won); Sea(f, dt, won); Hair(f, dt); Laps(f, dt); Flags(f, dt); Links(f, dt); Quills(f, dt, won); Hell(f, dt, won); Paunch(f, dt); Grave(f, dt, won); Sand(f, dt, won); Fae(f, dt, won); Flora(f, dt, won); Gems(f, dt, won);
            Look(f, dt, won); Tossed(dt);
        }

        /// <summary>How far his blow has gone, 0 to 1; 1 when he strikes none. At about .2 the blade is where the foe stands.</summary>
        public double Swung => 1 - atk;
        /// <summary>How wide his eyes are now: 1 as made, about 0 shut.</summary>
        public float Open { get; private set; } = 1;
        double blinkIn, blink;

        /// <summary>Eyes: he blinks now and then, screws them up at a blow, opens them wide in fear, shuts them when he sleeps or falls.</summary>
        void Look(Fighter f, double dt, bool won)
        {
            Speak(f, dt, won); Fingers(f, dt, won); Tread(); Rested(); Smoulder(dt); if (eyes == none) return;
            if (blink > 0) blink = Math.Max(0, blink - dt / .16); else if ((blinkIn -= dt) <= 0) { blink = 1; blinkIn = rnd.NextDouble() < .18 ? .12 : 1.8 + rnd.NextDouble() * 3.6; } // sometimes twice in a row
            double to = 1, rate = 16;
            if (f != null)
            {
                if (plungeT > 0 && !limp) to = 1.25;
                else if (dead) { to = Fallen > .35f ? .08 : .5; rate = 12; }
                else if (f.SleepT > 0 || f.SunT > 0) { to = .08; rate = 7; }
                else if (f.IceT > 0 || f.StoneT > 0) to = Open; // caught as he was
                else if (Hit > .3f) { to = .3; rate = 34; }
                else if (f.FearT > 0) to = 1.22;
                else if (won) to = .62;
                else if (heed > .2) to = cover > .5 ? .5 : 1.25;
                else if (atk > 0) to = .78; else to = 1 - .34 * worn - .4 * Math.Max(0, -galeZ); // heavy lids; the wind in his eyes
            }
            else if (drowsy > .05) { to = 1 - .92 * drowsy; rate = 9; }
            Open = (float)To(Open, to, dt, rate);
            bool still = f != null && (dead || f.IceT > 0 || f.StoneT > 0); double lid = still ? 1 : 1 - .92 * Sin(blink * Math.PI), y = Math.Max(.08, Math.Min(Open, Open * lid));
            eyes.SY *= (float)y; if (lidL != none && lidL != null) { lidL.SY *= (float)Clamp(y); lidR.SY *= (float)Clamp(y); } double wide = 1 + .12 * (1 - Clamp(y)) + .3 * Math.Max(0, Open - 1); eyes.SX *= (float)wide; Glance(f, dt, still); Brows(f, dt, won, still);
        }

        /// <summary>A cloak hangs on a spring: it streams back at a run, swings on when he stops or turns, and stirs in the wind.</summary>
        void Drape(double dt, double back, double side)
        {
            if (cape == none) return; back += 1.4 * over; // falling, it stands up behind him
            if (!dead) { double g = Math.Abs(galeX) + Math.Abs(galeZ); back += Math.Max(-.1, -galeZ * .75) + (g - Math.Max(0, galeZ)) * .12 + g * .06 * Sin(idle * 11); side += galeX * .75 + g * .08 * Sin(idle * 8.3 + 1); }
            back = Math.Min(.8 + .5 * over, back + Sin(idle * 1.4) * .025 + m * Sin(idle * 9.5) * .05); side += Sin(idle * .9 + 1) * .03 + m * Sin(phase) * .07;
            for (double left = dt; left > 1e-6; left -= .02) { double h = Math.Min(.02, left); blownV += ((back - blown) * 70 - blownV * 8) * h; blown += blownV * h; swayedV += ((side - swayed) * 60 - swayedV * 7) * h; swayed += swayedV * h; }
            cape.RX += (float)Clamp(blown, -.04, 1.3); cape.RZ += (float)Clamp(swayed, -.5, .5); cape.SY *= (float)(1 + .05 * Clamp(blown));
        }

        double wagT, wagV, wagS, wagSV, droop; // how far the tail has swung aside and how fast; droop: the turn that lays it along the legs

        /// <summary>A tail: it wags as he stands, swings against his steps, rises at a run and lags behind when he turns or strikes; its end comes last.</summary>
        double glee;
        void Wag(Fighter f, double dt)
        {
            if (tl[0] == none) return;
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0 || f.SleepT > 0); double e = dead ? Ease(Fallen) : 0;
            if (!still && !dead) wagT += dt * (1.9 + 1.2 * m);
            if (k == "hound" || k == "drakeling") { glee = To(glee, dead || still ? 0 : joyful ? 1 : f == null ? Clamp(Sin(wagT * .42) * 1.6) : m > .3 || atk > 0 ? .12 : .5, dt, 4); for (int i = 0; i < 3; i++) { tl[i].RY += (float)((.38 - .06 * i) * glee * Sin(wagT * 6.5 - i * .7)); if (i == 0) body.RY += (float)(.035 * glee * Sin(wagT * 6.5 + 1)); } if (f != null && f.FearT > 0 && k == "hound") tl[0].RX -= 1.5f; } // a dog's tail says what he feels
            double want = dead ? 0 : still ? wagS : -(body.RY - spun) * .9 + (atk > 0 ? Sin(atk * Math.PI) * (blow % 2 == 0 ? .5 : -.5) : 0);
            for (double left = dt; left > 1e-6; left -= .02) { double h = Math.Min(.02, left); wagSV += ((want - wagS) * 55 - wagSV * 7) * h; wagS += wagSV * h; }
            double slow = (1 - m) * (1 - e), step = m * (1 - e), lift = m * Math.Min(.3, .06 + v * .05) + .35 * air + .12 * guard * (1 - m) - .1 * Hit; lift *= 1 - e;
            for (int i = 0; i < 3; i++)
            {
                double late = i * .85, far = .55 + .35 * i;
                tl[i].RY += (float)(far * (slow * .16 * Sin(wagT - late) + step * .2 * Sin(phase - late)) + wagS * (.35 + .12 * i) + (i == 0 ? fallTwist * -.5 : .22) * e);
                if (rig == "human") tl[i].RZ += (float)((i == 0 ? .75 : .3) * (fallTwist > 0 ? -1 : 1) * e); // beside his legs, not under them
                tl[i].RX += (float)(lift * (i == 0 ? .7 : -.28) + .05 * slow * Sin(idle * 1.3 - late) + .07 * step * Sin(phase * 2 - late) + e * (i == 0 && rig == "human" ? droop : 0) + (rig == "human" ? 0 : Ease(asleep) * (k == "basilisk" ? (i == 0 ? .1 : .06) : i == 0 ? droop + .5 : -.12)));
            }
        }

        double vaneT, open = .2; // small wings on the back: the beat, and how far they are spread
        /// <summary>They breathe at rest, beat at a run and open wide for a blow, a cast or a fall.</summary>
        void Vanes(Fighter f, double dt)
        {
            if (vane[0] == none) return;
            bool still = f != null && (f.IceT > 0 || f.StoneT > 0 || f.SleepT > 0); double e = dead ? Ease(Fallen) : 0;
            if (!still && !dead) vaneT += dt * (1.6 + 9 * m + 5 * Math.Sin(Math.Min(1, atk) * Math.PI));
            open = To(open, dead ? .9 : still ? open : Math.Max(Math.Max(.22 + .3 * m, atk > 0 ? .95 : 0), Math.Max(special > 0 ? 1 : 0, Math.Max(air, Hit * .8))), dt, 9);
            double beat = Sin(vaneT) * (.05 + .22 * m + .12 * open) * (1 - e);
            for (int i = 0; i < 2; i++) { int sg = i == 0 ? -1 : 1; vane[i].RY += (float)(sg * ((1 - open) * .75 - open * .25 - beat * .7 - .32 * e)); vane[i].RZ += (float)(sg * (beat + open * .12 - .06)); }
        }

        static double BlowTime(Fighter f) => Math.Min(.45, Math.Max(.26, f.Def.Cooldown * .55));
        bool early;

        /// <summary>What happened to him since the last frame.</summary>
        void Follow(Fighter f, double dt)
        {
            idle += dt;
            double dx = f.X - (lx ?? f.X), dz = f.Z - (lz ?? f.Z); lx = f.X; lz = f.Z;
            double now = dt > 1e-6 ? Math.Sqrt(dx * dx + dz * dz) / dt : 0; if (now > 14) now = 0; // carried or sent somewhere: not his own steps
            if (f.KX * f.KX + f.KZ * f.KZ > 4) now *= .3; // sliding from a push
            v = To(v, now, dt, 12); m = To(m, v > .35 ? 1 - .75 * pent : 0, dt, 10);
            double size = Math.Max(.4, Model.Scale) * (float)Math.Max(.6, rig == "human" ? 1 : .8);
            phase += gait != null ? dt * v / stride * Math.PI * 2 : dt * v / size * (rig == "human" ? 3.3 * way.Pace * each : 2.6); // hoofs keep step with the ground
            if (f.Attacking > lastAtk + 1e-6)
            {
                if (early && f.Attacking <= .35) { atkLen = f.Attacking; atk = Math.Max(0, atk - dt / atkD); } // the swing he has begun lands now
                else { blow = f.Blows; atk = 1; atkLen = f.Attacking; atkD = BlowTime(f); }
                early = false; if (atkLen > .35) { special = 1; castLen = Math.Max(.5, atkLen); atk = 0; }
            }
            else { atk = Math.Max(0, atk - dt / atkD); if (atk <= 0) { early = false; blow = f.Blows; } }
            special = special > 0 ? Math.Max(0, special - dt / Math.Max(.5, castLen)) : 0;
            lastAtk = f.Attacking;
            if (!double.IsNaN(lastHp) && f.Hp < lastHp - .5)
            {
                double share = (lastHp - f.Hp) / Math.Max(1, f.MaxHp); Hit = (float)Math.Max(Hit, Clamp(.35 + share * 2.5));
                double kx = f.KX, kz = f.KZ, l = Math.Sqrt(kx * kx + kz * kz); if (l < .2 && f.LastBy != null) { kx = f.X - f.LastBy.X; kz = f.Z - f.LastBy.Z; l = Math.Sqrt(kx * kx + kz * kz); }
                if (l > 1e-4) { double c = Math.Cos(f.Face), s = Sin(f.Face); hitX = (kx * c - kz * s) / l; hitZ = (kx * s + kz * c) / l; } else { hitX = 0; hitZ = -1; }
                Jolt(share); lastShare = share;
            }
            Hit = (float)Math.Max(0, Hit - dt * 3.6); lastHp = f.Hp;
            air = To(air, !f.Def.Has("fly") && f.Y > .25 || f.Arc != null || f.GumT > 0 || f.Y < -.08 && f.DeadT < 5.9 && !f.Def.Has("fly") && !f.Under ? 1 : 0, dt, 14);
            bool out_ = f.SleepT > 0 || f.SunT > 0, ready = f.Target != null && !f.Dead && !out_ && v < .5;
            aim = To(aim, ready ? 1 : 0, dt, 9); guard = To(guard, f.Target != null || f.Hold ? 1 : 0, dt, 6); watch = To(watch, f.Hold && !dead ? 1 : 0, dt, 6);
            if (!ready && !out_ && f.Target != null && !f.Dead) { double tx = f.Target.X - f.X, tz = f.Target.Z - f.Z; ready = Math.Sqrt(tx * tx + tz * tz) - f.R - f.Target.R < f.Def.Range + .15 + v * .16; } // he raises his arm on the last steps
            soon = !ready || atk > 0 || f.Cd >= .9 ? 0 : f.Cd > 0 ? 1 - f.Cd / .9 : To(soon, 0, dt, 3); // it fades if there is nobody to cast it on
            wind = To(wind, ready && atk <= 0 && f.Cd < .3 && f.Cd >= 0 ? 1 : 0, dt, wind > .5 && atk > 0 ? 30 : 13);
            if (atk <= 0 && special <= 0 && ready && wind > .55 && f.Cd > 0 && f.Cd < BlowTime(f) * (Hurls.ContainsKey(k) ? .12 : .2) && (f.Def.Kind == "melee" || f.Def.Kind == "charge" || Hurls.ContainsKey(k)) && f.IceT <= 0 && f.StoneT <= 0 && f.SleepT <= 0 && f.FrogT <= 0) { early = true; blow = f.Blows + 1; atk = 1; atkLen = .3; atkD = BlowTime(f); } // he lets fly a little before the harm is dealt, so that the blade is there when it is
            if (f.Shifted && !wolf) { wolf = true; special = 1; castLen = .7; }
            if (f.Dead && !dead)
            {
                dead = true; fast = Clamp(Math.Max(v, f.Run > 0 ? 3 : 0) / 6, 0, 1); offT = 0; fallBack = hitZ <= .25 ? -1 : 1; fallRoll = (rnd.NextDouble() - .5) * .5 + hitX * .3; fallTwist = (rnd.NextDouble() - .5) * .9; fallV = 1.2; ChooseFall(lastShare); Unturn(); if (f.FallX != 0 || f.FallZ != 0) { kneel = flung = 0; fallBack = 1; fallRoll = fallTwist = 0; fallV = .9; }
            }
            else if (!f.Dead && dead) { dead = false; fall = 0; Fallen = 0; Hit = 0; offT = 0; kneltAt = kneel = flung = 0; } // raised again
        }

        /* ---- alive ---- */

        void Stand(Fighter f, double dt)
        {
            if ((lookIn -= dt) <= 0) { lookIn = 1.2 + rnd.NextDouble() * 2.5; lookTo = (rnd.NextDouble() - .5) * (f == null ? .9 : .35); }
            look = To(look, lookTo * (way.Quick ? 1.4 : 1), dt, way.Quick ? 15 : 4); if (way.Quick) lookIn -= dt * .8;
            double sq = Hit * .1; body.Size(1 + sq * .5, 1 - sq, 1 + sq * .5);
            if (rig == "human") Human(f, dt);
            else if (rig == "rider") { Rider(f, dt); Stamp(f, dt); }
            else if (rig == "engine") { rolled = (rolled + v * dt / (Math.Max(.4, Model.Scale) * .42)) % (Math.PI * 2); foreach (var w in wheel) w.RX += (float)rolled; Engine(f, dt); }
            else { Beast(f, dt); if (gait != null) Stamp(f, dt); else Seethe(f, dt); Spent(); if (watch > .01 && atk <= 0) Couch(.2 * watch * (1 - m)); } // crouched to spring
            drowsy = 0; if (f == null) Wait(dt); else if (rig == "human") Between(f, dt);
            if (f != null && f.Def.Has("fly")) root.Y += (float)(.9 + Sin(idle * 2.6) * .1); // a flier hovers
        }

        void Human(Fighter f, double dt)
        {
            bool fight = f != null; spun = raised = 0;
            double go = way.Tick ? Ticked(phase, Math.PI / 4) : phase, s = Sin(go), c = Math.Cos(go), run = Clamp(.36 + v * .13, .4, .85), A = run * m * way.Reach, br = Sin(idle * 1.9), sw = s * run * m, u = 1 - atk, z = atk > 0 ? Pulse(u) : 0;
            // the legs: thighs swing, the knee folds as the foot comes forward
            legL.RX = (float)(s * A - .06 * m); legR.RX = (float)(-s * A - .06 * m);
            if (way.Limp) legR.RX *= .6f;
            kneeL.RX = (float)(m * (.14 + 1.15 * way.Knee * run * Math.Pow(Math.Max(0, -Math.Cos(go + .35)), .8))); kneeR.RX = (float)(m * (.14 + 1.15 * way.Knee * (way.Limp ? .4 : 1) * run * Math.Pow(Math.Max(0, Math.Cos(go + .35)), .8)));
            body.Y += (float)(m * (Math.Abs(c) * .075 * way.Bob - .055 * Math.Min(1, way.Bob)) + (1 - m) * br * .008);
            body.RX = (float)(m * (.08 + .045 * v)); body.RY = (float)(m * .16 * s); body.RZ = (float)(m * .045 * c);
            if (worn > .01) { double q = 1 - .5 * z; body.RX += (float)(.27 * worn * q); body.RZ += (float)(worn * .075 * m * s); body.RY += (float)(.05 * worn * m * c); legR.RX *= (float)(1 - .35 * worn); kneeR.RX *= (float)(1 - .3 * worn); head.RX += (float)(.3 * worn * q); body.Y += (float)(worn * (1 - m) * .012 * Sin(idle * 5.4)); body.SX *= (float)(1 + .018 * worn * Sin(idle * 5.4)); body.SZ *= (float)(1 + .035 * worn * Sin(idle * 5.4)); } // spent: he stoops, breathes hard, spares a leg
            if (heavy) // a giant rolls from side to side and comes down hard on every step
            {
                double land = Math.Pow(Math.Abs(s), 3); body.RZ += (float)(m * .085 * c); body.X += (float)(m * .05 * c); body.Y -= (float)(m * .045 * land); body.RX += (float)(m * .05 * land); body.RY += (float)(m * .1 * s);
                kneeL.RX += (float)(m * .16 * land); kneeR.RX += (float)(m * .16 * land); legL.RZ -= (float)(m * (.06 + .085 * c)); legR.RZ += (float)(m * (.06 - .085 * c)); // the legs stay upright and wide apart
            }
            if (gowned) // short steps under a long skirt, or the knees would come through it; the skirt sways instead
            {
                legL.RX *= .5f; legR.RX *= .5f; kneeL.RX *= .4f; kneeR.RX *= .4f; body.RZ += (float)(m * .05 * c); body.RY += (float)(m * .1 * s); body.RX *= .6f;
            }
            Footed(body.RX, 0); // he leans into the run from the hips: the leg he stands on is upright, its sole flat
            // a fighting stance: one foot forward, a little crouched
            double st = guard * (1 - m);
            legL.RX -= (float)(.30 * st); kneeL.RX += (float)(.34 * st); legR.RX += (float)(.20 * st); kneeR.RX += (float)(.26 * st); body.Y -= (float)(.03 * st); body.RX += (float)(.05 * st);
            if (watch > .01) { double w = watch * (1 - m) * (gowned ? .4 : 1); legL.RX -= (float)(.2 * w); kneeL.RX += (float)(.24 * w); legR.RX += (float)(.13 * w); kneeR.RX += (float)(.24 * w); legL.RZ -= (float)(.1 * w); legR.RZ += (float)(.1 * w); body.RX += (float)(.09 * w); } // «Стоять»: braced, low, feet apart
            // waiting, he shifts his weight from foot to foot; the feet stay where they are
            { double w = (1 - m) * (1 - .7 * guard) * Math.Max(-1, Math.Min(1, Sin(idle * .55) * 1.8)); body.X += (float)(.035 * w); body.RZ -= (float)(.035 * w); legL.RZ += (float)(.035 * w); legR.RZ += (float)(.035 * w); (w > 0 ? kneeL : kneeR).RX += (float)(.16 * Math.Abs(w)); (w > 0 ? legL : legR).RX -= (float)(.08 * Math.Abs(w)); body.RY += (float)(.05 * w); }
            Footing(st);
            // arms at ease: they swing against the legs, bent at a run
            double bend = .28 + .6 * m + .15 * st + .5 * way.Hang;
            Arm(armL, elbL, -.12 - .3 * m - way.Hang - sw * .8, bend); Arm(armR, elbR, -.12 - .3 * m - way.Hang + sw * .8, bend);
            armL.RZ = (float)(-.07 - .02 * br - way.Spread); armR.RZ = (float)(.07 + .02 * br + way.Spread);
            Wary(f, dt); Heed(f, dt); Depth(f); Weapons(f, dt, s, sw, u, z, br, fight); Crowd(f, dt); Carried(dt); Kneel(f, dt);
            if (watch > .01 && k != "bomber" && k != "banner") { double w = watch * (1 - m) * (1 - wind) * (atk > 0 ? 0 : 1) * (1 - aim); armR.RX -= (float)(.22 * w); elbR.RX -= (float)(.3 * w); armL.RX -= (float)(.22 * w); elbL.RX -= (float)(.26 * w); } // hands up, ready
            Hold(s, f != null && f.SpinT > 0); if (f == null || !f.Def.Has("fly")) Plant(); Bounce();
            body.Y += (float)(held.Hop * (1 - Hit * .5));
            // the head stays level, looking at the foe or about
            head.RX += (float)(-body.RX * .75 + br * .015); head.RY += (float)(-body.RY * .8 + look * (1 - .8 * guard)); head.RZ -= (float)(body.RZ * .7);
            body.RY += (float)spun; // a whirl takes the head along
            Mates(f, dt); if (Pikes(k)) Pike(f, dt); else if (Hafts(k)) Haft(f, dt); else if (k == "darter") Pipe(f, dt, z); else if (k == "gardener") Can(f, dt, sw); else if (k == "siren") Conch(f, dt, Math.Max(z, special > 0 ? Sin(Math.Min(1, special) * Math.PI) : 0)); else if (k == "huckster") Purse(dt); else if (k == "lender") { Cane(f, dt); Pointed(); } else if (Staffs.Contains(k)) Lean(f, dt); else Pointed();
            if (Shouldered.Contains(k)) Shoulder(f, dt); else if (Low.Contains(k)) Blade(f, dt);
            if (!dead && !Prowls.ContainsKey(k)) { ribs = To(ribs, f == null || Fit(f) ? 1 : 0, dt, 9); Ribs(armR, elbR, 1); if (bow == none) Ribs(armL, elbL, -1); if (!Pikes(k)) Clear(f); }
            if (Prowls.ContainsKey(k)) OnFours(f, dt);
            if (f == null) Bearing(dt);
            Shield();
            if (bow != none) { bow.RX = -(armL.RX + elbL.RX) - body.RX - (float)raised; bow.RZ += (float)(.45 * aim); /* held aslant, clear of his face */ Bowstring(f, dt); }
        }

        /// <summary>A shaft pointed at total: the elbow is drawn back before the blow and straightens into it, the body follows.</summary>
        void Thrust(double total, double z)
        {
            double w = wind * (1 - z); Arm(armR, elbR, total - .12 * z, .75 + .8 * w - .75 * z); armR.RZ = 0; armR.Z += (float)(.1 * z - .1 * w); armR.Y += (float)(.03 * z); body.RX += (float)(.14 * z - .06 * w); body.Z += (float)(.24 * z - .05 * w);
        }

        void Weapons(Fighter f, double dt, double s, double sw, double u, double z, double br, bool fight)
        {
            double sp = special > 0 ? Sin(Math.Min(1, special) * Math.PI) : 0, cd = f != null ? f.Cd : 0, CD = f != null ? f.Def.Cooldown : 1; bool moving = m > .5;
            bool loaded = f == null || cd < CD * .6;
            switch (k)
            {
                case "archer": case "ranger": case "hawkeye": case "were":
                    if (k == "were" && wolf)
                    {   // a wolf: hunched, claws forward, raking left and right; rearing up as he turns
                        double sl = z; bool alt = blow % 2 == 0; body.RX = .42f; head.RX = -.1f; float bristle = (float)(1 + .16 * sp + .07 * wind + .02 * Sin(idle * 3)); maul.SX *= bristle; maul.SY *= bristle; maul.SZ *= bristle; // the hair on his back stands up
                        Arm(armR, elbR, -1.1 - (alt ? 0 : 1.2 * sl) + sw * .5, .6 * (1 - sl)); Arm(armL, elbL, -1.1 - (alt ? 1.2 * sl : 0) - sw * .5, .6 * (1 - sl)); armR.RZ = .3f; armL.RZ = -.3f;
                        if (sp > 0) { body.RX = (float)(.42 - .8 * sp); Arm(armL, elbL, -1.1 - 1.6 * sp, .3); Arm(armR, elbR, -1.1 - 1.6 * sp, .3); }
                        break;
                    }
                    {   // the bow arm out at the foe, the other draws to the cheek and lets go
                        double draw = aim * (atk > 0 ? Ease((u - .45) / .55) * .4 : Clamp(1 - cd / Math.Max(.35, CD * .55)) * .6 + .4);
                        double l = armL.RX + elbL.RX, r = armR.RX + elbR.RX, q = 1 - aim; // side on to the foe; the string hand goes back level, elbow out
                        Arm(armL, elbL, l + (-1.5 - l) * aim, .45 * q); armL.RZ = (float)(-.07 * q - .55 * aim);
                        if (f != null && atk > 0) draw = Math.Max(draw, .85 * (1 - Ease(u / .3))); // the string hand flies back as the arrow goes
                        armR.RX = (float)((r + .4) * q - 1.5 * aim); elbR.RX = (float)(-.4 * q); armR.RZ = (float)(.07 * q + (-.35 + 1.75 * draw) * aim); elbR.RZ = (float)((-.15 - 2.2 * draw) * aim);
                        body.RY += (float)(.6 * aim); head.RY -= (float)(.45 * aim - .1 * look); body.RX -= (float)(.05 * draw + .06 * z); body.Z -= (float)(.05 * z);
                        // he shoots high over the heads, the farther the higher, and takes the next arrow from his back
                        double far = f?.Target == null ? .5 : Clamp(Math.Sqrt((f.Target.X - f.X) * (f.Target.X - f.X) + (f.Target.Z - f.Z) * (f.Target.Z - f.Z)) / Math.Max(1, f.Def.Range)), kick = atk > 0 ? Pulse(u) : 0; raised = (.16 + .26 * far) * aim * (.55 + .45 * draw) + .07 * kick; body.RX -= (float)raised; Footed(-raised, 0);
                        double get = f == null || CD < 1.1 ? 0 : aim * Sin(Clamp((CD - cd - .22 * CD) / (.42 * CD)) * Math.PI); get = Math.Pow(Math.Max(0, get), .6);
                        if (get > .01) { double a0 = armR.RX, a1 = armR.RZ, b0 = elbR.RX, b1 = elbR.RZ; armR.RX = (float)(a0 + (-2.3 - a0) * get); armR.RZ = (float)(a1 + (.45 - a1) * get); elbR.RX = (float)(b0 + (-2.0 - b0) * get); elbR.RZ = (float)(b1 * (1 - get)); }
                    }
                    break;
                case "darter":
                    Arm(armL, elbL, -1.0 - sw * .3 + (-.62 + sw * .3) * aim, .35 * (1 - aim)); Arm(armR, elbR, -.9 + sw * .3 + (-.6 - sw * .3 + .15 * z) * aim, .35 * (1 - aim)); body.RX -= (float)(.14 * z * aim); break;
                case "shield":
                {
                    double g = f != null && f.Unbrace > 0 ? -.15 + Sin(idle * 9) * .12 : -1.1 - .3 * brace; dip = double.IsNaN(aR) ? g : To(dip, g, dt, f != null && f.Unbrace > 0 ? 18 : 6); armL.RX = (float)dip; elbL.RX = 0; armL.RZ = f != null && f.Unbrace > 0 ? .35f : .05f;
                    Strike(dt, sw, -.42, .9); break;
                }
                case "warden": { double b = f != null && atk > 0 && atkLen < .28 ? z : 0; Arm(armL, elbL, -1.35 - .25 * b, 0); body.Z -= (float)(.06 * b); if (b <= 0) Strike(dt, sw, -.4, .9); break; }
                case "spear": case "spire": case "bamboo": PikeStance(z); break;
                case "angler":
                    { if (f?.Target != null) { double tx = f.Target.X - f.X, tz = f.Target.Z - f.Z; z *= Clamp(.6 - 1.2 * (f.Def.Range - Math.Sqrt(tx * tx + tz * tz) + f.R + f.Target.R), .1, .6); } } // a foe who is close gets a short thrust, not the shaft through him
                    armL.RX = (float)(-.9 - sw * .15); elbL.RX = 0; armL.RZ = 0; Thrust(-1.0 + sw * .08, z); body.RY += (float)(-.12 * z + .1 * wind); legL.RX -= (float)(.25 * z); kneeL.RX += (float)(.25 * z); legR.RX += (float)(.2 * z); break;
                case "triton":
                {
                    double b = sp; PikeStance(z * (1 - b)); armL.RX = (float)(-.9 - sw * .15 - 1.3 * b); elbL.RX = 0; Thrust(-1.0 + sw * .08 - 1.5 * b, b); body.RX -= (float)(.2 * b); break;
                }
                case "hammer": Hammer(f, sw, dt); break;
                case "bomber": Arm(armL, elbL, -2.9, .0); Arm(armR, elbR, -2.9, .0); armL.RZ = -.25f; armR.RZ = .25f; body.RX += (float)(m * .1); break; // the barrel held overhead
                case "banner":
                    armR.RX = (float)(-.5 + sw * .06); armR.RZ = -.15f; elbR.RX = 0; armL.RX = -.8f; armL.RZ = .55f; elbL.RX = 0; body.RY *= .3f;
                    hook.RY = (float)(m * Sin(idle * 7) * .18 + (1 - m) * Sin(idle * 2.6) * .3 - .15 * m); break; // hands stay on the pole; the cloth streams
                case "drummer": { double b = atk > 0 ? Sin(u * Math.PI * 2) : Sin(idle * 5) * .15; Arm(armL, elbL, -.9 - b * .75, .2); Arm(armR, elbR, -.9 + b * .75, .2); body.RX += (float)(.05 * Math.Abs(b)); head.RX += (float)(.12 * Math.Abs(b)); break; }
                case "healer": case "necro": case "icewitch": case "weaver": case "shaman": case "enchant": case "flamepriest": case "sunpriest": case "clock": case "comet": case "tuner": case "shrinker": case "dawn": case "tidepriest": case "stargazer": case "gatekeeper":
                    if (f != null && f.Def.Kind == "melee" && special <= 0) Strike(dt, sw * .4, -.32); else Chant(dt, sw * .2, k == "shaman" ? -.5 : -.32); break;
                case "gardener": break; // see Can
                case "siren": // she lies forward into her swimming, rises and dips with the wave that runs down her tail, and draws herself along with both arms
                {
                    double cast = Math.Max(z, sp), swim = m * (1 - cast), pull = .5 + .5 * Sin(phase * .8), dip = Sin(phase * .8 - .9), lean = .1 + .34 * swim; body.RX = (float)(lean + .07 * swim * dip); body.Z -= (float)(.75 * Sin(body.RX)); body.Y += (float)(swim * (.05 + .07 * dip)); head.RX -= (float)(.3 * swim + .05 * swim * dip);
                    Arm(armL, elbL, -.3 - 1.15 * swim * pull - 1.5 * cast, .3 + .5 * swim * (1 - pull)); Arm(armR, elbR, -.3 - 1.15 * swim * pull - 1.5 * cast, .3 + .5 * swim * (1 - pull)); double wide = .08 + .9 * cast + .75 * swim * Math.Max(0, Sin(phase * .8 + 1.9)); armL.RZ = (float)-wide; armR.RZ = (float)wide; body.RZ = (float)(Sin(idle * 2.2) * .07 * (1 - swim) + .06 * swim * Sin(phase * .4)); break;
                }
                case "spitter": body.RX += (float)(.4 * z - .18 * wind); Arm(armL, elbL, -sw * .6 + .9 * z, .3); Arm(armR, elbR, -.2 + sw * .5 + .9 * z, .3); head.RX -= (float)(.2 * wind); break;
                case "axer": hook.Off = !loaded; Fling(dt, sw); break;
                case "bee": case "puffball": case "slinger": case "netter": case "gummer":
                    if (k != "gummer") Fling(dt, sw); else { Arm(armR, elbR, atk > 0 ? -2.7 + 2.0 * Ease(u / .4) : -.5 + sw * .4 - 2.0 * wind, .5 * (1 - z)); body.RX += (float)(.14 * z); }
                    if (k == "gummer") { double size = f == null ? Bubble(idle) : atk > .3 ? .01 : Clamp(1 - cd / CD, .01); hook.Size(size, size, size); hook.Off = size < .05; } else hook.Off = !loaded;
                    break;
                case "hooker":
                {
                    bool gone = f != null && f.HookOut, twirl = f != null && !moving && !gone && f.Target != null && cd < 1.2;
                    turnA = To(turnA, twirl ? 1 : 0, dt, 9); Arm(armR, elbR, atk > 0 ? -2.7 + 1.5 * Ease(u / .4) : gone ? -1.3 : -.2 + sw * .5 - 2.5 * turnA, .3 * (1 - turnA)); hook.Off = gone; if (twirl) { hook.RX = 0; hook.RY = (float)(idle * 14); hook.RZ = 1.1f; } break;
                }
                case "falcon": Arm(armR, elbR, -1.4 - 1.2 * z + sw * .08, .1); hook.Off = f != null && cd >= CD * .5; break;
                case "thunder":
                {
                    bool load = f != null && aim > .5 && cd > .9 && atk <= 0; turnA = To(turnA, load ? 1 : 0, dt, 7); double kick = atk > 0 ? Pulse(u * 1.3) : 0; // the shot throws the barrel up and him back; then he rams the next one down
                    Arm(armR, elbR, -1.0 - .2 * aim + .35 * turnA - .6 * kick, 0); Arm(armL, elbL, -1.05 - .2 * aim + turnA * (-.6 + Sin(idle * 13) * .35) - .6 * kick, 0); body.RX -= (float)(.24 * kick); Footed(-.24 * kick, 0); body.Z -= (float)(.16 * kick); legR.RX += (float)(.3 * kick); kneeR.RX += (float)(.2 * kick); break;
                }
                case "hurler": hook.Off = !loaded; Fling(dt, sw * .4); break;
                case "iron": Arm(armL, elbL, -.5 - sw * .2 - 1.2 * z, .5 * (1 - z)); Arm(armR, elbR, -.5 + sw * .2 - 1.6 * z, .5 * (1 - z)); armL.RZ = (float)(-1.1 * sp - .05); armR.RZ = (float)(1.1 * sp + .05); break;
                case "walker": Arm(armR, elbR, -1.25 + .6 * z - .4 * wind, 0); Arm(armL, elbL, -.7 - sw * .12, .2); hook.RX -= (float)(buzz += dt * (f != null ? 20 : 4)); body.RZ = (float)(m * Sin(phase) * .08); break;
                case "troll": case "avenger": case "colossus": Strike(dt, sw * .4, -.7, 1.05); body.RX += k == "troll" ? .16f : .08f; body.RZ *= 1.4f; break; // a heavy lumber; the club falls from high
                case "bouncer":
                    if (sp > 0) { Arm(armL, elbL, -.5 - 2.2 * sp, .1); Arm(armR, elbR, -.5 - 2.2 * sp, .1); body.RX -= (float)(.2 * sp); }
                    else { bool alt = blow % 2 == 0; Arm(armR, elbR, -.9 - (alt ? .6 * z : 0), 1.1 * (alt ? 1 - z : 1)); Arm(armL, elbL, -.9 - (alt ? 0 : .6 * z), 1.1 * (alt ? 1 : 1 - z)); body.RY += (float)((alt ? -.5 : .5) * z); }
                    break;
                case "skater": // he stoops over bent knees with his blades flat on the ground; one leg glides while the other pushes off to the side and back, and he leans over the one that glides
                {
                    double pl = Math.Max(0, sw), pr = Math.Max(0, -sw), low = .5 * m, roll = .16 * sw; body.RX = (float)(.1 + .34 * m); body.RZ = (float)roll; legL.RX = legR.RX = legL.RZ = legR.RZ = 0; Footed(body.RX, roll); legL.RZ += (float)(-.06 - pl * .55); legR.RZ += (float)(.06 + pr * .55);
                    legL.RX += (float)(-low + pl * 1.05); kneeL.RX = (float)(low - pl * .55); legR.RX += (float)(-low + pr * 1.05); kneeR.RX = (float)(low - pr * .55); head.RX -= (float)(.2 * m); Strike(dt, sw * .5, -.3); Arm(armL, elbL, -.2 - sw * .9, .5); break;
                }
                case "gustlash": case "zarnica": case "cloudmaid": case "storm":
                {
                    double fl = f != null ? Sin(wing += dt * (k == "gustlash" ? 15 : k == "storm" ? 11 : 9)) * .4 : Sin(wing += dt * 2) * .12, p = Math.Max(z, sp);
                    hook.RZ = (float)-fl; maul.RZ = (float)fl; Dangle(); Arm(armR, elbR, -.4 - 1.9 * p, .4 * (1 - p)); Arm(armL, elbL, -.25 - (k == "cloudmaid" ? 2.0 : .9) * p, .4 * (1 - p)); if (k == "gustlash") armR.RZ = (float)(.1 - .9 * sp); break;
                }
                case "harpy": case "owl":
                {   // the arms are the wings: forearm and hand trail behind the upper arm, hang on the way up and are bent up by the air on the way down
                    double beat = f != null ? (k == "owl" ? 7.5 : 9.5) * (moving ? 1.25 : 1) : 2, wide = f != null ? .62 : .12, fl = Sin(wing += dt * beat) * wide, p = Math.Max(z, sp), lag = Sin(wing - 1) * wide * .55 * (1 - p), end = Sin(wing - 1.7) * wide * .75 * (1 - p), up = Math.Max(0, Math.Cos(wing)) * (f != null ? .28 : 0) * (1 - p); fold = To(fold, f != null ? 0 : 1, dt, 5);
                    armL.RX = armR.RX = (float)(-.12 + (k == "owl" ? .55 : -.9) * p); elbL.RX = elbR.RX = 0; armR.RZ = (float)(1.42 + fl * (1 - p) + .15 * p - .86 * fold); armL.RZ = -armR.RZ; armR.RY = (float)(up + .42 * fold); armL.RY = -armR.RY; elbR.RZ = (float)(lag - .12 * fold); elbL.RZ = -elbR.RZ; wriR.RZ = (float)(end - .1 * fold); wriL.RZ = -wriR.RZ; body.Y -= (float)(fl * .07); Dangle(); if (f == null) Perched(); break;
                }
                case "pixie": { double w = Sin(wing += dt * 26) * .45; hook.RY = (float)(-.35 - w); maul.RY = (float)(.35 + w); Strike(dt, sw * .5, -.35); break; }
                case "imp": { double w = Sin(wing += dt * (moving ? 16 : 6)) * (moving ? .45 : .2); hook.RY = (float)(-.5 - w); maul.RY = (float)(.5 + w); PikeStance(z); break; }
                case "dancer":
                    Strike(dt, sw); Arm(armL, elbL, atk > 0 ? -2.4 * z + .3 : -.4 - sw * .5, .5 * (1 - z)); armL.RZ = (float)(-.1 - .6 * z); if (atk > 0) spun += Ease(u) * Math.PI * 2;
                    if (f != null && f.DodgeT > 0) { double d = Sin(f.DodgeT / .3 * Math.PI); body.RZ += (float)(.55 * d); body.X += (float)(.35 * d); } break;
                case "whirl":
                    if (f != null && f.SpinT > 0) { body.RY = (float)((turnA += dt * 15) % (Math.PI * 2)); Arm(armL, elbL, -.15, 0); Arm(armR, elbR, -.15, 0); armR.RZ = 1.4f; armL.RZ = -1.4f; } else { turnA = 0; Arm(armR, elbR, -.4 + sw * .4, .3); Arm(armL, elbL, -.4 - sw * .4, .3); armR.RZ = .15f; armL.RZ = -.15f; } break;
                case "ghost": body.Y += (float)(.35 + Sin(idle * 1.6) * .09); body.RX = (float)(.1 + .2 * m); Arm(armL, elbL, -1.15 + Sin(idle * 1.8) * .12 - .8 * z, .25 * (1 - z)); Arm(armR, elbR, -1.1 + Math.Cos(idle * 1.8) * .12 - .8 * z, .25 * (1 - z)); Drag(dt, z); break;
                case "genie": body.Y += (float)(.3 + Sin(idle * 1.5) * .08); body.RX = (float)(.05 + .17 * m); maul.RY = (float)(idle * .9); Strike(dt, sw); break;
                case "harpist": Harp(f, dt, z); break;
                case "boa": { double h = f != null && f.BcV != null ? 1 : 0, q = .5 + .5 * Sin(idle * 9); if (h > 0) { Arm(armL, elbL, -1.3 - .2 * q, .5); Arm(armR, elbR, -1.3 - .2 * q, .5); armR.RZ = -.25f; armL.RZ = .25f; } else Strike(dt, sw); 
                    { double wave = phase * .8; body.RX += (float)(.12 * m); body.RY += (float)(.2 * m * Sin(wave)); body.RZ += (float)(Sin(idle * 2) * .05 * (1 - m) + .11 * m * Sin(wave + .9)); body.X += (float)(.1 * m * Sin(wave)); // he creeps: the turns wind this way and that under him, wide and narrow, the trunk swings from side to side
                      double open = .1 * m * (.5 + .5 * Sin(wave * 2)); coil0.RY = (float)(-body.RY - .42 * m * Sin(wave - .7) + (1 - m) * .05 * Sin(idle * 1.1)); coil1.RY = (float)(-.5 * m * Sin(wave - 1.6) + (1 - m) * .06 * Sin(idle * 1.1 - .8)); coil0.RX = -body.RX; coil0.RZ = -body.RZ; coil0.Size(1 + open, 1, 1 + open + .12 * m); coil1.Size(1 + .08 * m * Sin(wave * 2 - 1), 1, 1 + .08 * m * Sin(wave * 2 - 1)); break; } }
                case "chief":
                    Strike(dt, sw, -.5, 1); if (sp > 0) { Arm(armL, elbL, -2.7 * sp, .2); Arm(armR, elbR, -2.7 * sp, .2); armL.RZ = (float)(-.5 * sp); body.RX -= (float)(.25 * sp); head.RX -= (float)(.3 * sp); } break; // the war cry
                case "alpha":
                    Strike(dt, sw, -.5, 1); if (f != null && f.HowlA > 0) { double h = Ease((.8 - f.HowlA) / .25) * Ease(f.HowlA / .2), low = Sin(Clamp((.8 - f.HowlA) / .16) * Math.PI); body.RX = (float)(-.34 * h + .12 * low); head.RX = (float)(-.82 * h + .3 * low); head.RY *= (float)(1 - h); head.RZ += (float)(.05 * h * Sin(idle * 9)); Arm(armL, elbL, -.6 * h, .2); Arm(armR, elbR, -.6 * h, .2); armL.RZ = (float)(-1.3 * h); armR.RZ = (float)(1.3 * h); } break;
                case "houndsman":
                    Strike(dt, sw, -.4, .9); { double e = f != null && f.Slipped && turnA < 1 ? Math.Min(1, Sin((turnA = Math.Min(1, turnA + dt / 1.2)) * Math.PI) * 1.8) : 0; hook.Off = e <= .3; maul.Off = !hook.Off; if (e > 0) { Arm(armL, elbL, -2.6 * e, 0); armL.RZ = (float)(.6 * e); head.RX -= (float)(.2 * e); } } break;
                default:
                    if (Hurls.ContainsKey(k)) Fling(dt, sw);
                    else Strike(dt, sw, -.42, k == "brute" || k == "heaver" || k == "titan" || k == "icegolem" ? 1.05 : 1);
                    if (sp > 0) { Arm(armL, elbL, -2.3 * sp, .3 * (1 - sp)); Arm(armR, elbR, -2.3 * sp, .3 * (1 - sp)); body.RX -= (float)(.12 * sp); } // a skill: both arms up
                    Extras(f, dt); break;
            }
            if (k == "banner" || k == "bomber" || k == "hammer") return;
            if (f != null && f.SpinT <= 0 && f.BcBy != null) { Arm(armL, elbL, -2.0 + Sin(idle * 16) * .4, .4); Arm(armR, elbR, -2.0 - Sin(idle * 16) * .4, .4); } // caught in a boa's coils
        }

        void Dangle() { legL.RX = .35f + (float)(Sin(idle * 2.1) * .08); legR.RX = .28f + (float)(Sin(idle * 2.1 + 1) * .08); kneeL.RX = .5f; kneeR.RX = .65f; body.RY *= .3f; body.RX = (float)(.05 + .18 * m); }

        /// <summary>The little moving things some fighters carry.</summary>
        void Extras(Fighter f, double dt)
        {
            switch (k)
            {
                case "sunflower": maul.Off = f == null || !f.Rooted; turnA = f != null && f.Rooted ? Math.Min(1, turnA + dt * 3) : 0; maul.Size(turnA, .4 + .6 * turnA, turnA); break;
                case "tort": { bool full = f != null && f.TortP != null; hook.Y += (float)((full ? Math.Abs(Sin(idle * 9)) * .05 : 0) + Sin(special * Math.PI) * 1.1); hook.RZ = (float)(full ? Sin(idle * 14) * .07 : Layer + Sin(special * Math.PI) * .5); break; }
                case "planer": hook.Off = f != null && f.PlaneOut != null; break;
                case "snipper": { double o = f == null ? .3 : atk > 0 ? (1 - atk) * .45 : .45 + Sin(idle * 4) * .1; maul.RZ = (float)o; hook.RZ = (float)-o; break; }
                case "turtle": Tuck(f, dt); break;
                case "varan": { double w = guard; hook.Size(1, .35 + .65 * w, .8 + .2 * w); break; }
                case "reaper": { int n = f?.Souls ?? 0; hook.Off = n <= 0; maul.Off = n <= 2; hook.RY = maul.RY = (float)(idle * 2.4 % 6.2832); hook.Y = maul.Y = (float)(1.15 + Sin(idle * .9) * .06); break; }
                case "changeling": if (special > 0) spun += Ease(1 - special) * 4 * Math.PI; break;
                case "secondhand": hook.RY = (float)(-Math.Floor(idle * 2) * Math.PI / 15); break;
                case "chimer": { double b = f?.BellA ?? 0; hook.RX = (float)(Sin((1 - b) * 30) * b * .55); break; }
                case "windup": hook.RZ += (float)(wing += dt * (f == null ? .6 : f.RwT > 0 ? 16 : 1 + 3 * f.Spr)); break;
                case "pendulum": hook.RZ = (float)(Sin(idle * 3.2) * (.22 + Math.Min(.55, (f?.PndS ?? 0) / 80))); break;
                case "alarm": hook.RY = (float)(-idle * 2 % 6.2832); break;
                case "luna": if (f != null) hook.RY = (float)(f.OrbA - f.Face); if (f != null && !f.Dead) hook.Off = true; break; // in battle his moon is drawn where it strikes (Conjured)
                case "spike": case "firetail": if (f != null && f.TailA > 0) spun += (1 - f.TailA / .4) * Math.PI * 2; break;
                case "brute": if (f != null && f.Raged) body.RZ += (float)(Sin(idle * 22) * .07); break;
                case "wolverine": if (f != null && f.CnN > 0) body.RZ += (float)(Sin(idle * 26) * .025 * f.CnN); break;
                case "sharper": if (special > 0) body.RZ += (float)(Sin(special * 14) * .18); break;
            }
        }

        /// <summary>The maul rides on the shoulder, goes up over the wind-up, comes down, and is slung back (both hands on it all along).</summary>
        double swept = -1; // how far the blow has got when the battle is over: he finishes it
        void Hammer(Fighter f, double sw, double dt)
        {
            // at rest the hammer lies over his right shoulder, both hands before his chest; it is swung back beside his head, not through it, and comes down over the top
            const double sling = -3.8, back = -4.25, hit = -.95; Vec calm = new Vec(-.06, 1.2, .32), high = new Vec(.02, 1.44, .38), low = new Vec(-.05, 1.04, .44);
            double w = f?.Def.Stat("windup", .5) ?? .5, t = f?.Swing ?? -1, aM, aside, lean = .12 * m, sq = 0, twist = 0; Vec hand;
            if (joyful && t >= 0) { swept = Math.Max(swept, t) + dt; t = swept > w + .6 ? -1 : swept; } else swept = -1;
            if (t >= 0 && t < w) { double e = Ease(t / w); hand = calm + (high - calm) * e; aM = sling + (back - sling) * e; aside = .62 + .1 * e; lean = -.18 * e; twist = .4 * e; }
            else if (t >= w && t < w + .08) { double e = (t - w) / .08, q = e * e; hand = high + (low - high) * q + new Vec(0, .12, .12) * Sin(q * Math.PI); aM = back + (hit - back) * q; aside = .72 * (1 - q); lean = -.18 + .6 * e; sq = e; twist = .4 - .5 * q; }
            else if (t >= w) { double e = Ease((t - w - .2) / .35); hand = low + (calm - low) * e + new Vec(0, 0, .1) * Sin(e * Math.PI); aM = hit + (sling - hit) * e; aside = .62 * e + .25 * Sin(e * Math.PI); lean = .42 * (1 - e); sq = 1 - e; twist = -.1 * (1 - e); }
            else { hand = calm + new Vec(0, .03 * sw + .012 * Sin(idle * 1.5) * (1 - m), 0); aM = sling + sw * .06; aside = .62; }
            hand += new Vec(0, armR.Y - 1.48, 0); var d = new Vec(aside, -Math.Cos(aM), -Sin(aM)).Unit; if (brow < 0) Skull(); d = Past(hand, d, 1.1, brow + .06);
            Hand(armL, elbL, hand, new Vec(-.8, -1, .1), 1); Hand(armR, elbR, hand + d * .17, new Vec(.8, -1, .1), 1); clutch = 1; body.RY = (float)twist;
            { var x = new Vec(1, 0, 0).Across(d); Set(maul, new Axes(x, -d, Vec.Cross(x, -d)), 1); } maul.X = (float)hand.X; maul.Y = (float)hand.Y; maul.Z = (float)hand.Z;
            body.RX = (float)lean; body.Y -= (float)(.07 * sq); kneeL.RX += (float)(.4 * sq); legL.RX -= (float)(.3 * sq); kneeR.RX += (float)(.3 * sq);
        }

        /* ---- on four legs ---- */

        /// <summary>How a beast goes: how far its legs reach (radians), how much of a step a foot stands, how much the joints fold, each at a walk and at full speed; between which speeds it changes; when each foot comes down at full speed (left and right fore, left and right hind).</summary>
        sealed class Gait { public double Reach, ReachRun, Stand, StandRun, Fold, FoldRun, From, To, Pitch, Hop, Sway; public double[] Beat; }
        static readonly double[] WalkBeat = { .25, .75, 0, .5 }, Trot = { .5, 1, 0, .5 }, Gallop = { .4, .52, 0, .12 }, Amble = { .2, .7, 0, .5 };
        static readonly Dictionary<string, Gait> Paces = new Dictionary<string, Gait>
        {
            ["rider"] = new Gait { Reach = .36, ReachRun = .66, Stand = .62, StandRun = .3, Fold = .7, FoldRun = 1.5, From = 1.4, To = 3.6, Pitch = .11, Hop = .11, Sway = .02, Beat = Gallop },
            ["steppe"] = new Gait { Reach = .36, ReachRun = .66, Stand = .62, StandRun = .3, Fold = .7, FoldRun = 1.5, From = 1.4, To = 3.6, Pitch = .11, Hop = .11, Sway = .02, Beat = Gallop },
            ["stag"] = new Gait { Reach = .34, ReachRun = .56, Stand = .62, StandRun = .34, Fold = .7, FoldRun = 1.4, From = 1, To = 2.8, Pitch = .1, Hop = .12, Sway = .02, Beat = Gallop },
            ["hound"] = new Gait { Reach = .42, ReachRun = .8, Stand = .6, StandRun = .3, Fold = .6, FoldRun = 1.2, From = 1.2, To = 3.4, Pitch = .16, Hop = .14, Sway = .02, Beat = Gallop },
            ["beast"] = new Gait { Reach = .3, ReachRun = .42, Stand = .62, StandRun = .5, Fold = .9, FoldRun = 1.4, From = .9, To = 2.1, Pitch = .025, Hop = .03, Sway = .05, Beat = Trot },
            ["mammoth"] = new Gait { Reach = .27, ReachRun = .36, Stand = .66, StandRun = .56, Fold = .85, FoldRun = 1.2, From = .8, To = 2, Pitch = .02, Hop = 0, Sway = .06, Beat = Amble },
            ["basilisk"] = new Gait { Reach = .36, ReachRun = .48, Stand = .62, StandRun = .5, Fold = .9, FoldRun = 1.3, From = .9, To = 2, Pitch = 0, Hop = 0, Sway = .06, Beat = Trot },
        };
        readonly Gait gait;
        double stride = 2, sunk, haste, pitch;

        static double Part(double x) => x - Math.Floor(x);

        /// <summary>Sets the four legs and the body over them. A foot stands and goes back as fast as the ground does, then folds and is carried forward; the body sinks as far as the standing feet need, and flies between two bounds of a gallop.</summary>
        void Legs(double dt)
        {
            var g = gait; haste = To(haste, Ease((v - g.From) / (g.To - g.From)), dt, 7); double q = haste, reach = g.Reach + (g.ReachRun - g.Reach) * q, stand = g.Stand + (g.StandRun - g.Stand) * q, fold = g.Fold + (g.FoldRun - g.Fold) * q, turn = phase / (Math.PI * 2);
            int l0 = Model.Find("leg0"), s0 = Model.Find("shin0"); double high = Model.Bones[l0].Pos[1], knee = -Model.Bones[s0].Pos[1], low = high - knee; stride = Math.Max(.25, 2 * high * Sin(reach) / stand * Model.Scale);
            pitch = m * q * g.Pitch * -Math.Cos((turn - .2) * Math.PI * 2); double cp = Math.Cos(pitch), sp = Sin(pitch), sum = 0, w = 0;
            for (int i = 0; i < 4; i++)
            {
                double p = Part(turn - WalkBeat[i] - (g.Beat[i] - WalkBeat[i]) * q), a, b = 0; bool hind = i > 1;
                if (p < stand) a = reach * (2 * p / stand - 1);
                else { double t = (p - stand) / (1 - stand), up = Sin(Math.PI * Math.Pow(t, .8)); a = reach * Math.Cos(Math.PI * t); b = fold * up * (hind ? -.8 : 1); a += hind ? .25 * b * -1 * .5 : -.22 * b; }
                a *= m; b *= m; leg[i].RX += (float)a; shin[i].RX += (float)b;
                if (p >= stand) continue; double c = Math.Pow(Sin(Math.PI * p / stand), .5), fy = high - knee * Math.Cos(a) - low * Math.Cos(a + b), fz = Model.Bones[Model.Find("leg" + i)].Pos[2] - knee * Sin(a) - low * Sin(a + b); sum += (fy * cp - fz * sp) * c; w += c;
            }
            double to = w > .15 ? -sum / w : g.Hop * q * high; sunk = To(sunk, to * m, dt, 9 + 9 * q); body.Y += (float)sunk; body.RX += (float)pitch; body.RZ += (float)(m * g.Sway * (1 - .5 * q) * Sin(turn * Math.PI * 2));
            if (m < .5 && guard < .5) { double ease = Ease((Sin(idle * .35) - .35) * 3) * (1 - 2 * m); int i = Sin(idle * .175) > 0 ? 2 : 3; leg[i].RX += (float)(-.16 * ease); shin[i].RX += (float)(.34 * ease); body.RZ += (float)((i == 2 ? .015 : -.015) * ease); } // at ease it rests one hind leg
        }

        void Rider(Fighter f, double dt)
        {
            double g = phase, run = f != null ? f.Def.Stat("run", 4) : 4, stun = f != null ? Math.Max(.1, f.Def.Stat("stun", 1)) : 1, rear = f != null && f.Rear > 0 ? Sin(Math.Min(1, f.Rear / stun) * Math.PI) : 0, z = atk > 0 ? Pulse(1 - atk) : 0;
            Legs(dt); for (int i = 0; i < 4; i++) { double paw = Sin(idle * 9 + i * Math.PI) * .3; leg[i].RX += (float)((1 - m) * (i < 2 ? -rear * (.75 + paw) : rear * .5)); shin[i].RX += (float)((1 - m) * (i < 2 ? rear * (1.35 + paw) : 0)); }
            body.Y += (float)(rear * .32 + Sin(idle * 1.4) * .012); body.RX += (float)(-rear * .55 + Hit * .08);
            headP.RX = (float)(m * (.1 * haste - pitch * 1.6 + (1 - haste) * Sin(g * 2) * .05) - rear * .5 + (1 - m) * (Sin(idle * .9) * .06 + Math.Max(0, Sin(idle * .37)) * .12)); headP.RY = (float)(look * .6 * (1 - m));
            tail.RX = (float)(.35 + m * (.7 + Sin(g * 2) * .15) + (1 - m) * Sin(idle * 1.7) * .1); tail.RZ = (float)((1 - m) * (Sin(idle * 2.1) * .12 + Math.Max(0, Sin(idle * .7) - .5) * 1.0 * Sin(idle * 7))); // now and then he drives the flies off
            rider.RX = (float)(m * (.06 + .16 * haste) + rear * .5 - pitch * .9 - Hit * .2 * Math.Sign(hitZ == 0 ? 1 : -hitZ)); rider.RY = (float)(k == "steppe" ? 0 : look * .2);
            if (k == "steppe") { Bowman(f, dt); Heels(rear); return; }
            lanceA = To(lanceA, f != null && f.Run >= run ? -.06 : -1, dt, 7); lance.RX = (float)(lanceA + (-.04 - lanceA) * Math.Max(z, wind * .45) * (1 - .5 * m)); lance.Z = (float)(.22 - .12 * wind + z * .5); rider.RX += (float)(z * .16 - wind * .06); Heels(rear); // he lowers the lance and stabs
        }

        void Beast(Fighter f, double dt)
        {
            double u = 1 - atk, z = atk > 0 ? Pulse(u) : 0, s = Sin(phase), g = phase, sp = special > 0 ? Sin(special * Math.PI) : 0, a, fl; bool fight = f != null, moving = m > .5;
            int n0 = atk > 0 ? blow : blow + 1; double sd = n0 % 2 == 0 ? 1 : -1, across = atk > 0 ? Ease(u / .3) * 2 - 1 : -1; // beasts change sides too; across: a sweep from the one to the other
            void Six(double q, double wide) { double w = m * Sin(phase * q) * wide; double up = m * wide * .75, c = Math.Cos(phase * q); for (int i = 0; i < 4; i++) { leg[i].RY += (float)w; if (i % 2 == 0) leg[i].RZ -= (float)(up * Math.Max(0, c)); else leg[i].RZ += (float)(up * Math.Max(0, -c)); } body.Y += (float)(m * Math.Abs(Sin(phase * q)) * .025 + (1 - m) * Sin(idle * 1.6) * .01); a = w; }
            void Four(double wide, double lag) { for (int i = 0; i < 4; i++) leg[i].RX = (float)(m * Sin(phase + (i % 2 == 1 ? 0 : Math.PI) + (i > 1 ? lag : 0)) * wide); }
            body.RX += (float)(-.1 * Hit); a = 0; tail.RX += (float)(m * (.3 + Sin(g * 2) * .12) + z * .4); tail.RZ += (float)((1 - m) * Sin(idle * 2.1) * .28 + m * Sin(g) * .12);
            switch (k)
            {
                case "slime": case "slimelet": case "jking": case "droplet": case "mimic": case "studen":
                {   // it hops along, squashing as it lands; on a blow it springs forward and flattens
                    if (f != null && f.Leaping) { double st = Clamp(f.VY * .035, -.25, .3); body.Size(1 - st * .6, 1 + st, 1 - st * .6); return; }
                    double step = phase * .9 / Math.PI, way = step - Math.Floor(step), low = way < .3 ? Sin(way / .3 * Math.PI) : 0, t = Math.Max(0, (way - .3) / .7), hop = m * 4 * t * (1 - t), pull = m * Math.Abs(Math.Cos(t * Math.PI)) * Math.Min(1, 6 * Math.Min(t, 1 - t)), sq = m * (low * .24 + hop * .05) + (1 - m) * Sin(idle * 2.6) * .04 + Hit * .12; // it gathers itself on the ground, stretches as it leaves it and as it comes down, and is round at the top
                    double leap = atk > 0 && sd < 0 ? Sin(Clamp(u / .45) * Math.PI) : 0, quake = atk > 0 ? Sin(u * 21) * Math.Exp(-u * 3.5) * u * (1 - u) * 1.1 : 0; // every other time it comes down on the foe from above; then it trembles
                    body.Y += (float)(hop * .46 + .38 * leap); body.Z += (float)(z * .32); body.RX += (float)(.22 * z - .14 * wind + .2 * m * Math.Cos(t * Math.PI) * Math.Min(1, 6 * Math.Min(t, 1 - t))); body.Size(1 + sq - .11 * pull + z * .14 - wind * .07 + quake - .08 * leap, 1 - sq + .2 * pull - z * .18 + wind * .15 - quake + .16 * leap, 1 + sq - .11 * pull - z * .05 - wind * .07 + quake - .08 * leap);
                    double air = Clamp(hop * 1.6 + leap), wide = 1 - .3 * air + .16 * m * low; skirt.Size(wide, 1 + .5 * air, wide); skirt.Y += (float)(.05 * air); // the puddle is drawn up into the drop, and runs out as it lands
                    if (k == "mimic") Glass(fight, z, wind, atk > 0 ? u : 1, hop);
                    if (k == "studen") { int n = f?.JcS?.Count ?? 0; wingL.Off = n <= 0; wingR.Off = n <= 3; } // the shots stuck in him
                    return;
                }
                case "pdragon":
                    if (f?.SegP != null)
                    {   // the drums set along his path, bobbing on their little legs
                        double cf = Math.Cos(f.Face), sf = Sin(f.Face), sc = Model.Scale;
                        for (int i = 0; i < seg.Length && i < f.SegP.Length; i++) { var q = f.SegP[i]; double dx = q[0] - f.X, dz = q[1] - f.Z; seg[i].X = (float)((dx * cf - dz * sf) / sc); seg[i].Y = (float)(m * Math.Abs(Sin(phase * .5 - i * .8)) * .1); seg[i].Z = (float)((dx * sf + dz * cf) / sc); seg[i].Rot(0, Math.Atan2(q[2], q[3]) - f.Face, m * Sin(phase * .5 - i * .8) * .05); }
                    }
                    else
                    {   // standing about: a slow ripple runs down the body, each drum turned the way its neighbours lie
                        double At(double i) => i < 0 ? 0 : .5 * Sin(i * .9) + .16 * Sin(i * 1.1 - idle * 1.3) * Math.Min(1, i / 3);
                        for (int i = 0; i < seg.Length; i++) { seg[i].X = (float)At(i); seg[i].Y = 0; seg[i].Rot(0, Math.Atan2(At(i - 1) - At(i + 1), i == 0 ? 1.6 : 2), 0); }
                    }
                    body.Y += (float)(m * Math.Abs(Sin(phase * .5)) * .08); headP.Rot(Sin(idle * .9) * .08, Sin(idle * .7) * .18, Sin(idle * .8) * .08); headP.RX += (float)(.45 * z - .35 * wind); headP.RZ += (float)(sd * .4 * z * Math.Cos(u * 16)); headP.Z += (float)(.25 * z - .12 * wind); wingL.RX = (float)(z * .2 + .75 * wind * (1 - z) + .08 + Sin(idle * 2.4) * .05); leg[0].RX = (float)(m * Sin(phase) * .6); leg[1].RX = (float)(-m * Sin(phase) * .6); for (int i = 0; i < 6; i++) { stepL[i].RX = (float)(m * Sin(phase - i * 1.3 - .9) * .55); stepR[i].RX = -stepL[i].RX; } return; // each bearer a little after the one before him
                case "stag": Legs(dt); tail.RX = (float)(.6 * m + .5 * guard * (1 - m)); tail.RY = (float)((1 - m) * Math.Max(0, Sin(idle * .7) - .5) * 1.1 * Sin(idle * 13) + .12 * m * Sin(phase)); if (sp > 0) { leg[0].RX -= (float)(.7 * sp); leg[1].RX -= (float)(.5 * sp); shin[0].RX += (float)(1.2 * sp); shin[1].RX += (float)(.9 * sp); leg[2].RX += (float)(.2 * sp); leg[3].RX += (float)(.2 * sp); } body.RX -= (float)(.22 * sp); body.Y += (float)((1 - m) * Sin(idle * 1.5) * .015); { double up = sd > 0 && atk > 0 ? Ease((u - .12) / .3) * (1 - Ease((u - .5) / .5)) : 0, side = sd < 0 ? z : 0; body.Z += (float)(.22 * z - .1 * wind); body.RX += (float)(.08 * z); leg[2].RX += (float)(.3 * z); leg[3].RX += (float)(.3 * z); // antlers down, then he tosses the foe up, or sweeps them aside
                    headP.RX = (float)(z * .85 - 1.0 * up - .45 * sp - .25 * wind + (1 - m) * Sin(idle) * .05 - pitch * 1.5 + .12 * haste * m); headP.RY = (float)(look * .7 * (1 - guard) + .6 * side * across); headP.RZ = (float)(-.5 * side * across); return; }
                case "hound": Legs(dt); body.Y += (float)((1 - m) * Sin(idle * 2.4) * .012 + .07 * z); body.RX -= (float)(.3 * z - .1 * wind); for (int i = 0; i < 4; i++) { leg[i].RX += (float)((i < 2 ? -.6 : .35) * z); shin[i].RX += (float)((i < 2 ? .5 : -.2) * z + .25 * wind * (i < 2 ? 0 : -1)); } body.Z += (float)(.16 * z); { double worry = atk > 0 && sd < 0 ? Sin(u * 30) * Sin(Clamp((u - .1) / .8) * Math.PI) : 0; headP.RX = (float)(z * .55 + .12 * m - .25 * wind + (1 - m) * Sin(idle) * .08 - pitch * 1.3); headP.RY = (float)(look * (1 - guard) + .3 * worry); headP.RZ = (float)(.45 * worry); body.RY += (float)(.12 * worry + .2 * z * sd); return; } // bites, or bites and shakes
                case "sprayer": Six(1.6, .4); body.RX -= (float)(z * .35 + wind * .12); headP.RX = (float)(z * .35 + Sin(idle * 1.1) * .04); return;
                case "mosquito": case "wasp":
                    fl = Sin(buzz += dt * (k == "wasp" ? 55 : 70)) * .5; wingL.RZ = (float)(-.25 - fl); wingR.RZ = (float)(.25 + fl); for (int i = 0; i < 4; i++) leg[i].RX = (float)(Sin(idle * 2.4 + i) * .14 + .25 * m); body.RX += (float)(k == "wasp" ? -.6 * z + .15 * m : .5 * z + .12 * m); headP.RX = (float)(k == "wasp" ? Sin(idle * 1.4) * .05 : .3 * z); body.RY += (float)(.3 * z * sd); body.RZ += (float)(-.25 * z * sd); body.Z += (float)(.4 * z - .18 * wind); body.Y += (float)(.14 * wind - .1 * z); return;
                case "cicada":
                {
                    bool mo = f != null && f.Molted; Six(1.5, .4); headP.RX = (float)(z * .5 - .2 * wind + Sin(idle * 1.1) * .05); headP.RY = (float)(.35 * z * sd); body.RX += (float)(-.3 * wind + .14 * z); body.Z += (float)(.26 * z - .08 * wind); body.RY += (float)(.12 * z * sd); Moult(mo, moving, dt); return;
                }
                case "ant": case "queen": Six(k == "ant" ? 1.6 : 1.1, .42); wingL.RY = wingR.RY = (float)-a; wingL.RZ -= (float)(m * .3 * Math.Max(0, -Math.Cos(phase * (k == "queen" ? 1.1 : k == "ant" ? 1.6 : 1.5)))); wingR.RZ += (float)(m * .3 * Math.Max(0, Math.Cos(phase * (k == "queen" ? 1.1 : k == "ant" ? 1.6 : 1.5)))); headP.RX = (float)(k == "ant" ? z * .5 - .3 * wind : Sin(idle * 1.1) * .05); if (k == "ant") { body.Z += (float)(.26 * z - .1 * wind); body.RX += (float)(.12 * z - .16 * wind); headP.RY = (float)(.35 * z * sd); headP.RZ = (float)(.25 * z * sd); } else body.SZ *= (float)(1 + .14 * Math.Max(z, sp)); return;
                case "beetle": Six(1.5, .38); wingL.RY = wingR.RY = (float)-a; wingL.RZ -= (float)(m * .3 * Math.Max(0, -Math.Cos(phase * (k == "queen" ? 1.1 : k == "ant" ? 1.6 : 1.5)))); wingR.RZ += (float)(m * .3 * Math.Max(0, Math.Cos(phase * (k == "queen" ? 1.1 : k == "ant" ? 1.6 : 1.5)))); if (sd > 0) { headP.RX = (float)(-z * .85 + .3 * wind * (1 - z) + Sin(idle * .9) * .04); body.RX -= (float)(z * .22 - .06 * wind); } else { headP.RX = (float)(.16 * Math.Max(z, wind) + Sin(idle * .9) * .04); headP.RY = (float)(.5 * Math.Max(z, wind) * across); headP.RZ = (float)(-.35 * z * across); body.RY += (float)(.16 * z * across); } body.Z += (float)(.24 * z - .1 * wind); return; // the horn heaves up, or mows from side to side
                case "drakeling": case "dragon":
                    fl = Sin(wing += dt * (fight ? (k == "dragon" ? 4.5 : 9) : 2)) * (fight ? k == "dragon" ? .6 : .5 : .08); Folded(fight, dt); wingL.RZ = (float)(-.25 - fl * (1 - z) + z * .15); wingR.RZ = (float)(.25 + fl * (1 - z) - z * .15); leg[0].RX = leg[1].RX = -.4f; leg[2].RX = leg[3].RX = .8f; headP.RX = (float)(z * .6 - .45 * wind + Sin(idle) * .06); headP.RY = (float)(atk > 0 ? .3 * sd * Sin(u * Math.PI * 2) * (1 - u) : 0); headP.Z += (float)(.16 * z - .12 * wind); body.Y += (float)(-fl * .12 + .12 * wind); body.RX += (float)(.12 * m - z * .22 - .12 * wind); body.Z -= (float)(.16 * z); Landed(); if (k == "dragon") Elder(fight, z); else Child(fight, z); return; // he draws breath, and the fire pushes him back
                case "griffin":
                    fl = Sin(wing += dt * (fight ? 6 : 2)) * (fight ? .45 : .08); Folded(fight, dt); wingL.RZ = (float)(-.35 - fl + sp * .7); wingR.RZ = (float)(.35 + fl - sp * .7); { int n3 = n0 % 3; double l = n3 != 1 ? 1 : 0, rt = n3 != 0 ? 1 : 0, reach = 1.35 * z - .5 * wind * (1 - z); double tuck = 1 - fold, sail = Sin(wing - .9) * (fight ? .09 : .02) * tuck; // in the air the claws are drawn up and the hind legs trail; for a blow they reach out
                        for (int i = 0; i < 2; i++) { double r = i == 0 ? l : rt; leg[i].RX = (float)(tuck * (-.35 - .06 * i - .35 * sp) - r * (1.05 * z - .3 * wind * (1 - z)) + sail); shin[i].RX = (float)(tuck * (1.15 - .1 * i) * (1 - .9 * r * z) * (1 - .6 * sp) + sail); leg[2 + i].RX = (float)(tuck * (.5 + .12 * i - .75 * z - .3 * sp) + sail); shin[2 + i].RX = (float)(tuck * (.4 - .1 * i - .5 * z) + sail); }
                         headP.RX = (float)(z * (n3 == 2 ? .7 : .25) - .25 * wind + Sin(idle) * .06); body.Y += (float)(-fl * .12 + .14 * wind - .08 * z); body.RX += (float)(.1 * m - .2 * wind + .1 * z); body.RZ += (float)((l - rt) * .16 * z); body.Z += (float)(.3 * z - .1 * wind); return; } // the one claw, the other, both and the beak
                case "kraken":
                    for (int i = 0; i < 4; i++) { leg[i].RX = (float)(-m * Math.Max(0, Sin(phase * .9 + i * Math.PI / 2)) * .32 - (1 - m) * (.5 + .5 * Sin(idle * 1.1 + i)) * .08 - (i < 2 ? .9 * sp + (n0 % 3 == 2 || n0 % 3 == i ? 1.15 * z + .5 * wind : .1 * z) : 0)); leg[i].RZ += (float)(m * Math.Cos(phase * .9 + i * Math.PI / 2) * .12); }
                    for (int i = 0; i < 8; i++) { double w = Sin(idle * 1.5 + i * 1.9), n = Sin(phase * .9 + i * Math.PI / 2 - 1); tip[i].RX += (float)(-.1 * Math.Abs(w) - .12 * w - m * .3 * Math.Max(0, n) + (i < 2 && (n0 % 3 == 2 || n0 % 3 == i) ? .85 * z - .75 * wind : 0)); tip[i].RY += (float)(Sin(idle * 1.15 + i * 2.3) * .3 + m * Math.Cos(phase * .9 + i) * .15); } body.RY += (float)(n0 % 3 == 2 ? 0 : (n0 % 3 == 0 ? .3 : -.3) * (.6 * wind - z)); body.Z += (float)(.2 * z - .08 * wind); headP.RX = (float)(z * .35 - .18 * wind + Sin(idle) * .05); headP.RZ = (float)((1 - m) * .05 * Sin(idle * .8) + m * .08 * Sin(phase * .9)); { double puff = 1 + .035 * Sin(idle * 1.3 + 1) + .09 * wind - .07 * z; headP.SX *= (float)puff; headP.SZ *= (float)puff; } body.Y += (float)(Sin(idle * 1.3) * .05); body.SY *= (float)(1 + Sin(idle * 1.3) * .02); return;
                case "basilisk": Legs(dt); { double jaw = atk > 0 ? Sin(u * 26) * Math.Exp(-u * 3) * z : 0, whip = sd < 0 ? Math.Max(z, wind) * across : 0; body.RY += (float)(m * Sin(phase) * -.09 + (sd > 0 ? .14 * z : -.42 * whip)); body.RX += (float)(-.1 * wind + .06 * z); body.Z += (float)(.3 * z - .1 * wind); headP.RX = (float)(z * .6 - sp * .6 - .35 * wind + .2 * jaw + Sin(idle) * .05); headP.RY = (float)(m * Sin(phase) * .16 + look * (1 - guard) + .5 * whip + .25 * jaw); headP.RZ = (float)(.4 * jaw); for (int i = 0; i < 3; i++) tl[i].RY -= (float)((.5 + .2 * i) * whip); return; } // a bite and a shake of the head, or head one way and tail the other
                case "sandworm":
                    for (int i = 0; i < 4; i++) { leg[i].RY = (float)(Sin(idle * 1.4 + phase - i * .9) * .14); leg[i].RX = (float)(Stoop[i] * z - wind * .06 * i); leg[i].Z += (float)(Along[i] * (z * .9 - .15 * wind)); leg[i].Y -= (float)(Along[i] * (z * .85 - .2 * wind)); } // the neck goes with the head, each ring a little less
                    headP.RX = (float)(z * .6 - .4 * wind + Sin(idle * 1.5) * .06); headP.RY = (float)(Sin(idle * 1.4 + phase - 3.6) * .18 + (sd < 0 ? .65 * Math.Max(z, wind) * across : 0)); headP.X = (float)(sd < 0 ? .45 * Math.Max(z, wind) * across : 0); headP.RZ = (float)(sd < 0 ? -.3 * z * across : 0); headP.Z += (float)(z * .9 - .15 * wind); headP.Y -= (float)(z * .85 - .2 * wind); Lips(z); return;
                case "mammoth":
                    Legs(dt); for (int i = 0; i < 2; i++) { leg[i].RX -= (float)(z * .2 + wind * .95); shin[i].RX += (float)(wind * 1.1); } // it rears a little and stamps
                    body.RX -= (float)(wind * .24 - z * .06); body.Y += (float)((1 - m) * Sin(idle) * .02 + wind * .2); headP.RX = (float)(-wind * .45 + z * .15 + Sin(idle * .8) * .05); wingL.RX = (float)(Sin(idle * 1.3) * .22 - wind * 1.0); return;
                default:
                    if (gait != null) { Legs(dt); double scrape = (1 - m) * guard * wind; leg[0].RX += (float)(.5 * scrape); shin[0].RX += (float)(.7 * scrape); body.Y += (float)((1 - m) * Sin(idle * 1.5) * .02); } // before a blow it scrapes the ground
                    else { Four(.55, Math.PI / 2); body.Y += (float)(m * Math.Abs(s) * .1 + (1 - m) * Sin(idle * 1.5) * .02); } { double hook = sd < 0 ? Math.Max(z, wind) * across : 0; headP.RX = (float)(-z * (sd > 0 ? .95 : .35) + .35 * wind * (1 - z) + (1 - m) * Sin(idle) * .06); headP.RY = (float)(look * .5 * (1 - guard) + .55 * hook); headP.RZ = (float)(-.4 * hook); body.RY += (float)(.14 * hook); body.RX -= (float)(.12 * z - .05 * wind); body.Z += (float)(.2 * z - .09 * wind); return; } // he tosses the foe up, or hooks him aside
            }
        }

        /* ---- in trouble, in triumph, in death ---- */

        void State(Fighter f, double dt)
        {
            bool human = rig == "human";
            if (air > .02 && human && k != "bomber" && k != "hammer" && f.ClingTo == null && f.RideH == null)
            {   // thrown up: arms and legs flail
                double w = Sin(idle * 17), q = air; armL.RX += (float)((-2.5 + w * .6 - armL.RX) * q); armR.RX += (float)((-2.5 - w * .6 - armR.RX) * q); armL.RZ -= (float)(.5 * q); armR.RZ += (float)(.5 * q); legL.RX += (float)((-.5 + w * .5 - legL.RX) * q); legR.RX += (float)((-.3 - w * .5 - legR.RX) * q); kneeL.RX += (float)((.8 - kneeL.RX) * q); kneeR.RX += (float)((.6 - kneeR.RX) * q);
            }
            Plight(f, dt);
            if (f.Cold) root.RZ += (float)(Sin(idle * 40) * .015);
            if (f.QkT > 0) root.RZ += (float)(f.QkSd * 1.25 * Math.Min(Math.Min(1, (Field.QkT - f.QkT) * 7), f.QkT * 4)); // thrown down by a quake
            Lands(f, dt); // hurled: tumbling head first
            Hoisted(f); Heaves(); Clings(f, dt);
        }

        /// <summary>He falls away from the blow, speeding up, bounces once and lies, limbs loose.</summary>
        void Fall(Fighter f, double dt)
        {
            if (k == "pdragon") { Beast(f, dt); Fallen = (float)Math.Min(1, Fallen + dt * 1.5); root.SY *= 1 - .55f * Fallen; return; }
            const double flat = Math.PI / 2; bool down = kneel > 0; if (down) { kneel -= dt; kneltAt = Math.Min(1, kneltAt + dt / .3); } else fallV += dt * (5 + 11 * Sin(Math.Min(flat, fall + .15))); if (!down) fall += fallV * dt; if (fall > flat) { fall = flat; fallV = fallV > 2.2 ? -fallV * .28 : 0; } if (fall < 0) fall = 0;
            double q = fall / flat, e = Ease(q); Fallen = (float)q; double thick = rig == "human" ? .13 : gait != null ? broad * .9 : k == "sandworm" ? .4 : .28; // so that he lies on the ground, not in it
            if (rig == "human")
            {
                double b = fallBack; root.RX = (float)(b * fall); root.RZ = (float)(fallRoll * e); body.RY = (float)(fallTwist * e); body.RX = (float)(b * -.12 * e);
                if (b < 0) { double w = Clamp(fallRoll * 2, -.4, .4); Arm(armL, elbL, -.5 * (1 - e) - .12 * e, .3 * (1 - e) + .12); Arm(armR, elbR, -.4 * (1 - e) - .1 * e, .3 * (1 - e) + .1); armL.RZ = (float)((-1.25 + w) * e); armR.RZ = (float)((1.15 + w) * e); } // on his back, arms flung wide
                else { Arm(armL, elbL, -2.4 * e, .35 * e + .1); Arm(armR, elbR, -1.9 * e, .5 * e); armL.RZ = (float)(-.95 * e); armR.RZ = (float)(.85 * e); }
                armL.RY = armR.RY = (float)(-fallTwist * e); // his body lies a little turned, his arms lie flat
                if (wriR != none) Point(Math.PI, e); // what he held lies along the ground
                legL.RX = (float)(-.45 * e * (b < 0 ? 1 : -.3)); kneeL.RX = (float)(.75 * e); legR.RX = (float)(.08 * e); kneeR.RX = (float)(.2 * e); legL.RZ = (float)(-.16 * e); legR.RZ = (float)(.14 * e); head.RX = (float)(b < 0 ? .1 - .25 * e : .2 * e); head.RY = (float)(fallTwist * .8 * e);
                if (kneltAt > 0) { double n = Ease(kneltAt) * (1 - Ease(e * 1.6)); body.Y -= (float)(.35 * n); kneeL.RX += (float)((1.55 - kneeL.RX) * n); kneeR.RX += (float)((1.55 - kneeR.RX) * n); legL.RX *= (float)(1 - n); legR.RX *= (float)(1 - n); body.RX += (float)((.22 + .06 * Sin(idle * 9)) * n); head.RX += (float)(.55 * n); Arm(armL, elbL, (armL.RX + elbL.RX) * (1 - n) - .1 * n, .25 * n); armL.RZ = (float)(armL.RZ * (1 - n) - .16 * n); armR.RZ = (float)(armR.RZ * (1 - n) + .16 * n); }
                if (flung > 0) { double a = Sin(q * Math.PI) * (fallV >= 0 && q < 1 ? 1 : 0); root.Y += (float)(flung * a); legL.RX -= (float)(.7 * a); legR.RX -= (float)(.45 * a); }
                if (k == "hammer") { maul.X = .35f * (float)e; maul.Rot(-3.4, 0, .5); } if (k == "reaper") { hook.Off = maul.Off = true; } if (k == "ghost" || k == "genie") thick = .3; if (k == "siren") thick = .19;
            }
            else { double side = hitX >= 0 ? -1 : 1; root.RZ = (float)(side * fall); root.RX = (float)(fallRoll * .4 * e); for (int i = 0; i < 4; i++) { leg[i].RX = (float)((i % 2 == 0 ? .3 : -.2) * e - (i < 2 ? .35 : 0) * e); shin[i].RX = (float)((i < 2 ? .8 + .25 * i : -.35 - .12 * i) * e); } headP.RX = (float)(.3 * e); wingL.RZ -= (float)(.5 * e); wingR.RZ += (float)(.5 * e); lance.RX = -.06f; }
            if (f.FallX != 0 || f.FallZ != 0) Fell(Math.Atan2(f.FallX, f.FallZ) - f.Face, fall, e);
            root.Y += (float)(thick * Sin(fall)); if (rig == "engine") CrewFlung(hitX >= 0 ? -1 : 1, dt); if (rig == "rider") { Thrown(hitX >= 0 ? -1 : 1, dt); if (k == "steppe") Slack(e); } if (k == "slime" || k == "slimelet" || k == "jking" || k == "droplet" || k == "mimic" || k == "studen") { root.RZ = root.RX = 0; root.Y = 0; body.Size(1 + .55 * e, 1 - .72 * e, 1 + .55 * e); } // a jelly melts flat
        }

        /* ---- turns for the engine ---- */

        /// <summary>A bone's turn as a quaternion (x, y, z, w): qx * qy * qz. (Unity's Quaternion.Euler turns in another order.)</summary>
        public static void Turn(double rx, double ry, double rz, out float x, out float y, out float z, out float w)
        {
            double a = rx * .5, b = ry * .5, c = rz * .5, c1 = Math.Cos(a), c2 = Math.Cos(b), c3 = Math.Cos(c), s1 = Math.Sin(a), s2 = Math.Sin(b), s3 = Math.Sin(c);
            x = (float)(s1 * c2 * c3 + c1 * s2 * s3); y = (float)(c1 * s2 * c3 - s1 * c2 * s3); z = (float)(c1 * c2 * s3 + s1 * s2 * c3); w = (float)(c1 * c2 * c3 - s1 * s2 * s3);
        }
    }
}
