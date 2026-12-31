using System;
using System.Collections.Generic;
using System.Linq;
using BattleSim.Core;
using UnityEngine;

namespace BattleSim
{
    /// <summary>The screens one reads: the fighters' book, the medals, the battle's summary; and the shop, the choice of races and the stand-ins for videos and payments.</summary>
    public sealed partial class BattleView
    {
        readonly Swipe medalList = new Swipe(), codexList = new Swipe(), codexTabs = new Swipe(), shopList = new Swipe(), raceList = new Swipe(), sumList = new Swipe();
        static string Num(double v) => v.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '\u00a0');
        static string Dotted(string day) => string.Join(".", day.Split('-').Reverse());
        static bool Shows(Rect view, float y, float h) => y + h > view.y && y < view.yMax;

        /* ---- the fighters' book ---- */

        readonly Dictionary<string, float> codexTall = new Dictionary<string, float>(); float codexFor; string codexTitle;
        /// <summary>Every fighter by race: his portrait, stats and skills, whom he beats and fears, a tip, and when the campaign brings him.</summary>
        void CodexGUI()
        {
            var data = GameDataLoader.Data; var cx = GameDataLoader.Codex; bool wide = Ui.W > Ui.H; Page("Бойцы", 560, true, out bool back, out float x, out float w, out float over); if (back) { mode = Mode.Menu; return; } float left = wide ? x - 6 : 0, tw = w - 114; if (codexFor != w) { codexTall.Clear(); codexFor = w; }
            float High(UnitDef d) { if (codexTall.TryGetValue(d.Id, out var h)) return h; var e = cx.Of(d.Id); float body = 58 + Ui.Tall(d.Desc, 12.5f, tw) + (string.IsNullOrEmpty(e?.Skill) ? 0 : Ui.Tall(e.Skill, 12, tw) + 4), foot = e == null ? 0 : 76 + Ui.Tall(e.Tip, 12, w - 32); return codexTall[d.Id] = Mathf.Max(body, 92) + foot + 14; }
            if (Showing) { float bx = stageX * Ui.W, by = wide ? Ui.Safe.yMax - 58 : over - 48; Ui.Panel(new Rect(bx - 62, by, 124, 42), Ui.Kind.Pit); Ui.Face(new Rect(bx - 56, by + 3, 36, 36), showOf, Blue); Ui.Icon(new Rect(bx - 12, by + 9, 24, 24), "swords"); Ui.Face(new Rect(bx + 20, by + 3, 36, 36), showFoe, Red); } // who meets whom
            var races = data.Races; var tops = new float[races.Count]; float y = 0; for (int i = 0; i < races.Count; i++) { tops[i] = y; y += 42; foreach (var d in data.FightersOf(races[i].Id)) y += High(d) + Gap; y += 6; }
            int now = 0; while (now + 1 < races.Count && tops[now + 1] <= codexList.At + 60) now++;
            codexTabs.Begin(new Rect(left, over, Ui.W - left, 44), 20 + races.Count * 44, true); for (int i = 0; i < races.Count; i++) { float tx = 8 + i * 44 - codexTabs.At; if (tx > Ui.W || tx < -44) continue; if (Ui.Button(new Rect(tx, 3, 40, 40), "", i == now ? Ui.Kind.CardOn : Ui.Kind.Card)) codexList.Go(tops[i]); Ui.Face(new Rect(tx + 4, 5, 32, 32), FaceOf(races[i].Id), Blue); } codexTabs.End();
            if (codexTitle != races[now].Id) { codexTitle = races[now].Id; codexTabs.Go(now * 44 - (Ui.W - left) / 2 + 30); }

            if (reachFor != campaign.Total) { reachFor = campaign.Total; int reach = 0; for (int i = 0; i < levels.Length; i++) if (!levels[i].IsSandbox && campaign.Open(i)) reach = i; have = new HashSet<string>(Level.Cards(levels, reach, data)); }
            var view = new Rect(left, over + 50, Ui.W - left, Ui.H - over - 50); float mid = x - left + w / 2, read = codexList.At + view.height * Mathf.Lerp(.15f, .85f, codexList.At / Mathf.Max(1, y + 20 - view.height)); codexList.Begin(view, y + 20, false); var seen = new Rect(0, codexList.At, 1, view.height); y = 0;
            for (int i = 0; i < races.Count; i++)
            {
                if (Shows(seen, y, 42)) { string n = races[i].Name; float hw = Ui.Wide(n, 18) + 40; Ui.Panel(new Rect(mid - hw / 2, y - codexList.At + 4, hw, 34), Ui.Kind.Blue); Ui.Title(new Rect(mid - hw / 2, y - codexList.At + 4, hw, 30), n, 18, Ui.White); } y += 42;
                foreach (var d in data.FightersOf(races[i].Id))
                {
                    float h = High(d); if (Shows(seen, y, h)) Entry(new Rect(x - left, y - codexList.At, w, h), d, cx.Of(d.Id), tw); if (read >= y - 48 && read < y + h + Gap) Show(d.Id); y += h + Gap;
                }
                y += 6;
            }
            codexList.End();
        }
        int reachFor = -1; HashSet<string> have;

        void Entry(Rect r, UnitDef d, Codex.Entry e, float tw)
        {
            Ui.Panel(r, Ui.Kind.Cream); bool got = have.Contains(d.Id); int at = got ? -1 : Codex.FirstLevel(levels, d.Id); Ui.Panel(new Rect(r.x + 8, r.y + 8, 80, 80), d.Id == showNext ? Ui.Kind.Hot : Ui.Kind.Pit); Ui.Face(new Rect(r.x + 9, r.y + 9, 78, 78), d.Id, Blue); if (!got && at >= 0) Ui.Icon(new Rect(r.x + 64, r.y + 64, 26, 26), "lock");
            float x = r.x + 98; Ui.Text(new Rect(x, r.y + 7, r.width - 170, 24), d.Name, d.Name.Length > 17 ? 14 : 17, Ui.Navy, TextAnchor.MiddleLeft); Ui.Line(new Rect(r.xMax - 80, r.y + 7, 70, 24), $"¤ {d.Cost}", 15, Ui.Navy, TextAnchor.MiddleRight);
            Ui.Line(new Rect(x, r.y + 31, tw, 20), Short(e?.Numbers ?? "", tw), 11.5f, Ui.Navy, TextAnchor.MiddleLeft, true); Ui.Text(new Rect(x, r.y + 52, tw, Ui.Tall(d.Desc, 12.5f, tw) + 6), d.Desc, 12.5f, Ui.Soft, TextAnchor.UpperLeft, true, true); if (e == null) return;
            float dh = 58 + Ui.Tall(d.Desc, 12.5f, tw); if (e.Skill != "") { float sh = Ui.Tall(e.Skill, 12, tw); Ui.Text(new Rect(x, r.y + dh - 2, tw, sh + 6), e.Skill, 12, Ui.Navy, TextAnchor.UpperLeft, true, true); dh += sh + 4; }
            float y = r.y + Mathf.Max(dh, 92) + 2; foreach (var (t, ids, c, army) in new[] { ("Бьёт", e.Beats, 0x2f9e44, Red), ("Боится", e.Fears, 0xc23b3b, Red) }) { Ui.Text(new Rect(r.x + 14, y, 60, 32), t, 12.5f, Hex(c), TextAnchor.MiddleLeft); Faces(new Rect(r.x + 70, y, r.width - 84, 32), ids, army); y += 35; }
            Ui.Text(new Rect(r.x + 16, y + 2, r.width - 32, Ui.Tall(e.Tip, 12, r.width - 32) + 6), e.Tip, 12, Ui.Soft, TextAnchor.UpperLeft, true, true); if (at >= 0) Ui.Text(new Rect(r.x + 8, r.y + 86, 80, 16), $"уровень {at + 1}", 10.5f, Ui.Soft, TextAnchor.MiddleCenter, true);
        }

        /* ---- the medals ---- */

        /// <summary>The chronicle on top, then every medal, won or not.</summary>
        void MedalsGUI()
        {
            var data = GameDataLoader.Data; Page("Награды", 560, false, out bool back, out float x, out float w, out float top); if (back) { mode = Mode.Menu; return; } const float row = 78;
            float ch = chron.Battles == 0 ? 92 : 176; var view = new Rect(0, top, Ui.W, Ui.H - top); medalList.Begin(view, ch + 44 + Medals.All.Length * row + 20, false); float y = -medalList.At;
            var c = new Rect(x, y, w, ch - Gap); Ui.Panel(c, Ui.Kind.Cream); if (chron.Battles == 0) { Ui.Text(new Rect(x + 14, y + 6, w - 28, 24), "Летопись", 16, Ui.Navy, TextAnchor.MiddleLeft); Ui.Text(new Rect(x + 14, y + 32, w - 28, 46), "Здесь появятся твои итоги: бои, победы, побеждённые враги и любимые бойцы.", 12.5f, Ui.Soft, TextAnchor.UpperLeft, true, true); }
            else
            {
                int b = chron.Battles, v = chron.Wins, mins = (int)Math.Round(chron.Seconds / 60); string time = chron.Seconds < 60 ? $"{chron.Seconds:0} с" : mins < 60 ? $"{mins} мин" : $"{mins / 60} ч {mins % 60} мин";
                Ui.Text(new Rect(x + 14, y + 6, w - 28, 24), "Летопись" + (chron.Since.Length == 10 ? $" с {Dotted(chron.Since)}" : ""), 16, Ui.Navy, TextAnchor.MiddleLeft); var cells = new[] { (b.ToString(), Chronicle.Plural(b, "бой", "боя", "боёв")), (v.ToString(), Chronicle.Plural(v, "победа", "победы", "побед")), (Num(chron.Kills), "врагов"), (chron.Sea.ToString(), "в море"), (time, "в бою"), (rushRec.Best > 0 ? rushRec.Best.ToString() : "—", "волн натиска") };
                float cw = (w - 28) / 3; for (int i = 0; i < 6; i++) { float qx = x + 14 + i % 3 * cw, qy = y + 32 + i / 3 * 44; Ui.Text(new Rect(qx, qy, cw, 24), cells[i].Item1, 17, Ui.Navy); Ui.Text(new Rect(qx, qy + 22, cw, 16), cells[i].Item2, 11.5f, Ui.Soft, TextAnchor.MiddleCenter, true); }
                var fav = chron.Favourite; var hard = chron.Hardest; if (fav != null) { Ui.Face(new Rect(x + 12, y + 122, 38, 38), fav, Blue); Ui.Text(new Rect(x + 54, y + 124, w / 2 - 56, 34), $"Чаще всех в бою\n{data.Unit(fav).Name}", 11.5f, Ui.Soft, TextAnchor.MiddleLeft, true); } if (hard != null) { Ui.Face(new Rect(x + w / 2 + 2, y + 122, 38, 38), hard, Blue); Ui.Text(new Rect(x + w / 2 + 44, y + 124, w / 2 - 50, 34), $"Больше всех урона\n{data.Unit(hard).Name}", 11.5f, Ui.Soft, TextAnchor.MiddleLeft, true); }
            }
            y += ch; Ui.Title(new Rect(x, y, w, 36), $"Получено {medalsGot.Count} из {Medals.All.Length}", 17, Ui.White); y += 44;
            foreach (var m in Medals.All)
            {
                if (y < view.height && y + row > 0) { bool got = medalsGot.TryGetValue(m.Id, out var day); Ui.Panel(new Rect(x, y, w, row - Gap), got ? Ui.Kind.Hot : Ui.Kind.Shut); Ui.Icon(new Rect(x + 12, y + 9, 42, 42), "medal", got ? 1 : .35f); Ui.Title(new Rect(x + 66, y + 5, w - 150, 26), m.Name, m.Name.Length > 20 ? 13 : 15.5f, Ui.White, TextAnchor.MiddleLeft); Ui.Text(new Rect(x + 66, y + 30, w - 78, 28), m.How, 11.5f, got ? Ui.White : Ui.Pale, TextAnchor.UpperLeft, true, true); if (got) Ui.Text(new Rect(x + w - 88, y + 6, 76, 24), Dotted(day), 11, Ui.White, TextAnchor.MiddleRight, true); }
                y += row;
            }
            medalList.End();
        }

        /* ---- the battle's summary ---- */

        /// <summary>For each kind of fighter on either side: how many went in, the harm he did (or healed), foes beaten, losses.</summary>
        void SummaryGUI()
        {
            var data = GameDataLoader.Data; var R = new[] { BattleSummary.Rows(battle, 0), BattleSummary.Rows(battle, 1) }; var s = Ui.Safe; const float row = 58; float w = Mathf.Min(s.width - 20, Ui.W > Ui.H ? 480 : 520), x = Ui.W > Ui.H ? s.xMax - w - 16 : s.center.x - w / 2, y = s.y + (Ui.W > Ui.H ? 12 : 76), h = Mathf.Min(s.yMax - y - 12, Math.Max(R[0].Count, R[1].Count) * row + 140); string[] names = level.IsSandbox ? new[] { "Синие", "Красные" } : new[] { "Твоя армия", "Враги" };
            Ui.Panel(new Rect(x, y, w, h), Ui.Kind.Cream); float cw = (w - 30) / 2; for (int side = 0; side < 2; side++) { float cx = x + 10 + side * (cw + 10); Ui.Panel(new Rect(cx, y + 10, cw, 48), side == 0 ? Ui.Kind.Blue : Ui.Kind.Red); Ui.Title(new Rect(cx, y + 10, cw, 24), names[side], 14, Ui.White); Ui.Text(new Rect(cx, y + 31, cw, 18), $"урон {Num(R[side].Sum(e => e.Dealt))}", 12, Ui.White, TextAnchor.MiddleCenter, true); }
            var view = new Rect(x, y + 64, w, h - 64 - 62); sumList.Begin(view, Math.Max(R[0].Count, R[1].Count) * row + 6, false);
            for (int side = 0; side < 2; side++) for (int i = 0; i < R[side].Count; i++)
                {
                    var e = R[side][i]; float cx = 10 + side * (cw + 10), qy = i * row - sumList.At; if (qy > view.height || qy + row < 0) continue; bool heal = e.Healed > e.Dealt; double v = heal ? e.Healed : e.Dealt; Ui.Face(new Rect(cx, qy + 2, 50, 50), e.Type, side == 0 ? Blue : Red); Ui.Text(new Rect(cx + 54, qy + 2, cw - 54, 18), $"{data.Unit(e.Type).Name} ×{e.N}", 11.5f, Ui.Navy, TextAnchor.MiddleLeft);
                    Ui.Line(new Rect(cx + 54, qy + 19, cw - 54, 18), (heal ? "❤ +" : "⚔ ") + (v >= .5 ? Num(v) : "0"), 12, heal ? Hex(0x2f9e44) : Ui.Navy, TextAnchor.MiddleLeft); Ui.Text(new Rect(cx + 54, qy + 36, cw - 54, 16), $"побед {e.Kills}, потерь {e.Lost}", 11, Ui.Soft, TextAnchor.MiddleLeft, true);
                }
            sumList.End(); if (Ui.Button(new Rect(x + w / 2 - 80, y + h - 56, 160, 46), "Закрыть", Ui.Kind.Blue, 16)) sumOpen = false;
        }

        /* ---- the shop ---- */

        void SaveShop()
        {
            PlayerPrefs.SetString(SparksKey, sparks.Save()); PlayerPrefs.SetString(ShopKey, shop.Save());
            PlayerPrefs.SetString(AdsKey, ads.Save()); PlayerPrefs.SetString(IapKey, iap.Save()); PlayerPrefs.Save();
        }
        void TakeGift() => Rewarded(() => { sounds.Play("chime"); ads.TookGift(Today); sparks.Add(Ads.Gift); SaveShop(); Toast($"Подарок дня: +{Ads.Gift} Искр"); });
        void Short(int price) => Toast($"Не хватает {price - sparks.N} {Chronicle.Plural(price - sparks.N, "Искры", "Искр", "Искр")}. Их дают за звёзды, награды и победы");
        static readonly string[] Models = { "brawler", "shield", "archer", "hammer", "axer", "knight", "ranger", "spear" };

        /// <summary>The balance, the day's gift, army colours, victory effects and paid items.</summary>
        void ShopGUI()
        {
            Page("Магазин", 560, true, out bool back, out float x, out float w, out float top); if (back) { askBuy = null; Dress(); mode = Mode.Menu; return; } { string n = sparks.N.ToString(); float k = Ui.Wide(n, 15) + 42, to = Ui.W > Ui.H ? x - 8 : Ui.Safe.xMax; Ui.Panel(new Rect(to - 8 - k, Ui.Safe.y + 10, k, 40), Ui.Kind.Dark); Ui.Icon(new Rect(to - k, Ui.Safe.y + 17, 23, 23), "spark"); Ui.Text(new Rect(to - k + 25, Ui.Safe.y + 10, k, 36), n, 15, Ui.White, TextAnchor.MiddleLeft); }
            if (askBuy != null && Time.unscaledTime > askBuyT) { askBuy = null; Dress(); } float y = 0; int per = w > 480 ? 4 : 3; float cw = (w - Gap * (per - 1)) / per; const float ch = 128, fh = 96; bool gift = ads.GiftReady(Today); int rc = (Shop.Colours.Length + per - 1) / per, rf = (Shop.Effects.Length + per - 1) / per;
            shopList.Begin(new Rect(0, top, Ui.W, Ui.H - top), (gift ? 62 : 0) + 38 * 3 + rc * (ch + Gap) + rf * (fh + Gap) + Iap.Items.Length * 84 + 70, false); y = -shopList.At; void Part(string t) { float hw = Ui.Wide(t, 17) + 34; Ui.Panel(new Rect(x + w / 2 - hw / 2, y + 2, hw, 28), Ui.Kind.Pit); Ui.Text(new Rect(x, y + 2, w, 28), t, 17, Ui.White); y += 38; }
            if (gift) { if (Ui.Button(new Rect(x, y, w, 52), $"Подарок дня: +{Ads.Gift} за ролик", Ui.Kind.Violet, 16, "gift", 30)) TakeGift(); y += 62; }
            void Price(Rect r, bool on, bool own, string key, int price) { if (on) { Ui.Icon(new Rect(r.center.x - 11, r.y, 22, 22), "check"); return; } if (own) Ui.Text(r, "Выбрать", 12.5f, Ui.Navy); else if (askBuy == key) Ui.Text(r, "Купить?", 14, Hex(0x2f9e44)); else Ui.Line(r, $"✦ {price}", 14, sparks.N < price ? Hex(0xc23b3b) : Ui.Navy, TextAnchor.MiddleCenter); }
            Part("Цвет армии"); for (int i = 0; i < Shop.Colours.Length; i++)
            {
                var c = Shop.Colours[i]; bool own = shop.Own.Contains(c.Id), on = shop.Col == c.Id; var r = new Rect(x + i % per * (cw + Gap), y + i / per * (ch + Gap), cw, ch); bool hit = Ui.Button(r, "", on ? Ui.Kind.CardOn : Ui.Kind.Card); Ui.Face(new Rect(r.center.x - 38, r.y + 4, 76, 76), Models[i % Models.Length], new ArmyColours(c.Main, c.Dark, c.Light)); Ui.Text(new Rect(r.x + 4, r.y + 78, r.width - 8, 20), c.Name, c.Name.Length > 11 ? 11.5f : 13, Ui.Navy); Price(new Rect(r.x, r.y + 98, r.width, 22), on, own, c.Id, c.Price); if (!hit || on) continue;
                if (own) { shop.Wear(c.Id); Dress(); SaveShop(); Toast($"Теперь твоя армия {c.Adj}"); } else if (sparks.N < c.Price) Short(c.Price); else if (askBuy != c.Id) { askBuy = c.Id; askBuyT = Time.unscaledTime + 4; Dress(c); } // the army tries it on; a second tap within 4 s buys
                else { askBuy = null; shop.BuyColour(c.Id, sparks); sounds.Play("chime"); Dress(); SaveShop(); Toast($"Теперь твоя армия {c.Adj}"); }
            }
            y += rc * (ch + Gap); Part("Эффект победы"); for (int i = 0; i < Shop.Effects.Length; i++)
            {
                var f = Shop.Effects[i]; bool own = shop.FxOwn.Contains(f.Id), on = shop.Fx == f.Id; string key = "fx:" + f.Id; var r = new Rect(x + i % per * (cw + Gap), y + i / per * (fh + Gap), cw, fh); bool hit = Ui.Button(r, "", on ? Ui.Kind.CardOn : Ui.Kind.Card); var cols = FxColours(f.Id); for (int k = 0; k < 9; k++) { var old = GUI.color; GUI.color = Hex((int)cols[k % cols.Length]); float px = r.center.x + (k % 5 - 2) * 13 + (k > 4 ? 6 : 0), py = r.y + 12 + (k > 4 ? 14 : 0) + Mathf.Sin(Time.unscaledTime * 3 + k * 1.7f) * 3; GUI.DrawTexture(new Rect(px * Ui.U, py * Ui.U, 7 * Ui.U, 9 * Ui.U * (.55f + .45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3 + k)))), Texture2D.whiteTexture); GUI.color = old; }
                Ui.Text(new Rect(r.x + 4, r.y + 44, r.width - 8, 20), f.Name, f.Name.Length > 11 ? 11.5f : 13, Ui.Navy); Price(new Rect(r.x, r.y + 65, r.width, 22), on, own, key, f.Price); if (!hit) continue; StartFx(f.Id); // a look at it either way
                if (on) { } else if (own) { shop.Show(f.Id); SaveShop(); } else if (sparks.N < f.Price) Short(f.Price); else if (askBuy != key) { askBuy = key; askBuyT = Time.unscaledTime + 4; Dress(); } else { askBuy = null; shop.BuyEffect(f.Id, sparks); sounds.Play("chime"); SaveShop(); Toast($"Теперь после победы: {f.Name}"); }
            }
            y += rf * (fh + Gap); Part("Покупки"); foreach (var it in Iap.Items)
            {
                bool got = iap.Got(it.Id); var r = new Rect(x, y, w, 76); bool hit = Ui.Button(r, "", got ? Ui.Kind.Shut : Ui.Kind.Level); Ui.Panel(new Rect(r.x + 11, r.y + 12, 46, 48), Ui.Kind.Slot); Ui.Icon(new Rect(r.x + 18, r.y + 18, 32, 32), it.Id == "starter" ? "gift" : "film"); Ui.Title(new Rect(r.x + 68, r.y + 7, w - 170, 24), it.Name, 15.5f, Ui.White, TextAnchor.MiddleLeft); Ui.Text(new Rect(r.x + 68, r.y + 32, w - 80, 38), it.Desc, 12, Ui.White, TextAnchor.UpperLeft, true, true); Ui.Title(new Rect(r.xMax - 110, r.y + 7, 98, 24), got ? "куплено" : it.Price, 14, Ui.Gold, TextAnchor.MiddleRight); y += 84; if (!hit || got) continue;
                StandIn($"Купить «{it.Name}» за {it.Price}?\nЭто тестовая покупка: деньги не списываются. В приложении здесь откроется оплата магазина.", ok => { if (ok && iap.Grant(it.Id, sparks, shop, ads)) { Dress(); SaveShop(); Toast(it.Id == "starter" ? "Набор новичка: +1000 Искр, золотой цвет, без рекламы" : "Реклама между боями выключена"); } });
            }
            if (Ui.Button(new Rect(x + 30, y + 4, w - 60, 44), "Восстановить покупки", Ui.Kind.Grey, 14)) Toast(iap.Own.Count > 0 ? "Покупки на месте" : "Покупок пока нет. В приложении здесь вернутся покупки с другого телефона"); shopList.End();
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

        void StandInGUI()
        {
            if (Event.current.type == EventType.Repaint) standInT += Time.unscaledDeltaTime; bool pay = standIn.StartsWith("Купить"); Ui.Shade(); if (!pay) Ui.Shade(); int cut = standIn.IndexOf('\n'); string head = standIn.Substring(0, cut), body = standIn.Substring(cut + 1); float w = Mathf.Min(Ui.Safe.width - 28, 350), h = 212, x = Ui.Safe.center.x - w / 2, y = Ui.Safe.center.y - h / 2;
            Ui.Panel(new Rect(x, y, w, h), Ui.Kind.Cream); Ui.Icon(new Rect(x + w / 2 - 26, y - 26, 52, 52), pay ? "bag" : "film"); Ui.Text(new Rect(x + 14, y + 30, w - 28, 44), head, 16, Ui.Navy, TextAnchor.MiddleCenter, false, true); Ui.Text(new Rect(x + 18, y + 74, w - 36, 66), body, 12.5f, Ui.Soft, TextAnchor.UpperCenter, true, true);
            void Done(bool ok) { var d = standInDone; standIn = null; d(ok); }
            if (pay) { float bw = (w - 40 - Gap) / 2; if (Ui.Button(new Rect(x + 20, y + h - 64, bw, 48), "Отмена", Ui.Kind.Grey, 15)) { Done(false); return; } if (Ui.Button(new Rect(x + 20 + bw + Gap, y + h - 64, bw, 48), "Оплатить", Ui.Kind.Green, 15)) Done(true); return; }
            Ui.Panel(new Rect(x + 30, y + h - 48, w - 60, 20), Ui.Kind.Pit); float k = (w - 60) * Mathf.Clamp01(standInT / 3); if (k > 20) Ui.Panel(new Rect(x + 30, y + h - 48, k, 20), Ui.Kind.Green); if (Ui.Button(new Rect(x + w - 92, y + h + 10, 92, 40), "Закрыть", Ui.Kind.Grey, 13)) { Done(false); return; } if (standInT >= 3) Done(true);
        }

        /* ---- the victory effect ---- */

        static uint[] FxColours(string id) => id == "gold" ? new uint[] { 0xffd23f, 0xf6b21a, 0xfff1a8 } : id == "petals" ? new uint[] { 0xff9ec7, 0xffc4dc, 0xff7eb6, 0xffffff } : id == "stars" ? new uint[] { 0xffe26a, 0xffffff, 0xfff6b8 } : id == "salute" ? new uint[] { 0xff5a5a, 0x5ee07a, 0x5ab0ff, 0xffd23f, 0xff7eb6 } : new uint[] { 0xffd23f, 0xffffff, 0xff7eb6, 0x5ee07a, 0xffa53d };
        /// <summary>Falling bits in the effect's colours (the prototype's Confetti styles, drawn flat).</summary>
        void StartFx(string id)
        {
            fxT = 3.6f; fxBits.Clear(); fxCols.Clear(); var cols = FxColours(id); var rnd = new System.Random();
            for (int i = 0; i < 140; i++) { fxBits.Add(new Vector4((float)rnd.NextDouble(), -(float)rnd.NextDouble() * .4f, .15f + (float)rnd.NextDouble() * .25f, (float)rnd.NextDouble() * 6.3f)); fxCols.Add(i % 4 == 3 ? (Color)Blue.Main : Hex((int)cols[rnd.Next(cols.Length)])); }
        }
        void FxGUI()
        {
            if (fxT <= 0 || Event.current.type != EventType.Repaint) return; fxT -= Time.unscaledDeltaTime; float t = 3.6f - fxT, W = Screen.width, H = Screen.height, sz = 7 * Ui.U; var old = GUI.color;
            for (int i = 0; i < fxBits.Count; i++) { var b = fxBits[i]; float x = (b.x + Mathf.Sin(t * 2 + b.w) * .02f) * W, y = (b.y + t * b.z) * H; var c = fxCols[i]; c.a = Mathf.Clamp01(fxT / .6f); GUI.color = c; GUI.DrawTexture(new Rect(x, y, sz, sz * (.55f + .45f * Mathf.Abs(Mathf.Sin(t * 3 + b.w)))), Texture2D.whiteTexture); } GUI.color = old;
        }

        /* ---- the battle of the races ---- */

        void SaveRace() { PlayerPrefs.SetString(RaceKey, raceRec.Save()); PlayerPrefs.Save(); }
        void OpenRacePick()
        {
            ToMenu(); raceList.Reset(); mode = Mode.RacePick; raceSeen = null;
        }
        string raceSeen;
        /// <summary>The little armies behind the choice are of the two races chosen; any race, or all of them: a few of each.</summary>
        void RaceScene(string me, string foe)
        {
            if (raceSeen == me + foe) return; raceSeen = me + foe; var data = GameDataLoader.Data; bool Fits(UnitDef u) => Battle.IsSupported(u) && !u.Has("pet"); var foes = foe == "any" || foe == "cup" ? data.Races.Where(r => r.Id != me).Select(r => data.FightersOf(r.Id).First(Fits)).Where((u, i) => i % 5 == (foe == "cup" ? 1 : 3)) : data.FightersOf(foe).Where(Fits);
            scene = Diorama.Of(data, data.FightersOf(me).Where(Fits).Select(u => u.Id).ToArray(), foes.SelectMany(u => new[] { new Placement(u.Id, 1, 0, 0), new Placement(u.Id, 1, 0, 0) }).ToList());
        }

        /// <summary>The current race fight: the foe's army on the map from its seed, the player's race's own cards.</summary>
        void LoadRace()
        {
            dailyDay = null; rushOn = false; raceOn = true;
            if (raceRec.Fight == null) { GameDataLoader.RaceWar.Go(raceRec, raceDice); SaveRace(); }
            var L = GameDataLoader.RaceWar.Level(raceRec.Fight, out _, out int value);
            Setup(L, L.Unlock);
            var f = raceRec.Fight; var war = GameDataLoader.RaceWar;
            Toast($"{war.ChipOf(f.Me)} против {war.ChipOf(f.Foe)} · {value} зол. · {war.Diffs[f.Diff].Name}" + (f.Cup && raceRec.Cup != null ? $" · этап {raceRec.Cup.I + 1} из {raceRec.Cup.Order.Count}" : ""));
        }

        /// <summary>Your race, the foe (any, one race or a tournament), the difficulty.</summary>
        void RacePickGUI()
        {
            var war = GameDataLoader.RaceWar; var d = raceRec; Page("Битва рас", 640, true, out bool back, out float x, out float w, out float top); if (back) { ToMenu(); return; } int per = w > 520 ? 8 : 5; float cw = (w - 6 * (per - 1)) / per, ch = cw + 22; var list = war.List; d.Won.TryGetValue(d.Me, out var mine);
            var foesOf = new List<string> { "any", "cup" }; foesOf.AddRange(list); int r1 = (list.Count + per - 1) / per, r2 = (foesOf.Count + per - 1) / per; float foot = 74; if (d.Foe == d.Me) { d.Foe = "any"; SaveRace(); }
            RaceScene(d.Me, d.Foe); raceList.Begin(new Rect(0, top, Ui.W, Ui.Safe.yMax - top - foot), 34 * 3 + (r1 + r2) * (ch + 6) + 64 + 96, false); float y = -raceList.At; void Part(string t) { Ui.Title(new Rect(x, y, w, 28), t, 17, Ui.White); y += 34; }
            string Mark(int k) => new string('★', k); // the hardest win: one to three stars
            bool Cell(int i, string id, bool on, bool off, string sub, bool foe) { var r = new Rect(x + i % per * (cw + 6), y + i / per * (ch + 6), cw, ch); bool hit = Ui.Button(r, "", on ? Ui.Kind.CardOn : Ui.Kind.Card); if (id == "any" || id == "cup") Ui.Icon(new Rect(r.center.x - 20, r.y + 9, 40, 40), id == "any" ? "swords" : "crown"); else Ui.Face(new Rect(r.x + 5, r.y + 2, cw - 10, cw - 10), FaceOf(id), foe ? Red : Blue, off ? .35f : 1); string n = id == "any" ? "Любая" : id == "cup" ? "Турнир" : war.ChipOf(id); Ui.Text(new Rect(r.x, r.y + cw - 9, cw, 16), n, Mathf.Min(12, (cw - 6) / Mathf.Max(1, Ui.Wide(n, 12)) * 12), Ui.Navy); if (sub != "") Ui.Line(new Rect(r.x, r.y + cw + 4, cw, 13), sub, 10, Ui.Soft, TextAnchor.MiddleCenter); return hit && !off; }
            Part("Твоя армия"); for (int i = 0; i < list.Count; i++) { int n = d.Beaten(list[i]); if (Cell(i, list[i], list[i] == d.Me, false, n > 0 ? $"{n}/{list.Count}" : "", false)) { d.Me = list[i]; SaveRace(); } } y += r1 * (ch + 6);
            Part("Против"); for (int i = 0; i < foesOf.Count; i++) { var r = foesOf[i]; string mark = r == "cup" ? (d.Cups.TryGetValue(d.Me, out var cu) ? Mark(cu) : "") : mine != null && mine.TryGetValue(r, out var wd) ? Mark(wd) : ""; if (Cell(i, r, r == d.Foe, r == d.Me, mark, true)) { d.Foe = r; SaveRace(); } } y += r2 * (ch + 6);
            Part("Сложность"); float bw = (w - Gap * 2) / 3; for (int k = 0; k < war.Diffs.Count; k++) { var D = war.Diffs[k]; var r = new Rect(x + k * (bw + Gap), y, bw, 56); if (Ui.Button(r, "", k == d.Diff ? k == 0 ? Ui.Kind.Green : k == 1 ? Ui.Kind.Gold : Ui.Kind.Red : Ui.Kind.Grey)) { d.Diff = k; SaveRace(); } Ui.Title(new Rect(r.x, r.y + 4, bw, 24), D.Name, 14.5f, Ui.White); Ui.Text(new Rect(r.x + 2, r.y + 28, bw - 4, 18), D.Note, 10.5f, Ui.White, TextAnchor.MiddleCenter, true); } y += 64;
            int others = list.Count - 1; bool cont = RaceWar.CupFits(d); string info = d.Foe == "cup" ? $"{war.NameOf(d.Me)} против всех {others} рас подряд\n" + (cont ? $"Пройдено {d.Cup.I} из {others}, дальше {war.NameOf(d.Cup.Order[d.Cup.I])}" : d.Cup != null ? $"Турнир {war.ManyOf(d.Cup.Me)} (этап {d.Cup.I + 1}) начнётся заново" : "Проигранный этап можно переиграть")
                : $"{war.NameOf(d.Me)} против {(d.Foe == "any" ? "случайной расы" : war.ManyOf(d.Foe))}\nУ тебя {war.Budget} золота" + (d.Foe == "any" ? "" : $", у врага около {war.ValueOf(d.Me, d.Foe, d.Diff)}");
            Ui.Panel(new Rect(x, y, w, 62), Ui.Kind.Cream); Ui.Text(new Rect(x + 12, y, w - 24, 58), info, 13, Ui.Navy, TextAnchor.MiddleCenter, true, true); raceList.End();
            string go = d.Foe != "cup" ? "В бой!" : cont ? $"Турнир: этап {d.Cup.I + 1} из {others}" : "Начать турнир"; if (Ui.Button(new Rect(x + w / 2 - Mathf.Min(w, 300) / 2, Ui.Safe.yMax - foot + 8, Mathf.Min(w, 300), 56), go, Ui.Kind.Green, go.Length > 12 ? 16 : 22, d.Foe == "cup" ? "crown" : "swords", 30)) { war.Go(d, raceDice); SaveRace(); LoadRace(); ToPlacement(); }
        }
    }
}
