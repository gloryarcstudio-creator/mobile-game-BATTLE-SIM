using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>The battle as it goes: its speed and pause, the slow end, the same battle once more, and the fighter the camera goes after.</summary>
    public sealed partial class BattleView
    {
        /// <summary>After the slow end the battle's own time goes on for so long: what flies lands, whoever was thrown comes down.</summary>
        const float Settling = 2.5f, Banner = .9f; const string HintKey = "battlesim-fhint";
        readonly Pace pace = new Pace(); readonly ConfettiView party = new ConfettiView();
        Muster muster; // the victors run together
        double acc; int verdict = -1; float flow, introT, shownTime;
        /// <summary>What the battle was made of, to see it again just as it was: its seed and the rush's gifts.</summary>
        uint battleSeed; Dictionary<string, int> battleBoons; bool replaying;
        /// <summary>The fighter the camera goes after, and for how long it stays with him once he has fallen; whether every control is hidden for a picture.</summary>
        Fighter follow; float followLeft; bool bare; Vector2 tapFrom; bool tapping;

        void Fight(bool again)
        {
            mode = Mode.Battle; rig.Reset(); replaying = again; var ranks = again ? new List<FighterFigure>() : placed.ToList(); foreach (var f in ranks) f.transform.SetParent(null, true); Unplace(again); // those who stood there go into the battle themselves
            zoneMark.gameObject.SetActive(false); ClearBattle();
            if (easeOn && ease.Begin()) KeepEase();
            battle = new Battle(GameDataLoader.Data, battleSeed) { Cues = new List<string>(), Shouts = shoutsOn ? new List<Shout>() : null, BothMine = level.IsSandbox };
            foreach (var p in battleSetup) battle.Add(p); Rush.ApplyBoons(battle, battleBoons); // the run's gifts, once everyone stands
            for (int i = 0; i < ranks.Count; i++) { if (i < battle.Fighters.Count && ranks[i].Army == (battle.Fighters[i].Team == 0 ? Blue : Red).Key && ranks[i].Enlist(battle.Fighters[i], root)) figures[battle.Fighters[i]] = ranks[i]; else if (i >= battle.Fighters.Count && ranks[i].Type == "hound") { ranks[i].transform.SetParent(root, true); kennel.Add(ranks[i]); } else ranks[i].Retire(); }
            pace.Begin(); acc = 0; verdict = -1; muster = null; introT = Banner; toastFor = 0; shownFor = shownTime = 0; resultTo = 1; sumOpen = false; herald.Clear(); sounds.Play("horn"); Buzz.Start(); sounds.Tune("battle");
        }
        void Again() => Fight(true);

        void StepBattle()
        {
            float raw = Mathf.Min(Time.deltaTime, .1f); flow = (float)pace.Pass(raw, battle);
            if (introT > 0 && !pace.Paused) introT -= raw;
            if (!pace.Decided || pace.Since < Pace.Finale + Settling)
            {
                acc += flow; int steps = 0; while (acc >= Battle.Step && steps < 12) { battle.Tick(); acc -= Battle.Step; steps++; if (!pace.Decided && battle.Finished) { Decided(); break; } }
                if (steps == 12) acc = 0; // a long frame: let the battle fall behind rather than stall the phone
            }
            Buzz.Feel(battle.Cues); sounds.Play(battle.Cues); if (battle.Shouts != null) herald.Hear(battle.Shouts); if (!pace.Paused) herald.Step(raw);
            if (follow != null && (follow.Dead || follow.Removed) && (followLeft -= raw) <= 0) follow = null;
            if (!pace.Paused && !replaying && battle.Time > 2.5 && !hinted && !coach.On) { hinted = true; if (PlayerPrefs.GetString(HintKey, "") == "") { Keep(HintKey, true); Toast("Коснись бойца, и камера пойдёт за ним", 3.2f); } }
            SyncFighters();
        }
        bool hinted;

        void Decided()
        {
            introT = 0; verdict = battle.Verdict(); shownTime = (float)battle.Time; battle.Decide(); battle.Peace = true; battle.Shouts?.Clear(); herald.Clear(); pace.Decide(); follow = null; rig.Reset(); sounds.Tune("calm", 4); // the drums stop for the win or the loss, then the calm tune comes back
            if (verdict == 0) party.Burst(level.IsSandbox ? "confetti" : shop.Fx, Blue.Main.r << 16 | Blue.Main.g << 8 | Blue.Main.b, Camera.main);
        }

        /// <summary>To the end of the battle at once (when it is seen for the second time).</summary>
        void Skip()
        {
            pace.Paused = false; for (int i = 0; i < 60 * 200 && !battle.Finished; i++) battle.Tick(); battle.Cues.Clear(); battle.Shouts?.Clear(); herald.Clear(); battle.Halt = 0; fxs.Clear(); if (!pace.Decided) Decided(); pace.Finish();
        }

        void OnApplicationPause(bool away) { if (away) Rest(); }
        void OnApplicationFocus(bool here) { if (!here && Application.isMobilePlatform) Rest(); }
        /// <summary>The battle waits while the player is away.</summary>
        void Rest() { if (mode == Mode.Battle && battle != null && !pace.Decided) pace.Paused = true; }

        /// <summary>Whoever stands under the finger: the camera goes after him, or lets him go if nobody does.</summary>
        void Pick(Vector2 gui)
        {
            var cam = Camera.main; Fighter best = null; float near = 40 * Ui.U; foreach (var u in battle.Fighters)
            {
                if (u.Dead || u.Removed || u.Under || u.Y < -1) continue; var p = cam.WorldToScreenPoint(new Vector3((float)u.X, (float)u.Y + .8f * (float)u.Def.Radius / .45f, (float)u.Z)); if (p.z <= 0) continue;
                float d = Vector2.Distance(new Vector2(p.x, Screen.height - p.y), gui); if (d < near) { near = d; best = u; }
            }
            follow = best == follow ? null : best; followLeft = 1.6f; rig.Reset(); if (follow != null) { toastFor = 0; sounds.Play("pop"); }
        }

        /* ---- its screen ---- */

        void BattleGUI()
        {
            var s = Ui.Safe; var e = Event.current; float w = Mathf.Min(s.width - 130, 260), x = s.center.x - w / 2, y = s.y + 8, foot = s.yMax - 58;
            if (bare) { if (Ui.Tap(new Rect(0, 0, Ui.W, Ui.H))) bare = false; return; } // the whole screen brings the controls back
            int b = battle.Standing(0).n, r = battle.Standing(1).n; float time = pace.Decided ? shownTime : (float)battle.Time;
            // the balance of the two armies
            Ui.Panel(new Rect(x, y, w, 40), Ui.Kind.Dark); { int n0 = Math.Max(1, battleSetup.Count(u => u.Team == 0)), n1 = Math.Max(1, battleSetup.Count(u => u.Team == 1)); float inner = w - 12, k = b + r == 0 ? .5f : Mathf.Clamp((float)(b / (double)n0 / (b / (double)n0 + r / (double)n1)), .14f, .86f); if (b == 0) k = 0; if (r == 0) k = 1; bar = Mathf.Lerp(bar, k, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 4)); if (e.type == EventType.Repaint) { float px = inner * bar; if (px > 24) Ui.Panel(new Rect(x + 6, y + 5, px, 27), Ui.Kind.Blue); if (inner - px > 24) Ui.Panel(new Rect(x + 6 + px, y + 5, inner - px, 27), Ui.Kind.Red); } Ui.Title(new Rect(x + 16, y + 4, 60, 26), b.ToString(), 17, Ui.White, TextAnchor.MiddleLeft); Ui.Title(new Rect(x + w - 76, y + 4, 60, 26), r.ToString(), 17, Ui.White, TextAnchor.MiddleRight); }
            Ui.Icon(new Rect(s.center.x - 14, y + 4, 29, 29), "swords"); Ui.Title(new Rect(s.center.x - 80, y + 38, 160, 20), (replaying ? "Повтор · " : "") + $"{(int)time / 60}:{(int)time % 60:00}", 13, Ui.White);
            if (pace.Done) { ResultGUI(); return; }
            if (introT > 0 && !pace.Paused) { float t = 1 - introT / Banner, k = t < .2f ? Mathf.Lerp(1.7f, 1, t / .2f) : 1; Ui.Swell(new Rect(0, Ui.H * .36f, Ui.W, 70), replaying ? "Повтор" : "В бой!", 46, Ui.White, k, Mathf.Clamp01(t / .15f) * Mathf.Clamp01((1 - t) / .25f), Hex(0x7a2a12)); }
            else if (herald.Speaking && !pace.Paused) // a bright moment
            {
                float size = Mathf.Min(28, (Ui.W - 40) / Mathf.Max(1, Ui.Wide(herald.Text, 28)) * 28), h = size * 1.5f, at = Ui.H * (Ui.W > Ui.H ? .235f : .24f) - h * (.5f + (float)herald.Lift);
                Ui.Swell(new Rect(0, at, Ui.W, h), herald.Text, size, Ui.White, (float)herald.Size, (float)herald.Clear01, herald.Team == 0 ? (Color)Blue.Dark : herald.Team == 1 ? (Color)Red.Dark : Hex(0x5a4a32));
            }
            if (pace.Decided) { if (Ui.Tap(new Rect(0, 0, Ui.W, Ui.H))) pace.Finish(); return; } // a touch, and the result is there
            if (replaying) { if (Ui.Button(new Rect(s.x + 10, y, 46, 46), "", Ui.Kind.Dark, 15, "fastest", 26)) { Skip(); return; } }
            else if (!rushOn && Ui.Button(new Rect(s.x + 10, y, 46, 46), "", Ui.Kind.Dark, 15, "white", 26)) { ToPlacement(); return; } // a rush wave is fought to the end
            double v = pace.Speed; speedAt = new Rect(s.xMax - 56, y, 46, 46); if (Ui.Button(speedAt, v < 1 ? "" : "×" + (int)v, v < 1 ? Ui.Kind.Blue : v > 1 ? Ui.Kind.Gold : Ui.Kind.Dark, 17, v < 1 ? "snail" : null, 29)) { pace.Next(); coach.SpeedPressed(); }
            if (Ui.Button(new Rect(s.xMax - 56, y + 52, 46, 46), "", Ui.Kind.Dark, 15, pace.Paused ? "slow" : "pause", 26)) pace.Paused = !pace.Paused;
            bool low = false; if (pace.Paused)
            {
                Ui.Swell(new Rect(0, Ui.H * .24f, Ui.W, 60), "Пауза", 38, Ui.White, 1, 1, Hex(Paintbox.Navy)); low = true;
                if (Ui.Button(new Rect(s.center.x - 110, foot - 6, 162, 52), "Дальше", Ui.Kind.Green, 18, "next")) pace.Paused = false; if (Ui.Button(new Rect(s.center.x + 60, foot - 6, 50, 52), "", Ui.Kind.Blue, 15, "camera", 30)) { bare = true; toastFor = 0; return; }
            }
            else if (follow != null) { low = true; Chip(new Rect(s.center.x - 124, foot - 4, 248, 52)); }
            else if (rig.Taken) { low = true; if (Ui.Button(new Rect(s.center.x - 92, foot, 184, 46), "Следить за боем", Ui.Kind.Blue, 14, "eye")) rig.Reset(); } // the camera back to its own work
            var p = Ui.At; if (p.y <= y + 52 || p.x > s.xMax - 60 && p.y < y + 104 || low && p.y >= foot - 8) { tapping = false; return; }
            if (e.type == EventType.MouseDown) { tapping = true; tapFrom = e.mousePosition; } else if (e.type == EventType.MouseDrag && Vector2.Distance(tapFrom, e.mousePosition) > 11 * Ui.U) tapping = false; else if (e.type == EventType.MouseUp && tapping) { tapping = false; Pick(e.mousePosition); return; }
            if (!tapping || e.type != EventType.MouseDrag) rig.Hand(e, Camera.main);
        }
        float bar = .5f;

        /// <summary>Whom the camera goes after: his face, his health and how many he has beaten. A touch lets him go.</summary>
        void Chip(Rect r)
        {
            var u = follow; bool gone = u.Dead || u.Removed; Ui.Panel(r, Ui.Kind.Dark); Ui.Face(new Rect(r.x + 7, r.y + 4, 40, 40), u.Def.Id, u.Team == 0 ? Blue : Red, gone ? .5f : 1); float x = r.x + 54, w = r.width - 100;
            Ui.Text(new Rect(x, r.y + 3, w - 34, 22), u.Def.Name, Mathf.Min(14, (w - 36) / Mathf.Max(1, Ui.Wide(u.Def.Name, 14)) * 14), Ui.White, TextAnchor.MiddleLeft); if (u.Kills > 0) { Ui.Icon(new Rect(x + w - 30, r.y + 5, 17, 17), "swords"); Ui.Text(new Rect(x + w - 12, r.y + 3, 24, 22), u.Kills.ToString(), 14, Ui.Gold, TextAnchor.MiddleLeft); }
            Ui.Panel(new Rect(x, r.y + 26, w, 15), Ui.Kind.Pit); float k = gone ? 0 : Mathf.Clamp01((float)(u.Hp / u.MaxHp)), px = w * k; if (px > 9) Ui.Bar(new Rect(x, r.y + 26, px, 15), k > .5f ? 0x5ee07a : k > .25f ? 0xffc93c : 0xf0665b); if (gone) Ui.Text(new Rect(x, r.y + 25, w, 15), "пал в бою", 11, Ui.Pale);
            if (Ui.Button(new Rect(r.xMax - 42, r.y + 5, 36, 38), "", Ui.Kind.Blue, 14, "eye", 24)) { follow = null; rig.Reset(); }
        }
    }
}
