using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>Tracks in snow, sand and ash: feet, paws, hoofs, wheels and what crawls leave their own; they are filled in again after a while. A mesh of its own that is made anew only now and then.</summary>
    public sealed partial class Effects
    {
        enum Tread : byte { None, Foot, Paw, Legs, Wheel, Smear }
        struct Dent { public double X, Z, C, S, L, W, Age, Thick; public bool Sole; }
        /// <summary>So many are kept; the oldest go first.</summary>
        public const int MostPrints = 360;
        const int Sides = 9;
        readonly List<Dent> dents = new List<Dent>(); int oldest; double stale; bool trodden;
        /// <summary>The tracks, to be drawn like Mist; NewPrints says that they have changed since they were last taken.</summary>
        public readonly Shape Prints = new Shape();
        public bool NewPrints;
        /// <summary>The colour of a track in this ground, -1 where the ground takes none; how long it lasts, s.</summary>
        public int Print = -1; public double PrintLife = 16;
        public int PrintCount => dents.Count;

        /// <summary>Told once for each field: what its ground is like.</summary>
        public void Ground(Look look, Field field) { sea = look.Sea; leaves0 = look.Leaves; Dust = DustOf(look); Turf = Look.Times(look.Grass, .92); Soil = SoilOf(look); hot = look.Id == "volcano"; Print = PrintOf(look, field); Floor = field != null && field.Id == "arena" ? .026 : 0; }
        const int Ice = 0x6fa6d4; bool hot;
        /// <summary>What lies under the turf: ice under snow, sandstone under sand, slag over fire, layers of card, chocolate.</summary>
        public static int SoilOf(Look look)
        {
            switch (look.Id)
            {
                case "frost": case "glacier": return Ice; case "desert": case "dusk": case "reef": return Look.Mix(look.Cliff, 0x9a6030, .5); case "volcano": return 0x352a30; case "crags": return 0x8a4636; case "bog": return 0x453a22; case "gloom": return 0x463a44;
                case "starfall": return 0x4f4c86; case "crystal": return 0x86629e; case "jelly": return 0xc46aa8; case "paper": return 0xf2ead6; case "candy": return 0x63301c; case "clockwork": return 0x8a5c30; default: return 0x6e4a2e;
            }
        }
        public static int PrintOf(Look look, Field field = null)
        {
            if (field != null && field.Id == "arena") return 0xa9824a; // its floor is strewn with sand
            switch (look.Id)
            {
                case "frost": case "glacier": return Look.Mix(Look.Times(look.Grass, .6), 0x7893c0, .5);
                case "desert": case "reef": case "dusk": return Look.Mix(Look.Times(look.Grass, .58), 0x8a5a2a, .3);
                case "volcano": return Look.Times(look.Grass, .45);
                default: return -1;
            }
        }

        static readonly Dictionary<string, Tread> treads = new Dictionary<string, Tread>
        {
            { "catapult", Tread.Wheel }, { "ballista", Tread.Wheel }, { "steppe", Tread.Paw }, { "rider", Tread.Paw }, { "basilisk", Tread.Paw }, { "stag", Tread.Paw }, { "beast", Tread.Paw }, { "mammoth", Tread.Paw }, { "hound", Tread.Paw }, { "pdragon", Tread.Paw },
            { "beetle", Tread.Legs }, { "cicada", Tread.Legs }, { "sprayer", Tread.Legs }, { "queen", Tread.Legs }, { "ant", Tread.Legs }, { "slime", Tread.Smear }, { "slimelet", Tread.Smear }, { "droplet", Tread.Smear }, { "jking", Tread.Smear }, { "studen", Tread.Smear }, { "kraken", Tread.Smear },
            { "siren", Tread.Smear }, { "snaketooth", Tread.Smear }, { "sandworm", Tread.Smear }, { "ghost", Tread.None }, { "genie", Tread.None }, { "mimic", Tread.None }
        };

        void Dig(double x, double z, double c, double s, double l, double w, double thick, bool sole = false)
        {
            if (!Sinks(x, z) || InPit(x, z)) return; var d = new Dent { X = x, Z = z, C = c, S = s, L = l, W = w, Thick = thick, Sole = sole }; trodden = true;
            if (dents.Count < MostPrints) dents.Add(d); else { dents[oldest] = d; oldest = (oldest + 1) % MostPrints; }
        }
        bool InPit(double x, double z) { for (int i = 0; i < marks.Count; i++) { var m = marks[i]; if (m.What == Trace.Crater && Battle.Sq(m.X - x, m.Z - z) < m.R * m.R) return true; } return false; }
        /// <summary>The ground is torn open here: the tracks in it are gone.</summary>
        void Bury(double x, double z, double r) { for (int i = 0; i < dents.Count; i++) { var d = dents[i]; if (Battle.Sq(d.X - x, d.Z - z) < r * r) { d.Age = 1e6; dents[i] = d; trodden = true; } } }
        /// <summary>Only the soft ground of the islands takes tracks: no bridge, no ice, no hill, no water.</summary>
        static bool Sinks(double x, double z)
        {
            foreach (var c in Battle.Map.Circles) { double dx = x - c.X, dz = z - c.Z, r = c.R - .3; if (dx * dx + dz * dz < r * r) return !Battle.Map.Wading(x, z) && Battle.Map.HillY(x, z) <= 0; }
            return false;
        }

        /// <summary>He has gone (dx, dz) further.</summary>
        void Go(Fighter f, Seen s, double dx, double dz, double far)
        {
            if (!treads.TryGetValue(f.Def.Id, out var t)) t = Tread.Foot; if (t == Tread.None || f.Def.Has("fly")) return;
            double r = f.Def.Radius, size = Math.Max(.55, Math.Min(2.4, Fighter.HeadH(f) / 1.5)), step = t == Tread.Foot ? .58 * size : t == Tread.Paw ? .62 * Math.Sqrt(r) + .12 : t == Tread.Wheel ? .42 : t == Tread.Legs ? .3 + .15 * r : .55 * r;
            if ((s.Trod += far) < step) return; s.Trod = 0; s.Odd = !s.Odd; double c = dz / far, e = dx / far, side = s.Odd ? 1 : -1, x = f.X, z = f.Z; // e, c: the way he goes; to the side of it is (c, -e)
            void At(double on, double aside, double l, double w, double thick, bool sole = false) => Dig(x + e * on + c * aside, z + c * on - e * aside, c, e, l, w, thick, sole);
            switch (t)
            {
                case Tread.Foot: At(0, side * .14 * size, .19 * size, .088 * size, .62, true); break;
                case Tread.Paw: At(r * .55, side * r * .34, .13 + .08 * r, .1 + .07 * r, .62); At(-r * .6, -side * r * .34, .13 + .08 * r, .1 + .07 * r, .62); break;
                case Tread.Wheel: At(-.3, r * .72, .3, .085, .6); At(-.3, -r * .72, .3, .085, .6); break;
                case Tread.Legs: At(side * .1, r * .95, .09, .05, .55); At(-side * .1, -r * .95, .09, .05, .55); At(side * .12 - r * .4, r * .75, .08, .045, .5); At(-side * .12 - r * .4, -r * .75, .08, .045, .5); break;
                case Tread.Smear: At(0, 0, r * .75, r * .62, .3); break;
            }
        }

        void Prune(double dt)
        {
            if (dents.Count == 0) return; bool all = true;
            for (int i = 0; i < dents.Count; i++) { var d = dents[i]; d.Age += dt; dents[i] = d; all &= d.Age > PrintLife; }
            if (all) { dents.Clear(); oldest = 0; Prints.Clear(); NewPrints = true; return; }
            if ((stale += dt) < (trodden ? .1 : .5)) return; stale = 0; trodden = false; DrawPrints();
        }
        void DrawPrints()
        {
            Prints.Clear(); NewPrints = true; int n = dents.Count; double going = 70, life = Battle.Map.Blizzard ? PrintLife * .35 : PrintLife;
            for (int i = 0; i < n; i++)
            {
                var d = dents[i]; double k = Math.Min(1, (life - d.Age) / (life * .6)); if (n == MostPrints) k *= Math.Min(1, ((i - oldest + n) % n) / going); if (k < .04) continue;
                double y = Floor + .014 + .0009 * (i % 7), turn = d.Sole ? 0 : i * .37; int at = Prints.Count, lit = Look.Mix(Print, 0xffffff, (Print >> 8 & 255) < 90 ? .38 : .7);
                for (int ring = 0; ring < 3; ring++) for (int j = 0; j < Sides; j++) // the hollow, its edge that the sun picks out on the side away from it, and nothing
                {
                    double a = turn + j * 2 * Math.PI / Sides, ca = Math.Cos(a), wide = d.Sole ? 1 + .16 * ca - .2 * Math.Exp(-(ca + .3) * (ca + .3) * 14) : 1, more = ring * .028, u = ca * (d.L * (ring == 0 ? .84 : 1.06) + more), v = Math.Sin(a) * (d.W * wide * (ring == 0 ? .84 : 1.06) + more), ox = d.S * u + d.C * v, oz = d.C * u - d.S * v, o = Math.Sqrt(ox * ox + oz * oz) + 1e-6, sunny = (ox * .73 - oz * .68) / o;
                    Prints.Vertex(d.X + ox, y, d.Z + oz, 0, 1, 0, ring == 0 ? Look.Times(Print, 1 + .2 * sunny) : lit, ring == 0 ? d.Thick * k : ring == 1 ? k * (.04 + .38 * Math.Max(0, sunny)) : 0, 8);
                }
                for (int j = 1; j + 1 < Sides; j++) Prints.Tri(at, at + j, at + j + 1);
                for (int ring = 0; ring < 2; ring++) for (int j = 0; j < Sides; j++) { int b = (j + 1) % Sides, p = at + ring * Sides; Prints.Tri(p + j, p + Sides + j, p + Sides + b); Prints.Tri(p + j, p + Sides + b, p + b); }
            }
        }
        void Sweep() { dents.Clear(); oldest = 0; stale = 0; if (Prints.Count > 0) { Prints.Clear(); NewPrints = true; } }
    }
}
