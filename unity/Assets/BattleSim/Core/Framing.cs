using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>
    /// Where the camera must stand to see everyone, as near as that allows. It looks towards the red side (-z), or past it by its turn, and down by its pitch. Worked out
    /// exactly from the four sides of what it sees: no trying and no steps.
    /// </summary>
    public static class Framing
    {
        /// <summary>
        /// pitch: down from level, degrees; fov: top to bottom, degrees; aspect: width over height; side, top, bottom: how much of each half of the screen
        /// is free (1: up to the edge, less where buttons lie); nearest: metres to the middle of the points, at least; turn: how far round the middle it has walked from
        /// behind the blue side (+z) towards +x, degrees.
        /// </summary>
        public static (double x, double y, double z) Fit(IReadOnlyList<(double x, double y, double z)> points, double pitch, double fov, double aspect, double side = .9, double top = .9, double bottom = .9, double nearest = 12, double turn = 0)
        {
            var (x, y, z, _) = Stand(points, pitch, fov, aspect, side, top, bottom, nearest, turn); return (x, y, z);
        }

        static (double x, double y, double z, double far) Stand(IReadOnlyList<(double x, double y, double z)> points, double pitch, double fov, double aspect, double side, double top, double bottom, double nearest, double turn)
        {
            double a = turn * Math.PI / 180, ca = Math.Cos(a), sa = Math.Sin(a);
            double p = pitch * Math.PI / 180, c = Math.Cos(p), s = Math.Sin(p), t = Math.Tan(fov * Math.PI / 360), ts = t * aspect * side, tt = t * top, tb = t * bottom;
            double right = double.MinValue, left = double.MinValue, up = double.MinValue, down = double.MinValue, mid = 0;
            foreach (var q in points)
            {
                double qx = q.x * ca - q.z * sa, qz = q.x * sa + q.z * ca, f = -qz * c - q.y * s, u = q.y * c - qz * s; // how far along the look, how far up across it
                right = Math.Max(right, qx - f * ts); left = Math.Max(left, -qx - f * ts); up = Math.Max(up, u - f * tt); down = Math.Max(down, -u - f * tb); mid += f / points.Count;
            }
            double at = Math.Min(Math.Min(-(right + left) / (2 * ts), -(up + down) / (tt + tb)), mid - nearest);
            double x = ((right + at * ts) + (-left - at * ts)) / 2, v = ((up + at * tt) + (-down - at * tb)) / 2;
            double z = -v * s - at * c; return (x * ca + z * sa, v * c - at * s, z * ca - x * sa, mid - at); // back from (across, along, up) to the world
        }

        /// <summary>
        /// How far round to walk so that everyone is seen from the nearest: armies are deep and a phone held sideways is wide, so from behind they would be
        /// small with bare grass on both sides. Not walked for a little gain, and never so far that one army hides the other. tall: what stands about
        /// the field and could hide the fight in its middle (where, how high, how thick). He walks towards -x, so that blue stands at the left as on the score's bar
        /// (Unity's space is left-handed: +z is at the right for one who looks from +x). most: no farther than so many degrees; rest: where he stands already and stays unless it is much nearer elsewhere.
        /// </summary>
        public static double Side(IReadOnlyList<(double x, double y, double z)> points, double pitch, double fov, double aspect, double side = .9, double top = .9, double bottom = .9, double nearest = 12, IEnumerable<(double x, double z, double h, double r)> tall = null, int most = 60, double rest = 0)
        {
            const double room = 4; var posts = tall == null ? new List<(double x, double z, double h, double r)>() : new List<(double x, double z, double h, double r)>(tall); double best = double.MaxValue, turn = 0, slope = Math.Tan(pitch * Math.PI / 180);
            for (int a = 0; a >= -most; a -= 5)
            {
                double far = Stand(points, pitch, fov, aspect, side, top, bottom, nearest, a).far * (1 + Math.Abs(a - rest) * (rest == 0 ? .0012 : .003)), ca = Math.Cos(a * Math.PI / 180), sa = Math.Sin(a * Math.PI / 180), hidden = 0;
                foreach (var q in posts) // each hides a strip of ground behind it
                {
                    double x = q.x * ca - q.z * sa, z = q.x * sa + q.z * ca; hidden += Math.Max(0, Math.Min(room, x + q.r) - Math.Max(-room, x - q.r)) * Math.Max(0, Math.Min(room, z) - Math.Max(-room, z - q.h / slope));
                }
                far *= 1 + 4 * hidden / (4 * room * room); if (far < best - 1e-9) { best = far; turn = a; }
            }
            return turn;
        }
    }
}
