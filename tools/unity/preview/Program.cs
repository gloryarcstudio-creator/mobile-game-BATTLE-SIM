// preview <out.json> <seconds> <fps> <seed> <blue type:count,...> <red type:count,...>   a battle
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
    static void Main(string[] a)
    {
        var data = GameData.FromJson(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/game-data.json")));
        var models = new Dictionary<string, ModelData>();
        ModelData Of(string t) => models.TryGetValue(t, out var m) ? m : models[t] = ModelData.Read(File.ReadAllBytes(Path.Combine(Environment.GetEnvironmentVariable("MODELS") ?? Path.Combine(Root, "Resources/BattleSim/models"), t + ".bytes")));
        if (a[1] == "stages") { File.WriteAllText(a[0], Stages(data, Of, a[2].Split(','))); return; }
        double secs = double.Parse(a[1], CultureInfo.InvariantCulture); int fps = int.Parse(a[2]); var b = new Battle(data, uint.Parse(a[3]));
        for (int t = 0; t < 2; t++) foreach (var g in a[4 + t].Split(','))
        {
            var q = g.Split(':'); int n = q.Length > 1 ? int.Parse(q[1]) : 1; double z0 = q.Length > 2 ? double.Parse(q[2], CultureInfo.InvariantCulture) : 5; var d = data.Unit(q[0]); double sp = d.Radius * 2 + .55; int wide = Math.Min(n, 9);
            for (int i = 0; i < n; i++) b.Add(new Placement(q[0], t, (i % wide - (Math.Min(wide, n) - 1) / 2.0) * sp, (t == 0 ? 1 : -1) * (z0 + i / wide * sp)));
        }
        var mo = new Dictionary<Fighter, FighterMotion>(); var sb = new StringBuilder("{\"fps\":" + fps + ",\"frames\":["); double acc = 0; int seed = 0; double over = 0;
        for (int fr = 0; fr < secs * fps; fr++)
        {
            for (acc += 1.0 / fps; acc >= Battle.Step; acc -= Battle.Step) if (b.Time < .1 || !b.Over) b.Tick(); if (b.Time > .1 && b.Over) over += 1.0 / fps;
            int won = over > .3 ? (b.Alive(0).Count > 0 ? 0 : 1) : -1;
            sb.Append(fr > 0 ? ",{\"u\":[" : "{\"u\":["); bool first = true;
            foreach (var f in b.Fighters)
            {
                if (f.Removed) continue; if (!mo.TryGetValue(f, out var m)) mo[f] = m = new FighterMotion(Of(f.Def.Id), f.Def.Id, seed++);
                m.Step(f, 1.0 / fps, won == f.Team); if (f.Under || f.Hidden) continue;
                sb.Append(first ? "" : ",").Append(One(models.First(x => x.Value == m.Model).Key, f.Team, f.X, f.Y, f.Z, f.Face, m, f.Dead)); first = false;
            }
            sb.Append("],\"a\":[").Append(string.Join(",", b.Arrows.Select(p => { string At(double t) => N(p.SX + (p.TX - p.SX) * t) + "," + N(p.SY * (1 - t) + p.Peak * 4 * t * (1 - t)) + "," + N(p.SZ + (p.TZ - p.SZ) * t); return "[" + At(p.Progress) + "," + At(Math.Min(1.02, p.Progress + .02)) + "]"; }))).Append("]}");
        }
        File.WriteAllText(a[0], sb.Append("]}").ToString()); Console.WriteLine($"{b.Fighters.Count} fighters, {b.Time:0.0} s of battle, {(b.Over ? "over" : "going on")}");
    }
}
