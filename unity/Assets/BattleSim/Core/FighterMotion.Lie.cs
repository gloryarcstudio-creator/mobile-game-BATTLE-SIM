using System;
using System.Runtime.CompilerServices;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- how the fallen lie: on the ground, not in it ---- */

        /// <summary>The outermost points of every bone's share of the mesh, each in the space of its bone.</summary>
        sealed class Brink { public int[] From; public double[] At; public bool[] Own, Limp; public sbyte[] Side; public int Trunk = -1; }
        static readonly ConditionalWeakTable<ModelData, Brink> brinks = new ConditionalWeakTable<ModelData, Brink>();
        double[] spot, turned; float[] lies; double hoisted; bool set1, set2; double lain, prop; // since when he lies; how far a wide hat holds him up

        static Brink Brinks(ModelData m)
        {
            int n = m.Bones.Length; const int ways = 26; var rest = new double[(n + 1) * 12]; Spread(m, null, rest); var mesh = m.Plain; var e = new Brink { From = new int[n + 1], Own = new bool[n], Limp = new bool[n], Side = new sbyte[n] }; var back = new double[n * 9]; var best = new double[n * ways]; var far = new double[n * ways * 3];
            for (int b = 0; b < n; b++)
            {
                string name = m.Bones[b].Name; e.Own[b] = SelfMoved(name); e.Limp[b] = name == "armL" || name == "armR" || name == "elbowL" || name == "elbowR" || name == "headB"; if (name == "body") e.Trunk = b; e.Side[b] = name == "wristR" ? (sbyte)1 : name == "wristL" ? (sbyte)-1 : m.Bones[b].Parent >= 0 ? e.Side[m.Bones[b].Parent] : (sbyte)0;
                for (int a = 0; a < ways; a++) best[b * ways + a] = m.Bones[b].Hidden ? 1e9 : -1e9; int o = b * 12, k = b * 9; double p = rest[o], q = rest[o + 1], r = rest[o + 2], s = rest[o + 4], t = rest[o + 5], u = rest[o + 6], v = rest[o + 8], w = rest[o + 9], z = rest[o + 10], D = p * (t * z - u * w) - q * (s * z - u * v) + r * (s * w - t * v); if (Math.Abs(D) < 1e-9) { for (int a = 0; a < ways; a++) best[b * ways + a] = 1e9; continue; }
                back[k] = (t * z - u * w) / D; back[k + 1] = (r * w - q * z) / D; back[k + 2] = (q * u - r * t) / D; back[k + 3] = (u * v - s * z) / D; back[k + 4] = (p * z - r * v) / D; back[k + 5] = (r * s - p * u) / D; back[k + 6] = (s * w - t * v) / D; back[k + 7] = (q * v - p * w) / D; back[k + 8] = (p * t - q * s) / D;
            }
            for (int i = 0; i < mesh.Count; i++)
            {
                int b = mesh.Bone0[i], o = b * 12, k = b * 9; double x0 = mesh.Pos[i * 3] - rest[o + 3], y0 = mesh.Pos[i * 3 + 1] - rest[o + 7], z0 = mesh.Pos[i * 3 + 2] - rest[o + 11], x = back[k] * x0 + back[k + 1] * y0 + back[k + 2] * z0, y = back[k + 3] * x0 + back[k + 4] * y0 + back[k + 5] * z0, z = back[k + 6] * x0 + back[k + 7] * y0 + back[k + 8] * z0;
                for (int a = 0; a < ways; a++) { int c = a < 13 ? a : a + 1, h = b * ways + a; double l = x * (c % 3 - 1) + y * (c / 3 % 3 - 1) + z * (c / 9 - 1); if (l > best[h]) { best[h] = l; h *= 3; far[h] = x; far[h + 1] = y; far[h + 2] = z; } }
            }
            int many = 0; var at = new double[far.Length]; for (int b = 0; b < n; b++)
            {
                e.From[b] = many / 3; if (Math.Abs(best[b * ways]) > 1e8) continue; int first = many;
                for (int a = 0; a < ways; a++) { int h = (b * ways + a) * 3; bool twice = false; for (int c = first; c < many && !twice; c += 3) twice = at[c] == far[h] && at[c + 1] == far[h + 1] && at[c + 2] == far[h + 2]; if (!twice) { at[many++] = far[h]; at[many++] = far[h + 1]; at[many++] = far[h + 2]; } }
            }
            e.From[n] = many / 3; Array.Resize(ref at, many); e.At = at; return e;
        }

        /// <summary>The body comes to lie on what of it is lowest, and the head and every limb turn in their joints until they are on the ground too. own: those bones that move by themselves, when all else lies.</summary>
        void Lie(bool own, double dt)
        {
            if (!dead || fall <= 0 || root.SY < .5f) return; if (!brinks.TryGetValue(Model, out var e)) brinks.Add(Model, e = Brinks(Model)); spot ??= new double[(Model.Bones.Length + 1) * 12]; if (turned == null) { turned = new double[Model.Bones.Length * 4]; Unturn(); } double q = Ease(fall / (Math.PI / 2)); int spare = Model.Bones.Length; if (!own) lain = fall > 1.5 ? lain + dt : 0; double rest = 1 - Ease((lain - .6) / 1.2); // at last nothing stirs any more
            if (!own && prop > 0) root.RX *= (float)(1 - prop * q);
            bool done = rest <= 0, known = own ? set2 : set1; if (!done) set1 = set2 = false; else if (known)
            {   // he has come to rest: as he lay the last time
                if (!own) { root.Y += (float)hoisted; Stay(hoisted); } for (int i = 0; i < spare; i++) if (e.Own[i] == own && lies[i * 3] < 1e8f && !Flown(e, i)) { var p = Bones[i]; p.RX = lies[i * 3]; p.RY = lies[i * 3 + 1]; p.RZ = lies[i * 3 + 2]; } return;
            }
            else { lies ??= new float[spare * 3]; for (int i = 0; i < spare; i++) if (e.Own[i] == own) lies[i * 3] = 1e9f; if (own) set2 = true; else { set1 = true; hoisted = 0; } }
            for (int i = 0; i < spare; i++)
            {
                var b = Model.Bones[i]; var p = Bones[i]; int under = b.Parent; if (b.Pre != null) { Lay(spot, spare, under, b.Pre[0], b.Pre[1], b.Pre[2], b.Pre[3], b.Pre[4], b.Pre[5], b.Pre[6], b.Pre[7], b.Pre[8], b.Pre[9]); under = spare; }
                void Put() { Turn(p.RX, p.RY, p.RZ, out float x, out float y, out float z, out float w); Lay(spot, i, under, p.X, p.Y, p.Z, x, y, z, w, p.SX, p.SY, p.SZ); }
                Put(); if (p.Off || e.From[i] == e.From[i + 1] || e.Own[i] != own || Flown(e, i)) continue; // fire lies on nothing, and what has flown out of his hand lies by itself
                if (i == e.Trunk) { Least(e, i, out var l); double up = Math.Min(rig == "human" ? .3 : 1, -.03 - l.Y) * q; if (up > 0) { root.Y += (float)up; Stay(up); if (done) hoisted = up; for (int j = 0; j <= i; j++) spot[j * 12 + 7] += up; } continue; }
                if (under < 0) continue;
                // how far it is turned in its joint is kept from frame to frame and goes on until it lies: so nothing leaps when another corner of it is the lowest
                int h = i * 4; double tx = turned[h], ty = turned[h + 1], tz = turned[h + 2], tw = turned[h + 3]; if (tx * tx + ty * ty + tz * tz > 1e-8)
                {
                    var by = new Vec(tx, ty, tz); double real = tw; Vec On(Vec v) { var u = Vec.Cross(by, v) * 2; return v + u * real + Vec.Cross(by, u); } int o = under * 12;
                    var sits = new Axes(new Vec(spot[o], spot[o + 4], spot[o + 8]).Unit, new Vec(spot[o + 1], spot[o + 5], spot[o + 9]).Unit, new Vec(spot[o + 2], spot[o + 6], spot[o + 10]).Unit); var now = sits.Out(Axes.Of(p)); Set(p, sits.In(new Axes(On(now.X), On(now.Y), On(now.Z))), 1); Put();
                }
                if (done) { if (tw < 1) { lies[i * 3] = p.RX; lies[i * 3 + 1] = p.RY; lies[i * 3 + 2] = p.RZ; } continue; }
                Least(e, i, out var l2); double lift = -.015 - l2.Y; if (own && Model.Bones[i].Name == "brim" && rig == "human") prop = Clamp(prop + (lift - .06) * 1.6 * dt * q * rest, 0, .3); if (lift < 0) { if (lift > -.03) continue; if (!e.Limp[i]) { double k = 1 - Math.Min(1, 2 * dt) * rest; Hold(h, tx * k, ty * k, tz * k, tw); continue; } lift = (lift + .03) * .4; }
                var arm = l2 - new Vec(spot[i * 12 + 3], spot[i * 12 + 7], spot[i * 12 + 11]); double flat = Math.Sqrt(arm.X * arm.X + arm.Z * arm.Z), far = arm.Length; if (flat < .03) { if (far < .2) continue; arm = new Vec(0, arm.Y, .03); flat = .03; } // straight down: one way is as good as another
                double a = Clamp(Math.Asin(Clamp((arm.Y + lift) / far, -1, 1)) - Math.Atan2(arm.Y, flat), -.6, .6) * Math.Min(1, 6 * dt) * q * rest, nx = -arm.Z / flat * a, nz = arm.X / flat * a; // a small turn more, on top of those before it
                Hold(h, tx + nx * tw - nz * ty, ty + nz * tx - nx * tz, tz + nz * tw + nx * ty, tw - nx * tx - nz * tz);
            }
        }

        /// <summary>A man thrown out of the saddle or off the deck does not rise with the horse or the cart that is lifted out of the ground.</summary>
        void Stay(double up) { var man = rider != none ? rider : crew; if (man == none || offT <= 0) return; var d = Axes.Of(root).In(new Vec(0, up, 0)); man.X -= (float)d.X; man.Y -= (float)d.Y; man.Z -= (float)d.Z; }
        bool Flown(Brink e, int i) => Burning(Model.Bones[i].Name) || e.Side[i] == 1 && lostR?.T >= 0 || e.Side[i] == -1 && lostL?.T >= 0;
        void Unturn() { prop = 0; if (turned != null) for (int i = 0; i < turned.Length; i++) turned[i] = i % 4 == 3 ? 1 : 0; }
        void Hold(int h, double x, double y, double z, double w)
        {
            double s = Math.Sqrt(x * x + y * y + z * z), l = Math.Sqrt(s * s + w * w); if (w < .3 * l) { w = .3; double k = .954 / Math.Max(s, 1e-6); x *= k; y *= k; z *= k; l = 1; } turned[h] = x / l; turned[h + 1] = y / l; turned[h + 2] = z / l; turned[h + 3] = w / l; // never the whole way round
        }

        void Least(Brink e, int i, out Vec low)
        {
            int o = i * 12; double down = 1e9; int best = e.From[i]; for (int v = best; v < e.From[i + 1]; v++) { double y = spot[o + 4] * e.At[v * 3] + spot[o + 5] * e.At[v * 3 + 1] + spot[o + 6] * e.At[v * 3 + 2]; if (y < down) { down = y; best = v; } }
            double a = e.At[best * 3], b = e.At[best * 3 + 1], c = e.At[best * 3 + 2]; low = new Vec(spot[o] * a + spot[o + 1] * b + spot[o + 2] * c + spot[o + 3], down + spot[o + 7], spot[o + 8] * a + spot[o + 9] * b + spot[o + 10] * c + spot[o + 11]);
        }
    }
}
