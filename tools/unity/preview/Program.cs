// preview <out.json> <seconds> <fps> <seed> <blue type:count,...> <red type:count,...>   a battle (SOUND=<out.wav>: and what is heard of it)
// preview <out.json> scene <field> [look]   the field's scenery (FIELD=<field> before a battle fights it there)
// preview <out.json> standing [type,type,...]  each type alone, standing at ease: for export-portraits.js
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
    static string One(string type, int team, double x, double y, double z, double face, FighterMotion m, bool dead, Kin kin = null, string coat = null) => "[\"" + type + "\"," + team + "," + N(x) + "," + N(y) + "," + N(z) + "," + N(face) + "," + N(m.Flash) + "," + (dead ? 1 : 0) + ",["
        + string.Join(",", m.Bones.Select(p => string.Join(",", new[] { p.X, p.Y, p.Z, p.RX, p.RY, p.RZ, p.Off ? 0 : p.SX, p.Off ? 0 : p.SY, p.Off ? 0 : p.SZ }.Select(v => N(v))))) + "]" + (kin == null ? "" : ",[" + string.Join(",", kin.Skin.Concat(kin.Hair).Append(kin.Tall).Append(kin.Broad).Select(v => N(v))) + "]") + (coat == null ? "" : ",[" + coat + "]") + "]";
    static void Onto(Shape to, Shape s) { int from = to.Count; to.Pos.AddRange(s.Pos); to.Normal.AddRange(s.Normal); to.Colour.AddRange(s.Colour); to.Kind.AddRange(s.Kind); to.Index.AddRange(s.Index.Select(i => i + from)); }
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
    static Shape Both(Shape a, Shape b) { if (b == null) return a; int at = a.Count; a.Pos.AddRange(b.Pos); a.Normal.AddRange(b.Normal); a.Colour.AddRange(b.Colour); a.Kind.AddRange(b.Kind); foreach (int i in b.Index) a.Index.Add(at + i); return a; }
    static string Packed(Shape q) => $"{{\"p\":\"{Bytes(q.Pos.ToArray())}\",\"n\":\"{Bytes(q.Normal.ToArray())}\",\"c\":\"{Bytes(q.Colour.ToArray())}\",\"k\":\"{Bytes(q.Kind.ToArray())}\",\"i\":\"{Bytes(q.Index.ToArray())}\"}}";
    static string Place(double x, double y, double z, double yaw, double tilt, double roll, double sx, double sy, double sz) => "[" + string.Join(",", new[] { x, y, z, yaw, tilt, roll, sx, sy, sz }.Select(N)) + "]";
    static PropData Pieces(string id) => PropData.Read(File.ReadAllBytes(Path.Combine(Environment.GetEnvironmentVariable("PROPS") ?? Path.Combine(Root, "Resources/BattleSim/props"), id + ".bytes")));
    static Fixtures Things(Field f, Look look, Scenery s) => new Fixtures(f, look, Pieces("fixtures"), s.GroundAt);
    /// <summary>What fighters have thrown, planted and conjured just now, by name, and where: to find the frames worth a look (SEEN=1 prints the middle of each one's first showing).</summary>
    static IEnumerable<(string, double, double)> Sights(Battle b)
    {
        foreach (var p in b.Arrows) { double k = p.Progress; yield return (p.Kind == "ice" && p.Source.Def.Id == "shrinker" ? "spark" : p.Kind, p.SX + (p.TX - p.SX) * k, p.SZ + (p.TZ - p.SZ) * k); }
        foreach (var q in b.Bolts) yield return ("bolt", q.X, q.Z); foreach (var q in b.Shots) yield return ("shot", q.X, q.Z); foreach (var q in b.Hooks) yield return ("hook", q.X, q.Z); foreach (var q in b.Falcons) yield return ("falcon", q.X0 + (q.Target.X - q.X0) * q.Progress, q.Z0 + (q.Target.Z - q.Z0) * q.Progress);
        foreach (var q in b.Planes) yield return ("plane", q.X, q.Z); foreach (var q in b.Gums) yield return ("gum", q.X, q.Z); foreach (var q in b.Candies) yield return ("candy", q.X, q.Z); foreach (var q in b.Rolls) yield return ("roll", q.X, q.Z); foreach (var q in b.Traps) yield return ("trapset", q.X, q.Z); foreach (var q in b.Swarms) yield return ("swarm", q.X, q.Z); foreach (var q in b.Clouds) yield return ("cloud", q.X, q.Z);
        foreach (var q in b.Flames) yield return ("flames", q.X, q.Z); foreach (var q in b.Comets) if (q.T < .4) yield return ("comet", q.X, q.Z); foreach (var q in b.Past) yield return ("past", q.X, q.Z); foreach (var q in b.Beds) yield return ("bed", q.X, q.Z); foreach (var q in b.Walls) yield return ("wall", q.CX, q.CZ); foreach (var q in b.Floes) yield return (q.Broke ? "broken" : "thin", q.X, q.Z); foreach (var q in b.Waves) yield return ("wave", q.X + q.DX * 2, q.Z + q.DZ * 2);
        foreach (var q in b.Zaps) yield return ("zap", q.Hit[0].X, q.Hit[0].Z); foreach (var q in b.Fences) yield return ("fence", (q.A.X + q.B.X) / 2, (q.A.Z + q.B.Z) / 2); foreach (var q in b.Links) yield return ("link", q.M[0].X, q.M[0].Z);
        foreach (var u in b.Fighters) if (!u.Dead) foreach (var (n, on) in new[] { ("thread", u.ThrP != null), ("grab", u.GrabT > 0), ("boa", u.BcV != null), ("chain", u.Arc != null && u.Arc.Resc), ("frog", u.FrogT > 0), ("heart", u.Team0 != null), ("tune", u.Def.Id == "harpist" && u.LulT > 1), ("die", b.Time - u.DieAt < 1), ("sleep", u.SleepT > 0), ("mark", u.MarkT > 0), ("conf", u.ConfT > 0), ("daze", u.Daze > 0), ("blind", u.Blind > 0), ("dust", u.DzT > 0), ("doom", u.DoomT > 0), ("hush", u.SilT > 0), ("stink", u.StinkT > 0), ("rash", u.RhT > 0), ("burr", u.HchN > 1), ("stuck", u.ShN > 1), ("grown", u.gN > 2), ("ward", u.WardHp > 0), ("cnst", u.CnstT > 0), ("orbit", u.Def.Id == "luna"), ("moon", u.MoonT > 0), ("lag", u.LagT > 0), ("rooted", u.Rooted), ("alarm", u.AlarmA != null), ("net!", u.Net > .5), ("bubble", u.GumT > 0) }) if (on) yield return (n, u.X, u.Z);
    }
    static readonly Dictionary<string, List<(int, double, double)>> sights = new Dictionary<string, List<(int, double, double)>>();
    static readonly System.Diagnostics.Stopwatch posing = new System.Diagnostics.Stopwatch();
    static readonly Dictionary<string, double> events = new Dictionary<string, double>();
    static Dictionary<Shape, int> meshes = new Dictionary<Shape, int>();
    /// <summary>The field's things that stand still, and the meshes of those that move.</summary>
    static string Still(Fixtures x) { foreach (var p in x.Parts) if (!meshes.ContainsKey(p.Shape)) meshes[p.Shape] = meshes.Count; return $",\"fixed\":{Packed(x.Stand)},\"flat\":{Packed(x.Flat)},\"pools\":[{string.Join(",", x.Pools.Select(p => $"[{Packed(p.shape)},{p.rgb},{(p.molten ? 1 : 0)}]"))}],\"parts\":[{string.Join(",", meshes.OrderBy(q => q.Value).Select(q => Packed(q.Key)))}]"; }
    static string Moving(Fixtures x) => ",\"w\":" + N(x.Gale) + ",\"level\":{" + string.Join(",", x.Level.Select(q => "\"" + q.Key + "\":" + N(q.Value))) + "}" + $",\"air\":{Packed(Both(x.Air, x.People))},\"m\":[{string.Join(",", x.Parts.Select(p => $"[{meshes[p.Shape]},{(p.Shown ? 1 : 0)},{p.Tint},{(p.On == null ? -1 : x.Parts.IndexOf(p.On))},{(p.Casts ? 1 : 0)},{Place(p.X, p.Y, p.Z, p.Yaw, p.Tilt, p.Roll, p.SX, p.SY, p.SZ)}]"))}]";
    static void Main(string[] a)
    {
        var data = GameData.FromJson(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/game-data.json")));
        var models = new Dictionary<string, ModelData>();
        ModelData Of(string t) => models.TryGetValue(t, out var m) ? m : models[t] = ModelData.Read(File.ReadAllBytes(Path.Combine(Environment.GetEnvironmentVariable("MODELS") ?? Path.Combine(Root, "Resources/BattleSim/models"), t + ".bytes")));
        if (a[1] == "posed") // one frame: everyone where a screen has him ([type,team,x,y,z,face,on guard],...), at ease: for screens.js
        {
            using var q = System.Text.Json.JsonDocument.Parse(a[2]); File.WriteAllText(a[0], "{\"fps\":1,\"frames\":[{\"u\":[" + string.Join(",", q.RootElement.EnumerateArray().Select((u, i) => { var m = new FighterMotion(Of(u[0].GetString()), u[0].GetString(), i) { Ordered = u.GetArrayLength() > 6 && u[6].GetInt32() > 0 }; for (int k = 0; k < (m.Ordered ? 45 : 12); k++) m.Step(null, 1.0 / 30); return One(u[0].GetString(), u[1].GetInt32(), u[2].GetDouble(), u[3].GetDouble(), u[4].GetDouble(), u[5].GetDouble(), m, false); })) + "],\"a\":[]}]}"); return;
        }
        if (a[1] == "standing") // one frame for each type, standing at ease: for the portraits (export-portraits.js)
        {
            var ids = a.Length > 2 ? a[2].Split(',') : data.Order.ToArray(); File.WriteAllText(a[0], "{\"fps\":1,\"frames\":[" + string.Join(",", ids.Select(t => { var m = new FighterMotion(Of(t), t, 1) { Race = data.Unit(t).Race ?? "people" }; m.Step(null, 0); m.Step(null, 1.0 / 30); return "{\"u\":[" + One(t, 0, 0, 0, 0, 0, m, false) + "],\"a\":[]}"; })) + "]}"); return;
        }
        if (a[1] == "waiting") // they wait for the battle: <types> <secs> <rate> [habit]; with a habit all do that at once
        {
            var ids = a[2].Split(','); var all = ids.Select((t, i) => new FighterMotion(Of(t), t, i + 1) { Race = data.Unit(t).Race ?? "people" }).ToArray(); int rate = int.Parse(a[4]), n = (int)(double.Parse(a[3]) * rate); var text = new StringBuilder("{\"fps\":" + rate + ",\"frames\":[");
            void Set(FighterMotion m, string field, object v) => typeof(FighterMotion).GetField(field, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(m, v);
            foreach (var m in all) { m.Step(null, 0); if (a.Length > 5) { Set(m, "habit", Enum.Parse(typeof(FighterMotion).GetNestedType("Fidget", System.Reflection.BindingFlags.NonPublic), a[5])); Set(m, "restT", 0.0); Set(m, "restLen", a.Length > 6 ? double.Parse(a[6], CultureInfo.InvariantCulture) : a[5] == "Doze" ? 5.0 : a[5] == "Swing" ? 1.9 : a[5] == "Twirl" ? 1.5 : a[5] == "Hop" || a[5] == "Crack" ? 2.2 : a.Length > 6 ? double.Parse(a[6], CultureInfo.InvariantCulture) : 3.0); } }
            for (int fr = 0; fr < n; fr++) { text.Append(fr > 0 ? ",{\"u\":[" : "{\"u\":["); for (int i = 0; i < ids.Length; i++) { all[i].Step(null, 1.0 / rate); text.Append(i > 0 ? "," : "").Append(One(ids[i], 0, (i - (ids.Length - 1) / 2.0) * 1.5, 0, 0, 0, all[i], false, Kin.Of(data.Unit(ids[i]).Race, ids[i], Environment.GetEnvironmentVariable("KIN") == "0" ? 0 : Kin.Seed(i * 1.5, 7, 0), all[i].Model))); } text.Append("],\"a\":[]}"); }
            File.WriteAllText(a[0], text.Append("]}").ToString()); return;
        }
        if (a[1] == "joy") // they have won: <types> <secs> <rate>
        {
            var ids = a[2].Split(','); int rate = int.Parse(a[4]), n = (int)(double.Parse(a[3], CultureInfo.InvariantCulture) * rate); var won = new Battle(data, 5); foreach (var t in ids) won.Add(new Placement(t, 0, 0, 9)); won.Add(new Placement("shield", 1, 0, -9)); won.Tick(); var all = ids.Select((t, i) => (f: won.Fighters[i], m: new FighterMotion(Of(t), t, i + 1) { Race = data.Unit(t).Race ?? "people" })).ToArray(); foreach (var q in all) { q.f.VX = q.f.VZ = 0; for (int i = 0; i < 30; i++) q.m.Step(q.f, 1 / 60.0); for (int i = 0; i < 15; i++) q.m.Step(q.f, 1 / 60.0, true); } var text = new StringBuilder("{\"fps\":" + rate + ",\"frames\":[");
            for (int fr = 0; fr < n; fr++) { text.Append(fr > 0 ? ",{\"u\":[" : "{\"u\":["); for (int i = 0; i < ids.Length; i++) { for (int j = 0; j < 60 / rate; j++) all[i].m.Step(all[i].f, 1 / 60.0, true); text.Append(i > 0 ? "," : "").Append(One(ids[i], 0, (i - (ids.Length - 1) / 2.0) * 1.5, 0, 0, 0, all[i].m, false, Kin.Of(data.Unit(ids[i]).Race, ids[i], Environment.GetEnvironmentVariable("KIN") == "0" ? 0 : Kin.Seed(i * 1.5, 7, 0), all[i].m.Model))); } text.Append("],\"a\":[]}"); }
            File.WriteAllText(a[0], text.Append("]}").ToString()); return;
        }
        if (a[1] == "placing") // <out> placing type:x:z:when[:gone],... secs rate : how they come on to the field before the battle, and leave it
        {
            var who = a[2].Split(',').Select((w, i) => { var q = w.Split(':'); double V(int n, double or) => q.Length > n ? double.Parse(q[n], CultureInfo.InvariantCulture) : or; return (d: data.Unit(q[0]), x: V(1, 0), z: V(2, 0), on: V(3, 0), off: V(4, 99), m: new FighterMotion(Of(q[0]), q[0], i + 1) { Race = data.Unit(q[0]).Race ?? "people" }); }).ToList();
            int rate = int.Parse(a[4]), n = (int)(double.Parse(a[3], CultureInfo.InvariantCulture) * rate); var fx1 = new Effects(); var mark = new Marker(); Dictionary<string, Field> fields0() => Field.FromJson(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/maps.json"))); if (Environment.GetEnvironmentVariable("LOOK") is string l1) fx1.Dust = Effects.DustOf(Look.ReadAll(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/themes.json")))[l1]); var text = new StringBuilder("{\"fps\":" + rate + ",\"frames\":["); foreach (var w in who) w.m.Land(w.d.Mass, w.d.Has("fly"), w.on);
            for (int fr = 0; fr < n; fr++)
            {
                double at = (double)fr / rate; fx1.Fly(1.0 / rate); var u = new List<string>();
                foreach (var w in who)
                {
                    if (w.off <= at) w.m.Leave(); bool went = w.m.Left; w.m.Step(null, 1.0 / rate); if (w.m.Left) { if (!went) fx1.Unset(w.x, w.z, w.d.Radius, 1.7); continue; }
                    if (w.m.Touched) { fx1.Set(w.x, w.z, w.d.Radius, w.d.Mass, w.d.Has("fly"), 0); if (w.d.Mass > 2.4 && !w.d.Has("fly")) foreach (var o in who) { double far = Math.Sqrt((o.x - w.x) * (o.x - w.x) + (o.z - w.z) * (o.z - w.z)); if (o.m != w.m && far < 4.5) o.m.Start((1 - far / 5) * w.d.Mass / 5, far * .03); } }
                    u.Add(One(w.d.Id, 0, w.x, 0, w.z, .5, w.m, false, Kin.Of(w.d.Race, w.d.Id, Kin.Seed(w.x, w.z, 0), w.m.Model)));
                }
                fx1.Draw(0, 4, 9);
                if (Environment.GetEnvironmentVariable("HOLD") is string hs && at >= double.Parse(hs, CultureInfo.InvariantCulture)) // from this second on they all have the order «Стоять»
                {
                    foreach (var w in who) { w.m.Ordered = Environment.GetEnvironmentVariable("GOLD") == null || who.IndexOf(w) % 2 == 1; if (Environment.GetEnvironmentVariable("GOLD") is string gd) { mark.Veteran(w.m, w.x, w.z, w.d.Radius, .5, double.Parse(gd, CultureInfo.InvariantCulture) + .1 * (who.IndexOf(w) % 3)); if (who.IndexOf(w) % 2 == 0) continue; } mark.Guard(w.m, w.x, w.z, w.d.Radius, .5, 0x3b7be8); } mark.Step(1.0 / rate); mark.Draw(null, 0, null); Onto(fx1.Mist, mark.Shape);
                }
                if (Environment.GetEnvironmentVariable("MARK") is string mk) // x:z:type:Ok|Bad|Erase[:fx/fz/r;...] the ring under the finger, and the foes against him
                {
                    var q = mk.Split(':'); double V(string v) => double.Parse(v, CultureInfo.InvariantCulture); if (Environment.GetEnvironmentVariable("FIELD") is string mf) Battle.Map = fields0()[mf]; var d = data.Unit(q[2]); mark.Point(V(q[0]), V(q[1]), d.Radius, (Marker.Is)Enum.Parse(typeof(Marker.Is), q[3]), Battle.Reach(d, V(q[0]), V(q[1])), 0, 0x3b7be8); mark.Step(1.0 / rate);
                    mark.Draw(Battle.Map.Zones[0], 0x5b8cf0, q.Length > 4 ? q[4].Split(';').Select(w => w.Split('/')).Select(w => (V(w[0]), V(w[1]), V(w[2]))).ToList() : null); Onto(fx1.Mist, mark.Shape);
                }
                text.Append(fr > 0 ? "," : "").Append("{\"u\":[" + string.Join(",", u) + "],\"a\":[],\"f\":" + Packed(fx1.Shape) + ",\"d\":" + Packed(fx1.Mist) + "}");
            }
            File.WriteAllText(a[0], text.Append("]}").ToString()); return;
        }
        if (a[1] == "stages") { File.WriteAllText(a[0], Stages(data, Of, a[2].Split(','))); return; }
        var fields = Field.FromJson(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/maps.json")));
        if (a[1] == "kit") // <out> kit piece,piece,... cols : pieces of fixtures.bytes side by side, each blown up to about a metre
        {
            var all = Pieces("fixtures").All; var ids = a[2].Split(','); int cols = int.Parse(a[3]); Shape stand = new Shape(), ground = new Shape(), none = new Shape(); foreach (var (x, z) in new[] { (-30, 30.0), (30, 30.0), (30, -30.0), (-30, -30.0) }) ground.Vertex(x, 0, z, 0, 1, 0, 0x8fbf5a); ground.Tri(0, 1, 2); ground.Tri(0, 2, 3);
            for (int i = 0; i < ids.Length; i++) { var m = all[ids[i]]; double far = 0, low = 0; for (int v = 0; v < m.Pos.Length; v++) far = Math.Max(far, Math.Abs(m.Pos[v])); for (int v = 1; v < m.Pos.Length; v += 3) low = Math.Min(low, m.Pos[v]); double k = .8 / far; Console.WriteLine($"{ids[i]} {m.Index.Length / 3}"); stand.Put(m, (i % cols - (cols - 1) / 2.0) * 1.9, -low * k + .1, -(i / cols) * 2.1, .7, 0, 0, k, k, k); }
            var look = Look.ReadAll(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/themes.json")))["meadow"]; File.WriteAllText(a[0], $"{{\"look\":{{\"skyTop\":{look.SkyTop},\"skyBot\":{look.SkyBot},\"water\":{look.Water},\"sea\":{look.Sea},\"grass\":{look.Grass}}},\"isles\":[],\"ground\":{Packed(ground)},\"cover\":{Packed(none)},\"stand\":{Packed(stand)}}}"); return;
        }
        if (a[1] == "props") // <out> props look,look,... : what stands about in each look, a row each, on bare ground
        {
            var ids = a[2].Split(','); var looks = Look.ReadAll(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/themes.json"))); Shape stand = new Shape(), ground = new Shape(), none = new Shape();
            for (int r = 0; r < ids.Length; r++)
            {
                var trees = Pieces(ids[r]).Trees; Console.WriteLine(ids[r] + ": " + string.Join(", ", trees.Select(t => t.Index.Length / 3))); double z = r * -6.0; int g = looks[ids[r]].Grass, from = ground.Count;
                foreach (var (x, dz) in new[] { (-30, 3.0), (30, 3.0), (30, -3.0), (-30, -3.0) }) ground.Vertex(x, 0, z + dz, 0, 1, 0, g); ground.Tri(from, from + 1, from + 2); ground.Tri(from, from + 2, from + 3);
                for (int i = 0; i < trees.Count; i++) stand.Add(trees[i], (i - (trees.Count - 1) / 2.0) * 3.9, 0, z, .5, 1, sway: .55);
            }
            var look = looks[ids[0]]; File.WriteAllText(a[0], $"{{\"look\":{{\"skyTop\":{look.SkyTop},\"skyBot\":{look.SkyBot},\"water\":{look.Water},\"sea\":{look.Sea},\"grass\":{look.Grass}}},\"isles\":[],\"ground\":{Packed(ground)},\"cover\":{Packed(none)},\"stand\":{Packed(stand)}}}"); return;
        }
        if (a[1] == "zoo") // <out> zoo look:form,... : the small folk, a row each: resting in three ways, strolling at two moments, running at two, coming up again; and <out>.ground, the floor they stand on
        {
            var looks = Look.ReadAll(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/themes.json"))); var all = new Shape(); var ground = new Shape(); int row = 0;
            foreach (var q in a[2].Split(',').Select(w => w.Split(':')))
            {
                var zoo = new Critters(); zoo.Set(looks[q[0]], null); var one = zoo.All.First(c => c.Form.ToString() == q[1]); zoo.All.Clear(); double z = row++ * -1.5; int g = looks[q[0]].Grass, at = ground.Count; foreach (var (gx, gz) in new[] { (-9, .75), (9, .75), (9, -.75), (-9, -.75) }) ground.Vertex(gx, 0, z + gz, 0, 1, 0, g); ground.Tri(at, at + 1, at + 2); ground.Tri(at, at + 2, at + 3);
                for (int i = 0; i < 8; i++)
                {
                    var c = new Critters.One { Form = one.Form, Of = one.Of, Size = one.Of.Size, Tint = 1, X = (i - 3.5) * 1.15, Z = z, Face = i == 2 ? 2.6 : .7, Phase = i * .7, Act = i, Left = 2, T = .55 + i * .1, Doing = i < 3 ? Critters.Doing.Rest : i < 5 ? Critters.Doing.Stroll : i < 7 ? Critters.Doing.Flee : Critters.Doing.Back, Step = new[] { 0, .4, .8, .15, .45, .2, .5, .3 }[i], Run = 1 };
                    if (c.Form == Critters.Form.Moth) { c.Y = .5; c.Step = i * .13; } if (c.Form == Critters.Form.Bird && i > 4) { c.Y = .4; c.Step = i * .11; if (i == 7) c.T = 3; } else if (i == 7) c.T = .3; zoo.All.Add(c);
                }
                zoo.Draw(); int from = all.Count; for (int i = 0; i < zoo.Shape.Count; i++) all.Vertex(zoo.Shape.Pos[i * 3], zoo.Shape.Pos[i * 3 + 1], zoo.Shape.Pos[i * 3 + 2], zoo.Shape.Normal[i * 3], zoo.Shape.Normal[i * 3 + 1], zoo.Shape.Normal[i * 3 + 2], zoo.Shape.Colour[i * 4] << 16 | zoo.Shape.Colour[i * 4 + 1] << 8 | zoo.Shape.Colour[i * 4 + 2], zoo.Shape.Colour[i * 4 + 3] / 255.0, zoo.Shape.Kind[i]); foreach (int i in zoo.Shape.Index) all.Index.Add(from + i); Console.WriteLine(q[1] + ": " + zoo.Shape.Triangles / 8);
            }
            var lk0 = looks["meadow"]; File.WriteAllText(a[0], $"{{\"fps\":1,\"frames\":[{{\"u\":[],\"a\":[],\"cr\":{Packed(all)}}}]}}"); File.WriteAllText(a[0] + ".ground", $"{{\"look\":{{\"skyTop\":{lk0.SkyTop},\"skyBot\":{lk0.SkyBot},\"water\":{lk0.Water},\"grass\":{lk0.Grass}}},\"isles\":[],\"ground\":{Packed(ground)},\"cover\":{Packed(new Shape())},\"stand\":{Packed(new Shape())}}}"); return;
        }
        if (a[1] == "scene")
        {
            var f = fields[a[2]]; string id = a.Length > 3 ? a[3] : f.Theme; var look = Look.ReadAll(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/themes.json")))[id]; Battle.Map = f;
            var watch = System.Diagnostics.Stopwatch.StartNew(); var s = new Scenery(f, look, PropData.Read(File.ReadAllBytes(Path.Combine(Environment.GetEnvironmentVariable("PROPS") ?? Path.Combine(Root, "Resources/BattleSim/props"), id + ".bytes"))), Environment.GetEnvironmentVariable("STAGE") != null ? Diorama.Open : (Func<double, double, bool>)null); long ms = watch.ElapsedMilliseconds; var x = Things(f, look, s); long ms2 = watch.ElapsedMilliseconds - ms;
            File.WriteAllText(a[0], $"{{\"look\":{{\"skyTop\":{look.SkyTop},\"skyBot\":{look.SkyBot},\"water\":{look.Water},\"sea\":{look.Sea},\"grass\":{look.Grass},\"plain\":{Environment.GetEnvironmentVariable("PLAIN") ?? "0"},\"fallen\":[{N(look.Fallen(f).snow)},{N(look.Fallen(f).wet)},{look.Bed}],\"cast\":[{Look.Cast(f).rgb},{N(Look.Cast(f).much)},{N(Look.Cast(f).sun)}],\"haze\":[{look.Haze(f).rgb},{N(look.Haze(f).near)},{N(look.Haze(f).far)}]}},\"isles\":[{string.Join(",", f.Circles.Select(c => $"[{N(c.X)},{N(c.Z)},{N(c.R * Scenery.Foot)}]"))}],\"ground\":{Packed(s.Ground)},\"cover\":{Packed(s.Cover)},\"stand\":{Packed(s.Stand)},\"far\":{Packed(s.Far)},\"clouds\":{Packed(s.Clouds)},\"dome\":{Packed(s.Dome)}{Still(x)}}}");
            Console.WriteLine($"{a[2]} {id}: ground {s.Ground.Triangles}, cover {s.Cover.Triangles}, stand {s.Stand.Triangles} ({s.Trees} trees), far {s.Far.Triangles}, clouds {s.Clouds.Triangles} triangles, {ms} ms; things {x.Stand.Triangles} + {x.Flat.Triangles}, {x.Parts.Count} moving, {x.Pools.Count} pools, {ms2} ms"); return;
        }
        if (Environment.GetEnvironmentVariable("FIELD") is string on) Battle.Map = fields[on];
        double secs = double.Parse(a[1], CultureInfo.InvariantCulture); int fps = int.Parse(a[2]); var b = new Battle(data, uint.Parse(a[3]));
        for (int t = 0; t < 2; t++) foreach (var g in a[4 + t].Split(','))
        {
            var q = g.Split(':'); int n = q.Length > 1 ? int.Parse(q[1]) : 1; double z0 = q.Length > 2 ? double.Parse(q[2], CultureInfo.InvariantCulture) : 5; var d = data.Unit(q[0]); double sp = d.Radius * 2 + .55; int wide = Math.Min(n, 9);
            for (int i = 0; i < n; i++) b.Add(new Placement(q[0], t, (i % wide - (Math.Min(wide, n) - 1) / 2.0) * sp, (t == 0 ? 1 : -1) * (z0 + i / wide * sp)));
        }
        var meadow = new Meadow(); var mo = new Dictionary<Fighter, FighterMotion>(); var was = new HashSet<(Fighter, string, bool)>(); var firsts = new HashSet<string>(); Muster muster = null; var sb = new StringBuilder("{\"fps\":" + fps + ",\"frames\":["); double acc = 0; int seed = 0; double over = 0; int blows = b.Fighters[0].Blows; var fx = new Effects(); var tread = new Tread(); if (Environment.GetEnvironmentVariable("LOOK") is string lk) { var g = Look.ReadAll(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/themes.json")))[lk]; fx.Ground(g, Battle.Map); } Weather air = null; if (Environment.GetEnvironmentVariable("LOOK") is string wl) { air = new Weather(); air.Set(Look.ReadAll(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/themes.json")))[wl], Battle.Map, 0, 0, double.Parse(Environment.GetEnvironmentVariable("ASPECT") ?? "2", CultureInfo.InvariantCulture) < 1); } Critters zoo2 = null; Scenery quiet = null; if (Environment.GetEnvironmentVariable("FIELD") is string zf && Environment.GetEnvironmentVariable("LOOK") is string zk) quiet = new Scenery(fields[zf], Look.ReadAll(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/themes.json")))[zk], Pieces(zk)); var foes = new List<(double, double, double)>(); if (Environment.GetEnvironmentVariable("LOOK") is string zl && Environment.GetEnvironmentVariable("CRITTERS") != "0") { zoo2 = new Critters(); zoo2.Set(Look.ReadAll(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/themes.json")))[zl], Battle.Map, b.Fighters.Select(q => (q.X, q.Z, q.R)).ToList(), quiet == null ? (Func<double, double, bool>)null : quiet.Quiet); } double shake = 0; Fixtures things = null; var conj = new Conjured(Pieces("fixtures")); if (Environment.GetEnvironmentVariable("FIELD") is string fo) { var f = fields[fo]; string id = Environment.GetEnvironmentVariable("LOOK") ?? f.Theme; var look = Look.ReadAll(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/themes.json")))[id]; things = Things(f, look, new Scenery(f, look, Pieces(id))); things.Fx = fx; Still(things); } var eye = new double[5]; double turn = double.NaN; var eyes = new List<string>(); // eyes: the game's own camera (Runtime/CameraRig.cs), ASPECT: width over height
        double aspect = double.Parse(Environment.GetEnvironmentVariable("ASPECT") ?? "2", CultureInfo.InvariantCulture); bool tall = aspect < 1;
        Mix mix = null; double ended = -1; if (Environment.GetEnvironmentVariable("SOUND") is string) { mix = new Mix(File.ReadAllText(Path.Combine(Root, "Resources/BattleSim/sounds.json")), secs); b.Cues = new List<string>(); mix.Play("horn", 0); }
        double waits = double.Parse(Environment.GetEnvironmentVariable("WAIT") ?? "0", CultureInfo.InvariantCulture) * fps; // WAIT: so many seconds they only stand, as on the placing screen
        for (int fr = 0; fr < secs * fps; fr++)
        {
            if (mix != null)
            {
                double at = (double)fr / fps; foreach (var c in b.Cues) mix.Play(c, at); b.Cues.Clear();
                if (over > 0 && ended < 0) { ended = at; mix.Tune("battle", 0, at); mix.Tune("calm", at + 4, secs); } if (over > .5 && ended >= 0 && ended < 1e6) { mix.Play(b.Alive(0).Count > 0 ? "win" : "lose", at); ended = 1e9; }
            }
            if (Environment.GetEnvironmentVariable("PLIGHT") is string pl) // what:from:for,... : puts the first fighter to sleep and so on, to see how he takes it
                foreach (var q in pl.Split(',').Select(w => w.Split(':'))) if (fr == (int)(double.Parse(q[1], CultureInfo.InvariantCulture) * fps)) { var u = b.Fighters[0]; double l = double.Parse(q[2], CultureInfo.InvariantCulture); switch (q[0]) { case "sleep": u.SleepT = l; break; case "molt": u.Hurt(u.Hp + 1, 0, -1, 0, 0, false, null); break; case "faint": u.SunT = l; break; case "daze": u.Daze = l; break; case "fear": u.FearT = l; break; case "net": u.Net = l; break; case "shell": u.InShT = l; break; case "ice": u.IceT = l; break; case "stone": u.StoneT = l; break; case "burn": u.BurnT = l; break; case "venom": u.VenomT = l; break; case "root": u.RootT = l; break; case "hush": u.SilT = l; break; case "frog": u.FrogT = l; break; case "gum": u.GumT = l; break; case "trap": u.RootT = l; u.SnaredTill = b.Time + l; break; case "conf": u.ConfT = l; break; case "frost": u.FrostT = l; break; case "slick": u.SlickT = l; break; case "cough": u.Cough = l; break; case "doom": u.DoomT = l; break; case "hole": u.Plunge(b.Fighters[1]); u.PlgT = l; b.Floes.Add(new Battle.Floe { X = u.X, Z = u.Z, R = 1.4, T = l + .4, Total = l + .4, By = u, Broke = true }); break; case "thin": b.Floes.Add(new Battle.Floe { X = u.X, Z = u.Z - 1, R = 1.4, T = l, Total = l, By = u, Load = .02 * fr }); break; case "veil": u.VeilT = l; break; case "wish": u.WishT = l; break; case "bribe": u.BribeT = l; break; case "Grave": case "Sprout": case "Body": { var nw = b.Add(new Placement(u.Def.Id, 0, u.X + 3, u.Z)); nw.Face = u.Face; nw.Comes = (Coming)Enum.Parse(typeof(Coming), q[0]); if (q[0] == "Sprout") nw.VY = 4; break; } case "mark": u.MarkT = l; break; case "blind": u.Blind = l; break; case "dust": u.DzT = l; break; case "stink": u.StinkT = l; break; case "moon": u.MoonT = l; break; case "lag": u.LagT = l; break; case "ward": u.WardHp = u.WardMax = 60; break; case "charm": u.Team0 = u.Team; u.CharmT = l; break; case "smoulder": u.TdT = l; break; case "hurt": foreach (var w in b.Fighters) w.Hp = w.MaxHp * l; break; } }
            for (acc += 1.0 / fps; acc >= Battle.Step; acc -= Battle.Step) if (fr >= waits && (b.Time < .1 || !b.Over)) b.Tick(); if (b.Time > .1 && b.Over) over += 1.0 / fps;
            int won = over > .3 ? b.Verdict() : -1; if (won >= 0 && Environment.GetEnvironmentVariable("MUSTER") != "0") { muster = muster ?? new Muster(b, won, eye[0], eye[2], tall); muster.Step(1.0 / fps); }
            {
                bool done = over > .5; var pts = new List<(double x, double y, double z)>(); foreach (var u in b.Fighters) if (!u.Dead && !u.Removed && u.Y > -1) { double r = u.Def.Radius + .7, y = Math.Min(u.Y, 4); pts.Add((u.X - r, 0, u.Z)); pts.Add((u.X + r, y + 1.9, u.Z)); pts.Add((u.X, 0, u.Z + r)); }
                if (pts.Count == 0) { pts.Add((-4, 0, -4)); pts.Add((4, 1.7, 4)); }
                double pitch = done ? tall ? 34 : 27 : tall ? 46 : 36, fov = tall ? 50 : 40; if (double.IsNaN(turn)) { turn = Environment.GetEnvironmentVariable("TURN") is string tn ? double.Parse(tn, CultureInfo.InvariantCulture) : Framing.Side(pts, pitch, fov, aspect, .9, .8, .74, 13, Battle.Map?.Tall()); Console.WriteLine("camera turned by " + turn); }
                var (x, y1, z) = Framing.Fit(pts, pitch, fov, aspect, .9, done ? .35 : .8, .74, done ? 9 : 13, turn); double k = fr == 0 ? 1 : 1 - Math.Exp(-(done ? 1.1 : 1.7) / fps);
                var want = new[] { x, y1, z, pitch, turn }; for (int i = 0; i < 5; i++) eye[i] += (want[i] - eye[i]) * k; double q = eye[3] * Math.PI / 180, w = eye[4] * Math.PI / 180;
                eyes.Add($"{{\"at\":[{N(eye[0])},{N(eye[1])},{N(eye[2])}],\"to\":[{N(eye[0] - Math.Sin(w) * Math.Cos(q) * 10)},{N(eye[1] - Math.Sin(q) * 10)},{N(eye[2] - Math.Cos(w) * Math.Cos(q) * 10)}],\"fov\":{fov}}}");
            }
            if (Environment.GetEnvironmentVariable("BLOWS") != null) { if (b.Fighters[0].Blows != blows) Console.Write(fr + " "); blows = b.Fighters[0].Blows; } // when the first fighter strikes
            sb.Append(fr > 0 ? ",{\"u\":[" : "{\"u\":["); bool first = true;
            foreach (var f in b.Fighters)
            {
                if (f.Removed) continue; if (!mo.TryGetValue(f, out var m)) { mo[f] = m = new FighterMotion(Of(f.Def.Id), f.Def.Id, seed++); if (f.Comes != Coming.None) Console.WriteLine($"comes {fr} {f.Comes} {f.Def.Id} {N(f.X)} {N(f.Z)} {f.Team}"); }
                foreach (var (n1, now) in new[] { ("Gulp", f.Inside != null), ("Spat", f.Inside == null), ("Turn", f.Shifted), ("Grab", f.GrabT > 0), ("Hook", b.HookOn(f)), ("Frog", f.FrogT > 0), ("Man", f.FrogT <= 0), ("Up", f.VY > 6.4), ("Boa", b.Fighters.Any(q => q.BcV == f)), ("Resc", f.Arc != null), ("Cake", f.TortBy != null), ("Out", f.TortBy == null), ("Ride", f.RideH != null) })
                { if (now && was.Contains((f, n1, false))) Console.WriteLine($"comes {fr} {n1} {f.Def.Id} {N(f.X)} {N(f.Z)} {f.Team}"); was.Remove((f, n1, !now)); was.Add((f, n1, now)); if (now) was.Remove((f, n1, false)); }
                m.Soft = m.Fires > 0; if (fr < waits) m.Step(null, 1.0 / fps); else if (f.IceT <= 0 && f.StoneT <= 0 || f.Dead) m.Step(f, 1.0 / fps, won == f.Team && !muster.Running(f)); if (f.Under && f.Inside == null || f.Hidden && !b.Over || !f.Dead && (f.FrogT > 0 || f.TortBy != null || m.Swallowed(f))) continue; m.Place(f, out var px, out var py, out var pz);
                if (!f.Dead && m.Gathered > .04 && m.StaffHead(out var hx, out var hy, out var hz)) { double face = m.Facing(f, 0, won == f.Team && !muster.Running(f), eye[0], eye[2]), hc = Math.Cos(face), hs = Math.Sin(face), k = m.Model.Scale; if (Environment.GetEnvironmentVariable("SPELLS") != null) Console.WriteLine($"spell {fr} {f.Def.Id} {N(m.Gathered)}"); fx.Gather(px + (hx * hc + hz * hs) * k, py - m.Sunk + hy * k, pz + (hz * hc - hx * hs) * k, m.Gathered, m.Hue, b.Time); }
                if (f.IceT <= 0 && f.StoneT <= 0) for (int i = 0; i < m.Fires; i++) { m.Hearthside(i, out var ax, out var ay, out var az); double fc = m.Facing(f, 0, won == f.Team && !muster.Running(f), eye[0], eye[2]), hc = Math.Cos(fc), hs = Math.Sin(fc), k = m.Model.Scale; m.Kindle(fx, i, px + (ax * hc + az * hs) * k, py - m.Sunk + ay * k, pz + (az * hc - ax * hs) * k, k, 20 + (double)fr / fps); }
                sb.Append(first ? "" : ",").Append(One(models.First(x => x.Value == m.Model).Key, f.Team, px, py - m.Sunk, pz, m.Facing(f, 1.0 / fps, won == f.Team && !muster.Running(f), eye[0], eye[2]), m, f.Dead, Kin.Of(f.Def.Race, f.Def.Id, f.Seed, m.Model), f.Dead ? null : f.StoneT > 0 ? "11843261,0.94" : f.IceT > 0 ? "12576511,0.84" : f.BurnT > 0 ? "5909012," + N(.5 * Math.Ceiling(5 * (.35 + .65 * (.5 + .5 * Math.Sin(fr * .9) * Math.Sin(fr * .37 + 1)))) / 5) : f.VenomT > 0 ? "8368698,0.3" : f.FrostT > 0 ? "15465727,0.74" : f.Raged ? "14692378," + N(.28 * Math.Ceiling(5 * m.Flush) / 5) : FighterMotion.Worn(f) > .05 ? "5128244," + N(.5 * Math.Ceiling(5 * FighterMotion.Worn(f)) / 5) : null)); first = false;
            }
            if (Environment.GetEnvironmentVariable("FLARES") != null && b.Flares != null) foreach (var q in b.Flares) Console.WriteLine($"flare {q.What} {fr} {N(q.X)} {N(q.Y)} {N(q.Z)} {N(q.R)}"); // what is seen of someone's art, when and where
            {   // the first moment something conjured is on the field, and where
                void Seen(string n, int count, Func<(double x, double z)> at) { if (count == 0 || !firsts.Add(n)) return; var (x, z) = at(); Console.WriteLine($"comes {fr} {n} {n} {N(x)} {N(z)} 0"); }
                Seen("wall", b.Walls.Count(), () => (b.Walls.First().CX, b.Walls.First().CZ)); Seen("bed", b.Beds.Count(), () => (b.Beds.First().X, b.Beds.First().Z)); Seen("trap", b.Traps.Count(), () => (b.Traps.First().X, b.Traps.First().Z)); Seen("swarm", b.Swarms.Count(), () => (b.Swarms.First().X, b.Swarms.First().Z));
                Seen("cloud", b.Clouds.Count(), () => (b.Clouds.First().X, b.Clouds.First().Z)); Seen("flame", b.Flames.Count(), () => (b.Flames.First().X, b.Flames.First().Z)); Seen("past", b.Past.Count(), () => (b.Past.First().X, b.Past.First().Z)); Seen("wave", b.Waves.Count(), () => (b.Waves.First().X, b.Waves.First().Z));
                Seen("zap", b.Zaps.Count(), () => (b.Zaps.First().From.X, b.Zaps.First().From.Z)); Seen("fence", b.Fences.Count(), () => (b.Fences.First().A.X, b.Fences.First().A.Z)); Seen("link", b.Links.Count(), () => (b.Links.First().M[0].X, b.Links.First().M[0].Z)); Seen("alarm", b.Alarms.Count(), () => (b.Alarms.First().V.X, b.Alarms.First().V.Z));
                Seen("thread", b.Fighters.Count(q => q.ThrP != null), () => { var q = b.Fighters.First(w => w.ThrP != null); return (q.X, q.Z); }); Seen("stars", b.Fighters.Count(q => q.CnstG != null && q.CnstT > 0), () => { var q = b.Fighters.First(w => w.CnstG != null); return (q.X, q.Z); }); Seen("floe", b.Floes.Count(), () => (b.Floes.First().X, b.Floes.First().Z));
            }
            fx.Step(b, 1.0 / fps); if (Environment.GetEnvironmentVariable("EVENTS") != null) { var ev = new[] { ("dragon", b.DragonFireAt), ("lightning", b.LightningLast.at), ("quake", b.QuakeAt), ("gun", b.Cannons.Any() ? b.Cannons.Max(q => q.fired) : -9), ("tower", b.FieldTowers.Any() ? b.FieldTowers.Max(q => q.at) : -9), ("kegs", b.KegStacks.Count(q => q.gone)), ("stars", b.StarsFalling.Count()) }; foreach (var (n, v) in ev) { if (events.TryGetValue(n, out var old) && old != v) Console.Write($"{n} {fr}; "); events[n] = v; } }
            if (Environment.GetEnvironmentVariable("SEEN") != null) foreach (var (n, x, z) in Sights(b)) { if (!sights.TryGetValue(n, out var l)) sights[n] = l = new List<(int, double, double)>(); if (l.Count == 0 || l[l.Count - 1].Item1 != fr) l.Add((fr, x, z)); }
            posing.Start(); things?.Pose(fr < 2 && Environment.GetEnvironmentVariable("PLACING") != null ? null : b, 20 + (double)fr / fps, 1.0 / fps); FighterMotion.Gale = things?.Gale ?? 0; if (conj != null) { conj.Fx = fx; conj.Motion ??= f => mo.TryGetValue(f, out var his) ? his : null; } { var see = Environment.GetEnvironmentVariable("SIGNS") is string sn ? sn.Split(',').Select((w, i) => double.Parse(w, CultureInfo.InvariantCulture) + (i == 0 ? b.Fighters[0].X : i == 2 ? b.Fighters[0].Z : 0)).ToArray() : eye; if (conj != null) conj.End = muster; conj?.Draw(b, 20 + (double)fr / fps, see[0], see[1], see[2]); } /* SIGNS: they turn to an eye that stands so far from the first fighter */ posing.Stop(); fx.Draw(eye[0], eye[1], eye[2]); var hazes = new Shape(); Onto(hazes, fx.Prints); Onto(hazes, fx.Mist); double ahead = eye[1] / Math.Tan(eye[3] * Math.PI / 180), wy = eye[4] * Math.PI / 180; air?.Step(1.0 / fps, eye[0] - Math.Sin(wy) * ahead, eye[2] - Math.Cos(wy) * ahead); air?.Draw(eye[0], eye[1], eye[2]); foes.Clear(); foreach (var q in b.Fighters) if (!q.Dead && !q.Removed) foes.Add((q.X, q.Z, q.R)); zoo2?.Step(1.0 / fps, foes); zoo2?.Draw(); if (zoo2 != null && Environment.GetEnvironmentVariable("CRITTERS") == "tell" && fr % fps == 0) Console.WriteLine($"{fr / fps} s: " + string.Join(" ", zoo2.All.Select(q => $"{q.Form}/{q.Doing}@{N(Math.Round(q.X, 1))},{N(Math.Round(q.Z, 1))}"))); tread.Step(b.Fighters, Battle.Map, 1.0 / fps, eye[0] - Math.Sin(wy) * ahead, eye[2] - Math.Cos(wy) * ahead); fx.Meadow = meadow; meadow.Step(b, Battle.Map, 1.0 / fps); if (!meadow.Bare) sb.Append("],\"mh\":" + N(meadow.Half) + ",\"ms\":" + N(meadow.Solid) + ",\"mw\":[\"" + Convert.ToBase64String(meadow.Map) + "\""); sb.Append($"],\"g\":[{string.Join(",", tread.Spots.Take(tread.Count * 4).Select(v => N(v)))}],\"j\":{N(fx.Jolt)}{(air == null ? "" : $",\"wx\":{Packed(air.Shape)}")}{(zoo2 == null ? "" : $",\"cr\":{Packed(zoo2.Shape)}")},\"f\":{Packed(fx.Shape)},\"d\":{Packed(hazes)}{(conj == null ? "" : $",\"cs\":{Packed(conj.Solid)},\"cl\":{Packed(conj.Light)}")}{(things == null ? "" : Moving(things))},\"a\":[").Append(string.Join(",", b.Arrows.Where(p => conj == null).Select(p => { string At(double t) => N(p.SX + (p.TX - p.SX) * t) + "," + N(p.SY * (1 - t) + p.Peak * 4 * t * (1 - t)) + "," + N(p.SZ + (p.TZ - p.SZ) * t); return "[" + At(p.Progress) + "," + At(Math.Min(1.02, p.Progress + .02)) + "]"; }))).Append("]}");
        }
        if (mix != null) { if (ended < 0) mix.Tune("battle", 0, secs); mix.Save(Environment.GetEnvironmentVariable("SOUND")); }
        File.WriteAllText(a[0], sb.Append("],\"path\":[").Append(string.Join(",", eyes)).Append("]}").ToString()); foreach (var q in sights) { int n = 1; while (n < q.Value.Count && q.Value[n].Item1 <= q.Value[n - 1].Item1 + 1) n++; var m = q.Value[n / 2]; Console.WriteLine($"SEEN {q.Key} {m.Item1} {N(m.Item2)} {N(m.Item3)}"); } Console.WriteLine($"{b.Fighters.Count} fighters, {b.Time:0.0} s of battle, {(b.Over ? "over" : "going on")}; the field's things {posing.Elapsed.TotalMilliseconds / Math.Max(1, secs * fps):0.00} ms a frame");
    }
}
