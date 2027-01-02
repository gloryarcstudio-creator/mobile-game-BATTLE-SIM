using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class Effects
    {
        /* ---- what each foot leaves behind: a boot its sole and heel, a paw its pad and toes, a hoof its horseshoe ---- */

        enum Sole : byte { Smear, Boot, Bare, Claw, Paw, Hoof, Cloven, Round, Dot, Wheel, Skate }

        /// <summary>A part of a print: corners (along his way, outward from him) in halves of its length and width, going round one way; how far its edge is washed out, m.</summary>
        sealed class Patch { public double Soft, Deep = 1; public double[] At; }
        static double[] Oval(double u, double v, double l, double w, int n, double turn = 0) { var q = new double[n * 2]; for (int i = 0; i < n; i++) { double a = turn + i * 2 * Math.PI / n; q[i * 2] = u + l * Math.Cos(a); q[i * 2 + 1] = v + w * Math.Sin(a); } return q; }
        static Patch Toe(double u, double v, double l, double w) => new Patch { At = Oval(u, v, l, w, 4) };
        static Patch Claw(double u, double v, double side, double wide) { double k = Math.Sqrt(u * u + v * v), a = v / k, b = u / k; return new Patch { Soft = .018, At = new[] { u, v, u * .45 - a * wide, v * .45 + b * wide + side, -.25, side, u * .45 + a * wide, v * .45 - b * wide + side } }; }
        static double[] Shoe() { var q = new double[16 * 2]; for (int i = 0; i < 8; i++) { double a = -2.45 + i * .7; q[i * 2] = Math.Cos(a); q[i * 2 + 1] = Math.Sin(a); q[(15 - i) * 2] = .1 + .5 * Math.Cos(a); q[(15 - i) * 2 + 1] = .5 * Math.Sin(a); } return q; }

        static readonly Dictionary<Sole, Patch[]> soles = new Dictionary<Sole, Patch[]>
        {
            { Sole.Smear, new[] { new Patch { Soft = .09, At = Oval(0, 0, 1, 1, 9) } } },
            { Sole.Boot, new[] { new Patch { Soft = .026, At = new[] { 1, -.1, .82, .55, .4, .95, -.18, .66, -.18, -.6, .4, -.85, .84, -.62 } }, new Patch { Soft = .022, Deep = 1.15, At = new[] { -.36, .6, -.74, .66, -1, .3, -1, -.3, -.74, -.62, -.36, -.56 } } } },
            { Sole.Bare, new[] { new Patch { Soft = .026, At = new[] { .62, 0, .5, .8, .1, .74, -.55, .6, -1, .1, -.72, -.55, -.1, -.34, .46, -.86 } }, Toe(.96, -.55, .16, .26), Toe(.98, -.06, .12, .18), Toe(.9, .34, .11, .17), Toe(.76, .68, .1, .16) } },
            { Sole.Claw, new[] { new Patch { Soft = .022, At = Oval(-.45, 0, .42, .5, 5) }, Claw(1, 0, 0, .2), Claw(.72, .85, .12, .18), Claw(.72, -.85, -.12, .18) } },
            { Sole.Paw, new[] { new Patch { Soft = .024, At = new[] { .22, 0, .02, .56, -.55, .74, -.8, 0, -.55, -.74, .02, -.56 } }, Toe(.72, .27, .3, .23), Toe(.72, -.27, .3, .23), Toe(.34, .8, .28, .22), Toe(.34, -.8, .28, .22) } },
            { Sole.Hoof, new[] { new Patch { Soft = .02, At = Shoe() } } },
            { Sole.Cloven, new[] { new Patch { Soft = .02, At = new[] { .98, .2, .45, .9, -.6, .84, -.95, .42, -.6, .14 } }, new Patch { Soft = .02, At = new[] { .98, -.2, -.6, -.14, -.95, -.42, -.6, -.84, .45, -.9 } } } },
            { Sole.Round, new[] { new Patch { Soft = .04, At = Oval(-.08, 0, .88, .95, 9) }, Toe(.96, 0, .1, .22), Toe(.8, .56, .11, .2), Toe(.8, -.56, .11, .2) } },
            { Sole.Dot, new[] { new Patch { Soft = .02, At = Oval(0, 0, 1, 1, 5) } } },
            { Sole.Wheel, new[] { new Patch { Soft = .024, At = new[] { 1, 1.0, -1, 1, -1, -1, 1, -1 } } } },
            { Sole.Skate, new[] { new Patch { Soft = .012, At = new[] { 1, 0, .6, 1, -.9, .8, -.9, -.8, .6, -1 } } } },
        };
        static readonly Dictionary<string, Sole> shod = new Dictionary<string, Sole>
        {
            { "steppe", Sole.Hoof }, { "rider", Sole.Hoof }, { "stag", Sole.Cloven }, { "beast", Sole.Cloven }, { "devourer", Sole.Cloven }, { "mammoth", Sole.Round }, { "basilisk", Sole.Claw }, { "hound", Sole.Paw }, { "pdragon", Sole.Dot }, { "drakeling", Sole.Claw }, { "dragon", Sole.Claw }, { "griffin", Sole.Claw }, { "harpy", Sole.Claw }, { "owl", Sole.Claw },
            { "skater", Sole.Skate }, { "skeleton", Sole.Bare }, { "bones", Sole.Bare }, { "reaper", Sole.Bare }, { "were", Sole.Paw }, { "werewolf", Sole.Paw }, { "alpha", Sole.Paw }, { "bear", Sole.Paw }, { "skunk", Sole.Paw }, { "wolverine", Sole.Paw }, { "treant", Sole.Claw }, { "turtle", Sole.Round }, { "triton", Sole.Claw }, { "tidepriest", Sole.Claw }, { "remora", Sole.Claw }, { "troll", Sole.Bare }, { "colossus", Sole.Bare }, { "avenger", Sole.Bare }, { "hurler", Sole.Bare }, { "slinger", Sole.Bare }
        };
        static Sole SoleOf(UnitDef d, Tread t)
        {
            if (shod.TryGetValue(d.Id, out var s)) return s;
            switch (t) { case Tread.Smear: return Sole.Smear; case Tread.Legs: return Sole.Dot; case Tread.Wheel: return Sole.Wheel; case Tread.Paw: return Sole.Paw; default: return d.Race == "lizard" || d.Race == "drake" ? Sole.Claw : Sole.Boot; }
        }

        /// <summary>Draws one print: each part a hollow, darker under the edge the sun comes over and lighter on the far side, that fades into the ground.</summary>
        void Press(in Dent d, double y, double k)
        {
            foreach (var q in soles[d.Kind])
            {
                int n = q.At.Length / 2, at = Prints.Count; double deep = Math.Min(.95, d.Thick * q.Deep) * k, cu = 0, cv = 0; for (int i = 0; i < n; i++) { cu += q.At[i * 2] * d.L / n; cv += q.At[i * 2 + 1] * d.W / n; }
                for (int ring = 0; ring < (q.Soft > 0 ? 2 : 1); ring++) for (int i = 0; i < n; i++)
                {
                    int e = d.Side < 0 ? n - 1 - i : i; double u = q.At[e * 2] * d.L, v = q.At[e * 2 + 1] * d.W, du = u - cu, dv = v - cv, l = Math.Sqrt(du * du + dv * dv) + 1e-6; if (ring == 1) { u += du / l * q.Soft; v += dv / l * q.Soft; } if (d.Side < 0) { v = -v; dv = -dv; }
                    double ox = d.S * u + d.C * v, oz = d.C * u - d.S * v, sunny = ((d.S * du + d.C * dv) * .73 - (d.C * du - d.S * dv) * .68) / l; // the sun stands at (-x, +z)
                    Prints.Vertex(d.X + ox, y, d.Z + oz, 0, 1, 0, Look.Times(Print, 1 + .26 * sunny), ring == 0 ? deep : 0, 8);
                }
                if (d.Kind == Sole.Hoof) for (int i = 0; i < n / 2 - 1; i++) { int j = n - 1 - i; Prints.Tri(at + i, at + i + 1, at + j); Prints.Tri(at + i + 1, at + j - 1, at + j); } // a bow, open behind
                else for (int i = 1; i + 1 < n; i++) Prints.Tri(at, at + i, at + i + 1);
                if (q.Soft > 0) for (int i = 0; i < (d.Kind == Sole.Hoof ? n / 2 - 1 : n); i++) { int j = (i + 1) % n; Prints.Tri(at + i, at + n + i, at + n + j); Prints.Tri(at + i, at + n + j, at + j); }
            }
        }
    }
}
