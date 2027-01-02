using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>
    /// What the fighters throw, plant and conjure, and the signs over their heads: arrows and axes in flight, nets, hooks, falcons, swarms, spore clouds,
    /// burning ground, beds of flowers, walls of ice, lightning, a kraken's tentacles, a charmed one's heart. It only reads the battle and draws everything
    /// anew each frame into two shapes. The pieces come from tools/unity/export-fixtures.js (those whose names begin with x).
    /// </summary>
    public sealed partial class Conjured
    {
        /// <summary>Solid things (they cast shadows), and what glows or lies flat (it does not).</summary>
        public readonly Shape Solid = new Shape(), Light = new Shape();
        readonly Dictionary<string, ModelData.Mesh> kit; double now, ex, ey, ez; Battle b;
        const double Tau = Math.PI * 2; const int Gold = 0xffd23f, Pink = 0xff8fc8, Violet = 0xb98cff;

        public Conjured(PropData pieces) { kit = pieces.All; }
        /// <summary>Takes what is soft: spores that hang in the air.</summary>
        public Effects Fx;
        public void Clear() { Solid.Clear(); Light.Clear(); grips.Clear(); casts.Clear(); frogs.Clear(); figures.Clear(); b = null; End = null; }

        /// <summary>The dials of the slowed drawn so far in this frame: where, how wide, how clear (1: whole).</summary>
        readonly List<(double x, double z, double r, double clear)> dials = new List<(double, double, double, double)>();
        /// <summary>All of it as it is now, seen from (eyeX, eyeY, eyeZ); clock: any steadily running time.</summary>
        public void Draw(Battle battle, double clock, double eyeX, double eyeY, double eyeZ)
        {
            Solid.Clear(); Light.Clear(); dials.Clear(); if (b != battle) { grips.Clear(); casts.Clear(); frogs.Clear(); figures.Clear(); last = double.NaN; } b = battle; now = clock; ex = eyeX; ey = eyeY; ez = eyeZ; dozed = dozing; dozing = 0;
            Flying(); Ground(); Sky(); Holding(); Nets(); Flags(); foreach (var u in b.Fighters) if (!u.Dead && !u.Removed && !u.Under && u.Inside == null) Signs(u);
        }

        /* ---- helpers ---- */
        static double H(int i, int k = 0) => Sketch.H(i, k);
        static double Frac(double v) => v - Math.Floor(v);
        static double Clamp(double v) => Math.Max(0, Math.Min(1, v));
        /// <summary>A number that stays with him, so that his signs do not all move together.</summary>
        static double Own(Fighter u) => Frac(u.R * 7.3 + u.MaxHp * .137 + u.HomeX * .71 + u.HomeZ * .37);
        void Put(string piece, double x, double y, double z, double yaw = 0, double tilt = 0, double roll = 0, double size = 1, int paint = 0xffffff, bool light = false) => Put(piece, x, y, z, yaw, tilt, roll, size, size, size, paint, light);
        void Put(string piece, double x, double y, double z, double yaw, double tilt, double roll, double sx, double sy, double sz, int paint = 0xffffff, bool light = false)
        {
            if (!kit.TryGetValue(piece, out var m)) throw new KeyNotFoundException("no such piece: " + piece); (light ? Light : Solid).Put(m, x, y, z, yaw, tilt, roll, Math.Max(1e-3, sx), Math.Max(1e-3, sy), Math.Max(1e-3, sz), paint);
        }
        /// <summary>The same, flying along (dx, dy, dz).</summary>
        void Fly(string piece, double x, double y, double z, double dx, double dy, double dz, double roll = 0, double size = 1, int paint = 0xffffff) => Put(piece, x, y, z, Math.Atan2(dx, dz), -Math.Atan2(dy, Math.Sqrt(dx * dx + dz * dz) + 1e-9), roll, size, paint);
        void Lick(double x, double y, double z, double r, double h, int outer, int inner, double id) { if (Fx != null) Fx.Blaze(now, x, y, z, r, h, outer, inner, id); else Sketch.Tongue(Light, now, x, y, z, r, h, outer, inner, id); }
        void Blob(double x, double y, double z, double r, int rgb, int kind = 0) { if (kind == 2 && r < .13 && Fx != null) Fx.Ember(x, y, z, r * 1.7, rgb); else Effects.Ball(Light, x, y, z, r, rgb, kind); } // small lights are soft
        void Streak(double x, double y, double z, double dx, double dy, double dz, double len, double w, int rgb) { double l = Math.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-9; Effects.Dart(Light, x, y, z, dx / l, dy / l, dz / l, len, w, rgb, 2); }
        /// <summary>A thread of light hung between two places: a clear core in a wider glow.</summary>
        void Beam(double x0, double y0, double z0, double x1, double y1, double z1, double sag, double w, int rgb)
        {
            if (Fx == null) { Sketch.Rope(Light, x0, y0, z0, x1, y1, z1, sag, w, rgb, 6, 2, 3); return; }
            for (int pass = 0; pass < 2; pass++) { for (int i = 0; i <= 8; i++) { double k = i / 8.0; Fx.Via(x0 + (x1 - x0) * k, y0 + (y1 - y0) * k - sag * 4 * k * (1 - k), z0 + (z1 - z0) * k); } Fx.End(pass == 0 ? w * 4.5 : w * 1.5, pass == 0 ? rgb : Look.Mix(rgb, 0xffffff, .6), pass == 0 ? .5 : 1); }
        }
        /// <summary>A line of starlight between two stars: a fine thread that stops short of both, stardust that twinkles along it. grown: how much of it is drawn already; life: how bright; hot: how fresh a blow is that runs along it from its beginning.</summary>
        void Starlight(double x0, double y0, double z0, double x1, double y1, double z1, double gap, double grown, double life, double hot, int glow, int seed)
        {
            double dx = x1 - x0, dy = y1 - y0, dz = z1 - z0, l = Math.Sqrt(dx * dx + dy * dy + dz * dz); if (l < gap * 2 + .1 || grown <= 0 || life <= .02) return; double a = gap / l, e = a + (1 - 2 * a) * Math.Min(1, grown);
            if (Fx == null) { Sketch.Rope(Light, x0 + dx * a, y0 + dy * a, z0 + dz * a, x0 + dx * e, y0 + dy * e, z0 + dz * e, 0, .012 * life, Look.Mix(glow, 0xffffff, .5), 2, 2, 3); return; }
            for (int pass = 0; pass < 2; pass++) { for (int i = 0; i <= 4; i++) { double k = a + (e - a) * i / 4; Fx.Via(x0 + dx * k, y0 + dy * k, z0 + dz * k); } Fx.End(pass == 0 ? .085 + .07 * hot : .02 + .012 * hot, pass == 0 ? glow : Look.Mix(glow, 0xffffff, .72), (pass == 0 ? .34 + .3 * hot : .8) * life); }
            int n = Math.Min(6, 1 + (int)(l * 1.1)); for (int j = 0; j < n; j++)
            {
                double k = Frac((j + .5 * H(seed, j)) / n + now * .03), w = Math.Sin(now * (2.2 + 1.6 * H(seed, j + 9)) + j * 2.1 + seed); if (w < .05 || k < a || k > e) continue; double off = .09 * (H(seed, j + 20) - .5); Fx.Ember(x0 + dx * k + off, y0 + dy * k + .05 * Math.Sin(now * 1.3 + j * 1.9), z0 + dz * k - off, (.03 + .045 * w * H(seed, j + 30)) * life, Look.Mix(glow, 0xffffff, .55));
            }
            if (hot > 0) { double k = a + (e - a) * (1 - hot); Fx.Ember(x0 + dx * k, y0 + dy * k, z0 + dz * k, .07 * Math.Min(1, hot * 3) * life, 0xfff2b8); }
        }
        /// <summary>In which order the stars of a constellation are joined: along the shortest way through all of them, found once.</summary>
        readonly Dictionary<Battle.Constellation, Fighter[]> figures = new Dictionary<Battle.Constellation, Fighter[]>();
        Fighter[] Figure(Battle.Constellation g)
        {
            if (figures.TryGetValue(g, out var found)) return found; if (figures.Count > 40) figures.Clear(); var at = g.M.ToArray(); Fighter[] best = at; double least = double.MaxValue;
            void Go(int i, double way) { if (way >= least) return; if (i == at.Length) { least = way; best = (Fighter[])at.Clone(); return; } for (int j = i; j < at.Length; j++) { (at[i], at[j]) = (at[j], at[i]); Go(i + 1, i == 0 ? 0 : way + Math.Sqrt((at[i].X - at[i - 1].X) * (at[i].X - at[i - 1].X) + (at[i].Z - at[i - 1].Z) * (at[i].Z - at[i - 1].Z))); (at[i], at[j]) = (at[j], at[i]); } }
            if (at.Length <= 6) Go(0, 0); return figures[g] = best;
        }
        /// <summary>A star that sparkles: rays over and across it.</summary>
        void Sparkle(double x, double y, double z, double yaw, double r, int rgb, double thick)
        {
            if (Fx == null) return; double c = Math.Cos(yaw), s = Math.Sin(yaw); // four fine rays that thin out, turned to the eye
            for (int j = 0; j < 4; j++) { double u = j == 0 ? 1 : j == 1 ? -1 : 0, v = j == 2 ? 1.25 : j == 3 ? -1.25 : 0; Fx.Via(x + c * u * r, y + v * r, z - s * u * r); Fx.Via(x + c * u * r * .5, y + v * r * .5, z - s * u * r * .5); Fx.Via(x, y, z); Fx.End(.07, rgb, .85 * thick, true); }
        }
        /// <summary>Where the star of one who is joined into a constellation hangs, how bright it is, and how fresh the last blow is that he took (1 at once, 0 after a third of a second).</summary>
        static readonly int[] Facets = { 0xff9ade, 0x86e4ff, 0xb98cff, 0xffd98a, 0x9dffc8 }; // white light comes out of a crystal in colours
        static double StarAt(Fighter u) => u.Y + Fighter.HeadH(u) + .6;
        static double Fading(Fighter u) => Clamp(u.CnstT / .5);
        static double Struck(Fighter u) => Clamp((u.HitT - 2.5) / .35 + 1);
        /// <summary>What a thing that flies level leaves behind it: a thread of light so long, from (x, y, z) backwards.</summary>
        void Wake(double x, double y, double z, double ux, double uz, double len, double w, int rgb)
        {
            if (Fx == null) { Streak(x - ux * len / 2, y, z - uz * len / 2, ux, 0, uz, len / 2, w, rgb); return; }
            for (int j = 0; j < 4; j++) { double d = len * (1 - j / 3.0); Fx.Via(x - ux * d, y, z - uz * d); } Fx.End(w * 2.6, rgb, .85, true);
        }
        void Ring(double x, double z, double r, double w, int rgb, double y = .055, int n = 30, int kind = 2) => Sketch.Arc(Light, x, y, z, Math.Max(0, r - w), r, 0, Tau, n, rgb, kind);
        /// <summary>Turned to the eye.</summary>
        double Facing(double x, double z) => Math.Atan2(ex - x, ez - z);

        /* ---- in flight ---- */
        void Flying()
        {
            foreach (var p in b.Arrows)
            {
                double s = p.Progress; (double x, double y, double z) At(double t) => (p.SX + (p.TX - p.SX) * t, p.SY * (1 - t) + p.Peak * 4 * t * (1 - t), p.SZ + (p.TZ - p.SZ) * t); var a = At(s); var q = At(Math.Min(1, s + .02)); double dx = q.x - a.x, dy = q.y - a.y, dz = q.z - a.z; if (s >= .98) { dx = p.TX - p.SX; dz = p.TZ - p.SZ; dy = -p.SY - p.Peak * 4; } double spin = p.Time * 7 + p.SX;
                switch (p.Kind)
                {
                    case "arrow":
                        { double turn = p.Time * 8 + p.SX; Fly("xarrow", a.x, a.y, a.z, dx, dy, dz, turn, 1.15); Fly("xfletch", a.x, a.y, a.z, dx, dy, dz, turn, 1.15, Colours[p.Team][0]); } Tail(p, s, At, p.Fire ? .16 : .09, p.Fire ? .05 : .014, p.Fire ? 0xff9a2a : 0xffffff);
                        if (p.Fire) { if (a.y < 3) Fx?.Shine(a.x, a.z, 1.1 + .3 * a.y, 0xffa040, .5 * (1 - a.y / 3)); Blob(a.x, a.y, a.z, .15, 0xffe27a, 2); Lick(a.x, a.y, a.z, .13, .45, 0xf4511a, 0xffe47a, spin); } break;
                    case "dart": Fly("xdart", a.x, a.y, a.z, dx, dy, dz, p.Time * 8, 1.25); Tail(p, s, At, .07, .02, 0xa6e06a); break;
                    case "seed": Fly("xseed", a.x, a.y, a.z, dx, dy, dz, spin * 3, 1.2); break;
                    case "shard": Fly("xneedle", a.x, a.y, a.z, dx, dy, dz, spin, .95, 0xb67cff); Tail(p, s, At, .08, .03, 0xe0c4ff); break;
                    case "ice":
                        if (p.Source != null && p.Source.Def.Stats.ContainsKey("shrT")) { Put("xstar", a.x, a.y, a.z, Facing(a.x, a.z), 0, now * 5, .2, 0xffb3ea, true); Tail(p, s, At, .1, .045, 0xffd6f4); } // a fairy's spark
                        else { Fly("xneedle", a.x, a.y, a.z, dx, dy, dz, spin, 1.15, 0xaee4ff); Tail(p, s, At, .09, .035, 0xf0fbff); } break;
                    case "axe": Put("xaxe", a.x, a.y, a.z, Math.Atan2(p.TX - p.SX, p.TZ - p.SZ), p.Time * 16, 0, 1.15); break;
                    case "boulder": Put("boulder", a.x, a.y, a.z, spin * .3, p.Time * 5, 0, .38); break;
                    case "hive": Put("xhive", a.x, a.y, a.z, spin, p.Time * 4, 0, 1.1); for (int j = 0; j < 4; j++) Sketch.Bee(Light, now, a.x, a.y, a.z, .5, j, .8); break;
                    case "spore": Put("xspore", a.x, a.y, a.z, spin, p.Time * 5, 0, 1.15); Tail(p, s, At, .1, .06, 0xe6d8b0); break;
                    case "net": Put("xnet", a.x, a.y, a.z, p.Time * 6, .12 * Math.Sin(p.Time * 9), 0, .35 + .85 * Math.Min(1, s * 1.8)); break;
                    case "trap": Put("xtrap0", a.x, a.y, a.z, spin, p.Time * 6, 0, 1); break;
                    case "glob": { double w = Math.Sin(p.Time * 18) * .05; Put("xball", a.x, a.y, a.z, spin, 0, 0, .25 + w, .23 - w, .25 + w, 0x7fe05a); Tail(p, s, At, .1, .06, 0x9ef07a); break; }
                    case "fire": // a ball of fire with a tail behind it, one flame inside another
                        {
                            double l = Math.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-9, beat = 1 + .08 * Math.Sin(now * 31 + spin); dx /= -l; dy /= -l; dz /= -l; double gone = s * Math.Sqrt((p.TX - p.SX) * (p.TX - p.SX) + (p.TZ - p.SZ) * (p.TZ - p.SZ)), tail = Math.Min(1, .25 + gone * .6); // the tail grows as it flies
                            if (a.y < 3) Fx?.Shine(a.x, a.z, 1.5 + .3 * a.y, 0xffa040, .7 * (1 - a.y / 3));
                            if (Fx != null) { Fx.Blaze(now * 2, a.x - dx * .12, a.y - dy * .12, a.z - dz * .12, .25 * beat, .55 + 1.05 * tail, 0xf4511a, 0xffc93a, spin, dx, dy, dz); Fx.Blaze(now * 2.6, a.x - dx * .12, a.y - dy * .12, a.z - dz * .12, .17, .4 + .6 * tail, 0xff8a1f, 0xfff0a8, spin + 3, dx, dy, dz); Fx.Ember(a.x, a.y, a.z, .2, 0xffe88a); break; }
                            Effects.Comet(Light, a.x, a.y, a.z, dx, dy, dz, .25 * beat, .3 + .95 * tail, .13 * Math.Sin(now * 19 + spin), spin, 0xff8a1f, 0xff8a1f, 0xf4511a, 0xd8300f, 2);
                            Effects.Comet(Light, a.x - dx * .1, a.y - dy * .1, a.z - dz * .1, dx, dy, dz, .19, .24 + .46 * tail, .06 * Math.Sin(now * 23 + spin), spin, 0xfffbe0, 0xffe88a, 0xffc93a, 0xffa02a, 2); break;
                        }
                    default: Blob(a.x, a.y, a.z, .16, 0xffffff); break;
                }
            }
            Resting();
            foreach (var p in b.Bolts) { Fly("xbolt", p.X, 1.45, p.Z, p.UX, 0, p.UZ, now * 9, 1.15); Wake(p.X - p.UX * .5, 1.45, p.Z - p.UZ * .5, p.UX, p.UZ, 2.6, .035, 0xffffff); }
            foreach (var p in b.Shots) { double y = 1 - (1 - p.Left / p.Far) * .35; Put("xball", p.X, y, p.Z, 0, 0, 0, .14, 0x3a3d46); Wake(p.X, y, p.Z, p.UX, p.UZ, 2, .08, 0xffd890); }
            foreach (var h in b.Hooks)
            {
                double dx = h.X - h.HX, dy = h.Y - h.HY, dz = h.Z - h.HZ, l = Math.Sqrt(dx * dx + dy * dy + dz * dz); if (l > .05) { Sketch.Rope(Solid, h.HX, h.HY, h.HZ, h.X, h.Y, h.Z, h.Phase == 0 ? .1 * l * .3 : 0, .03, 0xc7a56e, 7); Fly("xhook", h.X, h.Y, h.Z, dx, dy, dz, 0, 1.2); }
            }
            foreach (var p in b.Falcons)
            {
                double dx = p.Target.X - p.X0, dz = p.Target.Z - p.Z0, l = Math.Max(1, Math.Sqrt(dx * dx + dz * dz)); (double x, double y, double z) At(double k) { double arc = Math.Sin(k * Math.PI) * Math.Min(3, l * .25) * p.Side; return (p.X0 + dx * k - dz / l * arc, p.Y0 + (1.6 - p.Y0) * k + Math.Sin(k * Math.PI) * 2.5, p.Z0 + dz * k + dx / l * arc); }
                double t = p.Progress; var a = At(t); var q = At(Math.Min(1, t + .03)); double vx = q.x - a.x, vy = q.y - a.y, vz = q.z - a.z, yaw = Math.Atan2(vx, vz), tilt = -Math.Atan2(vy, Math.Sqrt(vx * vx + vz * vz) + 1e-9), flap = t > .7 ? -.75 : .55 * Math.Sin(now * 22), bank = -.35 * p.Side; Put("xfalcon", a.x, a.y, a.z, yaw, tilt, bank, 1.25);
                foreach (int s in new[] { 1, -1 }) { double r = bank + s * flap, c = Math.Cos(yaw), n = Math.Sin(yaw), o = .12 * s; Solid.Put(kit["xfalconwing"], a.x + c * o, a.y + .04, a.z - n * o, yaw, tilt, r, 1.35 * s, 1.35, 1.35); }
            }
            foreach (var p in b.Planes) { double y = 1.55 + .06 * Math.Sin(now * 5 + p.HX); Put("xplane", p.X, y, p.Z, Math.Atan2(p.UX, p.UZ), .06 * Math.Sin(now * 4), p.Ph == 1 ? -.6 * p.Side : .1 * Math.Sin(now * 6), 1.25); Wake(p.X - p.UX * .5, y, p.Z - p.UZ * .5, p.UX, p.UZ, 1.6, .025, 0xffffff); }
            foreach (var g in b.Gums) { double r = .16 + .2 * Clamp(g.T * 2.2), w = .03 * Math.Sin(now * 11 + g.X); Put("xball", g.X, g.Y, g.Z, Facing(g.X, g.Z), 0, 0, r + w, r - w, r + w, Pink); }
            int i = 0; foreach (var c in b.Candies)
            {
                double f = Clamp(c.T / .4); int col = new[] { 0xff6f91, 0x5fc8f0, 0xffc93c, 0x8ed45a }[(int)(H((int)(c.X0 * 50 + c.Z0 * 90)) * 4) & 3]; i++;
                Put("xcandy", c.X0 + (c.X - c.X0) * f, .15 + 1.1 * (1 - f) + 1.4 * f * (1 - f) + (f >= 1 ? .04 * Math.Abs(Math.Sin(now * 5 + i)) : 0), c.Z0 + (c.Z - c.Z0) * f, i * 1.7 + now * (f < 1 ? 9 : .8), 0, f < 1 ? now * 12 : .2, 1.2, col);
            }
            foreach (var r in b.Rolls) Put("boulder", r.X, .62, r.Z, Math.Atan2(r.UX, r.UZ), r.Ang, 0, .5);
        }
        /// <summary>Arrows in the ground and in those who fight on with them.</summary>
        void Resting()
        {
            if (Fx == null) return;
            foreach (var q in Fx.Shafts)
            {
                double size = q.Size * 1.15, tilt = q.Tilt + q.Shake, yaw = q.Yaw, long_ = q.Dart ? .3 : .5, x = q.X, y = Battle.Map.HillY(q.X, q.Z), z = q.Z; if (size < .02) continue; // long_: from the middle of the shaft to its point
                if (q.In != null) { yaw += q.In.Face; double w = q.Out - .12; x = q.In.X - Math.Sin(yaw) * w; z = q.In.Z - Math.Cos(yaw) * w; y = q.In.Y + q.Y; } else long_ -= .12;
                double c = Math.Cos(tilt) * long_ * size, sx = Math.Sin(yaw), sz = Math.Cos(yaw); x -= sx * c; z -= sz * c; y += Math.Sin(tilt) * long_ * size;
                if (q.Dart) { Put("xdart", x, y, z, yaw, tilt, 0, size); continue; } Put("xarrow", x, y, z, yaw, tilt, q.Yaw * 3, size); Put("xfletch", x, y, z, yaw, tilt, q.Yaw * 3, size, Colours[q.Team][0]);
            }
        }
        /// <summary>A few streaks left hanging behind it on its way.</summary>
        void Tail(Arrow p, double s, Func<double, (double x, double y, double z)> at, double back, double w, int rgb)
        {
            if (Fx != null) { double far = 1.9 * back / Math.Max(.15, p.T); for (int j = 0; j <= 5; j++) { var c = at(Math.Max(0, s - far * (1 - j / 5.0))); Fx.Via(c.x, c.y, c.z); } Fx.End(w * 2.6, rgb, .8, true); return; }
            double step = back / Math.Max(.15, p.T); for (int j = 1; j <= 3; j++) { double k = s - step * j * .8; if (k < 0) return; var a = at(k); var q = at(k + step * .5); Streak(a.x, a.y, a.z, q.x - a.x, q.y - a.y, q.z - a.z, Math.Sqrt((q.x - a.x) * (q.x - a.x) + (q.y - a.y) * (q.y - a.y) + (q.z - a.z) * (q.z - a.z)) + .02, w * (1.15 - j * .25), rgb); }
        }

        /* ---- on the ground ---- */
        /// <summary>The rim of a place under a spell: soft light with bright spots that run round it.</summary>
        void Rim(double x, double z, double r, double w, int rgb, double turn) { if (Fx != null) Fx.Glow(x, z, r, w, rgb, .95, (int)Math.Max(3, Math.Min(9, Math.Round(r * 2.4))), turn); else Sketch.Rim(Light, x, .055, z, r, w * .6, rgb, turn); }
        void Ground()
        {
            foreach (var t in b.Traps) Put("xtrap0", t.X, 0, t.Z, t.X * 3, 0, 0, 1);
            foreach (var s in b.Swarms)
            {
                double k = Clamp(s.T * 2), r = s.R * k; Rim(s.X, s.Z, r, .09, 0xffc93a, now * .8); int n = 12 + (int)(s.R * 7); for (int j = 0; j < n; j++) Sketch.Bee(Light, now, s.X, .35 + 1.5 * Frac(j * .61), s.Z, r * (.15 + .82 * Frac(j * .37)), j, 1);
            }
            foreach (var c in b.Clouds) // low puffs of spores rolling round and round
            {
                double k = Clamp(c.T * 2); Rim(c.X, c.Z, c.R * k, .1, 0xe6d49a, now * .3); int id = (int)(c.X * 9 + c.Z * 5); for (int j = 0; j < 14; j++) { double a = j * 2.4 + now * (.35 + .1 * (j % 3)), r = c.R * k * (.3 + .62 * Math.Sqrt((j + .5) / 14)), y = .32 + .35 * H(j, id) + .08 * Math.Sin(now * 2 + j); Fx?.Wisp(c.X + Math.Cos(a) * r, y, c.Z + Math.Sin(a) * r, (.45 + .35 * H(j, 3)) * k, j % 3 == 0 ? 0xc9ad68 : 0xeadfb8, .55 * k); }
                for (int j = 0; j < 12; j++) { double u = Frac(now * .35 + H(j, id)), a = H(j, id + 1) * Tau + now * .5, r = c.R * k * Math.Sqrt(H(j, id + 2)); Blob(c.X + Math.Cos(a) * r, .15 + u * 1.5, c.Z + Math.Sin(a) * r, .045 * Math.Sin(u * Math.PI) * k, j % 2 == 0 ? 0xb98a3e : 0xfff2c4); } // single spores rise out of it
            }
            foreach (var f in b.Flames) // a trail of many fires has fewer, larger tongues in each
            {
                double k = Clamp(f.T * 2), id = f.X * 3 + f.Z * 5; int n = Math.Max(3, (int)((4 + f.R * 4) * Math.Min(1, 16.0 / b.Flames.Count))), key = (int)(f.X * 31 + f.Z * 17); double big = n < 4 ? 1.15 : 1; if (Fx != null) { Fx.Char(f.X, f.Z, f.R * 1.12 * k, .85 * k); if (b.Flames.Count < 12 || key % 3 == 0) Fx.Shine(f.X, f.Z, f.R * 1.5 + 1 + .12 * Math.Sin(now * 12 + id), 0xff9a3a, .55 * k); } else Sketch.Disc(Light, f.X, .035, f.Z, f.R * .95 * k, 14, 0x2a1a16, 0x5c4430);
                for (int j = 0; j < n; j++) // the highest in the middle, low ones creep along the rim
                {
                    double a = j * 2.4 + H(key, j) * 1.4 + id, out_ = Math.Sqrt((j + .2 + .5 * H(key, j + 30)) / n), r = f.R * .82 * out_, own = .55 + .75 * H(key, j + 60), wave = 1 + .22 * Math.Sin(now * (7 + 4 * H(j, key)) + j * 2); if (j == 0) own = 1.15;
                    Lick(f.X + Math.Cos(a) * r, .02, f.Z + Math.Sin(a) * r, (.11 + .11 * own) * big * k, big * (1.15 - .75 * out_) * own * k * wave, j % 3 == 1 ? 0xff7a1e : 0xf0481a, 0xffe06a, id + j * 1.7);
                }
                for (int j = 0; j < 4; j++) { double a = H(key, j + 90) * Tau, r = f.R * (.45 + .5 * H(key, j + 94)), g = .5 + .5 * Math.Sin(now * 3 + j * 1.9 + id); Blob(f.X + Math.Cos(a) * r, .025, f.Z + Math.Sin(a) * r, (.03 + .03 * H(key, j + 98)) * k, Look.Mix(0x8a2a12, 0xffa63a, g), 2); } // embers
            }
            foreach (var c in b.Comets)
            {
                double k = Clamp(1 - c.T / c.Total), f = Clamp(1 - c.T / .55), pulse = .5 + .5 * Math.Sin(now * (8 + 16 * k)); Rim(c.X, c.Z, c.R, .13, 0xffd84a, now * .9); Rim(c.X, c.Z, c.R * (1 - .85 * k), .12 + .16 * k, 0xff9a3a, -now * 1.6);
                Fx?.Fan(c.X, c.Z, 0, 0, c.R * .98, Math.PI, Look.Mix(0xffc050, 0xff6a28, k), .16 + .42 * k * (.75 + .25 * pulse));
                for (int j = 0; j < 10; j++) // the outline of a star is drawn on the ground, side by side; a ring closes in as the comet nears
                {
                    double a = j * Tau / 10 + now * .5, e = a + Tau / 10, r0 = c.R * (j % 2 == 0 ? .93 : .42), r1 = c.R * (j % 2 == 0 ? .42 : .93), x0 = c.X + Math.Cos(a) * r0, z0 = c.Z + Math.Sin(a) * r0, dx = c.X + Math.Cos(e) * r1 - x0, dz = c.Z + Math.Sin(e) * r1 - z0, u = Clamp(k * 5 - j * .24); if (u < .02) continue;
                    if (Fx != null) Fx.Ray(x0, z0, x0 + dx * u, z0 + dz * u, .11, 0xffe07a, .75 + .25 * pulse); else { double l0 = Math.Sqrt(dx * dx + dz * dz) + 1e-6; Streak(x0 + dx * u / 2, .06, z0 + dz * u / 2, dx / l0, 0, dz / l0, l0 * u / 2, .05, 0xffe07a); }
                }
                if (c.T >= .55) continue; Fx?.Shine(c.X, c.Z, c.R * (1 + f), 0xffc060, .8 * f); double ux = c.X - (c.Src?.X ?? c.X), uz = c.Z - (c.Src?.Z ?? c.Z), l = Math.Sqrt(ux * ux + uz * uz) + 1e-6; ux /= l; uz /= l; double x = c.X - ux * 5 * (1 - f), y = 11 * (1 - f) + .3, z = c.Z - uz * 5 * (1 - f); Put("xstar", x, y, z, Facing(x, z), 0, now * 9, .55, 0xffe98a, true);
                foreach (var (len, wide, turn, rgb) in new[] { (4.6, .3, 0.0, 0xff9a3a), (3.7, .17, 2.1, 0xffc85a), (3.9, .15, 4.2, 0xff7a3a), (2.6, .24, 0.0, 0xfff4c0) }) // three tongues wound about each other, white hot at the head
                {
                    Func<double, (double x, double y, double z)> way = q => { double d = q * len, w = turn == 0 ? .06 * Math.Sin(now * 21 + q * 7) : .26 * (1 - .4 * q) * Math.Min(1, q * 5), a = turn + now * 14 - q * 5; return (x - ux * d * .45 + Math.Cos(a) * w, y + d, z - uz * d * .45 + Math.Sin(a) * w); };
                    if (Fx != null) { for (int j = 9; j >= 0; j--) { var at = way(j / 9.0); Fx.Via(at.x, at.y, at.z); } Fx.End(wide * 2.1, rgb, .95, true); } else Sketch.Cord(Light, way, 9, q => wide * Math.Pow(1 - q, .8) * (.75 + .25 * Math.Sin(q * 9 - now * 25)) + .004, rgb, 2, 6);
                }
                for (int j = 0; j < 8; j++) { double q = Frac(H(j) + now * 2.4), s = (H(j, 2) - .5) * 1.1 * q; Blob(x - ux * q * 2 + s, y + q * 4.6, z - uz * q * 2 + (H(j, 4) - .5) * 1.1 * q, .07 * (1 - q), 0xffe9a0, 2); }
            }
            foreach (var e in b.Past) // a pale dial where her shadow will thrust again, its hand running out
            {
                double r = e.U.Def.Stat("pastR") + .25, k = Clamp(e.W / Math.Max(.1, e.U.Def.Stat("pastT"))); Rim(e.X, e.Z, r, .13, 0x5fd8f8, now * .7); if (Fx != null) for (int j = 0; j < 12; j++) { double a = j * Tau / 12, c = Math.Cos(a), s = Math.Sin(a), r0 = r * (j % 3 == 0 ? .68 : .78); Fx.Ray(e.X + c * r0, e.Z + s * r0, e.X + c * r * .9, e.Z + s * r * .9, .07, 0xbfeeff, .9); }
                foreach (var (len, w, a) in new[] { (r * .7, .05, Tau * k), (r * .45, .07, Tau * k * .3) }) Streak(e.X + Math.Cos(a) * len / 2, .08, e.Z + Math.Sin(a) * len / 2, Math.Cos(a), 0, Math.Sin(a), len / 2, w, 0xffffff);
            }
            foreach (var q in b.Beds)
            {
                double k = Clamp(Math.Min(q.T / .4, (q.Total - q.T) / .6)); Put("xbed", q.X, 0, q.Z, q.X * 3, 0, 0, q.R * k, 1.5 * k, q.R * k); Rim(q.X, q.Z, q.R * k, .08, 0xc8f59a, now * .25);
                for (int j = 0; j < 7; j++) { double u = Frac(now * .4 + H(j)), a = H(j, 1) * Tau, r = q.R * Math.Sqrt(H(j, 2)); Blob(q.X + Math.Cos(a) * r, .2 + u * 1.3, q.Z + Math.Sin(a) * r, .055 * k * Math.Sin(u * Math.PI), 0xd8ffb0, 2); }
            }
            foreach (var w in b.Walls)
            {
                double k = Clamp(Math.Min((w.Total - w.T) / .25, w.T)); int j = 0; foreach (var (x, z) in w.B) { j++; Put("xiceblock", x, -.05 - (1 - k) * .3, z, Math.Atan2(x - w.CX, z - w.CZ), 0, 0, 1.05, Math.Max(.03, k) * (.9 + .25 * H(j, (int)w.CX + 50)), 1.05); }
            }
            foreach (var f in b.Floes)
            {
                double k = Clamp(Math.Min((f.Total - f.T) / .3, f.T * 2)), r = f.R * k; int id = (int)(f.X * 11 + f.Z * 7);
                if (!f.Broke) ThinIce(f, r, id); else Hole(f, r, id);
            }
            foreach (var w in b.Waves) // a crest that rolls down its strip, foam on its lip
            {
                double k = Clamp(w.T / .5), a = .7 + (1.25 * k - .25 * k * k) * (w.L - .7), rise = Math.Min(1, .35 + w.T * 5), fall = Clamp((.6 - w.T) / .22), h = 1.2 * rise * (.35 + .65 * fall);
                if (Fx != null) { double x = w.X + w.DX * a, z = w.Z + w.DZ * a; Fx.Surf(x, z, w.DX, w.DZ, w.W + .45, h, a, fall, w.T + w.X); while (w.Drawn < (int)(w.T * 24)) { w.Drawn++; if (fall > .2) Fx.Surge(x, z, w.DX, w.DZ, w.W, h); } }
            }
        }

        /* ---- lightning, light and bonds ---- */
        void Sky()
        {
            int flick = (int)(now * 22); foreach (var z in b.Zaps)
            {
                double k = 1 - z.T / .3, x = z.From.X, y = z.From.Y + Fighter.HeadH(z.From) * .8, q = z.From.Z; int j = 0; foreach (var f in z.Hit) { double y1 = f.Y + Fighter.HeadH(f) * .55; if (f.Y < 1) Fx?.Shine(f.X, f.Z, 1.9, 0xb8d8ff, .75 * k); if (Fx != null) Fx.Bolt(x, y, q, f.X, y1, f.Z, .075 * k + .02, 0x6fb4ff, Math.Min(1, k * 1.6), flick / 2 + j * 7, j == 0 ? 3 : 1); else for (int s = 0; s < 2; s++) Sketch.Bolt(Light, x, y, q, f.X, y1, f.Z, 6, s == 0 ? .28 : .5, (s == 0 ? .1 : .045) * k + .012, s == 0 ? 0xffffff : 0x9ccbff, flick / 2 + j * 7 + s * 31); Put("xstar", f.X, y1, f.Z, Facing(f.X, f.Z), 0, j, .32 * k, 0xe4f2ff, true); x = f.X; y = y1; q = f.Z; j++; }
            }
            foreach (var f in b.Fences)
            {
                if (f.A.Dead || f.B.Dead) continue; if (Fx != null) for (int s = 0; s < 2; s++) Fx.Bolt(f.A.X, f.A.Y + 1.15, f.A.Z, f.B.X, f.B.Y + 1.15, f.B.Z, s == 0 ? .05 : .025, 0x6fb0ff, s == 0 ? 1 : .7, flick / 2 + s * 17 + (int)(f.L * 10), s); else for (int s = 0; s < 3; s++) Sketch.Bolt(Light, f.A.X, f.A.Y + 1.15, f.A.Z, f.B.X, f.B.Y + 1.15, f.B.Z, 7, .22 + s * .09, s == 0 ? .055 : .03, s == 0 ? 0xffffff : 0x86bcff, flick + s * 17 + (int)(f.L * 10)); foreach (var u in new[] { f.A, f.B }) Put("xstar", u.X, u.Y + 1.15, u.Z, Facing(u.X, u.Z), 0, now * 8, .2, 0xcfe6ff, true);
            }
            foreach (var k in b.Links) // a crystal over the linked, a thread of light down to each; it flares as harm is shared
            {
                double x = 0, y = 0, z = 0; int n = 0; foreach (var u in k.M) if (!u.Dead && !u.Removed && u.Lnk == k) { x += u.X; z += u.Z; y = Math.Max(y, u.Y + Fighter.HeadH(u)); n++; } if (n == 0) continue; x /= n; z /= n; y += 1.35 + .08 * Math.Sin(now * 2.4); double hot = k.Fx > 0 ? 1 : 0, life = Clamp(k.T * 2);
                Put("xcrystal", x, y, z, now * 1.6, 0, 0, (.75 + .2 * hot) * life, hot > 0 ? 0xf0e0ff : 0xb07cff); int hue = 0; foreach (var u in k.M) if (!u.Dead && !u.Removed && u.Lnk == k) { Starlight(x, y - .1, z, u.X, u.Y + Fighter.HeadH(u) * .95, u.Z, .16, 1, life, Clamp(k.Fx / .35), Facets[hue % Facets.Length], hue * 5); hue++; } if (Fx != null) Sparkle(x, y + .05, z, Facing(x, z), (.34 + .05 * Math.Sin(now * 3.7) + .25 * hot) * life, 0xe2c8ff, life);
            }
            foreach (var q in b.Alarms) // an alarm clock over its victim, or left where he fell; it shakes harder as its time runs out
            {
                double k = 1 - q.T / q.Total, size = 1.15 + .15 * k; bool up = !q.V.Dead && !q.V.Removed; double x = up ? q.V.X : q.X, z = up ? q.V.Z : q.Z, y = up ? q.V.Y + Fighter.HeadH(q.V) + .67 : .32 * size + .06 * k * Math.Abs(Math.Sin(now * 26)); Put("xalarm", x, y, z, Facing(x, z), 0, Math.Sin(now * (18 + 40 * k)) * .17 * (.5 + k), size);
            }
            Battle.Constellation last = null; foreach (var u in b.Fighters)
            {
                if (u.Dead || u.Removed) continue;
                if (u.ThrP != null && !u.ThrP.Dead) // a thread of starlight to a friend
                {
                    var v = u.ThrP; Starlight(u.X, u.Y + 1.15, u.Z, v.X, v.Y + 1.15, v.Z, .3, 1, 1, 0, 0xffd978, 3); double l = Math.Sqrt((v.X - u.X) * (v.X - u.X) + (v.Z - u.Z) * (v.Z - u.Z)); int many = (int)(l / 2) + 1; for (int j = 0; j < many; j++) { double t = Frac(now * .35 + (double)j / many); Put("xstar", u.X + (v.X - u.X) * t, u.Y + 1.15 + (v.Y - u.Y) * t + .05 * Math.Sin(now * 6 + j), u.Z + (v.Z - u.Z) * t, Facing(u.X, u.Z), 0, now * 3 + j, .1 * Math.Sin(Math.PI * t), 0xfff2b0, true); }
                }
                if (u.CnstG != null && u.CnstT > 0 && u.CnstG != last) // the lines of a constellation
                {
                    last = u.CnstG; Fighter from = null; int j = 0; double whole = last.By.Def.Stat("cnst"); foreach (var v in Figure(last))
                    {
                        if (v.Dead || v.Removed || v.CnstT <= 0) continue; if (from != null) { bool back = Struck(v) > Struck(from); Fighter p = back ? v : from, q = back ? from : v; Starlight(p.X, StarAt(p), p.Z, q.X, StarAt(q), q.Z, .24, (whole - v.CnstT) * 2.4 - j * .35 + .2, Math.Min(Fading(u), Fading(v)), Struck(p), 0xa590ff, j * 7); j++; } from = v; // drawn star by star
                    }
                }
                if (u.GrabT > 0 && u.GrabBy != null && !u.GrabBy.Dead && !u.GrabBy.Removed) // a kraken's tentacle, coiled round his middle
                {
                    Coil(u, u.GrabBy, now);
                }
                if (u.BcV != null && !u.BcV.Dead && !u.BcV.Removed) // the boa's rings round his captive
                {
                    Constrict(u, u.BcV, now);
                }
                if (u.Arc != null && u.Arc.Resc && u.Arc.By != null && !u.Arc.By.Dead) // the winchman's chain
                {
                    var w = u.Arc.By; double hx = w.X + .34 * Math.Cos(w.Face), hz = w.Z - .34 * Math.Sin(w.Face), dx = u.X - hx, dy = u.Y - w.Y - .2, dz = u.Z - hz, l = Math.Sqrt(dx * dx + dy * dy + dz * dz) + 1e-6, l2 = Math.Max(.01, l - .22); int n = (int)Math.Min(36, Math.Ceiling(l2 / .155)); double one = l2 / n / .155;
                    for (int j = 0; j < n; j++) { double t = (j + .5) / n * l2 / l, slack = -.1 * Math.Sin(t * Math.PI); Fly("xlink", hx + dx * t, w.Y + 1.1 + dy * t + slack, hz + dz * t, dx, dy, dz, j % 2 == 0 ? .4 : .4 + Math.PI / 2, one); }
                    Fly("xcrook", u.X - dx / l * .08, w.Y + 1.1 + dy - dy / l * .08, u.Z - dz / l * .08, dx, dy, dz, 0, 1); // the hook has caught his belt
                }
            }
        }

        /* ---- signs on a fighter ---- */
        int dozing, dozed; // how many sleep now, and slept in the last picture: over a crowd fewer letters rise
        const double Stung = 4; // how long a wasp's mark lasts from the sting
        void Signs(Fighter u)
        {
            double own = Own(u) * 6, top = u.Y + Fighter.HeadH(u), head = top + .32, x = u.X, z = u.Z, yaw = Facing(x, z); double t = now + own;
            if (u.FrogT > 0) { Frog(u); return; }
            if (u.TortBy != null || u.Hidden) return;
            void Over(string piece, double size, int paint, double up = .1, double roll = 0) { Put(piece, x, head + up + .05 * Math.Sin(t * 3), z, yaw, 0, roll, size, paint, true); head += size * 1.6 + .05; }
            void Round(string piece, int n, double r, double y, double speed, double size, int paint) { for (int j = 0; j < n; j++) { double a = t * speed + j * Tau / n, px = x + Math.Cos(a) * r, pz = z + Math.Sin(a) * r; Put(piece, px, y + .05 * Math.Sin(t * 5 + j * 2), pz, Facing(px, pz), 0, t * 2 + j, size, paint, true); } }
            if (u.Team0 != null) Over("xheart", .24 * (1 + .12 * Math.Sin(now * 9)) * Clamp(u.CharmT / .4 + .2), 0xff6fb5); // charmed by a siren
            if (u.Def.Stats.ContainsKey("lull") && u.LulT > 0) { int n = Math.Min(4, (int)Math.Ceiling(u.LulT / u.Def.Stat("lull") * 4)); double c = Math.Cos(yaw), s = Math.Sin(yaw); for (int j = 0; j < n; j++) { double o = (j - (n - 1) / 2.0) * .42; Put("xnote", x + c * o, head + .3 + (j % 2) * .18 + .06 * Math.Sin(t * 5 + j), z - s * o, yaw, 0, .1 * Math.Sin(t * 4 + j), .32, j % 2 == 0 ? 0xffc93c : 0xb98ae6, true); } }
            if (b.Time - u.DieAt < 1.1) Die(x, head + .45 + Math.Max(0, .3 - (b.Time - u.DieAt)) * 1.5, z, yaw, u.DieFace);
            if (u.SleepT > 0) { dozing++; bool many = dozed > 5; for (int j = 0; j < (many ? 1 : 2); j++) { double k = Frac(now * .42 + j * .5 + own * .37); if (many && k > .62) continue; double end = many ? .62 : 1, s = (.1 + .08 * k) * Math.Min(Math.Min(1, k * 7), (end - k) * 6), c = Math.Cos(yaw), n = Math.Sin(yaw), o = .22 + k * .4 + .07 * Math.Sin(k * 8); if (s > .012) Zed(x + c * o, top + .15 + k * .7, z - n * o, yaw, s, .22 * Math.Sin(k * 7 + own)); } }
            if (u.MarkT > 0) // a wasp's mark: a pointer over him; a sight closes on him when he is stung, and stays as a thin ring
            {
                double fresh = Clamp((u.MarkT - Stung + .35) / .35), r = u.R + .12 + .6 * fresh * fresh, a = now * 1.3, thick = .42 + .58 * fresh; bool flat = Fx != null && u.Y < .3; if (flat) Fx.Glow(x, z, r, .045 + .05 * fresh, 0xffa028, thick);
                for (int j = 0; j < 4; j++) { double q = a + j * Tau / 4, c = Math.Cos(q), e = Math.Sin(q); if (flat) Fx.Ray(x + c * (r - .06), z + e * (r - .06), x + c * (r + .15 + .1 * fresh), z + e * (r + .15 + .1 * fresh), .05 + .04 * fresh, 0xffd24a, Math.Min(1, thick * 1.3)); else Sketch.Sickle(Light, x, u.Y + .07, z, r + .05, .1, q, 1, 7, 0xff9a10, 0xffe27a); }
                Put("xcrystal", x, head + .25 + .08 * Math.Sin(t * 6), z, t, Math.PI, 0, .3 * (1 + .35 * fresh), 0xffc21a, true); head += .5;
            }
            if (u.ConfT > 0) { double k = Clamp(u.ConfT / .3); for (int j = 0; j < 2; j++) { double px = x, pz = z, w = t, up = head; Sketch.Cord(Light, q => (px + Math.Cos(q * 11 + w * 5 + j * Math.PI) * (.05 + .33 * q) * k, up - .02 + (.5 * q + .03 * Math.Sin(w * 3)) * k, pz + Math.Sin(q * 11 + w * 5 + j * Math.PI) * (.05 + .33 * q) * k), 30, q => (.006 + .03 * q) * Math.Sqrt(Math.Max(0, Math.Min(1, (1 - q) * 3.2))), j == 0 ? 0xb27cf0 : 0xf0c8ff, 2, 5); } head += .6 * k; } // a whirl over his head, wide at the top
            if (u.Daze > 0) Round("xstar", 3, .42, top + .22, 5, .13, 0xffe066);
            if (u.Blind > 0) { double k = Clamp(u.Blind / .4); for (int j = 0; j < 3; j++) { double a = t * 3.2 + j * Tau / 3; Put("xfeather", x + Math.Cos(a) * .5, top - .02 + .1 * Math.Sin(t * 5 + j * 2), z + Math.Sin(a) * .5, -a, 1.15 + .2 * Math.Sin(t * 6 + j), .5 * Math.Sin(t * 4 + j), 1.2 * k, 0xffffff); } }
            if (u.DzT > 0) Round("xstar", 4, .5, top + .05, 3.4, .1, 0xfff2a0); // fairy dust
            if (u.DoomT > 0) { Skull(x, head + .16 + .05 * Math.Sin(t * 2.6), z, yaw, .17); for (int j = 0; j < 3; j++) { double a = t * 2.4 + j * Tau / 3; double px = x, pz = z, up = head; Sketch.Cord(Light, q => (px + Math.Cos(a - q * 1.5) * .36, up + .1 + .1 * Math.Sin(a * 2 - q) - .1 * q, pz + Math.Sin(a - q * 1.5) * .36), 10, q => .034 * Math.Sqrt(1 - q) * Math.Min(1, q * 7), 0x9a4ad0, 2, 5); } head += .5; } // he bears a death cap's poison
            if (u.SilT > 0) { Hush(x, head + .26 + .03 * Math.Sin(t * 3), z, yaw); head += .6; }
            if (u.StinkT > 0) for (int j = 0; j < 4; j++) { double a = t * .8 + j * Tau / 4; double px = x, pz = z, w = t, r = u.R * .8, y = u.Y, tall = Fighter.HeadH(u); Sketch.Cord(Light, q => (px + Math.Cos(a) * (r + .05 * Math.Sin(q * 9 - w * 6)), y + tall * (.35 + .1 * (j % 2)) + q * .75, pz + Math.Sin(a) * (r + .05 * Math.Cos(q * 9 - w * 6))), 10, q => .035 * Math.Sin(Math.PI * Math.Min(1, q + .08)), j % 2 == 0 ? 0xa5d43c : 0x7fae2a, 2, 4); } // a reek that curls off him
            if (u.RhT > 0) for (int j = 0; j < 5; j++) { double a = j * 2.4 + own, y = u.Y + .4 + (Fighter.HeadH(u) - .7) * H(j, 9); Blob(x + Math.Cos(a) * u.R * .85, y, z + Math.Sin(a) * u.R * .85, .055 + .02 * Math.Sin(t * 12 + j), 0xb8ff5a, 2); }
            for (int j = 0; j < Math.Min(5, u.HchN); j++) { double a = j * 2.4 + own + u.Face; Put("xburr", x + Math.Cos(a) * u.R * .85, u.Y + .5 + (Fighter.HeadH(u) - .8) * Frac(j * .43 + .2), z + Math.Sin(a) * u.R * .85, a, 0, 0, 1.1); }
            for (int j = 0; j < Math.Min(6, u.ShN); j++) { double a = u.Face + j * 2.4 + .5, y = u.Y + .5 + (Fighter.HeadH(u) - .9) * Frac(j * .43 + .3), r = u.R * .8; Fly("xneedle", x + Math.Sin(a) * r, y, z + Math.Cos(a) * r, -Math.Sin(a), -.25, -Math.Cos(a), 0, .9, 0xb67cff); }
            for (int j = 0; j < Math.Min(7, u.gN); j++) { double a = u.Face + j * 2.4, s = .32 + .05 * u.gN; Put("xcrystal", x + Math.Sin(a) * u.R * .5, u.Y + Fighter.HeadH(u) * (.62 + .1 * (j % 3)), z + Math.Cos(a) * u.R * .5, a, .7, 0, s, j % 2 == 0 ? Violet : 0xe0a8ff); } // what a druse has grown
            if (u.WardHp > 0 && u.WardMax > 0) { double k = u.WardHp / u.WardMax, r = u.R + .45; double h = u.Y + Fighter.HeadH(u) * .5; double tall = Fighter.HeadH(u) * .56 + .12, breath = 1 + .015 * Math.Sin(t * 3); if (Fx != null) Fx.Bubble(x, h + .04, z, (r + .1) * breath, tall * breath, 0x7f98ff, .45 + .55 * k); else Sketch.Hoop(Light, x, h, z, r, .012 + .016 * k, 0xcdd6ff, 24, 2, .1, t * 1.4); Round("xstar", Math.Max(1, (int)Math.Ceiling(k * 5)), r, h, 1.4, .12, 0xffe9a0); } // a star shield
            if (u.GumT > 0 && Fx != null) { double top_ = Fighter.HeadH(u), r = u.R * 1.1 + top_ * .36, w = .04 * Math.Sin(t * 5); Fx.Bubble(x, u.Y + top_ * .5, z, r * (1 + w), r * (1 - w), 0xff4fa4, 1); } // of gum: up he goes in it
            if (u.CnstT > 0) { double life = Fading(u), beat = 1 + .1 * Math.Sin(t * 3.1) + .5 * Struck(u); Put("xstar", x, StarAt(u), z, yaw, 0, .25 * Math.Sin(t * 1.1), .17 * beat * life, 0xffe68a, true); Sparkle(x, StarAt(u), z, yaw, (.36 + .05 * Math.Sin(t * 4.3)) * beat * life, 0xc9baff, life); } // his star in a constellation
            if (u.Def.Stats.ContainsKey("orbitDmg")) { double far = u.Def.Stat("orbitR"), a = u.OrbA; Put("xmoon", x + Math.Sin(a) * far, u.Y + 1.3, z + Math.Cos(a) * far, now, .2, 0, 1.45); if (Fx != null) { for (int j = 12; j >= 0; j--) { double q = a - j * .11; Fx.Via(x + Math.Sin(q) * far, u.Y + 1.3, z + Math.Cos(q) * far); } Fx.End(.42, 0xfff0b8, .85, true); } else for (int j = 1; j < 7; j++) { double q = a - j * .14; Blob(x + Math.Sin(q) * far, u.Y + 1.3, z + Math.Cos(q) * far, .1 * (1 - j / 7.0), 0xfff6cf, 2); } } // a moon-keeper's little moon
            bool low = Fx != null && u.Y < .3; if (low && u.BurnT > 0 && !u.Dead) Fx.Shine(x, z, u.R * 1.6 + 1 + .1 * Math.Sin(now * 13 + own), 0xff9a3a, .5 * Clamp(u.BurnT * 3)); if (u.MoonT > 0) { if (low) Fx.Glow(x, z, u.R + .42, .13, 0x90a8ff, .9, 3, now * 1.3 + own); else for (int j = 0; j < 3; j++) Sketch.Sickle(Light, x, u.Y + .05, z, u.R + .45, .15, now * 1.3 + own + j * Tau / 3, 1.75, 10, 0x7090ff, 0xffffff); for (int j = 0; j < 5; j++) { double k = Frac(now * .5 + H(j) + own), a = j * 2.4 + own; Blob(x + Math.Cos(a) * (u.R + .3), u.Y + k * Fighter.HeadH(u), z + Math.Sin(a) * (u.R + .3), .05 * Math.Sin(k * Math.PI), 0xeef2ff, 2); } }
            if (u.LagT > 0) // his time runs slow: a dial round his feet and two hands turning back on it
            {
                double r = u.R + .45, clear = Math.Min(1, u.LagT * 4); foreach (var d in dials) clear *= 1 - d.clear * (1 - Clamp((Math.Sqrt((x - d.x) * (x - d.x) + (z - d.z) * (z - d.z)) / (r + d.r) - .6) / .35)); dials.Add((x, z, r, clear)); // in a throng one dial does for those standing on it, the rest keep their hands
                if (clear > .04)
                {
                    if (low) Fx.Glow(x, z, r + .1, .07, 0xf0b040, .9 * clear);
                    for (int j = 0; j < 12; j++) { double d = j * Tau / 12, w = j % 3 == 0 ? .15 : .09; if (low) { double c = Math.Cos(d), e = Math.Sin(d), r0 = r - (j % 3 == 0 ? .2 : .08); Fx.Ray(x + c * r0, z + e * r0, x + c * (r + .06), z + e * (r + .06), .045, 0xf0b040, .9 * clear); } else if (clear > .5) Sketch.Arc(Light, x, u.Y + .05, z, r - (j % 3 == 0 ? .16 : .07), r + .06, d - w / 2 / r, w / r, 1, 0xd89a2a, 2); }
                }
                double a = -now * .7; foreach (var (l, q) in new[] { (r * .85, a), (r * .55, a * 3) }) Streak(x + Math.Cos(q) * l / 2, u.Y + .07, z + Math.Sin(q) * l / 2, Math.Cos(q), 0, Math.Sin(q), l / 2, .04, 0xffe2a0);
            }
            if (u.BribeT > 0) Coins(u);
            if (u.Rooted) Put("xroots", x, u.Y, z, own, 0, 0, u.R + .55);
        }
        /// <summary>A die turned to the eye with the face that was rolled.</summary>
        void Die(double x, double y, double z, double yaw, int face)
        {
            const double a = .4; double c = Math.Cos(yaw), s = Math.Sin(yaw); Light.Box(x, y, z, a, a, a, face == 6 ? 0xffd23a : face == 1 ? 0xb8b0a8 : 0xffffff, yaw); int pip = face == 6 ? 0x7a2a10 : 0x1a1a1a;
            void Dot(double px, double py) => Effects.Ball(Light, x + c * px * .11 + s * a * .5, y + py * .11, z - s * px * .11 + c * a * .5, .042, pip, 0); if (face % 2 == 1) Dot(0, 0); if (face > 1) { Dot(-1, 1); Dot(1, -1); } if (face > 3) { Dot(1, 1); Dot(-1, -1); } if (face == 6) { Dot(-1, 0); Dot(1, 0); }
        }
        /// <summary>The letter Z, turned to the eye.</summary>
        /// <summary>A plump letter with a dark rim, seen the right way round, rocking a little.</summary>
        void Zed(double x, double y, double z, double yaw, double s, double roll)
        {
            double c = Math.Cos(yaw), n = Math.Sin(yaw), cr = Math.Cos(roll), sr = Math.Sin(roll);
            for (int rim = 1; rim >= 0; rim--)
            {
                double g = rim * .24, front = rim == 1 ? 0 : .012; int rgb = rim == 1 ? 0x4b3f9a : 0xf2ecff;
                int V(double u, double v) { u = -u; double a = (u * cr - v * sr) * s, b = (u * sr + v * cr) * s; return Light.Vertex(x + c * a + n * front, y + b, z - n * a + c * front, n, 0, c, rgb, 1, 2); }
                void Four(double u0, double v0, double u1, double v1, double u2, double v2, double u3, double v3) { int a = V(u0, v0), b = V(u1, v1), d = V(u2, v2), e = V(u3, v3); Light.Tri(a, b, d); Light.Tri(a, d, e); }
                Four(-1 - g, 1.1 + g, 1 + g, 1.1 + g, 1 + g, .5 - g, -1 - g, .5 - g); Four(-1 - g, -.5 + g, 1 + g, -.5 + g, 1 + g, -1.1 - g, -1 - g, -1.1 - g); Four(.2 - g * 1.2, .6, 1 + g, .6, -.2 + g * 1.2, -.6, -1 - g, -.6);
            }
        }
    }
}
