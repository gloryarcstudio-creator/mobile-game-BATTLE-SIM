using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- light that gathers at the head of a staff while a spell comes due ---- */

        static readonly Dictionary<string, int> Magic = new Dictionary<string, int>
        {
            ["healer"] = 0x8ef0b0, ["necro"] = 0x6dffc0, ["icewitch"] = 0xa8e8ff, ["weaver"] = 0xffe49a, ["shaman"] = 0xff7a5a, ["enchant"] = 0xff9ae0, ["flamepriest"] = 0xffa040, ["sunpriest"] = 0xffd850, ["clock"] = 0xffcf7a, ["comet"] = 0xfff0a0,
            ["tuner"] = 0x9af0f0, ["gardener"] = 0xb8f08a, ["shrinker"] = 0xff8ad0, ["dawn"] = 0xfff0b0, ["tidepriest"] = 0x7ad8ff, ["stargazer"] = 0xc0a8ff, ["gatekeeper"] = 0xa89cff, ["luna"] = 0xdfe6ff
        };
        /// <summary>How much light has gathered, 0 to 1, and its colour.</summary>
        public double Gathered { get; private set; }
        public int Hue { get; private set; }
        double soon; // the same by the time left till his next spell
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ModelData, double[]> heads = new System.Runtime.CompilerServices.ConditionalWeakTable<ModelData, double[]>(); // found once for each model: it takes a while
        int staff = -2; double headX, headY, headZ; // the head of what he holds, in the space of the bone it hangs on

        /// <summary>v turned by the bone's three angles (unit quaternions, as Turn makes them).</summary>
        static void Spin(float qx, float qy, float qz, float qw, ref double x, ref double y, ref double z)
        {
            double tx = 2 * (qy * z - qz * y), ty = 2 * (qz * x - qx * z), tz = 2 * (qx * y - qy * x); x += qw * tx + qy * tz - qz * ty; y += qw * ty + qz * tx - qx * tz; z += qw * tz + qx * ty - qy * tx;
        }

        /// <summary>From the model's space into that of a bone at rest.</summary>
        void Into(int bone, ref double x, ref double y, ref double z)
        {
            var b = Model.Bones[bone]; if (b.Parent >= 0) Into(b.Parent, ref x, ref y, ref z); var p = b.Pre;
            if (p != null) { x -= p[0]; y -= p[1]; z -= p[2]; Spin(-p[3], -p[4], -p[5], p[6], ref x, ref y, ref z); x /= p[7]; y /= p[8]; z /= p[9]; }
            x -= b.Pos[0]; y -= b.Pos[1]; z -= b.Pos[2]; Turn(b.Rot[0], b.Rot[1], b.Rot[2], out float a, out float c, out float d, out float w); Spin(-a, -c, -d, w, ref x, ref y, ref z); x /= b.Scl[0]; y /= b.Scl[1]; z /= b.Scl[2];
        }

        /// <summary>Where the head of his staff is now, in the model's space (before its size). False if he holds none.</summary>
        public bool StaffHead(out double x, out double y, out double z)
        {
            x = y = z = 0;
            if (staff == -2)
            {
                staff = Magic.ContainsKey(k) ? Model.Find("wristR") : -1;
                if (staff >= 0 && heads.TryGetValue(Model, out var known)) { staff = (int)known[0]; headX = known[1]; headY = known[2]; headZ = known[3]; }
                else if (staff >= 0)
                {   // the middle of all that lies farthest from the hand; the staff may hang on a bone of its own there
                    var m = Model.Fine; int hand = staff, on = -1, n = 0; double best = 0; bool Held(int b) { while (b > hand) b = Model.Bones[b].Parent; return b == hand; }
                    double Far(int i) { double u = m.Pos[i * 3], v = m.Pos[i * 3 + 1], w = m.Pos[i * 3 + 2]; Into(hand, ref u, ref v, ref w); return Math.Sqrt(u * u + v * v + w * w); }
                    for (int i = 0; i < m.Count; i++) if (Held(m.Bone0[i])) { double far = Far(i); if (far > best) { best = far; on = m.Bone0[i]; } }
                    if (best > .3) for (int i = 0; i < m.Count; i++) if (m.Bone0[i] == on && Far(i) > best * .74) { double u = m.Pos[i * 3], v = m.Pos[i * 3 + 1], w = m.Pos[i * 3 + 2]; Into(on, ref u, ref v, ref w); headX += u; headY += v; headZ += w; n++; }
                    staff = n == 0 ? -1 : on; if (n > 0) { headX /= n; headY /= n; headZ /= n; }
                    heads.Add(Model, new[] { staff, headX, headY, headZ });
                }
            }
            if (staff < 0) return false; x = headX; y = headY; z = headZ; return Out(staff, ref x, ref y, ref z);
        }

        /// <summary>From the space of a bone as it is posed now into the model's. False if it is not drawn.</summary>
        bool Out(int bone, ref double x, ref double y, ref double z)
        {
            for (int i = bone; i >= 0; i = Model.Bones[i].Parent)
            {
                var p = Bones[i]; if (p.Off) return false; x *= p.SX; y *= p.SY; z *= p.SZ; Turn(p.RX, p.RY, p.RZ, out float a, out float b, out float c, out float w); Spin(a, b, c, w, ref x, ref y, ref z); x += p.X; y += p.Y; z += p.Z;
                var q = Model.Bones[i].Pre; if (q != null) { x *= q[7]; y *= q[8]; z *= q[9]; Spin(q[3], q[4], q[5], q[6], ref x, ref y, ref z); x += q[0]; y += q[1]; z += q[2]; }
            }
            return true;
        }
    }
}
