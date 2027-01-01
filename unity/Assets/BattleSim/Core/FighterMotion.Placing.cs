using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>On the placing screen: who is put on the field drops down and lands springily, his neighbours give a start, and who is taken away hops up and is gone.</summary>
    public partial class FighterMotion
    {
        /// <summary>How long he falls, and how long he takes to steady himself and to go.</summary>
        public const double Falls = .2, Steadies = .75, Goes = .24;
        double setT = 9, setW = 1, goT = -1, hopT = 9, hopW; bool setFlies, touched;
        bool idled; double ready = 1; // he stood on the placing screen until now; how far he has gone over from that into the battle

        /// <summary>He is put on the field now, or after so many seconds. weight: his mass; flies: comes gliding down instead.</summary>
        public void Land(double weight, bool flies, double after = 0) { setT = -after; setW = Clamp(.6 + weight * .22, .6, 1.5); setFlies = flies; touched = false; goT = -1; }
        /// <summary>So deep he stood in the water before the battle.</summary>
        public void Wade(double deep) => Sunk = (float)deep;
        /// <summary>He is taken off the field.</summary>
        public void Leave() { if (goT < 0) goT = 0; }
        /// <summary>Something heavy came down beside him: how hard, 0 to 1, and how soon he feels it.</summary>
        public void Start(double how, double after = 0) { if (setT < Falls + Steadies || how <= 0) return; hopT = -after; hopW = Math.Min(1, how); }
        /// <summary>Has he come to his place and steadied himself?</summary>
        public bool Settled => setT >= Falls + Steadies && goT < 0;
        /// <summary>Taken away, and nothing more to be seen of him.</summary>
        public bool Left => goT >= Goes;
        /// <summary>True once, when his feet come down.</summary>
        public bool Touched { get { bool t = touched; touched = false; return t; } }

        /// <summary>What his coming, a start or his going adds to the pose; returns how hard the air blows up at his cloak.</summary>
        double Placing(double dt)
        {
            double air = 0, size = Math.Max(.2, Model.Scale); bool human = rig == "human", hands = human && k != "bomber" && k != "hammer" && k != "banner";
            if (setT < Falls + Steadies)
            {
                double was = setT; setT += dt; double down = setFlies ? Falls * 2.6 : Falls; if (was < down && setT >= down) touched = true;
                if (setT <= 0) { root.SX = root.SY = root.SZ = 0; return 0; } // not to be seen yet
                if (setT < down)
                {
                    double u = setT / down, left = setFlies ? (1 - u) * (1 - u) : 1 - u * u, grown = Ease(u * 2.5); air = left; root.Y += (float)((setFlies ? 1.5 : 1.15) * left / size);
                    Swell(.35 + .65 * grown, (.35 + .65 * grown) * (setFlies ? 1 : 1 + .12 * u)); // drawn out by the fall
                    if (!setFlies) { if (human) Dangle(.45 * left); if (hands) Fling(.9); }
                }
                else
                {
                    double t = setT - down, gives = setFlies ? 0 : Math.Exp(-7.5 * t) * Sin(17 * t) * setW, knees = setFlies ? 0 : Pulse(t / (.34 + .1 * setW)) * Math.Min(1, setW);
                    Swell(1 + .15 * gives, 1 - .2 * gives); if (setFlies) root.Y -= (float)(.16 * Math.Exp(-5 * t) * Sin(9 * t) / size);
                    if (human) { Squat(.62 * knees); body.RX += (float)(.2 * knees); head.RX -= (float)(.12 * knees); } else if (rig == "beast") Couch(.42 * knees);
                    if (hands) Fling(.9 * Math.Exp(-6 * t));
                }
            }
            if (hopT < .3) { hopT += dt; if (hopT > 0) { double u = Clamp(hopT / .3); root.Y += (float)(.13 * hopW * 4 * u * (1 - u) / size); if (human) Dangle(.25 * hopW * Sin(Math.PI * u)); } }
            if (goT >= 0)
            {
                goT += dt; double u = Clamp(goT / Goes), dip = Pulse(u / .5), up = Ease((u - .3) / .7); air = Math.Max(air, up); root.Y += (float)(.75 * up / size); root.RY += (float)(2.4 * up * up);
                if (human) Squat(.4 * dip * (1 - up)); double s = Math.Max(0, 1 - up * up); Swell(s * (1 + .08 * dip), s * (1 - .1 * dip + .15 * up));
            }
            return air;
        }
        /// <summary>His feet hang in the air, a little apart and bent.</summary>
        void Dangle(double q) { legL.RX -= (float)(.8 * q); legR.RX -= (float)(.35 * q); kneeL.RX += (float)(1.3 * q); kneeR.RX += (float)(1.1 * q); }
        /// <summary>The arms fly out to the sides to keep his balance.</summary>
        void Fling(double q) { armL.RZ = Toward(armL.RZ, -1.05, q * .75); armR.RZ = Toward(armR.RZ, 1.05, q * .75); }
    }

    /// <summary>Which of the figures on the placing screen stand for whom, when the army has changed.</summary>
    public static class Lineup
    {
        /// <summary>For each one who is to stand there now, the number of the figure that is there already, or -1: he has just been put there.</summary>
        public static int[] Match(IReadOnlyList<(string type, int team, double x, double z)> stood, IReadOnlyList<Placement> now)
        {
            var at = new Dictionary<(string, int, double, double), int>(); for (int i = stood.Count - 1; i >= 0; i--) at[stood[i]] = i;
            var found = new int[now.Count];
            for (int i = 0; i < found.Length; i++) { var key = (now[i].Type, now[i].Team, now[i].X, now[i].Z); if (at.TryGetValue(key, out int n)) { found[i] = n; at.Remove(key); } else found[i] = -1; }
            return found;
        }

        /// <summary>The hounds that wait for the battle a step ahead of their houndsman, where he will let them off (Battle does so at its first moment). None waits where somebody stands already or where there is no ground.</summary>
        public static List<Placement> Packs(IReadOnlyList<Placement> who, GameData data)
        {
            var dogs = new List<Placement>(); double r = data.Unit("hound").Radius;
            for (int n0 = 0; n0 < who.Count; n0++)
            {
                var u = who[n0]; var d = data.Unit(u.Type); if (!d.Stats.ContainsKey("pack")) continue; int n = (int)d.Stat("pack");
                for (int i = 0; i < n; i++)
                {
                    double x = u.X + (i - (n - 1) / 2.0) * .6, z = u.Z + (u.Team != 0 ? .7 : -.7); if (!Battle.OnGround(x, z)) continue; bool room = true;
                    for (int j = 0; j < who.Count; j++) if (j != n0 && Near(who[j], x, z, data.Unit(who[j].Type).Radius + .6 * r)) { room = false; break; }
                    if (room) foreach (var o in dogs) if (Near(o, x, z, 1.5 * r)) { room = false; break; }
                    if (room) dogs.Add(new Placement("hound", u.Team, x, z));
                }
            }
            return dogs;
        }
        static bool Near(Placement p, double x, double z, double far) { double dx = p.X - x, dz = p.Z - z; return dx * dx + dz * dz < far * far; }
    }
}
