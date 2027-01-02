using System;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- points and turns in a bone's space: values, so that nothing is left behind for the garbage collector ---- */

        readonly struct Vec
        {
            public readonly double X, Y, Z;
            public Vec(double x, double y, double z) { X = x; Y = y; Z = z; }
            public static Vec operator +(Vec a, Vec b) => new Vec(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
            public static Vec operator -(Vec a, Vec b) => new Vec(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
            public static Vec operator -(Vec a) => new Vec(-a.X, -a.Y, -a.Z);
            public static Vec operator *(Vec a, double k) => new Vec(a.X * k, a.Y * k, a.Z * k);
            public static double Dot(Vec a, Vec b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;
            public static Vec Cross(Vec a, Vec b) => new Vec(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
            public double Length => Math.Sqrt(Dot(this, this));
            public Vec Unit => this * (1 / (Length + 1e-9));
            /// <summary>What is left of it across n, of length one.</summary>
            public Vec Across(Vec n) => (this - n * Dot(this, n)).Unit;
        }

        /// <summary>A turn: where the three axes lie after it.</summary>
        readonly struct Axes
        {
            public readonly Vec X, Y, Z;
            public Axes(Vec x, Vec y, Vec z) { X = x; Y = y; Z = z; }
            public static Axes Of(Pose p)
            {
                Turn(p.RX, p.RY, p.RZ, out float fx, out float fy, out float fz, out float fw); double x = fx, y = fy, z = fz, w = fw;
                return new Axes(new Vec(1 - 2 * (y * y + z * z), 2 * (x * y + w * z), 2 * (x * z - w * y)), new Vec(2 * (x * y - w * z), 1 - 2 * (x * x + z * z), 2 * (y * z + w * x)), new Vec(2 * (x * z + w * y), 2 * (y * z - w * x), 1 - 2 * (x * x + y * y)));
            }
            /// <summary>From its own space out into the one it stands in, and back.</summary>
            public Vec Out(Vec v) => X * v.X + Y * v.Y + Z * v.Z;
            public Vec In(Vec v) => new Vec(Vec.Dot(X, v), Vec.Dot(Y, v), Vec.Dot(Z, v));
            public Axes Out(Axes b) => new Axes(Out(b.X), Out(b.Y), Out(b.Z));
            public Axes In(Axes b) => new Axes(In(b.X), In(b.Y), In(b.Z));
        }

        static Vec Place(Pose p) => new Vec(p.X, p.Y, p.Z);

        /// <summary>A bone turned so that its axes lie there, by share.</summary>
        static void Set(Pose p, in Axes a, double share)
        {
            double ry = Math.Asin(Clamp(a.Z.X, -1, 1)), rx = Math.Atan2(-a.Z.Y, a.Z.Z), rz = Math.Atan2(-a.Y.X, a.X.X); p.RX += (float)(Round(rx - p.RX) * share); p.RY += (float)(Round(ry - p.RY) * share); p.RZ += (float)(Round(rz - p.RZ) * share);
        }

        /// <summary>A hand brought to a point of the body's space, the elbow towards pole. Gives the axes of the forearm.</summary>
        static Axes Hand(Pose upper, Pose lower, Vec to, Vec pole, double share)
        {
            const double a = .27, b = .28; var way = to - Place(upper); double l = way.Length, d = Clamp(l, .1, (a + b) * .995); way = way.Unit;
            if (l > d) { var o = way * ((l - d) * share); upper.X += (float)o.X; upper.Y += (float)o.Y; upper.Z += (float)o.Z; } // the shoulder goes a little after the hand
            double cos = Clamp((a * a + d * d - b * b) / (2 * a * d), -1, 1), sin = Math.Sqrt(1 - cos * cos); Vec up = way * cos + pole.Across(way) * sin, low = (way * d - up * a) * (1 / b);
            var z = low.Across(up); var x = Vec.Cross(-up, z); Set(upper, new Axes(x, -up, z), share);
            double bend = Math.Acos(Clamp(Vec.Dot(low, up), -1, 1)); lower.RX += (float)((-bend - lower.RX) * share); lower.RY *= (float)(1 - share); lower.RZ *= (float)(1 - share);
            return new Axes(x, -low, Vec.Cross(x, -low));
        }
    }
}
