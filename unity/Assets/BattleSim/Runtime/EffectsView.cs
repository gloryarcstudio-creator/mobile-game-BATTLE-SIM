using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>Draws the battle's Effects: all the sparks, dust and flames as one mesh.</summary>
    sealed class EffectsView
    {
        public readonly Effects Effects = new Effects();
        readonly LiveMesh mesh = new LiveMesh("Effects"), mist = new LiveMesh("Dust", soft: true), prints = new LiveMesh("Tracks", soft: true, under: true); bool any, fought;

        public void Step(Battle b, float dt, Vector3 eye, int[] blue = null)
        {
            if (blue != null) Effects.Colours[0] = blue; if (dt > 0) Effects.Step(b, Mathf.Min(dt, .1f)); Effects.Draw(eye.x, eye.y, eye.z); mesh.Show(Effects.Shape); mist.Show(Effects.Mist); Tracks(); any = fought = true;
        }

        /// <summary>No battle: what blows about the field by itself, and the dust of those who are put on it.</summary>
        public void Rest(float dt, Vector3 eye)
        {
            if (fought) { fought = false; Effects.Clear(); Tracks(); }
            Effects.Fly(Mathf.Min(dt, .1f)); if (!Effects.Blowing && Effects.Count == 0) { Clear(); return; }
            Effects.Draw(eye.x, eye.y, eye.z); mesh.Show(Effects.Shape); mist.Show(Effects.Mist); any = true;
        }

        public void Clear() { if (!any) return; any = false; Effects.Clear(); mesh.Show(Effects.Shape); mist.Show(Effects.Mist); Tracks(); }
        void Tracks() { if (!Effects.NewPrints) return; Effects.NewPrints = false; prints.Show(Effects.Prints); }
        public void Destroy() { mesh.Destroy(); mist.Destroy(); prints.Destroy(); any = false; }
    }
}
