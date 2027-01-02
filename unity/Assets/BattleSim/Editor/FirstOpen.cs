using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BattleSim.EditorTools
{
    /// <summary>
    /// Gives a project that nobody has set up yet (the company is still «DefaultCompany») the game's name, its ids and what a phone needs,
    /// so that Unity's cloud can build it straight from the repository. A project with a name of its own is left alone.
    /// </summary>
    static class FirstOpen
    {
        const string Id = "com.gloryarcstudio.battlesim";

        [InitializeOnLoadMethod]
        static void Look() { if (PlayerSettings.companyName == "DefaultCompany") Apply(); }

        /// <summary>The same by hand: the cloud may be told to call BattleSim.EditorTools.FirstOpen.Apply before it builds.</summary>
        public static void Apply()
        {
            PlayerSettings.companyName = "Glory Arc Studio"; PlayerSettings.productName = "Битва островов"; PlayerSettings.bundleVersion = "0.1";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Id); PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, Id);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; // new phones take nothing but 64 bits
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToPortrait = true; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.allowedAutorotateToLandscapeLeft = true; PlayerSettings.allowedAutorotateToLandscapeRight = true;
            AssetDatabase.SaveAssets(); Debug.Log("BattleSim: проект настроен для телефонов.");
        }
    }

#if !ENABLE_LEGACY_INPUT_MANAGER
    /// <summary>A build that hears no taps is no use to anyone: better to stop and say why.</summary>
    class DeafBuild : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report) =>
            throw new BuildFailedException("BattleSim: кнопки не будут нажиматься. Поставьте Project Settings → Player → Active Input Handling = Both (меню BattleSim → Подготовить проект).");
    }
#endif
}
