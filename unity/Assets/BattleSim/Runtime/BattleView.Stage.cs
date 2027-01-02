using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>What is seen behind the menu: the next level's land, and two small armies that face each other there.</summary>
    public sealed partial class BattleView
    {
        List<Placement> scene = new List<Placement>();
        /// <summary>Where on the screen the armies stand, from the top (0 to 1); they go up with the list.</summary>
        float stageAt = .3f, stageX = .5f;

        /// <summary>The first level open and not yet won; -1 when all of them are.</summary>
        int NextLevel() { for (int i = 0; i < levels.Length; i++) if (!levels[i].IsSandbox && campaign.Open(i) && campaign.Stars(i) == 0) return i; return -1; }

        void ToMenu()
        {
            ClearBattle(); mode = Mode.Menu; toastFor = 0; zoneMark.gameObject.SetActive(false);
            int i = NextLevel(); if (i < 0) { i = DateTime.Now.DayOfYear % levels.Length; if (levels[i].IsSandbox) i = 0; } // everything is won: another place every day
            SetLook(levels[i].Theme); SetField(GameDataLoader.Fields.TryGetValue("island", out var f) ? f : Field.Island, true);
            string[] Won(int l) => Level.Cards(levels, l, GameDataLoader.Data).Where(k => Battle.IsSupported(GameDataLoader.Data.Unit(k))).ToArray(); var cards = Won(i); bool news = i == 0 || cards.Length > Won(i - 1).Length;
            scene = Diorama.Of(GameDataLoader.Data, cards, levels[i].Enemy, news ? 0 : i); // no new fighters: another of his races comes to the fore
        }
    }
}
