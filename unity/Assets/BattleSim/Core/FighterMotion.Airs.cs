using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    public sealed partial class FighterMotion
    {
        /* ---- how those wait whose hands are free, and the archers ---- */

        enum Air { None, Folded, Hips, Claws, Clasped, Bow }
        static readonly Dictionary<string, Air> Airs = new Dictionary<string, Air>
        {
            ["bouncer"] = Air.Folded, ["iron"] = Air.Folded, ["icegolem"] = Air.Folded, ["heaver"] = Air.Hips, ["sprout"] = Air.Hips, ["sunflower"] = Air.Hips, ["spike"] = Air.Hips, ["spitter"] = Air.Claws, ["firetail"] = Air.Claws, ["varan"] = Air.Claws, ["devourer"] = Air.Claws, ["toffee"] = Air.Clasped, ["teller"] = Air.Clasped,
            ["archer"] = Air.Bow, ["hawkeye"] = Air.Bow, ["ranger"] = Air.Bow, ["were"] = Air.Bow
        };
        double airy = 1, chest = -1, waist, bulk;

        /// <summary>How far his chest stands out before him, and how wide he is where his hands would lie on his hips.</summary>
        void Girth()
        {
            int n = Model.Find("body"); var m = Model.Fine; double y = armR.Y, mid = 0; chest = waist = .2; for (int i = 0; i < m.Count; i++) if (m.Bone0[i] == n)
                {
                    double px = Math.Abs(m.Pos[i * 3]), py = m.Pos[i * 3 + 1], pz = m.Pos[i * 3 + 2]; if (px < .24 && py < y - .12 && py > y - .42) chest = Math.Max(chest, pz); if (py < y - .34 && py > y - .5 && Math.Abs(pz) < .16) mid = Math.Max(mid, px);
                }
            bulk = Math.Min(chest, .47); chest = Math.Min(chest, .36); waist = Clamp(mid, .2, .42);
        }

        /// <summary>While he waits for the battle: arms folded, hands on the hips, claws ready, hands laid together, or the bow stood before him.</summary>
        void Bearing(double dt)
        {
            if (!Airs.TryGetValue(k, out var way) || rig != "human") return; airy = To(airy, Ordered ? 0 : 1, dt, 5); double q = Ease(airy), y = armR.Y, br = Sin(idle * 1.5), x = Math.Abs(armR.X); if (q < .01) return; if (chest < 0) Girth();
            switch (way)
            {
                case Air.Folded: // the right forearm over the left one
                    Hand(armL, elbL, new Vec(.16, y - .34 + .008 * br, chest + .05), new Vec(-1, -.9, .25), q); Hand(armR, elbR, new Vec(-.15, y - .26 + .01 * br, chest + .12), new Vec(1, -.9, .25), q); body.RX -= (float)(.04 * q); head.RX += (float)(.06 * q); break;
                case Air.Hips:
                    Hand(armL, elbL, new Vec(-waist - .05, y - .43 + .006 * br, .07), new Vec(-1, .1, -.45), q); Hand(armR, elbR, new Vec(waist + .05, y - .43 + .006 * br, .07), new Vec(1, .1, -.45), q); break;
                case Air.Claws: // bent a little, ready to spring
                    for (int sg = -1; sg < 2; sg += 2) Hand(sg < 0 ? armL : armR, sg < 0 ? elbL : elbR, new Vec(sg * (x - .03 + .015 * Sin(idle * 2.1 + sg)), y - .3 + .025 * Sin(idle * 1.5 + sg * 1.2), .4), new Vec(sg, -.75, -.5), q); body.RX += (float)(.05 * q); head.RX -= (float)(.04 * q); break;
                case Air.Clasped:
                    Hand(armL, elbL, new Vec(-.045, y - .46 + .006 * br, chest + .08), new Vec(-1, -.5, -.3), q); Hand(armR, elbR, new Vec(.045, y - .44 + .006 * br, chest + .1), new Vec(1, -.5, -.3), q); break;
                case Air.Bow:
                    armL.RX += (float)((-.28 - armL.RX) * q); elbL.RX += (float)((-.75 - elbL.RX) * q); armL.RZ += (float)((-.12 - armL.RZ) * q); break;
            }
        }
    }
}
