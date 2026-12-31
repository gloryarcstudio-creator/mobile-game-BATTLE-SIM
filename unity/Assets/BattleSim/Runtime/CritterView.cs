using System.Collections.Generic;
using BattleSim.Core;

namespace BattleSim
{
    /// <summary>Draws the Critters of a field, all as one mesh, and tells them where the fighters are.</summary>
    sealed class CritterView
    {
        readonly Critters folk = new Critters(); readonly LiveMesh mesh = new LiveMesh("Critters", true); readonly List<(double, double, double)> foes = new List<(double, double, double)>();
        Scenery at; bool on, shown;

        /// <summary>battle: the fighters to be afraid of; else those set out on the field or behind the menu.</summary>
        public void Step(Look now, Field place, Scenery ground, bool wanted, float dt, Battle battle, List<Placement> others)
        {
            foes.Clear(); if (battle != null) { foreach (var f in battle.Fighters) if (!f.Dead && !f.Removed) foes.Add((f.X, f.Z, f.R)); } else if (others != null) foreach (var p in others) foes.Add((p.X, p.Z, .5));
            if (ground != at || wanted != on) { at = ground; on = wanted; if (on && ground != null) folk.Set(now, place, foes, ground.Quiet); else folk.Clear(); }
            if (folk.All.Count == 0) { if (shown) { shown = false; folk.Shape.Clear(); mesh.Show(folk.Shape); } return; }
            if (dt <= 0 && shown) return; folk.Step(dt, foes); folk.Draw(); mesh.Show(folk.Shape); shown = true;
        }
        public void Destroy() { mesh.Destroy(); at = null; shown = false; }
    }
}
