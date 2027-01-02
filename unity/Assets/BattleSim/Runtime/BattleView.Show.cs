using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>Beside the fighters' book: whoever is read about fights in earnest, a few of his kind against those he beats.</summary>
    public sealed partial class BattleView
    {
        /// <summary>Who is shown, who is to be shown next and since when, how often he has fought, how long this battle has been over.</summary>
        string showOf, showNext, showFoe; float showSince, showOver; int showRound, showWon = -1;
        bool Showing => mode == Mode.Codex && battle != null;
        /// <summary>Where the camera looks, and how far to either side it sees.</summary>
        float showX, showZ, showWide = 5;

        /// <summary>From the book, every frame: he is the one read about. The battle changes once the list has come to rest.</summary>
        void Show(string id) { if (id != showNext) { showNext = id; showSince = Time.unscaledTime; } }

        void StepShow()
        {
            if (showNext == null) return;
            if (showNext != showOf && (showOf == null || Time.unscaledTime - showSince > .3f)) { showOf = showNext; showRound = 0; BeginShow(); }
            if (battle == null) return; flow = Mathf.Min(Time.deltaTime, .1f); acc += flow; int steps = 0; while (acc >= Battle.Step && steps < 6) { battle.Tick(); acc -= Battle.Step; steps++; if (showOver == 0 && (battle.Finished || battle.Time > Sparring.Longest)) { showOver = .01f; showWon = battle.Finished ? battle.Verdict() : -1; battle.Decide(); battle.Peace = true; } }
            if (steps == 6) acc = 0; if (showOver > 0 && (showOver += flow) > 2.6f) { showRound++; BeginShow(); return; }
            SyncFighters();

            float x0 = 99, x1 = -99, z0 = 99, z1 = -99, high = 2; foreach (var f in battle.Fighters) if (!f.Dead && !f.Removed && f.Y > -1) { float r = (float)f.R + .5f; x0 = Mathf.Min(x0, (float)f.X); x1 = Mathf.Max(x1, (float)f.X); z0 = Mathf.Min(z0, (float)f.Z - r); z1 = Mathf.Max(z1, (float)f.Z + r); high = Mathf.Max(high, (float)f.Y + 1.2f + (float)f.R * 2.2f); }
            if (x0 > x1) return; float k = battle.Time < .1 ? 1 : 1 - Mathf.Exp(-flow * 1.8f); showX = Mathf.Lerp(showX, Mathf.Clamp((x0 + x1) / 2, -6, 8), k); showZ = Mathf.Lerp(showZ, (z0 + z1) / 2, k); showWide = Mathf.Lerp(showWide, Mathf.Clamp(Mathf.Max((z1 - z0) / 2, high * .8f), 2.4f, 9), k);
        }

        void BeginShow()
        {
            var data = GameDataLoader.Data; var d = data.Unit(showOf); ClearBattle(); battle = new Battle(data, (uint)(40 + showRound % 6)); foreach (var p in Sparring.Of(data, GameDataLoader.Codex.Of(showOf), d, showRound)) { battle.Add(p); if (p.Team == 1) showFoe = p.Type; }
            acc = 0; showOver = 0; showWon = -1; spells.Clear(); fxs.Clear();
        }

        /// <summary>The book is closed: the little armies of the menu stand there again.</summary>
        void EndShow() { if (showOf == null && showNext == null) return; showOf = showNext = null; showX = showZ = 0; showWide = 5; ClearBattle(); spells.Clear(); fxs.Clear(); }
    }
}
