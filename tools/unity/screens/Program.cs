// Runs the game's own screens without Unity (Shim.cs) and writes down what they draw; screens.js then paints it.
//   screens <out.json> <width> <height> <step;step;...>
// Steps: stars=<n> (levels already won), level=<n>, call=<method of BattleView, or method(int)>, set=<field>:<value>, tap=<x>,<y> and drag=<x>,<y>,<x>,<y> (shares of the screen),
// place=<id>:<count>[:<side>], wait=<seconds>, end (to the end of the battle), shot=<name>. Each shot holds the drawing, the camera and who stands where.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BattleSim;
using BattleSim.Core;
using UnityEngine;

static class Screens
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; static BattleView view; static readonly Dictionary<int, Texture2D> textures = new Dictionary<int, Texture2D>();
    static object Get(string f) => typeof(BattleView).GetField(f, Any).GetValue(view); static double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);
    static object Call(string m, params object[] a) => typeof(BattleView).GetMethod(m, Any).Invoke(view, a);
    static void Gui(EventType t, Vector2 at) { GUI.Begin(new Event { type = t, mousePosition = at }); Call("OnGUI"); }
    static void Frame(double dt = 1 / 60.0) { Time.deltaTime = Time.unscaledDeltaTime = (float)dt; Time.time += (float)dt; Time.unscaledTime = Time.realtimeSinceStartup = Time.time; Time.frameCount++; Call("Update"); Call("LateUpdate"); Gui(EventType.Layout, new Vector2(-9, -9)); Gui(EventType.Repaint, new Vector2(-9, -9)); }

    static void Main(string[] a)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; Resources.Root = Environment.GetEnvironmentVariable("RESOURCES") ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../unity/Assets/BattleSim/Resources")); Screen.width = int.Parse(a[1]); Screen.height = int.Parse(a[2]); var shots = new List<string>(); var steps = a[3].Split(';').Select(s => s.Trim()).Where(s => s != "").ToList();
        foreach (var s in steps.Where(s => s.StartsWith("stars="))) { var levels = Level.FromJson(System.Text.Encoding.UTF8.GetString(Resources.Load<TextAsset>("BattleSim/levels").bytes), GameDataLoader.Data).ToArray(); var c = new Campaign(levels); for (int i = 0; i < int.Parse(s.Substring(6)); i++) if (!levels[i].IsSandbox) c.Record(i, 1 + i % 3); PlayerPrefs.SetString("battlesim-stars", c.Save()); }
        foreach (var s in steps.Where(s => s.StartsWith("pref="))) { int i = s.IndexOf(':'); PlayerPrefs.SetString(s.Substring(5, i - 5), s.Substring(i + 1)); }
        view = new GameObject("Game").AddComponent<BattleView>(); Call("Start"); Frame();
        foreach (var s in steps)
        {
            int eq = s.IndexOf('='); string what = eq < 0 ? s : s.Substring(0, eq), arg = eq < 0 ? "" : s.Substring(eq + 1); double[] n() => arg.Split(',').Select(D).ToArray(); Vector2 P(double x, double y) => new Vector2((float)(x * Screen.width), (float)(y * Screen.height));
            if (what == "level") { Call("LoadLevel", int.Parse(arg)); Call("ToPlacement"); }
            else if (what == "call") { int b = arg.IndexOf('('); if (b < 0) Call(arg); else Call(arg.Substring(0, b), int.Parse(arg.Substring(b + 1).TrimEnd(')'))); }
            else if (what == "set") { int c = arg.IndexOf(':'); var f = typeof(BattleView).GetField(arg.Substring(0, c), Any); string v = arg.Substring(c + 1); f.SetValue(view, f.FieldType.IsEnum ? Enum.Parse(f.FieldType, v) : Convert.ChangeType(v, f.FieldType, CultureInfo.InvariantCulture)); }
            else if (what == "tap") { var p = P(n()[0], n()[1]); Gui(EventType.MouseDown, p); Gui(EventType.MouseUp, p); }
            else if (what == "press") { var p = P(n()[0], n()[1]); Gui(EventType.MouseDown, p); for (int i = 0; i < 20; i++) { Frame(); Gui(EventType.MouseDrag, p); } }
            else if (what == "drag") { var q = n(); Gui(EventType.MouseDown, P(q[0], q[1])); for (int i = 1; i <= 8; i++) { Gui(EventType.MouseDrag, P(q[0] + (q[2] - q[0]) * i / 8, q[1] + (q[3] - q[1]) * i / 8)); Frame(); } Gui(EventType.MouseUp, P(q[2], q[3])); }
            else if (what == "place") { var q = arg.Split(':'); var army = (Army)Get("army"); int side = q.Length > 2 ? int.Parse(q[2]) : 0, left = int.Parse(q[1]); var z = Battle.Map.Zones[side]; for (double y = side == 0 ? z.Z0 + .7 : z.Z1 - .7; left > 0 && y > z.Z0 && y < z.Z1; y += side == 0 ? 1.2 : -1.2) for (int i = 0; i < 13 && left > 0; i++) { double x = (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 1.35; if (army.Place(side, q[0], x, y) == PlaceCheck.Ok) left--; } }
            else if (what == "wait") for (double t = 0; t < D(arg); t += 1 / 60.0) Frame();
            else if (what == "end") { var pace = (Pace)Get("pace"); for (int i = 0; i < 60 * 200 && !pace.Decided; i++) Frame(); }
            else if (what == "shot") { Frame(); shots.Add(Shot(arg)); }
            else if (what == "wear") typeof(BattleView).GetMethod("Dress", Any).Invoke(view, new object[] { Shop.Colours[int.Parse(arg)] }); // tries on an army colour
            else if (what == "take") { var u = ((Army)Get("army")).Units; for (int i = int.Parse(arg); i > 0 && u.Count > 0; i--) u.RemoveAt(u.Count / 2); }
            else if (what == "figures") // do the figures stand for those who are placed, each in his place?
            {
                var (made, waiting) = FighterFigure.Census; if (Get("mode").ToString() == "Battle") { var b = (Battle)Get("battle"); var map = (Dictionary<Fighter, FighterFigure>)Get("figures"); Console.WriteLine($"{arg}: {b.Fighters.Count(f => !f.Removed)} fight, {map.Count} figures, {map.Count(q => q.Value.Type != q.Key.Def.Id || q.Value.gone || q.Value.transform.parent != (Transform)Get("root"))} wrong, {made} built in all, {waiting} wait"); continue; }
                var who = Get("mode").ToString() == "Place" ? ((Army)Get("army")).Units : (List<Placement>)Get("scene"); var figs = ((IEnumerable)Get("placed")).Cast<FighterFigure>().ToList(); int going = ((ICollection)Get("leaving")).Count, wrong = Math.Abs(figs.Count - who.Count), air = 0;
                for (int i = 0; i < Math.Min(figs.Count, who.Count); i++) { var p = figs[i].transform.position; if (figs[i].Type != who[i].Type || Math.Abs(p.x - who[i].X) + Math.Abs(p.z - who[i].Z) > .01) wrong++; if (!((FighterMotion)typeof(FighterFigure).GetField("motion", Any).GetValue(figs[i])).Settled) air++; }
                var fx = Get("fxs"); Console.WriteLine($"{arg}: {who.Count} placed, {figs.Count} figures, {wrong} wrong, {air} still coming, {going} going, {((Effects)fx.GetType().GetField("Effects").GetValue(fx)).Count} puffs, {made} built in all, {waiting} wait");
            }
            else if (what != "stars" && what != "pref") throw new ArgumentException("no such step: " + s);
        }
        File.WriteAllText(a[0], "{\"w\":" + Screen.width + ",\"h\":" + Screen.height + ",\"fonts\":" + Json(Directory.Exists(Path.Combine(Resources.Root, "BattleSim/fonts")) ? Directory.GetFiles(Path.Combine(Resources.Root, "BattleSim/fonts"), "*.ttf") : new string[0]) + ",\"shots\":[" + string.Join(",", shots) + "],\"textures\":{" + string.Join(",", textures.Values.Select(t => $"\"{t.id}\":[{t.width},{t.height},\"{Convert.ToBase64String(t.data)}\"]")) + "}}"); Console.WriteLine($"{shots.Count} shots, {textures.Count} textures");
        if (Environment.GetEnvironmentVariable("HEARD") != null) Console.WriteLine("heard: " + string.Join(" ", AudioSource.Heard));
    }

    static string Shot(string name)
    {
        for (int i = 0; i < 40; i++) Gui(EventType.Repaint, new Vector2(-9, -9)); // the portraits are painted a few in a frame
        var cam = Camera.main; var p = cam.transform.position; var f = p + cam.transform.forward * 10; var who = new StringBuilder(); var battle = (Battle)Get("battle"); string mode = Get("mode").ToString();
        if (mode is "Battle" or "Codex" && battle != null) who.Append(string.Join(",", battle.Fighters.Where(u => !u.Removed && !u.Dead).Select(u => $"[\"{u.Def.Id}\",{u.Team},{u.X:f3},{u.Y:f3},{u.Z:f3},{u.Face:f3},{(u.Hold ? 1 : 0)}]"))); else if (mode != "Battle" && battle == null) who.Append(string.Join(",", (mode == "Place" ? ((Army)Get("army")).Units : (List<Placement>)Get("scene")).Select((u, i) => $"[\"{u.Type}\",{u.Team},{u.X:f3},0,{u.Z:f3},{(u.Team == 0 ? Math.PI : 0):f3},{(Waits(i) ? 1 : 0)}]")));
        return $"{{\"name\":\"{name}\",\"mode\":\"{mode}\",\"field\":\"{Battle.Map.Id}\",\"look\":\"{((Look)Get("look")).Id}\",\"cam\":{{\"at\":[{p.x:f4},{p.y:f4},{p.z:f4}],\"to\":[{f.x:f4},{f.y:f4},{f.z:f4}],\"fov\":{cam.fieldOfView:f3}}},\"who\":[{who}],\"air\":{Air()},\"marks\":{Pack(Ground())},\"gui\":" + Json(GUI.Drawn) + "}";
    }
    static bool Waits(int i) { var l = ((IEnumerable)Get("placed")).Cast<FighterFigure>().ToList(); return i < l.Count && ((FighterMotion)typeof(FighterFigure).GetField("motion", Any).GetValue(l[i])).Ordered; }
    /// <summary>What drifts in the air, as the preview's page takes it.</summary>
    static string Air()
    {
        var all = new Shape(); foreach (var name in new[] { "weather", "party" }) { var w = Get(name); var q = (Shape)w.GetType().GetField("air", Any).GetValue(w).GetType().GetField("Shape").GetValue(w.GetType().GetField("air", Any).GetValue(w)); int from = all.Count; all.Pos.AddRange(q.Pos); all.Normal.AddRange(q.Normal); all.Colour.AddRange(q.Colour); all.Kind.AddRange(q.Kind); all.Index.AddRange(q.Index.Select(k => k + from)); }
        return Pack(all);
    }
    /// <summary>What lies on the ground: the marks of placing, the tracks in snow and sand.</summary>
    static Shape Ground()
    {
        var all = new Shape(); var fx = Get("fxs"); foreach (var q in new[] { ((Marker)Get("marker")).Shape, ((Effects)fx.GetType().GetField("Effects").GetValue(fx)).Prints }) { int from = all.Count; all.Pos.AddRange(q.Pos); all.Normal.AddRange(q.Normal); all.Colour.AddRange(q.Colour); all.Kind.AddRange(q.Kind); all.Index.AddRange(q.Index.Select(k => k + from)); }
        return all;
    }
    static string Pack(Shape all)
    {
        string B(Array v) { var b = new byte[Buffer.ByteLength(v)]; Buffer.BlockCopy(v, 0, b, 0, b.Length); return Convert.ToBase64String(b); } return $"{{\"p\":\"{B(all.Pos.ToArray())}\",\"n\":\"{B(all.Normal.ToArray())}\",\"c\":\"{B(all.Colour.ToArray())}\",\"k\":\"{B(all.Kind.ToArray())}\",\"i\":\"{B(all.Index.ToArray())}\"}}";
    }
    static string Json(object o)
    {
        switch (o)
        {
            case null: return "null"; case Texture2D t: textures[t.id] = t; return t.id.ToString(); case string s: return System.Text.Json.JsonSerializer.Serialize(s); case bool b: return b ? "true" : "false"; case float f: return f.ToString("0.###"); case double d: return d.ToString("0.###"); case int i: return i.ToString();
            case Dictionary<string, object> d: return "{" + string.Join(",", d.Select(k => "\"" + k.Key + "\":" + Json(k.Value))) + "}"; case IEnumerable l: return "[" + string.Join(",", l.Cast<object>().Select(Json)) + "]"; default: return Json(o.ToString());
        }
    }
}
