using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>Draws what the fighters throw, plant and conjure, and the signs on them (Core/Conjured): one mesh that casts shadows and one that does not.</summary>
    sealed class ConjuredView
    {
        readonly LiveMesh solid = new LiveMesh("Thrown", true), light = new LiveMesh("Conjured"); Conjured things; bool any; float clock;

        /// <summary>How a fighter stands just now.</summary>
        public System.Func<Fighter, FighterMotion> Motion;

        public void Step(Battle b, float dt, Vector3 eye, Effects fx, Muster end = null, int[] blue = null)
        {
            things ??= new Conjured(GameDataLoader.Props("fixtures")); things.Motion = Motion; things.Fx = fx; things.End = end; if (blue != null) things.Colours[0] = blue; clock += dt; things.Draw(b, clock, eye.x, eye.y, eye.z); solid.Show(things.Solid); light.Show(things.Light); any = true;
        }

        public void Clear() { if (!any) return; any = false; things.Clear(); solid.Show(things.Solid); light.Show(things.Light); }
        public void Destroy() { solid.Destroy(); light.Destroy(); any = false; }
    }
}
