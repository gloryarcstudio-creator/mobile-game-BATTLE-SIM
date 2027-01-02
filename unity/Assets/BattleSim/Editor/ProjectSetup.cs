using System.IO;
using UnityEditor;
using UnityEngine;

namespace BattleSim.EditorTools
{
    /// <summary>
    /// The game's screens are drawn in OnGUI, and OnGUI hears no taps and no mouse while the project listens to the new Input System alone,
    /// as projects made from the templates may. This asks once in a session and sets Active Input Handling to «Both».
    /// </summary>
    static class ProjectSetup
    {
        const string Asked = "BattleSim.InputAsked";

        /// <summary>Whether the game would hear its player (known when the scripts are compiled, that is after the editor's restart).</summary>
        static bool Hears
        {
            get
            {
#if ENABLE_LEGACY_INPUT_MANAGER
                return true;
#else
                return false;
#endif
            }
        }

        [InitializeOnLoadMethod]
        static void Look()
        {
            if (Hears || Application.isBatchMode || SessionState.GetBool(Asked, false)) return;
            EditorApplication.delayCall += () => { SessionState.SetBool(Asked, true); Ready(); };
        }

        [MenuItem("BattleSim/Подготовить проект")]
        static void Prepare() { if (Ready()) Debug.Log("BattleSim: проект готов, можно играть (меню BattleSim → Играть)."); }

        /// <summary>True when one can play. Otherwise offers to change the setting; the editor has to start anew after that.</summary>
        public static bool Ready()
        {
            if (Hears) return true;
            if (!EditorUtility.DisplayDialog("BattleSim: кнопки не будут нажиматься",
                "В проекте включён только новый Input System, а экраны игры его не слышат.\n\nПоставить Active Input Handling = Both и перезапустить редактор?",
                "Поставить и перезапустить", "Не сейчас")) return false;
            var files = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset"); SerializedProperty way = null;
            if (files.Length > 0) way = new SerializedObject(files[0]).FindProperty("activeInputHandler"); // 0 the old way, 1 the new one, 2 both
            if (way == null) { Debug.LogError("BattleSim: поставьте сами: Edit → Project Settings → Player → Other Settings → Active Input Handling = Both."); return false; }
            way.intValue = 2; way.serializedObject.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets();
            EditorApplication.OpenProject(Directory.GetCurrentDirectory()); return false;
        }
    }
}
