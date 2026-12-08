using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>Loads fighters and races from Resources/BattleSim/game-data.json once and keeps them.</summary>
    public static class GameDataLoader
    {
        static GameData cached;

        public static GameData Data => cached ?? (cached = Load());

        static GameData Load()
        {
            var asset = Resources.Load<TextAsset>("BattleSim/game-data");
            if (asset == null) throw new System.IO.FileNotFoundException("Resources/BattleSim/game-data.json is missing");
            return GameData.FromJson(asset.text);
        }
    }
}
