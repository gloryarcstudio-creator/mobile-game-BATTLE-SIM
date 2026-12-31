using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BattleSim.EditorTools
{
    /// <summary>Menu BattleSim → «Играть»: makes (or opens) Scenes/DemoBattle.unity with a BattleView, then presses Play.</summary>
    static class DemoSceneMenu
    {
        const string Path = "Assets/BattleSim/Scenes/DemoBattle.unity";

        [MenuItem("BattleSim/Играть")]
        static void Open()
        {
            if (!ProjectSetup.Ready()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Path) != null) EditorSceneManager.OpenScene(Path);
            else
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                new GameObject("BattleView").AddComponent<BattleView>();
                if (!AssetDatabase.IsValidFolder("Assets/BattleSim/Scenes")) AssetDatabase.CreateFolder("Assets/BattleSim", "Scenes");
                EditorSceneManager.SaveScene(scene, Path);
            }
            EditorApplication.isPlaying = true;
        }
    }
}
