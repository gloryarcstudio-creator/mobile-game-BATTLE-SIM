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

        /// <summary>A look of the field (the prototype's THEMES): sky, grass, cliffs, water, rocks.</summary>
        public sealed class Look { public Color SkyTop, SkyBot, Grass, Grass2, Cliff, Water, Rock; }
        static Dictionary<string, Look> looks;
        /// <summary>Every look of the prototype (themes.json), by id.</summary>
        public static Dictionary<string, Look> Looks
        {
            get
            {
                if (looks != null) return looks;
                looks = new Dictionary<string, Look>();
                var r = (Dictionary<string, object>)MiniJson.Parse(Text("BattleSim/themes"));
                static Color C(object o) { ColorUtility.TryParseHtmlString((string)o, out var c); return c; }
                foreach (var kv in (Dictionary<string, object>)r["themes"])
                {
                    var t = (Dictionary<string, object>)kv.Value;
                    looks[kv.Key] = new Look { SkyTop = C(t["skyTop"]), SkyBot = C(t["skyBot"]), Grass = C(t["grass"]), Grass2 = C(t["grass2"]), Cliff = C(t["cliff"]), Water = C(t["water"]), Rock = C(t["rock"]) };
                }
                return looks;
            }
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
