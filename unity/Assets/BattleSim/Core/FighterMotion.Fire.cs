using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- the fire he carries: torches, staffs, a burning tail, hair of flame ---- */

        /// <summary>The view burns his fire itself, by Kindle: the solid one of his model is put out.</summary>
        public bool Soft;
        /// <summary>How many flames he carries.</summary>
        public int Fires { get { Hearths(); return hearths.Length; } }

        sealed class Hearth { public Pose On, Above; public int Bone, Tongues; public double R, H, X, Y, Z, Dx, Dy, Dz, Now; public bool Seen; }
        static readonly Hearth[] cold = new Hearth[0];
        Hearth[] hearths; double alight = 1;

        static bool Burning(string bone) => bone.Length == 5 && bone[0] == 'f' && bone[4] < 'A' && bone.StartsWith("fire", StringComparison.Ordinal);

        void Hearths()
        {
            if (hearths != null) return; hearths = cold; var found = new List<Hearth>();
            for (int i = 0; i < Model.Bones.Length; i++)
            {
                string name = Model.Bones[i].Name; if (!Burning(name) && name != "blaze") continue; var m = Model.Fine; double far = 0, wide = 0;
                for (int v = 0; v < m.Count; v++) if (m.Bone0[v] == i) { double x = m.Pos[v * 3], y = m.Pos[v * 3 + 1], z = m.Pos[v * 3 + 2]; Into(i, ref x, ref y, ref z); far = Math.Max(far, Math.Sqrt(x * x + y * y + z * z)); wide = Math.Max(wide, Math.Abs(x)); }
                if (far > .02) found.Add(new Hearth { Bone = i, On = Bones[i], Above = Model.Bones[i].Parent >= 0 && Model.Bones[Model.Bones[i].Parent].Name == "soul" ? Bones[Model.Bones[i].Parent] : null, R = wide * .74, H = far * 1.22, Tongues = name == "blaze" ? 5 : far < .2 ? 1 : 2 }); // a candle's is a single one
            }
            if (found.Count > 0) hearths = found.ToArray();
        }

        /// <summary>His fire goes out when he falls; where the view burns it, the solid flame is hidden.</summary>
        void Smoulder(double dt)
        {
            Hearths(); if (hearths.Length == 0) return; alight = To(alight, dead ? 0 : 1, dt, dead ? 2.2 : 6);
            foreach (var q in hearths) { if (q.Tongues < 5) { q.On.SX *= (float)(.4 + .6 * alight); q.On.SY *= (float)alight; q.On.SZ *= (float)(.4 + .6 * alight); } q.On.Off = Soft || alight < .04; }
        }

        /// <summary>Where the foot of this flame is now, in the model's space (before its size).</summary>
        public void Hearthside(int i, out double x, out double y, out double z) { Hearths(); x = y = z = 0; var q = hearths[i]; bool off = q.On.Off; q.On.Off = false; Out(q.Bone, ref x, ref y, ref z); q.On.Off = off; }

        /// <summary>This flame burns in this frame with its foot there in the world, he being k times as big as his model: it streams behind when he moves it. To be said anew for each.</summary>
        public void Kindle(Effects to, int i, double x, double y, double z, double k, double now)
        {
            Hearths(); var q = hearths[i]; double dt = now - q.Now; q.Now = now;
            if (!q.Seen || dt > .3 || dt < 0) { q.Seen = true; q.Dx = q.Dy = q.Dz = 0; }
            else if (dt > 1e-4)
            {
                double way = 1 - Math.Exp(-dt * 11), vx = (x - q.X) / dt, vy = (y - q.Y) / dt, vz = (z - q.Z) / dt, v = Math.Sqrt(vx * vx + vy * vy + vz * vz), most = v > 9 ? 9 / v : 1;
                q.Dx += (vx * most - q.Dx) * way; q.Dy += (vy * most - q.Dy) * way; q.Dz += (vz * most - q.Dz) * way;
            }
            q.X = x; q.Y = y; q.Z = z; double tall = q.On.SY * (q.Above == null ? 1 : Math.Sqrt(Math.Max(0, q.Above.SY))) * (q.Tongues > 2 ? alight : 1) * k; if (tall < .04 * k) return;
            bool grave = q.Above != null; int outer = grave ? 0x1fb58a : 0xf4511a, inner = grave ? 0xb8ffe2 : 0xffe06a; double h = q.H * tall, r = q.R * Math.Sqrt(tall * k), lx = -q.Dx * .2, ly = 1 - Math.Max(-.8, Math.Min(.85, q.Dy * .2)), lz = -q.Dz * .2;
            if (q.Tongues == 1) { to.Blaze(now, x, y, z, r, h, outer, inner, born % 97 + i * 2.1, lx, ly, lz); return; }
            if (q.Tongues == 2) { to.Blaze(now, x, y, z, r, h, outer, inner, born % 97 + i, lx, ly, lz); to.Blaze(now * 1.2, x, y, z, r * .6, h * .62, outer, inner, born % 97 + i + 2.4, lx * 1.3 + .22 * Math.Sin(now * 3.1 + born), ly, lz * 1.3 + .22 * Math.Cos(now * 2.7 + born)); return; }
            for (int j = 0; j < q.Tongues; j++) { double a = j * 1.2566 + .4, d = j == 0 ? 0 : r * .62; to.Blaze(now * (1 + j * .07), x + Math.Cos(a) * d, y - d * .2, z + Math.Sin(a) * d, r * (j == 0 ? .8 : .6), h * (j == 0 ? 1.15 : .85), outer, inner, born % 97 + j * 1.7, lx + Math.Cos(a) * .25, ly, lz + Math.Sin(a) * .25); } // hair
        }
    }
}
