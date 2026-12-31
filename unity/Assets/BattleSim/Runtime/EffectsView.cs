using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>Draws the battle's Effects: all the sparks, dust and flames as one mesh.</summary>
    sealed class EffectsView
    {
        public readonly Effects Effects = new Effects();
        readonly LiveMesh mesh = new LiveMesh("Effects"), mist = new LiveMesh("Dust", soft: true); bool any;

        public void Step(Battle b, float dt, Vector3 eye)
        {
            if (dt > 0) Effects.Step(b, Mathf.Min(dt, .1f)); Effects.Draw(eye.x, eye.y, eye.z); mesh.Show(Effects.Shape); mist.Show(Effects.Mist); any = true;
        }

        /// <summary>No battle: only what blows about the field by itself, if anything does.</summary>
        public void Rest(Vector3 eye)
        {
            if (!Effects.Blowing) { Clear(); return; }
            Effects.Clear(); Effects.Draw(eye.x, eye.y, eye.z); mesh.Show(Effects.Shape); mist.Show(Effects.Mist); any = true;
        }

        public void Clear() { if (!any) return; any = false; Effects.Clear(); mesh.Show(Effects.Shape); mist.Show(Effects.Mist); }
        public void Destroy() { mesh.Destroy(); mist.Destroy(); any = false; }
    }
}
