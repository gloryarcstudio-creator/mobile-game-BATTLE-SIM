using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>Draws the battle's Effects: all the sparks, dust and flames as one mesh.</summary>
    sealed class EffectsView
    {
        public readonly Effects Effects = new Effects();
        readonly LiveMesh mesh = new LiveMesh("Effects"); bool any;

        public void Step(Battle b, float dt, Vector3 eye)
        {
            if (dt > 0) Effects.Step(b, Mathf.Min(dt, .1f)); Effects.Draw(eye.x, eye.y, eye.z); mesh.Show(Effects.Shape); any = true;
        }

        public void Clear() { if (!any) return; any = false; Effects.Clear(); Effects.Shape.Clear(); mesh.Show(Effects.Shape); }
        public void Destroy() { mesh.Destroy(); any = false; }
    }
}
