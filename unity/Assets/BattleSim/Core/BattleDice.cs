namespace BattleSim.Core
{
    /// <summary>
    /// The prototype's seeded dice (battleDice in index.html, a mulberry32 generator).
    /// The same seed gives the same numbers as the HTML version, so a battle can be replayed from its seed.
    /// </summary>
    public sealed class BattleDice
    {
        uint a;

        public BattleDice(uint seed) { a = seed; }

        /// <summary>Current state; a battle can be saved mid-way and resumed from it.</summary>
        public uint State => a;

        /// <summary>Next number in [0, 1), exactly as Math.random() after battleDice(seed) in the prototype.</summary>
        public double Next()
        {
            unchecked
            {
                a += 0x6D2B79F5u;
                uint t = (a ^ (a >> 15)) * (1u | a);
                t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        /// <summary>A number in [min, max).</summary>
        public double Range(double min, double max) => min + (max - min) * Next();

        /// <summary>A whole number in [0, count).</summary>
        public int Index(int count) => (int)(Next() * count);
    }
}
