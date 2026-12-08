using System.Linq;
using BattleSim.Core;
using UnityEditor;
using UnityEngine;

namespace BattleSim.EditorTools
{
    /// <summary>Menu BattleSim → «Проверить данные»: reads game-data.json and prints how many fighters each race has.</summary>
    static class DataCheckMenu
    {
        [MenuItem("BattleSim/Проверить данные")]
        static void Check()
        {
            var data = GameDataLoader.Data;
            var lines = data.Races.Select(r => $"{r.Icon} {r.Name}: {data.FightersOf(r.Id).Count()}");
            Debug.Log($"BattleSim: данные из прототипа {data.Source}: {data.Units.Count} бойцов, {data.Races.Count} рас\n"
                      + string.Join("\n", lines));
        }
    }
}
