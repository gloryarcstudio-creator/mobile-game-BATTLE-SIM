using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>The screens you play on: the menu, placing the army, the battle and its result. The books and the shop are in BattleView.Books.cs; how it all looks is in Ui.cs.</summary>
    public sealed partial class BattleView
    {
        const float Gap = 8; // units
        readonly Swipe menuList = new Swipe(), cardList = new Swipe(), raceTabs = new Swipe();
        /// <summary>The enemy the player has asked about by touching him, and whether the notes over the cards are folded away.</summary>
        string asked; bool folded;

        void OnGUI()
        {
            Ui.Begin(); if (standIn != null) { StandInGUI(); return; }
            switch (mode) { case Mode.Menu: MenuGUI(); break; case Mode.Shop: ShopGUI(); break; case Mode.Codex: CodexGUI(); break; case Mode.Medals: MedalsGUI(); break; case Mode.RacePick: RacePickGUI(); break; case Mode.Options: OptionsGUI(); break; case Mode.Place: LessonFirst(); PlaceGUI(); break; default: BattleGUI(); break; }
            LessonGUI(); FxGUI(); ToastGUI();
        }

        void ToastGUI()
        {
            if (toastFor <= 0 || string.IsNullOrEmpty(toast)) return; float w = Mathf.Min(Ui.Safe.width - 40, Mathf.Min(420, Ui.Wide(toast, 14, true) + 30)), h; float a = Mathf.Clamp01(toastFor / .25f); var old = GUI.color; GUI.color = new Color(1, 1, 1, a);
            bool aside = mode == Mode.Place && Ui.W > Ui.H, high = mode == Mode.Place && !level.IsSandbox && !rushOn; if (high && !aside) w = Mathf.Min(Ui.Safe.width - 20, 520); if (aside) w = Mathf.Min(Mathf.Min(high ? 760 : 420, Ui.Wide(toast, 14, true) + 30), Ui.Safe.width - 340); h = Ui.Tall(toast, 14, w - 26) + 18; var r = new Rect(aside ? Ui.Safe.x + 320 : Ui.Safe.center.x - w / 2, mode == Mode.Battle && !pace.Done ? Ui.Safe.yMax - 74 - h : Ui.Safe.y + (mode == Mode.Menu ? Ui.Safe.height * .4f : aside || high ? 60 : mode == Mode.Place ? 112 : 62), w, h); briefAt = brief ? r : default; // in battle at the foot, clear of the counts and the bright moments
            Ui.Panel(r, Ui.Kind.Dark); Ui.Text(new Rect(r.x + 13, r.y, r.width - 26, h - 4), toast, 14, Ui.White, TextAnchor.MiddleCenter, true, true); GUI.color = old;
        }

        /// <summary>The top of a book or the shop: the way back, the name, and what is left of the screen for the rest.</summary>
        Rect Head(string name, out bool back, float till = 0)
        {
            var s = Ui.Safe; back = Ui.Button(new Rect(s.x + 10, s.y + 8, 46, 46), "", Ui.Kind.Blue, 15, "back"); Ui.Title(new Rect(s.x + 62, s.y + 8, till > 0 ? till - s.x - 72 : s.width - 124, 44), name, 24, Ui.White); return new Rect(s.x + 10, s.y + 64, s.width - 20, s.height - 70);
        }
        /// <summary>A screen with the living scene beside its list (wide) or above it (held upright, if above): the list's column x, w and where it begins; the scene is told where to stand.</summary>
        void Page(string name, float most, bool above, out bool back, out float x, out float w, out float top)
        {
            var s = Ui.Safe; bool wide = Ui.W > Ui.H; w = wide ? Mathf.Clamp(s.width * .54f, 300, 480) : Mathf.Min(s.width - 20, most); x = wide ? s.xMax - 10 - w : s.center.x - w / 2; var a = Head(name, out back, wide ? x : 0); top = wide ? s.y + 8 : a.y + (above ? Mathf.Clamp(Ui.H * .24f, 130, 230) : 0);
            stageX = wide ? (s.x + x - 6) * .5f / Ui.W : .5f; stageAt = wide ? .62f : above ? (a.y + (top - a.y) * .5f) / Ui.H : .84f;
        }
        static string FaceOf(string race) => GameDataLoader.Data.FightersOf(race).First().Id;

        /* ---- the menu ---- */

        readonly Dictionary<int, List<string>> foes = new Dictionary<int, List<string>>();
        /// <summary>Whom one meets on a level, the most numerous first.</summary>
        List<string> FoesOf(int i) => foes.TryGetValue(i, out var l) ? l : foes[i] = levels[i].Enemy.GroupBy(u => u.Type).OrderByDescending(g => g.Count()).Select(g => g.Key).ToList();

        /// <summary>The campaign's levels in order, with the stars won; a level opens once the one before is won. Above them the other ways to play.</summary>
        void MenuGUI()
        {
            var s = Ui.Safe; bool wide = Ui.W > Ui.H, modes = campaign.All || campaign.Stars(2) >= 1; float w = wide ? Mathf.Clamp(s.width * .5f, 300, 440) : Mathf.Min(s.width - 20, 460), x = wide ? s.xMax - w - 10 : s.center.x - w / 2, mid = x + w / 2; const float th = 78; // on a wide screen the list stands at the right, the name and the two armies at the left
            var rows = new List<(int level, string head, float y)>(); float y = 0; float logo = wide ? 10 : 132; y += logo; float stage = wide ? 0 : Mathf.Clamp(Ui.H * .19f, 110, 190); y += stage; float books = y; y += 58; float play = y; if (modes) y += 92; void Heading(string t) { rows.Add((-1, t, y)); y += 34; } Heading($"Поход  ★ {campaign.Total}");
            for (int i = 0; i < levels.Length; i++) { if (levels[i].IsSandbox) Heading("Свободная игра"); else if (levels[i].Bonus && (i == 0 || !levels[i - 1].Bonus)) Heading("Испытания мастера"); rows.Add((i, null, y)); y += th + Gap; } y += 12;

            menuList.Begin(new Rect(0, 0, Ui.W, Ui.H), y + s.y, false); float o = s.y - menuList.At; stageAt = wide ? .7f : Mathf.Max(-.4f, (o + logo + stage * .5f) / Ui.H); stageX = wide ? (s.x + x) * .5f / Ui.W : .5f; float still = wide ? s.y : o; bool Seen(float top, float high) => top + o < Ui.H && top + high + o > 0;
            if (wide) { float lw = x - s.x, big = Mathf.Min(46, lw / 7.2f); Ui.Title(new Rect(s.x, s.y + 58, lw, 52), "Битва", big, Ui.Gold, TextAnchor.MiddleCenter, 3.4f); Ui.Title(new Rect(s.x, s.y + 58 + big * .92f, lw, 52), "островов", big, BattleView.Hex(0xcfe9ff), TextAnchor.MiddleCenter, 3.4f); }
            else if (Seen(0, logo)) { { Ui.Title(new Rect(0, o + 34, Ui.W, 50), "Битва", 46, Ui.Gold, TextAnchor.MiddleCenter, 3.4f); Ui.Title(new Rect(0, o + 76, Ui.W, 50), "островов", 46, BattleView.Hex(0xcfe9ff), TextAnchor.MiddleCenter, 3.4f); } }
            float bw = (w - Gap) / 2; if (Ui.Button(new Rect(x, o + books, bw, 50), "Бойцы", Ui.Kind.Blue, 17, "book")) { codexList.Reset(); mode = Mode.Codex; } if (Ui.Button(new Rect(x + bw + Gap, o + books, bw, 50), "Награды", Ui.Kind.Gold, 17, "medal")) { medalList.Reset(); mode = Mode.Medals; }
            { string n = $"{medalsGot.Count}/{Medals.All.Length}"; float k = Ui.Wide(n, 11) + 16; Ui.Panel(new Rect(x + w - k + 4, o + books - 7, k, 21), Ui.Kind.Pit); Ui.Text(new Rect(x + w - k + 4, o + books - 7, k, 21), n, 11, Ui.White); }
            if (modes) Modes(new Rect(x, o + play, w, 84));
            int hot = NextLevel();
            foreach (var (i, head, top) in rows)
            {
                if (!Seen(top, th)) continue; if (head != null) { float hw = Ui.LineWide(head, 17); Ui.Panel(new Rect(mid - hw / 2 - 16, o + top + 1, hw + 32, 27), Ui.Kind.Pit); Ui.Line(new Rect(x, o + top + 1, w, 27), head, 17, Ui.White, TextAnchor.MiddleCenter); continue; }
                if (Tile(new Rect(x, o + top, w, th), i, i == hot)) { LoadLevel(i); ToPlacement(); }
            }
            // the wallet and the day's gift
            { string n = sparks.N.ToString(); float k = Ui.Wide(n, 16) + 74; if (Ui.Button(new Rect(s.x + 10, still + 8, k, 42), "", Ui.Kind.Dark)) { askBuy = null; shopList.Reset(); mode = Mode.Shop; } Ui.Icon(new Rect(s.x + 17, still + 15, 24, 24), "spark"); Ui.Text(new Rect(s.x + 44, still + 8, k - 70, 38), n, 16, Ui.White, TextAnchor.MiddleLeft); Ui.Icon(new Rect(s.x + 10 + k - 32, still + 14, 25, 25), "bag"); }
            if (Ui.Button(new Rect(s.x + 10, still + 58, 42, 42), "", Ui.Kind.Dark, 15, "gear", 27)) mode = Mode.Options;
            if (ads.GiftReady(Today)) { if (Ui.Button(new Rect(wide ? x - 96 - Gap : s.xMax - 96, still + 8, 86, 42), $"+{Ads.Gift}", Ui.Kind.Red, 16, "gift")) TakeGift(); }
            menuList.End();
        }

        /// <summary>The daily challenge, the rush and the battle of the races, side by side.</summary>
        void Modes(Rect r)
        {
            float w = (r.width - Gap * 2) / 3; string day = Daily.DayKey(DateTime.Now); var g = GameDataLoader.Daily.Gen(day); var rec = dailyRec.Of(day); int s = dailyRec.StreakOn(day); var run = rushRec.Run != null && rushRec.Run.Wave > 1 ? rushRec.Run : null; var cup = raceRec.Cup;
            bool Tile(int i, Ui.Kind k, string icon, string name, string sub) { var q = new Rect(r.x + i * (w + Gap), r.y, w, r.height); bool hit = Ui.Button(q, "", k); Ui.Icon(new Rect(q.center.x - 15, q.y + 6, 30, 30), icon); Ui.Title(new Rect(q.x + 2, q.y + 36, w - 4, 20), name, 13.5f, Ui.White); Ui.Line(new Rect(q.x + 2, q.y + 56, w - 4, 18), sub, 10.5f, Ui.White, TextAnchor.MiddleCenter, true); return hit; }
            string stars = rec != null && rec.Stars > 0 ? new string('★', rec.Stars) + new string('☆', 3 - rec.Stars) : s > 0 ? $"серия {s}" : g.Title;
            if (Tile(0, Ui.Kind.Gold, "sun", "День", stars)) { LoadDaily(); ToPlacement(); return; }
            if (Tile(1, Ui.Kind.Red, "flame", "Натиск", run != null ? $"волна {run.Wave}" : rushRec.Best > 0 ? $"рекорд {rushRec.Best}" : "волна за волной")) { LoadRush(); ToPlacement(); return; }
            if (Tile(2, Ui.Kind.Cyan, "crown", "Битва рас", cup != null ? $"турнир {cup.I + 1}/{cup.Order.Count}" : raceRec.Wins > 0 ? $"побед {raceRec.Wins}" : "раса на расу")) { OpenRacePick(); return; }
            if (run != null) // begin the rush anew: a second tap within 3 s
            {
                var q = new Rect(r.x + 2 * w + Gap - 27, r.y - 6, 32, 32); bool sure = Time.unscaledTime < rushNewAsk; if (Ui.Button(q, "", sure ? Ui.Kind.Green : Ui.Kind.Dark, 12, sure ? "check" : "again")) { if (sure) { rushRec.Run = null; SaveRush(); rushNewAsk = 0; LoadRush(); ToPlacement(); } else { rushNewAsk = Time.unscaledTime + 3; Toast("Начать натиск с первой волны? Нажми ещё раз"); } }
            }
        }

        bool Tile(Rect r, int i, bool hot)
        {
            var L = levels[i]; bool open = campaign.Open(i); bool hit = Ui.Button(r, "", !open ? Ui.Kind.Shut : hot ? Ui.Kind.Hot : Ui.Kind.Level) && open; float ty = r.y + 7;
            Ui.Panel(new Rect(r.x + 11, r.y + 13, 46, 48), open ? Ui.Kind.Slot : Ui.Kind.Grey); if (!open) Ui.Icon(new Rect(r.x + 20, r.y + 21, 28, 28), "lock"); else if (L.IsSandbox) Ui.Icon(new Rect(r.x + 19, r.y + 20, 30, 30), "map"); else Ui.Title(new Rect(r.x + 11, r.y + 13, 46, 44), (i + 1).ToString(), 19, Ui.White);
            float side = L.IsSandbox || !open ? 12 : 92; Ui.Title(new Rect(r.x + 68, ty, r.width - 68 - side, 26), L.Name, L.Name.Length > 17 ? 14 : 16.5f, open ? Ui.White : Ui.Pale, TextAnchor.MiddleLeft);
            if (!open) { Ui.Text(new Rect(r.x + 68, r.y + 34, r.width - 80, 24), "Пройди предыдущий уровень", 12.5f, Ui.Pale, TextAnchor.MiddleLeft, true); return false; } if (L.IsSandbox) { Ui.Text(new Rect(r.x + 68, r.y + 33, r.width - 80, 32), "Любые бойцы, любое поле, обе стороны твои", 12.5f, Ui.Pale, TextAnchor.UpperLeft, true, true); return hit; }
            var who = FoesOf(i); float fx = r.x + 66, step = 31; int most = (int)((r.width - 66 - side) / step); for (int k = 0; k < who.Count && k < most; k++) { Ui.Panel(new Rect(fx + k * step, r.y + 36, 28, 28), Ui.Kind.Pit); Ui.Face(new Rect(fx + k * step + 1, r.y + 37, 26, 26), who[k], Red); }
            Ui.Stars(new Rect(r.xMax - 88, r.y + 12, 78, 26), campaign.Stars(i)); Ui.Line(new Rect(r.xMax - 92, r.y + 42, 80, 22), $"¤ {L.Budget}", 14, Ui.White, TextAnchor.MiddleRight); return hit;
        }

        /* ---- placing the army ---- */

        void PlaceGUI()
        {
            var s = Ui.Safe; var data = GameDataLoader.Data; int spent = army.Spent; bool wide = Ui.W > Ui.H; float top = s.y + 8, left = s.x + 10, right = s.xMax - 10;
            // along the top: back, the level, the gold (in the sandbox: whose side, and the field)
            if (Ui.Button(new Rect(left, top, 46, 46), "", Ui.Kind.Blue, 15, "back")) { ToMenu(); return; }
            float under = top + 52; if (level.IsSandbox)
            {
                float k = (right - left - 46 - Gap * 2) / 2; if (Ui.Button(new Rect(left + 46 + Gap, top, k, 46), Battle.Map.Name, Ui.Kind.Dark, Battle.Map.Name.Length > 12 ? 11.5f : 14, "map", 24)) NextField();
                if (Ui.Button(new Rect(right - k, top, k, 46), editTeam == 0 ? "Синие" : "Красные", editTeam == 0 ? Ui.Kind.Blue : Ui.Kind.Red, 15, "swap")) { editTeam = 1 - editTeam; ShowZone(); }
            }
            else
            {
                string gold = $"¤ {level.Budget - spent}"; float gw = Ui.LineWide($"¤ {level.Budget}", 17) + 26; var n = new Rect(left + 46 + Gap, top, right - left - 46 - Gap * 2 - gw, 46); bool told = !string.IsNullOrEmpty(level.BanNote ?? level.Hint); // a touch on the name tells again what the level is about
                if (told ? Ui.Button(n, "", Ui.Kind.Dark) : false) { if (brief && toastFor > .25f) toastFor = .25f; else Brief(); } if (!told) Ui.Panel(n, Ui.Kind.Dark);
                float ns = level.Name.Length > 18 ? 13 : 16, room = n.width - (told ? 50 : 20); if (!wide) while (ns > 11 && Ui.Wide(level.Name, ns) > room - 12) ns -= .5f; Ui.Text(new Rect(n.x + 12, n.y, room, 42), level.Name, ns, Ui.White, TextAnchor.MiddleLeft);
                if (told) { var ask = new Rect(n.xMax - 36, n.y + 8, 26, 26); Ui.Panel(ask, Ui.Kind.Blue); Ui.Text(new Rect(ask.x, ask.y - 2, 26, 26), "?", 15, Ui.White); }
                 if (wide) { float nw = Ui.Wide(level.Name, level.Name.Length > 18 ? 13 : 16) + 34; Foes(new Rect(n.x + nw, n.y + 8, n.width - nw - (told ? 44 : 12), 26), !rushOn && !raceOn, Ui.White); }
                Ui.Panel(new Rect(right - gw, top, gw, 46), Ui.Kind.Dark); Ui.Line(new Rect(right - gw, top, gw, 42), gold, 17, level.Budget - spent < Cheapest() ? BattleView.Hex(0xffb0a8) : Ui.White, TextAnchor.MiddleCenter);
                if (rushOn) { string line = rushWave.Title + (rushWave.Boost > 1 ? $" · закалка ❤×{rushWave.Boost:0.##}" : ""), gifts = Rush.BoonLine(rushRec.Run.Boons); if (gifts != "") line += " · " + Ui.Plain(gifts); float lw = Mathf.Min(right - left, Ui.LineWide(line, 12, true) + 24); Ui.Panel(new Rect(left, under, lw, 26), Ui.Kind.Pit); Ui.Line(new Rect(left + 12, under, lw - 16, 26), line, 12, Ui.White, TextAnchor.MiddleLeft, true); under += 30; if (rushRec.Run.Offer != null) { GiftGUI(); return; } } // the wave's gift comes first
            }

            // along the foot: the tools and the way into battle, over them the cards
            const float cw = 64, ch = 88; float go = wide ? 140 : Mathf.Min(170, right - left - 4 * 52 - 4), y = wide ? s.yMax - ch - 8 : s.yMax - 58, tx = wide ? right - go - 104 : left; int tools = 0; // on a wide screen all of it stands in one row
            bool Tool(string icon, bool on) { int i = tools++; return Ui.Button(wide ? new Rect(tx + i % 2 * 48, y + i / 2 * 45, 45, 42) : new Rect(tx + i * 52, y, 46, 50), "", on ? Ui.Kind.CardOn : Ui.Kind.Card, 15, icon, wide ? 24 : 27); }
            if (Tool("erase", erase)) { erase = !erase; Toast(erase ? "Ластик: проведи по бойцам, чтобы убрать их" : "Снова расставляем"); } if (Tool("flag", !erase && holds[editTeam].Contains(selected))) { erase = false; if (!holds[editTeam].Remove(selected)) holds[editTeam].Add(selected); Toast($"{data.Unit(selected).Name}: {(holds[editTeam].Contains(selected) ? "стоять на месте, пока враг не подойдёт" : "сразу в атаку")}"); } // the order for every fighter of the chosen card
            if (Tool("undo", false)) Undo(); if (Tool("bin", false)) { army.Units.RemoveAll(u => u.Team == editTeam); undo.Clear(); }
            goAt = new Rect(right - go, wide ? y + 12 : y - 2, go, wide ? 62 : 54); if (Ui.Button(goAt, "В бой!", Ui.Kind.Green, 21, "swords", 28)) { StartBattle(); return; }
            float cy = wide ? y : y - ch - 12, step = cw + 6, reach = wide ? tx - 8 : Ui.W; var deck = Deck();
            if (left + deck.Count * step > reach) { float row = reach - left, part = .45f, n = Mathf.Round(row / step - part) + part; step = row / n; if (step < cw + 3) step = row / (n - 1); } // the last one in sight is cut in half: there are more behind it
            cardList.Begin(new Rect(0, cy - 8, reach, ch + 14), left + deck.Count * step + 6 + (wide ? 0 : Ui.W - right), true);
            for (int i = 0; i < deck.Count; i++) { float cx = left + i * step - cardList.At; if (cx > reach || cx + cw < 0) continue; if (deck[i] == FirstCard) cardAt = new Rect(cx, cy, cw, ch); if (Card(new Rect(cx, 8, cw, ch), deck[i])) { selected = deck[i]; erase = false; asked = null; if (wide) folded = false; coach.Card(selected == FirstCard); } } cardList.End(); float high = cy - 8;
            if (level.IsSandbox) // the peoples, to leaf through the cards faster
            {
                high -= 46; var races = data.Races; float at = 0; int now = data.Races.ToList().FindIndex(r => r.Id == data.Unit(deck[Mathf.Clamp((int)((cardList.At + step * .6f) / step), 0, deck.Count - 1)]).Race); raceTabs.Begin(new Rect(0, high, Ui.W, 44), left * 2 + races.Count * 44, true);
                for (int i = 0; i < races.Count; i++) { float cx = left + i * 44 - raceTabs.At; if (cx < Ui.W && cx > -44) { if (Ui.Button(new Rect(cx, 3, 40, 40), "", i == now ? Ui.Kind.CardOn : Ui.Kind.Card)) { cardList.Go(at * step); Toast(races[i].Name); } Ui.Face(new Rect(cx + 4, 5, 32, 32), FaceOf(races[i].Id), editTeam == 0 ? Blue : Red); } at += data.FightersOf(races[i].Id).Count(); } raceTabs.End();
            }
            var note = Notes(wide ? new Rect(left, under, folded ? 230 : 300, 0) : new Rect(left, high - 4, right - left, 0), wide); if (!wide) high = note.y - 4;
            cardsAt = high / Ui.H; fieldAt = Rect.MinMaxRect(wide ? note.xMax : 0, under, Ui.W, high);

            // a touch on the field between them places fighters (or takes them away); one on an enemy asks about him
            var e = Event.current; var p = Ui.At; bool field = p.y > under && p.y < high && !note.Contains(p); if (brief && toastFor > .25f && e.type == EventType.MouseDown && (field || briefAt.Contains(p))) { toastFor = .25f; if (briefAt.Contains(p)) { e.Use(); return; } } // it has been read
            if (!field) { marker.Lift(); if (e.type == EventType.MouseUp) { if (stroke != null) coach.Lift(); EndPaint(); } return; }
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag || e.type == EventType.MouseMove) && Ground(e.mousePosition, out var g))
            {
                if (e.type == EventType.MouseDown && !level.IsSandbox && !army.InZone(0, g.x, g.y)) { var foe = army.Units.Where(u => u.Team == 1 && Sq(u, g) < 2.2).OrderBy(u => Sq(u, g)).Take(1).ToList(); if (foe.Count > 0) { asked = foe[0].Type; folded = false; e.Use(); return; } }
                ShowGhost(g); if (e.type == EventType.MouseDown) { PaintAt(g, true); e.Use(); } else if (e.type == EventType.MouseDrag && stroke != null) { PaintAt(g, false); e.Use(); }
            }
            if (e.type == EventType.MouseUp) { coach.Lift(); EndPaint(); marker.Lift(); }
        }
        static double Sq(Placement u, Vector2 g) => (u.X - g.x) * (u.X - g.x) + (u.Z - .5 - g.y) * (u.Z - .5 - g.y);
        int cheap; string[] cheapOf; int Cheapest() { if (cheapOf != cards) { cheapOf = cards; cheap = cards.Min(k => GameDataLoader.Data.Unit(k).Cost); } return cheap; }

        string[] deckOf; List<string> deck;
        /// <summary>The cards in the order they lie: in the sandbox people by people.</summary>
        List<string> Deck()
        {
            if (deckOf == cards) return deck; deckOf = cards; if (!level.IsSandbox) return deck = cards.ToList(); var d = GameDataLoader.Data; var at = d.Races.Select((r, i) => (r.Id, i)).ToDictionary(q => q.Id, q => q.i); return deck = cards.OrderBy(k => at[d.Unit(k).Race]).ToList();
        }

        bool Card(Rect r, string id)
        {
            var d = GameDataLoader.Data.Unit(id); bool on = !erase && selected == id, poor = !level.IsSandbox && d.Cost > level.Budget - army.Spent; if (on) r.y -= 5; bool hit = Ui.Button(r, "", on ? Ui.Kind.CardOn : Ui.Kind.Card); Ui.Face(new Rect(r.x + 3, r.y + 3, r.width - 6, r.width - 6), id, editTeam == 0 ? Blue : Red, poor && !on ? .45f : 1);
            Ui.Line(new Rect(r.x, r.yMax - 28, r.width, 20), $"¤ {d.Cost}", 13.5f, poor ? BattleView.Hex(0xc23b3b) : Ui.Navy, TextAnchor.MiddleCenter); if (holds[editTeam].Contains(id)) Ui.Icon(new Rect(r.xMax - 22, r.y + 2, 20, 20), "flag"); return hit;
        }

        /// <summary>Over the cards: who the chosen fighter is (or the enemy asked about), whom one meets, and what the stars ask for. r: where its foot stands (wide: its top).</summary>
        Rect Notes(Rect r, bool wide)
        {
            var data = GameDataLoader.Data; bool foe = asked != null; string id = asked ?? selected; var d = data.Unit(id); var cx = GameDataLoader.Codex.Of(id); float w = r.width; string text = foe ? "Боится" : d.Desc; bool stars = !level.IsSandbox && !rushOn && !raceOn;
            float th = folded ? 0 : foe ? 34 : Mathf.Min(38, Ui.Tall(text, 12, w - 66)), h = folded ? 40 : 34 + th + (level.IsSandbox || wide ? 10 : 36); r = new Rect(r.x, wide ? r.y : r.y - h, w, h); if (Ui.Button(r, "", Ui.Kind.Cream)) { if (foe) asked = null; else folded = !folded; }
            float f = folded ? 32 : 46; Ui.Face(new Rect(r.x + 5, r.y + 3, f, f), id, foe || editTeam == 1 ? Red : Blue); float x = r.x + f + 10; string name = d.Name; Ui.Text(new Rect(x, r.y + 5, 200, 22), name, 14.5f, foe ? BattleView.Hex(0xb03030) : Ui.Navy, TextAnchor.MiddleLeft); float nw = Ui.Wide(name, 14.5f) + 8; if (cx != null) Ui.Line(new Rect(x + nw, r.y + 5, w - nw - f - 20, 22), Short(cx.Numbers, w - nw - f - 24), 11.5f, Ui.Soft, TextAnchor.MiddleLeft, true); if (folded) return r;
            if (foe) { Ui.Text(new Rect(x, r.y + 30, 60, 26), "Боится", 12, Ui.Soft, TextAnchor.MiddleLeft, true); Faces(new Rect(x + 50, r.y + 29, w - f - 74, 29), cx?.Fears, Blue); } else Ui.Text(new Rect(x, r.y + 28, w - f - 20, th), text, 12, Ui.Soft, TextAnchor.UpperLeft, true, true);
            if (level.IsSandbox) return r; if (!wide) Foes(new Rect(r.x + 10, r.yMax - 37, w - 20, 26), stars, Ui.Navy); return r;
        }
        /// <summary>Whom one meets here and how many, and what the stars ask for.</summary>
        void Foes(Rect r, bool stars, Color ink)
        {
            var who = army.Units.Where(u => u.Team == 1).GroupBy(u => u.Type).OrderByDescending(g => g.Count()).ToList(); float room = stars ? r.width - 138 : r.width; int shown = Mathf.Min(who.Count, (int)(room / 54));
            for (int i = 0; i < shown; i++) { var q = new Rect(r.x + i * 54, r.y, 26, 26); Ui.Face(q, who[i].Key, Red); Ui.Text(new Rect(q.x + 27, r.y, 28, 26), $"×{who[i].Count()}", 11.5f, ink, TextAnchor.MiddleLeft); if (Ui.Tap(new Rect(q.x, r.y, 52, 28))) { asked = who[i].Key; folded = false; } }
            if (stars) { int sp = army.Spent; bool three = sp <= level.Stars[1], two = sp <= level.Stars[0]; Ui.Stars(new Rect(r.xMax - 138, r.y + 3, 56, 18), three ? 3 : two ? 2 : 1); Ui.Line(new Rect(r.xMax - 76, r.y, 78, 26), $"до ¤ {(three || !two ? level.Stars[three ? 1 : 0] : level.Stars[1])}", 11.5f, ink, TextAnchor.MiddleLeft); }
        }
        /// <summary>The first parts of a stat line that fit.</summary>
        static string Short(string s, float w) { while (Ui.LineWide(s, 11.5f, true) > w && s.LastIndexOf(" · ", StringComparison.Ordinal) is int i && i > 0) s = s.Substring(0, i); return s; }
        /// <summary>A row of portraits, as many as fit, then how many more there are.</summary>
        static void Faces(Rect r, string[] ids, ArmyColours army)
        {
            if (ids == null || ids.Length == 0) { Ui.Text(r, "никого", 12, Ui.Soft, TextAnchor.MiddleLeft, true); return; } float step = r.height + 2; int fit = (int)(r.width / step), n = ids.Length <= fit ? ids.Length : fit - 1; for (int i = 0; i < n; i++) Ui.Face(new Rect(r.x + i * step, r.y, r.height, r.height), ids[i], army); if (ids.Length > n) Ui.Text(new Rect(r.x + n * step, r.y, step + 6, r.height), $"+{ids.Length - n}", 11.5f, Ui.Soft, TextAnchor.MiddleLeft);
        }

        /// <summary>The rush's gift before a wave: one of three, for the rest of the run.</summary>
        void GiftGUI()
        {
            var run = rushRec.Run; Ui.Shade(); float w = Mathf.Min(Ui.Safe.width - 28, 380); var high = run.Offer.Select(k => Mathf.Max(66, Ui.Tall(Rush.BoonDesc(k, run.Wave), 12, w - 108) + 44)).ToList(); float h = 84 + high.Sum(q => q + 8), at = 0, x = Ui.Safe.center.x - w / 2, y = Ui.Safe.center.y - h / 2; Ui.Panel(new Rect(x, y, w, h), Ui.Kind.Cream); Ribbon(new Rect(x + 24, y - 20, w - 48, 44), $"Волна {run.Wave}: выбери дар", Ui.Kind.Red);
            Ui.Text(new Rect(x + 16, y + 30, w - 32, 38), "Усиления действуют до конца натиска и складываются", 12.5f, Ui.Soft, TextAnchor.MiddleCenter, true, true);
            for (int i = 0; i < run.Offer.Count; i++)
            {
                var k = run.Offer[i]; var B = Rush.BoonOf(k); int had = run.Boons.TryGetValue(k, out var c) ? c : 0; var r = new Rect(x + 12, y + 70 + at, w - 24, high[i]); at += high[i] + 8; bool hit = Ui.Button(r, "", Ui.Kind.Card); Ui.Panel(new Rect(r.x + 10, r.y + 8, 48, 48), Ui.Kind.Pit); if (B.Types != null) Ui.Face(new Rect(r.x + 12, r.y + 10, 44, 44), B.Types[0], Blue); else Ui.Icon(new Rect(r.x + 18, r.y + 16, 32, 32), k == "gold" ? "coin" : "medal");
                Ui.Text(new Rect(r.x + 66, r.y + 6, r.width - 76, 22), B.Name + (had > 0 ? $"  ×{had}" : ""), 15, Ui.Navy, TextAnchor.MiddleLeft); Ui.Text(new Rect(r.x + 66, r.y + 28, r.width - 80, high[i] - 30), Rush.BoonDesc(k, run.Wave), 12, Ui.Soft, TextAnchor.UpperLeft, true, true);
                if (hit) { string desc = Rush.BoonDesc(k, run.Wave).TrimEnd('.'); Rush.Pick(run, k); SaveRush(); sounds.Play("chime"); LoadRush(); ToPlacement(); Toast($"{B.Name}: {desc}"); return; } // the wave again: new gold, new veterans
            }
        }
        /// <summary>A title on a plate wider than the window it heads.</summary>
        static void Ribbon(Rect r, string text, Ui.Kind k) { Ui.Panel(r, k); Ui.Title(new Rect(r.x + 8, r.y, r.width - 16, r.height - 4), text, Mathf.Min(24, (r.width - 24) / Mathf.Max(1, Ui.Wide(text, 24)) * 24), Ui.White); }

        /* ---- the battle ---- */

        /// <summary>The first time the result is shown: stars, records, medals and pay.</summary>
        void Settle(bool won, int stars)
        {
            recorded = true; dailyLine = null; medalLine = null; medalsNew.Clear();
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
                if (pay > 0) { sparkLine = $"✦ +{pay} {Sparks.Word(pay)}, всего {sparks.N}"; lastPay = won ? pay : 0; }
            }
            if (won || (level.IsSandbox && verdict >= 0)) { sounds.Play("win"); Buzz.Won(); } else { sounds.Play("lose"); Buzz.Lost(); } if (medalLine != null || lastPay > 0 && camp && stars > st0) chimeAt = Time.unscaledTime + 1.1f;
        }

        void ResultGUI()
        {
            bool won = verdict == 0; int stars = level.StarsFor(won, army.Spent); if (!recorded) { shownFor = 0; Settle(won, stars); } if (Event.current.type == EventType.Repaint) shownFor += Time.unscaledDeltaTime; if (sumOpen) { SummaryGUI(); return; }
            string text = level.IsSandbox ? (won ? "Победа синих!" : verdict == 1 ? "Победа красных!" : "Ничья") : won ? "Победа!" : verdict == 1 ? "Поражение" : "Ничья"; if (rushOn) text = won ? $"Волна {battleWave} отбита!" : $"Пройдено волн: {battleWave - 1}";
            var lines = new List<string>(); if (rushOn) { lines.AddRange(rushLines ?? new List<string>()); if (!won && rushRec.Best > 0) lines.Add($"Рекорд: {rushRec.Best}"); } else if (!level.IsSandbox && (won || !raceOn)) lines.Add(won ? $"Потрачено ¤ {army.Spent}" : "Попробуй другую расстановку"); if (dailyLine != null) lines.AddRange(dailyLine.Split('\n')); if (medalLine != null) lines.Insert(0, medalLine); if (sparkLine != null) lines.AddRange(sparkLine.Split('\n'));
            // the way on: its words and what it does
            string next = null; Action then = null; if (rushOn) { next = won ? "Следующая волна" : "Новый натиск"; then = () => { LoadRush(); ToPlacement(); }; } // the run already moved on (or ended)
            else if (raceOn) { var c = raceRec.Cup; bool stage = won && raceRec.Fight.Cup && c != null && c.Me == raceRec.Fight.Me; next = stage ? $"Этап {c.I + 1}" : "Новая битва"; then = () => { if (stage) { raceRec.Fight = RaceWar.CupFight(c); SaveRace(); LoadRace(); ToPlacement(); } else OpenRacePick(); }; }
            else if (won && !level.IsSandbox && dailyDay == null && levelIdx + 1 < levels.Length) { next = "Дальше"; then = () => { LoadLevel(levelIdx + 1); ToPlacement(); }; }
            bool showStars = !rushOn && !level.IsSandbox, two = Ui.H < 480; float all = two ? Mathf.Clamp(Ui.Safe.width * .57f, 440, 540) : Mathf.Min(Ui.Safe.width - 28, 350), w = two ? all / 2 : all, lw = w - 36; // on a low screen what to press stands beside what was won
            bool Icons(string l) => l.IndexOfAny(new[] { '★', '✦', '¤', '❤' }) >= 0 && Ui.LineWide(l, 14) <= w - 24; var high = lines.Select(l => Icons(l) ? 24 : Ui.Tall(l, 13.5f, lw) + 5).ToList(); bool more = lastPay > 0 && !lastPaid;
            float coin = medalsNew.Count == 0 ? 0 : Mathf.Min(60, lw / medalsNew.Count); float told = (showStars ? 74 : 0) + coin + high.Sum(), press = (more ? 52 : 0) + 58 + (next == null || rushOn ? 50 : 100), h = 40 + (two ? Mathf.Max(told, press) : told + 12 + press) + 12, x = Ui.W > Ui.H ? Ui.Safe.xMax - all - 16 : Ui.Safe.center.x - all / 2, y = (Ui.H > Ui.W ? Ui.Safe.y + Mathf.Min(140, 100 + (Ui.H - h) * .06f) : Mathf.Max(Ui.Safe.y + 90, Ui.Safe.center.y - h / 2)) + (1 - Mathf.Clamp01(shownFor * 5)) * 30; resultTo = (y + h) / Ui.H; resultX = Ui.W > Ui.H ? (Ui.Safe.x + x) * .5f / Ui.W : .5f; float edge = two ? 14 : 24; Ui.Panel(new Rect(x, y, all, h), Ui.Kind.Cream); Ribbon(new Rect(x - 6, y - 26, all + 12, 54), text, won ? Ui.Kind.Green : level.IsSandbox ? Ui.Kind.Blue : Ui.Kind.Red); float at = y + 40;
            if (showStars) { for (int i = 0; i < 3; i++) { float k = Mathf.Clamp01(shownFor * 3.2f - .6f - i * .7f), size = (i == 1 ? 72 : 58) * (i < stars ? .4f + .6f * Mathf.Sin(k * Mathf.PI * .62f) / Mathf.Sin(Mathf.PI * .62f) : 1); float cx = x + w / 2 + (i - 1) * 70, cy = at + (i == 1 ? 28 : 36); if (i >= stars || k < .15f) Ui.Icon(new Rect(cx - (i == 1 ? 36 : 29), cy - (i == 1 ? 36 : 29), i == 1 ? 72 : 58, i == 1 ? 72 : 58), "nostar", .5f); if (i < stars && k > 0) Ui.Icon(new Rect(cx - size / 2, cy - size / 2, size, size), "star"); } at += 74; }
            for (int i = 0; i < medalsNew.Count; i++) { float k = Mathf.Clamp01(shownFor * 3.2f - 2.6f - i * .5f), size = coin * (1.5f - .5f * k); if (k > 0) Ui.Award(new Rect(x + w / 2 + (i + .5f - medalsNew.Count / 2f) * coin - size / 2, at + coin / 2 - size / 2, size, size), medalsNew[i], true, Blue); } at += coin;
            for (int i = 0; i < lines.Count; i++) { if (Icons(lines[i])) Ui.Line(new Rect(x + 12, at, w - 24, high[i]), lines[i], 14, Ui.Navy, TextAnchor.MiddleCenter); else Ui.Text(new Rect(x + 18, at, lw, high[i]), lines[i], 13.5f, Ui.Soft, TextAnchor.MiddleCenter, true, true); at += high[i]; } at += 12; if (two) { x += w - 6; at = y + 40 + Mathf.Max(0, (told - press) / 2); }
            if (more) { if (Ui.Button(new Rect(x + 40, at, w - 80, 44), $"Ещё +{lastPay} за ролик", Ui.Kind.Violet, 14, "film")) Rewarded(() => { sounds.Play("chime"); lastPaid = true; sparks.Add(lastPay); SaveShop(); sparkLine = $"✦ +{lastPay * 2} {Sparks.Word(lastPay * 2)}, всего {sparks.N}"; Toast($"Спасибо! +{lastPay} {Sparks.Word(lastPay)}"); }); at += 52; }
            string again = won ? "К расстановке" : "Ещё раз"; bool one = next == null; if (one) { next = again; then = ToPlacement; } if (Ui.Button(new Rect(x + edge, at, w - edge * 2, 52), next, Ui.Kind.Green, 19, one ? "again" : "next")) { Leave(then); return; } at += 58;
            var small = new List<(string, string, Action)>(); if (!one && !rushOn) small.Add((again, "again", () => Leave(ToPlacement))); small.Add(("Меню", null, () => Leave(ToMenu))); small.Add(("Сводка", "list", () => { sumList.Reset(); sumOpen = true; })); small.Add(("Повтор", "film", Again));
            int per = small.Count == 4 ? 2 : 3; float bw = (w - edge * 2 - Gap * (per - 1)) / per; for (int i = 0; i < small.Count; i++) if (Ui.Button(new Rect(x + edge + i % per * (bw + Gap), at + i / per * 50, bw, 44), small[i].Item1, Ui.Kind.Blue, 13, bw > 130 ? small[i].Item2 : null)) { small[i].Item3(); return; }
        }
        float shownFor, resultTo = 1, resultX = .5f; // how far down the screen the window reaches: the camera shows the winners below it
    }
}
