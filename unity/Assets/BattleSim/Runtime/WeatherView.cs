using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>Draws the Weather: leaves, snow, petals, fireflies and gulls, all as one mesh that goes with the camera.</summary>
    sealed class WeatherView
    {
        const string Key = "battlesim-weather";
        readonly Weather air = new Weather(); readonly LiveMesh mesh = new LiveMesh("Weather"); Look look; Field field; bool on = true, read, shown, tall, spared;
        /// <summary>Left out for a while, whatever the switch says: the phone is slow.</summary>
        public bool Spared { get => spared; set { if (spared == value) return; spared = value; look = null; } }

        public bool On
        {
            get { if (!read) { read = true; on = PlayerPrefs.GetString(Key, "on") != "off"; } return on; }
            set { read = true; on = value; look = null; PlayerPrefs.SetString(Key, value ? "on" : "off"); PlayerPrefs.Save(); }
        }

        public void Step(Look now, Field place, float dt, Transform eye)
        {
            var p = eye.position; var f = eye.forward; float far = f.y < -.05f ? Mathf.Min(38, -p.y / f.y) : 38; var mid = p + f * far; // where the camera looks at the ground
            bool narrow = Screen.height > Screen.width; if (now != look || place != field || narrow != tall) { look = now; field = place; tall = narrow; if (On && !spared) air.Set(now, place, mid.x, mid.z, narrow); else air.Clear(); }
            if (!On || spared || air.Count + air.Birds == 0) { if (shown) { shown = false; air.Shape.Clear(); mesh.Show(air.Shape); } return; }
            air.Step(Mathf.Min(dt, .1f), mid.x, mid.z); air.Draw(p.x, p.y, p.z); mesh.Show(air.Shape); shown = true;
        }
        public void Destroy() { mesh.Destroy(); look = null; shown = false; }
    }
}
