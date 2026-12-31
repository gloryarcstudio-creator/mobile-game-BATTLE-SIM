using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>After the battle is won: the victors run together and stand in a bow of rows before the eye, the small in front, the big behind. The battle is over by then; nothing of its result hangs on this.</summary>
    public sealed class Muster
    {
        /// <summary>They cheer where they stand for so long before they run.</summary>
        public const double Pause = .85;
        sealed class Way { public Fighter F; public double X, Z, V, Run, Near = 1e9, Stuck; public bool Done; }
        readonly List<Way> ways = new List<Way>(); double t;

        /// <summary>He is on his way to the others: no cheering yet.</summary>
        public bool Running(Fighter f) { if (t < Pause) return false; foreach (var w in ways) if (w.F == f) return !w.Done; return false; }

        static bool Free(Fighter f) => !(f.Dead || f.Removed || f.Under || f.Hidden || f.Inside != null || f.RideH != null || f.Arc != null || f.SegP != null || f.IceT > 0 || f.StoneT > 0 || f.FrogT > 0 || f.SleepT > 0 || f.PlgT > 0 || f.GumT > 0) && f.Def.Speed > .4 && f.Y > -.2;

        /// <summary>The victors of a side, and where they will stand as seen from (eyeX, eyeZ); tall: on a screen held upright the rows are shorter.</summary>
        public Muster(Battle b, int team, double eyeX, double eyeZ, bool tall = false)
        {
            var all = b.Alive(team).Where(Free).ToList(); if (all.Count < 2) return;
            var mid = all.OrderBy(f => all.Sum(g => Math.Sqrt((f.X - g.X) * (f.X - g.X) + (f.Z - g.Z) * (f.Z - g.Z)))).First(); double cx = mid.X, cz = mid.Z; // where most of them are already
            double ex = eyeX - cx, ez = eyeZ - cz, l = Math.Sqrt(ex * ex + ez * ez); if (l < 1e-6) { ez = 1; l = 1; } ex /= l; ez /= l; double sx = ez, sz = -ex; // toward the eye, and to its side
            double Side(Fighter f) => (f.X - cx) * sx + (f.Z - cz) * sz; double Room(Fighter f) => 2 * f.R + .42;
            double wide = 1 + (tall ? 1.15 : 2.1) * Math.Sqrt(all.Sum(Room)), back = 0, before = 0; var left = new Queue<Fighter>(all.OrderBy(f => Math.Round(Fighter.HeadH(f) * 2 + f.R)).ThenBy(f => Math.Abs(Side(f)))); var rows = new List<(double at, List<Fighter> who)>();
            while (left.Count > 0)
            {
                var row = new List<Fighter>(); double w = 0; while (left.Count > 0 && (row.Count == 0 || w + Room(left.Peek()) <= wide)) { var f = left.Dequeue(); row.Add(f); w += Room(f); }
                double deep = row.Max(f => f.R); if (rows.Count > 0) back += before + deep + .45; before = deep; rows.Add((back, row));
            }
            for (int i = 0; i < rows.Count; i++)
            {
                var (at, row) = rows[i]; double w = row.Sum(Room), x = -w / 2 + (i % 2 == 1 && row.Count > 1 ? .3 : 0); foreach (var f in row.OrderBy(Side))
                {
                    double r = Room(f) / 2, o = x + r, go = back / 2 - at + Math.Min(1.6, .035 * o * o); x += 2 * r; // the wings of a row come forward
                    double gx = cx + sx * o + ex * go, gz = cz + sz * o + ez * go; if (!Clear(f, ref gx, ref gz, cx, cz)) continue; double far = Math.Sqrt((gx - f.X) * (gx - f.X) + (gz - f.Z) * (gz - f.Z)); if (far < .3) continue;
                    ways.Add(new Way { F = f, X = gx, Z = gz, Run = Math.Min(8, Math.Max(Math.Min(4.6, 1.2 * f.Def.Speed + 1), far / 2.4)) });
                }
            }
        }

        /// <summary>Is there firm ground all the way, and nothing standing in it? A place in the water is moved toward the middle.</summary>
        static bool Clear(Fighter f, ref double x, ref double z, double cx, double cz)
        {
            for (int j = 0; j < 4; j++)
            {
                bool ok = true; double dx = x - f.X, dz = z - f.Z, l = Math.Sqrt(dx * dx + dz * dz); int n = 1 + (int)(l / .4); bool flies = f.Def.Has("fly");
                for (int i = 1; i <= n && ok; i++) { double px = f.X + dx * i / n, pz = f.Z + dz * i / n; if (!flies || i == n) ok = Battle.OnGround(px, pz) && Battle.OnGround(px + (dx > 0 ? .5 : -.5), pz + (dz > 0 ? .5 : -.5)); if (ok && Battle.Map != null) foreach (var (tx, tz, _, r) in Battle.Map.Tall()) if ((tx - px) * (tx - px) + (tz - pz) * (tz - pz) < (r + f.R) * (r + f.R)) { ok = false; break; } }
                if (ok) return true; x += (cx - x) * .3; z += (cz - z) * .3;
            }
            return false;
        }

        public void Step(double dt)
        {
            t += dt; if (t < Pause) return;
            foreach (var w in ways)
            {
                if (w.Done) continue; var f = w.F; if (!Free(f)) { w.Done = true; continue; }
                double dx = w.X - f.X, dz = w.Z - f.Z, l = Math.Sqrt(dx * dx + dz * dz); if (l < .06 || t > Pause + 3.4 || w.Stuck > .3) { w.Done = true; continue; }
                if (l < w.Near - .02) { w.Near = l; w.Stuck = 0; } else w.Stuck += dt; // the others leave him no room there: he stays where he got to
                w.V = Math.Min(Math.Min(w.Run, w.V + 14 * dt), 1 + 5 * l); double go = Math.Min(l, w.V * dt); f.X += dx / l * go; f.Z += dz / l * go; f.KX = f.KZ = 0;
                double turn = Math.IEEERemainder(Math.Atan2(dx, dz) - f.Face, Math.PI * 2); if (l > .25) f.Face += Math.Max(-11 * dt, Math.Min(11 * dt, turn));
            }
        }
    }
}
