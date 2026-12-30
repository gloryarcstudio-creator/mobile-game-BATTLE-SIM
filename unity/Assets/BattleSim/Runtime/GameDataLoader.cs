using System.Collections.Generic;
using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>Loads fighters and races from Resources/BattleSim/game-data.json once and keeps them.</summary>
    public static class GameDataLoader
    {
        static GameData cached;

        public static GameData Data => cached ?? (cached = Load());

        static Dictionary<string, Field> fields;
        /// <summary>Every field of the prototype (maps.json), by id.</summary>
        public static Dictionary<string, Field> Fields => fields ?? (fields = Field.FromJson(Text("BattleSim/maps")));

        static List<Level> levels;
        /// <summary>The campaign of the prototype (levels.json), the sandbox last.</summary>
        public static List<Level> Levels => levels ?? (levels = Level.FromJson(Text("BattleSim/levels"), Data));

        static Daily daily;
        /// <summary>The daily challenge's generator (daily.json).</summary>
        public static Daily Daily => daily ?? (daily = new Daily(Text("BattleSim/daily"), Data, Fields));

        static RaceWar raceWar;
        /// <summary>«Битва рас»: the foe armies' generator (racewar.json).</summary>
        public static RaceWar RaceWar => raceWar ?? (raceWar = new RaceWar(Text("BattleSim/racewar"), Data, Daily));

        static Codex codex;
        /// <summary>The fighters' book (codex.json).</summary>
        public static Codex Codex => codex ?? (codex = new Codex(Text("BattleSim/codex")));

        static Dictionary<string, Look> looks;
        /// <summary>Every look of the prototype (themes.json), by id.</summary>
        public static Dictionary<string, Look> Looks => looks ?? (looks = Look.ReadAll(Text("BattleSim/themes")));

        static readonly Dictionary<string, PropData> props = new Dictionary<string, PropData>();
        /// <summary>A look's trees, ground cover, ruins and far scenery.</summary>
        public static PropData Props(string look)
        {
            if (props.TryGetValue(look, out var p)) return p;
            var asset = Resources.Load<TextAsset>("BattleSim/props/" + look);
            if (asset == null) throw new System.IO.FileNotFoundException("Resources/BattleSim/props/" + look + ".bytes is missing");
            p = PropData.Read(asset.bytes); Resources.UnloadAsset(asset);
            return props[look] = p;
        }

        static string Text(string path)
        {
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null) throw new System.IO.FileNotFoundException("Resources/" + path + ".json is missing");
            return asset.text;
        }

        static GameData Load()
        {
            var asset = Resources.Load<TextAsset>("BattleSim/game-data");
            if (asset == null) throw new System.IO.FileNotFoundException("Resources/BattleSim/game-data.json is missing");
            return GameData.FromJson(asset.text);
        }
    }
}
