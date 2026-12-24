// Okno pieska: polecenia, ruch, animacje, mysz, potok dla keypada
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

partial class PetForm : Form
{
    public readonly Pet P;
    readonly bool debug;
    readonly float dpi;
    readonly Random rnd = new Random();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 33 };
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly Dictionary<String, Bitmap> src = new Dictionary<String, Bitmap>();
    readonly List<Particle> parts = new List<Particle>();
    bool xmasShown; Canvas cv; Card card; ToolStripMenuItem miHide, miAuto;

    String mode = "idle"; double modeT = 0, modeLen = 4;      // idle, walk, eat, play, bath, happy, sleep, drag, fall
    double x, y, vy, target; bool left, sit; double t;     // x = środek, y = wysokość łap nad ziemią (<0 = w górze)
    double lastTime, saveT, fullT, sayT, needT = 20, partT; String say; int drawnS = -1; long drawnKey; Bitmap bubble; String bubbleFor;
    bool hiddenByUser, hiddenByGame, moved; Point downAt; double grabDx, grabDy;
    static readonly String[] Anims = { "idle", "walk", "sit", "sleep", "eat", "play", "happy", "bath", "sad", "dirty", "run", "pet", "bark", "dig", "sniff", "stretch", "greet", "belly", "carry", "paw",
        "play_slipper", "play_hedgehog", "play_long", "play_deer", "carry_deer", "sleep_deer", "gift", "rummage", "carry_slipper", "carry_hedgehog", "carry_long", "sleep_slipper", "sleep_hedgehog",
        "treat_sausage", "treat_stick", "treat_biscuit", "treat_carrot", "spin", "dead", "blanket", "scared", "tail", "peek", "licked", "noses", "umbrella", "yawn", "pool", "leaves" };
    const int FW = 96, FH = 84, FG = 82; // rozmiar klatki i linia łap
    const String RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public PetForm(Pet p, bool dbg)
    {
        P = p; debug = dbg;
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "JokoPet"; Cursor = Cursors.Hand;
        var asm = Assembly.GetExecutingAssembly();
        foreach (var n0 in Anims) foreach (var n in new[] { n0, "lcd_" + n0 })
            using (var s = asm.GetManifestResourceStream(n + ".png")) using (var b = new Bitmap(s)) src[n] = new Bitmap(b);
        foreach (var k in Toys) foreach (var n in new[] { "toy_" + k.Id, "lcd_toy_" + k.Id, "toy_bed", "lcd_toy_bed", "toy_catbed", "lcd_toy_catbed" }) if (!src.ContainsKey(n))
            using (var s = asm.GetManifestResourceStream(n + ".png")) using (var b = new Bitmap(s)) src[n] = new Bitmap(b);
        foreach (var k in Treats) foreach (var pre in new[] { "", "lcd_" })
            using (var s = asm.GetManifestResourceStream(pre + "toy_" + k.Id + ".png")) using (var b = new Bitmap(s)) src[pre + "item_" + k.Id] = new Bitmap(b);
        Desk.One = P.OneScreen; Desk.Refresh(); var wa = Home;
        x = wa.Left + wa.Width * 0.7;
        LoadXmas(); LoadWorld(); MakeToys();
        if (P.Sleeping) { sleepToy = PickSleepToy(); Doze(); }
        BuildTray();
        timer.Tick += delegate { Tick(); };
    }

    protected override CreateParams CreateParams
    { get { var c = base.CreateParams; c.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8; return c; } } // LAYERED | TOOLWINDOW | NOACTIVATE | TOPMOST
    protected override bool ShowWithoutActivation { get { return true; } }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        lastTime = clock.Elapsed.TotalSeconds; timer.Start();
        Say(Season.NewYear && P.Hunger >= 30 ? "Szczęśliwego Nowego Roku!" : Xmas && P.Hunger >= 30 ? (HasPresent && Season.GiftTime ? "Prezent! Mogę?" : "Wesołych Świąt!") : P.Hunger < 30 ? "Micha pusta…" : DayTime.Night ? "Uaaa… jeszcze nie śpisz?" : DayTime.Morning ? "Dzień dobry!" : "Jestem!", 3);
        ShowToys(); ShowFriend(); ShowSnow(); ShowRain(); Welcome(P.AwayHours); P.Save(); // zapis od razu, żeby ponowne włączenie nie witało drugi raz
        var th = new Thread(PipeLoop) { IsBackground = true }; th.Start();
    }

    void BuildTray()
    {
        tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); tray.Text = "Piesek Yoko"; tray.Visible = true;
        var m = new ContextMenuStrip();
        var sm = new ToolStripMenuItem("Smaczki");
        foreach (var k in Treats) { var id = k.Id; sm.DropDownItems.Add(k.Name, null, delegate { Exec("treat:" + id); }); }
        var tm = new ToolStripMenuItem("Zabawki");
        ToolStripItem deerItem = null; foreach (var k in Toys) { var id = k.Id; deerItem = tm.DropDownItems.Add(k.Name, null, delegate { Exec("play:" + id); }); }
        tm.DropDownItems.Add(new ToolStripSeparator()); tm.DropDownItems.Add("Sprzątnij do skrzynki", null, delegate { Exec("tidy"); });
        var miWalk = new ToolStripMenuItem("Spacer na smyczy", null, delegate { Exec("walkies"); });
        var miToys = new ToolStripMenuItem("Schowaj zabawki", null, delegate { Exec("toys"); });
        var tr = new ToolStripMenuItem("Sztuczki"); foreach (var k0 in TrickIds) { var id = k0; tr.DropDownItems.Add(TrickName(id), null, delegate { Exec("trick:" + id); }); }
        var wr = new ToolStripMenuItem("Szafa"); foreach (var k0 in WearIds) { var id = k0; wr.DropDownItems.Add(id, null, delegate { Exec("wear:" + id); }); }
        var sl = new ToolStripMenuItem("Uśpij", null, delegate { Exec("sleep"); });
        var miFocus = new ToolStripMenuItem("Skupienie, 25 minut", null, delegate { Exec("focus"); });
        miHide = new ToolStripMenuItem("Schowaj pieska", null, delegate { Exec("hide"); });
        var miMeet = new ToolStripMenuItem("Tryb spotkania", null, delegate { Exec("meet"); });
        var miXmas = new ToolStripMenuItem("Świąteczny wystrój", null, delegate { Exec("xmas"); });
        miAuto = new ToolStripMenuItem("Uruchamiaj z Windows", null, delegate
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                if (k.GetValue("JokoPet") == null) k.SetValue("JokoPet", "\"" + Application.ExecutablePath + "\""); else k.DeleteValue("JokoPet", false);
        });
        var miWin = new ToolStripMenuItem("Spacery po okienkach", null, delegate { Exec("windows"); });
        var miCat = new ToolStripMenuItem("Kotek Rudzik", null, delegate { Exec("friend"); });
        
        var miCity = new ToolStripMenuItem("", null, delegate { Exec("city"); }); var miRain = new ToolStripMenuItem("Deszcz", null, delegate { Exec("rain"); });
        var miSnow = new ToolStripMenuItem("Śnieg", null, delegate { Exec("snow"); });
        var season = new ToolStripMenuItem("Pora roku"); var se = new List<ToolStripMenuItem>(); for (int i0 = 0; i0 < 5; i0++) { int i = i0; var q = new ToolStripMenuItem(i == 0 ? "Z kalendarza" : SeasonNames[i - 1], null, delegate { P.SeasonMode = i; P.Save(); }); se.Add(q); season.DropDownItems.Add(q); }
        var ca = new ToolStripMenuItem("Przypominajki"); var miCare = new ToolStripMenuItem("Włączone", null, delegate { Exec("care"); }); ca.DropDownItems.Add(miCare); ca.DropDownItems.Add(new ToolStripSeparator());
        var cm = new List<ToolStripMenuItem>(); foreach (var v0 in new[] { 30, 45, 60, 90 }) { int v = v0; var q = new ToolStripMenuItem("Przerwa co " + v + " minut", null, delegate { P.CareMin = v; rest.Rested(); P.Save(); }) { Tag = v }; cm.Add(q); ca.DropDownItems.Add(q); }
        var miShelf = new ToolStripMenuItem("Półka ze skarbami", null, delegate { Exec("shelf"); });
        var miScreens = new ToolStripMenuItem("Chodzi po wszystkich monitorach", null, delegate { Exec("screens"); });
        var miPrank = new ToolStripMenuItem("Psoty", null, delegate { Exec("pranks"); });
        var miFire = new ToolStripMenuItem("Fajerwerki", null, delegate { Exec("fire"); });
        var miSound = new ToolStripMenuItem("Dźwięki", null, delegate { Exec("sound"); });
        var miLcd = new ToolStripMenuItem("Styl retro LCD", null, delegate { Exec("skin"); });
        // układ: na wierzchu tylko to, czego używa się co chwilę, reszta w grupach takich samych jak na keypadzie
        Func<String, String, ToolStripItem> act = (name, cmd) => new ToolStripMenuItem(name, null, delegate { Exec(cmd); });
        Func<String, ToolStripItem[], ToolStripMenuItem> group = (name, items) => { var q = new ToolStripMenuItem(name); q.DropDownItems.AddRange(items); return q; };
        tm.DropDownItems.Add(miToys);
        m.Items.AddRange(new ToolStripItem[]
        {
            group("Opieka", new[] { act("Nakarm", "feed"), act("Wykąp", "bath"), sl, act("Pogłaszcz", "pet"), act("Zawołaj do kursora", "call") }), sm, tm,
            group("Zabawy", new[] { tr, miWalk, act("Chowany", "seek"), act("Razem z Rudzikiem", "duet"), act("Na okienko / na ziemię", "window") }), wr,
            new ToolStripSeparator(), miFocus, miMeet, miHide, new ToolStripSeparator(),
            group("Świat", new ToolStripItem[] { miCity, miRain, miSnow, season, new ToolStripSeparator(), miShelf, miFire, miXmas }),
            group("Ustawienia", new ToolStripItem[] { ca, miPrank, miSound, miCat, new ToolStripSeparator(), miWin, miScreens, miLcd, new ToolStripSeparator(), act("Dzień Yoko…", "home"), miAuto }),
            new ToolStripSeparator(), act("Zamknij", "quit"),
        });
        m.Opening += delegate
        {
            for (int i = 0; i < TrickIds.Length; i++) { int s = Skill(TrickIds[i]); tr.DropDownItems[i].Text = TrickNames[i] + (s < Lessons ? " (" + s + " z " + Lessons + ")" : ""); }
            for (int i = 0; i < WearIds.Length; i++) { var q = (ToolStripMenuItem)wr.DropDownItems[i]; bool ok = P.Level >= WearLevel[i]; q.Enabled = ok; q.Checked = P.Wear == WearIds[i]; q.Text = WearNames[i] + (ok ? "" : " (od poziomu " + WearLevel[i] + ")"); }
            miFire.Checked = Booming; miFocus.Checked = Focusing; miFocus.Text = Focusing ? "Skupienie, jeszcze " + FocusMinutes + " min" : "Skupienie, 25 minut"; miCat.Checked = !P.NoFriend; miSnow.Checked = SnowOn; miRain.Checked = RainOn; miCity.Text = P.City == "" ? "Pogoda z miasta…" : "Pogoda: " + P.City + "…"; for (int i = 0; i < 5; i++) se[i].Checked = P.SeasonMode == i; miCare.Checked = !P.NoCare; foreach (var q in cm) q.Checked = (int)q.Tag == P.CareMin;
            miShelf.Checked = ShelfOn; miShelf.Text = "Półka ze skarbami (" + FindKinds + " z " + Finds.Length + ")"; miPrank.Checked = !P.NoPranks; miScreens.Checked = !P.OneScreen; miScreens.Visible = Screen.AllScreens.Length > 1; miWalk.Text = Leashed ? "Koniec spaceru" : "Spacer na smyczy"; miSound.Checked = !P.Mute;
            miWin.Checked = !P.NoWindows; miMeet.Checked = meeting; miXmas.Checked = Xmas; deerItem.Visible = P.Deer;
            miLcd.Checked = P.Lcd; miToys.Text = P.ToysAway ? "Rozłóż zabawki" : "Schowaj zabawki";
            sl.Text = P.Sleeping ? "Obudź" : "Uśpij"; miHide.Text = hiddenByUser ? "Pokaż pieska" : "Schowaj pieska";
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) miAuto.Checked = k != null && k.GetValue("JokoPet") != null;
        };
        tray.ContextMenuStrip = m;
        tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) { if (meeting) Exec("meet"); else if (hiddenByUser) Exec("hide"); else Exec("call"); } };
    }

    // ---- polecenia (karta, zasobnik, keypad) ----
    public void Exec(String cmd)
    {
        bool busy = mode == "drag" || mode == "fall";
        if (meeting && cmd != "meet" && cmd != "quit" && cmd != "show" && !(debug && cmd == "log")) return; // na spotkaniu nic jej nie wywoła
        if (Seeking && !Harmless(cmd)) { bool bait = cmd.StartsWith("treat:"); EndSeek(); if (bait) Say("Smaczek?!", 2); } // smaczek wywabia ją z kryjówki
        switch (cmd)
        {
            case "seek": if (Away) Exec("show"); ToggleSeek(); break;
            case "fire": ToggleFire(); break;
            case "meet": ToggleMeeting(); break;
            case "xmas": ToggleXmas(); break;
            case "gift": OpenPresent(); break;
            case "tidy": Tidy(); break;
            case "window": ToggleWindow(); break;
            case "focus": ToggleFocus(25 * 60); break;
            case "sound": ToggleSound(); break;
            case "snow": ToggleSnow(); break;
            case "friend": ToggleFriend(); break;
            case "walkies": if (Away) Exec("show"); ToggleWalk(); break;
            case "shelf": ToggleShelf(); break;
            case "rain": ToggleRain(); break;
            case "season": SeasonNow(); break;
            case "screens": P.OneScreen = !P.OneScreen; Desk.One = P.OneScreen; Desk.Refresh(); if (hop != null || ledge != null) { hop = null; ledge = null; Mode("fall", 1e9); y = Math.Min(0, y); } KeepOnDesk(); if (!P.Sleeping) Say(P.OneScreen ? "Zostaję na głównym!" : "Idę zwiedzać!", 3); break;
            case "care": ToggleCare(); break;
            case "pranks": TogglePranks(); break;
            case "city": BeginInvoke(new Action(AskCity)); break;
            case "home": BeginInvoke(new Action(AskHome)); break;
            case "duet": Together(); break;
            case "windows": P.NoWindows = !P.NoWindows; if (P.NoWindows && ledge != null) { HopDown(); if (!P.Sleeping) Mode("idle", 4); } break;
            case "show": if (meeting) ToggleMeeting(); if (hiddenByUser) Exec("hide"); break;
            case "hide": hiddenByUser = !hiddenByUser; EndSeek(); if (hiddenByUser && card != null) card.Close(); ApplyVisible(); break;
            case "toys": P.ToysAway = !P.ToysAway; if (mode == "fetch" || mode == "tobed" || mode == "rummage") Mode("idle", 3); ShowToys(); break;
            case "skin": P.Lcd = !P.Lcd; break;
            case "quit": P.Save(); tray.Visible = false; Application.Exit(); break;
            case "feed":
                if (busy) break; Wake(); // karmienia nigdy nie odmawia
                if (P.Hunger >= 96) { Say("Uff, brzuszek pełny!", 2.5); break; }
                if (mode != "eat") { if (P.Hunger < 70) Good("feed"); Reward(P.Hunger); Mode("eat", 6); } break;
            case "play":
                Play(null); break;
            case "bath":
                if (busy) break; Wake();
                if (P.Clean >= 96) { Say("Przecież lśnię!", 2.5); break; }
                if (mode != "bath") { if (P.Clean < 70) Good("bath"); Reward(P.Clean); Mode("bath", 7); } break;
            case "sleep":
                if (busy) break;
                if (P.Sleeping) { Wake(); Say("Uaaa… dzień dobry!", 2.5); }
                else if (P.Energy >= 97) Say("Nie chce mi się spać!", 2.5);
                else if (!GoingToSleep) GoSleep(0);
                break;
            case "pet": Stroke(); break;
            case "call":
                if (hiddenByUser) Exec("hide");
                if (busy || Refuses(P.Fun)) break; Wake(); zoom = 0;
                target = Ground(Cursor.Position.X); called = true; Mode("run", 1e9); break;
            case "nap": // kafelek Energia: usypia, ale nigdy nie budzi
                if (P.Sleeping) Say("Zzz… " + (int)P.Energy + "%", 2); else Exec("sleep"); break;
            default:
                if (cmd.StartsWith("treat:") && FindTreat(cmd.Substring(6)) != null) DropTreat(cmd.Substring(6));
                if (cmd.StartsWith("trick:")) AskTrick(cmd.Substring(6));
                if (cmd.StartsWith("wear:")) Dress(cmd.Substring(5));
                if (debug && cmd.StartsWith("focus:")) ToggleFocus(double.Parse(cmd.Substring(6)));
                if (debug && cmd.StartsWith("clock:")) { var a = cmd.Split(':'); Season.Shift = new DateTime(DateTime.Now.Year, int.Parse(a[1]), int.Parse(a[2]), int.Parse(a[3]), int.Parse(a[4]), int.Parse(a[5])) - DateTime.Now; }
                if (debug && cmd == "found") Found(); if (debug && cmd == "peekon") { peeking = true; spotSeen = 5; showT = 4; } if (debug && cmd.StartsWith("hideat:")) { var k = cmd.Substring(7); for (int i = 0; i < 200; i++) { var h = PickSpot(); if ((h.Thing != null ? h.Thing.Id : h.H != IntPtr.Zero ? "win" : "floor") == k) { spot = h; break; } } seek = "hidden"; mode = "seek"; sink = Deep; showT = 0; ledge = null; hop = null; peeking = false; } if (debug && cmd.StartsWith("seekt:")) seekT = double.Parse(cmd.Substring(6));
                if (debug && cmd.StartsWith("duet:")) { if (cmd == "duet:cuddle") { cuddleOdds = 1; } else if (cmd == "duet:half") shareOdds = 1; else if (cmd.StartsWith("duet:bed")) { StartDuet("bed"); kicks = cmd == "duet:bed1" ? 1 : 2; } else StartDuet(cmd.Substring(5)); }
                if (debug && cmd.StartsWith("sky:")) { var a = cmd.Split(':'); NewSky(Forecast.Kind(int.Parse(a[1])), double.Parse(a[2])); }
                if (debug && cmd.StartsWith("desk:")) { var l = new List<Rectangle>(); foreach (var q in cmd.Substring(5).Split('/')) { var a = Array.ConvertAll(q.Split(':'), int.Parse); l.Add(new Rectangle(a[0], a[1], a[2], a[3])); } Desk.Force = l; Desk.Refresh(); }
                if (debug && cmd.StartsWith("menu:")) { var mm = tray.ContextMenuStrip; mm.AutoClose = false; mm.Show(1500, 300); int mi = int.Parse(cmd.Substring(5)); foreach (ToolStripItem q in mm.Items) if (q is ToolStripMenuItem) ((ToolStripMenuItem)q).HideDropDown(); if (mi >= 0) ((ToolStripMenuItem)mm.Items[mi]).ShowDropDown(); else { mm.AutoClose = true; mm.Close(); } }
                if (debug && cmd.StartsWith("goto:")) { Calm(); target = Clamp(double.Parse(cmd.Substring(5))); Mode("run", 1e9); }
                if (debug && cmd.StartsWith("mouse:")) { var a = cmd.Split(':'); mouseTest = new Point(int.Parse(a[1]), int.Parse(a[2])); }
                if (debug && cmd.StartsWith("skycity:")) { P.City = cmd.Substring(8); var a = Forecast.Place(P.City); if (a == null) P.City = "brak"; else { P.Lat = a[0]; P.Lon = a[1]; skyAt = 0; } }
                if (debug && cmd.StartsWith("idle:")) idleForce = double.Parse(cmd.Substring(5)); if (debug && cmd.StartsWith("worked:")) { rest.Work = double.Parse(cmd.Substring(7)); rest.Told = 0; } if (debug && cmd == "thirsty") rest.Drink = Rest.Water;
                if (debug && cmd.StartsWith("battery:")) Battery(true, true, int.Parse(cmd.Substring(8)) / 100f); if (debug && cmd.StartsWith("homeis:")) { P.Home = cmd.Substring(7); P.HomeSeen = 0; } if (debug && cmd == "cakeclick") EatCake();
                if (debug && cmd.StartsWith("treasure:")) Treasure(cmd.Substring(9)); if (debug && cmd == "mudclick" && mud.Count > 0) Wipe(mud[0]); if (debug && cmd == "stroke") Stroke(); if (debug && cmd.StartsWith("seasonis:")) P.SeasonMode = int.Parse(cmd.Substring(9));
                if (debug && cmd == "steal") Steal(); if (debug && cmd == "tag") Start("tag");
                if (debug && cmd.StartsWith("learn:")) P.Tricks[cmd.Substring(6)] = 3;
                if (cmd.StartsWith("play:") && FindToy(cmd.Substring(5)) != null) Play(cmd.Substring(5));
                if (debug && cmd.StartsWith("fetch:")) { var a = cmd.Split(':'); Fetch(a[1], a[2]); }
                if (debug && cmd.StartsWith("nap:")) { sleepToy = cmd.Substring(4); planNap = 0; Fetch(sleepToy, "sleep"); }
                if (debug && cmd.StartsWith("fling:")) { var a = cmd.Split(':'); var w = Win(a[1]); w.Y = -200; w.Fling(double.Parse(a[2]), double.Parse(a[3])); }
                if (debug && cmd == "log") { var l = new List<String>(); foreach (var w in AllThings()) l.Add(w.Id + " x=" + (int)w.X + " y=" + (int)w.Y + (w.Visible ? " widac" : " ukryta") + (w.Held ? " trzyma" : "") + (w.Boxed ? " w skrzynce" : "")); File.WriteAllText(Path.Combine(Path.GetTempPath(), "yoko_toys.txt"), "{krawedzie " + FindLedges().Count + "} " + (ledge != null ? "[okienko " + (int)y + "] " : hop != null ? "[skok " + (int)y + "] " : y < 0 ? "[w gorze " + (int)y + "] " : "") + mode + (duet != "" ? ":" + duet + dP + "/" + kicks : "") + " x=" + (int)x + (left ? " <- " : " -> ") + String.Join("; ", l) + "; kot " + (cat == null ? "brak" : cat.Mode + " x=" + (int)cat.X + (cat.Loot != null ? " z klapkiem" : "") + (cat.Visible ? " widac" : " ukryty")) + "; dzwieki " + Sound.Played + " " + Sound.Last + "; niebo " + sky + " " + degrees.ToString("0.0") + (skyErr == "" ? "" : " blad " + skyErr) + "; deszcz " + (Raining ? rain.Hits.ToString() : "nie") + "; snieg " + (Snowing ? snow.Settled + "/" + snow.OnGround : "nie") + "; skupienie " + (int)focusLeft + "; ognie " + (Booming ? fire.Fired + "/" + fire.Alive : "nie") + " strach " + (int)fear + "; chowany " + (Seeking ? seek + " " + (int)seekT + "s zanurzenie " + (int)sink + (spot == null ? "" : spot.Thing != null ? " za " + spot.Thing.Id : spot.H != IntPtr.Zero ? " okno " + spot.H : " dol ekranu") : "nie") + "; mowi " + say); }
                if (debug && cmd.StartsWith("date:")) { var a = cmd.Split(':'); Season.Force = new DateTime(2026, int.Parse(a[1]), int.Parse(a[2])); ShowToys(); }
                if (debug && cmd.StartsWith("only:")) { only.Clear(); foreach (var q in cmd.Substring(5).Split(',')) only.Add(new IntPtr(long.Parse(q))); seenAt = -9; }
                if (debug && cmd.StartsWith("dropat:")) { var a = cmd.Split(':'); ledge = null; hop = null; x = double.Parse(a[1]); y = double.Parse(a[2]) - Work.Bottom; vy = 0; Mode("fall", 1e9); }
                if (debug && cmd == "boxclick") box.Clicked(box);
                if (debug && cmd.StartsWith("put:")) { var w = Win(cmd.Substring(4)); w.Put(box.X + 10, -150 * S); }
                if (debug && cmd.StartsWith("throwat:")) { var w = Win(cmd.Substring(8)); w.Put(box.X - 700, -60); w.Vy = -1400 * dpi; w.Vx = 700 / 1.05; w.Kick(); }
                if (debug && cmd == "pull") box.TestPull();
                if (debug && cmd == "card") ShowCard();
                if (debug && cmd == "sim") Simulate();
                if (debug && cmd.StartsWith("do:")) { P.Sleeping = false; Start(cmd.Substring(3)); }
                if (debug && cmd.StartsWith("set:"))
                {
                    var a = cmd.Substring(4).Split('='); double v = double.Parse(a[1], CultureInfo.InvariantCulture);
                    if (a[0] == "hunger") P.Hunger = v; if (a[0] == "fun") P.Fun = v; if (a[0] == "energy") P.Energy = v; if (a[0] == "clean") P.Clean = v; if (a[0] == "xp") P.Xp = v;
                    if (a[0] == "hours") P.Advance(v); if (a[0] == "hour") DayTime.Force = (int)v; P.T.Set(a[0], v); if (a[0] == "trust") P.B.Trust = v; if (a[0] == "away") Welcome(v);
                }
                break;
        }
        if (cmd != "state" && cmd != "quit") P.Save();
    }

    // doświadczenie tylko za spełnianie prawdziwych potrzeb – nie da się nabijać klikaniem
    void Reward(double stat) { int l = P.Level; P.Xp += Math.Max(0, 90 - stat) / 6; if (P.Level > l) LevelUp(); }
    void LevelUp() { var w = Unlocked(P.Level - 1, P.Level); Say("Rosnę! Poziom " + P.Level + "!" + (w == null ? "" : " Nowy dodatek: " + w.ToLower() + "!"), 4); Burst("heart", 8); }
    void Wake() { if (P.Sleeping) { P.Sleeping = false; calmUntil = t + 60; Mode("wake", 0.8); } }

    // po wyłączeniu albo odłączeniu monitora wszyscy wracają tam, gdzie jest ekran
    void KeepOnDesk() { x = Clamp(x); target = Clamp(target); foreach (var w in AllThings()) w.Kick(); if (cat != null) cat.X = Math.Max(Desk.Left + 34 * S, Math.Min(Desk.Right - 34 * S, cat.X)); }
    double petCool;
    void Stroke()
    {
        if (P.Sleeping) { Burst("heart", 1); return; }
        if (mode == "scare" || mode == "toblanket" || mode == "blanket") { Soothe(); return; }
        if (mode == "ask") { Exec("play"); return; }
        if (mode == "remind" && remindAt >= 0) { Reminded(); return; } if (t < offerUntil) { ToggleWalk(); return; }
        bool fresh = (P.B.Now() - P.B.LastTouch).TotalMinutes > 10;
        Burst("heart", 3); Good("pet"); if (t < calmUntil) { calmUntil = 0; Good("wake"); }
        if (mode == "dig") { if (!cheered) { cheered = true; P.B.Played("dig"); Good("dig"); } return; }
        if (t > petCool) { petCool = t + 20; Reward(P.Fun); P.Add(0, 6, 0, 0); P.T.Social = Traits.C(P.T.Social + 0.3); }
        if (mode == "idle" || mode == "perch" || mode == "walk" || mode == "run" || mode == "wake" || mode == "pet" || mode == "sniff" || mode == "bark" || mode == "stretch" || mode == "puzzled") Mode(PetReaction(fresh), 0);
    }

    void Mode(String m, double len) { if (held != null && !Holds(m, sleepToy)) Drop(); bool wasGift = mode == "gift" || mode == "rummage"; if (m != "play" && m != "carry") solo = false; mode = m; modeT = 0; modeLen = len > 0 ? len : m == "greet" ? 1.8 : m == "belly" ? 4.5 : m == "paw" ? 3 : 1.9; if (m == "idle") { sit = len > 5 && rnd.Next(3) > 0; if (sit) modeLen += 2; } if (wasGift) ShowToys(); }
    void Say(String s, double len) { say = s; sayT = len; }
    // całkowita skala = równe piksele; szczeniak ma 2x, od 5. poziomu 3x
    int S { get { return Math.Max(1, (int)Math.Round((P.Level < 5 ? 2 : 3) * dpi)); } }
    double Cell { get { return FH * S; } }
    double Clamp(double v) { if (ledge != null) return Within(ledge, v, Edge); var wa = Work; double m = Cell * 0.5; return Math.Max(wa.Left + m, Math.Min(wa.Right - m, v)); }
    void Burst(String k, int n)
    {
        for (int i = 0; i < n; i++)
            parts.Add(new Particle { Kind = k, X = (rnd.NextDouble() - 0.5) * Cell * 0.8, Y = -Cell * (0.6 + rnd.NextDouble() * 0.3), Vx = (rnd.NextDouble() - 0.5) * 40, Vy = -50 - rnd.NextDouble() * 40, Max = 1.2 + rnd.NextDouble() * 0.6 });
    }

    // ---- pętla ----
    void Tick()
    {
        double now = clock.Elapsed.TotalSeconds, real = now - lastTime; lastTime = now;
        double dt = Math.Min(real, 0.1); t += dt; modeT += dt;
        if (!meeting) P.Advance(Math.Min(real, 36000) / 3600); // po uśpieniu komputera liczymy realny czas

        if ((saveT += real) > 60) { saveT = 0; P.Save(); }
        if ((fullT += real) > 1)
        {
            Desk.Refresh(); double sec = fullT; fullT = 0; CareTick(sec); SkyTick(sec); MudTick(sec); PartyTick(sec); int st; bool g = W.SHQueryUserNotificationState(out st) == 0 && (st == 3 || st == 2);
            if (g != hiddenByGame) { hiddenByGame = g; ApplyVisible(); }
            MidnightTick();
            if (Xmas != xmasShown) { xmasShown = Xmas; ShowToys(); } // zaczął się albo skończył sezon
        }
        if (sayT > 0 && (sayT -= dt) <= 0) say = null;

        if (real > 4 * 3600) Welcome(real / 3600); // komputer był uśpiony
        FocusTick(real); SeekTreat(); Behave(dt); if (ledge != null) y = Lift0(ledge); rise = step.Update(x, ledge == null && hop == null && y == 0 && mode != "drag" && mode != "fall" && mode != "seek", dt, S); if (!meeting) CatTick(dt); SoundTick(dt); SnowTick(dt); RainTick(dt); WalkTick(); FireTick(dt);
        foreach (var w in treats) w.Step(dt, S, P.Lcd);
        bed.Step(dt, S, P.Lcd); tree.Step(dt, S, P.Lcd); present.Step(dt, S, P.Lcd); box.Step(dt, S, P.Lcd); shelf.Step(dt, S, P.Lcd); if (cake != null) cake.Step(dt, S, P.Lcd); CatchToys(); foreach (var w in toys) w.Step(dt, S, P.Lcd);
        for (int i = parts.Count - 1; i >= 0; i--) { var q = parts[i]; q.Life += dt; q.X += q.Vx * dt; q.Y += q.Vy * dt; if (q.Life > q.Max) parts.RemoveAt(i); }
        if (!Away) Render();
        bool calm = hop == null && !step.Active && (mode == "idle" || mode == "perch" || mode == "sleep") && parts.Count == 0 && say == null;
        int iv = Away ? 500 : ToysMoving || cat != null && cat.Moving || hop != null || step.Active || ledgeMoving ? 15 : Seeking ? 25 : Snowing || Raining || Booming ? 30 : calm ? 80 : mode == "sleep" && say == null ? 60 : 25; if (timer.Interval != iv) timer.Interval = iv;
    }

    void Behave(double dt)
    {
        if (mode == "drag") { ledge = null; hop = null; }
        if (hop != null) { BehaveHop(dt); modeT -= dt; return; }
        if (ledge != null && !HoldLedge(dt)) return;
        if (ledge != null && OnGroundOnly) { HopDown(); return; }
        switch (mode)
        {
            case "idle":
                if (BlanketTime) { ToBlanket(); break; }
                if (WatchCursor(dt)) break;
                if (P.Energy < 8) { GoSleep(0); break; }
                if ((needT -= dt) <= 0)
                {
                    needT = 150 + rnd.NextDouble() * 120;
                    String s = P.Hunger < 25 ? "Burczy mi w brzuszku…" : P.Energy < 20 ? "Oczka mi się kleją…" : P.Clean < 30 ? "Przydałaby się kąpiel…" : P.Fun < 25 ? "Pobawisz się ze mną?" : null;
                    if (s != null) Say(s, 4);
                }
                if (modeT > modeLen)
                {
                    if (Sad) Mode("idle", 6);
                    else Start(Choose());
                }
                break;
            case "walk": case "run":
                double sp = (mode == "run" ? 230 : 27) * S * dt, d = target - x;
                left = d < 0;
                if (Math.Abs(d) <= sp) { x = target; Arrived(); }
                else x += Math.Sign(d) * sp;
                break;
            case "fetch": BehaveFetch(dt); break;
            case "hunt": BehaveHunt(dt); break;
            case "treat": BehaveTreat(dt); break;
            case "climb": BehaveClimb(dt); break;
            case "perch": if (modeT > modeLen) Mode("stretch", 2.3); break;
            case "tag": BehaveTag(dt); break;
            case "duet": BehaveDuet(dt); break;
            case "flakes": BehaveFlakes(); break;
            case "leash": BehaveLeash(dt); break; case "remind": BehaveRemind(dt); break; case "mud": BehaveMud(dt); break; case "snatch": BehaveSnatch(dt); break;
            case "pool": case "leaves": case "butterfly": BehaveSeason(dt); break; case "yawn": case "sad": if (modeT > modeLen) Mode("idle", Pause()); break;
            case "trick": case "puzzled": if (modeT > modeLen) { if (mode == "trick") Burst("heart", 2); Mode("idle", mode == "trick" ? Pause() : 8); } break;
            case "scare": case "toblanket": case "blanket": BehaveFear(dt); break;
            case "seek": BehaveSeek(dt); break;
            case "togift": BehaveToGift(dt); break;
            case "gift": BehaveGift(); break;
            case "rummage": BehaveRummage(dt); break;
            case "eat": P.Add(40 * dt / modeLen, 0, 0, -3 * dt / modeLen); Done(); break;
            case "play": P.T.Lazy = Traits.C(P.T.Lazy - 0.04 * dt); P.Add(-3 * dt / modeLen, (solo ? 14 : toy == "slipper" ? 50 : 40) * dt / modeLen, -7 * dt / modeLen, -7 * dt / modeLen); Done(); break;
            case "bath":
                P.Clean = Math.Min(100, P.Clean + 110 * dt / modeLen);
                if ((partT -= dt) <= 0) { partT = 0.25; Burst("bubble", 1); }
                Done(); break;
            case "happy": if (modeT > modeLen) Mode("idle", 3 + rnd.NextDouble() * 6); break;
            case "wake": if (modeT > modeLen) Mode("stretch", 2.3); break;
            case "bark": case "dig": case "sniff": case "stretch": case "carry": case "tobed": case "ask": case "greet": case "belly": case "paw": BehaveNew(dt); break;
            case "pet": if (modeT > modeLen) Mode("idle", 3 + rnd.NextDouble() * 6); break;
            case "sleep":
                if ((partT -= dt) <= 0) { partT = 2.2; parts.Add(new Particle { Kind = "z", X = Cell * (left ? -0.35 : 0.35), Y = -Cell * 0.55, Vx = 12, Vy = -26, Max = 2.4 }); }
                if (!P.Sleeping) Mode("idle", 2);
                else if (Focusing) break;
                else if (P.Energy >= 99.5 || napT > 0 && (napT -= dt) <= 0) { Wake(); Say("Dobra drzemka!", 3); }
                break;
            case "fall":
                vy += 2600 * dpi * dt; double y0 = y; y += vy * dt;
                if (LandOn(y0, y)) { if (P.Sleeping) Mode("sleep", 1e9); else Mode("idle", 4); break; }
                if (y >= 0) { y = 0; vy = 0; if (P.Sleeping) Mode("sleep", 1e9); else if (scared) Fright(); else Mode("idle", 2); scared = false; }
                break;
        }
        if (mode != "drag" && mode != "seek") x = Clamp(x);
    }
    void Done() { if (modeT > modeLen) { if (solo) { Mode("idle", Pause()); return; } if (mode == "play") { P.B.Played("ball"); Good("play"); if (accepted) Good("accept"); accepted = false; } Burst("heart", 4); Mode("happy", 1.32); P.Save(); } }
    bool Sad { get { return P.Hunger < 20 || P.Fun < 20 || P.Energy < 14; } }

    // --- wybór klatki ---
    static int Loop(double t, params double[] fd) // pary: klatka, czas
    {
        double sum = 0; for (int i = 1; i < fd.Length; i += 2) sum += fd[i];
        t %= sum; for (int i = 0; i < fd.Length; i += 2) { if (t < fd[i + 1]) return (int)fd[i]; t -= fd[i + 1]; }
        return (int)fd[0];
    }
    public String Sprite { get { int f; return Anim(out f); } }
    readonly Stepper step = new Stepper(); double rise; // przeskok na monitor z inną podłogą
    String Anim(out int f)
    {
        if (step.Active && held == null && !P.Sleeping && mode != "treat") { double q = step.Phase; f = q < .2 ? 1 : q < .5 ? 2 : q < .8 ? 3 : 4; return "happy"; }
        if (hop != null) { if (P.Sleeping) { f = 4; return "sleep"; } if (held != null && mode == "carry") { f = 2; return With("carry"); } f = HopFrame(); return "happy"; }
        switch (mode)
        {
            case "fetch": f = (int)(modeT * (FetchRuns ? 15 : 9)) % 6; return FetchRuns ? "run" : "walk";
            case "hunt": f = (int)(modeT * 15) % 6; return "run";
            case "climb": f = (int)(modeT * (ClimbRuns ? 15 : 9)) % 6; return ClimbRuns ? "run" : "walk";
            case "perch": f = modeT < 0.3 || modeLen - modeT < 0.3 ? 0 : Loop(modeT, 1, 3.2, 2, .16, 1, 2.1, 0, 1.4); return "sleep";
            case "duet": return DuetAnim(out f);
            case "tag": f = (int)(modeT * 15) % 6; return "run";
            case "leash": return LeashAnim(out f); case "remind": case "yawn": return CareAnim(out f); case "pool": case "leaves": case "butterfly": return SeasonAnim(out f);
            case "mud": f = (int)(modeT * 11) % 6; return "walk"; case "snatch": f = (int)(modeT * (grabbed ? 11 : 15)) % 6; return grabbed ? "walk" : "run"; case "sad": f = Loop(modeT, 0, .6, 1, .4, 3, 1, 4, .5); return "sad";
            case "flakes": f = Loop(modeT, 0, .1, 1, .09, 2, .1, 3, .12, 4, .1, 5, .15); return "happy";
            case "trick": case "puzzled": return TrickAnim(out f);
            case "scare": case "toblanket": case "blanket": return FearAnim(out f);
            case "seek": return SeekAnim(out f);
            case "togift": f = (int)(modeT * 15) % 6; return "run";
            case "gift": f = GiftFrame(); return "gift";
            case "rummage": f = RummageFrame(); return "rummage";
            case "treat": f = TreatFrame(); return "treat_" + eating.Id;
            case "tobed": f = (int)(modeT * 12) % 6; return "walk";
            case "walk": f = (int)(modeT * 9) % 6; return Raining && ledge == null ? "umbrella" : "walk";
            case "run": f = (int)(modeT * 15) % 6; return "run";
            case "eat": f = modeT < 0.3 ? 0 : modeT > modeLen - 0.7 ? 5 : Loop(modeT - 0.3, 1, .16, 2, .2, 3, .16, 2, .2, 3, .16, 2, .2, 4, .35); return "eat";
            case "play": f = Loop(modeT, 0, .22, 1, .14, 2, .14, 3, .16, 4, .16, 5, .35); if (toy != "ball") f = PlayFrame(); return With("play");
            case "bath": f = Loop(modeT, 0, .3, 1, .18, 2, .18, 3, .18, 2, .18, 3, .18, 4, .25, 5, .35); return "bath";
            case "happy": f = Loop(modeT, 0, .1, 1, .09, 2, .1, 3, .12, 4, .1, 5, .15); return "happy";
            case "pet": f = Loop(modeT, 0, .15, 1, .15, 2, .15, 3, .3, 4, .15, 5, .15); return "pet";
            case "bark": case "dig": case "sniff": case "stretch": case "carry": case "ask": case "greet": case "belly": case "paw": return AnimNew(out f);
            case "sleep": if (sleepToy != "") { f = Loop(modeT, 0, .9, 2, .5, 4, .9, 2, .5); return "sleep_" + sleepToy; }
                f = modeT < 1.6 ? (int)(modeT / 0.4) : Loop(modeT - 1.6, 4, 1.3, 5, 1.3); return "sleep";
            case "wake": f = Math.Max(0, 4 - (int)(modeT / 0.16)); return "sleep";
            case "drag": case "fall":
                if (P.Sleeping) { f = 4; return "sleep"; }
                f = mode == "fall" ? 4 : Loop(t, 2, .25, 3, .25); return "happy";
        }
        if (P.Clean < 30) { f = Loop(modeT, 0, 1.6, 1, .5, 2, .8, 0, .9, 3, .12, 4, .12, 3, .12, 4, .12, 3, .12, 4, .12, 5, .8); return "dirty"; }
        if (Sad) { f = Loop(modeT, 0, 1.4, 1, .5, 2, .4, 3, 1, 4, .4, 5, .7); return "sad"; }
        if (sit)
        {
            if (modeT < 0.5) f = (int)(modeT / 0.125); else if (modeLen - modeT < 0.5) f = Math.Max(0, Math.Min(4, (int)((modeLen - modeT) / 0.125))); else f = Loop(modeT, 4, 2.6, 5, .14, 4, 1.5, 5, .12, 4, .15, 5, .12);
            return "sit";
        }
        f = Loop(modeT, 0, 2.2, 1, .13, 0, 1.5, 3, 1.1, 0, .9, 4, .2, 0, .2, 4, .2, 0, .2, 4, .2, 5, .13); return "idle";
    }

    void Render()
    {
        int s = S, f; var a = Anim(out f); int wx = (int)Math.Round(x), wy = (int)Math.Round(Work.Bottom + y + rise - (mode == "drag" || mode == "seek" ? 0 : LiftAt(x) * Math.Max(0, 1 + y / (90 * dpi))));
        // nic się nie zmieniło – nie rysujemy
        long key = a.GetHashCode() * 31L + f * 7 + wx * 100003L + wy * 1009L + (left ? 1 : 0) + (P.Lcd ? 2 : 0) + Array.IndexOf(WearIds, P.Wear) * 700001L + (Xmas ? 500000009L : 0) + (mode == "seek" ? 77L + (int)sink * 9176213L : 0) + (say == null ? 0 : say.GetHashCode() * 17L);
        if (key == drawnKey && s == drawnS && parts.Count == 0) return;
        drawnKey = parts.Count > 0 ? 0 : key;
        int bk = Math.Max(1, (int)Math.Round(2 * dpi)), room = 30 * bk + 12 * s;
        if (s != drawnS || cv == null) { drawnS = s; if (cv != null) cv.Dispose(); cv = new Canvas(Math.Max(FW * s, 200 * bk), FH * s + room); }
        var g = cv.G; Px.Sharp(g); g.Clear(Color.Transparent);
        int cx = cv.Wd / 2, top = room, by = top + FG * s;
        // cień pod łapkami
        if (mode != "drag" && mode != "fall" && hop == null && !step.Active && mode != "seek")
        { var c = Color.FromArgb(46, 40, 20, 30); int w = mode == "happy" && f > 0 && f < 5 ? 34 : 50; Px.Fill(g, c, cx - (w / 2 + 2) * s, by - s, (w + 4) * s, s); Px.Fill(g, c, cx - w / 2 * s, by, w * s, s); }
        bool flip = left;
        // w kryjówce widać tylko to, co wystaje nad krawędź; łapki przewieszone przez brzeg mogą być niżej
        int hang = mode == "seek" && a == "peek" && f >= 4 ? 8 : 0, down = mode == "seek" ? ((int)sink + (hang > 0 ? hang : 2)) * s : 0;
        var st = g.Save(); if (mode == "seek") { g.SetClip(new Rectangle(0, 0, cv.Wd, by + (sink < 1 ? hang * s : 0))); flip = false; } g.TranslateTransform(cx, top + down); if (flip) g.ScaleTransform(-1, 1);
        g.DrawImage(src[(P.Lcd ? "lcd_" : "") + a], new Rectangle(-FW / 2 * s, 0, FW * s, FH * s), f * FW, 0, FW, FH, GraphicsUnit.Pixel);
        DrawWear(g, a, f, s);
        if (Xmas && !WearsHat) DrawHat(g, a, f, s);
        g.Restore(st);
        if (mode != "drag" && mode != "seek" && !step.Active) foreach (var on in new[] { bed, catBed }) if (LiftOn(on, x) > 0) // przednie futro legowiska zasłania łapki
        {
            var bi = on.Face(P.Lcd); const int rim = 11;
            int bx = (int)Math.Round(on.X) - bi.Width * s / 2 - (wx - cx), gy = Desk.Floor(on.X) - s - rim * s - (wy - by - s);
            g.DrawImage(bi, new Rectangle(bx, gy, bi.Width * s, rim * s), 0, bi.Height - rim, bi.Width, rim, GraphicsUnit.Pixel);
        }
        foreach (var q in parts)
        {
            if (q.Max - q.Life < 0.4 && (int)(q.Life * 16) % 2 == 0) continue; // znikanie mruganiem, jak w starych grach
            var b = Px.Get(q.Kind); int ps = Math.Max(1, q.Kind == "z" ? s - 1 + (int)(q.Life * 0.6) : s);
            g.DrawImage(b, new Rectangle(cx + (int)(q.X / s) * s - b.Width * ps / 2, by + (int)(q.Y / s) * s, b.Width * ps, b.Height * ps), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel);
        }
        if (say != null && (mode != "seek" || seek == "dive"))
        {
            if (bubbleFor != say) { if (bubble != null) bubble.Dispose(); bubble = MakeBubble(say); bubbleFor = say; }
            int hy = top + (a.StartsWith("sleep") ? 28 : a == "blanket" ? 34 : a == "happy" ? 2 : 10) * s - (Xmas && a != "blanket" ? 9 * s : 0);
            g.DrawImage(bubble, new Rectangle(cx - bubble.Width * bk / 2, Math.Max(Math.Max(0, Work.Top - (wy - by - s)), hy - bubble.Height * bk), bubble.Width * bk, bubble.Height * bk), 0, 0, bubble.Width, bubble.Height, GraphicsUnit.Pixel);
        }
        cv.Push(Handle, wx - cx, wy - by - s);
    }

    static Bitmap MakeBubble(String s)
    {
        int w; using (var t = new Bitmap(1, 1)) using (var g = Graphics.FromImage(t)) { Px.Sharp(g); w = (int)Math.Ceiling(g.MeasureString(s, Px.F, 999, StringFormat.GenericTypographic).Width) + 14; }
        var b = new Bitmap(w, 25, PixelFormat.Format32bppPArgb);
        using (var g = Graphics.FromImage(b))
        {
            Px.Sharp(g); Px.Box(g, Px.Ink, Px.Cream, 0, 0, w, 20); Px.Text(g, s, Px.F, Px.Ink, 7, 3, 0);
            for (int i = 0; i < 4; i++) { Px.Fill(g, Px.Ink, w / 2 - 4 + i, 19 + i, 9 - 2 * i, 2); Px.Fill(g, Px.Cream, w / 2 - 3 + i, 19 + i, 7 - 2 * i, 1); }
        }
        return b;
    }

    public static Color BarColor(double v) { return v < 25 ? Color.FromArgb(226, 88, 76) : v < 50 ? Color.FromArgb(236, 170, 72) : Color.FromArgb(126, 190, 112); }

    void ApplyVisible() { Visible = !Away; ShowToys(); ShowFriend(); ShowSnow(); ShowRain(); if (Away) Sound.Stop(); if (!Visible && card != null) card.Close(); }

    // ---- mysz: klik = głaskanie, przeciąganie = noszenie, prawy = karta ----
    protected override void OnMouseDown(MouseEventArgs e)
    { if (e.Button == MouseButtons.Left) { downAt = Cursor.Position; moved = false; grabDx = x - downAt.X; grabDy = Work.Bottom + y - downAt.Y; Capture = true; } }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || Seeking) return;
        var c = Cursor.Position;
        if (!moved && Math.Abs(c.X - downAt.X) + Math.Abs(c.Y - downAt.Y) > 6) { moved = true; Mode("drag", 1e9); }
        if (moved) { x = c.X + grabDx; y = Math.Min(0, c.Y + grabDy - Work.Bottom); }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (Seeking) { Found(); return; }
        if (e.Button == MouseButtons.Right) { ShowCard(); return; }
        if (e.Button != MouseButtons.Left) return;
        if (moved) { moved = false; vy = 0; Mode("fall", 1e9); } else Stroke();
    }
    protected override void OnMouseCaptureChanged(EventArgs e) { if (moved && !Capture) { moved = false; vy = 0; Mode("fall", 1e9); } base.OnMouseCaptureChanged(e); }

    void ShowCard()
    {
        if (card != null) { card.Close(); return; }
        if (Away) return;
        card = new Card(this, Math.Max(1, (int)Math.Round(2 * dpi)));
        var wa = Desk.At(x);
        int cx = (int)Math.Max(wa.Left + 8, Math.Min(wa.Right - card.Width - 8, x - card.Width / 2)), cy = (int)Math.Max(wa.Top + 8, wa.Bottom + y - Cell - card.Height - 14 * dpi);
        card.Location = new Point(cx, cy); card.FormClosed += delegate { card = null; }; card.Show(); card.Activate();
    }

    // ---- potok dla keypada: jedna linia polecenia, w odpowiedzi stan ----
    String State()
    {
        return String.Format(CultureInfo.InvariantCulture, "{0:0};{1:0};{2:0};{3:0};{4};{5:0};{6};{7};{8:0};{9};{10};{11};{12};{13};{14};{15};{16};{17};{18};{19};{20};{21};{22};{23};{24};{25};{26};{27}", P.Hunger, P.Fun, P.Energy, P.Clean, P.Level, P.LevelProgress * 100, Sprite, hiddenByUser ? 1 : 0, P.B.Trust, P.Sleeping ? 1 : 0, meeting ? 1 : 0, Xmas ? 1 : 0, P.Mute ? 1 : 0, Focusing ? FocusMinutes : 0, SnowOn ? 1 : 0, P.NoFriend ? 0 : 1, P.Wear, String.Join(",", Array.ConvertAll(TrickIds, q => Skill(q).ToString())), Booming ? 1 : 0, Seeking ? 1 : 0, RainOn ? 1 : 0, Leashed ? 1 : 0, P.NoCare ? 0 : 1, P.NoPranks ? 0 : 1, Quarter, FindKinds, P.OneScreen ? 1 : 0, Desk.One ? 1 : Desk.Areas.Count);
    }
    void PipeLoop()
    {
        while (true)
        {
            try
            {
                using (var s = new NamedPipeServerStream(Program.PipeName, PipeDirection.InOut, 1))
                {
                    s.WaitForConnection();
                    var r = new StreamReader(s, Encoding.UTF8); var cmd = r.ReadLine();
                    if (cmd != null)
                    {
                        var st = (String)Invoke(new Func<String>(() => { Exec(cmd.Trim()); return State(); }));
                        var b = Encoding.UTF8.GetBytes(st + "\n"); s.Write(b, 0, b.Length); s.WaitForPipeDrain();
                    }
                }
            }
            catch (InvalidOperationException) { return; }
            catch (Exception) { Thread.Sleep(100); }
        }
    }
}
