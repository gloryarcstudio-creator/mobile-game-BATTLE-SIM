using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>
    /// The player's daily challenge record (the prototype's 'isl-daily'): each day's best stars and the gold they took, the tries,
    /// and the streak of days won in a row (alive while today or yesterday was won), with its best.
    /// </summary>
    public sealed class DailyRecord
    {
        public sealed class DayRec { public int Stars, Spent, Tries; }
        public readonly Dictionary<string, DayRec> Days = new Dictionary<string, DayRec>();
        public int Streak, Best;
        public string LastWin = "";

        public static string ShiftDay(string day, int k) => DateTime.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddDays(k).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>The streak as it stands on a day: alive if that day or the one before was won; a clock set back keeps the stored one.</summary>
        public int StreakOn(string day) =>
            string.CompareOrdinal(LastWin, day) > 0 ? Streak : LastWin != "" && (LastWin == day || LastWin == ShiftDay(day, -1)) ? Streak : 0;

        public DayRec Of(string day) => Days.TryGetValue(day, out var r) ? r : null;

        /// <summary>Notes a battle on a day's challenge. True when a win beats an earlier win of that day.</summary>
        public bool Result(string day, bool win, int stars, int spent)
        {
            if (!Days.TryGetValue(day, out var rec)) Days[day] = rec = new DayRec();
            rec.Tries++;
            bool better = false;
            if (win)
            {
                if (rec.Stars == 0 || stars > rec.Stars || (stars == rec.Stars && spent < rec.Spent)) { better = rec.Stars > 0; rec.Stars = stars; rec.Spent = spent; }
                if (LastWin == "" || string.CompareOrdinal(day, LastWin) > 0) { Streak = LastWin == ShiftDay(day, -1) ? Streak + 1 : 1; LastWin = day; }
                Streak = Math.Max(1, Streak);
                Best = Math.Max(Best, Streak);
            }
            foreach (var old in Days.Keys.OrderBy(k => k, StringComparer.Ordinal).Take(Math.Max(0, Days.Count - 30)).ToList()) Days.Remove(old); // the last 30 days are kept
            return better;
        }

        /// <summary>As a short string to keep: "streak|best|lastWin|day:stars:spent:tries;..." and back (anything odd is dropped).</summary>
        public string Save() => $"{Streak}|{Best}|{LastWin}|" + string.Join(";", Days.Select(kv => $"{kv.Key}:{kv.Value.Stars}:{kv.Value.Spent}:{kv.Value.Tries}"));
        public static DailyRecord Load(string s)
        {
            var d = new DailyRecord();
            if (string.IsNullOrEmpty(s)) return d;
            var p = s.Split('|');
            if (p.Length != 4) return d;
            int.TryParse(p[0], out d.Streak); int.TryParse(p[1], out d.Best); d.Streak = Math.Max(0, d.Streak); d.Best = Math.Max(0, d.Best);
            d.LastWin = IsDay(p[2]) ? p[2] : "";
            foreach (var e in p[3].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var f = e.Split(':');
                if (f.Length == 4 && IsDay(f[0]) && int.TryParse(f[1], out var st) && int.TryParse(f[2], out var sp) && int.TryParse(f[3], out var tr))
                    d.Days[f[0]] = new DayRec { Stars = Math.Max(0, Math.Min(3, st)), Spent = Math.Max(0, sp), Tries = Math.Max(0, tr) };
            }
            return d;
        }
        static bool IsDay(string s) => DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

        /// <summary>The Russian word for a number of days (день, дня, дней).</summary>
        public static string Plural(int n) => n % 10 == 1 && n % 100 != 11 ? "день" : n % 10 >= 2 && n % 10 <= 4 && (n % 100 < 12 || n % 100 > 14) ? "дня" : "дней";
    }
}
