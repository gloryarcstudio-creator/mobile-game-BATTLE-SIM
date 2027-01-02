using System;

namespace BattleSim.Core
{
    /// <summary>
    /// How fast the battle is shown: the speed the player has chosen, the pause, the short stop after a heavy blow and the slow end of the battle.
    /// It only says how much of the battle's time goes by; the battle itself runs in the same equal steps whatever is said here.
    /// </summary>
    public sealed class Pace
    {
        /// <summary>The speeds one may choose, in turn; .4 is for a close look.</summary>
        public static readonly double[] Speeds = { 1, 2, 3, .4 };
        /// <summary>The end of the battle is shown so long (seconds) and so slowly; and how slow the stop after a blow is.</summary>
        public const double Finale = 1.7, Slow = .3, Stop = .08;
        double halt;

        public double Speed { get; private set; } = 1;
        public bool Paused;
        /// <summary>Seconds since the battle was decided, by the clock on the wall; below nought while it goes on.</summary>
        public double Since { get; private set; } = -1;
        public bool Decided => Since >= 0;
        /// <summary>The slow end is over: the result may come.</summary>
        public bool Done => Since > Finale;
        /// <summary>How fast the battle goes just now, 1 being its own time.</summary>
        public double Rate { get; private set; } = 1;

        /// <summary>For a new battle; a speed chosen for good is kept, the close look is not.</summary>
        public void Begin() { Paused = false; Since = -1; halt = 0; Rate = 1; if (Speed < 1) Speed = 1; }
        public void Next() { int i = Array.IndexOf(Speeds, Speed); Speed = Speeds[(i + 1) % Speeds.Length]; }
        public void Decide() { if (!Decided) Since = 0; }
        /// <summary>The slow end is not wanted: straight to the result.</summary>
        public void Finish() { Since = Math.Max(Since, Finale + 1e-6); halt = 0; }

        /// <summary>So many seconds have gone by on the wall: how many go by in the battle. It takes the battle's Halt.</summary>
        public double Pass(double raw, Battle b)
        {
            if (b != null) { halt = Math.Max(halt, b.Halt); b.Halt = 0; }
            if (Paused) { Rate = 0; return 0; }
            Rate = Done ? 1 : Decided ? Math.Min(1, Speed) * Slow : Speed; if (Decided) Since += raw;
            if (halt > 0 && !Done) { halt -= raw; Rate *= Stop; } return raw * Rate;
        }
    }
}
