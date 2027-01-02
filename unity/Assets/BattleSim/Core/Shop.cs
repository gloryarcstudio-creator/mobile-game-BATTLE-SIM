using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BattleSim.Core
{
    /// <summary>
    /// «Искры» (the prototype's Sparks, v345): the one currency, earned by playing. 20 per new star in the campaign and the trials,
    /// 50 per new medal, the daily's first win of the day 30 + 10 per day of the streak after the first (100 at most), any other
    /// win 5 (20 such a day). The sandbox pays nothing. The first time it opens it pays for the stars and medals already won.
    /// Nothing in a battle reads it.
    /// </summary>
    public sealed class Sparks
    {
        public const int Star = 20, Medal = 50, Win = 5, WinMax = 20, Dly = 30, DlyStep = 10, DlyMax = 100;
        /// <summary>Balance, earned in all, the day the small wins are counted for, small wins paid that day, the last daily day paid.</summary>
        public int N, Total, Wins; public string Day = "", DailyPaid = "";

        /// <summary>A wallet opened for the first time: what the player already won turns into sparks.</summary>
        public static Sparks First(int stars, int medals, string today) { int n = stars * Star + medals * Medal; return new Sparks { N = n, Total = n, Day = today }; }

        void Roll(string today) { if (Day != today) { Day = today; Wins = 0; } }

        public int Add(int k) { N = Math.Max(0, N + k); if (k > 0) Total += k; return N; }

        /// <summary>
        /// Pays a finished battle (after the medals): returns the sum and its parts for the result line, or 0.
        /// daily is the day being played (null if not the daily); streak the daily streak after this battle.
        /// </summary>
        public int Result(bool win, int newStars, int medals, string daily, int streak, string today, List<string> parts)
        {
            Roll(today); int sum = 0;
            if (newStars > 0) { int k = newStars * Star; sum += k; parts.Add($"★ {(newStars > 1 ? "новые звёзды" : "новая звезда")} +{k}"); }
            if (daily != null && win && DailyPaid != daily)
            {
                int k = Math.Min(DlyMax, Dly + DlyStep * (Math.Max(1, streak) - 1));
                DailyPaid = daily; sum += k; parts.Add($"испытание дня +{k}");
            }
            else if (win && newStars == 0 && Wins < WinMax) { Wins++; sum += Win; parts.Add($"победа +{Win}"); }
            if (medals > 0) { int k = medals * Medal; sum += k; parts.Add($"🏅 {(medals > 1 ? "награды" : "награда")} +{k}"); }
            if (sum > 0) Add(sum);
            return sum;
        }

        public static string Word(int n) => Chronicle.Plural(n, "Искра", "Искры", "Искр");

        public string Save() => string.Join("|", N, Total, Day, Wins, DailyPaid);
        public static Sparks Load(string s)
        {
            if (string.IsNullOrEmpty(s)) return null;
            var p = s.Split('|'); if (p.Length < 5) return null;
            try { var o = new Sparks { N = int.Parse(p[0], CultureInfo.InvariantCulture), Total = int.Parse(p[1], CultureInfo.InvariantCulture), Day = p[2], Wins = int.Parse(p[3], CultureInfo.InvariantCulture), DailyPaid = p[4] }; o.N = Math.Max(0, o.N); o.Total = Math.Max(o.N, o.Total); return o; }
            catch (FormatException) { return null; }
            catch (OverflowException) { return null; }
        }
    }

    /// <summary>
    /// «Магазин» (the prototype's Shop, v346–v348): army colours and victory effects for sparks. A colour repaints only the player's
    /// side; a look only, no fight reads it.
    /// </summary>
    public sealed class Shop
    {
        public sealed class Colour { public string Id, Name, Adj; public int Price; public uint Main, Dark, Light; }
        public sealed class Effect { public string Id, Name, Icon; public int Price; }

        public static readonly Colour[] Colours =
        {
            new Colour { Id = "blue", Name = "Синий", Adj = "синяя", Price = 0, Main = 0x3d6fd6, Dark = 0x274a9a, Light = 0x8fb0f0 },
            new Colour { Id = "emerald", Name = "Изумрудный", Adj = "изумрудная", Price = 300, Main = 0x2f9e57, Dark = 0x1d6a39, Light = 0x8fdcaa },
            new Colour { Id = "violet", Name = "Фиолетовый", Adj = "фиолетовая", Price = 300, Main = 0x7b4fd3, Dark = 0x51338f, Light = 0xbda4f0 },
            new Colour { Id = "gold", Name = "Золотой", Adj = "золотая", Price = 300, Main = 0xe2a31c, Dark = 0x9c6c0f, Light = 0xf6d98a },
            new Colour { Id = "teal", Name = "Бирюзовый", Adj = "бирюзовая", Price = 300, Main = 0x17a3a8, Dark = 0x0e6e72, Light = 0x86dcdf },
            new Colour { Id = "coal", Name = "Угольный", Adj = "угольная", Price = 300, Main = 0x464c57, Dark = 0x272a31, Light = 0xa2a9b6 },
        };
        public static readonly Effect[] Effects =
        {
            new Effect { Id = "confetti", Name = "Конфетти", Icon = "🎉", Price = 0 },
            new Effect { Id = "gold", Name = "Золотой дождь", Icon = "💰", Price = 400 },
            new Effect { Id = "petals", Name = "Лепестки", Icon = "🌸", Price = 400 },
            new Effect { Id = "stars", Name = "Звездопад", Icon = "🌟", Price = 400 },
            new Effect { Id = "salute", Name = "Салют", Icon = "🎆", Price = 400 },
        };

        public readonly List<string> Own = new List<string> { "blue" }, FxOwn = new List<string> { "confetti" };
        public string Col = "blue", Fx = "confetti";

        public Colour Wearing => Colours.First(c => c.Id == Col);
        public Effect Showing => Effects.First(f => f.Id == Fx);

        public enum Buy { Ok, Owned, Poor, Unknown }

        /// <summary>Buys a colour for sparks and wears it.</summary>
        public Buy BuyColour(string id, Sparks wallet)
        {
            var c = Colours.FirstOrDefault(x => x.Id == id); if (c == null) return Buy.Unknown;
            if (Own.Contains(id)) return Buy.Owned;
            if (wallet.N < c.Price) return Buy.Poor;
            wallet.Add(-c.Price); Own.Add(id); Col = id; return Buy.Ok;
        }

        /// <summary>Buys a victory effect for sparks and shows it from now on.</summary>
        public Buy BuyEffect(string id, Sparks wallet)
        {
            var f = Effects.FirstOrDefault(x => x.Id == id); if (f == null) return Buy.Unknown;
            if (FxOwn.Contains(id)) return Buy.Owned;
            if (wallet.N < f.Price) return Buy.Poor;
            wallet.Add(-f.Price); FxOwn.Add(id); Fx = id; return Buy.Ok;
        }

        public bool Wear(string id) { if (!Own.Contains(id)) return false; Col = id; return true; }
        public bool Show(string id) { if (!FxOwn.Contains(id)) return false; Fx = id; return true; }

        public string Save() => string.Join("|", string.Join(",", Own), Col, string.Join(",", FxOwn), Fx);
        public static Shop Load(string s)
        {
            var o = new Shop(); if (string.IsNullOrEmpty(s)) return o;
            var p = s.Split('|'); if (p.Length < 4) return o;
            foreach (var id in p[0].Split(',')) if (Colours.Any(c => c.Id == id) && !o.Own.Contains(id)) o.Own.Add(id);
            foreach (var id in p[2].Split(',')) if (Effects.Any(c => c.Id == id) && !o.FxOwn.Contains(id)) o.FxOwn.Add(id);
            if (o.Own.Contains(p[1])) o.Col = p[1];
            if (o.FxOwn.Contains(p[3])) o.Fx = p[3];
            return o;
        }
    }

    /// <summary>
    /// Rewarded videos and ads between battles (the prototype's Ads, v356–v359): at most 10 videos a day; a gift of 50 sparks a day for one;
    /// an ad between battles at most once per 3 battles and 4 minutes, never on the first day, in the first 10 levels, after two losses
    /// in a row, or once «Без рекламы» is bought. The videos themselves come from the platform (see IAds).
    /// </summary>
    public sealed class Ads
    {
        public const int Limit = 10, Gift = 50, Every = 3, NewLevels = 10; public const long GapMs = 4 * 60 * 1000;
        public string Day = "", GiftDay = "", First = ""; public int Watched, Battles, Losses; public long LastAt;
        /// <summary>«Без рекламы» or the starter pack: no ads between battles, rewards without a video.</summary>
        public bool Off;

        void Roll(string today) { if (Day != today) { Day = today; Watched = 0; } if (First == "") First = today; }
        public int Left(string today) { Roll(today); return Math.Max(0, Limit - Watched); }
        public bool GiftReady(string today) => GiftDay != today && (Left(today) > 0 || Off);

        /// <summary>A rewarded video was watched to the end (or none was needed).</summary>
        public void Watched1(string today, long nowMs) { Roll(today); if (!Off) Watched++; LastAt = nowMs; }
        public void TookGift(string today) => GiftDay = today;

        /// <summary>Counts a finished battle (not the sandbox's).</summary>
        public void Battle(bool win) { Battles++; Losses = win ? 0 : Losses + 1; }

        /// <summary>Is an ad between battles due as the player leaves this result screen?</summary>
        public bool Due(string today, long nowMs, int levelsWon)
        {
            Roll(today);
            if (Off || First == today || levelsWon < NewLevels) return false;
            if (Battles < Every || nowMs - LastAt < GapMs) return false;
            return Losses < 2;
        }

        public void ShownBetween(long nowMs) { Battles = 0; LastAt = nowMs; }

        public string Save() => string.Join("|", Day, Watched, GiftDay, First, Battles, LastAt, Losses);
        public static Ads Load(string s)
        {
            var o = new Ads(); if (string.IsNullOrEmpty(s)) return o;
            var p = s.Split('|'); if (p.Length < 7) return o;
            var inv = CultureInfo.InvariantCulture;
            try { o.Day = p[0]; o.Watched = int.Parse(p[1], inv); o.GiftDay = p[2]; o.First = p[3]; o.Battles = int.Parse(p[4], inv); o.LastAt = long.Parse(p[5], inv); o.Losses = int.Parse(p[6], inv); }
            catch (FormatException) { }
            catch (OverflowException) { }
            return o;
        }
    }

    /// <summary>Paid items (the prototype's IAP, v359): «Без рекламы» and the one-time starter pack. The payment itself is the store's (see IStore).</summary>
    public sealed class Iap
    {
        public sealed class Item { public string Id, Icon, Name, Price, Desc; }
        public static readonly Item[] Items =
        {
            new Item { Id = "noads", Icon = "🚫📺", Name = "Без рекламы", Price = "$2.99", Desc = "Навсегда убирает рекламу между боями. Награды за ролики приходят сразу, без ролика." },
            new Item { Id = "starter", Icon = "🎒", Name = "Набор новичка", Price = "$4.99", Desc = "Без рекламы, 1000 Искр и золотой цвет армии. Можно купить один раз." },
        };
        public readonly List<string> Own = new List<string>();

        public bool Has(string id) => Own.Contains(id);
        /// <summary>Shown as bought: the starter pack includes «Без рекламы».</summary>
        public bool Got(string id) => Has(id) || (id == "noads" && Has("starter"));
        public bool AdsOff => Has("noads") || Has("starter");

        /// <summary>A payment went through (or a purchase was restored): what it brings.</summary>
        public bool Grant(string id, Sparks wallet, Shop shop, Ads ads)
        {
            if (!Items.Any(x => x.Id == id) || Has(id)) return false;
            Own.Add(id);
            if (id == "starter") { wallet.Add(1000); if (!shop.Own.Contains("gold")) shop.Own.Add("gold"); }
            ads.Off = AdsOff; return true;
        }

        public string Save() => string.Join(",", Own);
        public static Iap Load(string s)
        {
            var o = new Iap(); if (string.IsNullOrEmpty(s)) return o;
            foreach (var id in s.Split(',')) if (Items.Any(x => x.Id == id) && !o.Own.Contains(id)) o.Own.Add(id);
            return o;
        }
    }

    /// <summary>The platform's rewarded and between-battle videos (the prototype's window.BattleAds); a stand-in screen until an ad network is linked.</summary>
    public interface IAds
    {
        void Rewarded(string placement, Action<bool> done);
        void Interstitial(Action done);
    }

    /// <summary>The app store's payments (the prototype's window.BattleIAP); a test sheet until Unity IAP is linked.</summary>
    public interface IStore
    {
        void Buy(string id, Action<bool> done);
        void Restore(Action<IEnumerable<string>> done);
    }
}
