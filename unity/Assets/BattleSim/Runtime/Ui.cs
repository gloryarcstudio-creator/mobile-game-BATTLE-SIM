using System;
using System.Collections.Generic;
using System.Text;
using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>The look of the screens: plates with a dark edge and a lip, icons, outlined titles, the fighters' portraits. Lengths are in units of 1/390 of a phone's width.</summary>
    static class Ui
    {
        /// <summary>Pixels in a unit, and the part of the screen clear of the notch and the home bar, in units.</summary>
        public static float U = 1; public static Rect Safe; public static float W, H;
        public static readonly Color Navy = BattleView.Hex(Paintbox.Navy), Soft = BattleView.Hex(0x5a6a8c), White = Color.white, Gold = BattleView.Hex(0xffd23f), Pale = BattleView.Hex(0xc9d8f5);
        public enum Kind { Blue, Green, Gold, Red, Grey, Cyan, Violet, Card, CardOn, Cream, Dark, Level, Hot, Shut, Slot, Pit, Veil, Frame }

        static int wide, tall; static Font rubik, nunito; static readonly Dictionary<(Kind, bool), GUIStyle> plates = new Dictionary<(Kind, bool), GUIStyle>(); static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>(); static readonly Dictionary<(int, int), GUIStyle> texts = new Dictionary<(int, int), GUIStyle>(); static readonly Dictionary<(string, int, bool), float> widths = new Dictionary<(string, int, bool), float>();
        static readonly List<Texture2D> made = new List<Texture2D>(); static readonly GUIContent words = new GUIContent();

        /// <summary>At the start of every OnGUI: everything is painted anew when the screen has changed its size.</summary>
        public static void Begin()
        {
            if (wide != Screen.width || tall != Screen.height)
            {
                wide = Screen.width; tall = Screen.height; U = Mathf.Min(wide / 390f, tall / 700f); if (wide > tall) U = Mathf.Min(tall / 400f, wide / 720f);
                foreach (var t in made) UnityEngine.Object.Destroy(t); made.Clear(); plates.Clear(); icons.Clear(); texts.Clear(); widths.Clear(); if (rubik == null) { rubik = Resources.Load<Font>("BattleSim/fonts/Rubik"); nunito = Resources.Load<Font>("BattleSim/fonts/Nunito"); }
            }
            W = wide / U; H = tall / U; var s = Screen.safeArea; Safe = new Rect(s.x / U, (tall - s.y - s.height) / U, s.width / U, s.height / U); budget = 3;
        }
        static Rect Px(Rect r) { float x = Mathf.Round(r.x * U), y = Mathf.Round(r.y * U); return new Rect(x, y, Mathf.Round(r.xMax * U) - x, Mathf.Round(r.yMax * U) - y); }

        /* ---- plates ---- */
        static Paintbox.Plate Of(Kind k, bool down)
        {
            var p = new Paintbox.Plate { Round = 13, Edge = 2, Lip = 4, Down = down }; void C(int top, int bottom, int foot, double shine = .35) { p.Top = top; p.Bottom = bottom; p.Foot = foot; p.Shine = shine; }
            switch (k)
            {
                case Kind.Blue: C(0x62adff, 0x2f72e6, 0x1d4aa3); break; case Kind.Green: C(0x6ad873, 0x2f9e44, 0x1f7031); break; case Kind.Gold: C(0xffd860, 0xf5a422, 0xc0760e); break; case Kind.Red: C(0xff8585, 0xdb4343, 0x9c2626); break; case Kind.Grey: C(0xaab5ca, 0x7f8ba5, 0x5a657e); break;
                case Kind.Cyan: C(0x5fdcee, 0x1fa3c4, 0x14748f); break; case Kind.Violet: C(0xc39bff, 0x8a55dd, 0x5f35a3); break; case Kind.Card: C(0xffffff, 0xe6edf9, 0xaab9d6, 0); break; case Kind.CardOn: C(0xfffdf0, 0xffefb8, 0xe0a92e, 0); p.Ring = 2.5; break; case Kind.Cream: C(0xfffdf7, 0xf6efde, 0xcdbf9c, 0); p.Round = 15; break;
                case Kind.Dark: C(0x3a5796, 0x263c70, 0x182a52, .22); break; case Kind.Level: C(0x4a7ad6, 0x3058b0, 0x1f3a78, .25); p.Round = 15; break; case Kind.Hot: C(0x5590f2, 0x3363c4, 0x1f3a78, .3); p.Round = 15; p.Ring = 2.5; break; case Kind.Shut: C(0x929db4, 0x737e96, 0x525c72, .2); p.Round = 15; break;
                case Kind.Slot: C(0x6cc04a, 0x3f9430, 0x2a6a20); p.Round = 11; break; case Kind.Pit: C(0x20345f, 0x2a4274, 0x2a4274, 0); p.Lip = 0; p.Edge = 0; p.Round = 9; p.Clear = .8; break; case Kind.Veil: C(0x0c1630, 0x0c1630, 0x0c1630, 0); p.Lip = p.Edge = 0; p.Round = 1; p.Clear = .62; break; case Kind.Frame: p.Hollow = true; p.Lip = 0; p.Edge = 3; p.EdgeRgb = 0xffffff; p.Round = 18; break;
            }
            p.Round *= U; p.Edge *= U; p.Lip *= U; p.Ring *= U; return p;
        }
        static Texture2D Texture(Picture p, bool mips = false) { var t = new Texture2D(p.W, p.H, TextureFormat.RGBA32, mips) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave }; t.SetPixelData(p.Px, 0); t.Apply(mips, true); return t; }
        static GUIStyle Plate(Kind k, bool press)
        {
            if (plates.TryGetValue((k, press), out var s) && s.normal.background != null) return s; var p = Of(k, false); var up = Texture(Paintbox.Paint(p)); made.Add(up); int ring = Mathf.RoundToInt((float)p.Ring);
            s = new GUIStyle { border = new RectOffset(p.Side, p.Side, p.Above, p.Below), overflow = new RectOffset(ring, ring, ring, ring) }; s.normal.background = up; if (press) { p.Down = true; var d = Texture(Paintbox.Paint(p)); made.Add(d); s.active.background = d; s.hover.background = up; }
            return plates[(k, press)] = s;
        }
        public static void Panel(Rect r, Kind k) => GUI.Box(Px(r), "", Plate(k, false));
        /// <summary>A plain strip of colour, such as the health of a fighter.</summary>
        public static void Bar(Rect r, int rgb, float alpha = 1) { if (Event.current.type != EventType.Repaint) return; var old = GUI.color; var c = BattleView.Hex(rgb); c.a = alpha; GUI.color = c; GUI.DrawTexture(Px(r), Texture2D.whiteTexture); GUI.color = old; }
        public static void Shade() => GUI.Box(new Rect(0, 0, wide, tall), "", Plate(Kind.Veil, false));

        /// <summary>A plate that can be pressed, with an icon and words on it.</summary>
        /// <summary>A button has been pressed since this was last put out: it clicks.</summary>
        public static bool Pressed;
        public static bool Button(Rect r, string text, Kind k, float size = 15, string icon = null, float iconSize = 0)
        {
            bool hit = GUI.Button(Px(r), "", Plate(k, true)); if (hit) Pressed = true; bool light = k == Kind.Card || k == Kind.CardOn || k == Kind.Cream; float w = r.width, h = r.height - 4;
            if (icon != null && string.IsNullOrEmpty(text)) { float s = iconSize > 0 ? iconSize : Mathf.Min(w, h) * .62f; Icon(new Rect(r.x + (w - s) / 2, r.y + (h - s) / 2, s, s), icon); return hit; }
            if (icon != null) { float s = iconSize > 0 ? iconSize : size * 1.5f, t = Mathf.Min(Wide(text, size), w - s - 14), x = r.x + (w - s - 6 - t) / 2; Icon(new Rect(x, r.y + (h - s) / 2, s, s), icon); if (light) Text(new Rect(x + s + 6, r.y, t + 4, h), text, size, Navy, TextAnchor.MiddleLeft); else Title(new Rect(x + s + 6, r.y, t + 4, h), text, size, White, TextAnchor.MiddleLeft); }
            else if (!string.IsNullOrEmpty(text)) { if (light) Text(new Rect(r.x + 4, r.y, w - 8, h), text, size, Navy); else Title(new Rect(r.x + 4, r.y, w - 8, h), text, size, White); }
            return hit;
        }
        /// <summary>A press on something already drawn.</summary>
        public static bool Tap(Rect r) => GUI.Button(Px(r), "", GUIStyle.none);

        /* ---- icons ---- */
        public static void Icon(Rect r, string name, float alpha = 1)
        {
            var q = Px(r); if (Event.current.type != EventType.Repaint) return; int size = Mathf.Max(8, Mathf.RoundToInt(q.width)); string key = name + size; if (!icons.TryGetValue(key, out var t) || t == null) { icons[key] = t = Texture(Paintbox.Icon(name, size)); made.Add(t); }
            var old = GUI.color; if (alpha < 1) GUI.color = new Color(1, 1, 1, alpha); GUI.DrawTexture(q, t); GUI.color = old;
        }
        /// <summary>An icon painted once, at so many units, and drawn at any size; flipped over sideways or upside down if need be.</summary>
        public static void Sprite(Rect r, string name, float painted, float alpha, bool flipX = false, bool flipY = false)
        {
            if (Event.current.type != EventType.Repaint || alpha <= 0) return; int size = Mathf.Max(8, Mathf.RoundToInt(painted * U)); string key = name + size; if (!icons.TryGetValue(key, out var t) || t == null) { icons[key] = t = Texture(Paintbox.Icon(name, size)); made.Add(t); }
            var old = GUI.color; GUI.color = new Color(1, 1, 1, alpha); GUI.DrawTextureWithTexCoords(new Rect(r.x * U, r.y * U, r.width * U, r.height * U), t, new Rect(flipX ? 1 : 0, flipY ? 1 : 0, flipX ? -1 : 1, flipY ? -1 : 1)); GUI.color = old;
        }
        /// <summary>A medal with what it is given for on it; one not yet won is dark.</summary>
        public static void Award(Rect r, Medals.Medal m, bool won, ArmyColours army)
        {
            Icon(r, won ? m.Plate : "noaward"); bool face = Array.IndexOf(Paintbox.Icons, m.Icon) < 0; float s = r.width * (face ? .6f : .5f), cx = r.center.x, cy = r.y + r.height * (face ? .44f : .447f); var q = new Rect(cx - s / 2, cy - s / 2, s, s); if (face) Face(q, m.Icon, army, won ? 1 : .45f); else Icon(q, m.Icon, won ? 1 : .45f);
        }
        /// <summary>Three stars, so many of them won; the middle one may stand higher.</summary>
        public static void Stars(Rect r, int won, float raise = 0) { float s = r.width / 3; for (int i = 0; i < 3; i++) Icon(new Rect(r.x + i * s, r.y - (i == 1 ? raise : 0), s, s), i < won ? "star" : "nostar"); }

        /* ---- words ---- */
        static GUIStyle Style(float size, TextAnchor a, bool body, bool wrap)
        {
            int px = Mathf.Max(6, Mathf.RoundToInt(size * U)), kind = (int)a | (body ? 16 : 0) | (wrap ? 32 : 0); if (texts.TryGetValue((px, kind), out var s)) return s;
            return texts[(px, kind)] = new GUIStyle { font = body ? nunito : rubik, fontSize = px, alignment = a, wordWrap = wrap, richText = true, clipping = TextClipping.Overflow };
        }
        /// <summary>body: the lighter face, for sentences.</summary>
        public static void Text(Rect r, string s, float size, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool body = false, bool wrap = false)
        {
            if (Event.current.type != EventType.Repaint) return; var st = Style(size, a, body, wrap); st.normal.textColor = c; GUI.Label(Px(r), Plain(s), st);
        }
        /// <summary>With a dark outline and a little shadow under it.</summary>
        public static void Title(Rect r, string s, float size, Color c, TextAnchor a = TextAnchor.MiddleCenter, float edge = 0, Color? rim = null)
        {
            if (Event.current.type != EventType.Repaint) return; if (edge <= 0) edge = Mathf.Max(.8f, size * .075f); s = Plain(s); int n = size > 24 ? 12 : 8; var st = Style(size, a, false, false); st.normal.textColor = rim ?? Navy; var q = Px(r); float e = edge * U;
            for (int i = 0; i < n; i++) { float t = i * Mathf.PI * 2 / n; GUI.Label(new Rect(q.x + Mathf.Cos(t) * e, q.y + Mathf.Sin(t) * e, q.width, q.height), s, st); } if (size > 13) GUI.Label(new Rect(q.x, q.y + e * 2, q.width, q.height), s, st); st.normal.textColor = c; GUI.Label(q, s, st);
        }
        /// <summary>The same, larger or smaller than it is by k, growing from its middle (without new letters for every size on the way).</summary>
        public static void Swell(Rect r, string s, float size, Color c, float k, float clear, Color rim)
        {
            if (Event.current.type != EventType.Repaint) return; var was = GUI.matrix; var old = GUI.color; GUI.color = new Color(1, 1, 1, clear); GUIUtility.ScaleAroundPivot(new Vector2(k, k), r.center * U); Title(r, s, size, c, TextAnchor.MiddleCenter, 2.4f, rim); GUI.matrix = was; GUI.color = old;
        }
        public static float Wide(string s, float size, bool body = false)
        {
            int px = Mathf.Max(6, Mathf.RoundToInt(size * U)); if (widths.TryGetValue((s, px, body), out var w)) return w; if (widths.Count > 900) widths.Clear(); words.text = Plain(s); return widths[(s, px, body)] = Style(size, TextAnchor.UpperLeft, body, false).CalcSize(words).x / U;
        }
        /// <summary>How high the words stand in a column so wide.</summary>
        public static float Tall(string s, float size, float width, bool body = true)
        {
            int px = Mathf.Max(6, Mathf.RoundToInt(size * U)); var key = (s + "\t" + Mathf.RoundToInt(width), px, body); if (widths.TryGetValue(key, out var h)) return h; if (widths.Count > 900) widths.Clear(); words.text = Plain(s); return widths[key] = Style(size, TextAnchor.UpperLeft, body, true).CalcHeight(words, width * U) / U;
        }

        static readonly Dictionary<char, string> marks = new Dictionary<char, string> { ['★'] = "star", ['☆'] = "nostar", ['✦'] = "spark", ['❤'] = "heart", ['⚔'] = "swords", ['¤'] = "coin" };
        /// <summary>One line in which ★ ☆ ✦ ❤ ⚔ and ¤ (a coin) are drawn as icons.</summary>
        public static void Line(Rect r, string s, float size, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool body = false)
        {
            if (Event.current.type != EventType.Repaint) return; float all = 0; var bits = Bits(s); foreach (var (t, i) in bits) all += i ? size * 1.22f : Wide(t, size, body); float x = r.x, k = (int)a % 3; if (k == 1) x += (r.width - all) / 2; else if (k == 2) x += r.width - all;
            foreach (var (t, i) in bits) if (i) { float q = size * 1.28f; Icon(new Rect(x - size * .03f, r.y + (r.height - q) / 2, q, q), t); x += size * 1.22f; } else { float w = Wide(t, size, body); Text(new Rect(x, r.y, w + 4, r.height), t, size, c, TextAnchor.MiddleLeft, body); x += w; }
        }
        public static float LineWide(string s, float size, bool body = false) { float all = 0; foreach (var (t, i) in Bits(s)) all += i ? size * 1.22f : Wide(t, size, body); return all; }
        static readonly Dictionary<string, List<(string, bool)>> split = new Dictionary<string, List<(string, bool)>>();
        static List<(string text, bool icon)> Bits(string s)
        {
            if (split.TryGetValue(s, out var l)) return l; if (split.Count > 500) split.Clear(); l = new List<(string, bool)>(); var b = new StringBuilder(); void Flush() { if (b.Length > 0) l.Add((b.ToString(), false)); b.Clear(); }
            foreach (char ch in s) if (marks.TryGetValue(ch, out var m)) { Flush(); l.Add((m, true)); } else b.Append(ch); Flush(); return split[s] = l;
        }

        static readonly System.Text.RegularExpressions.Regex order = new System.Text.RegularExpressions.Regex("(приказ(?:ом)?) 🚩");
        static readonly Dictionary<string, string> plain = new Dictionary<string, string>();
        /// <summary>Without the signs the game's faces have no picture for (emoji look different on every phone, or are missing).</summary>
        public static string Plain(string s)
        {
            if (string.IsNullOrEmpty(s)) return ""; bool ok = true; foreach (char c in s) if (Odd(c)) { ok = false; break; } if (ok) return s; if (plain.TryGetValue(s, out var p)) return p; if (plain.Count > 500) plain.Clear();
            string q = order.Replace(s.Replace("💰", "золота").Replace("(🚩)", "(флажок)"), "$1 «Стоять»"); // the signs that stand for a word
            var b = new StringBuilder(); foreach (char c in q) if (!Odd(c)) { if (c == ' ' && (b.Length == 0 || b[b.Length - 1] == ' ' || b[b.Length - 1] == '\n')) continue; b.Append(c); } return plain[s] = b.ToString().Trim();
        }
        static bool Odd(char c) => char.IsSurrogate(c) || c >= 0x2190 && c != 0x2212 && c != 0x2248 && c != 0x2264 && c != 0x2265 || c == 0x200d;

        /* ---- portraits ---- */
        static Portraits faces; static readonly Dictionary<(string, int), Texture2D> painted = new Dictionary<(string, int), Texture2D>(); static int budget;
        /// <summary>A fighter's portrait in an army's colours. Each is painted when first seen, a few in a frame.</summary>
        public static void Face(Rect r, string id, ArmyColours army, float alpha = 1)
        {
            if (Event.current.type != EventType.Repaint) return; if (faces == null) { var f = Resources.Load<TextAsset>("BattleSim/portraits"); if (f == null) return; faces = Portraits.Read(f.bytes); }
            if (!painted.TryGetValue((id, army.Key), out var t) || t == null)
            {
                if (budget <= 0 || !faces.Has(id)) return; budget--; int n = faces.Size; int C(Color32 c) => c.r << 16 | c.g << 8 | c.b; t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, mipMapBias = -.4f, hideFlags = HideFlags.HideAndDontSave };
                t.SetPixelData(faces.Paint(id, C(army.Main), C(army.Dark), C(army.Light)), 0); t.Apply(true, true); painted[(id, army.Key)] = t;
            }
            var old = GUI.color; if (alpha < 1) GUI.color = new Color(1, 1, 1, alpha); GUI.DrawTexture(Px(r), t); GUI.color = old;
        }
        public static bool HasFace(string id) => faces == null || faces.Has(id);
        /// <summary>Lets go of a colour's portraits when the army has changed its own.</summary>
        public static void Forget(ArmyColours army) { foreach (var k in new List<(string, int)>(painted.Keys)) if (k.Item2 == army.Key) { UnityEngine.Object.Destroy(painted[k]); painted.Remove(k); } }

        public static void Group(Rect r) => GUI.BeginGroup(Px(r)); public static void Ungroup() => GUI.EndGroup();
        /// <summary>The pointer, in units.</summary>
        public static Vector2 At => Event.current.mousePosition / U;
    }

    /// <summary>A list pushed along with a finger (or the wheel), which glides on when let go. A push is never a press on what lies in the list.</summary>
    sealed class Swipe
    {
        public float At; float from, fromAt, speed, last, lastT, want = -1; bool down, moved; int frame;

        /// <summary>Opens the list: what follows is drawn from (0, 0) of its content, less At. Close with End.</summary>
        public void Begin(Rect area, float content, bool across)
        {
            float view = across ? area.width : area.height, most = Mathf.Max(0, content - view); var e = Event.current; var q = Ui.At; float p = across ? q.x : q.y;
            if (e.type == EventType.MouseDown && area.Contains(q)) { down = true; moved = false; from = last = p; fromAt = At; speed = 0; want = -1; lastT = Time.unscaledTime; }
            else if (e.type == EventType.MouseDrag && down)
            {
                if (!moved && Mathf.Abs(p - from) > 7) { moved = true; from = p; GUIUtility.hotControl = 0; }
                if (moved) { At = fromAt + from - p; float t = Time.unscaledTime - lastT; if (t > 0) { speed = Mathf.Lerp(speed, (last - p) / t, .5f); lastT = Time.unscaledTime; last = p; } e.Use(); }
            }
            else if (e.type == EventType.MouseUp && down) { down = false; if (moved) { if (Time.unscaledTime - lastT > .1f) speed = 0; e.Use(); } }
            else if (e.type == EventType.ScrollWheel && area.Contains(q)) { At += e.delta.y * 24; want = -1; e.Use(); }
            else if (e.type == EventType.Repaint && !down && Time.frameCount != frame)
            {
                frame = Time.frameCount; float dt = Mathf.Min(.05f, Time.unscaledDeltaTime); if (want >= 0) { At = Mathf.Lerp(At, Mathf.Min(want, most), 1 - Mathf.Exp(-dt * 12)); if (Mathf.Abs(At - Mathf.Min(want, most)) < .5f) want = -1; } else if (Mathf.Abs(speed) > 4) { At += speed * dt; speed *= Mathf.Exp(-dt * 3.2f); }
            }
            float to = Mathf.Clamp(At, 0, most); if (to != At && !down) speed = 0; At = to; Ui.Group(area);
        }
        public void End() => Ui.Ungroup();
        /// <summary>Glides there.</summary>
        public void Go(float at) { want = Mathf.Max(0, at); speed = 0; }
        public void Reset() { At = speed = 0; want = -1; down = false; }
    }
}
