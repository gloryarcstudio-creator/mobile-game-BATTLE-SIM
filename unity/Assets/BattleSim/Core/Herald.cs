using System;
using System.Collections.Generic;

namespace BattleSim.Core
{
    /// <summary>A bright moment of the battle in a word or two: whose it is (0 blue, 1 red, 2 nobody's) and how much it matters.</summary>
    public readonly struct Shout
    {
        public readonly string Text; public readonly int Team; public readonly double Weight;
        public Shout(string text, int team, double weight) { Text = text; Team = team; Weight = weight; }
    }

    /// <summary>
    /// Shows the battle's bright moments one at a time: a stronger one takes the place of a weaker one, an equal or a weaker one that comes
    /// too soon is not shown at all. How large, how clear and how high the words stand at each moment is reckoned here too.
    /// </summary>
    public sealed class Herald
    {
        /// <summary>For so long a line gives way only to a stronger one, and for so long it is seen, seconds.</summary>
        public const double Held = 1.3, Life = 1.6;
        double age = 1e9, weight;

        public string Text { get; private set; }
        public int Team { get; private set; }
        public bool Speaking => Text != null && age < Life;

        public void Clear() { Text = null; age = 1e9; weight = 0; }

        /// <summary>Takes what has been shouted since the last time and empties the list.</summary>
        public void Hear(List<Shout> said)
        {
            foreach (var s in said) { if (Text != null && age < Held && s.Weight <= weight) continue; Text = s.Text; Team = s.Team; weight = s.Weight; age = 0; }
            said.Clear();
        }

        public void Step(double dt) { if (Text == null) return; age += dt; if (age >= Life) Text = null; }

        static double Between(double t, double t0, double t1, double a, double b) { double k = Math.Max(0, Math.Min(1, (t - t0) / (t1 - t0))); k = k * (2 - k); return a + (b - a) * k; }
        double At => age / Life;
        /// <summary>It springs up a little larger than it is, stands, and goes.</summary>
        public double Size => At < .12 ? Between(At, 0, .12, .55, 1.12) : Between(At, .12, .22, 1.12, 1);
        public double Clear01 => At < .12 ? Between(At, 0, .12, 0, 1) : 1 - Between(At, .78, 1, 0, 1);
        /// <summary>How far it has floated up, as a share of its own height.</summary>
        public double Lift => Between(At, .78, 1, 0, .25);
    }
}
