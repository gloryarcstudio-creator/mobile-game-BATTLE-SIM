using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>
    /// The medals (the prototype's MEDALS, v12–v134): checked after every battle but the sandbox's; each is kept with the day it was won.
    /// The same 28 medals with the same conditions as in the prototype.
    /// </summary>
    public static class Medals
    {
        /// <summary>What a finished battle brings to the check (the prototype's checkMedals context).</summary>
        public sealed class Context
        {
            public bool Win, Rush, Final, Daily, Race, RaceCup;
            public int Lost, Sea, Types, Spent, Budget, N0, N1, Three, Bonus, BonusAll, Streak, Wave, Held, Pierce, Net, Sting, Fall, Blind, Lake, Hounds, RaceDiff, RaceRaces, RaceBest, RaceCount;
            public double Time, Healed, Saved;
        }

        public sealed class Medal
        {
            /// <summary>Icon: what stands on the medal, one of Paintbox.Icons or the kind of fighter it is given for.</summary>
            public string Id, Icon, Name, How;
            /// <summary>The bare medal it stands on: a war of the races red, a fighter's green, feats in a row violet, the rest blue.</summary>
            public string Plate => Id.StartsWith("rw") ? "award-war" : Array.IndexOf(Paintbox.Icons, Icon) < 0 ? "award-man" : Id == "stars" || Id == "final" || Id == "master" || Id == "streak" || Id.StartsWith("rush") ? "award-feat" : "award";
            public Func<Context, bool> Test;
        }

        /// <summary>All medals in the prototype's order.</summary>
        public static readonly Medal[] All =
        {
            M("first", "cup", "Первая победа", "Выиграй любой бой.", c => c.Win),
            M("clean", "shield", "Без потерь", "Победи и не потеряй ни одного бойца.", c => c.Win && c.Lost == 0),
            M("fast", "bolt", "Молния", "Победи армию из 20+ бойцов быстрее чем за 15 секунд.", c => c.Win && c.Time < 15 && c.N1 >= 20),
            M("sea", "wave", "Морской бой", "Сбрось в море 10 врагов за один бой.", c => c.Sea >= 10),
            M("mono", "target", "Один в поле воин", "Победи армию из 20+ бойцов бойцами одного вида.", c => c.Win && c.Types == 1 && c.N1 >= 20),
            M("thrift", "coin", "Скупой полководец", "Победи, потратив не больше 70% бюджета.", c => c.Win && !c.Rush && c.Spent <= c.Budget * .7), // not in the rush: its gold piles up by itself
            M("few", "goblin", "Мал, да удал", "Победи армией втрое меньше вражеской.", c => c.Win && c.N0 * 3 <= c.N1),
            M("heal", "healer", "Целебные травы", "Травницы вернули своим 1000 здоровья за бой.", c => c.Healed >= 1000),
            M("stars", "star", "Звездопад", "Собери три звезды на пяти уровнях.", c => c.Three >= 5),
            M("final", "crown", "Последний рубеж", "Победи в финале похода.", c => c.Win && c.Final),
            M("master", "laurel", "Мастер", "Пройди все испытания мастера.", c => c.Bonus >= c.BonusAll),
            M("streak", "calendar", "Три дня подряд", "Выиграй испытание дня три дня подряд.", c => c.Streak >= 3),
            M("rush5", "breaker", "Волнорез", "Отбей 5 волн в «Натиске».", c => c.Wave >= 5),
            M("rush10", "castle", "Неприступная крепость", "Отбей 10 волн в «Натиске».", c => c.Wave >= 10),
            M("ambush", "flag", "Засадный полк", "Победи, когда пять или больше твоих бойцов начали бой с приказом «Стоять».", c => c.Win && c.Held >= 5),
            M("strike", "ballista", "Страйк", "Один болт баллисты ранил четырёх врагов.", c => c.Pierce >= 4),
            M("catch", "netter", "Богатый улов", "Одна сеть ловчего поймала четырёх врагов.", c => c.Net >= 4),
            M("swarm", "bee", "Пчелиный переполох", "Один рой пасечника ужалил восьмерых врагов.", c => c.Sting >= 8),
            M("flag", "banner", "Под знаменем", "Знамёна сберегли своим 400 здоровья за бой.", c => Math.Floor(c.Saved + .5) >= 400),
            M("falls", "falls", "Водопад", "Сбрось трёх врагов с края брода в водопад за один бой.", c => c.Fall >= 3),
            M("hawk", "falcon", "Соколиный глаз", "Соколы сбили врагов с толку 100 раз за один бой.", c => c.Blind >= 100),
            M("pond", "ripples", "Круги на воде", "Сбрось трёх врагов в глубину озера за один бой.", c => c.Lake >= 3),
            M("pack", "houndsman", "Свора на воле", "Твои псы побеждают 10 врагов за один бой.", c => c.Hounds >= 10),
            M("rwin", "swords", "Стенка на стенку", "Победи в битве рас.", c => c.Win && c.Race),
            M("rwhard", "flame", "Против течения", "Победи в битве рас на уровне «Трудно».", c => c.Win && c.Race && c.RaceDiff == 2),
            M("rwmany", "mask", "Многоликий", "Победи в битве рас за каждую расу.", c => c.Race && c.RaceRaces >= c.RaceCount),
            M("rwall", "globe", "Покоритель рас", "Одной расой победи в битве рас все расы.", c => c.Race && c.RaceBest >= c.RaceCount),
            M("rwcup", "cup", "Чемпион рас", "Выиграй турнир битвы рас: одной расой победи все остальные расы подряд.", c => c.RaceCup),
        };

        static Medal M(string id, string icon, string name, string how, Func<Context, bool> test) => new Medal { Id = id, Icon = icon, Name = name, How = how, Test = test };

        /// <summary>
        /// The battle's part of the context: the armies bought (summons and pets left out), the losses, the order «Стоять», the records.
        /// setup is what stood at the start, in the order it was added.
        /// </summary>
        public static Context FromBattle(Battle b, IReadOnlyList<Placement> setup, bool win)
        {
            var bought = b.Roster.Take(setup.Count).ToList();
            var mine = bought.Where(u => u.HomeTeam == 0 && !u.Def.Has("pet")).ToList();
            var foes = bought.Where(u => u.HomeTeam == 1 && !u.Def.Has("pet")).ToList();
            var t = b.Tally;
            return new Context
            {
                Win = win, Lost = mine.Count(u => u.Dead), Time = b.Time, Sea = t.Rings[1], Types = mine.Select(u => u.Def.Id).Distinct().Count(),
                N0 = mine.Count, N1 = foes.Count, Healed = mine.Where(u => u.Def.Id == "healer").Sum(u => u.Healed),
                Held = mine.Count(u => u.Held0), Pierce = t.Pierce, Net = t.Net, Sting = t.Sting, Saved = t.Saved, Fall = t.Fall, Blind = t.Blind, Lake = t.Lake,
                Hounds = b.Roster.Where(u => u.HomeTeam == 0 && u.Def.Id == "hound").Sum(u => u.Kills),
            };
        }

        /// <summary>Medals won now (each once), marked with the day; got maps id to the day it was won.</summary>
        public static List<Medal> Check(Context c, Dictionary<string, string> got, string today)
        {
            var fresh = new List<Medal>();
            foreach (var m in All) if (!got.ContainsKey(m.Id) && m.Test(c)) { got[m.Id] = today; fresh.Add(m); }
            return fresh;
        }

        public static string Save(Dictionary<string, string> got) => string.Join(";", got.Select(kv => kv.Key + "=" + kv.Value));

        public static Dictionary<string, string> Load(string s)
        {
            var got = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(s)) return got;
            foreach (var e in s.Split(';')) { var q = e.Split('='); if (q.Length == 2 && All.Any(m => m.Id == q[0])) got[q[0]] = q[1]; }
            return got;
        }
    }

    /// <summary>
    /// «Летопись» (the prototype's Chron, v31): career totals from every battle but the sandbox's: battles, wins, foes beaten,
    /// foes thrown into the sea, own losses, seconds in battle, and per fighter type how often it went in and the harm it did.
    /// </summary>
    public sealed class Chronicle
    {
        public int Battles, Wins, Kills, Sea, Lost; public double Seconds;
        public string Since = "";
        public readonly Dictionary<string, int> Used = new Dictionary<string, int>();
        public readonly Dictionary<string, long> Dealt = new Dictionary<string, long>();

        /// <summary>Adds a finished battle (everyone who stood in it, summons too, as the prototype's roster).</summary>
        public void Add(Battle b, bool win, string today)
        {
            int k = 0, lost = 0;
            foreach (var x in b.Roster)
            {
                if (x.HomeTeam == 1) { if (x.Dead) k++; continue; }
                var id = x.Def.Id;
                Used[id] = (Used.TryGetValue(id, out var n) ? n : 0) + 1;
                Dealt[id] = (Dealt.TryGetValue(id, out var d) ? d : 0) + (long)Math.Floor(x.Dealt + .5);
                if (x.Dead) lost++;
            }
            Battles++; if (win) Wins++; Kills += k; Sea += b.Tally.Rings[1]; Lost += lost; Seconds = Math.Floor(Seconds + b.Time + .5);
            if (Since == "") Since = today;
        }

        /// <summary>The type that went into battle most often, and the one that did the most harm (null when none yet).</summary>
        public string Favourite => Used.Where(kv => kv.Value > 0).OrderByDescending(kv => kv.Value).Select(kv => kv.Key).FirstOrDefault();
        public string Hardest => Dealt.Where(kv => kv.Value > 0).OrderByDescending(kv => kv.Value).Select(kv => kv.Key).FirstOrDefault();

        public string Save()
        {
            var inv = CultureInfo.InvariantCulture;
            return string.Join("|", Battles, Wins, Kills, Sea, Lost, Seconds.ToString(inv), Since,
                string.Join(";", Used.Select(kv => kv.Key + "=" + kv.Value)), string.Join(";", Dealt.Select(kv => kv.Key + "=" + kv.Value)));
        }

        public static Chronicle Load(string s)
        {
            var c = new Chronicle(); if (string.IsNullOrEmpty(s)) return c;
            var inv = CultureInfo.InvariantCulture;
            try
            {
                var p = s.Split('|'); if (p.Length < 9) return c;
                c.Battles = int.Parse(p[0], inv); c.Wins = int.Parse(p[1], inv); c.Kills = int.Parse(p[2], inv); c.Sea = int.Parse(p[3], inv); c.Lost = int.Parse(p[4], inv);
                c.Seconds = double.Parse(p[5], inv); c.Since = p[6];
                foreach (var e in p[7].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)) { var q = e.Split('='); c.Used[q[0]] = int.Parse(q[1], inv); }
                foreach (var e in p[8].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)) { var q = e.Split('='); c.Dealt[q[0]] = long.Parse(q[1], inv); }
            }
            catch (FormatException) { }
            catch (OverflowException) { }
            catch (IndexOutOfRangeException) { }
            return c;
        }

        public static string Plural(int n, string one, string few, string many) =>
            n % 10 == 1 && n % 100 != 11 ? one : n % 10 >= 2 && n % 10 <= 4 && (n % 100 < 12 || n % 100 > 14) ? few : many;
    }
}
