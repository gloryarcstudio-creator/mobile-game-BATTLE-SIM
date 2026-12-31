using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>What a battle does to the grass and the turf for good: trodden flat where they fought, black where it burnt, white with rime. A small map of the whole field that the shader reads (BsWorn in LowPolyLook.hlsl).</summary>
    public sealed class Meadow
    {
        /// <summary>Squares to a side of the map.</summary>
        public const int Side = 96;
        /// <summary>Four bytes to a square, row after row along z: trodden, burnt, rimed, and whether somebody stands here now (what stands between him and the eye is drawn full of holes: BsVeil in LowPolyLook.hlsl).</summary>
        public readonly byte[] Map = new byte[Side * Side * 4];
        /// <summary>From the middle of the field to the edge of the map, in metres.</summary>
        public double Half { get; private set; } = 30;
        /// <summary>So far from the middle nothing is seen through: the altar and its bowl stay whole under the flame.</summary>
        public double Solid { get; private set; }
        /// <summary>The map has changed since this was last set to false.</summary>
        public bool New;
        public bool Bare { get; private set; } = true;

        readonly float[] trod = new float[Side * Side], burnt = new float[Side * Side], rime = new float[Side * Side], here = new float[Side * Side];
        readonly Dictionary<Fighter, (double x, double z)> was = new Dictionary<Fighter, (double x, double z)>();
        object battle; double wait;
        const double Beat = .1; // ten times a second is enough

        public void Clear()
        {
            battle = null; was.Clear(); wait = 0; if (Bare) return;
            Array.Clear(trod, 0, trod.Length); Array.Clear(burnt, 0, burnt.Length); Array.Clear(rime, 0, rime.Length); Array.Clear(here, 0, here.Length); Write(); Bare = true;
        }

        /// <summary>dt: seconds of the battle. Another battle than before begins on fresh grass.</summary>
        public void Step(Battle b, Field field, double dt)
        {
            if (!ReferenceEquals(b, battle)) { Clear(); battle = b; Half = Reach(field); Solid = field != null && field.Altar ? 1.1 : 0; }
            wait += dt; if (wait < Beat) return; double t = wait; wait = 0; float up = (float)Math.Exp(-t / 70), thaw = (float)Math.Exp(-t / 7), gone = (float)Math.Exp(-t / .3);
            for (int i = 0; i < trod.Length; i++) { trod[i] *= up; rime[i] *= thaw; here[i] *= gone; } // it rises slowly; what is burnt stays so
            foreach (var f in b.Fighters)
            {
                if (!f.Dead && !f.Removed && !f.Hidden && !f.Under && f.Inside == null) Lay(here, f.X, f.Z, f.R + 1.1, Math.Min(1, t * 3.5), true); // soon seen, soon forgotten
                if (f.Removed || f.Hidden || f.Under || f.Inside != null || f.Y > (field?.HillY(f.X, f.Z) ?? 0) + .4) { was.Remove(f); continue; }
                double sx = f.X, sz = f.Z; if (was.TryGetValue(f, out var q)) { sx = q.x; sz = q.z; } was[f] = (f.X, f.Z);
                double way = Math.Sqrt((f.X - sx) * (f.X - sx) + (f.Z - sz) * (f.Z - sz)), r = f.R + .3 + (f.Dead ? .25 : 0); if (way > 4) way = 0; if (f.Dead && way < .01 && f.DeadT > 2) continue; // he lies as he lay
                double how = Math.Min(.55, way * .5 + t * .35) * Math.Min(1.6, .75 + f.Mass * .25);
                Lay(trod, (f.X + sx) / 2, (f.Z + sz) / 2, r + way * .3, how, true);
            }
            Write();
        }

        /// <summary>Black ground: the grass on it is burnt too. thick: 0 to 1.</summary>
        public void Burn(double x, double z, double r, double thick) => Lay(burnt, x, z, r, thick, false);
        /// <summary>Rime on the grass; it thaws by itself.</summary>
        public void Freeze(double x, double z, double r, double thick) => Lay(rime, x, z, r, thick, false);
        /// <summary>A burnt sector: a, its middle, span, to either side of it.</summary>
        public void Sear(double x, double z, double a, double r0, double r1, double span, double thick)
        {
            double cell = 2 * Half / Side; int n = 0;
            for (double r = r0 + cell * .5; r < r1; r += cell) for (double u = -span; u <= span + 1e-6 && n < 4000; u += Math.Max(.05, cell / Math.Max(r, cell)), n++) Lay(burnt, x + Math.Cos(a + u) * r, z + Math.Sin(a + u) * r, cell * .9, thick, false);
        }

        /// <summary>How the ground is at a place: trodden, burnt, rimed, 0 to 1 each.</summary>
        public (double trod, double burnt, double rime) At(double x, double z)
        {
            int i = Index(x), j = Index(z); if (i < 0 || j < 0 || i >= Side || j >= Side) return (0, 0, 0); int k = j * Side + i; return (trod[k], burnt[k], rime[k]);
        }

        /// <summary>Whether somebody stands at a place now, 0 to 1.</summary>
        public double Here(double x, double z) { int i = Index(x), j = Index(z); return i < 0 || j < 0 || i >= Side || j >= Side ? 0 : here[j * Side + i]; }

        int Index(double v) => (int)Math.Floor((v + Half) / (2 * Half) * Side);
        void Lay(float[] on, double x, double z, double r, double how, bool more)
        {
            if (how < .01 || r < .02) return; Bare = false; double cell = 2 * Half / Side; r = Math.Max(r, cell * .75);
            int i0 = Math.Max(1, Index(x - r)), i1 = Math.Min(Side - 2, Index(x + r)), j0 = Math.Max(1, Index(z - r)), j1 = Math.Min(Side - 2, Index(z + r)); // the rim of the map stays clean: beyond it the shader repeats it
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
            {
                double dx = (i + .5) * cell - Half - x, dz = (j + .5) * cell - Half - z, d = Math.Sqrt(dx * dx + dz * dz) / r; if (d >= 1) continue; float k = (float)(how * Math.Min(1, (1 - d) * 2.2)); int at = j * Side + i;
                on[at] = more ? on[at] + (1 - on[at]) * k : Math.Max(on[at], k);
            }
        }
        void Write()
        {
            for (int i = 0; i < trod.Length; i++) { Map[i * 4] = (byte)(Math.Min(1, trod[i]) * 255); Map[i * 4 + 1] = (byte)(Math.Min(1, burnt[i]) * 255); Map[i * 4 + 2] = (byte)(Math.Min(1, rime[i]) * 255); Map[i * 4 + 3] = (byte)(Math.Min(1, here[i]) * 255); } New = true;
        }
        static double Reach(Field f)
        {
            double r = 12; if (f != null) foreach (var c in f.Circles) r = Math.Max(r, Math.Max(Math.Abs(c.X), Math.Abs(c.Z)) + c.R); return r + 1;
        }
    }
}
