using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class Effects
    {
        /* ---- arrows that have come down ---- */

        /// <summary>An arrow at rest: in the ground, or in someone who goes on fighting with it.</summary>
        public sealed class Shaft
        {
            /// <summary>In whom it sticks; null: in the ground at (X, Z).</summary>
            public Fighter In;
            /// <summary>In the ground: where its point went in. In a fighter: Y is how high; Yaw is the way it flew, measured from the way he faces.</summary>
            public double X, Y, Z, Yaw, Tilt, Age, Life, Out;
            public int Team; public bool Dart;
            /// <summary>1 as it is, 0 gone; it trembles for a moment after it has struck.</summary>
            public double Size => Math.Max(0, Math.Min(1, (Life - Age) / .35));
            public double Shake => Math.Exp(-Age * 7) * Math.Sin(Age * 46) * .16;
        }
        /// <summary>What sticks and stands about just now; the things' drawer draws them (Conjured).</summary>
        public readonly List<Shaft> Shafts = new List<Shaft>(MostShafts);
        public const int MostShafts = 48, MostInOne = 4;

        /// <summary>What an arrow goes into; from steel, stone, bone and crystal it glances off, and there is nothing to stick in in ghosts, water and light.</summary>
        static bool Soft(Stuff what) => what == Stuff.Rag || what == Stuff.Fur || what == Stuff.Feather || what == Stuff.Splinter || what == Stuff.Sheet || what == Stuff.Petal || what == Stuff.Spore || what == Stuff.Scale || what == Stuff.Sprinkle || what == Stuff.Cinder;

        /// <summary>An arrow or a dart has come down on (x, z).</summary>
        void Lodge(Arrow p, double x, double z)
        {
            double dx = p.TX - p.SX, dz = p.TZ - p.SZ, l = Math.Sqrt(dx * dx + dz * dz) + 1e-6, yaw = Math.Atan2(dx, dz), tilt = Math.Min(1.05, Math.Atan2(p.SY + 4 * p.Peak, l)); bool dart = p.Kind == "dart"; Fighter hit = null; double near = 1e9;
            foreach (var f in seen.Keys) { if (f.Dead || f.Removed || f == p.Source) continue; double ax = f.X - x, az = f.Z - z, r = f.Def.Radius + .3, d = ax * ax + az * az; if (d < r * r && d < near) { near = d; hit = f; } }
            if (hit == null)
            {
                if (dart || !Battle.OnGround(x, z) || Battle.Map.Wading(x, z)) return;
                Rest(new Shaft { X = x, Z = z, Yaw = yaw + R(-.12, .12), Tilt = Math.Max(.6, tilt + R(-.1, .2)), Life = R(5, 6.5), Team = p.Team }); Puff(x, .02, z, 1, .5, .07, Dust, .4); return;
            }
            if (hit.Under || hit.Inside != null || hit.Hidden || hit.Team == p.Team) return; double head = Fighter.HeadH(hit); var what = StuffOf(hit);
            if (!Soft(what)) { if (what == Stuff.Steel || what == Stuff.Rock || what == Stuff.Bone || what == Stuff.Shard || what == Stuff.Cog) Glance(hit, head, dx / l, dz / l, p.Team); return; }
            int have = 0; Shaft old = null; foreach (var q in Shafts) if (q.In == hit) { have++; if (old == null || q.Age > old.Age) old = q; } if (have >= MostInOne) Shafts.Remove(old);
            bool low = hit.Def.Race == "wild"; // they drop on all fours: there is some of them at this height either way
            Rest(new Shaft { In = hit, Y = head * (low ? R(.36, .44) : R(.38, .52)), Yaw = Math.IEEERemainder(yaw - hit.Face, 2 * Math.PI), Tilt = Math.Min(.6, tilt) * R(.6, 1), Out = hit.Def.Radius * .42, Life = R(6, 9), Team = p.Team, Dart = dart });
        }
        void Rest(Shaft s) { if (Shafts.Count >= MostShafts) Shafts.RemoveAt(0); Shafts.Add(s); }

        /// <summary>It breaks on what is hard: two pieces of the shaft and a feather fly up.</summary>
        void Glance(Fighter f, double head, double dx, double dz, int team)
        {
            double x = f.X - dx * f.Def.Radius * .7, z = f.Z - dz * f.Def.Radius * .7, y = f.Y + head * R(.5, .75);
            for (int i = 0; i < 3; i++) { int c = i < 2 ? 0xa8763f : Colours[team][0]; Put(Form.Scrap, x, y, z, -dx * R(.5, 1.8) + R(-.8, .8), R(1.6, 3), -dz * R(.5, 1.8) + R(-.8, .8), R(.6, 1), R(.14, .2), R(.12, .16), c, c, 8, 1.2, 0, R(0, 6.283), (int)(i < 2 ? Stuff.Splinter : Stuff.Feather)); }
        }

        void Shafting(double dt)
        {
            for (int i = Shafts.Count - 1; i >= 0; i--)
            {
                var s = Shafts[i]; s.Age += dt; var f = s.In; if (f != null && (f.Dead || f.IceT > 0 && f.IceT < .1)) s.Life = Math.Min(s.Life, s.Age + .3);
                if (s.Age >= s.Life || f != null && f.Removed) Shafts.RemoveAt(i);
            }
        }
    }
}
