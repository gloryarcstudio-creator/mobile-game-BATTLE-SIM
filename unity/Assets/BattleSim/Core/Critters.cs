using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>
    /// The small folk of a place that has no part in the war: hares, birds, crabs, lizards, frogs, penguins, beetles and butterflies. They sit, peck and wander,
    /// and when a fighter comes near they run, dive into the ground or fly off, and are back later. They throw dice of their own and never touch the battle.
    /// </summary>
    public sealed partial class Critters
    {
        public enum Form { Hare, Bird, Crab, Lizard, Frog, Penguin, Beetle, Moth }
        public enum Doing { Rest, Stroll, Flee, Hide, Gone, Back }

        /// <summary>Colours: its back, its belly, and what is bright on it. Kind: what it is made of (Shape).</summary>
        internal sealed class Sort { public Form Form; public int N, Back, Belly, Spot, Kind; public double Size; }
        public sealed class One
        {
            public Form Form; public Doing Doing; public double X, Y, Z, Face;
            internal Sort Of; internal double T, Left, GoX, GoZ, Phase, Step, Size, Run, Calm, Choose, Up, FromX, FromZ, High, Tint; internal int Act;
            /// <summary>Whether it is to be seen at all.</summary>
            public bool Seen => Doing != Doing.Gone;
        }

        static Sort S(Form f, int n, int back, int belly, int spot, double size = 1, int kind = 0) => new Sort { Form = f, N = n, Back = back, Belly = belly, Spot = spot, Size = size, Kind = kind };
        static readonly Dictionary<string, Sort[]> sorts = new Dictionary<string, Sort[]>
        {
            ["meadow"] = new[] { S(Form.Hare, 4, 0x9a7350, 0xe9dcc6, 0xe0a093), S(Form.Bird, 4, 0x6d5a48, 0xe6d3b0, 0xf0a030), S(Form.Moth, 5, 0xf7e04b, 0xffffff, 0xf08a24) },
            ["autumn"] = new[] { S(Form.Hare, 4, 0xa8623a, 0xf0ddc0, 0xe0a093), S(Form.Bird, 5, 0x4f5662, 0xd9763c, 0xf0b040) },
            ["frost"] = new[] { S(Form.Hare, 4, 0xf3f6fb, 0xffffff, 0xf0b8b8), S(Form.Bird, 5, 0x59657a, 0xe2563f, 0x3a4250) },
            ["glacier"] = new[] { S(Form.Penguin, 7, 0x2f3b52, 0xfafcff, 0xf59a2c) },
            ["dusk"] = new[] { S(Form.Hare, 4, 0x7b6a5c, 0xd8c8b4, 0xd89a8c), S(Form.Moth, 5, 0xe9d9ff, 0xffffff, 0xa98be0) },
            ["bloom"] = new[] { S(Form.Bird, 4, 0xe98fae, 0xfff2f6, 0xf0a030), S(Form.Moth, 8, 0xff9ec4, 0xffffff, 0xd8508a) },
            ["volcano"] = new[] { S(Form.Lizard, 7, 0x3a3338, 0xc8542a, 0xff8a2a) },
            ["gloom"] = new[] { S(Form.Bird, 8, 0x2c2f3c, 0x3c4152, 0x8a8f9e, 1.35) },
            ["bog"] = new[] { S(Form.Frog, 7, 0x6fa03a, 0xe6edb0, 0x3f6a26), S(Form.Moth, 4, 0x7ae0d8, 0xffffff, 0x2f8a90) },
            ["reef"] = new[] { S(Form.Crab, 7, 0xe0553c, 0xffc9a0, 0xffe2c4) },
            ["peaks"] = new[] { S(Form.Hare, 3, 0xe9ebf2, 0xffffff, 0xf0b8b8), S(Form.Bird, 5, 0xf4f6fb, 0xffffff, 0xf0a030) },
            ["junk"] = new[] { S(Form.Beetle, 5, 0x8a93a0, 0x4a505c, 0xd8803a, 1.1, 1), S(Form.Bird, 4, 0x3a3634, 0x5a524c, 0x8a8078, 1.2) },
            ["giants"] = new[] { S(Form.Hare, 4, 0xa58a74, 0xefe4d4, 0xe0a093), S(Form.Bird, 4, 0x8a7da0, 0xf0e8f6, 0xf0a030) },
            ["insects"] = new[] { S(Form.Beetle, 6, 0xd8402f, 0x2c2a30, 0x2c2a30), S(Form.Moth, 6, 0xffc23a, 0xffffff, 0xe0602a) },
            ["shrooms"] = new[] { S(Form.Frog, 5, 0x7a6ad8, 0xd8d0ff, 0x9affc0), S(Form.Moth, 5, 0x9ae8ff, 0xffffff, 0x5aa0e0) },
            ["desert"] = new[] { S(Form.Lizard, 5, 0xc9944a, 0xf6e2b0, 0x8a5a2a), S(Form.Beetle, 4, 0x2f7f8c, 0x2a3a44, 0xf0c850, 1, 1) },
            ["taiga"] = new[] { S(Form.Hare, 4, 0x85705c, 0xe6dac8, 0xd89a8c), S(Form.Bird, 5, 0x4a6a8a, 0xf0e0c8, 0x3a3634) },
            ["crags"] = new[] { S(Form.Lizard, 7, 0x8a4a3a, 0xe8c090, 0xffc04a) },
            ["starfall"] = new[] { S(Form.Hare, 4, 0x6a64a8, 0xc8c4f0, 0xffe27a), S(Form.Moth, 7, 0xffe88a, 0xffffff, 0xffc04a, 1, 2) },
            ["clockwork"] = new[] { S(Form.Beetle, 5, 0xd8a848, 0x7a5a34, 0xf6e0a0, 1.1, 1), S(Form.Bird, 4, 0xc88a4a, 0xf0d8a0, 0x8a5a34, 1.1, 1) },
            ["roses"] = new[] { S(Form.Bird, 4, 0xf8f4f0, 0xffffff, 0xf0a030), S(Form.Moth, 7, 0xe8405a, 0xffd0da, 0x8a1a34) },
            ["crystal"] = new[] { S(Form.Beetle, 7, 0xb98cff, 0x5a4a8a, 0xe6d6ff, 1, 1) },
            ["fae"] = new[] { S(Form.Hare, 4, 0xd8c0f0, 0xffffff, 0xff9ad0), S(Form.Moth, 8, 0xff9ae0, 0xffffff, 0x8affe8, 1, 2) },
            ["jelly"] = new[] { S(Form.Frog, 7, 0x6ae0a0, 0xe0fff0, 0xff8ac0) },
            ["paper"] = new[] { S(Form.Bird, 6, 0xfafafa, 0xe4ecf8, 0xff8a9a, 1.2), S(Form.Moth, 5, 0x9ad0ff, 0xffffff, 0xffa0b4) },
            ["candy"] = new[] { S(Form.Beetle, 5, 0xff5f9e, 0x7a4030, 0xffffff), S(Form.Bird, 4, 0xffd84a, 0xfff4c0, 0xff7a3a) },
        };

        /// <summary>How near a fighter may come before it runs, how fast it strolls and runs, how long one stride or leap takes at each.</summary>
        static (double See, double Slow, double Fast, double Stride, double Leap) Way(Form f)
        {
            switch (f)
            {
                case Form.Hare: return (3.4, 1.3, 6.4, .42, .30); case Form.Bird: return (3.8, .8, 7.5, .24, .24); case Form.Crab: return (2.6, .7, 3.6, .5, .22);
                case Form.Lizard: return (2.8, .9, 5.4, .4, .2); case Form.Frog: return (2.7, 1.1, 4.6, .5, .42); case Form.Penguin: return (3, .6, 4.4, .7, .5); case Form.Beetle: return (2.2, .45, 2.6, .4, .18); default: return (2, .8, 2.4, 1, 1);
            }
        }

        /// <summary>How far from the middle of the field they live, metres.</summary>
        public const double Home = 17; const double Cell = .75; const int Side = 2 * (int)(Home / Cell) + 5; readonly bool[] free = new bool[Side * Side]; // where there is room, found out once
        const double Big = 1.3; // a little larger than life, to be made out from the camera
        public readonly Shape Shape = new Shape(); public readonly List<One> All = new List<One>();
        Random rnd = new Random(23); int visits; Field field; Func<double, double, bool> open; double t; IReadOnlyList<(double x, double z, double r)> foes = none; static readonly (double, double, double)[] none = new (double, double, double)[0];
        double R(double a, double b) => a + rnd.NextDouble() * (b - a);

        public void Clear() { All.Clear(); Shape.Clear(); }

        /// <summary>Those of this look, each in a free spot of the field away from the fighters; open: where they may be, if not everywhere.</summary>
        public void Set(Look look, Field where, IReadOnlyList<(double x, double z, double r)> fighters = null, Func<double, double, bool> room = null)
        {
            int seed = 23 + visits++ * 101; foreach (char q in look.Id + where?.Id) seed = seed * 31 + q & 0xffffff; rnd = new Random(seed); // elsewhere on each field, and each time
            Clear(); field = where; open = room; for (int i = 0; i < free.Length; i++) free[i] = Room((i % Side - Side / 2) * Cell, (i / Side - Side / 2) * Cell); foes = fighters ?? none; if (!sorts.TryGetValue(look.Id, out var kinds)) return;
            foreach (var s in kinds) for (int i = 0; i < s.N; i++)
            {
                var c = new One { Form = s.Form, Of = s, Phase = R(0, 6.3), Face = R(0, 6.3), Size = s.Size * Big * R(.9, 1.12), Tint = R(.9, 1.06) }; All.Add(c);
                if (Spot(c, 5.5)) { Settle(c); c.Left = R(.2, 3); c.High = Hover(c); } else { c.Doing = Doing.Gone; c.Left = R(2, 6); }
            }
        }

        /* ---- where one can be ---- */
        static readonly (double x, double z)[] about = { (.6, 0), (-.6, 0), (0, .6), (0, -.6) };
        /// <summary>Dry firm ground with nothing standing on it, and it is there still.</summary>
        public bool Free(double x, double z)
        {
            int i = (int)Math.Round(x / Cell) + Side / 2, k = (int)Math.Round(z / Cell) + Side / 2; return i >= 0 && k >= 0 && i < Side && k < Side && free[k * Side + i] && (field == null || field.OnGround(x, z));
        }
        bool Room(double x, double z)
        {
            if (open != null && !open(x, z)) return false; if (field == null) return x * x + z * z < 23 * 23; if (!field.OnGround(x, z)) return false; foreach (var (dx, dz) in about) if (!field.OnGround(x + dx, z + dz)) return false;
            if (field.Wading(x, z) || field.InQuick(x, z) || field.InSpring(x, z) || field.InBush(x, z) || field.ByBridge(x, z)) return false;
            foreach (var q in field.Tall()) if (Far(q.x, q.z, x, z) < q.r + .5) return false; foreach (var q in field.PropBlockers()) if (Far(q.x, q.z, x, z) < 1.5) return false; foreach (var q in field.RuinBlockers()) if (Far(q.x, q.z, x, z) < 1.2) return false; return true;
        }
        static double Far(double x0, double z0, double x1, double z1) => Math.Sqrt((x0 - x1) * (x0 - x1) + (z0 - z1) * (z0 - z1));
        double Alone(double x, double z) { double d = 99; foreach (var f in foes) d = Math.Min(d, Far(f.x, f.z, x, z) - f.r); return d; }
        double Ground(double x, double z) => field?.HillY(x, z) ?? 0;
        static bool Flies(One c) => c.Form == Form.Moth || c.Form == Form.Bird && c.Doing == Doing.Flee;
        /// <summary>Nobody else of them sits there, or is about to alight there. One that is too near already may always go farther off.</summary>
        bool Apart(One c, double x, double z)
        {
            const double room = 1; if (Flies(c)) return true;
            foreach (var o in All)
            {
                if (o == c || !o.Seen || Flies(o)) continue; bool comes = o.Form == Form.Bird && o.Doing == Doing.Back; double ox = comes ? o.GoX : o.X, oz = comes ? o.GoZ : o.Z, d = Far(ox, oz, x, z); if (d < room && d < Far(ox, oz, c.X, c.Z)) return false;
            }
            return true;
        }

        bool Spot(One c, double away)
        {
            for (int i = 0; i < 40; i++) { double x = R(-Home, Home), z = R(-Home, Home); if (!Free(x, z) || Alone(x, z) < away || !Apart(c, x, z)) continue; c.X = x; c.Z = z; c.Y = Ground(x, z); return true; }
            return false;
        }

        /* ---- what they do ---- */
        double Hover(One c) => c.Form == Form.Moth ? R(.6, 1.7) : 0;
        void Do(One c, Doing what) { c.Doing = what; c.T = 0; c.Run = 0; c.Calm = 0; c.Choose = 0; }
        void Settle(One c) { Do(c, Doing.Rest); c.Act = rnd.Next(3); c.Left = R(1.2, 4.5); c.Up = 0; }

        /// <summary>A moment later; fighters: where those stand whom they fear, and how thick each is.</summary>
        public void Step(double dt, IReadOnlyList<(double x, double z, double r)> fighters)
        {
            if (dt <= 0) return; dt = Math.Min(dt, .1); t += dt; foes = fighters ?? none;
            foreach (var c in All) { c.T += dt; if (c.Form == Form.Moth) Flit(c, dt); else if (c.Form == Form.Bird) { if (!Wing(c, dt)) Walk(c, dt); } else Walk(c, dt); }
        }

        void Scare(One c)
        {
            if (c.Doing == Doing.Flee || c.Doing == Doing.Hide || c.Doing == Doing.Gone) return; Do(c, Doing.Flee); c.Up = c.Y - Ground(c.X, c.Z);
            if (c.Form == Form.Bird) { Away(c); foreach (var o in All) if (o != c && o.Form == Form.Bird && (o.Doing == Doing.Rest || o.Doing == Doing.Stroll) && Far(o.X, o.Z, c.X, c.Z) < 5) { Do(o, Doing.Flee); o.Up = 0; Away(o); o.T = -R(0, .25); } } // one goes up, and the others with it
        }
        void Away(One c)
        {
            double x = 0, z = 0; foreach (var f in foes) { double d = Math.Max(.5, Far(f.x, f.z, c.X, c.Z)); x += (c.X - f.x) / (d * d * d); z += (c.Z - f.z) / (d * d * d); }
            c.Choose = (x * x + z * z < 1e-9 ? c.Face : Math.Atan2(x, z)) + R(-.5, .5);
        }
        static double Turn(double from, double to, double most) { double d = to - from; d -= Math.Round(d / (2 * Math.PI)) * 2 * Math.PI; return from + Math.Max(-most, Math.Min(most, d)); }

        void Walk(One c, double dt)
        {
            var way = Way(c.Form); double near = c.Doing == Doing.Gone ? 99 : Alone(c.X, c.Z);
            switch (c.Doing)
            {
                case Doing.Rest:
                    if (near < way.See) { Scare(c); break; } if (!field?.OnGround(c.X, c.Z) ?? false) { Do(c, Doing.Hide); break; } // the ground went from under it
                    if ((c.Left -= dt) > 0) break;
                    for (int i = 0; i < 6; i++) { double a = R(0, 6.3), d = R(1, 3.2); c.GoX = c.X + Math.Sin(a) * d; c.GoZ = c.Z + Math.Cos(a) * d; if (Free(c.GoX, c.GoZ) && Apart(c, c.GoX, c.GoZ) && Alone(c.GoX, c.GoZ) > way.See + 1) { Do(c, Doing.Stroll); break; } }
                    if (c.Doing == Doing.Rest) Settle(c); break;
                case Doing.Stroll:
                    if (near < way.See) { Scare(c); break; } if (Far(c.X, c.Z, c.GoX, c.GoZ) < .12 || c.T > 7 || !Go(c, Math.Atan2(c.GoX - c.X, c.GoZ - c.Z), way.Slow, way.Stride, 7, dt)) Settle(c); break;
                case Doing.Flee:
                    c.Run += dt; if (near > way.See + 2.2) c.Calm += dt; else c.Calm = 0; if (c.Calm > .5) { Settle(c); break; }
                    if ((c.Choose -= dt) <= 0) // the best of a dozen ways, a few times in a second
                    {
                        c.Choose = .18; double best = -99; for (int i = 0; i < 12; i++) { double a = c.Face + i * Math.PI / 6, x = c.X + Math.Sin(a) * 1.1, z = c.Z + Math.Cos(a) * 1.1; if (!Free(x, z)) continue; double far = Free(c.X + Math.Sin(a) * 2.6, c.Z + Math.Cos(a) * 2.6) ? 0 : 1.4, w = Math.Min(5, Alone(x, z)) * 1.6 + Math.Cos(i * Math.PI / 6) * .5 - far; if (w > best) { best = w; c.GoX = a; } }
                        if (best < .9 || c.Run > 3.2) { Do(c, Doing.Hide); break; } // nowhere to run: down into a burrow
                    }
                    if (!Go(c, c.GoX, way.Fast, way.Leap, 14, dt)) c.Choose = 0; break;
                case Doing.Hide: if (c.T > .4) { Do(c, Doing.Gone); c.Left = R(4, 9); } break;
                case Doing.Gone: if ((c.Left -= dt) <= 0) { if (Spot(c, way.See + 2.5)) { Do(c, Doing.Back); c.Face = R(0, 6.3); } else c.Left = R(2, 4); } break;
                case Doing.Back: if (c.T > .7) { Settle(c); c.Act = 1; } break;
            }
            if (c.Doing != Doing.Gone) c.Y = Ground(c.X, c.Z);
        }

        /// <summary>On in that direction, turning first. False: there is no ground there.</summary>
        bool Go(One c, double to, double fast, double stride, double quick, double dt)
        {
            c.Face = Turn(c.Face, to, quick * dt); c.Step += dt / stride; double v = fast; if (c.Form == Form.Hare || c.Form == Form.Frog || c.Form == Form.Bird) { double u = c.Step - Math.Floor(c.Step); v *= u < .7 ? 1.35 : .18; } // by leaps
            double x = c.X + Math.Sin(c.Face) * v * dt, z = c.Z + Math.Cos(c.Face) * v * dt; if (!Free(x, z) || c.Doing == Doing.Stroll && !Apart(c, x, z)) return false; c.X = x; c.Z = z; return true;
        }

        /// <summary>A bird in the air, off or back again. False: it is on the ground.</summary>
        bool Wing(One c, double dt)
        {
            if (c.Doing == Doing.Flee)
            {
                if (c.T < 0) return true; double v = Math.Min(8.5, 1.5 + c.T * 6); c.Face = Turn(c.Face, c.Choose, 6 * dt); c.X += Math.Sin(c.Face) * v * dt; c.Z += Math.Cos(c.Face) * v * dt; c.Up += Math.Min(4.6, 2.4 + c.T * 2) * dt; c.Y = c.Up; c.Step += dt;
                if (c.T > 4.5) { Do(c, Doing.Gone); c.Left = R(5, 11); } return true;
            }
            if (c.Doing == Doing.Gone) { if ((c.Left -= dt) <= 0) { if (Spot(c, 6.5)) { c.GoX = c.X; c.GoZ = c.Z; double a = R(0, 6.3); c.FromX = c.X + Math.Sin(a) * 17; c.FromZ = c.Z + Math.Cos(a) * 17; c.X = c.FromX; c.Z = c.FromZ; c.Y = 12; c.Up = Ground(c.GoX, c.GoZ); c.Face = Math.Atan2(c.GoX - c.X, c.GoZ - c.Z); Do(c, Doing.Back); } else c.Left = R(2, 5); } return true; }
            if (c.Doing != Doing.Back) return false;
            c.Step += dt; double u = Math.Min(1, c.T / 3.2), e = 1 - (1 - u) * (1 - u); c.X = c.FromX + (c.GoX - c.FromX) * e; c.Z = c.FromZ + (c.GoZ - c.FromZ) * e; c.Y = c.Up + 12 * Math.Pow(1 - u, 1.6);
            if (u > .55 && Alone(c.GoX, c.GoZ) < 4) { double y = c.Y; Do(c, Doing.Flee); c.Up = y; Away(c); } else if (u >= 1) Settle(c); return true;
        }

        /// <summary>A butterfly: from flower to flower in the air, higher when somebody comes by.</summary>
        void Flit(One c, double dt)
        {
            if (c.Doing == Doing.Gone) { if ((c.Left -= dt) <= 0) { if (Spot(c, 1)) { Settle(c); c.High = Hover(c); c.Up = 3; } else c.Left = 4; } return; }
            c.Step += dt; double near = Alone(c.X, c.Z); if (near < 1.8 && c.Calm <= 0) { Away(c); c.Calm = 1.6; } c.Calm -= dt; if ((c.Left -= dt) <= 0) { c.Left = R(.5, 1.6); c.Choose = c.Face + R(-1.9, 1.9); c.High = Hover(c); if (Far(c.X, c.Z, 0, 0) > Home || !Free(c.X, c.Z)) c.Choose = Math.Atan2(-c.X, -c.Z); }
            c.Face = Turn(c.Face, c.Choose, 4.5 * dt); double v = c.Calm > 0 ? 2.6 : .9 + .5 * Math.Sin(t * 2.1 + c.Phase); c.X += Math.Sin(c.Face) * v * dt; c.Z += Math.Cos(c.Face) * v * dt;
            c.Up += ((c.Calm > 0 ? 2.7 : c.High) - c.Up) * (1 - Math.Exp(-dt * 1.6)); c.Y = Ground(c.X, c.Z) + c.Up + .13 * Math.Sin(t * 5.3 + c.Phase) + .07 * Math.Sin(t * 8.9 + c.Phase * 2);
        }
    }
}
