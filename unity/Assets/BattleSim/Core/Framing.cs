using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>
    /// Where the camera must stand to see everyone, as near as that allows. It looks towards the red side (-z) and down by its pitch. Worked out
    /// exactly from the four sides of what it sees: no trying and no steps.
    /// </summary>
    public static class Framing
    {
        /// <summary>
        /// pitch: down from level, degrees; fov: top to bottom, degrees; aspect: width over height; side, top, bottom: how much of each half of the screen
        /// is free (1: up to the edge, less where buttons lie); nearest: metres to the middle of the points, at least.
        /// </summary>
        public static (double x, double y, double z) Fit(IReadOnlyList<(double x, double y, double z)> points, double pitch, double fov, double aspect, double side = .9, double top = .9, double bottom = .9, double nearest = 12)
        {
            double p = pitch * Math.PI / 180, c = Math.Cos(p), s = Math.Sin(p), t = Math.Tan(fov * Math.PI / 360), ts = t * aspect * side, tt = t * top, tb = t * bottom;
            double right = double.MinValue, left = double.MinValue, up = double.MinValue, down = double.MinValue, mid = 0;
            foreach (var q in points)
            {
                double f = -q.z * c - q.y * s, u = q.y * c - q.z * s; // how far along the look, how far up across it
                right = Math.Max(right, q.x - f * ts); left = Math.Max(left, -q.x - f * ts); up = Math.Max(up, u - f * tt); down = Math.Max(down, -u - f * tb); mid += f / points.Count;
            }
            double at = Math.Min(Math.Min(-(right + left) / (2 * ts), -(up + down) / (tt + tb)), mid - nearest);
            double x = ((right + at * ts) + (-left - at * ts)) / 2, v = ((up + at * tt) + (-down - at * tb)) / 2;
            return (x, v * c - at * s, -v * s - at * c); // back from (along, up) to the world
        }
    }
}
