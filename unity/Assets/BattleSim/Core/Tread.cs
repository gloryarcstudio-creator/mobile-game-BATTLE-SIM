using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>Where feet press the grass down: the fighters nearest the eye, as many as the shader takes. The grass parts before them and rises slowly where they have been.</summary>
    public sealed class Tread
    {
        /// <summary>As many as BsTread in LowPolyLook.hlsl has room for.</summary>
        public const int Most = 24;
        /// <summary>Four numbers to a place: x, the height of the ground there, z, how far the grass is parted.</summary>
        public readonly float[] Spots = new float[Most * 4];
        public int Count { get; private set; }

        sealed class Print { public double X, Y, Z, R; public bool Used; }
        readonly Dictionary<Fighter, Print> prints = new Dictionary<Fighter, Print>();
        readonly List<Fighter> gone = new List<Fighter>();
        readonly double[] far = new double[Most];

        public void Clear() { prints.Clear(); Count = 0; }

        /// <summary>dt: seconds of the battle; (ex, ez): what the camera looks at.</summary>
        public void Step(IReadOnlyList<Fighter> all, Field field, double dt, double ex, double ez)
        {
            foreach (var p in prints.Values) p.Used = false;
            for (int i = 0; i < all.Count; i++)
            {
                var f = all[i]; if (f.Removed || f.Hidden || f.Under) continue; bool isNew = !prints.TryGetValue(f, out var p); if (isNew) prints[f] = p = new Print { X = f.X, Z = f.Z };
                p.Y = field?.HillY(f.X, f.Z) ?? 0; bool up = f.Y > p.Y + .5; p.Used = true; double want = up ? 0 : (f.Def.Radius + .34) * (f.Dead ? 1.25 : 1), k = 1 - Math.Exp(-dt * 9); // the fallen lie broad
                p.X += (f.X - p.X) * k; p.Z += (f.Z - p.Z) * k; p.R = isNew ? want : p.R + (want - p.R) * (1 - Math.Exp(-dt * 5));
            }
            foreach (var q in prints) if (!q.Value.Used) { q.Value.R *= Math.Exp(-dt * 2); if (q.Value.R < .05) gone.Add(q.Key); }
            foreach (var f in gone) prints.Remove(f); gone.Clear(); Count = 0;
            foreach (var p in prints.Values) // the nearest, kept in order
            {
                if (p.R < .05) continue; double d = (p.X - ex) * (p.X - ex) + (p.Z - ez) * (p.Z - ez); int at = Count; while (at > 0 && far[at - 1] > d) at--; if (at >= Most) continue; if (Count < Most) Count++;
                for (int i = Count - 1; i > at; i--) { far[i] = far[i - 1]; Array.Copy(Spots, i * 4 - 4, Spots, i * 4, 4); }
                far[at] = d; Spots[at * 4] = (float)p.X; Spots[at * 4 + 1] = (float)p.Y; Spots[at * 4 + 2] = (float)p.Z; Spots[at * 4 + 3] = (float)p.R;
            }
        }
    }
}
