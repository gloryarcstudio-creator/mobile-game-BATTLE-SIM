using System;

namespace BattleSim.Core
{
    /// <summary>
    /// Watches how evenly the battle runs and says how much of the finery to leave out, so that it stays smooth on a slow phone.
    /// 0: all of it; 1: a little less sharp; 2: plainer ground, fewer sparks; 3: no shadows. It steps down when the picture lags for a few
    /// seconds, tries a step up after a calm battle, and goes back to where it was when leaving things out has not helped.
    /// </summary>
    public sealed class Ease
    {
        public const int Last = 3;
        /// <summary>How long it looks before it judges, and how long it lets a change settle, seconds.</summary>
        public const double Look = 2, Settle = 1;
        /// <summary>A picture that takes longer than this on the average lags; one longer than Gap is no picture but a pause.</summary>
        const double Slow = 1 / 45.0, Gap = .25;
        double span, rest, before; int frames, bad, calm, from, best; bool lagged, vain, raised;

        public int Level { get; private set; }

        /// <summary>One picture of a battle took dt seconds. True: Level is another now.</summary>
        public bool Frame(double dt)
        {
            if (vain || dt <= 0 || dt > Gap) return false;
            if (rest > 0) { rest -= dt; return false; }
            span += dt; frames++; if (span < Look) return false;
            double mean = span / frames; span = 0; frames = 0;
            if (mean <= Slow) { bad = 0; before = 0; calm++; return false; }
            lagged = true; if (++bad < 2) return false;
            bad = 0; if (before == 0) { before = mean; from = Level; }
            if (Level == Last)
            {
                if (from == Last || mean < before * .85) return false; // it helps, if not enough
                Level = from; vain = true; return true; // it is not the drawing that takes so long: let it at least look well
            }
            if (raised) { raised = false; best = Level + 1; }
            Level++; rest = Settle; return true;
        }

        /// <summary>A battle begins. True: Level is another now, after a calm one it may be finer.</summary>
        public bool Begin()
        {
            bool up = !vain && !lagged && calm >= 4 && Level > best; span = 0; frames = 0; bad = 0; calm = 0; before = 0; lagged = false; rest = Settle;
            raised = up; if (up) Level--; return up;
        }

        /// <summary>All of it again, and looking anew.</summary>
        public void Reset() { Level = 0; best = 0; span = 0; frames = 0; bad = 0; calm = 0; before = 0; rest = Settle; lagged = vain = raised = false; }

        public string Save() => Level.ToString(System.Globalization.CultureInfo.InvariantCulture);
        public static Ease Load(string s) => new Ease { rest = Settle, Level = int.TryParse(s, out int n) ? Math.Max(0, Math.Min(Last, n)) : 0 };
    }
}
