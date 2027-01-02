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
    public sealed partial class BattleView : MonoBehaviour
    {
        [Tooltip("Seed of the first battle; each new battle takes the next one.")]
        public uint seed = 1;

        static ArmyColours Blue = new ArmyColours(0x3d6fd6, 0x274a9a, 0x8fb0f0); static readonly ArmyColours Red = new ArmyColours(0xd6463d, 0x9a2f28, 0xf09a8f);

        enum Mode { Menu, Place, Battle, RacePick, Medals, Codex, Shop, Options }
        Mode mode;
        Level[] levels;
        Campaign campaign;
        /// <summary>The fighters the level allows, and the types each side has told to hold their spot (the order «Стоять»).</summary>
        string[] cards;
        readonly HashSet<string>[] holds = { new HashSet<string>(), new HashSet<string>() };
        bool recorded;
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
        string medalLine; readonly List<Medals.Medal> medalsNew = new List<Medals.Medal>(); // those won by the battle just fought
        const string SparksKey = "battlesim-sparks", ShopKey = "battlesim-shop", AdsKey = "battlesim-ads", IapKey = "battlesim-iap";
        /// <summary>The wallet, the shop, the ads and the paid items; this battle's pay (for the ×2 video); a stand-in video or payment on screen.</summary>
        Sparks sparks; Shop shop; Ads ads; Iap iap;
        int lastPay; bool lastPaid; string sparkLine;
        string standIn; float standInT; Action<bool> standInDone; string askBuy; float askBuyT;
        /// <summary>The victory effect: falling bits for a few seconds after a win.</summary>
        float fxT; readonly List<Vector4> fxBits = new List<Vector4>(); readonly List<Color> fxCols = new List<Color>();
        static string Today => DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        static long NowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        /// <summary>The battle summary over the result screen.</summary>
        bool sumOpen;
        /// <summary>«Битва рас»: the picker's choices and the record, whether a race battle is being played, and its result lines.</summary>
        RaceWar.Record raceRec;
        bool raceOn;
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
        string toast; float toastFor; bool brief; Rect briefAt;

        Battle battle;
        readonly Dictionary<Fighter, FighterFigure> figures = new Dictionary<Fighter, FighterFigure>();
        readonly List<FighterFigure> placed = new List<FighterFigure>();
        readonly List<FighterFigure> leaving = new List<FighterFigure>(); // taken off the field a moment ago
        readonly List<(string type, int team, double x, double z)> stood = new List<(string, int, double, double)>(); // for whom the placed ones stand
        int placedFor = -1; List<Placement> placedList; readonly List<Placement> there = new List<Placement>(); // the army and, after it, the hounds that wait before their houndsmen
        Transform root, zoneMark; readonly Marker marker = new Marker(); readonly LiveMesh marks = new LiveMesh("Marks", soft: true); readonly List<(double x, double z, double r)> facing = new List<(double, double, double)>();

        void Start()
        {
            Application.targetFrameRate = 60; useGUILayout = false; // every place on the screens is reckoned by hand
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
            ads.Off = iap.AdsOff; Dress(); shoutsOn = PlayerPrefs.GetString(ShoutsKey, "on") != "off";
            SaveShop();
#if !ENABLE_LEGACY_INPUT_MANAGER
            Debug.LogError("BattleSim: кнопки не нажимаются, пока Project Settings → Player → Active Input Handling не равно Both (меню BattleSim → Подготовить проект).");
#endif
            BuildWorld(); sounds.Begin(Camera.main); sounds.Tune("calm");
            LoadLevel(0); ToMenu();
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
            if (fresh.Count > 0) { PlayerPrefs.SetString(MedalsKey, Medals.Save(medalsGot)); medalLine = (fresh.Count > 1 ? "Новые награды: " : "Новая награда: ") + string.Join(", ", fresh.Select(m => m.Name)); medalsNew.AddRange(fresh); }
            PlayerPrefs.Save();
            return fresh.Count;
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
            SetLook(L.IsSandbox ? Battle.Map.Theme : L.Theme); // the level's look: grass, water and sky
            SetField(level.IsSandbox ? Battle.Map : GameDataLoader.Fields.TryGetValue(level.Map, out var fl) ? fl : Field.Island);
            army = new Army(GameDataLoader.Data, level.Budget);
            army.Units.AddRange(level.Enemy);
            cards = allowed.Where(k => Battle.IsSupported(GameDataLoader.Data.Unit(k))).ToArray();
            selected = cards[0]; asked = null; cardList.Reset(); raceTabs.Reset();
            holds[0].Clear(); holds[1].Clear();
            Brief();
            editTeam = 0; erase = false;
            undo.Clear();
            ToPlacement();
        }

        void ToPlacement()
        {
            mode = Mode.Place; sounds.Tune("calm");
            ClearBattle();
            placedFor = -1;
            zoneMark.gameObject.SetActive(true);
            ShowZone(); BeginLesson();
        }

        void ShowZone()
        {
            var mf = zoneMark.GetComponent<MeshFilter>(); if (mf.sharedMesh != null) Destroy(mf.sharedMesh);
            mf.sharedMesh = SceneryView.MeshOf(Scenery.Dashes(Battle.Map.Zones[editTeam], editTeam == 0 ? 0x5b8cf0 : 0xf0665b), "Zone");
        }

        void StartBattle()
        {
            if (army.Units.All(u => u.Team != 0)) { Refuse("Поставь хотя бы одного синего"); return; }
            if (army.Units.All(u => u.Team != 1)) { Refuse("Поставь хотя бы одного красного"); return; }
            battleSetup = army.Units.Select(p => new Placement(p.Type, p.Team, p.X, p.Z, p.Hold || (p.Team == 0 || level.IsSandbox) && holds[p.Team].Contains(p.Type), p.Boost)).ToList();
            battleSeed = seed++; battleBoons = rushOn ? new Dictionary<string, int>(rushRec.Run.Boons) : null; if (rushOn) battleWave = rushRec.Run.Wave;
            recorded = false; Fight(false);
        }

        void ClearBattle()
        {
            foreach (var f in figures.Values) if (f != null) f.Retire(); CloseKennel(); Unplace(true);
            if (root != null) Destroy(root.gameObject);
            root = new GameObject("Battle").transform;
            figures.Clear();
            battle = null; follow = null; bare = false; party.Clear();
            Battle.FieldClock = -1; // the crumbling rings stand whole again for placing
        }

        void Update()
        {
            if (toastFor > 0) toastFor -= Time.deltaTime; StepLesson(Mathf.Min(Time.deltaTime, .1f));
            if (Ui.Pressed) { Ui.Pressed = false; sounds.Play("pop"); }
            if (chimeAt > 0 && Time.unscaledTime >= chimeAt) { chimeAt = 0; sounds.Play("chime"); }
            sounds.Step(Time.unscaledDeltaTime);
            if (mode == Mode.Codex) { StepShow(); if (battle == null) SyncPlaced(scene); return; } EndShow();
            if (mode == Mode.Menu || mode == Mode.RacePick || mode == Mode.Medals || mode == Mode.Shop || mode == Mode.Options) { SyncPlaced(scene); return; }
            if (mode == Mode.Place) { SyncPlaced(army.Units); return; }
            StepBattle();
        }

        /// <summary>Placed fighters stand as figures. When the army changes, the new ones drop on to the field and the others hop off it.</summary>
        void SyncPlaced(List<Placement> who)
        {
            int version = who.Count; var data = GameDataLoader.Data; bool known = who == placedList; // else another army is shown: it is there at once
            foreach (var u in who) version = unchecked(version * 31 + u.X.GetHashCode() * 7 + u.Z.GetHashCode() + u.Type.GetHashCode() * 13);
            if (version != placedFor || !known)
            {
                placedFor = version; placedList = who; there.Clear(); there.AddRange(who); there.AddRange(Lineup.Packs(who, data)); FighterFigure.Crowd = there.Count;
                var at = Lineup.Match(stood, there); var free = new List<FighterFigure>(); var now = new List<FighterFigure>(); int fresh = 0; float gap = Mathf.Min(.035f, .8f / Mathf.Max(1, at.Count(n => n < 0)));
                for (int i = 0; i < placed.Count; i++) if (Array.IndexOf(at, i) < 0) free.Add(placed[i]);
                for (int i = 0; i < there.Count; i++)
                {
                    var u = there[i]; var army = u.Team == 0 ? Blue : Red; var fig = at[i] >= 0 ? placed[at[i]] : null; bool put = fig == null;
                    if (put && !known && (fig = free.Find(f => f.Type == u.Type && f.Army == army.Key)) != null) free.Remove(fig); if (fig == null) fig = FighterFigure.Make(data.Unit(u.Type), root, army);
                    fig.Stand(u.X, u.Z, u.Team == 0 ? Mathf.PI : 0, Battle.Map.Water(u.X, u.Z, -1, out _) * .8); now.Add(fig);
                    if (known && put) fig.Land(data.Unit(u.Type), gap * fresh++); // many at once come down one after another
                }
                foreach (var f in free) if (known) { f.Leave(); leaving.Add(f); } else f.Retire();
                placed.Clear(); placed.AddRange(now); stood.Clear(); foreach (var u in there) stood.Add((u.Type, u.Team, u.X, u.Z));
                if (!known) Dismiss();
            }
            foreach (var f in placed) { f.Idle(Time.deltaTime); f.Kindle(fxs.Effects, Time.time); }
            for (int i = 0; i < placed.Count; i++)
            {
                if (!placed[i].Touched) continue; var u = there[i]; var d = data.Unit(u.Type); double deep = Battle.Map.Water(u.X, u.Z, -1, out double top);
                fxs.Effects.Set(u.X, u.Z, d.Radius, d.Mass, d.Has("fly"), deep > .05 ? top : 0);
                if (d.Mass > 2.4 && !d.Has("fly")) for (int n = 0; n < placed.Count; n++) { double fx = there[n].X - u.X, fz = there[n].Z - u.Z, far = Math.Sqrt(fx * fx + fz * fz); if (n != i && far < 4.5) placed[n].Start((1 - far / 5) * d.Mass / 5, far * .03); } // the ground shakes under his neighbours
            }
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                var f = leaving[i]; f.Idle(Time.deltaTime); f.Kindle(fxs.Effects, Time.time); if (!f.Left) continue;
                var p = f.transform.position; var d = data.Unit(f.Type); fxs.Effects.Unset(p.x, p.z, d.Radius, f.Tall); f.Retire(); leaving.RemoveAt(i);
            }
        }
        /// <summary>Whoever is still on his way off the field is gone now.</summary>
        void Dismiss() { foreach (var f in leaving) if (f != null) f.Retire(); leaving.Clear(); }
        /// <summary>No figure stands for anyone any more.</summary>
        void Unplace(bool retire) { if (retire) { foreach (var f in placed) f.Retire(); Dismiss(); } placed.Clear(); leaving.Clear(); stood.Clear(); placedFor = -1; placedList = null; }

        /// <summary>The player's army in the colour worn in the shop.</summary>
        void Dress(Shop.Colour tried = null)
        {
            var c = tried ?? shop.Wearing; var now = new ArmyColours(c.Main, c.Dark, c.Light);
            if (now.Key != Blue.Key) { Unplace(true); FighterFigure.Forget(Blue.Key); FighterModels.Forget(Blue); Ui.Forget(Blue); }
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
                if (army.EraseAt(editTeam, at.x, at.y) > 0) sounds.Play("erase");
                return;
            }
            if (lastPaint.HasValue && Vector2.Distance(lastPaint.Value, at) < army.PaintGap(selected)) return;
            var why = army.Place(editTeam, selected, at.x, at.y);
            if (why == PlaceCheck.Ok) { stroke.Add(army.Units[army.Units.Count - 1]); lastPaint = at; sounds.Play("pop"); if (Ui.W > Ui.H) folded = true; } // on a low screen the notes make room for the field
            else if (first) Refuse(why == PlaceCheck.Gold ? "Не хватает золота" : why == PlaceCheck.Busy ? "Тут уже кто-то стоит" : "Ставь бойцов на своей половине");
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
            var why = erase ? (army.InZone(editTeam, at.x, at.y) ? PlaceCheck.Ok : PlaceCheck.Zone) : army.Check(editTeam, selected, at.x, at.y); var d = GameDataLoader.Data.Unit(selected);
            if (why == PlaceCheck.Busy && stroke != null && lastPaint.HasValue && Vector2.Distance(lastPaint.Value, at) < army.PaintGap(selected)) why = PlaceCheck.Ok; // the one who was put here just now
            marker.Point(at.x, at.y, d.Radius, why != PlaceCheck.Ok ? Marker.Is.Bad : erase ? Marker.Is.Erase : Marker.Is.Ok, Battle.Reach(d, at.x, at.y), editTeam, editTeam == 0 ? Blue.Rgb[0] : Red.Rgb[0]);
        }

        /// <summary>The ring under the finger, the reach of the one who is put there, the edge of the zone.</summary>
        void StepMarks(float dt)
        {
            bool fight = mode == Mode.Battle && battle != null; if (mode != Mode.Place && !fight) { if (marked) { marker.Clear(); marks.Show(marker.Shape); marked = false; } return; }
            var data = GameDataLoader.Data; marked = true; facing.Clear();
            if (fight)
            {
                marker.Lift(); if (!bare && !pace.Decided) foreach (var q in figures) { var f = q.Key; if (f.Hold && !f.Dead && !f.Removed && f.Y > -.2) marker.Guard(q.Value, f.X, f.Z, f.R, f.Face, (f.Team == 0 ? Blue : Red).Rgb[0]); if (f.Boost > 1 && !f.Dead && !f.Removed && !f.Hidden && !f.Under && f.Y > -.2 && f.Y < 1.5 && battle.Time < 4) marker.Veteran(q.Value, f.X, f.Z, f.R, f.Face, f.Boost); } // gold for the first seconds, then the field is left to the fight
                if (!bare && follow != null && !follow.Dead && !follow.Removed && follow.Y > -.2) marker.Follow(follow.X, follow.Z, follow.R, (follow.Team == 0 ? Blue : Red).Rgb[0]);
            }
            else for (int i = 0; i < placed.Count && i < army.Units.Count; i++)
            {
                var u = army.Units[i]; double r = data.Unit(u.Type).Radius; bool waits = u.Hold || (u.Team == 0 || level.IsSandbox) && holds[u.Team].Contains(u.Type); placed[i].Ordered = waits;
                if (waits) marker.Guard(placed[i], u.X, u.Z, r, u.Team == 0 ? Math.PI : 0, (u.Team == 0 ? Blue : Red).Rgb[0]); if (u.Boost > 1) marker.Veteran(placed[i], u.X, u.Z, r, u.Team == 0 ? Math.PI : 0, u.Boost); if (marker.On && u.Team != editTeam) facing.Add((u.X, u.Z, r));
            }
            marker.Step(dt); if (fight) { if (marker.Any || marker.Shape.Count > 0) { marker.Draw(null, 0, null); marks.Show(marker.Shape); } return; }
            marker.Draw(Battle.Map.Zones[editTeam], editTeam == 0 ? 0x1f6dff : 0xff3d2e, facing); marks.Show(marker.Shape);
        }
        bool marked;

        void Toast(string text, float time = 1.6f) { toast = text; toastFor = Mathf.Max(time, (float)Reading.Time(text)); brief = false; }
        /// <summary>What the level is about: it stays for as long as it takes to read, or until the field is touched. A touch on the level's name brings it back.</summary>
        void Brief() { string text = level.BanNote ?? level.Hint; if (string.IsNullOrEmpty(text)) return; Toast(text); toastFor += 2; brief = true; }
        float chimeAt; // a new medal or a new star rings a moment after the win
        void Refuse(string text) { Toast(text); sounds.Play("nope"); }

        void SyncFighters()
        {
            FighterFigure.Crowd = battle.Fighters.Count; float dt = flow;
            int won = mode == Mode.Codex ? showWon : pace.Since > .5 ? verdict : -1;
            if (mode != Mode.Codex && pace.Since > .5 && Camera.main != null) { var eye = Camera.main.transform.position; muster = muster ?? new Muster(battle, verdict, eye.x, eye.z, Camera.main.aspect < 1); muster.Step(dt); }
            foreach (var f in battle.Fighters)
            {
                if (!figures.TryGetValue(f, out var fig)) figures[f] = fig = FromKennel(f) ?? FighterFigure.Make(f, root, f.Team == 0 ? Blue : Red);
                fig.Sync(f, dt, won == f.Team && (muster == null || !muster.Running(f)));
                if (!f.Dead) fig.Conjure(fxs.Effects, (float)battle.Time); fig.Kindle(fxs.Effects, Time.time, !f.Dead && (f.IceT > 0 || f.StoneT > 0));
            }
            if (kennel.Count > 0 && battle.Time > 0) CloseKennel(); // who was not called for goes
            foreach (var gone in figures.Keys.Where(f => f.Removed).ToList())
            {
                figures[gone].Retire();
                figures.Remove(gone);
            }
        }

        readonly List<FighterFigure> kennel = new List<FighterFigure>(); // the hounds that waited before the battle, until the houndsman lets them off
        FighterFigure FromKennel(Fighter f)
        {
            int army = (f.Team == 0 ? Blue : Red).Key; for (int i = 0; i < kennel.Count; i++) if (kennel[i].Army == army && kennel[i].Enlist(f, root, .9f)) { var dog = kennel[i]; kennel.RemoveAt(i); return dog; }
            return null;
        }
        void CloseKennel() { foreach (var f in kennel) if (f != null) f.Retire(); kennel.Clear(); }

        /// <summary>The sandbox's next field (of those the battle plays like the prototype); fighters outside the new zones go.</summary>
        void NextField()
        {
            var ids = Field.Ported.Where(GameDataLoader.Fields.ContainsKey).ToList();
            var next = GameDataLoader.Fields[ids[(ids.IndexOf(Battle.Map.Id) + 1) % ids.Count]];
            SetLook(next.Theme); SetField(next);
            var keep = army.Units.ToList();
            army = new Army(GameDataLoader.Data, level.Budget);
            int gone = 0;
            foreach (var u in keep) if (army.Place(u.Team, u.Type, u.X, u.Z) != PlaceCheck.Ok) gone++;
            undo.Clear(); placedFor = -1; ShowZone();
            Toast(gone > 0 ? $"{next.Name}: убрано не влезших {gone}" : next.Name);
        }

        /// <summary>The look the field is drawn in (the level's theme).</summary>
        Look look;
        readonly SceneryView scenery = new SceneryView();
        readonly CameraRig rig = new CameraRig();
        readonly EffectsView fxs = new EffectsView();
        readonly ConjuredView spells = new ConjuredView();
        readonly FixturesView things = new FixturesView();
        readonly SoundView sounds = new SoundView();
        readonly WeatherView weather = new WeatherView(); readonly CritterView critters = new CritterView();

        void SetLook(string id)
        {
            look = GameDataLoader.Looks.TryGetValue(id ?? "meadow", out var l) ? l : GameDataLoader.Looks["meadow"];
            Lit(null, 0);
            fxs.Effects.Ground(look, null);
            var cam = Camera.main; if (cam != null) cam.backgroundColor = Hex(look.SkyBot);
        }

        const string ShadowsKey = "battlesim-shadows", ShoutsKey = "battlesim-shouts"; Light sun; bool shadowsOn;
        /// <summary>The shadows of everything on the field; without them an old phone draws faster.</summary>
        bool ShadowsOn { get => shadowsOn; set { shadowsOn = value; sun.shadows = !value || ease.Level >= 3 ? LightShadows.None : ease.Level > 0 ? LightShadows.Hard : LightShadows.Soft; } }
        static void Keep(string key, bool on) { PlayerPrefs.SetString(key, on ? "on" : "off"); PlayerPrefs.Save(); }

        float shadowsWere = -1, shadowsAt; int smoothWas = -1;
        /// <summary>Shadows drawn as far as the camera stands from the field (the templates' own distance is shorter).</summary>
        void FarShadows(float far)
        {
#if BATTLESIM_URP
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp)
            {
                if (shadowsWere < 0) { shadowsWere = urp.shadowDistance; smoothWas = urp.msaaSampleCount; }
                urp.shadowDistance = far; urp.msaaSampleCount = ease.Level == 0 ? Mathf.Max(4, smoothWas) : ease.Level < 3 ? 2 : 1; // edges without steps
                return;
            }
#endif
            if (shadowsWere < 0) shadowsWere = QualitySettings.shadowDistance;
            if (!Application.isEditor) // on a phone a project's own levels of quality may leave the shadows out; in the editor they stay as they are set
            {
                QualitySettings.shadows = UnityEngine.ShadowQuality.All; QualitySettings.shadowResolution = UnityEngine.ShadowResolution.VeryHigh; QualitySettings.shadowProjection = ShadowProjection.StableFit; QualitySettings.shadowCascades = 2; QualitySettings.pixelLightCount = 1;
                QualitySettings.vSyncCount = 0; QualitySettings.antiAliasing = ease.Level == 0 ? 4 : ease.Level < 3 ? 2 : 0; // edges without steps
            }
            QualitySettings.shadowDistance = far;
        }

        /// <summary>All of a kind that work in the open scene (FindObjectsByType is told in another way from version to version of Unity).</summary>
        public static IEnumerable<T> InScene<T>() where T : Component
        {
            foreach (var top in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var one in top.GetComponentsInChildren<T>()) yield return one;
        }

        void OnDestroy()
        {
            if (shadowsWere >= 0) FarShadows(shadowsWere);
#if BATTLESIM_URP
            if (smoothWas > 0 && UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset urp) { urp.msaaSampleCount = smoothWas; if (scaleWas > 0) urp.renderScale = scaleWas; }
#endif
            scenery.Clear(); things.Clear(); fxs.Destroy(); spells.Destroy(); sounds.Destroy(); weather.Destroy(); critters.Destroy(); party.Destroy(); marks.Destroy();
        } // the project's own setting comes back when play stops

        float flashed;
        /// <summary>The light of this look on that field: dim under a storm, white while lightning strikes (flash, 0 to 1).</summary>
        void Lit(Field f, float flash)
        {
            var (cast, much, sun) = Look.Cast(f); flashed = flash; float dim = 1 - (float)much * .45f, up = 1 + flash * .7f;
            Materials.Light(Color.Lerp(Color.Lerp(new Color(.75f, .81f, .90f), Hex(look.SkyTop), .25f), Hex(cast), (float)much) * up, Color.Lerp(new Color(.58f, .55f, .53f), Hex(look.Grass), .3f) * dim * up, new Color(.95f, .91f, .85f) * (Mathf.Pow((float)sun, .4545f) * up));
        }

        void SetField(Field f, bool stage = false)
        {
            if (look == null) SetLook("meadow");
            Battle.Map = f; fxs.Effects.Ground(look, f);
            scenery.Show(f, look, stage); // islands, bridges, hills, ruins, trees, the sea and the sky; what follows is the field's own things
            things.Show(f, look, scenery.Scenery, fxs.Effects); // towers, cages, the dragon, rivers of lava, rain
            var (snow, wet) = look.Fallen(f); Materials.Fallen(snow, wet, look.Bed); Lit(f, 0); var (haze, near, far) = look.Haze(f); Materials.Haze(Hex(haze), (float)near, (float)far); RenderSettings.fog = false; // the game's own haze stands in for it
        }

        void BuildWorld()
        {
            SetLook("meadow"); SetField(Battle.Map);


            zoneMark = new GameObject("Zone").transform; zoneMark.gameObject.AddComponent<MeshFilter>(); // the set-up zone's edge
            var zr = zoneMark.gameObject.AddComponent<MeshRenderer>(); zr.sharedMaterial = Materials.Body(); zr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ShowZone();

            Light sun = null;
            foreach (var l in InScene<Light>()) if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null) { sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; }
            this.sun = sun; ShadowsOn = PlayerPrefs.GetString(ShadowsKey, "on") != "off"; sun.intensity = 1; sun.color = Color.white; sun.shadowStrength = 1;
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(.45f, -.8f, -.42f)); // behind the player's left shoulder, on the side the camera walks round to: every face turned to it is lit, shadows fall away
            FarShadows(130); LoadEase();

            var cam = Camera.main;
            if (cam == null) cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex(look.SkyBot); cam.nearClipPlane = .3f; cam.farClipPlane = 420; cam.allowMSAA = true;
            rig.Circle(cam, 0);
        }

        /// <summary>The camera goes last, once everyone stands where he stands.</summary>
        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return; float dt = Time.deltaTime;
            bool show = Showing, fight = show || mode == Mode.Battle && battle != null; WatchEase(fight && !show);
            rig.Woods = scenery.Scenery?.Woods; if (show) rig.Stage(cam, stageX, stageAt, dt, showX, showZ, showWide, 238, 12); // his face is to be seen
            else if (fight)
            {
                if (pace.Decided && !pace.Done && battle.LastFall is (double fx, double fz)) rig.Near(cam, fx, 0, fz, 3, 8.5f, 2.6f, dt, true); // the last blow, close by
                else if (follow != null) rig.Near(cam, follow.X, Math.Max(0, Math.Min(follow.Y, 5)), follow.Z, 2.4 + follow.R, 8, 3.4f, dt); else rig.Fight(cam, battle, pace.Done, resultTo, resultX, dt);
            }
            else if (mode == Mode.Place) rig.Zones(cam, Battle.Map, cardsAt, dt); else rig.Stage(cam, mode == Mode.Options ? .5f : stageX, mode == Mode.Options ? .84f : stageAt, dt, 0, 0, (float)Diorama.Far);
            scenery.Tick(cam.transform.position); weather.Step(look, Battle.Map, fight && !show ? dt * Mathf.Min(1, (float)pace.Rate) : dt, cam.transform); party.Step(fight && !show && pace.Paused ? 0 : dt, cam.transform);
            critters.Step(look, Battle.Map, scenery.Scenery, weather.On && !weather.Spared, fight ? flow : dt, fight ? battle : null, mode == Mode.Place ? army.Units : scene); // hares and birds run from the fighters
            StepMarks(dt);
            things.Step(fight ? battle : null, fight ? flow : dt); if (things.Flash > 0 || flashed > 0) Lit(Battle.Map, things.Flash); // the field's own things
            if (fight) { spells.Motion ??= f => figures.TryGetValue(f, out var fig) && fig != null ? fig.Motion : null; spells.Step(battle, flow, cam.transform.position, fxs.Effects, mode == Mode.Codex ? null : muster, Blue.Rgb); } else spells.Clear(); // what flies, grows and burns, and the signs on the fighters
            if (fight) { fxs.Step(battle, flow, cam.transform.position, Blue.Rgb); if (!show) rig.Shake((float)fxs.Effects.Jolt); } else { fxs.Rest(dt, cam.transform.position); if (mode == Mode.Place) rig.Shake((float)fxs.Effects.Jolt); } // sparks, dust, flames
            if (fight) { var eye = cam.transform.position; var on = cam.transform.forward; float ahead = Mathf.Min(40, eye.y / Mathf.Max(.2f, -on.y)); tread.Step(battle.Fighters, Battle.Map, flow, eye.x + on.x * ahead, eye.z + on.z * ahead); Materials.Feet(tread); fxs.Effects.Meadow = meadow; meadow.Step(battle, Battle.Map, flow); Materials.Worn(meadow); } // the grass parts before them, and stays as they left it
            else { if (tread.Count > 0) { tread.Clear(); Materials.Feet(tread); } if (!meadow.Bare) { meadow.Clear(); Materials.Worn(null); } }
            float reach = Mathf.Clamp(Mathf.Ceil(cam.transform.position.y / Mathf.Max(.25f, -cam.transform.forward.y) * .2f) * 10, 50, 130); if (reach != shadowsAt) FarShadows(shadowsAt = reach); // no farther than needed: they are sharper so
        }
        /// <summary>The bright moments of the battle, written over the field.</summary>
        readonly Herald herald = new Herald(); readonly Tread tread = new Tread(); readonly Meadow meadow = new Meadow(); bool shoutsOn = true;
        /// <summary>Where the cards begin while placing, from the top of the screen (0 to 1).</summary>
        float cardsAt = .72f;

        internal static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);
    }
}
