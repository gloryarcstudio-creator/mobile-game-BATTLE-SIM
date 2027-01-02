using System;

namespace BattleSim.Core
{
    /// <summary>How long a line of text has to stay to be read by someone who is not in a hurry.</summary>
    public static class Reading
    {
        /// <summary>Seconds: one to notice it, then about fifteen letters a second; never less than a glance.</summary>
        public static double Time(string text) => string.IsNullOrEmpty(text) ? 0 : Math.Max(1.6, 1 + text.Length / 15.0);
    }
}
