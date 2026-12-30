// preview <out.json> <seconds> <fps> <seed> <blue type:count,...> <red type:count,...>   a battle
// preview <out.json> scene <field> [look]   the field's scenery (FIELD=<field> before a battle fights it there)
// preview <out.json> stages <type,type,...>   one frame: each type in a row, standing, walking, drawing back, striking, just after, fallen
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using BattleSim.Core;

static class Preview
{
    static readonly string Root = Environment.GetEnvironmentVariable("BATTLESIM") ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../unity/Assets/BattleSim"));
    static string N(double v) => Math.Round(v, 4).ToString(CultureInfo.InvariantCulture);
    static string One(string type, int team, double x, double y, double z, double face, FighterMotion m, bool dead) => "[\"" + type + "\"," + team + "," + N(x) + "," + N(y) + "," + N(z) + "," + N(face) + "," + N(m.Hit) + "," + (dead ? 1 : 0) + ",["
        + string.Join(",", m.Bones.Select(p => string.Join(",", new[] { p.X, p.Y, p.Z, p.RX, p.RY, p.RZ, p.Off ? 0 : p.SX, p.Off ? 0 : p.SY, p.Off ? 0 : p.SZ }.Select(v => N(v))))) + "]]";
    static readonly double Turned = double.Parse(Environment.GetEnvironmentVariable("FACE") ?? "0.6", CultureInfo.InvariantCulture);
    static string Stages(GameData data, Func<string, ModelData> of, string[] types)
    {
        var all = new List<string>(); int row = 0;
        foreach (var t in types)
        {
            var got = new string[6]; double gap = 2.3, z = row++ * 3.2; void Take(int i, Fighter f, FighterMotion m) { got[i] = One(t, 0, i * gap, f.Dead ? 0 : f.Y, z, Turned, m, f.Dead); }
            var b = new Battle(data, 5); b.Add(new Placement(t, 0, 0, 3.4)); b.Add(new Placement("shield", 1, 0, -3.4)); b.Add(new Placement("brawler", 1, 2, -6)); b.Add(new Placement("brawler", 0, 1.6, 4.5));
            Fighter me = null; FighterMotion mo = null; double dt = 1.0 / 30, last = 0; int after = -1, blows = 0; var before = new Queue<string>();
            for (int fr = 0; fr < 900 && got[5] == null; fr++)
            {
                b.Tick(); if (me == null) { me = b.Fighters.First(f => f.Team == 0); b.Fighters.Last(f => f.Team == 0).Hp *= .4; mo = new FighterMotion(of(t), t, 1); } if (Battle.Step < dt * .75) b.Tick();
                if (got[4] != null && !me.Dead) me.Hurt(1e6, 0, 1, 1, 0, false, null);
                mo.Step(me, dt, false); if (fr == 1) Take(0, me, mo); if (fr == 17) Take(1, me, mo);
                string now = One(t, 0, 2 * gap, me.Y, z, Turned, mo, false); before.Enqueue(now); if (before.Count > 3) before.Dequeue();
                if (me.Attacking > last + .05 && ++blows == (int.TryParse(Environment.GetEnvironmentVariable("BLOW"), out int bl) ? bl : 2)) { got[2] = before.Peek(); after = 0; } last = me.Attacking;
                if (got[4] == null) foreach (var o in b.Fighters) if (!o.Dead) { o.Hp = Math.Max(o.Hp, o.MaxHp * .5); } // nobody falls before he is seen
                if (after >= 0 && !me.Dead) { if (++after == 4) Take(3, me, mo); if (after == 10) Take(4, me, mo); }
                if (me.Dead || fr > 700 && got[4] == null) { var q = mo; for (int i = 0; i < 40; i++) q.Step(me, dt, false); Take(5, me, q); }
            }
            Console.WriteLine(t + ": " + string.Concat(got.Select(g => g == null ? "-" : "+"))); all.AddRange(got.Where(g => g != null));
        }
        return "{\"fps\":1,\"frames\":[{\"u\":[" + string.Join(",", all) + "],\"a\":[]}]}";
    }
    static string Bytes(Array v) { var b = new byte[Buffer.ByteLength(v)]; Buffer.BlockCopy(v, 0, b, 0, b.Length); return Convert.ToBase64String(b); }
    static string Packed(Shape q) => $"{{\"p\":\"{Bytes(q.Pos.ToArray())}\",\"n\":\"{Bytes(q.Normal.ToArray())}\",\"c\":\"{Bytes(q.Colour.ToArray())}\",\"k\":\"{Bytes(q.Kind.ToArray())}\",\"i\":\"{Bytes(q.Index.ToArray())}\"}}";
    static string Place(double x, double y, double z, double yaw, double tilt, double roll, double sx, double sy, double sz) => "[" + string.Join(",", new[] { x, y, z, yaw, tilt, roll, sx, sy, sz }.Select(N)) + "]";
    static PropData Pieces(string id) => PropData.Read(File.ReadAllBytes(Path.Combine(Environment.GetEnvironmentVariable("PROPS") ?? Path.Combine(Root, "Resources/BattleSim/props"), id + ".bytes")));
    static Fixtures Things(Field f, Look look, Scenery s) => new Fixtures(f, look, Pieces("fixtures"), s.GroundAt);
    static readonly System.Diagnostics.Stopwatch posing = new System.Diagnostics.Stopwatch();
    static readonly Dictionary<string, double> events = new Dictionary<string, double>();
    static Dictionary<Shape, int> meshes = new Dictionary<Shape, int>();
    /// <summary>The field's things that stand still, and the meshes of those that move.</summary>
    static string Still(Fixtures x) { foreach (var p in x.Parts) if (!meshes.ContainsKey(p.Shape)) meshes[p.Shape] = meshes.Count; return $",\"fixed\":{Packed(x.Stand)},\"flat\":{Packed(x.Flat)},\"pools\":[{string.Join(",", x.Pools.Select(p => $"[{Packed(p.shape)},{p.rgb},{(p.molten ? 1 : 0)}]"))}],\"parts\":[{string.Join(",", meshes.OrderBy(q => q.Value).Select(q => Packed(q.Key)))}]"; }
    static string Moving(Fixtures x) => ",\"level\":{" + string.Join(",", x.Level.Select(q => "\"" + q.Key + "\":" + N(q.Value))) + "}" + $",\"air\":{Packed(x.Air)},\"m\":[{string.Join(",", x.Parts.Select(p => $"[{meshes[p.Shape]},{(p.Shown ? 1 : 0)},{p.Tint},{(p.On == null ? -1 : x.Parts.IndexOf(p.On))},{(p.Casts ? 1 : 0)},{Place(p.X, p.Y, p.Z, p.Yaw, p.Tilt, p.Roll, p.SX, p.SY, p.SZ)}]"))}]";
    static void Main(string[] a)
    {
        var data = GameData.FromJson(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/game-data.json")));
        var models = new Dictionary<string, ModelData>();
        ModelData Of(string t) => models.TryGetValue(t, out var m) ? m : models[t] = ModelData.Read(File.ReadAllBytes(Path.Combine(Environment.GetEnvironmentVariable("MODELS") ?? Path.Combine(Root, "Resources/BattleSim/models"), t + ".bytes")));
        if (a[1] == "stages") { File.WriteAllText(a[0], Stages(data, Of, a[2].Split(','))); return; }
        var fields = Field.FromJson(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/maps.json")));
        if (a[1] == "scene")
        {
            var f = fields[a[2]]; string id = a.Length > 3 ? a[3] : f.Theme; var look = Look.ReadAll(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/themes.json")))[id]; Battle.Map = f;
            var watch = System.Diagnostics.Stopwatch.StartNew(); var s = new Scenery(f, look, PropData.Read(File.ReadAllBytes(Path.Combine(Environment.GetEnvironmentVariable("PROPS") ?? Path.Combine(Root, "Resources/BattleSim/props"), id + ".bytes")))); long ms = watch.ElapsedMilliseconds; var x = Things(f, look, s); long ms2 = watch.ElapsedMilliseconds - ms;
            File.WriteAllText(a[0], $"{{\"look\":{{\"skyTop\":{look.SkyTop},\"skyBot\":{look.SkyBot},\"water\":{look.Water},\"grass\":{look.Grass},\"haze\":[{look.Haze(f).rgb},{N(look.Haze(f).near)},{N(look.Haze(f).far)}]}},\"isles\":[{string.Join(",", f.Circles.Select(c => $"[{N(c.X)},{N(c.Z)},{N(c.R * Scenery.Foot)}]"))}],\"ground\":{Packed(s.Ground)},\"cover\":{Packed(s.Cover)},\"stand\":{Packed(s.Stand)},\"far\":{Packed(s.Far)},\"clouds\":{Packed(s.Clouds)},\"dome\":{Packed(s.Dome)}{Still(x)}}}");
            Console.WriteLine($"{a[2]} {id}: ground {s.Ground.Triangles}, cover {s.Cover.Triangles}, stand {s.Stand.Triangles} ({s.Trees} trees), far {s.Far.Triangles}, clouds {s.Clouds.Triangles} triangles, {ms} ms; things {x.Stand.Triangles} + {x.Flat.Triangles}, {x.Parts.Count} moving, {x.Pools.Count} pools, {ms2} ms"); return;
        }
        if (Environment.GetEnvironmentVariable("FIELD") is string on) Battle.Map = fields[on];
        double secs = double.Parse(a[1], CultureInfo.InvariantCulture); int fps = int.Parse(a[2]); var b = new Battle(data, uint.Parse(a[3]));
        for (int t = 0; t < 2; t++) foreach (var g in a[4 + t].Split(','))
        {
            var q = g.Split(':'); int n = q.Length > 1 ? int.Parse(q[1]) : 1; double z0 = q.Length > 2 ? double.Parse(q[2], CultureInfo.InvariantCulture) : 5; var d = data.Unit(q[0]); double sp = d.Radius * 2 + .55; int wide = Math.Min(n, 9);
            for (int i = 0; i < n; i++) b.Add(new Placement(q[0], t, (i % wide - (Math.Min(wide, n) - 1) / 2.0) * sp, (t == 0 ? 1 : -1) * (z0 + i / wide * sp)));
        }
        var mo = new Dictionary<Fighter, FighterMotion>(); var sb = new StringBuilder("{\"fps\":" + fps + ",\"frames\":["); double acc = 0; int seed = 0; double over = 0; var fx = new Effects(); if (Environment.GetEnvironmentVariable("LOOK") is string lk) { var g = Look.ReadAll(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/themes.json")))[lk]; fx.Dust = Effects.DustOf(g); } double shake = 0; Fixtures things = null; if (Environment.GetEnvironmentVariable("FIELD") is string fo) { var f = fields[fo]; string id = Environment.GetEnvironmentVariable("LOOK") ?? f.Theme; var look = Look.ReadAll(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/themes.json")))[id]; things = Things(f, look, new Scenery(f, look, Pieces(id))); things.Fx = fx; Still(things); } var eye = new double[4]; var eyes = new List<string>(); // eyes: the game's own camera (Runtime/CameraRig.cs), ASPECT: width over height
        double aspect = double.Parse(Environment.GetEnvironmentVariable("ASPECT") ?? "2", CultureInfo.InvariantCulture); bool tall = aspect < 1;
        for (int fr = 0; fr < secs * fps; fr++)
        {
            for (acc += 1.0 / fps; acc >= Battle.Step; acc -= Battle.Step) if (b.Time < .1 || !b.Over) b.Tick(); if (b.Time > .1 && b.Over) over += 1.0 / fps;
            int won = over > .3 ? (b.Alive(0).Count > 0 ? 0 : 1) : -1;
            {
                bool done = over > .5; var pts = new List<(double x, double y, double z)>(); foreach (var u in b.Fighters) if (!u.Dead && !u.Removed && u.Y > -1) { double r = u.Def.Radius + .7, y = Math.Min(u.Y, 4); pts.Add((u.X - r, 0, u.Z)); pts.Add((u.X + r, y + 1.9, u.Z)); pts.Add((u.X, 0, u.Z + r)); }
                if (pts.Count == 0) { pts.Add((-4, 0, -4)); pts.Add((4, 1.7, 4)); }
                double pitch = done ? tall ? 34 : 27 : tall ? 46 : 36, fov = tall ? 50 : 40; var (x, y1, z) = Framing.Fit(pts, pitch, fov, aspect, .9, done ? .35 : .8, .74, done ? 9 : 13); double k = fr == 0 ? 1 : 1 - Math.Exp(-(done ? 1.1 : 1.7) / fps);
                var want = new[] { x, y1, z, pitch }; for (int i = 0; i < 4; i++) eye[i] += (want[i] - eye[i]) * k; double q = eye[3] * Math.PI / 180;
                eyes.Add($"{{\"at\":[{N(eye[0])},{N(eye[1])},{N(eye[2])}],\"to\":[{N(eye[0])},{N(eye[1] - Math.Sin(q) * 10)},{N(eye[2] - Math.Cos(q) * 10)}],\"fov\":{fov}}}");
            }
            sb.Append(fr > 0 ? ",{\"u\":[" : "{\"u\":["); bool first = true;
            foreach (var f in b.Fighters)
            {
                if (f.Removed) continue; if (!mo.TryGetValue(f, out var m)) mo[f] = m = new FighterMotion(Of(f.Def.Id), f.Def.Id, seed++);
                m.Step(f, 1.0 / fps, won == f.Team); if (f.Under || f.Hidden) continue;
                sb.Append(first ? "" : ",").Append(One(models.First(x => x.Value == m.Model).Key, f.Team, f.X, f.Y, f.Z, f.Face, m, f.Dead)); first = false;
            }
            fx.Step(b, 1.0 / fps); if (Environment.GetEnvironmentVariable("EVENTS") != null) { var ev = new[] { ("dragon", b.DragonFireAt), ("lightning", b.LightningLast.at), ("quake", b.QuakeAt), ("gun", b.Cannons.Any() ? b.Cannons.Max(q => q.fired) : -9), ("tower", b.FieldTowers.Any() ? b.FieldTowers.Max(q => q.at) : -9), ("kegs", b.KegStacks.Count(q => q.gone)), ("stars", b.StarsFalling.Count()) }; foreach (var (n, v) in ev) { if (events.TryGetValue(n, out var old) && old != v) Console.Write($"{n} {fr}; "); events[n] = v; } }
            posing.Start(); things?.Pose(fr < 2 && Environment.GetEnvironmentVariable("PLACING") != null ? null : b, 20 + (double)fr / fps, 1.0 / fps); posing.Stop(); fx.Draw(eye[0], eye[1], eye[2]); sb.Append($"],\"j\":{N(fx.Jolt)},\"f\":{Packed(fx.Shape)}{(things == null ? "" : Moving(things))},\"a\":[").Append(string.Join(",", b.Arrows.Select(p => { string At(double t) => N(p.SX + (p.TX - p.SX) * t) + "," + N(p.SY * (1 - t) + p.Peak * 4 * t * (1 - t)) + "," + N(p.SZ + (p.TZ - p.SZ) * t); return "[" + At(p.Progress) + "," + At(Math.Min(1.02, p.Progress + .02)) + "]"; }))).Append("]}");
        }
        File.WriteAllText(a[0], sb.Append("],\"path\":[").Append(string.Join(",", eyes)).Append("]}").ToString()); Console.WriteLine($"{b.Fighters.Count} fighters, {b.Time:0.0} s of battle, {(b.Over ? "over" : "going on")}; the field's things {posing.Elapsed.TotalMilliseconds / Math.Max(1, secs * fps):0.00} ms a frame");
    }
}
