using System;
using System.Collections.Generic;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>One placed fighter before the battle: type, side (0 blue, 1 red) and spot on the field.</summary>
    public readonly struct Placement
    {
        public readonly string Type;
        public readonly int Team;
        public readonly double X, Z;
        public Placement(string type, int team, double x, double z) { Type = type; Team = team; X = x; Z = z; }
    }

    /// <summary>What a battle ended with (the prototype's simulate() result).</summary>
    public sealed class BattleResult
    {
        /// <summary>0 blue, 1 red, -1 nobody (time ran out with both sides still armed).</summary>
        public int Winner;
        public double Time;
        public int BlueLeft, RedLeft;
    }

    /// <summary>
    /// The battle itself, ported from the prototype (Unit.update, pickTarget, attack, hurt, separate, step, simulate).
    /// u2 covers what the first fighters of the people need: walking, turning, crowding, knock-back, falling off the island,
    /// melee blows, arrow volleys (with pinning) and healing. Fighters with special skills are added step by step;
    /// <see cref="IsSupported"/> tells which ones already fight as in the prototype.
    /// Runs on a fixed step of 1/60 s, with all chance from one <see cref="BattleDice"/>, so a seed replays the same battle.
    /// </summary>
    public sealed class Battle
    {
        public const double Step = 1.0 / 60;
        /// <summary>The «Остров» field: one round island of this radius around the centre.</summary>
        public const double IslandRadius = 25.5;
        /// <summary>Height of the sea below the island (the prototype's WATER_Y).</summary>
        public const double WaterY = -14;

        public readonly GameData Data;
        public readonly BattleDice Dice;
        public readonly List<Fighter> Fighters = new List<Fighter>();
        public readonly List<Arrow> Arrows = new List<Arrow>();
        public double Time { get; private set; }

        readonly List<Fighter>[] alive = { new List<Fighter>(), new List<Fighter>() };

        public Battle(GameData data, uint seed)
        {
            Data = data;
            Dice = new BattleDice(seed);
        }

        /// <summary>The skill-free kinds this step knows. A fighter of another kind, or with a skill key, is not ported yet.</summary>
        static readonly HashSet<string> Kinds = new HashSet<string> { "melee", "arrow", "heal" };
        /// <summary>Skill keys this step handles, besides the common stats.</summary>
        static readonly HashSet<string> Known = new HashSet<string> { "knock", "armor", "aoe", "pin", "heal" };

        public static bool IsSupported(UnitDef d) =>
            Kinds.Contains(d.Kind) && d.Stats.Keys.All(Known.Contains) && d.Flags.All(f => f == "brace") && d.Texts.Count == 0 && d.Versus.Count == 0;

        internal double Rand(double a, double b) => a + (b - a) * Dice.Next();

        public Fighter Add(Placement p)
        {
            var def = Data.Unit(p.Type);
            if (!IsSupported(def)) throw new NotSupportedException($"fighter '{def.Id}' ({def.Name}) is not ported yet");
            var f = new Fighter(this, def, p.Team, p.X, p.Z);
            Fighters.Add(f);
            return f;
        }

        public IReadOnlyList<Fighter> Alive(int team) => alive[team];

        public static bool OnGround(double x, double z) => x * x + z * z < IslandRadius * IslandRadius;

        /// <summary>Healers alone cannot hurt anyone: a side with only them has lost.</summary>
        bool Armed(int team) => alive[team].Any(u => u.Def.Kind != "heal");

        /// <summary>One fixed step of the whole battle (the prototype's step()).</summary>
        public void Tick()
        {
            const double dt = Step;
            alive[0].Clear(); alive[1].Clear();
            foreach (var u in Fighters) if (!u.Dead && !u.Removed) alive[u.Team].Add(u);
            Time += dt;
            for (int i = 0; i < Fighters.Count; i++) if (!Fighters[i].Removed) Fighters[i].Update(dt);
            Separate();
            UpdateArrows(dt);
            Fighters.RemoveAll(u => u.Removed);
        }

        public bool Over => !(alive[0].Count > 0 && alive[1].Count > 0 && Armed(0) && Armed(1));

        /// <summary>A whole battle without drawing (the prototype's simulate(setup, maxT)).</summary>
        public static BattleResult Simulate(GameData data, IEnumerable<Placement> setup, uint seed, double maxT = 150)
        {
            var b = new Battle(data, seed);
            foreach (var p in setup) b.Add(p);
            b.Tick();
            double t = 0;
            while (t < maxT)
            {
                b.Tick(); t += Step;
                if (b.Over) break;
            }
            int n0 = b.alive[0].Count, n1 = b.alive[1].Count;
            bool a0 = b.Armed(0), a1 = b.Armed(1);
            int w = n1 == 0 && n0 > 0 ? 0 : n0 == 0 && n1 > 0 ? 1 : a0 && !a1 ? 0 : a1 && !a0 ? 1 : -1;
            return new BattleResult { Winner = w, Time = Math.Round(t, 1), BlueLeft = n0, RedLeft = n1 };
        }

        /// <summary>Fighters push each other apart, the heavier one moving less (the prototype's separate()).</summary>
        void Separate()
        {
            var list = Fighters;
            for (int i = 0; i < list.Count; i++)
            {
                var a = list[i];
                if (a.Dead || a.Removed || a.Y > .3 || a.Y < -.1) continue;
                for (int j = i + 1; j < list.Count; j++)
                {
                    var b = list[j];
                    if (b.Dead || b.Removed || b.Y > .3 || b.Y < -.1) continue;
                    double dx = b.X - a.X, dz = b.Z - a.Z, rr = a.R + b.R;
                    if (Math.Abs(dx) >= rr || Math.Abs(dz) >= rr) continue;
                    double d2 = dx * dx + dz * dz;
                    if (d2 >= rr * rr || d2 < 1e-8) continue;
                    double d = Math.Sqrt(d2), o = (rr - d) / d, wa = b.Mass / (a.Mass + b.Mass), wb = 1 - wa;
                    MoveIfGround(a, -dx * o * wa, -dz * o * wa);
                    MoveIfGround(b, dx * o * wb, dz * o * wb);
                }
            }
        }

        static void MoveIfGround(Fighter u, double dx, double dz)
        {
            double nx = u.X + dx, nz = u.Z + dz;
            if (OnGround(nx, nz) || !OnGround(u.X, u.Z)) { u.X = nx; u.Z = nz; }
        }

        internal void Shoot(Fighter from, Fighter t)
        {
            const double speed = 20;
            double dist = Hypot(t.X - from.X, t.Z - from.Z), T = Math.Max(.25, dist / speed);
            double err = .5 + dist * .03;
            double tx = t.X + t.MoveX * T + Rand(-err, err), tz = t.Z + t.MoveZ * T + Rand(-err, err);
            Arrows.Add(new Arrow
            {
                Team = from.Team, Source = from, SX = from.X, SZ = from.Z, TX = tx, TZ = tz, T = T,
                Damage = from.Def.Damage, Aoe = from.Def.Stat("aoe"), Pin = from.Def.Stat("pin"),
            });
        }

        void UpdateArrows(double dt)
        {
            for (int i = Arrows.Count - 1; i >= 0; i--)
            {
                var p = Arrows[i];
                p.Time += dt;
                if (p.Time < p.T) continue;
                Arrows.RemoveAt(i);
                // volley: full damage to the one it lands on, 40% to everyone around; all but braced shields get pinned
                var foes = alive[1 - p.Team];
                Fighter hit = null; double hd = 1e9;
                foreach (var u in foes)
                {
                    if (u.Dead) continue;
                    double dd = Hypot(u.X - p.TX, u.Z - p.TZ);
                    if (dd < u.R + .45 && dd < hd) { hd = dd; hit = u; }
                }
                if (hit == null) continue;
                foreach (var u in foes.ToList())
                {
                    bool side = u != hit;
                    if (u.Dead || (side && Hypot(u.X - p.TX, u.Z - p.TZ) > p.Aoe + u.R)) continue;
                    u.Hurt(p.Damage * (side ? .4 : 1) * Rand(.85, 1.15),
                        side ? u.X - p.TX : p.TX - p.SX, side ? u.Z - p.TZ : p.TZ - p.SZ,
                        side ? .6 : 1.2, side ? .1 : .3, true, p.Source);
                    if (!u.Braced) u.Slow = Math.Max(u.Slow, p.Pin);
                }
            }
        }

        internal static double Hypot(double x, double z) => Math.Sqrt(x * x + z * z);
    }

    /// <summary>An arrow in flight: it lands where the target was going to be, give or take the archer's aim.</summary>
    public sealed class Arrow
    {
        public int Team;
        public Fighter Source;
        public double SX, SZ, TX, TZ, T, Time, Damage, Aoe, Pin;
        /// <summary>0 at the bow, 1 where it lands (for drawing).</summary>
        public double Progress => Math.Min(1, Time / T);
    }

    /// <summary>A fighter on the field (the prototype's Unit, without the drawing).</summary>
    public sealed class Fighter
    {
        readonly Battle b;
        public readonly UnitDef Def;
        public readonly int Team;
        public double X, Z, Y, KX, KZ, VY, MoveX, MoveZ, Face;
        public double Hp, MaxHp, R, Mass;
        public double Cd, Speed, Wake, Retarget, Slow, Unbrace;
        public bool Dead, Removed, Fell;
        public Fighter Target, Near;
        /// <summary>Seconds since the last swing, shot or heal (for animation).</summary>
        public double Attacking;
        public double Dealt, Healed;
        public int Kills;

        internal Fighter(Battle battle, UnitDef def, int team, double x, double z)
        {
            b = battle; Def = def; Team = team; X = x; Z = z;
            Hp = MaxHp = def.Hp; R = def.Radius; Mass = def.Mass;
            Face = team == 0 ? Math.PI : 0;
            // the same draws, in the same order, as the prototype's constructor (cd, phase, speed, wake, beat)
            Cd = b.Rand(.2, def.Cooldown);
            b.Rand(0, 6);
            Speed = def.Speed * b.Rand(.92, 1.08);
            Wake = b.Rand(0, .4);
            b.Rand(0, 1);
        }

        public bool Braced => Def.Has("brace") && !(Unbrace > 0);

        public double Hurt(double amount, double dx, double dz, double knock, double lift, bool ranged, Fighter src)
        {
            if (Dead) return 0;
            if (ranged && Def.Stats.TryGetValue("armor", out var armor)) amount *= armor;
            if (Braced) { knock *= .35; lift *= .35; }
            amount = Math.Min(amount, Hp);
            Hp -= amount;
            double L = Battle.Hypot(dx, dz); if (L == 0) L = 1;
            dx /= L; dz /= L;
            KX += dx * knock / Mass; KZ += dz * knock / Mass; VY += lift / Mass;
            if (src != null && src.Team != Team) src.Dealt += amount;
            if (Hp <= 0)
            {
                if (src != null && src.Team != Team) src.Kills++;
                Die();
            }
            return amount;
        }

        void Die()
        {
            if (Dead) return;
            Dead = true; Hp = 0;
        }

        internal void Update(double dt)
        {
            var d = Def;
            X += KX * dt; Z += KZ * dt;
            bool g = Y > -1 && Battle.OnGround(X, Z);
            if (Y > 0 || VY > 0 || !g) { VY -= 24 * dt; Y += VY * dt; }
            if (g && Y < 0) { Y = 0; VY = 0; }
            bool grounded = Y <= .001 && g;
            double fr = grounded ? Math.Exp(-6 * dt) : Math.Exp(-.3 * dt);
            KX *= fr; KZ *= fr;
            if (!Fell && Y < -2.5 && !g) { Fell = true; Die(); }
            if (Y < Battle.WaterY + .3) { Removed = true; Dead = true; return; } // into the sea
            if (Dead) return;
            if (Slow > 0) Slow -= dt;
            if (Unbrace > 0) Unbrace -= dt;
            if (Attacking > 0) Attacking = Math.Max(0, Attacking - dt);
            MoveX = MoveZ = 0;
            Cd -= dt;

            if (!(grounded && (Wake -= dt) <= 0 && Battle.Hypot(KX, KZ) < 2.5)) return;
            Retarget -= dt;
            if (Retarget <= 0 || Target == null || Target.Dead) { PickTarget(); Retarget = b.Rand(.35, .6); }
            var t = Target;
            if (t == null) return;

            double tdx = t.X - X, tdz = t.Z - Z, dist = Battle.Hypot(tdx, tdz); if (dist == 0) dist = .001;
            double reach = d.Range + R + t.R;
            bool want = dist > reach, away = false, canAct = true;
            bool healer = d.Kind == "heal";
            if (healer)
            {
                if (t.Team != Team) { want = dist < 7; away = true; canAct = false; }
                else if (t.Hp >= t.MaxHp * .97) { reach = 3; want = dist > reach; canAct = false; }
            }
            double fx = tdx, fz = tdz, fd = dist;
            if (d.Kind == "arrow")
            {
                // an archer steps back from whoever comes too close
                var n = Near;
                if (n != null && !n.Dead) { fx = n.X - X; fz = n.Z - Z; fd = Battle.Hypot(fx, fz); if (fd == 0) fd = .001; }
                if (fd < 2.5) { want = true; away = true; }
            }
            double mx, mz;
            if (away) { mx = -fx / fd; mz = -fz / fd; }
            else
            {
                mx = t.X - X; mz = t.Z - Z;
                double ml = Battle.Hypot(mx, mz); if (ml == 0) ml = .001;
                mx /= ml; mz /= ml;
            }
            double goalFace = want && !away ? Math.Atan2(mx, mz) : Math.Atan2(tdx, tdz);
            double df = goalFace - Face;
            while (df > Math.PI) df -= Math.PI * 2;
            while (df < -Math.PI) df += Math.PI * 2;
            const double turn = 9;
            Face += Clamp(df, -turn * dt, turn * dt);
            if (want)
            {
                double s = Speed * (away ? .35 : 1) * (Slow > 0 ? .65 : 1);
                double nx = X + mx * s * dt, nz = Z + mz * s * dt;
                if (Battle.OnGround(nx, nz)) { X = nx; Z = nz; }
                else if (Battle.OnGround(nx, Z)) X = nx;
                else if (Battle.OnGround(X, nz)) Z = nz;
                MoveX = mx * s; MoveZ = mz * s;
            }
            else if (canAct && Cd <= 0 && Math.Abs(df) < .6)
            {
                Cd = d.Cooldown * b.Rand(.9, 1.1);
                Attack(t, tdx / dist, tdz / dist);
            }
        }

        void Attack(Fighter t, double nx, double nz)
        {
            var d = Def;
            switch (d.Kind)
            {
                case "melee":
                    Attacking = .3;
                    t.Hurt(d.Damage * b.Rand(.85, 1.15), nx, nz, d.Stat("knock"), .8, false, this);
                    break;
                case "arrow":
                    Attacking = .3;
                    b.Shoot(this, t);
                    break;
                case "heal":
                    int n = 0;
                    foreach (var u in b.Alive(Team))
                    {
                        if (u.Dead || !(u.Hp < u.MaxHp) || u.Slow > 0) continue;
                        if ((u.X - t.X) * (u.X - t.X) + (u.Z - t.Z) * (u.Z - t.Z) >= 12.25) continue;
                        double h0 = u.Hp;
                        u.Hp = Math.Min(u.MaxHp, u.Hp + d.Stat("heal"));
                        Healed += u.Hp - h0; n++;
                    }
                    if (n > 0) Attacking = .3; else Cd = .3;
                    break;
            }
        }

        void PickTarget()
        {
            Fighter best = null; double bd = 1e9;
            var foes = b.Alive(1 - Team);
            if (Def.Kind == "heal")
            {
                // the most wounded friend near her; else she keeps by the nearest one
                foreach (var u in b.Alive(Team))
                {
                    if (u == this || u.Def.Kind == "heal") continue;
                    double dd = Battle.Hypot(u.X - X, u.Z - Z), need = 1 - u.Hp / u.MaxHp;
                    double score = need > .03 ? dd - need * 20 : dd + 40;
                    if (score < bd) { bd = score; best = u; }
                }
                if (best != null) { Target = best; return; }
            }
            if (Def.Kind == "arrow")
            {
                // volley: the densest group in range (shields count less), else walk to the nearest foe
                double R0 = Def.Range + R, aoe = Def.Stat("aoe") + .5, A2 = aoe * aoe, nd = 1e9;
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z);
                    if (dd < nd) { nd = dd; Near = f; }
                    double score = dd + b.Rand(0, .8) + 100;
                    if (dd < R0 + f.R)
                    {
                        score = dd * .05 - (f.Def.Stats.ContainsKey("armor") ? 0 : 1);
                        foreach (var o in foes)
                            if ((o.X - f.X) * (o.X - f.X) + (o.Z - f.Z) * (o.Z - f.Z) < A2) score -= 3 * o.Def.Stat("armor", 1);
                    }
                    if (score < bd) { bd = score; best = f; }
                }
            }
            else
            {
                foreach (var f in foes)
                {
                    double dd = Battle.Hypot(f.X - X, f.Z - Z) + b.Rand(0, .8);
                    if (dd < bd) { bd = dd; best = f; }
                }
            }
            Target = best;
        }

        static double Clamp(double v, double lo, double hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
