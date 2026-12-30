using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>
    /// The level screen: set up the army on your half of the island (tap or paint a line, within the gold budget),
    /// press «В бой!», watch the battle of the C# core, get the stars, and go again with the same army.
    /// Builds everything it needs at start (island, sea, light, camera, placeholder low-poly fighters).
    /// Real models and the proper HUD come in later steps; the controls are IMGUI for now.
    /// </summary>
    public sealed class BattleView : MonoBehaviour
    {
        [Tooltip("Seed of the first battle; each new battle takes the next one.")]
        public uint seed = 1;
        [Range(0.25f, 4f)] public float speed = 1f;

        static ArmyColours Blue = new ArmyColours(0x3d6fd6, 0x274a9a, 0x8fb0f0); static readonly ArmyColours Red = new ArmyColours(0xd6463d, 0x9a2f28, 0xf09a8f);
        static readonly Color GhostOk = Hex(0x3fae5a), GhostBad = Hex(0xd6463d), GhostErase = Hex(0xf2b632);

        enum Mode { Menu, Place, Battle, RacePick, Medals, Codex, Shop }
        Mode mode;
        Level[] levels;
        Campaign campaign;
        /// <summary>The fighters the level allows, and the types each side has told to hold their spot (the order «Стоять»).</summary>
        string[] cards;
        readonly HashSet<string>[] holds = { new HashSet<string>(), new HashSet<string>() };
        bool recorded;
        Vector2 menuScroll;
        const string StarsKey = "battlesim-stars", DailyKey = "battlesim-daily", RushKey = "battlesim-rush";
        /// <summary>«Натиск»: the run kept between visits, whether a wave is being played, that wave, and the result lines.</summary>
        Rush rush;
        Rush.Record rushRec;
        bool rushOn;
        Rush.Wave rushWave;
        List<string> rushLines;
        float rushNewAsk;
        const string RaceKey = "battlesim-race", MedalsKey = "battlesim-medals", ChronKey = "battlesim-chron";
        /// <summary>The medals won (id to the day), the career totals, and the line about medals won in the battle just over.</summary>
        Dictionary<string, string> medalsGot;
        Chronicle chron;
        string medalLine;
        Vector2 medalScroll, codexScroll, sumScroll;
        const string SparksKey = "battlesim-sparks", ShopKey = "battlesim-shop", AdsKey = "battlesim-ads", IapKey = "battlesim-iap";
        /// <summary>The wallet, the shop, the ads and the paid items; this battle's pay (for the ×2 video); a stand-in video or payment on screen.</summary>
        Sparks sparks; Shop shop; Ads ads; Iap iap;
        int lastPay; bool lastPaid; string sparkLine;
        string standIn; float standInT; Action<bool> standInDone; string askBuy; float askBuyT;
        Vector2 shopScroll;
        /// <summary>The victory effect: falling bits for a few seconds after a win.</summary>
        float fxT; readonly List<Vector4> fxBits = new List<Vector4>(); readonly List<Color> fxCols = new List<Color>();
        static string Today => DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        static long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        /// <summary>The battle summary over the result screen.</summary>
        bool sumOpen;
        /// <summary>«Битва рас»: the picker's choices and the record, whether a race battle is being played, and its result lines.</summary>
        RaceWar.Record raceRec;
        bool raceOn;
        Vector2 raceScroll;
        readonly System.Random raceDice = new System.Random();
        /// <summary>Who stood at the start of the battle, in the order they were added (the rush keeps its survivors from it).</summary>
        List<Placement> battleSetup;
        int battleWave;
        /// <summary>The daily challenge: the day being played (null on a campaign level), its record, and a line for the result screen.</summary>
        string dailyDay;
        DailyRecord dailyRec;
        string dailyLine;
        int levelIdx;
        Level level;
        Army army;
        /// <summary>The side being set up: always blue on a level, either side in the sandbox.</summary>
        int editTeam;
        string selected;
        bool erase;
        readonly Stack<List<Placement>> undo = new Stack<List<Placement>>();
        List<Placement> stroke;
        Vector2? lastPaint;
        string toast; float toastFor;

        Battle battle;
        double acc;
        float overFor;
        readonly Dictionary<Fighter, FighterFigure> figures = new Dictionary<Fighter, FighterFigure>();
        readonly List<FighterFigure> placed = new List<FighterFigure>();
        int placedFor = -1;
        readonly List<Transform> arrowPool = new List<Transform>(), boltPool = new List<Transform>(), hookPool = new List<Transform>(),
            swarmPool = new List<Transform>(), falconPool = new List<Transform>(), shotPool = new List<Transform>(), cloudPool = new List<Transform>(), flamePool = new List<Transform>(), cometPool = new List<Transform>(), gumPool = new List<Transform>(), candyPool = new List<Transform>(), planePool = new List<Transform>(), pastPool = new List<Transform>(), bedPool = new List<Transform>(), threadPool = new List<Transform>(), wallPool = new List<Transform>(), floePool = new List<Transform>();
        Transform root, ghost, zoneMark, land;
        GUIStyle big, small, button;

        void Start()
        {
            Application.targetFrameRate = 60;
            var data = GameDataLoader.Data;
            levels = GameDataLoader.Levels.ToArray();
            campaign = new Campaign(levels);
            campaign.Load(PlayerPrefs.GetString(StarsKey, ""));
            dailyRec = DailyRecord.Load(PlayerPrefs.GetString(DailyKey, ""));
            rush = new Rush(data, GameDataLoader.Daily);
            rushRec = Rush.Record.Load(PlayerPrefs.GetString(RushKey, ""));
            raceRec = RaceWar.Record.Load(PlayerPrefs.GetString(RaceKey, ""), GameDataLoader.RaceWar.List);
            medalsGot = Medals.Load(PlayerPrefs.GetString(MedalsKey, ""));
            chron = Chronicle.Load(PlayerPrefs.GetString(ChronKey, ""));
            sparks = Sparks.Load(PlayerPrefs.GetString(SparksKey, "")) // first open: the stars and medals already won turn into sparks
                ?? Sparks.First(Enumerable.Range(0, levels.Length).Where(i => !levels[i].IsSandbox).Sum(i => campaign.Stars(i)), medalsGot.Count, Today);
            shop = Shop.Load(PlayerPrefs.GetString(ShopKey, "")); ads = Ads.Load(PlayerPrefs.GetString(AdsKey, "")); iap = Iap.Load(PlayerPrefs.GetString(IapKey, ""));
            ads.Off = iap.AdsOff; Dress();
            SaveShop();
            BuildWorld();
            LoadLevel(0);
            mode = Mode.Menu;
        }

        void LoadLevel(int i)
        {
            levelIdx = i; dailyDay = null; rushOn = false; raceOn = false;
            Setup(levels[i], Level.Cards(levels, i, GameDataLoader.Data));
        }

        /// <summary>The career totals and the medals after a battle (the prototype's Chron.add and checkMedals, in that order).</summary>
        int RecordMedals(bool won, bool cupDone)
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            chron.Add(battle, won, today); PlayerPrefs.SetString(ChronKey, chron.Save());
            var c = Medals.FromBattle(battle, battleSetup, won);
            c.Spent = army.Spent; c.Budget = level.Budget; c.Rush = rushOn; c.Wave = rushOn && won ? battleWave : 0;
            c.Daily = dailyDay != null; c.Streak = dailyDay != null && won ? dailyRec.Streak : 0;
            int finalIdx = Array.FindIndex(levels, l => l.Name == "Последний рубеж");
            c.Final = dailyDay == null && !rushOn && !raceOn && levelIdx == finalIdx;
            c.Three = levels.Where((l, i) => !l.IsSandbox && campaign.Stars(i) >= 3).Count();
            c.Bonus = levels.Where((l, i) => l.Bonus && campaign.Stars(i) >= 1).Count(); c.BonusAll = levels.Count(l => l.Bonus);
            if (raceOn)
            {
                var ns = raceRec.Won.Values.Select(o => o.Count).ToList();
                c.Race = true; c.RaceDiff = raceRec.Fight.Diff; c.RaceCup = cupDone; c.RaceRaces = ns.Count(n => n > 0); c.RaceBest = ns.Count > 0 ? ns.Max() : 0; c.RaceCount = GameDataLoader.RaceWar.List.Count;
            }
            var fresh = Medals.Check(c, medalsGot, today);
            if (fresh.Count > 0) { PlayerPrefs.SetString(MedalsKey, Medals.Save(medalsGot)); medalLine = (fresh.Count > 1 ? "Новые награды: " : "Новая награда: ") + string.Join(", ", fresh.Select(m => m.Icon + " " + m.Name)); }
            PlayerPrefs.Save();
            return fresh.Count;
        }

        /// <summary>The medals screen: the chronicle on top, then every medal, won or not.</summary>
        void MedalsGUI(float W, float H, float h)
        {
            var data = GameDataLoader.Data;
            if (GUI.Button(new Rect(W * .03f, h * .2f, W * .3f, h * .8f), "Уровни", button)) { mode = Mode.Menu; return; }
            GUI.Label(new Rect(W * .33f, h * .2f, W * .64f, h), "Награды", big);
            float rowH = h * 1.25f, top = h * 1.2f;
            int chronRows = chron.Battles == 0 ? 2 : 5;
            medalScroll = GUI.BeginScrollView(new Rect(0, top, W, H - top - h * .2f), medalScroll, new Rect(0, 0, W - 20, chronRows * h * .75f + h + Medals.All.Length * rowH));
            float y = 0;
            if (chron.Battles == 0) { GUI.Label(new Rect(8, y, W - 36, h * 1.5f), "📜 Летопись\nЗдесь появятся твои итоги: бои, победы, побеждённые враги и любимые бойцы. Считаются бои в походе, испытаниях, испытании дня, натиске и битве рас.", small); y += h * 1.5f; }
            else
            {
                int b = chron.Battles, w = chron.Wins, mins = (int)Math.Round(chron.Seconds / 60);
                string time = chron.Seconds < 60 ? $"{chron.Seconds:0} с" : mins < 60 ? $"{mins} мин" : $"{mins / 60} ч {mins % 60} мин";
                string since = chron.Since.Length == 10 ? " с " + string.Join(".", chron.Since.Split('-').Reverse()) : "";
                var lines = new List<string>
                {
                    $"📜 Летопись{since}",
                    $"{b} {Chronicle.Plural(b, "бой", "боя", "боёв")} · {w} {Chronicle.Plural(w, "победа", "победы", "побед")} ({Math.Round(100.0 * w / b)}%) · врагов побеждено {chron.Kills}",
                    $"сброшено в море {chron.Sea} · в бою {time} · рекорд натиска {(rushRec.Best > 0 ? rushRec.Best.ToString() : "—")}",
                };
                var fav = chron.Favourite; var hard = chron.Hardest;
                if (fav != null) lines.Add($"Чаще всех в бой идёт {data.Unit(fav).Name}: {chron.Used[fav]} {Chronicle.Plural(chron.Used[fav], "раз", "раза", "раз")}");
                if (hard != null) lines.Add(hard != fav ? $"Больше всех урона: {data.Unit(hard).Name}, {chron.Dealt[hard]}" : $"Он же нанёс больше всех урона: {chron.Dealt[hard]}");
                GUI.Label(new Rect(8, y, W - 36, lines.Count * h * .75f), string.Join("\n", lines), small); y += chronRows * h * .75f;
            }
            GUI.Label(new Rect(8, y, W - 36, h * .9f), $"Получено {medalsGot.Count} из {Medals.All.Length}. Награды дают за победы в походе, испытаниях, натиске и битве рас.", small); y += h;
            foreach (var m in Medals.All)
            {
                bool got = medalsGot.TryGetValue(m.Id, out var day);
                string when = got ? "получена " + string.Join(".", day.Split('-').Reverse()) : "ещё нет";
                GUI.enabled = got;
                GUI.Box(new Rect(8, y, W - 36, rowH - 4), $"{m.Icon} <b>{m.Name}</b> · {when}\n{m.How}", button);
                GUI.enabled = true; y += rowH;
            }
            GUI.EndScrollView();
        }

        /// <summary>The fighters' book: every fighter by race, its stats, whom it beats and fears, a tip, and when the campaign brings it.</summary>
        void CodexGUI(float W, float H, float h)
        {
            var data = GameDataLoader.Data; var cx = GameDataLoader.Codex;
            if (GUI.Button(new Rect(W * .03f, h * .2f, W * .3f, h * .8f), "Уровни", button)) { mode = Mode.Menu; return; }
            GUI.Label(new Rect(W * .33f, h * .2f, W * .64f, h), "Бойцы", big);
            int reach = 0; for (int i = 0; i < levels.Length; i++) if (!levels[i].IsSandbox && campaign.Open(i)) reach = i;
            var have = new HashSet<string>(Level.Cards(levels, reach, data));
            string Names(string[] ks) => ks.Length == 0 ? "" : string.Join(", ", ks.Take(5).Select(k => data.Unit(k).Name)) + (ks.Length > 5 ? $" и ещё {ks.Length - 5}" : "");
            float cardH = h * 3.6f, headH = h * .9f, top = h * 1.2f;
            var races = data.Races.ToList();
            float total = races.Sum(r => headH + data.FightersOf(r.Id).Count() * cardH);
            codexScroll = GUI.BeginScrollView(new Rect(0, top, W, H - top - h * .2f), codexScroll, new Rect(0, 0, W - 20, total));
            float y = 0, view0 = codexScroll.y - cardH, view1 = codexScroll.y + H;
            foreach (var r in races)
            {
                GUI.Label(new Rect(8, y, W - 36, headH), $"{r.Icon} <b>{r.Name}</b>", big); y += headH;
                foreach (var d in data.FightersOf(r.Id))
                {
                    if (y > view0 && y < view1) // only the cards in view are drawn
                    {
                        var e = cx.Of(d.Id); int at = Codex.FirstLevel(levels, d.Id);
                        string head = $"<b>{d.Name}</b>  {d.Cost} зол." + (!have.Contains(d.Id) && at >= 0 ? $"  · в походе с уровня {at + 1}" : "");
                        var lines = new List<string> { head, e?.Stat ?? "", d.Desc };
                        if (e != null && e.Beats.Length > 0) lines.Add("Бьёт: " + Names(e.Beats));
                        if (e != null && e.Fears.Length > 0) lines.Add("Боится: " + Names(e.Fears));
                        if (e != null) lines.Add("💡 " + e.Tip);
                        GUI.Box(new Rect(8, y, W - 36, cardH - 6), string.Join("\n", lines), button);
                    }
                    y += cardH;
                }
            }
            GUI.EndScrollView();
        }

        /// <summary>The battle summary: per fighter type of each side, how many went in, harm done (healing for healers), foes beaten, losses.</summary>
        void SummaryGUI(float W, float H, float h)
        {
            var data = GameDataLoader.Data;
            var R = new[] { BattleSummary.Rows(battle, 0), BattleSummary.Rows(battle, 1) };
            double t0 = R[0].Sum(e => e.Dealt), t1 = R[1].Sum(e => e.Dealt);
            string[] names = level.IsSandbox ? new[] { "Синие", "Красные" } : new[] { "Твоя армия", "Враги" };
            GUI.Box(new Rect(W * .03f, h * 1.2f, W * .94f, H - h * 2.9f), "");
            GUI.Label(new Rect(W * .03f, h * 1.25f, W * .94f, h * .8f), $"<color=#3d6fd6>урон {t0:N0}</color>   ·   <color=#d6463d>{t1:N0}</color>", small);
            int rows = Math.Max(R[0].Count, R[1].Count); float rh = h * .75f, top = h * 2.1f;
            sumScroll = GUI.BeginScrollView(new Rect(W * .03f, top, W * .94f, H - top - h * 1.9f), sumScroll, new Rect(0, 0, W * .94f - 20, (rows + 1) * rh));
            float cw = (W * .94f - 20) / 2;
            for (int side = 0; side < 2; side++)
            {
                GUI.Label(new Rect(side * cw, 0, cw, rh), $"<b>{names[side]}</b> · побед · потери", small);
                for (int i = 0; i < R[side].Count; i++)
                {
                    var e = R[side][i]; bool heal = e.Healed > e.Dealt; double v = heal ? e.Healed : e.Dealt;
                    string val = v >= .5 ? (heal ? "+" : "") + v.ToString("N0") : "—";
                    GUI.Label(new Rect(side * cw, (i + 1) * rh, cw, rh), $"{data.Unit(e.Type).Name} ×{e.N}: {val} · {e.Kills} · {e.Lost}", small);
                }
            }
            GUI.EndScrollView();
        }

        void SaveShop()
        {
            PlayerPrefs.SetString(SparksKey, sparks.Save()); PlayerPrefs.SetString(ShopKey, shop.Save());
            PlayerPrefs.SetString(AdsKey, ads.Save()); PlayerPrefs.SetString(IapKey, iap.Save()); PlayerPrefs.Save();
        }

        /// <summary>A stand-in for the platform's video or the store's payment sheet (the prototype's stub screens) until they are linked.</summary>
        void StandIn(string what, Action<bool> done) { standIn = what; standInT = 0; standInDone = done; }

        /// <summary>A rewarded video (at most 10 a day); with «Без рекламы» the reward comes at once.</summary>
        void Rewarded(Action pay)
        {
            if (ads.Off) { pay(); return; }
            if (ads.Left(Today) <= 0) { Toast("На сегодня ролики закончились. Загляни завтра"); return; }
            StandIn("Здесь будет реклама\nЭто заглушка. В приложении на этом месте покажется короткий ролик, а потом придёт награда.", ok =>
            { if (ok) { ads.Watched1(Today, NowMs); SaveShop(); pay(); } else Toast("Награда придёт, если досмотреть ролик"); });
        }

        /// <summary>Leaving the result screen: an ad between battles first, when one is due.</summary>
        void Leave(Action next)
        {
            int won = Enumerable.Range(0, levels.Length).Count(i => !levels[i].IsSandbox && campaign.Stars(i) >= 1);
            if (level != null && !level.IsSandbox && ads.Due(Today, NowMs, won))
            { ads.ShownBetween(NowMs); SaveShop(); StandIn("Реклама между боями\nЭто заглушка. В приложении здесь иногда будет короткая реклама. Купи «Без рекламы» в магазине, и её не будет.", _ => next()); return; }
            next();
        }

        void StandInGUI(float W, float H, float h)
        {
            standInT += Time.unscaledDeltaTime;
            GUI.Box(new Rect(0, 0, W, H), ""); GUI.Box(new Rect(0, 0, W, H), "");
            bool pay = standIn.StartsWith("Купить");
            GUI.Label(new Rect(W * .1f, H * .3f, W * .8f, h * 3), standIn, small);
            if (pay)
            {
                if (GUI.Button(new Rect(W * .15f, H * .55f, W * .32f, h), "<b>Оплатить (тест)</b>", button)) { var d = standInDone; standIn = null; d(true); }
                if (GUI.Button(new Rect(W * .53f, H * .55f, W * .32f, h), "Отмена", button)) { var d = standInDone; standIn = null; d(false); }
                return;
            }
            GUI.Box(new Rect(W * .2f, H * .55f, W * .6f * Mathf.Clamp01(standInT / 3), h * .3f), "", button);
            if (GUI.Button(new Rect(W * .85f, H * .05f, W * .1f, h * .8f), "✕", button)) { var d = standInDone; standIn = null; d(false); return; }
            if (standInT >= 3) { var d = standInDone; standIn = null; d(true); }
        }

        /// <summary>The shop: the balance, army colours, victory effects, paid items, and the daily gift.</summary>
        void ShopGUI(float W, float H, float h)
        {
            if (GUI.Button(new Rect(W * .03f, h * .2f, W * .3f, h * .8f), "Уровни", button)) { mode = Mode.Menu; return; }
            GUI.Label(new Rect(W * .33f, h * .2f, W * .64f, h), $"Магазин   ✦ {sparks.N}", big);
            if (askBuy != null && Time.unscaledTime > askBuyT) askBuy = null;
            int per = W > H ? 3 : 2; float cw = (W - 24) / per, ch = h * 1.5f;
            int rowsC = (Shop.Colours.Length + per - 1) / per, rowsF = (Shop.Effects.Length + per - 1) / per;
            float total = h * .9f * 4 + (rowsC + rowsF) * ch + Iap.Items.Length * ch + h * 1.2f;
            shopScroll = GUI.BeginScrollView(new Rect(0, h * 1.2f, W, H - h * 1.4f), shopScroll, new Rect(0, 0, W - 20, total));
            float y = 0;
            if (ads.GiftReady(Today) && GUI.Button(new Rect(8, y, W - 36, h * .8f), $"🎁 Подарок дня: +{Ads.Gift} Искр за ролик", button))
                Rewarded(() => { ads.TookGift(Today); sparks.Add(Ads.Gift); SaveShop(); Toast($"🎁 Подарок дня: +{Ads.Gift} Искр"); });
            y += h * .9f;
            GUI.Label(new Rect(8, y, W - 36, h * .8f), "Цвет армии", small); y += h * .9f;
            for (int i = 0; i < Shop.Colours.Length; i++)
            {
                var c = Shop.Colours[i]; bool own = shop.Own.Contains(c.Id), on = shop.Col == c.Id;
                string st = on ? "выбран" : own ? "выбрать" : askBuy == c.Id ? "<b>купить?</b>" : $"✦ {c.Price}";
                var hex = c.Main.ToString("x6");
                if (GUI.Button(new Rect(8 + i % per * cw, y + i / per * ch, cw - 6, ch - 6), $"<color=#{hex}>■■</color> <b>{c.Name}</b>\n{st}", button) && !on)
                {
                    if (own) { shop.Wear(c.Id); Dress(); SaveShop(); Toast($"Теперь твоя армия {c.Adj}"); }
                    else if (sparks.N < c.Price) Toast($"Не хватает {c.Price - sparks.N} {Chronicle.Plural(c.Price - sparks.N, "Искры", "Искр", "Искр")}. Их дают за звёзды, награды и победы");
                    else if (askBuy != c.Id) { askBuy = c.Id; askBuyT = Time.unscaledTime + 3; } // a second tap within 3 s buys
                    else { askBuy = null; shop.BuyColour(c.Id, sparks); Dress(); SaveShop(); Toast($"Теперь твоя армия {c.Adj}"); }
                }
            }
            y += rowsC * ch;
            GUI.Label(new Rect(8, y, W - 36, h * .8f), "Эффект победы", small); y += h * .9f;
            for (int i = 0; i < Shop.Effects.Length; i++)
            {
                var f = Shop.Effects[i]; bool own = shop.FxOwn.Contains(f.Id), on = shop.Fx == f.Id;
                string st = on ? "выбран" : own ? "выбрать" : askBuy == "fx:" + f.Id ? "<b>купить?</b>" : $"✦ {f.Price}";
                if (GUI.Button(new Rect(8 + i % per * cw, y + i / per * ch, cw - 6, ch - 6), $"{f.Icon} <b>{f.Name}</b>\n{st}", button))
                {
                    StartFx(f.Id); // a look at it either way
                    if (on) { }
                    else if (own) { shop.Show(f.Id); SaveShop(); }
                    else if (sparks.N < f.Price) Toast($"Не хватает {f.Price - sparks.N} {Chronicle.Plural(f.Price - sparks.N, "Искры", "Искр", "Искр")}. Их дают за звёзды, награды и победы");
                    else if (askBuy != "fx:" + f.Id) { askBuy = "fx:" + f.Id; askBuyT = Time.unscaledTime + 3; }
                    else { askBuy = null; shop.BuyEffect(f.Id, sparks); SaveShop(); Toast($"{f.Icon} Теперь после победы: {f.Name}"); }
                }
            }
            y += rowsF * ch;
            GUI.Label(new Rect(8, y, W - 36, h * .8f), "Покупки", small); y += h * .9f;
            foreach (var it in Iap.Items)
            {
                bool got = iap.Got(it.Id);
                GUI.enabled = !got;
                if (GUI.Button(new Rect(8, y, W - 36, ch - 6), $"{it.Icon} <b>{it.Name}</b> · {(got ? "куплено" : it.Price)}\n{it.Desc}", button))
                    StandIn($"Купить «{it.Name}» за {it.Price}?\nЭто тестовая покупка: деньги не списываются. В приложении здесь откроется оплата магазина.", ok =>
                    { if (ok && iap.Grant(it.Id, sparks, shop, ads)) { SaveShop(); Toast(it.Id == "starter" ? "🎒 Набор новичка: +1000 Искр, золотой цвет, без рекламы" : "🚫 Реклама между боями выключена"); } });
                GUI.enabled = true; y += ch;
            }
            if (GUI.Button(new Rect(8, y, W - 36, h), "Восстановить покупки", button)) Toast(iap.Own.Count > 0 ? "Покупки на месте" : "Покупок пока нет. В приложении здесь вернутся покупки с другого телефона");
            GUI.EndScrollView();
        }

        /// <summary>Starts the victory effect: falling bits in its colours (the prototype's Confetti styles, drawn flat).</summary>
        void StartFx(string id)
        {
            fxT = 3.6f; fxBits.Clear(); fxCols.Clear();
            uint[] cols = id == "gold" ? new uint[] { 0xffd23f, 0xf6b21a, 0xfff1a8 } : id == "petals" ? new uint[] { 0xff9ec7, 0xffc4dc, 0xff7eb6, 0xffffff } : id == "stars" ? new uint[] { 0xffe26a, 0xffffff, 0xfff6b8 } : id == "salute" ? new uint[] { 0xff5a5a, 0x5ee07a, 0x5ab0ff, 0xffd23f, 0xff7eb6 } : new uint[] { 0xffd23f, 0xffffff, 0xff7eb6, 0x5ee07a, 0xffa53d };
            var rnd = new System.Random();
            for (int i = 0; i < 140; i++)
            {
                fxBits.Add(new Vector4((float)rnd.NextDouble(), -(float)rnd.NextDouble() * .4f, .15f + (float)rnd.NextDouble() * .25f, (float)rnd.NextDouble() * 6.3f));
                fxCols.Add(i % 4 == 3 ? (Color)Blue.Main : Hex((int)cols[rnd.Next(cols.Length)]));
            }
        }

        void FxGUI(float W, float H)
        {
            if (fxT <= 0) return;
            fxT -= Time.unscaledDeltaTime; float t = 3.6f - fxT, sz = Mathf.Max(6, Mathf.Min(W, H) / 60);
            var old = GUI.color;
            for (int i = 0; i < fxBits.Count; i++)
            {
                var b = fxBits[i]; float x = (b.x + Mathf.Sin(t * 2 + b.w) * .02f) * W, yy = (b.y + t * b.z) * H;
                var c = fxCols[i]; c.a = Mathf.Clamp01(fxT / .6f); GUI.color = c;
                GUI.DrawTexture(new Rect(x, yy, sz, sz * (.55f + .45f * Mathf.Abs(Mathf.Sin(t * 3 + b.w)))), Texture2D.whiteTexture);
            }
            GUI.color = old;
        }

        void SaveRace() { PlayerPrefs.SetString(RaceKey, raceRec.Save()); PlayerPrefs.Save(); }

        string RaceSub()
        {
            var war = GameDataLoader.RaceWar; var d = raceRec;
            var parts = new List<string> { d.Cup != null ? $"🏆 Турнир: {war.ChipOf(d.Cup.Me)}, этап {d.Cup.I + 1}/{d.Cup.Order.Count}" : d.Fight != null ? $"Последняя: {war.ChipOf(d.Fight.Me)} ⚔️ {war.ChipOf(d.Fight.Foe)}" : "Твоя раса против армии другой" };
            if (d.Wins > 0) parts.Add($"побед {d.Wins}");
            return string.Join(" · ", parts);
        }

        void OpenRacePick()
        {
            ClearBattle(); foreach (var f in placed) Destroy(f.gameObject); placed.Clear();
            ghost.gameObject.SetActive(false); zoneMark.gameObject.SetActive(false);
            raceScroll = Vector2.zero; mode = Mode.RacePick;
        }

        /// <summary>The current race fight: the foe's army on the map from its seed, the player's race's own cards.</summary>
        void LoadRace()
        {
            dailyDay = null; rushOn = false; raceOn = true;
            if (raceRec.Fight == null) { GameDataLoader.RaceWar.Go(raceRec, raceDice); SaveRace(); }
            var L = GameDataLoader.RaceWar.Level(raceRec.Fight, out _, out int value);
            Setup(L, L.Unlock);
            var f = raceRec.Fight; var war = GameDataLoader.RaceWar;
            Toast($"{war.ChipOf(f.Me)} ⚔️ {war.ChipOf(f.Foe)} · {value} зол. · {war.Diffs[f.Diff].Icon} {war.Diffs[f.Diff].Name}" + (f.Cup && raceRec.Cup != null ? $" · 🏆 этап {raceRec.Cup.I + 1} из {raceRec.Cup.Order.Count}" : ""));
        }

        /// <summary>The race picker: your race, the foe (any, one race or a tournament), the difficulty.</summary>
        void RacePickGUI(float W, float H, float h)
        {
            var war = GameDataLoader.RaceWar; var d = raceRec;
            if (GUI.Button(new Rect(W * .03f, h * .2f, W * .3f, h * .8f), "Уровни", button)) { mode = Mode.Menu; return; }
            GUI.Label(new Rect(W * .33f, h * .2f, W * .64f, h), "Битва рас", big);
            int per = W > H ? 6 : 4; float cw = (W - 24) / per, chh = h * 1.1f;
            int meRows = (war.List.Count + per - 1) / per, foeRows = (war.List.Count + 2 + per - 1) / per;
            float total = h * .8f + meRows * chh + h * .9f + foeRows * chh + h * .9f + h * 1.2f + h * 2.4f;
            raceScroll = GUI.BeginScrollView(new Rect(0, h * 1.2f, W, H - h * 1.2f - h * 1.6f), raceScroll, new Rect(0, 0, W - 20, total));
            float y = 0;
            GUI.Label(new Rect(0, y, W - 20, h * .8f), "Твоя армия", small); y += h * .8f;
            for (int i = 0; i < war.List.Count; i++)
            {
                var r = war.List[i]; var R = war.Race(r); int n = d.Beaten(r);
                string label = (r == d.Me ? "<b>▶ " : "") + R.Icon + " " + war.ChipOf(r) + (r == d.Me ? "</b>" : "") + (n > 0 ? $"\n{n}/{war.List.Count}" : "");
                if (GUI.Button(new Rect(8 + i % per * cw, y + i / per * chh, cw - 4, chh - 4), label, button)) { d.Me = r; SaveRace(); }
            }
            y += meRows * chh + h * .1f;
            GUI.Label(new Rect(0, y, W - 20, h * .8f), "Против", small); y += h * .8f;
            var foes = new List<string> { "any" }; foes.AddRange(war.List); foes.Add("cup");
            d.Won.TryGetValue(d.Me, out var mine);
            for (int i = 0; i < foes.Count; i++)
            {
                var r = foes[i]; bool on = r == d.Foe;
                string name = r == "any" ? "🎲 Любая" : r == "cup" ? "🏆 Турнир" : war.Race(r).Icon + " " + war.ChipOf(r);
                string mark = r == "cup" ? (d.Cups.TryGetValue(d.Me, out var cu) ? war.Diffs[cu - 1].Icon : "") : mine != null && mine.TryGetValue(r, out var wd) ? war.Diffs[wd - 1].Icon : "";
                GUI.enabled = r != d.Me;
                if (GUI.Button(new Rect(8 + i % per * cw, y + i / per * chh, cw - 4, chh - 4), (on ? "<b>▶ " : "") + name + (on ? "</b>" : "") + (mark != "" ? "\n" + mark : ""), button)) { d.Foe = r; SaveRace(); }
                GUI.enabled = true;
            }
            y += foeRows * chh + h * .1f;
            for (int k = 0; k < war.Diffs.Count; k++)
            {
                var D = war.Diffs[k]; float bw = (W - 24) / 3;
                if (GUI.Button(new Rect(8 + k * bw, y, bw - 4, h * 1.1f), (k == d.Diff ? "<b>▶ " : "") + D.Icon + " " + D.Name + (k == d.Diff ? "</b>" : "") + "\n" + D.Note, button)) { d.Diff = k; SaveRace(); }
            }
            y += h * 1.2f;
            int nOthers = war.List.Count - 1; bool cont = RaceWar.CupFits(d);
            string info = d.Foe == "cup" ? $"🏆 {war.NameOf(d.Me)} против всех {nOthers} рас подряд\n" + (cont ? $"Пройдено {d.Cup.I} из {nOthers} · дальше {war.NameOf(d.Cup.Order[d.Cup.I])}" : d.Cup != null ? $"Турнир {war.ManyOf(d.Cup.Me)} (этап {d.Cup.I + 1}) начнётся заново" : "Проигранный этап можно переиграть")
                : $"{war.NameOf(d.Me)} против {(d.Foe == "any" ? "случайной расы" : war.ManyOf(d.Foe))}\nУ тебя {war.Budget} зол." + (d.Foe == "any" ? "" : $", у врага около {war.ValueOf(d.Me, d.Foe, d.Diff)} зол.");
            GUI.Label(new Rect(0, y, W - 20, h * 2.2f), info, small);
            GUI.EndScrollView();
            if (d.Foe == d.Me) { d.Foe = "any"; SaveRace(); }
            string go = d.Foe != "cup" ? "<b>В бой!</b>" : cont ? $"<b>▶ Турнир: этап {d.Cup.I + 1} из {nOthers}</b>" : "<b>🏆 Начать турнир</b>";
            if (GUI.Button(new Rect(W * .2f, H - h * 1.4f, W * .6f, h * 1.1f), go, button)) { war.Go(d, raceDice); SaveRace(); LoadRace(); ToPlacement(); }
        }

        /// <summary>The rush's cards: what the campaign has opened so far.</summary>
        string[] RushCards()
        {
            int reach = 0; for (int i = 0; i < levels.Length; i++) if (!levels[i].IsSandbox && campaign.Open(i)) reach = i;
            return Level.Cards(levels, reach, GameDataLoader.Data);
        }

        void SaveRush() { PlayerPrefs.SetString(RushKey, rushRec.Save()); PlayerPrefs.Save(); }

        /// <summary>The run's current wave (a new run at wave 1 if none); the veterans stand where they started.</summary>
        void LoadRush()
        {
            if (rushRec.Run == null) { rushRec.Run = Rush.NewRun((uint)UnityEngine.Random.Range(int.MinValue, int.MaxValue)); SaveRush(); }
            dailyDay = null; rushOn = true; raceOn = false;
            var run = rushRec.Run; var L = rush.Level(run, RushCards(), out rushWave);
            Setup(L, L.Unlock);
            army.Units.AddRange(L.Mine);
            Toast(run.Wave == 1 ? "Натиск: держись как можно больше волн" : rushWave.Boss > 0 ? $"👑 Волна {run.Wave}: {(rushWave.Boss > 1 ? "ведут Вожди" : "ведёт Вождь")}! Бей издалека"
                : rushWave.Fort ? $"🚩 Волна {run.Wave}: застава ждёт на месте. Наступай под прикрытием щитов" : $"Волна {run.Wave}. Выжившие на месте, докупи бойцов");
        }

        /// <summary>Today's challenge (a new one every calendar day).</summary>
        void LoadDaily()
        {
            dailyDay = Daily.DayKey(DateTime.Now); rushOn = false; raceOn = false;
            var g = GameDataLoader.Daily.Gen(dailyDay);
            Setup(g.ToLevel(), g.Cards);
            if (g.Mod != "") Toast("Сегодня: " + g.Mod.ToLowerInvariant());
        }

        void Setup(Level L, string[] allowed)
        {
            level = L;
            SetLook(L.IsSandbox ? "meadow" : L.Theme); // the level's look: grass, water and sky
            SetField(level.IsSandbox ? Battle.Map : GameDataLoader.Fields.TryGetValue(level.Map, out var fl) ? fl : Field.Island);
            army = new Army(GameDataLoader.Data, level.Budget);
            army.Units.AddRange(level.Enemy);
            cards = allowed.Where(k => Battle.IsSupported(GameDataLoader.Data.Unit(k))).ToArray();
            selected = cards[0];
            holds[0].Clear(); holds[1].Clear();
            Toast(level.BanNote ?? level.Hint);
            editTeam = 0; erase = false;
            undo.Clear();
            ToPlacement();
        }

        void ToPlacement()
        {
            mode = Mode.Place;
            ClearBattle();
            placedFor = -1;
            zoneMark.gameObject.SetActive(true);
            ShowZone();
        }

        void ShowZone()
        {
            var z = Battle.Map.Zones[editTeam];
            zoneMark.localScale = new Vector3((float)(z.X1 - z.X0), .02f, (float)(z.Z1 - z.Z0));
            zoneMark.position = new Vector3((float)(z.X0 + z.X1) / 2, .01f, (float)(z.Z0 + z.Z1) / 2);
        }

        void StartBattle()
        {
            if (army.Units.All(u => u.Team != 0)) { Toast("Поставь хотя бы одного синего"); return; }
            if (army.Units.All(u => u.Team != 1)) { Toast("Поставь хотя бы одного красного"); return; }
            mode = Mode.Battle;
            foreach (var f in placed) Destroy(f.gameObject);
            placed.Clear();
            ghost.gameObject.SetActive(false);
            zoneMark.gameObject.SetActive(false);
            ClearBattle();
            battle = new Battle(GameDataLoader.Data, seed++);
            battleSetup = army.Units.Select(p => new Placement(p.Type, p.Team, p.X, p.Z, p.Hold || (p.Team == 0 || level.IsSandbox) && holds[p.Team].Contains(p.Type), p.Boost)).ToList();
            foreach (var p in battleSetup) battle.Add(p);
            if (rushOn) { Rush.ApplyBoons(battle, rushRec.Run.Boons); battleWave = rushRec.Run.Wave; } // the run's gifts, once everyone stands
            acc = 0; overFor = 0; recorded = false; sumOpen = false;
        }

        void ClearBattle()
        {
            if (root != null) Destroy(root.gameObject);
            root = new GameObject("Battle").transform;
            figures.Clear();
            arrowPool.Clear();
            boltPool.Clear();
            hookPool.Clear();
            swarmPool.Clear();
            cloudPool.Clear();
            flamePool.Clear();
            cometPool.Clear();
            planePool.Clear();
            gumPool.Clear();
            candyPool.Clear();
            pastPool.Clear();
            bedPool.Clear();
            threadPool.Clear();
            wallPool.Clear();
            floePool.Clear();
            falconPool.Clear();
            shotPool.Clear();
            starPool.Clear();
            boulderPool.Clear();
            ballPool.Clear();
            battle = null;
            Battle.FieldClock = -1; // the crumbling rings stand whole again for placing
            SyncField();
        }

        void Update()
        {
            if (toastFor > 0) toastFor -= Time.deltaTime;
            if (mode == Mode.Menu || mode == Mode.RacePick || mode == Mode.Medals || mode == Mode.Codex || mode == Mode.Shop) return;
            if (mode == Mode.Place) { SyncPlaced(); return; }
            if (!battle.Over || battle.Time < .1)
            {
                acc += Time.deltaTime * speed;
                int steps = 0;
                while (acc >= Battle.Step && steps < 8) { battle.Tick(); acc -= Battle.Step; steps++; }
                if (steps == 8) acc = 0; // a long frame: let the battle fall behind rather than stall the phone
            }
            else overFor += Time.deltaTime;
            SyncFighters();
            SyncArrows();
            SyncBolts();
            SyncShots();
            SyncHooks();
            SyncSwarms();
            SyncClouds();
            SyncFlames();
            SyncComets();
            SyncPlanes();
            SyncSweets();
            SyncPast();
            SyncBeds();
            SyncThreads();
            SyncWalls();
            SyncFalcons();
            SyncField();
        }

        Transform Pooled(List<Transform> pool, int i, PrimitiveType shape, Vector3 scale, Color c, string name)
        {
            while (pool.Count <= i)
            {
                var g = GameObject.CreatePrimitive(shape);
                Destroy(g.GetComponent<Collider>());
                g.name = name;
                g.transform.SetParent(root, false);
                g.transform.localScale = scale;
                g.GetComponent<Renderer>().sharedMaterial = Materials.Get(c);
                pool.Add(g.transform);
            }
            return pool[i];
        }

        /// <summary>A thunderer's iron ball, flat and fast, dropping a little towards the end of its reach.</summary>
        void SyncShots()
        {
            var sh = battle.Shots;
            for (int i = 0; i < Mathf.Max(sh.Count, shotPool.Count); i++)
            {
                bool on = i < sh.Count;
                if (!on) { shotPool[i].gameObject.SetActive(false); continue; }
                var t = Pooled(shotPool, i, PrimitiveType.Sphere, Vector3.one * .26f, Hex(0x3a3a42), "Shot");
                t.gameObject.SetActive(true);
                var p = sh[i];
                t.position = new Vector3((float)p.X, 1f - (1 - (float)(p.Left / p.Far)) * .35f, (float)p.Z);
            }
        }

        /// <summary>A swarm: a low golden disc where it stings, shrinking as it runs out.</summary>
        void SyncSwarms()
        {
            var sw = battle.Swarms;
            for (int i = 0; i < Mathf.Max(sw.Count, swarmPool.Count); i++)
            {
                bool on = i < sw.Count;
                if (!on) { swarmPool[i].gameObject.SetActive(false); continue; }
                var t = Pooled(swarmPool, i, PrimitiveType.Cylinder, Vector3.one, Hex(0xf2c14e), "Swarm");
                t.gameObject.SetActive(true);
                var s = sw[i];
                float d = (float)s.R * 2 * Mathf.Clamp01((float)s.T * 2);
                t.position = new Vector3((float)s.X, .05f + Mathf.Sin(Time.time * 20 + i) * .03f, (float)s.Z);
                t.localScale = new Vector3(d, .03f, d);
            }
        }

        /// <summary>A spore cloud: a low pale dome where the foe coughs, shrinking as it runs out.</summary>
        void SyncClouds()
        {
            var cs = battle.Clouds;
            for (int i = 0; i < Mathf.Max(cs.Count, cloudPool.Count); i++)
            {
                bool on = i < cs.Count;
                if (!on) { cloudPool[i].gameObject.SetActive(false); continue; }
                var t = Pooled(cloudPool, i, PrimitiveType.Sphere, Vector3.one, Hex(0xe6d8b0), "Cloud");
                t.gameObject.SetActive(true);
                var c = cs[i];
                float d = (float)c.R * 2 * Mathf.Clamp01((float)c.T * 2);
                t.position = new Vector3((float)c.X, .1f, (float)c.Z);
                t.localScale = new Vector3(d, .9f * Mathf.Clamp01((float)c.T * 2), d);
            }
        }

        /// <summary>Burning ground: a flat orange disc that flickers and shrinks as it dies down.</summary>
        void SyncFlames()
        {
            var fs = battle.Flames;
            for (int i = 0; i < Mathf.Max(fs.Count, flamePool.Count); i++)
            {
                bool on = i < fs.Count;
                if (!on) { flamePool[i].gameObject.SetActive(false); continue; }
                var t = Pooled(flamePool, i, PrimitiveType.Cylinder, Vector3.one, Hex(0xff7a1a), "Flame");
                t.gameObject.SetActive(true);
                var f = fs[i];
                float d = (float)f.R * 2 * Mathf.Clamp01((float)f.T * 2) * (.9f + .1f * Mathf.Sin(Time.time * 20 + i));
                t.position = new Vector3((float)f.X, .06f, (float)f.Z);
                t.localScale = new Vector3(d, .03f, d);
            }
        }

        /// <summary>A comet's ring: a pale gold disc that fills as the comet comes, and the comet itself streaking down in the last half second.</summary>
        void SyncSweets()
        {
            // gum bubbles floating to their foes, and the pinatas' candies
            var gs = battle.Gums;
            for (int i = 0; i < Mathf.Max(gs.Count, gumPool.Count); i++)
            {
                if (i >= gs.Count) { gumPool[i].gameObject.SetActive(false); continue; }
                var t = Pooled(gumPool, i, PrimitiveType.Sphere, Vector3.one * .45f, Hex(0xff8fc8), "Gum");
                t.gameObject.SetActive(true); t.position = new Vector3((float)gs[i].X, (float)gs[i].Y, (float)gs[i].Z);
            }
            var cs = battle.Candies;
            for (int i = 0; i < Mathf.Max(cs.Count, candyPool.Count); i++)
            {
                if (i >= cs.Count) { candyPool[i].gameObject.SetActive(false); continue; }
                var c = cs[i]; float f = Mathf.Clamp01((float)c.T / .4f);
                var t = Pooled(candyPool, i, PrimitiveType.Sphere, new Vector3(.3f, .18f, .18f), Hex(0xffd23f), "Candy");
                t.gameObject.SetActive(true);
                t.position = c.T < .4 ? new Vector3(Mathf.Lerp((float)c.X0, (float)c.X, f), .12f + 1.1f * (1 - f) + 1.4f * f * (1 - f), Mathf.Lerp((float)c.Z0, (float)c.Z, f)) : new Vector3((float)c.X, .12f, (float)c.Z);
            }
        }

        void SyncPlanes()
        {
            // a paper plane gliding out and back
            var ps = battle.Planes;
            for (int i = 0; i < Mathf.Max(ps.Count, planePool.Count); i++)
            {
                if (i >= ps.Count) { planePool[i].gameObject.SetActive(false); continue; }
                var p = ps[i];
                var t = Pooled(planePool, i, PrimitiveType.Cube, new Vector3(.5f, .04f, .7f), Hex(0xfbf7ee), "Plane");
                t.gameObject.SetActive(true);
                t.position = new Vector3((float)p.X, 1.55f + Mathf.Sin(Time.time * 5 + i) * .06f, (float)p.Z);
                t.rotation = Quaternion.Euler(0, Mathf.Atan2((float)p.UX, (float)p.UZ) * Mathf.Rad2Deg, 0);
            }
        }

        void SyncComets()
        {
            var cs = battle.Comets;
            for (int i = 0; i < Mathf.Max(cs.Count * 2, cometPool.Count); i++)
            {
                bool on = i < cs.Count * 2;
                if (!on) { cometPool[i].gameObject.SetActive(false); continue; }
                var c = cs[i / 2];
                float k = Mathf.Clamp01(1 - (float)(c.T / c.Total));
                if (i % 2 == 0)
                {
                    var t = Pooled(cometPool, i, PrimitiveType.Cylinder, Vector3.one, Hex(0xffe066), "CometRing");
                    t.gameObject.SetActive(true);
                    float d = (float)c.R * 2 * (.3f + .7f * k);
                    t.position = new Vector3((float)c.X, .05f, (float)c.Z);
                    t.localScale = new Vector3(d, .02f, d);
                }
                else
                {
                    var t = Pooled(cometPool, i, PrimitiveType.Sphere, Vector3.one * .5f, Hex(0xfff2b0), "Comet");
                    float f = 1 - (float)c.T / .55f;
                    t.gameObject.SetActive(f > 0);
                    t.position = new Vector3((float)c.X, 11 - 10.7f * Mathf.Clamp01(f), (float)c.Z);
                }
            }
        }

        /// <summary>A second hand's shadow from the past: a pale blue dial on the spot her shadow will thrust at.</summary>
        void SyncPast()
        {
            var ps = battle.Past;
            for (int i = 0; i < Mathf.Max(ps.Count, pastPool.Count); i++)
            {
                bool on = i < ps.Count;
                if (!on) { pastPool[i].gameObject.SetActive(false); continue; }
                var t = Pooled(pastPool, i, PrimitiveType.Cylinder, Vector3.one, Hex(0x7fe8ff), "Past");
                t.gameObject.SetActive(true);
                var e = ps[i];
                float d = ((float)e.U.Def.Stat("pastR") + .25f) * 2;
                t.position = new Vector3((float)e.X, .06f, (float)e.Z);
                t.localScale = new Vector3(d, .02f, d);
            }
        }

        /// <summary>A gardener's healing bed: a green disc that grows in and wilts.</summary>
        void SyncBeds()
        {
            var bs = battle.Beds;
            for (int i = 0; i < Mathf.Max(bs.Count, bedPool.Count); i++)
            {
                bool on = i < bs.Count;
                if (!on) { bedPool[i].gameObject.SetActive(false); continue; }
                var t = Pooled(bedPool, i, PrimitiveType.Cylinder, Vector3.one, Hex(0x6fb84a), "Bed");
                t.gameObject.SetActive(true);
                var q = bs[i];
                float k = Mathf.Max(.01f, Mathf.Min(1, (float)q.T / .4f, (float)(q.Total - q.T) / .6f)), d = (float)q.R * 2 * k;
                t.position = new Vector3((float)q.X, .05f, (float)q.Z);
                t.localScale = new Vector3(d, .03f, d);
            }
        }

        /// <summary>A star spinner's thread: a thin pale beam from her to the friend it runs to.</summary>
        void SyncThreads()
        {
            int n = 0;
            foreach (var u in battle.Fighters)
            {
                var a = u.ThrP;
                if (a == null || u.Dead) continue;
                var t = Pooled(threadPool, n++, PrimitiveType.Cube, Vector3.one, Hex(0xfff4c0), "Thread");
                t.gameObject.SetActive(true);
                Vector3 p0 = new Vector3((float)u.X, 1.05f, (float)u.Z), p1 = new Vector3((float)a.X, 1.05f, (float)a.Z);
                t.position = (p0 + p1) / 2;
                t.rotation = Quaternion.LookRotation(p1 - p0 + new Vector3(0, 0, 1e-4f));
                t.localScale = new Vector3(.05f, .05f, Vector3.Distance(p0, p1));
            }
            for (int i = n; i < threadPool.Count; i++) threadPool[i].gameObject.SetActive(false);
        }

        /// <summary>An ice mason's wall: a block of ice on each of its points, rising at first and sinking as it melts; a fisher's thin ice: a pale disc, dark once it broke.</summary>
        void SyncWalls()
        {
            int n = 0;
            foreach (var w in battle.Walls)
            {
                float k = Mathf.Clamp01(Mathf.Min((float)(w.Total - w.T) / .25f, (float)w.T));
                foreach (var (x, z) in w.B)
                {
                    var t = Pooled(wallPool, n++, PrimitiveType.Cube, Vector3.one, Hex(0xcfeeff), "IceBlock");
                    t.gameObject.SetActive(true);
                    t.position = new Vector3((float)x, .7f * k, (float)z);
                    t.localScale = new Vector3(1.08f, 1.4f * Mathf.Max(.02f, k), .7f);
                    t.rotation = Quaternion.LookRotation(new Vector3((float)(x - w.CX), 0, (float)(z - w.CZ)));
                }
            }
            for (int i = n; i < wallPool.Count; i++) wallPool[i].gameObject.SetActive(false);
            var fl = battle.Floes;
            for (int i = 0; i < Mathf.Max(fl.Count, floePool.Count); i++)
            {
                bool on = i < fl.Count;
                if (!on) { floePool[i].gameObject.SetActive(false); continue; }
                var t = Pooled(floePool, i, PrimitiveType.Cylinder, Vector3.one, Hex(0xe6f6ff), "ThinIce");
                t.gameObject.SetActive(true);
                var f = fl[i];
                t.position = new Vector3((float)f.X, .02f, (float)f.Z);
                t.localScale = new Vector3((float)f.R * 2, .01f, (float)f.R * 2);
                t.GetComponent<Renderer>().sharedMaterial = Materials.Get(f.Broke ? Hex(0x2a5a7a) : Hex(0xe6f6ff));
            }
        }

        /// <summary>A falcon: out to one side in a curve, then down onto its mark.</summary>
        void SyncFalcons()
        {
            var fs = battle.Falcons;
            for (int i = 0; i < Mathf.Max(fs.Count, falconPool.Count); i++)
            {
                bool on = i < fs.Count;
                if (!on) { falconPool[i].gameObject.SetActive(false); continue; }
                var t = Pooled(falconPool, i, PrimitiveType.Cube, new Vector3(.9f, .08f, .35f), Hex(0x7a5a3a), "Falcon");
                t.gameObject.SetActive(true);
                var p = fs[i];
                Vector3 At(float k)
                {
                    float dx = (float)(p.Target.X - p.X0), dz = (float)(p.Target.Z - p.Z0), L = Mathf.Max(1, Mathf.Sqrt(dx * dx + dz * dz));
                    float arc = Mathf.Sin(k * Mathf.PI) * Mathf.Min(3, L * .25f) * p.Side;
                    return new Vector3((float)p.X0 + dx * k - dz / L * arc, Mathf.Lerp((float)p.Y0, 1.6f, k) + Mathf.Sin(k * Mathf.PI) * 2.5f, (float)p.Z0 + dz * k + dx / L * arc);
                }
                float kk = (float)p.Progress;
                t.position = At(kk);
                var ahead = At(Mathf.Min(1, kk + .03f)) - t.position;
                if (ahead.sqrMagnitude > 1e-6f) t.rotation = Quaternion.LookRotation(ahead) * Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 24) * 25);
            }
        }

        /// <summary>A hook: a dark knot on a rope that runs back to the hooker's hand.</summary>
        void SyncHooks()
        {
            var hooks = battle.Hooks;
            while (hookPool.Count < hooks.Count)
            {
                var h = new GameObject("Hook").transform;
                h.SetParent(root, false);
                var knot = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(knot.GetComponent<Collider>());
                knot.transform.SetParent(h, false);
                knot.transform.localScale = Vector3.one * .22f;
                knot.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0x4a4a52));
                var rope = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(rope.GetComponent<Collider>());
                rope.transform.SetParent(h, false);
                rope.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0xb89a6a));
                hookPool.Add(h);
            }
            for (int i = 0; i < hookPool.Count; i++)
            {
                bool on = i < hooks.Count;
                hookPool[i].gameObject.SetActive(on);
                if (!on) continue;
                var p = hooks[i];
                Vector3 at = new Vector3((float)p.X, (float)p.Y, (float)p.Z), hand = new Vector3((float)p.HX, (float)p.HY, (float)p.HZ);
                hookPool[i].position = at;
                var back = hand - at;
                float len = back.magnitude;
                if (len > 1e-3f) hookPool[i].rotation = Quaternion.LookRotation(back);
                var rope = hookPool[i].GetChild(1);
                rope.localScale = new Vector3(.04f, .04f, Mathf.Max(.01f, len));
                rope.localPosition = new Vector3(0, 0, len / 2);
            }
        }

        /// <summary>Ballista bolts fly flat at shoulder height.</summary>
        void SyncBolts()
        {
            var bolts = battle.Bolts;
            while (boltPool.Count < bolts.Count)
            {
                var a = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(a.GetComponent<Collider>());
                a.name = "Bolt";
                a.transform.SetParent(root, false);
                a.transform.localScale = new Vector3(.1f, .1f, 1.4f);
                a.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0x5a3a1b));
                boltPool.Add(a.transform);
            }
            for (int i = 0; i < boltPool.Count; i++)
            {
                bool on = i < bolts.Count;
                boltPool[i].gameObject.SetActive(on);
                if (!on) continue;
                var p = bolts[i];
                boltPool[i].position = new Vector3((float)p.X, 1.45f, (float)p.Z);
                boltPool[i].rotation = Quaternion.LookRotation(new Vector3((float)p.UX, 0, (float)p.UZ));
            }
        }

        /// <summary>Placed fighters stand as figures, rebuilt whenever the army changes.</summary>
        void SyncPlaced()
        {
            int version = army.Units.Count;
            foreach (var u in army.Units) version = unchecked(version * 31 + u.X.GetHashCode() * 7 + u.Z.GetHashCode());
            if (version == placedFor) { foreach (var f in placed) f.Idle(Time.deltaTime); return; }
            placedFor = version;
            var data = GameDataLoader.Data; int n = army.Units.Count, at = 0;
            FighterFigure.Crowd = n;
            // whoever still stands where he stood keeps his figure
            for (; at < n; at++)
            {
                var u = army.Units[at]; bool same = false;
                while (at < placed.Count && !(same = placed[at].Type == u.Type && placed[at].Army == (u.Team == 0 ? Blue : Red).Key) && placed.Count > n) { Destroy(placed[at].gameObject); placed.RemoveAt(at); }
                if (!same)
                {
                    var fig = FighterFigure.Make(data.Unit(u.Type), root, u.Team == 0 ? Blue : Red);
                    if (at < placed.Count) { Destroy(placed[at].gameObject); placed[at] = fig; } else placed.Add(fig);
                }
                placed[at].Stand(u.X, u.Z, u.Team == 0 ? Mathf.PI : 0);
            }
            for (; placed.Count > n; placed.RemoveAt(placed.Count - 1)) Destroy(placed[placed.Count - 1].gameObject);
        }

        /// <summary>The player's army in the colour worn in the shop.</summary>
        void Dress()
        {
            var c = shop.Wearing; var now = new ArmyColours(c.Main, c.Dark, c.Light);
            if (now.Key != Blue.Key) { foreach (var f in placed) Destroy(f.gameObject); placed.Clear(); placedFor = -1; FighterModels.Forget(Blue); }
            Blue = now;
        }

        // ---- placing by tap or by painting a line (the prototype's paintAt) ----

        /// <summary>Where a screen point (GUI coordinates) meets the ground, if it does.</summary>
        bool Ground(Vector2 gui, out Vector2 at)
        {
            at = default;
            var ray = Camera.main.ScreenPointToRay(new Vector3(gui.x, Screen.height - gui.y, 0));
            if (ray.direction.y >= -1e-4f) return false;
            float t = -ray.origin.y / ray.direction.y;
            var p = ray.origin + ray.direction * t;
            at = new Vector2(p.x, p.z);
            return true;
        }

        void PaintAt(Vector2 at, bool first)
        {
            if (first) { stroke = new List<Placement>(); lastPaint = null; }
            if (erase)
            {
                army.EraseAt(editTeam, at.x, at.y);
                return;
            }
            if (lastPaint.HasValue && Vector2.Distance(lastPaint.Value, at) < army.PaintGap(selected)) return;
            var why = army.Place(editTeam, selected, at.x, at.y);
            if (why == PlaceCheck.Ok) { stroke.Add(army.Units[army.Units.Count - 1]); lastPaint = at; }
            else if (first) Toast(why == PlaceCheck.Gold ? "Не хватает золота" : why == PlaceCheck.Busy ? "Тут уже кто-то стоит" : "Ставь бойцов на своей половине");
        }

        void EndPaint()
        {
            if (stroke != null && stroke.Count > 0) undo.Push(stroke);
            stroke = null;
        }

        void Undo()
        {
            if (undo.Count == 0) return;
            foreach (var p in undo.Pop()) army.Units.Remove(p);
        }

        void ShowGhost(Vector2 at)
        {
            var why = erase ? (army.InZone(editTeam, at.x, at.y) ? PlaceCheck.Ok : PlaceCheck.Zone) : army.Check(editTeam, selected, at.x, at.y);
            float s = erase ? .7f : (float)GameDataLoader.Data.Unit(selected).Radius * 1.3f;
            ghost.gameObject.SetActive(true);
            ghost.position = new Vector3(at.x, .09f, at.y);
            ghost.localScale = new Vector3(s * 2, .02f, s * 2);
            ghost.GetComponent<Renderer>().sharedMaterial = Materials.Get(erase ? GhostErase : why == PlaceCheck.Ok ? GhostOk : GhostBad);
        }

        void Toast(string text) { toast = text; toastFor = 1.6f; }

        void SyncFighters()
        {
            FighterFigure.Crowd = battle.Fighters.Count; float dt = Time.deltaTime * (battle.Over ? 1 : speed);
            int won = battle.Over && overFor > .3f ? battle.Alive(0).Count > 0 ? 0 : battle.Alive(1).Count > 0 ? 1 : -1 : -1;
            foreach (var f in battle.Fighters)
            {
                if (!figures.TryGetValue(f, out var fig)) figures[f] = fig = FighterFigure.Make(f, root, f.Team == 0 ? Blue : Red);
                fig.Sync(f, dt, won == f.Team);
            }
            foreach (var gone in figures.Keys.Where(f => f.Removed).ToList())
            {
                Destroy(figures[gone].gameObject);
                figures.Remove(gone);
            }
        }

        /// <summary>Arrows and boulders in flight; each pooled object holds both shapes and shows the one it needs.</summary>
        void SyncArrows()
        {
            var arrows = battle.Arrows;
            while (arrowPool.Count < arrows.Count)
            {
                var a = new GameObject("Missile").transform;
                a.SetParent(root, false);
                var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(shaft.GetComponent<Collider>());
                shaft.transform.SetParent(a, false);
                shaft.transform.localScale = new Vector3(.06f, .06f, .7f);
                shaft.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0x8a5a2b));
                var stone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(stone.GetComponent<Collider>());
                stone.transform.SetParent(a, false);
                stone.transform.localScale = Vector3.one * .9f;
                stone.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0x8c8478));
                var hive = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(hive.GetComponent<Collider>());
                hive.transform.SetParent(a, false);
                hive.transform.localScale = new Vector3(.45f, .55f, .45f);
                hive.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0xe0a83a));
                var net = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(net.GetComponent<Collider>());
                net.transform.SetParent(a, false);
                net.transform.localScale = new Vector3(1.2f, .05f, 1.2f);
                net.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0xe9dcb4));
                var fire = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(fire.GetComponent<Collider>());
                fire.transform.SetParent(a, false);
                fire.transform.localScale = Vector3.one * .5f;
                fire.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0xff8a2a));
                arrowPool.Add(a);
            }
            for (int i = 0; i < arrowPool.Count; i++)
            {
                bool on = i < arrows.Count;
                arrowPool[i].gameObject.SetActive(on);
                if (!on) continue;
                var p = arrows[i];
                arrowPool[i].GetChild(0).gameObject.SetActive(p.Kind == "arrow" || p.Kind == "axe" || p.Kind == "dart" || p.Kind == "ice" || p.Kind == "seed" || p.Kind == "shard");
                arrowPool[i].GetChild(0).localScale = p.Kind == "seed" ? new Vector3(.07f, .05f, .14f) : p.Kind == "shard" ? new Vector3(.07f, .07f, .22f) : p.Kind == "dart" || p.Kind == "ice" ? new Vector3(.04f, .04f, .4f) : new Vector3(.06f, .06f, .7f); // a short dart, a sunflower seed
                arrowPool[i].GetChild(1).gameObject.SetActive(p.Kind == "boulder");
                arrowPool[i].GetChild(2).gameObject.SetActive(p.Kind == "hive" || p.Kind == "spore" || p.Kind == "glob"); // a hive, a puffball's spore ball or a glob of jelly
                arrowPool[i].GetChild(3).gameObject.SetActive(p.Kind == "net");
                arrowPool[i].GetChild(4).gameObject.SetActive(p.Kind == "fire");
                // the prototype's arc: from the thrower's height down to the ground, with a peak that grows with the distance
                float s = (float)p.Progress, sy = (float)p.SY, peak = (float)p.Peak;
                Vector3 At(float t) => new Vector3(Mathf.Lerp((float)p.SX, (float)p.TX, t), sy * (1 - t) + peak * 4 * t * (1 - t), Mathf.Lerp((float)p.SZ, (float)p.TZ, t));
                var pos = At(s);
                arrowPool[i].position = pos;
                var ahead = At(Mathf.Min(1, s + .02f)) - pos;
                if (ahead.sqrMagnitude > 1e-6f) arrowPool[i].rotation = Quaternion.LookRotation(ahead);
                if (p.Kind == "axe") arrowPool[i].rotation *= Quaternion.Euler((float)p.Time * -900, 0, 0); // an axe turns end over end
            }
        }

        void OnGUI()
        {
            if (big == null)
            {
                int fs = Mathf.RoundToInt(Mathf.Min(Screen.height, Screen.width * 1.6f) / 30f);
                big = new GUIStyle(GUI.skin.label) { fontSize = fs, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = true, wordWrap = true };
                small = new GUIStyle(big) { fontSize = fs * 2 / 3, fontStyle = FontStyle.Normal };
                button = new GUIStyle(GUI.skin.button) { fontSize = fs * 2 / 3, richText = true, wordWrap = true };
            }
            float h = Screen.height / 14f, W = Screen.width, H = Screen.height;
            if (toastFor > 0) GUI.Label(new Rect(0, H * .22f, W, h), toast, small);
            if (standIn != null) { StandInGUI(W, H, h); return; }
            FxGUI(W, H);
            if (mode == Mode.Menu) MenuGUI(W, H, h); else if (mode == Mode.Shop) ShopGUI(W, H, h); else if (mode == Mode.Codex) CodexGUI(W, H, h); else if (mode == Mode.Medals) MedalsGUI(W, H, h); else if (mode == Mode.RacePick) RacePickGUI(W, H, h); else if (mode == Mode.Place) PlaceGUI(W, H, h); else BattleGUI(W, H, h);
        }

        /// <summary>The campaign's levels in order, with the stars won; a level opens once the one before is won.</summary>
        void MenuGUI(float W, float H, float h)
        {
            GUI.Label(new Rect(0, h * .2f, W, h), $"Поход   ★ {campaign.Total}", big);
            if (GUI.Button(new Rect(W * .72f, h * .2f, W * .25f, h * .8f), $"🏅 Награды {medalsGot.Count}/{Medals.All.Length}", button)) { medalScroll = Vector2.zero; mode = Mode.Medals; return; }
            if (GUI.Button(new Rect(W * .03f, h * .2f, W * .25f, h * .8f), "📖 Бойцы", button)) { codexScroll = Vector2.zero; mode = Mode.Codex; return; }
            if (GUI.Button(new Rect(W * .25f, H - h * .95f, W * .5f, h * .85f), $"✦ {sparks.N} · Магазин" + (ads.GiftReady(Today) ? " 🎁" : ""), button)) { askBuy = null; shopScroll = Vector2.zero; mode = Mode.Shop; return; }
            int perRow = W > H ? 5 : 3; float cw = (W - 16) / perRow, ch = h * 1.5f;
            int rows = 0; var cells = new List<(int i, int row, int col)>(); var heads = new List<int>(); int col = 0;
            for (int i = 0; i < levels.Length; i++)
            {
                if (levels[i].Bonus && (i == 0 || !levels[i - 1].Bonus) || levels[i].IsSandbox) { if (col > 0) rows++; col = 0; heads.Add(rows); rows++; }
                cells.Add((i, rows, col)); if (++col == perRow) { col = 0; rows++; }
            }
            float top0 = campaign.All || campaign.Stars(2) >= 1 ? h * 4.1f : h * 1.4f; // the modes above the scrolling list of levels
            if (campaign.All || campaign.Stars(2) >= 1) // the daily challenge, once level 3 is won
            {
                string day = Daily.DayKey(DateTime.Now); var g = GameDataLoader.Daily.Gen(day); var rec = dailyRec.Of(day); int s = dailyRec.StreakOn(day);
                string sub = string.Join(" · ", new[] { g.Title, g.Mod, s > 0 ? $"серия {s}" : "" }.Where(x => x != ""));
                string st = rec != null && rec.Stars > 0 ? new string('★', rec.Stars) + new string('☆', 3 - rec.Stars) : "☆☆☆";
                if (GUI.Button(new Rect(W * .03f, h * 1.25f, W * .46f, h * 1.3f), $"<b>Испытание дня</b>  {st}\n{sub}", button)) { LoadDaily(); ToPlacement(); return; }
                var run = rushRec.Run != null && rushRec.Run.Wave > 1 ? rushRec.Run : null; // the rush, beside it
                string rsub = string.Join(" · ", new[] { run != null ? $"продолжить: волна {run.Wave}" : "волна за волной", rushRec.Best > 0 ? $"рекорд {rushRec.Best}" : "" }.Where(x => x != ""));
                float rw = run != null ? W * .34f : W * .46f;
                if (GUI.Button(new Rect(W * .51f, h * 1.25f, rw, h * 1.3f), $"<b>Натиск</b>\n{rsub}", button)) { LoadRush(); ToPlacement(); return; }
                if (run != null && GUI.Button(new Rect(W * .51f + rw + 4, h * 1.25f, W * .97f - (W * .51f + rw + 4), h * 1.3f), Time.unscaledTime < rushNewAsk ? "Точно?" : "↺ С волны 1", button))
                {
                    if (Time.unscaledTime < rushNewAsk) { rushRec.Run = null; SaveRush(); rushNewAsk = 0; LoadRush(); ToPlacement(); return; } // a second tap within 3 s
                    rushNewAsk = Time.unscaledTime + 3;
                }
                if (GUI.Button(new Rect(W * .03f, h * 2.65f, W * .94f, h * 1.3f), $"<b>Битва рас</b>\n{RaceSub()}", button)) { OpenRacePick(); return; } // after the rush, as in the prototype
            }
            menuScroll = GUI.BeginScrollView(new Rect(0, top0, W, H - top0 - h * 1.1f), menuScroll, new Rect(0, 0, W - 20, (rows + 1) * ch));
            int hk = 0;
            foreach (var r in heads) GUI.Label(new Rect(0, r * ch, W - 20, ch), hk++ == 0 ? "После финала: испытания мастера" : "", small);
            foreach (var (i, row, c) in cells)
            {
                var L = levels[i]; bool open = campaign.Open(i);
                string label = L.IsSandbox ? $"<b>{L.Name}</b>" : $"<b>{i + 1}. {L.Name}</b>\n{new string('★', campaign.Stars(i))}{new string('☆', 3 - campaign.Stars(i))}";
                GUI.enabled = open;
                if (GUI.Button(new Rect(8 + c * cw + 3, row * ch + 3, cw - 6, ch - 6), open ? label : $"{i + 1}. закрыт", button)) { LoadLevel(i); ToPlacement(); }
                GUI.enabled = true;
            }
            GUI.EndScrollView();
        }

        void PlaceGUI(float W, float H, float h)
        {
            var data = GameDataLoader.Data;
            int spent = army.Spent;
            if (GUI.Button(new Rect(W * .03f, h * .2f, W * .3f, h * .8f), "Уровни", button)) { ClearBattle(); mode = Mode.Menu; foreach (var f in placed) Destroy(f.gameObject); placed.Clear(); ghost.gameObject.SetActive(false); zoneMark.gameObject.SetActive(false); return; }
            if (level.IsSandbox)
            {
                if (GUI.Button(new Rect(W * .03f, h * 2.1f, W * .4f, h * .8f), "Поле: " + Battle.Map.Name, button)) NextField();
                GUI.Label(new Rect(W * .33f, h * .2f, W * .34f, h), level.Name, big);
                if (GUI.Button(new Rect(W * .67f, h * .2f, W * .3f, h * .8f), editTeam == 0 ? "<color=#3d6fd6><b>Ставлю синих</b></color>" : "<color=#d6463d><b>Ставлю красных</b></color>", button))
                { editTeam = 1 - editTeam; ShowZone(); }
                GUI.Label(new Rect(W * .05f, h * 1.1f, W * .9f, h * .9f), level.Hint, small);
            }
            else if (rushOn)
            {
                GUI.Label(new Rect(W * .33f, h * .2f, W * .64f, h), $"{level.Name}   золото {spent} / {level.Budget}", big);
                string gifts = Rush.BoonLine(rushRec.Run.Boons);
                GUI.Label(new Rect(W * .05f, h * 1.1f, W * .9f, h * .9f), rushWave.Title + (rushWave.Boost > 1 ? $" · закалка ❤×{rushWave.Boost:0.##}" : "") + (gifts != "" ? "   дары: " + gifts : ""), small);
                if (rushRec.Run.Offer != null) { GiftGUI(W, H, h); return; } // the wave's gift comes first
            }
            else
            {
                GUI.Label(new Rect(W * .33f, h * .2f, W * .64f, h), $"{level.Name}   золото {spent} / {level.Budget}", big);
                GUI.Label(new Rect(W * .05f, h * 1.1f, W * .9f, h * .9f), $"★★ если потратишь ≤ {level.Stars[0]} · ★★★ ≤ {level.Stars[1]}", small);
            }

            // the cards: one per fighter the level allows, then the eraser
            int perRow = Mathf.Min(cards.Length + 1, cards.Length > 20 ? 7 : 5), rows = (cards.Length + 1 + perRow - 1) / perRow;
            float cw = W / perRow, top = H - h * 1.6f - rows * h * 1.35f;
            for (int i = 0; i < cards.Length; i++)
            {
                var d = data.Unit(cards[i]);
                bool on = !erase && selected == cards[i];
                string label = (on ? "<b>▶ " : "") + d.Name + (on ? "</b>" : "") + $"\n{d.Cost} зол." + (holds[editTeam].Contains(cards[i]) ? " · стоять" : "");
                if (GUI.Button(new Rect(i % perRow * cw + 4, top + i / perRow * h * 1.35f, cw - 8, h * 1.3f), label, button)) { selected = cards[i]; erase = false; }
            }
            int ei = cards.Length;
            if (GUI.Button(new Rect(ei % perRow * cw + 4, top + ei / perRow * h * 1.35f, cw - 8, h * 1.3f), erase ? "<b>▶ Стереть</b>" : "Стереть", button)) erase = !erase;

            float bw = W / 3.3f, y = H - h * 1.4f;
            if (GUI.Button(new Rect(W * .03f, y, bw * .8f, h), "Отменить", button)) Undo();
            if (GUI.Button(new Rect(W * .03f + bw * .85f, y, bw * .8f, h), "Очистить", button)) { army.Units.RemoveAll(u => u.Team == editTeam); undo.Clear(); }
            if (!erase && GUI.Button(new Rect(W * .03f + bw * 1.7f, y, bw * .8f, h), holds[editTeam].Contains(selected) ? "<b>Приказ: стоять</b>" : "Приказ: в атаку", button)) // the order for every fighter of the chosen card
            { if (!holds[editTeam].Remove(selected)) holds[editTeam].Add(selected); }
            if (GUI.Button(new Rect(W * .97f - bw * .9f, y, bw * .9f, h), "<b>В бой!</b>", button)) { StartBattle(); return; }

            // a press on the field, below the title and above the cards, places (or erases) fighters
            var e = Event.current;
            bool field = e.mousePosition.y > h * 2 && e.mousePosition.y < top - 4;
            if (!field) { if (e.type == EventType.MouseUp) EndPaint(); return; }
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag || e.type == EventType.MouseMove) && Ground(e.mousePosition, out var at))
            {
                ShowGhost(at);
                if (e.type == EventType.MouseDown) { PaintAt(at, true); e.Use(); }
                else if (e.type == EventType.MouseDrag && stroke != null) { PaintAt(at, false); e.Use(); }
            }
            if (e.type == EventType.MouseUp) { EndPaint(); ghost.gameObject.SetActive(false); }
        }

        /// <summary>The rush's gift before a wave: one of three, for the rest of the run.</summary>
        void GiftGUI(float W, float H, float h)
        {
            var run = rushRec.Run;
            GUI.Box(new Rect(W * .05f, H * .2f, W * .9f, H * .6f), "");
            GUI.Label(new Rect(W * .05f, H * .21f, W * .9f, h * 1.4f), $"Волна {run.Wave}. Выбери один дар.\nУсиления действуют до конца натиска и складываются.", small);
            for (int i = 0; i < run.Offer.Count; i++)
            {
                var k = run.Offer[i]; var B = Rush.BoonOf(k);
                string had = run.Boons.TryGetValue(k, out var c) && c > 0 ? $"  (уже взят ×{c})" : "";
                if (GUI.Button(new Rect(W * .1f, H * .2f + h * 1.7f + i * h * 1.7f, W * .8f, h * 1.5f), $"{B.Icon} <b>{B.Name}</b>{had}\n{Rush.BoonDesc(k, run.Wave)}", button))
                {
                    string desc = Rush.BoonDesc(k, run.Wave).TrimEnd('.');
                    Rush.Pick(run, k); SaveRush(); LoadRush(); ToPlacement(); // the wave again: new gold, new veterans
                    Toast($"{B.Icon} {B.Name}: {desc}");
                    return;
                }
            }
        }

        void BattleGUI(float W, float H, float h)
        {
            int b = battle.Alive(0).Count, r = battle.Alive(1).Count;
            GUI.Label(new Rect(0, h * .3f, W, h), $"<color=#3d6fd6>{b}</color>  :  <color=#d6463d>{r}</color>   {battle.Time:F0} с", big);
            float bw = W / 3.2f, y = H - h * 1.3f;
            if (battle.Over && overFor > .5f)
            {
                bool won = b > 0 && r == 0;
                int stars = level.StarsFor(won, army.Spent);
                if (!recorded)
                {
                    recorded = true; dailyLine = null; medalLine = null;
                    bool cupBefore = raceOn && raceRec.Fight.Cup && raceRec.Cup != null;
                    bool camp = dailyDay == null && !rushOn && !raceOn && !level.IsSandbox; int st0 = camp ? campaign.Stars(levelIdx) : 0;
                    if (dailyDay != null) // the day's record and the streak
                    {
                        bool better = dailyRec.Result(dailyDay, won, stars, army.Spent); PlayerPrefs.SetString(DailyKey, dailyRec.Save()); PlayerPrefs.Save();
                        var rec = dailyRec.Of(dailyDay); int s = dailyRec.StreakOn(dailyDay);
                        string best = rec.Stars > 0 ? $"{new string('★', rec.Stars)} · {rec.Spent} золота" : "пока нет победы";
                        string ser = string.CompareOrdinal(dailyRec.LastWin, dailyDay) >= 0 && s > 0 ? $"Серия побед: {s} {DailyRecord.Plural(s)} подряд" + (dailyRec.Best > s ? $" · рекорд {dailyRec.Best}" : "")
                            : s > 0 ? $"Серия {s} {DailyRecord.Plural(s)}. Победи сегодня, чтобы продлить" : "Победи, чтобы начать серию";
                        dailyLine = $"{(better ? "Новый рекорд дня" : "Лучшее сегодня")}: {best}\n{ser}";
                    }
                    else if (raceOn) { dailyLine = string.Join("\n", GameDataLoader.RaceWar.Result(raceRec, raceRec.Fight, won)); SaveRace(); } // races beaten, the tournament
                    else if (rushOn) { rushLines = rush.Result(rushRec, won, battleSetup, battle, army.Spent, rushWave.Value, cards); SaveRush(); } // survivors and gold go on, or the run ends
                    else if (stars > 0 && campaign.Record(levelIdx, stars)) { PlayerPrefs.SetString(StarsKey, campaign.Save()); PlayerPrefs.Save(); }
                    sparkLine = null; lastPay = 0; lastPaid = false;
                    if (!level.IsSandbox) // never in the sandbox, where both sides are the player's
                    {
                        int fresh = RecordMedals(won, cupBefore && won && raceRec.Cup == null);
                        var parts = new List<string>(); // the sparks for this battle, after the medals
                        int pay = sparks.Result(won, camp && won ? Math.Max(0, stars - st0) : 0, fresh, dailyDay, dailyRec.Streak, Today, parts);
                        ads.Battle(won); SaveShop();
                        if (pay > 0) { sparkLine = $"✦ +{pay} {Sparks.Word(pay)} · всего {sparks.N}\n{string.Join(" · ", parts)}"; lastPay = won ? pay : 0; }
                    }
                    if (won) StartFx(level.IsSandbox ? "confetti" : shop.Fx);
                }
                string text = level.IsSandbox ? (won ? "Победа синих!" : r > 0 && b == 0 ? "Победа красных!" : "Ничья") : won ? "Победа!" : r > 0 && b == 0 ? "Поражение" : "Ничья";
                if (rushOn) text = won ? $"Натиск: волна {battleWave} отбита" : $"Натиск: пройдено волн {battleWave - 1}" + (rushRec.Best > 0 ? $" · рекорд {rushRec.Best}" : "");
                string starLine = rushOn ? string.Join("\n", rushLines ?? new List<string>()) : level.IsSandbox ? "" : won ? new string('★', stars) + new string('☆', 3 - stars) + $"\nпотрачено {army.Spent} золота" : "Попробуй другую расстановку";
                GUI.Label(new Rect(0, H * .2f, W, h * 1.3f), text, big);
                GUI.Label(new Rect(0, H * .2f + h * 1.3f, W, h * 1.6f), starLine, small);
                if (dailyLine != null) GUI.Label(new Rect(0, H * .2f + h * 3f, W, h * 1.6f), dailyLine, small);
                if (medalLine != null) GUI.Label(new Rect(0, H * .2f + h * 4.7f, W, h * 1.4f), medalLine, small);
                if (sparkLine != null) GUI.Label(new Rect(0, H * .2f + h * 6.1f, W, h * 1.4f), sparkLine, small);
                if (lastPay > 0 && !lastPaid && GUI.Button(new Rect(W * .25f, H * .2f + h * 7.5f, W * .5f, h * .8f), $"📺 Ещё +{lastPay}: посмотреть рекламу", button))
                    Rewarded(() => { lastPaid = true; sparks.Add(lastPay); SaveShop(); sparkLine = $"✦ +{lastPay * 2} {Sparks.Word(lastPay * 2)} · всего {sparks.N}"; Toast($"📺 Спасибо! +{lastPay} {Sparks.Word(lastPay)}"); });
                if (sumOpen) SummaryGUI(W, H, h);
                if (GUI.Button(new Rect(W * .5f - bw * .4f, y, bw * .8f, h), sumOpen ? "Скрыть сводку" : "Сводка боя", button)) sumOpen = !sumOpen;
                if (rushOn) // the rush: its run already moved on (or ended), so both open the next wave (or wave 1)
                {
                    if (GUI.Button(new Rect(W * .05f, y, bw, h), "Уровни", button)) Leave(() => { ClearBattle(); mode = Mode.Menu; });
                    if (GUI.Button(new Rect(W * .95f - bw, y, bw, h), won ? "<b>Следующая волна</b>" : "<b>Новый натиск</b>", button)) Leave(() => { LoadRush(); ToPlacement(); });
                    return;
                }
                if (GUI.Button(new Rect(W * .05f, y, bw, h), "К расстановке", button)) Leave(ToPlacement);
                if (raceOn) // a race battle: the tournament's next stage, or the picker for a new battle
                {
                    var c = raceRec.Cup; bool next = won && raceRec.Fight.Cup && c != null && c.Me == raceRec.Fight.Me;
                    if (GUI.Button(new Rect(W * .95f - bw, y, bw, h), next ? $"<b>Этап {c.I + 1} ▶</b>" : "<b>Новая битва</b>", button))
                    Leave(() => { if (next) { raceRec.Fight = RaceWar.CupFight(c); SaveRace(); LoadRace(); ToPlacement(); } else OpenRacePick(); });
                    return;
                }
                if (won && !level.IsSandbox && dailyDay == null && levelIdx + 1 < levels.Length && GUI.Button(new Rect(W * .95f - bw, y, bw, h), "<b>Дальше</b>", button)) Leave(() => { LoadLevel(levelIdx + 1); ToPlacement(); });
                return;
            }
            if (!rushOn && GUI.Button(new Rect(W * .05f, y, bw, h), "Сдаться", button)) ToPlacement(); // a rush wave is fought to the end
            if (GUI.Button(new Rect(W * .95f - bw, y, bw, h), $"Скорость ×{speed:0.#}", button)) speed = speed >= 2 ? 1 : 2;
        }

        /// <summary>The sandbox's next field (of those the battle plays like the prototype); fighters outside the new zones go.</summary>
        void NextField()
        {
            var ids = Field.Ported.Where(GameDataLoader.Fields.ContainsKey).ToList();
            var next = GameDataLoader.Fields[ids[(ids.IndexOf(Battle.Map.Id) + 1) % ids.Count]];
            SetField(next);
            var keep = army.Units.ToList();
            army = new Army(GameDataLoader.Data, level.Budget);
            int gone = 0;
            foreach (var u in keep) if (army.Place(u.Team, u.Type, u.X, u.Z) != PlaceCheck.Ok) gone++;
            undo.Clear(); placedFor = -1; ShowZone();
            Toast(gone > 0 ? $"{next.Name}: убрано не влезших {gone}" : next.Name);
        }

        // the field's moving parts: crumbling arcs (with the time they fall), whirlwinds, kegs, pits, crystals, towers, stars
        readonly List<(Transform t, double at)> crumbleBits = new List<(Transform, double)>();
        Transform tideWater, dragon, dragonFire, quakeDust, altarRing;
        readonly List<Transform> hiveBits = new List<Transform>(), cageBits = new List<Transform>();
        Transform turnBeam, whirlSwirl;
        readonly List<Transform> trapHeads = new List<Transform>(), gunBarrels = new List<Transform>(), ballPool = new List<Transform>();
        readonly List<Transform> drawLeaves = new List<Transform>(), thinBits = new List<Transform>(), boulderPool = new List<Transform>();
        readonly List<Transform> twisterBits = new List<Transform>(), kegBits = new List<Transform>(), pitBits = new List<Transform>(), crysBits = new List<Transform>(), towerBits = new List<Transform>(), starPool = new List<Transform>();

        /// <summary>Shows what the field's moving parts are doing now (whole and still while placing).</summary>
        void SyncField()
        {
            double clock = Battle.FieldClock;
            foreach (var (t, at) in crumbleBits) if (t) t.gameObject.SetActive(clock < 0 || clock < at);
            for (int k = 0; k < twisterBits.Count; k++)
            {
                var (x, z) = Field.TwPos(k, Math.Max(0, clock));
                twisterBits[k].position = new Vector3((float)x, 1.6f, (float)z);
                twisterBits[k].rotation = Quaternion.Euler(0, (float)(clock * 400 % 360), 0);
            }
            if (tideWater) // the tide comes up across the middle and goes back out
            {
                float lv = clock < 0 ? 0 : (float)Field.TideLv(clock);
                tideWater.gameObject.SetActive(lv > .01f);
                tideWater.localScale = new Vector3(50, .04f, (float)Field.TdW * 2 * (.4f + .6f * lv));
            }
            if (dragon)
            {
                var dr = battle != null ? battle.Dragon : (false, 1, 0, false);
                dragon.localScale = new Vector3(1.4f, dr.awake ? 1.1f : .6f, 2.6f);
                dragon.position = new Vector3(0, dr.awake ? 1.75f : 1.45f, 0);
                dragon.rotation = Quaternion.LookRotation(new Vector3((float)dr.fx, 0, (float)dr.fz));
                dragonFire.gameObject.SetActive(battle != null && dr.awake && dr.winding);
                dragonFire.position = new Vector3((float)dr.fx * 4, .3f, (float)dr.fz * 4);
                dragonFire.rotation = dragon.rotation;
            }
            for (int k = 0; k < drawLeaves.Count; k++) // the drawbridge's leaves swing up on their hinges and down again
                drawLeaves[k].localRotation = Quaternion.Euler((k == 0 ? 1 : -1) * 70 * (float)(clock < 0 ? 1 : Field.DbLift(clock)), 0, 0);
            for (int k = 0; k < thinBits.Count; k++) // a floe cracks dark, then breaks into open water
            {
                int st = battle == null ? 0 : battle.ThinState(Field.ThTiles[k]);
                thinBits[k].gameObject.SetActive(st < 2); SetCol(thinBits[k], st == 1 ? 0x9fc4d8 : 0xdff2fb);
            }
            if (altarRing) // the altar glows in the colour of the side that holds it, faintly while its mark leans that way
            {
                var (p, own) = battle != null ? battle.AltarState : (0, -1);
                SetCol(altarRing, own == 0 ? 0x4a7fd4 : own == 1 ? 0xd44a4a : p > .3 ? 0x9ab8e4 : p < -.3 ? 0xe4a0a0 : 0xd8d2c4);
            }
            for (int k = 0; k < hiveBits.Count; k++) // a swarming hive goes angry red
                SetCol(hiveBits[k], battle != null && battle.HiveSwarming(k) ? 0xd8552a : 0xe8b84a);
            for (int k = 0; k < cageBits.Count; k++) // an opened cage stands empty, its door gone
                cageBits[k].gameObject.SetActive(battle == null || battle.CageOpen(k) < 0);
            if (turnBeam) turnBeam.rotation = Quaternion.Euler(0, -(float)(Field.VtAng(Math.Max(0, clock)) * Mathf.Rad2Deg), 0); // the beam turns anticlockwise seen from above
            if (whirlSwirl) whirlSwirl.rotation = Quaternion.Euler(0, (float)(Math.Max(0, clock) * 60 % 360), 0);
            for (int k = 0; k < trapHeads.Count; k++) // a flytrap's head turns to its catch and closes red
            {
                var (shut, face) = battle != null ? battle.FlytrapState(k) : (false, Math.PI / 2 * (k % 2 == 0 ? 1 : -1));
                trapHeads[k].rotation = Quaternion.Euler(0, 90 - (float)(face * Mathf.Rad2Deg), 0);
                trapHeads[k].localScale = new Vector3(1.3f, shut ? .45f : .9f, 1.3f); SetCol(trapHeads[k], shut ? 0xb8322a : 0x6aa84a);
            }
            if (battle != null && gunBarrels.Count > 0)
            {
                int gi = 0;
                foreach (var g in battle.Cannons) // the barrel swings to its aim, and kicks back as it fires
                {
                    if (gi >= gunBarrels.Count) break;
                    float kick = Mathf.Clamp01((float)(battle.Time - g.fired) * 4);
                    gunBarrels[gi].rotation = Quaternion.Euler(-12, 90 - (float)(g.aim * Mathf.Rad2Deg), 0);
                    gunBarrels[gi].position = new Vector3((float)g.x, .9f, (float)g.z) - gunBarrels[gi].forward * (1 - kick) * .3f;
                    SetCol(gunBarrels[gi], g.own == 0 ? 0x34507a : g.own == 1 ? 0x7a3434 : 0x3a3a3a); gi++;
                }
            }
            int ci = 0;
            if (battle != null && Battle.Map.Cannon) foreach (var q in battle.CannonBalls) // the ball flies in a high arc
                {
                    var t = Pooled(ballPool, ci++, PrimitiveType.Sphere, Vector3.one * .45f, Hex(0x2a2a2a), "Ball");
                    float k = Mathf.Clamp01((float)q.k);
                    t.gameObject.SetActive(true); t.position = new Vector3(Mathf.Lerp((float)q.x0, (float)q.x, k), 1 + 7 * k * (1 - k) * 4 / 4, Mathf.Lerp((float)q.z0, (float)q.z, k));
                }
            for (; ci < ballPool.Count; ci++) ballPool[ci].gameObject.SetActive(false);
            int bi = 0;
            if (battle != null && Battle.Map.Rocks) foreach (var (x, z) in battle.Boulders)
                {
                    var t = Pooled(boulderPool, bi++, PrimitiveType.Sphere, Vector3.one * (float)Field.RkR * 2, Hex(0x8a7d6a), "Boulder");
                    t.gameObject.SetActive(true); t.position = new Vector3((float)x, (float)Field.RkR, (float)z);
                    t.rotation = Quaternion.Euler(0, 0, -(float)x * 45);
                }
            for (; bi < boulderPool.Count; bi++) boulderPool[bi].gameObject.SetActive(false);
            if (quakeDust) // a ring of dust as the ground heaves
            {
                float a = battle == null ? 9 : (float)(battle.Time - battle.QuakeAt);
                quakeDust.gameObject.SetActive(a < .8f);
                quakeDust.localScale = new Vector3(10 + a * 40, .02f, 10 + a * 40);
            }
            if (battle == null)
            {
                foreach (var b in kegBits) { b.gameObject.SetActive(true); SetCol(b, 0x8a5a2b); }
                foreach (var b in pitBits) SetCol(b, 0xa68a4e);
                foreach (var b in crysBits) b.gameObject.SetActive(true);
                for (int i = 0; i < towerBits.Count; i++) SetCol(towerBits[i], Battle.Map.Towers[i].team == 0 ? 0x4a7fd4 : 0xd44a4a);
                foreach (var s in starPool) s.gameObject.SetActive(false);
                return;
            }
            int j = 0;
            foreach (var k in battle.KegStacks) { if (j < kegBits.Count) { kegBits[j].gameObject.SetActive(!k.gone); SetCol(kegBits[j], k.lit ? 0xff7a2a : 0x8a5a2b); } j++; }
            j = 0;
            foreach (var p in battle.PitCovers) { if (j < pitBits.Count) SetCol(pitBits[j], p.open ? 0x2a1e12 : 0xa68a4e); j++; }
            j = 0;
            foreach (var c in battle.Crystals) { if (j < crysBits.Count) crysBits[j].gameObject.SetActive(!c.taken); j++; }
            j = 0;
            foreach (var t in battle.FieldTowers) { if (j < towerBits.Count) SetCol(towerBits[j], t.team == 0 ? 0x4a7fd4 : 0xd44a4a); j++; }
            j = 0;
            foreach (var s in battle.StarsFalling) // a glowing ring that closes in on where the star will strike
            {
                var t = Pooled(starPool, j++, PrimitiveType.Cylinder, Vector3.one, Hex(0xffd84a), "StarWarn");
                t.gameObject.SetActive(true);
                float k = Mathf.Clamp01((float)((s.t - battle.Time) / Field.StarWarn)), d = (float)Field.StarR * 2 * (.4f + .6f * k);
                t.position = new Vector3((float)s.x, .06f, (float)s.z); t.localScale = new Vector3(d, .02f, d);
            }
            for (; j < starPool.Count; j++) starPool[j].gameObject.SetActive(false);
        }
        static void SetCol(Transform t, int col)
        {
            var r = t.GetComponent<Renderer>() ?? t.GetComponentInChildren<Renderer>();
            if (r) r.sharedMaterial = Materials.Get(Hex(col));
        }

        /// <summary>The look the field is drawn in (the level's theme), and the sea's renderer to tint with it.</summary>
        GameDataLoader.Look look;
        Renderer seaR;

        void SetLook(string id)
        {
            look = GameDataLoader.Looks.TryGetValue(id ?? "meadow", out var l) ? l : GameDataLoader.Looks["meadow"];
            Materials.Light(Color.Lerp(new Color(.75f, .81f, .90f), look.SkyTop, .25f), Color.Lerp(new Color(.58f, .55f, .53f), look.Grass, .3f), new Color(.95f, .91f, .85f));
            if (seaR != null) seaR.sharedMaterial = Materials.Get(Color.Lerp(look.Water, Color.black, .12f));
            var cam = Camera.main; if (cam != null) cam.backgroundColor = Color.Lerp(look.SkyTop, look.SkyBot, .35f);
        }

        float shadowsWere = -1;
        /// <summary>Shadows drawn as far as the camera stands from the field (the templates' own distance is shorter).</summary>
        void FarShadows(float far)
        {
#if BATTLESIM_URP
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp)
            {
                if (shadowsWere < 0) shadowsWere = urp.shadowDistance;
                urp.shadowDistance = far;
                return;
            }
#endif
            if (shadowsWere < 0) shadowsWere = QualitySettings.shadowDistance;
            QualitySettings.shadowDistance = far;
        }

        void OnDestroy() { if (shadowsWere >= 0) FarShadows(shadowsWere); } // the project's own setting comes back when play stops

        void SetField(Field f)
        {
            if (look == null) SetLook("meadow");
            Battle.Map = f;
            tideWater = dragon = dragonFire = quakeDust = altarRing = null; drawLeaves.Clear(); thinBits.Clear(); hiveBits.Clear(); cageBits.Clear();
            turnBeam = whirlSwirl = null; trapHeads.Clear(); gunBarrels.Clear();
            crumbleBits.Clear(); twisterBits.Clear(); kegBits.Clear(); pitBits.Clear(); crysBits.Clear(); towerBits.Clear();
            if (land != null) Destroy(land.gameObject);
            land = new GameObject("Land").transform;
            var grass = Materials.Get(look.Grass);
            foreach (var c in f.Circles)
            {
                var top = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                top.name = "Island"; top.transform.SetParent(land);
                float d = (float)c.R * 2;
                top.transform.localScale = new Vector3(d, 1.5f, d);
                top.transform.position = new Vector3((float)c.X, -1.5f, (float)c.Z);
                top.GetComponent<Renderer>().sharedMaterial = grass;
            }
            foreach (var b in f.Bridges)
            {
                if (f.Draw) continue; // the drawbridge is drawn below, leaf by leaf
                // planks between the islands, a little below the grass
                var deck = GameObject.CreatePrimitive(PrimitiveType.Cube);
                deck.name = "Bridge"; deck.transform.SetParent(land);
                deck.transform.localScale = new Vector3((float)(b.X1 - b.X0), .3f, (float)(b.Z1 - b.Z0));
                deck.transform.position = new Vector3((float)(b.X0 + b.X1) / 2, -.15f, (float)(b.Z0 + b.Z1) / 2);
                deck.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0x9a6a40));
            }
            Transform Flat(PrimitiveType t, string name, Vector3 pos, Vector3 scale, int col)
            {
                var o = GameObject.CreatePrimitive(t).transform; o.name = name; o.SetParent(land);
                Destroy(o.GetComponent<Collider>());
                o.position = pos; o.localScale = scale; o.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(col));
                return o;
            }
            foreach (var fd in f.Fords) // shallow water over sand between the islands
            {
                Vector3 c = new Vector3((float)(fd.X0 + fd.X1) / 2, 0, (float)(fd.Z0 + fd.Z1) / 2), sz = new Vector3((float)(fd.X1 - fd.X0), 1, (float)(fd.Z1 - fd.Z0));
                Flat(PrimitiveType.Cube, "Ford", c + Vector3.down * 7.2f, new Vector3(sz.x, 13.4f, sz.z), 0x8a7a64);
                Flat(PrimitiveType.Cube, "Water", c + Vector3.down * .12f, new Vector3(sz.x + .3f, .06f, sz.z), 0x3cb6cc);
            }
            foreach (var ic in f.Ice) // a sheet of sea ice between the islands, a wall of old ice down to the sea
            {
                Vector3 c = new Vector3((float)(ic.X0 + ic.X1) / 2, 0, (float)(ic.Z0 + ic.Z1) / 2);
                Flat(PrimitiveType.Cube, "Ice", c + Vector3.down * 6.95f, new Vector3((float)(ic.X1 - ic.X0), 13.8f, (float)(ic.Z1 - ic.Z0)), 0xcfeaf6);
            }
            foreach (var g in f.Geysers) // a pale crust of salts, the hot blue pool, the throat
            {
                Vector3 c = new Vector3((float)g.x, 0, (float)g.z);
                Flat(PrimitiveType.Cylinder, "Geyser", c + Vector3.up * .01f, new Vector3((float)(g.r + .6) * 2, .02f, (float)(g.r + .6) * 2), 0xe9e1cc);
                Flat(PrimitiveType.Cylinder, "Pool", c + Vector3.up * .03f, new Vector3((float)g.r * 1.16f, .03f, (float)g.r * 1.16f), 0x4fb0d4);
                Flat(PrimitiveType.Cylinder, "Throat", c + Vector3.up * .05f, new Vector3((float)g.r * .44f, .03f, (float)g.r * .44f), 0x234a5e);
            }
            if (f.Wall) // the arena's low stone wall on the rim
            {
                var c0 = f.Circles[0]; int n = Mathf.RoundToInt((float)(Math.PI * 2 * c0.R / 1.25));
                for (int k = 0; k < n; k++)
                {
                    float a = k * Mathf.PI * 2 / n;
                    var blk = Flat(PrimitiveType.Cube, "Wall", new Vector3((float)(c0.X + Math.Cos(a) * (c0.R - .2)), .5f, (float)(c0.Z + Math.Sin(a) * (c0.R - .2))), new Vector3(.5f, 1f, 1.3f), 0xb3a999);
                    blk.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                }
            }
            RenderSettings.fog = f.Fog; // «Туманная низина»: thick haze
            if (f.Fog) { RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = Hex(0xc9d3d6); RenderSettings.fogStartDistance = 35; RenderSettings.fogEndDistance = 120; }
            foreach (var lv in f.Lava) // a river of molten rock with crusted dark banks
            {
                Vector3 c = new Vector3((float)(lv.X0 + lv.X1) / 2, 0, (float)(lv.Z0 + lv.Z1) / 2);
                Flat(PrimitiveType.Cube, "Banks", c + Vector3.up * .01f, new Vector3((float)(lv.X1 - lv.X0), .02f, (float)(lv.Z1 - lv.Z0) + 1.4f), 0x3b302c);
                Flat(PrimitiveType.Cube, "Lava", c + Vector3.up * .04f, new Vector3((float)(lv.X1 - lv.X0), .03f, (float)(lv.Z1 - lv.Z0)), 0xff5a14);
            }
            foreach (var sp in f.Springs) // clear living water with a mossy rim
            {
                Vector3 c = new Vector3((float)sp.X, 0, (float)sp.Z);
                Flat(PrimitiveType.Cylinder, "Moss", c + Vector3.up * .01f, new Vector3((float)(sp.R + 1) * 2, .02f, (float)(sp.R + 1) * 2), 0x4f8a3a);
                Flat(PrimitiveType.Cylinder, "Spring", c + Vector3.up * .03f, new Vector3((float)sp.R * 2, .03f, (float)sp.R * 2), 0x2b93a0);
            }
            foreach (var g in f.Rings) // crumbling rings round the firm core, drawn arc by arc in the order they fall
            {
                int pieces = Field.CrN * 4;
                for (int p = 0; p < pieces; p++)
                {
                    double a = g.off + (p + .5) * 6.2832 / pieces, rm = (g.r0 + g.r1) / 2, len = rm * 6.2832 / pieces + .05;
                    int arc = p / 4;
                    var blk = Flat(PrimitiveType.Cube, "Crumble", new Vector3((float)(Math.Cos(a) * rm), -.75f, (float)(Math.Sin(a) * rm)), new Vector3((float)(g.r1 - g.r0), 1.5f, (float)len), arc % 2 == 0 ? 0x8fb86a : 0x85ad60);
                    blk.rotation = Quaternion.Euler(0, -(float)a * Mathf.Rad2Deg, 0);
                    crumbleBits.Add((blk, g.t + arc * Field.CrStep));
                }
            }
            foreach (var p in f.Pads) // a big springy mushroom: a pale stem under a spotted cap
            {
                Vector3 c = new Vector3((float)p.X, 0, (float)p.Z);
                Flat(PrimitiveType.Cylinder, "Stem", c + Vector3.up * .1f, new Vector3((float)p.R * .8f, .1f, (float)p.R * .8f), 0xf2e6cc);
                Flat(PrimitiveType.Cylinder, "Cap", c + Vector3.up * .22f, new Vector3((float)p.R * 2, .05f, (float)p.R * 2), 0xd94a6a);
            }
            foreach (var q in f.Hills) // terraced hills: a lower tier, a slope, a flat top
            {
                Vector3 c = new Vector3((float)q.x, 0, (float)q.z);
                Flat(PrimitiveType.Cylinder, "Hill", c + Vector3.up * (float)q.h1 / 2, new Vector3((float)q.rb * 2, (float)q.h1 / 2, (float)q.rb * 2), 0x8fbf5e);
                Flat(PrimitiveType.Cylinder, "HillTop", c + Vector3.up * (float)q.h / 2, new Vector3((float)q.rm * 2, (float)q.h / 2, (float)q.rm * 2), 0x9fcc6a);
            }
            if (f.Twister) for (int k = 0; k < 2; k++) twisterBits.Add(Flat(PrimitiveType.Cylinder, "Twister", Vector3.zero, new Vector3((float)Field.TwR * 1.4f, 1.6f, (float)Field.TwR * 1.4f), 0xcdd6dc));
            foreach (var k in f.Kegs) kegBits.Add(Flat(PrimitiveType.Cylinder, "Kegs", new Vector3((float)k.x, .45f, (float)k.z), new Vector3(.9f, .45f, .9f), 0x8a5a2b));
            foreach (var p in f.Traps) pitBits.Add(Flat(PrimitiveType.Cylinder, "Pit", new Vector3((float)p.x, .02f, (float)p.z), new Vector3((float)Field.PitR * 2, .02f, (float)Field.PitR * 2), 0xa68a4e));
            foreach (var c in f.Crys) crysBits.Add(Flat(PrimitiveType.Cube, "Crystal", new Vector3((float)c.x, .7f, (float)c.z), new Vector3(.5f, 1.1f, .5f), 0xb46ee6));
            foreach (var t in f.Towers) // a round watchtower in its owner's colour
            {
                Flat(PrimitiveType.Cylinder, "Tower", new Vector3((float)t.x, 1.3f, (float)t.z), new Vector3(1.1f, 1.3f, 1.1f), 0xb8ad98);
                towerBits.Add(Flat(PrimitiveType.Cylinder, "TowerTop", new Vector3((float)t.x, 2.75f, (float)t.z), new Vector3(1.3f, .15f, 1.3f), t.team == 0 ? 0x4a7fd4 : 0xd44a4a));
            }
            if (f.Braz) foreach (var (x, z) in Field.BrP) // a stone brazier with its fire, and the warm ring a bowman shoots fire arrows from
                {
                    Flat(PrimitiveType.Cylinder, "BrazRing", new Vector3((float)x, .015f, (float)z), new Vector3((float)Field.BrR * 2, .01f, (float)Field.BrR * 2), 0xc9a46a);
                    Flat(PrimitiveType.Cylinder, "Brazier", new Vector3((float)x, .5f, (float)z), new Vector3(.8f, .5f, .8f), 0x5a524a);
                    Flat(PrimitiveType.Sphere, "Fire", new Vector3((float)x, 1.15f, (float)z), new Vector3(.7f, .6f, .7f), 0xff8a1a);
                }
            if (f.Hives) foreach (var (x, z) in Field.HvP) // a straw hive on a stand; the ring is where its bees sting
                {
                    Flat(PrimitiveType.Cylinder, "HiveRing", new Vector3((float)x, .015f, (float)z), new Vector3((float)Field.HvR * 2, .01f, (float)Field.HvR * 2), 0x9fbf5a);
                    hiveBits.Add(Flat(PrimitiveType.Sphere, "Hive", new Vector3((float)x, .7f, (float)z), new Vector3(1, 1.3f, 1), 0xe8b84a));
                }
            if (f.Spires) foreach (var (x, z) in Field.SpP) // a tall sandstone spire
                {
                    Flat(PrimitiveType.Cylinder, "SpireFoot", new Vector3((float)x, .5f, (float)z), new Vector3(1.9f, .5f, 1.9f), 0xb8693c);
                    Flat(PrimitiveType.Cylinder, "Spire", new Vector3((float)x, 2.5f, (float)z), new Vector3(1.3f, 2.5f, 1.3f), 0xc97a46);
                }
            if (f.Cages) foreach (var (x, z) in Field.CgP) // a wooden cage: a floor, and bars that vanish once it opens
                {
                    Flat(PrimitiveType.Cylinder, "CageRing", new Vector3((float)x, .015f, (float)z), new Vector3((float)Field.CgR * 2, .01f, (float)Field.CgR * 2), 0xa89070);
                    Flat(PrimitiveType.Cube, "CageFloor", new Vector3((float)x, .05f, (float)z), new Vector3(1.5f, .1f, 1.5f), 0x7a5a38);
                    var bars = new GameObject("Cage").transform; bars.SetParent(land);
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * Mathf.PI / 4;
                        var bar = Flat(PrimitiveType.Cube, "Bar", new Vector3((float)x + Mathf.Cos(a) * .65f, .8f, (float)z + Mathf.Sin(a) * .65f), new Vector3(.08f, 1.6f, .08f), 0x6b4a2a);
                        bar.SetParent(bars, true);
                    }
                    Flat(PrimitiveType.Cube, "CageRoof", new Vector3((float)x, 1.62f, (float)z), new Vector3(1.5f, .08f, 1.5f), 0x7a5a38).SetParent(bars, true);
                    cageBits.Add(bars);
                }
            if (f.Turn) // the geared hub and its long beam
            {
                Flat(PrimitiveType.Cylinder, "Hub", new Vector3(0, .6f, 0), new Vector3(1.6f, .6f, 1.6f), 0x8a6a3a);
                turnBeam = new GameObject("Turnstile").transform; turnBeam.SetParent(land);
                var beam = Flat(PrimitiveType.Cube, "Beam", new Vector3(0, .8f, 0), new Vector3((float)Field.VtL * 2, .35f, .5f), 0x9a6a40);
                beam.SetParent(turnBeam, true);
            }
            if (f.Whirl) whirlSwirl = Flat(PrimitiveType.Cube, "Swirl", new Vector3(0, .08f, 0), new Vector3((float)Field.WhPool * 1.6f, .02f, .25f), 0xbfe6f0); // the current spinning over the pool
            if (f.Hglass) // the ring of slow time and the hourglass
            {
                Flat(PrimitiveType.Cylinder, "SlowRing", new Vector3(0, .015f, 0), new Vector3((float)Field.HgR * 2, .01f, (float)Field.HgR * 2), 0xd9c08a);
                Flat(PrimitiveType.Cylinder, "GlassFoot", new Vector3(0, .15f, 0), new Vector3(1.6f, .15f, 1.6f), 0x8a6a3a);
                Flat(PrimitiveType.Sphere, "GlassLow", new Vector3(0, .9f, 0), new Vector3(1.2f, 1.2f, 1.2f), 0xe8d29a);
                Flat(PrimitiveType.Sphere, "GlassHigh", new Vector3(0, 2.1f, 0), new Vector3(1.2f, 1.2f, 1.2f), 0xd8eef4);
            }
            if (f.Portals) for (int k = 0; k < 2; k++) // a glowing portal ring in each camp
                {
                    var (x, z) = Field.PtP[k];
                    Flat(PrimitiveType.Cylinder, "Portal", new Vector3((float)x, .03f, (float)z), new Vector3((float)Field.PtR * 2, .02f, (float)Field.PtR * 2), 0x9a6ae6);
                    Flat(PrimitiveType.Cylinder, "PortalCore", new Vector3((float)x, .05f, (float)z), new Vector3((float)Field.PtR, .02f, (float)Field.PtR), 0xd8c4ff);
                }
            if (f.Flytrap) foreach (var (x, z) in Field.FtP) // a stem and the trap's head on it
                {
                    Flat(PrimitiveType.Cylinder, "Stem", new Vector3((float)x, .7f, (float)z), new Vector3(.3f, .7f, .3f), 0x4f8a3a);
                    trapHeads.Add(Flat(PrimitiveType.Sphere, "TrapHead", new Vector3((float)x, 1.5f, (float)z), new Vector3(1.3f, .9f, 1.3f), 0x6aa84a));
                }
            if (f.Cannon) foreach (var (x, z) in Field.CnP) // a gun carriage and its barrel
                {
                    Flat(PrimitiveType.Cylinder, "CrewRing", new Vector3((float)x, .015f, (float)z), new Vector3((float)Field.CnR * 2, .01f, (float)Field.CnR * 2), 0xb8ad98);
                    Flat(PrimitiveType.Cube, "Carriage", new Vector3((float)x, .35f, (float)z), new Vector3(1.4f, .5f, 1), 0x7a5a38);
                    gunBarrels.Add(Flat(PrimitiveType.Cube, "Barrel", new Vector3((float)x, .9f, (float)z), new Vector3(.45f, .45f, 1.8f), 0x3a3a3a));
                }
            if (f.Rocks) // the ridge on the west edge with its three chutes
            {
                Flat(PrimitiveType.Cube, "Ridge", new Vector3(-23, 1.5f, 0), new Vector3(3, 3, 30), 0x8a7d6a);
                foreach (var z in new[] { -Field.RkL, 0, Field.RkL }) Flat(PrimitiveType.Cube, "Lane", new Vector3(2, .015f, (float)z), new Vector3(46, .01f, (float)Field.RkR * 2), 0x9c8c6a);
            }
            if (f.Draw) // the fixed ends of the bridge and its two leaves on hinges
            {
                foreach (var sd in new[] { 1, -1 })
                {
                    Flat(PrimitiveType.Cube, "Bridge", new Vector3(0, -.15f, sd * 3.25f), new Vector3(4.8f, .3f, 1.5f), 0x9a6a40);
                    var hinge = new GameObject("Leaf").transform; hinge.SetParent(land); hinge.position = new Vector3(0, -.15f, sd * (float)Field.DbGap);
                    var leaf = Flat(PrimitiveType.Cube, "LeafDeck", Vector3.zero, new Vector3(4.8f, .3f, (float)Field.DbGap), 0x8a5a34);
                    leaf.SetParent(hinge, false); leaf.localPosition = new Vector3(0, 0, -sd * (float)Field.DbGap / 2);
                    drawLeaves.Add(hinge);
                }
            }
            if (f.Thin) // the frozen pond, floe by floe
            {
                Flat(PrimitiveType.Cube, "Pond", new Vector3(0, -.3f, 0), new Vector3(26, .1f, 8), 0x2f7fb8);
                foreach (int i in Field.ThTiles)
                    thinBits.Add(Flat(PrimitiveType.Cube, "Floe", new Vector3((float)(Field.ThX0 + (i % Field.ThNX + .5) * Field.ThS), .02f, (float)(Field.ThZ0 + (i / Field.ThNX + .5) * Field.ThS)), new Vector3((float)Field.ThS - .06f, .06f, (float)Field.ThS - .06f), 0xdff2fb));
            }
            if (f.Altar) // the altar stone and the ring round it that one stands in to take it
            {
                Flat(PrimitiveType.Cylinder, "AltarRing", new Vector3(0, .015f, 0), new Vector3((float)Field.AltR * 2, .01f, (float)Field.AltR * 2), 0xb8ad98);
                Flat(PrimitiveType.Cube, "Altar", new Vector3(0, .5f, 0), new Vector3(1.2f, 1, 1.2f), 0x8f877a);
                altarRing = Flat(PrimitiveType.Cylinder, "AltarGlow", new Vector3(0, 1.05f, 0), new Vector3(.9f, .05f, .9f), 0xd8d2c4);
            }
            if (f.Tide) // a sandy channel across the middle that the sea floods and leaves
            {
                Flat(PrimitiveType.Cube, "TideSand", new Vector3(0, .01f, 0), new Vector3(50, .02f, (float)Field.TdW * 2), 0xe2cf98);
                tideWater = Flat(PrimitiveType.Cube, "Tide", new Vector3(0, .05f, 0), new Vector3(50, .04f, (float)Field.TdW * 2), 0x3cb6cc);
            }
            if (f.Grave) // old leaning headstones among the grass
            {
                var rnd = new System.Random(329);
                for (int k = 0; k < 26; k++)
                {
                    double a = rnd.NextDouble() * Math.PI * 2, rr = 3 + rnd.NextDouble() * 20;
                    var st = Flat(PrimitiveType.Cube, "Headstone", new Vector3((float)(Math.Cos(a) * rr), .35f, (float)(Math.Sin(a) * rr)), new Vector3(.55f, .7f, .15f), 0x9a978e);
                    st.rotation = Quaternion.Euler((float)rnd.NextDouble() * 16 - 8, (float)rnd.NextDouble() * 40 - 20, (float)rnd.NextDouble() * 16 - 8);
                }
            }
            if (f.Lair) // the dragon's rock, and the dragon curled up on it
            {
                Flat(PrimitiveType.Cylinder, "Lair", new Vector3(0, .6f, 0), new Vector3((float)Field.DrRock * 2.4f, .6f, (float)Field.DrRock * 2.4f), 0x6e655c);
                Flat(PrimitiveType.Cylinder, "LairRing", new Vector3(0, .015f, 0), new Vector3((float)Field.DrR * 2, .01f, (float)Field.DrR * 2), 0x7a6a52);
                dragon = Flat(PrimitiveType.Cube, "Dragon", new Vector3(0, 1.45f, 0), new Vector3(1.4f, .6f, 2.6f), 0xb8322a);
                dragonFire = Flat(PrimitiveType.Cube, "DragonFire", Vector3.zero, new Vector3(2.5f, .1f, 6), 0xff9a2a);
                dragonFire.gameObject.SetActive(false);
            }
            if (f.Quake) // cracks in the ground and the dust of the quakes
            {
                var rnd = new System.Random(333);
                for (int k = 0; k < 14; k++)
                {
                    var cr = Flat(PrimitiveType.Cube, "Crack", new Vector3((float)(rnd.NextDouble() * 36 - 18), .02f, (float)(rnd.NextDouble() * 30 - 15)), new Vector3(.12f, .02f, 2 + (float)rnd.NextDouble() * 3), 0x5a4a38);
                    cr.rotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 180, 0);
                }
                quakeDust = Flat(PrimitiveType.Cylinder, "QuakeDust", new Vector3(0, .05f, 0), new Vector3(10, .02f, 10), 0xb8a88a);
                quakeDust.gameObject.SetActive(false);
            }
            foreach (var p in f.Poppies) // a field of red poppies
            {
                Vector3 c = new Vector3((float)p.X, 0, (float)p.Z);
                Flat(PrimitiveType.Cylinder, "Poppies", c + Vector3.up * .02f, new Vector3((float)p.R * 2, .02f, (float)p.R * 2), 0xd8443a);
            }
            if (f.Blizzard || f.Storm) { RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = Hex(f.Blizzard ? 0xe4eef4 : 0x6c7480); RenderSettings.fogStartDistance = 40; RenderSettings.fogEndDistance = 140; }
            foreach (var q in f.Quick) // swirling quicksand
            {
                Vector3 c = new Vector3((float)q.X, 0, (float)q.Z);
                Flat(PrimitiveType.Cylinder, "Quicksand", c + Vector3.up * .02f, new Vector3((float)q.R * 2, .03f, (float)q.R * 2), 0xc9a466);
                Flat(PrimitiveType.Cylinder, "Throat", c + Vector3.up * .035f, new Vector3((float)q.R * .7f, .03f, (float)q.R * .7f), 0x8a6a3a);
            }
            foreach (var l in f.Lakes) // the beach, the shallow rim, the deep middle
            {
                Vector3 c = new Vector3((float)l.x, 0, (float)l.z);
                Flat(PrimitiveType.Cylinder, "Beach", c + Vector3.up * .01f, new Vector3((float)(l.r + 1.5) * 2, .02f, (float)(l.r + 1.5) * 2), 0xe2cf98);
                Flat(PrimitiveType.Cylinder, "Lake", c + Vector3.up * .03f, new Vector3((float)l.r * 2, .03f, (float)l.r * 2), 0x5aaedc);
                Flat(PrimitiveType.Cylinder, "Deep", c + Vector3.up * .05f, new Vector3((float)l.deep * 2, .03f, (float)l.deep * 2), 0x2f7fb8);
            }
            foreach (var m in f.Marsh) // murky pools with a muddy edge
            {
                Vector3 c = new Vector3((float)m.X, 0, (float)m.Z);
                Flat(PrimitiveType.Cylinder, "Mud", c + Vector3.up * .01f, new Vector3((float)(m.R + .65) * 2, .02f, (float)(m.R + .65) * 2), 0x5e4e34);
                Flat(PrimitiveType.Cylinder, "Pool", c + Vector3.up * .03f, new Vector3((float)m.R * 2, .03f, (float)m.R * 2), 0x4f8a70);
            }
            foreach (var bu in f.Bush) // waist-high bushes on darker ground
            {
                Vector3 c = new Vector3((float)bu.X, 0, (float)bu.Z);
                Flat(PrimitiveType.Cylinder, "Thicket", c + Vector3.up * .01f, new Vector3((float)(bu.R + .35) * 2, .02f, (float)(bu.R + .35) * 2), 0x5f9a3c);
                var rnd = new System.Random(bu.X.GetHashCode() ^ bu.Z.GetHashCode());
                int n = Mathf.RoundToInt((float)(bu.R * bu.R * 1.2));
                for (int k = 0; k < n; k++)
                {
                    double a = rnd.NextDouble() * Mathf.PI * 2, rr = Math.Sqrt(rnd.NextDouble()) * (bu.R - .4);
                    float s = .7f + (float)rnd.NextDouble() * .5f;
                    Flat(PrimitiveType.Sphere, "Bush", c + new Vector3((float)(Math.Cos(a) * rr), s * .45f, (float)(Math.Sin(a) * rr)), new Vector3(s * 1.2f, s, s * 1.2f), k % 3 == 0 ? 0x4f8a3a : 0x6aa84a);
                }
            }
            foreach (var r in f.Ruins)
            {
                // a broken colonnade: a base slab and three columns of uneven height
                var g = new GameObject("Ruin").transform; g.SetParent(land);
                g.position = new Vector3((float)r.x, 0, (float)r.z); g.rotation = Quaternion.Euler(0, (float)r.yaw * Mathf.Rad2Deg, 0);
                var stone = Materials.Get(Hex(0xc9c2b2));
                var slab = GameObject.CreatePrimitive(PrimitiveType.Cube).transform; slab.SetParent(g, false);
                slab.localScale = new Vector3(3.4f, .35f, 1.1f); slab.localPosition = new Vector3(0, .17f, 0);
                slab.GetComponent<Renderer>().sharedMaterial = stone;
                for (int k = -1; k <= 1; k++)
                {
                    var col = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform; col.SetParent(g, false);
                    float hgt = k == 0 ? 1.1f : k < 0 ? 2.2f : 1.6f;
                    col.localScale = new Vector3(.55f, hgt / 2, .55f); col.localPosition = new Vector3(k * 1.1f, .35f + hgt / 2, 0);
                    col.GetComponent<Renderer>().sharedMaterial = stone;
                }
            }
        }

        void BuildWorld()
        {
            SetField(Battle.Map);

            var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sea.name = "Sea";
            sea.transform.localScale = new Vector3(40, 1, 40);
            sea.transform.position = new Vector3(0, (float)Battle.WaterY, 0);
            seaR = sea.GetComponent<Renderer>(); SetLook("meadow");

            ghost = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
            ghost.name = "Ghost";
            Destroy(ghost.GetComponent<Collider>());
            ghost.gameObject.SetActive(false);

            // the blue set-up zone, a pale square on the grass
            var z = Battle.Map.Zones[0];
            zoneMark = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            zoneMark.name = "Zone";
            Destroy(zoneMark.GetComponent<Collider>());
            zoneMark.localScale = new Vector3((float)(z.X1 - z.X0), .02f, (float)(z.Z1 - z.Z0));
            zoneMark.position = new Vector3((float)(z.X0 + z.X1) / 2, .01f, (float)(z.Z0 + z.Z1) / 2);
            zoneMark.GetComponent<Renderer>().sharedMaterial = Materials.Get(Hex(0x9bd67e));

            // the sun stands behind the player's shoulder: every face turned to the camera is lit, shadows fall away from it
            Light sun = null;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null) { sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; }
            sun.intensity = 1; sun.color = Color.white; sun.shadows = LightShadows.Soft; sun.shadowStrength = 1;
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(-.45f, -.8f, -.42f));
            FarShadows(130);

            var cam = Camera.main;
            if (cam == null) cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.Lerp(look.SkyTop, look.SkyBot, .35f);
            cam.fieldOfView = 45;
            // the blue side (z > 0) is the player's: it stands nearest the camera, at the bottom of the screen
            bool portrait = Screen.height > Screen.width;
            cam.transform.position = portrait ? new Vector3(0, 62, 46) : new Vector3(0, 38, 34);
            cam.transform.LookAt(new Vector3(0, 0, 1));
        }

        internal static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}
