using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>The first battle's lesson on the screen: a hand that points, a word beside it, and light on what matters. When to say what is in Core/Coach.cs.</summary>
    public sealed partial class BattleView
    {
        const string LessonKey = "battlesim-tut"; readonly Coach coach = new Coach();
        /// <summary>Where the first card, «В бой!» and the speed button stand (units), noted as they are drawn; the free field between the top and the cards.</summary>
        Rect cardAt, goAt, speedAt, fieldAt;

        /// <summary>Only on the campaign's first level, and only until a battle has been reached or a star won.</summary>
        void BeginLesson()
        {
            coach.Stop(); if (levelIdx != 0 || dailyDay != null || rushOn || raceOn || level.IsSandbox || campaign.Total > 0 || PlayerPrefs.GetString(LessonKey, "") != "") return;
            toastFor = 0; erase = false; selected = FirstCard; folded = true; coach.Begin(); // folded: the notes leave more of the field free
        }
        string FirstCard => cards.Contains("brawler") ? "brawler" : cards[0];

        void StepLesson(float dt)
        {
            if (!coach.On) return; if (mode == Mode.Place) { int blue = army.Units.Count(u => u.Team == 0); coach.Place(dt, blue, level.Budget - army.Spent >= 2 * Cheapest(), selected == FirstCard, erase, stroke != null); }
            else if (mode == Mode.Battle && battle != null) { if (!pace.Paused) coach.Battle(dt, battle.Time, pace.Decided); } else coach.Stop();
            if (coach.Done) KeepLesson();
        }
        void KeepLesson() { if (PlayerPrefs.GetString(LessonKey, "") == "") Keep(LessonKey, true); }

        /// <summary>Before the rest of the screen: «Пропустить», and the touch that ends the look at the enemy.</summary>
        void LessonFirst()
        {
            if (!coach.Teaching) return; var e = Event.current;
            if (Ui.Button(SkipAt, "Пропустить", Ui.Kind.Card, 13)) { coach.Skip(); KeepLesson(); if (army.Units.All(u => u.Team != 0)) Toast("Веди пальцем по синей зоне, чтобы расставить армию", 2.6f); return; }
            if (e.type == EventType.MouseDown && coach.Touch() && fieldAt.Contains(Ui.At)) e.Use(); // a touch on a button presses it as well
        }
        static Rect SkipAt => new Rect(Ui.Safe.xMax - 10 - 116, Ui.Safe.y + 62, 116, 38);

        /// <summary>A point of the field on the screen, in units.</summary>
        static Vector2 OnScreen(double x, double y, double z) { var p = Camera.main.WorldToScreenPoint(new Vector3((float)x, (float)y, (float)z)); return new Vector2(p.x, Screen.height - p.y) / Ui.U; }
        static Coach.Box BoxOf(Rect r) => new Coach.Box(r.x, r.y, r.xMax, r.yMax);
        static Coach.Box BoxOf(IEnumerable<Vector2> pts, float pad) { var b = new Coach.Box(1e9, 1e9, -1e9, -1e9); foreach (var p in pts) b = b.With(new Coach.Box(p.x - pad, p.y - pad, p.x + pad, p.y + pad)); return b; }

        void LessonGUI()
        {
            if (!coach.On || coach.Now == Coach.Step.Wait || Event.current.type != EventType.Repaint) return; float H = Ui.H, W = Ui.W; Coach.Box area; Vector2 tip; Vector2 a = default, b = default; bool line = false; var now = coach.Now;
            if (now == Coach.Step.Paint)
            {
                var z = Battle.Map.Zones[0]; double row = Coach.Row(z.Z0, z.Z1, coach.Second ? army.Units.Where(u => u.Team == 0).Select(u => u.Z).ToList() : null);
                a = OnScreen(z.X0 + 2, 0, row); b = OnScreen(z.X1 - 2, 0, row); area = BoxOf(new[] { OnScreen(z.X0, 0, z.Z0), OnScreen(z.X1, 0, z.Z0), OnScreen(z.X0, 0, z.Z1), OnScreen(z.X1, 0, z.Z1) }, 0); tip = (a + b) / 2; line = true;
            }
            else if (now == Coach.Step.Enemy) { area = BoxOf(army.Units.Where(u => u.Team == 1).SelectMany(u => new[] { OnScreen(u.X, 0, u.Z), OnScreen(u.X, 1.7, u.Z) }), 16); tip = new Vector2((float)(area.L + area.R) / 2, (float)(area.T + area.B) / 2); }
            else { var r = now == Coach.Step.Card ? cardAt : now == Coach.Step.Go ? goAt : speedAt; area = BoxOf(r); tip = now == Coach.Step.Card ? r.center : new Vector2(r.x + r.width * (r.center.x > W * .62f ? .8f : .2f), r.y + r.height * (r.center.y + 74 > H ? .3f : .7f)); } // on a button: at its edge, off the words

            if (now == Coach.Step.Enemy) // everything else goes dark
            {
                float l = (float)area.L, t = (float)area.T, r = (float)area.R, bot = (float)area.B; void Dark(float x, float y, float x1, float y1) { if (x1 > x && y1 > y) Ui.Bar(new Rect(x, y, x1 - x, y1 - y), 0x0e1828, .45f); }
                Dark(0, 0, W, t); Dark(0, t, l, bot); Dark(r, t, W, bot); Dark(0, bot, W, H); Ui.Panel(new Rect(l - 3, t - 3, r - l + 6, bot - t + 6), Ui.Kind.Frame);
            }
            bool up = tip.y + 74 > H, left = tip.x > W * .62f; float clear = 1, size = 1; Coach.Box Hand(Vector2 p) => new Coach.Box(p.x + (left ? -50 : -18), p.y + (up ? -74 : -6), p.x + (left ? 18 : 50), p.y + (up ? 6 : 74)); // the hand's body lies on the roomier side of its fingertip
            var keep = line ? area.With(Hand(a)).With(Hand(b)) : area.With(Hand(tip)); bool busy = stroke != null; // the field is left clear while the player's own finger is on it
            if (line)
            {
                var (at, seen, press) = Coach.Swipe(coach.Age); clear = (float)seen; size = (float)press; tip = Vector2.Lerp(a, b, (float)at);
                if (!busy) { int n = Mathf.Max(2, (int)((b - a).magnitude / 13)); for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(a, b, i / (float)n); Ui.Sprite(new Rect(p.x - 3, p.y - 3, 6, 6), "dot", 12, .9f); } n = Mathf.Max(1, (int)((tip - a).magnitude / 4)); for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(a, tip, i / (float)n); Ui.Sprite(new Rect(p.x - 5, p.y - 5, 10, 10), "dot", 12, clear * .4f); } }
            }
            else { float p = (float)(coach.Age % 1.3 / 1.3); size = 1 - .16f * Mathf.Clamp01(Mathf.Min(p / .3f, (1 - p) / .5f)); if (p > .28f) { float q = (p - .28f) / .72f, w = 44 * Mathf.Lerp(.3f, 1.5f, q); Ui.Sprite(new Rect(tip.x - w / 2, tip.y - w / 2, w, w), "ring", 44, 1 - q); } }
            if (!busy) { float s = 80 * size, fx = 7 / 24f * s, fy = 1.6f / 24 * s; Ui.Sprite(new Rect(tip.x - (left ? s - fx : fx), tip.y - (up ? s - fy : fy), s, s), "finger", 80, clear, left, up); }

            // the word, beside it all
            const float word = 16; float most = Mathf.Min(290, W - 32), tw = Mathf.Min(most - 28, Ui.Wide(coach.Text, word) + 2), th = Ui.Tall(coach.Text, word, tw, false), bw = tw + 28, bh = th + (coach.Teaching ? 34 : 20); var room = coach.Teaching ? new Coach.Box(8, SkipAt.yMax + 8, W - 8, fieldAt.yMax - 6) : new Coach.Box(8, Ui.Safe.y + 62, W - 8, H - 70);
            var (x0, y0) = Coach.Beside(keep, room, bw, bh); float grow = Mathf.Clamp01((float)coach.Age / .22f); var card = new Rect((float)x0, (float)y0 + (1 - grow) * 14, bw, bh); Ui.Panel(card, Ui.Kind.Cream); Ui.Text(new Rect(card.x + 14, card.y + 8, tw, th), coach.Text, word, Ui.Navy, TextAnchor.MiddleCenter, false, true);
            if (coach.Teaching) for (int i = 0; i < 4; i++) { float s = i <= coach.Number ? 12 : 9; Ui.Sprite(new Rect(card.center.x - 21 + i * 14 - s / 2, card.y + th + 17.5f - s / 2, s, s), i <= coach.Number ? "coin" : "pip", 14, 1); }
        }
    }
}
