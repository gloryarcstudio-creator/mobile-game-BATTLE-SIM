using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>Leaves out some of the finery when the phone can't keep up (see Core/Ease.cs).</summary>
    public sealed partial class BattleView
    {
        const string EaseKey = "battlesim-ease", EaseLevelKey = "battlesim-ease-level";
        Ease ease = new Ease(); bool easeOn = true; int eased = -1;

        bool EaseOn
        {
            get => easeOn;
            set { easeOn = value; Keep(EaseKey, value); ease.Reset(); PlayerPrefs.DeleteKey(EaseLevelKey); Eased(); }
        }

        void LoadEase() { easeOn = PlayerPrefs.GetString(EaseKey, "on") != "off"; ease = Ease.Load(easeOn ? PlayerPrefs.GetString(EaseLevelKey, "") : ""); Eased(); }

        /// <summary>Another picture of the battle is done: did it take too long?</summary>
        void WatchEase(bool fight)
        {
            if (!easeOn || !fight || pace.Paused || !Application.isFocused) return;
#if UNITY_IOS && !UNITY_EDITOR
            if (UnityEngine.iOS.Device.lowPowerModeEnabled) return; // the phone itself holds every game to 30 pictures a second then
#endif
            if (ease.Frame(Time.unscaledDeltaTime)) KeepEase();
        }

        void KeepEase() { PlayerPrefs.SetString(EaseLevelKey, ease.Save()); Eased(); }

        /// <summary>Everything as the level asks for it.</summary>
        void Eased()
        {
            int n = ease.Level; if (n == eased) return; eased = n;
            ShadowsOn = shadowsOn; Materials.Plain(n >= 2); things.Calm = n >= 2; weather.Spared = n >= 2; fxs.Effects.Room = n >= 2 ? Effects.Most / 2 : Effects.Most;
#if BATTLESIM_URP
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp)
            {
                if (scaleWas < 0) scaleWas = urp.renderScale;
                urp.renderScale = scaleWas * (n == 0 ? 1 : n == 1 ? .85f : n == 2 ? .75f : .65f); // the letters stay sharp: they are drawn over it
            }
#endif
            shadowsAt = 0; // FarShadows sets the edges anew
        }
#if BATTLESIM_URP
        float scaleWas = -1;
#endif
    }
}
