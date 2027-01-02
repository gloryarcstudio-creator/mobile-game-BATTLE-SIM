using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BattleSim.EditorTools
{
    /// <summary>
    /// The picture on the phone's screen (Editor/Icon, drawn by tools/unity/export-icon.js). It is put in place before a build,
    /// so that the cloud's builds have it too. An icon chosen by hand in Project Settings → Player is left alone.
    /// </summary>
    class AppIcon : IPreprocessBuildWithReport
    {
        const string Folder = "Assets/BattleSim/Editor/Icon/";

        public int callbackOrder => -10;
        public void OnPreprocessBuild(UnityEditor.Build.Reporting.BuildReport report)
        {
            try { Apply(report.summary.platform == BuildTarget.Android); }
            catch (System.Exception e) { Debug.LogWarning("BattleSim: значок игры не поставлен, сборка идёт дальше. " + e.Message); } // no build is lost over a picture
        }

        static Texture2D Load(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + name + ".png");

        static void Apply(bool android)
        {
            var whole = Load("Icon"); var now = PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any);
            if (whole == null || now.Any(t => t != null && t != whole)) return;
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { whole }, IconKind.Any);
            var back = Load("IconBack"); var front = Load("IconFront"); if (!android || back == null || front == null) return;
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android)) // today's Android cuts its own shape out of two layers
            {
                var slots = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind); if (slots.Length == 0 || slots[0].maxLayerCount < 2 || slots[0].GetTexture(0) != null) continue;
                foreach (var slot in slots) slot.SetTextures(new[] { back, front });
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, slots);
            }
        }
    }
}
