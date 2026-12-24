namespace Loupedeck.YokoPlugin
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Globalization;
    using System.IO;
    using System.IO.Pipes;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;

    // Stan pieska odczytany z aplikacji JokoPet (potok nazwany "JokoPet")
    internal sealed class PetState
    {
        public Double Hunger, Fun, Energy, Clean, Progress, Trust;
        public Int32 Level = 1;
        public String Sprite = "idle";
        public Boolean Running, Sleeping, Meeting, Xmas, Mute, Snow, Friend, Fire, Seeking, Rain, Walk, Care = true, Pranks = true;
        public Int32 Season = 3;       // 0 = wiosna … 3 = zima
        public Int32 Focus;            // ile minut skupienia zostało
        public String Wear = "";
        public Int32[] Tricks = { 3, 0, 0, 0 }; // siad, łapka, obrót, zdechł pies: zaliczone lekcje
    }

    internal static class PetLink
    {
        public static volatile PetState State = new PetState();

        // Jedna linia z poleceniem, w odpowiedzi stan. Zwraca false, jeśli aplikacja nie działa.
        public static Boolean Ask(String cmd, Int32 timeout)
        {
            try
            {
                using var c = new NamedPipeClientStream(".", "JokoPet", PipeDirection.InOut);
                c.Connect(timeout);
                var b = Encoding.UTF8.GetBytes(cmd + "\n");
                c.Write(b, 0, b.Length);
                c.Flush();
                using var r = new StreamReader(c, Encoding.UTF8);
                var read = r.ReadLineAsync();
                if (!read.Wait(1000) || read.Result == null) return true;
                var p = read.Result.Split(';');
                if (p.Length < 7) return true;
                Double N(Int32 i) => Double.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
                State = new PetState { Hunger = N(0), Fun = N(1), Energy = N(2), Clean = N(3), Level = (Int32)N(4), Progress = N(5), Sprite = p[6], Running = true, Trust = p.Length > 8 ? N(8) : 0, Sleeping = p.Length > 9 && p[9].Trim() == "1", Meeting = p.Length > 10 && p[10].Trim() == "1", Xmas = p.Length > 11 && p[11].Trim() == "1", Mute = p.Length > 12 && p[12] == "1", Focus = p.Length > 13 ? (Int32)N(13) : 0, Snow = p.Length > 14 && p[14] == "1", Friend = p.Length > 15 && p[15] == "1", Wear = p.Length > 16 ? p[16].Trim() : "", Tricks = p.Length > 17 ? Array.ConvertAll(p[17].Split(','), q => Int32.TryParse(q, out var v) ? v : 0) : new[] { 3, 0, 0, 0 }, Fire = p.Length > 18 && p[18].Trim() == "1", Seeking = p.Length > 19 && p[19].Trim() == "1", Rain = p.Length > 20 && p[20] == "1", Walk = p.Length > 21 && p[21] == "1", Care = p.Length <= 22 || p[22] == "1", Pranks = p.Length <= 23 || p[23] == "1", Season = p.Length > 24 ? (Int32)N(24) : 3 };
                return true;
            }
            catch (Exception)
            {
                State = new PetState();
                return false;
            }
        }

        // Naciśnięcie przycisku: jeśli pieska nie ma na pulpicie, uruchamia aplikację
        public static void Send(String cmd) => Task.Run(() =>
        {
            Upgrade();
            if (Ask(cmd, 400)) return;
            if (cmd == "meet") return; // nie ma kogo chować
            try
            {
                var exe = YokoApp.PrepareExe("JokoPet");
                PluginLog.Info($"JokoPet not running, starting {exe}");
                Process.Start(new ProcessStartInfo(exe, $"--cmd={cmd}") { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) });
            }
            catch (Exception ex) { PluginLog.Error(ex, "Cannot start JokoPet"); }
        });

        private static Int32 _upgraded;

        // Po aktualizacji wtyczki na pulpicie może działać stara wersja programu: raz prosimy ją o zamknięcie i włączamy nową
        public static void Upgrade()
        {
            if (Interlocked.Exchange(ref _upgraded, 1) == 1) return;
            try
            {
                if (!YokoApp.IsOutdated("JokoPet", out var running) || running == null) return;
                PluginLog.Info("Old JokoPet is running, replacing it");
                Ask("quit", 500); // zapisuje stan przed zamknięciem
                if (!running.WaitForExit(5000)) { PluginLog.Warning("Old JokoPet did not close"); return; }
                var exe = YokoApp.PrepareExe("JokoPet");
                Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true, WorkingDirectory = Path.GetDirectoryName(exe) });
                for (var i = 0; i < 20 && !Ask("state", 250); i++) Thread.Sleep(100);
            }
            catch (Exception ex) { PluginLog.Warning(ex, "Cannot replace old JokoPet"); }
        }

        public static readonly (String id, String name, String sprite, Int32 frame)[] Items =
        {
            ("feed", "Nakarm", "eat", 2), ("play", "Baw się", "play", 5), ("bath", "Kąpiel", "bath", 3),
            ("sleep", "Drzemka", "sleep", 4), ("call", "Zawołaj", "run", 0), ("hide", "Schowaj / pokaż", "sit", 0), ("window", "Na okienko", "window", 0), ("skin", "Styl LCD", "idle", 0), ("meet", "Spotkanie", "", 0), ("xmas", "Święta", "xmas", 0), ("gift", "Prezent", "gift", 5),
            ("play:slipper", "Klapek", "play_slipper", 3), ("play:hedgehog", "Jeżyk", "play_hedgehog", 5), ("play:long", "Długi jeż", "play_long", 2), ("play:ball", "Piłka", "play", 3), ("play:deer", "Reniferek", "play_deer", 5), ("tidy", "Do skrzynki", "rummage", 1), ("toys", "Schowaj / rozłóż", "carry_slipper", 2),
            ("treat:sausage", "Serdelek", "treat_sausage", 2), ("treat:stick", "Kabanos", "treat_stick", 2), ("treat:biscuit", "Ciasteczko", "treat_biscuit", 2), ("treat:carrot", "Marchewka", "treat_carrot", 2),
            ("trick:sit", "Siad", "sit", 4), ("trick:paw", "Łapka", "paw", 3), ("trick:spin", "Obrót", "spin", 2), ("trick:dead", "Zdechł pies", "dead", 3),
            ("wear:bow", "Różowa kokardka", "!wear_bow", 0), ("wear:bowblue", "Niebieska kokardka", "!wear_bowblue", 0), ("wear:flowers", "Wianek", "!wear_flowers", 0), ("wear:bowgold", "Złota kokardka", "!wear_bowgold", 0),
            ("focus", "Skupienie", "!stat_focus", 0), ("sound", "Dźwięki", "!stat_sound", 0), ("snow", "Śnieg", "!stat_snow", 0), ("fire", "Fajerwerki", "!stat_fire", 0), ("seek", "Chowany", "peek", 4), ("friend", "Rudzik", "cat_idle", 0), ("duet", "Razem", "cat_rub", 2),
            ("walkies", "Spacer", "!stat_walkies", 0), ("shelf", "Półka", "!stat_shelf", 0), ("rain", "Deszcz", "umbrella", 0), ("season", "Pora roku", "season", 0), ("care", "Przypominajki", "!stat_care", 0), ("pranks", "Psoty", "!stat_pranks", 0),
        };

        public static Double Stat(String id, PetState s) => id switch { "feed" => s.Hunger, "play" => s.Fun, "bath" => s.Clean, "sleep" or "nap" => s.Energy, "pet" => s.Trust, _ => id.StartsWith("play:") ? s.Fun : id.StartsWith("treat:") ? s.Hunger : -1 };

        // Kafelki stanu: id, wartość; naciśnięcie robi to, co podnosi dany wskaźnik
        public static readonly (String id, String name, String action)[] Stats =
        {
            ("hunger", "Brzuszek", "feed"), ("fun", "Humor", "play"), ("energy", "Energia", "nap"), ("clean", "Czystość", "bath"), ("bond", "Więź", "pet"),
        };

        public static BitmapColor BarColor(Double v) => v >= 50 ? new BitmapColor(118, 190, 108) : v >= 25 ? new BitmapColor(240, 180, 70) : new BitmapColor(226, 84, 72);

        public static BitmapImage DrawStat(PluginImageSize size, String id, Double v, Boolean running)
        {
            using var bb = new BitmapBuilder(size);
            bb.Clear(BitmapColor.Black);
            bb.SetBackgroundImage(PluginResources.ReadImage($"stat_{id}.png"), true);
            Int32 w = bb.Width, h = bb.Height, x = w / 10, y = h * 86 / 116, gap = Math.Max(1, w / 58), seg = (w - 2 * x - 9 * gap) / 10, bh = h * 14 / 116;
            var c = running ? (id == "bond" ? new BitmapColor(244, 128, 148) : BarColor(v)) : new BitmapColor(120, 110, 112);
            bb.DrawText(running ? $"{Math.Round(v)}" : "–", w / 2, h * 10 / 116, w / 2 - x / 2, h * 44 / 116, c, h * (v >= 99.5 && running ? 26 : 34) / 116);
            var lit = running ? (Int32)Math.Ceiling(v / 10 - 0.05) : 0;
            for (var i = 0; i < 10; i++) bb.FillRectangle(x + i * (seg + gap), y, seg, bh, i < lit ? c : new BitmapColor(62, 50, 54));
            return bb.ToImage();
        }

        // ile minut skupienia zostało
        private static BitmapImage DrawFocus(PluginImageSize size)
        {
            using var bb = new BitmapBuilder(size);
            bb.Clear(BitmapColor.Black);
            bb.DrawText($"{State.Focus}", 0, bb.Height * 12 / 116, bb.Width, bb.Height * 56 / 116, new BitmapColor(255, 246, 230), bb.Height * 50 / 116);
            bb.DrawText("min", 0, bb.Height * 66 / 116, bb.Width, bb.Height * 26 / 116, new BitmapColor(126, 210, 112), bb.Height * 20 / 116);
            return bb.ToImage();
        }

        public static BitmapImage Draw(PluginImageSize size, String sprite, Int32 frame, Double bar)
        {
            if (sprite == "") return YokoApp.Icon(State.Meeting ? "stat_meet_on" : "stat_meet", size);
            if (sprite == "season") (sprite, frame) = State.Season switch { 0 => ("!stat_butterfly", 0), 1 => ("pool", 5), 2 => ("leaves", 4), _ => ("!stat_snow", 0) };
            if (sprite == "!stat_focus" && State.Focus > 0) return DrawFocus(size);
            if (sprite[0] == '!') return YokoApp.Icon(sprite == "!stat_sound" && State.Mute ? "stat_mute" : sprite.Substring(1), size);
            using var bb = new BitmapBuilder(size);
            bb.Clear(BitmapColor.Black);
            var name = sprite == "xmas" ? $"xpet_idle_{frame}.png" : State.Xmas && !sprite.StartsWith("cat_") ? $"xpet_{sprite}_{frame}.png" : $"pet_{sprite}_{frame}.png";
            bb.SetBackgroundImage(PluginResources.ReadImage(name), true);
            if (bar >= 0)
            {
                Int32 w = bb.Width, h = bb.Height, x = w / 10, bw = w - 2 * x, bh = Math.Max(4, h / 14), y = h / 16;
                var c = BarColor(bar);
                bb.FillRectangle(x, y, bw, bh, new BitmapColor(70, 58, 60));
                bb.FillRectangle(x, y, (Int32)(bw * Math.Min(100, bar) / 100), bh, c);
            }
            return bb.ToImage();
        }
    }

    // Pojedyncze akcje do przeciągnięcia na dowolny przycisk
    public class YokoCommand : PluginDynamicCommand
    {
        public YokoCommand() : base()
        {
            this.AddParameter("pet", "Pogłaszcz Yoko", "Yoko");
            foreach (var i in PetLink.Items) this.AddParameter(i.id, i.name, "Yoko");
        }

        protected override void RunCommand(String actionParameter) => PetLink.Send(actionParameter);

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            foreach (var i in PetLink.Items) if (i.id == actionParameter) return PetLink.Draw(imageSize, i.sprite, i.frame, -1);
            return PetLink.Draw(imageSize, "pet", 3, -1);
        }
    }

    // Odświeża podgląd pieska i paski, dopóki menu jest otwarte. Tylko odczyt: samo otwarcie menu nie uruchamia aplikacji.
    internal sealed class PetMenu
    {
        private readonly Action<String> _changed;
        private Timer _timer;
        private Int32 _tick, _busy;
        private String _last = "";

        public PetMenu(Action<String> changed) => this._changed = changed;

        public void Start()
        {
            this.Stop();
            this._last = "";
            this._tick = 0;
            this._timer = new Timer(_ => this.Poll(), null, 100, 400);
        }

        public void Stop()
        {
            this._timer?.Dispose();
            this._timer = null;
        }

        private void Poll()
        {
            if (Interlocked.Exchange(ref this._busy, 1) == 1) return;
            try
            {
                this._tick++;
                if (this._tick == 1) PetLink.Upgrade();
                if (this._tick % 3 == 1) PetLink.Ask("state", 50);
                var s = PetLink.State;
                this._changed("pet");
                var now = $"{(Int32)s.Hunger };{(Int32)s.Fun };{(Int32)s.Energy };{(Int32)s.Clean};{(Int32)s.Trust};{s.Sleeping};{s.Level};{s.Running};{s.Meeting};{s.Xmas};{s.Mute};{s.Focus};{s.Snow};{s.Friend};{s.Fire};{s.Seeking};{s.Rain};{s.Walk};{s.Care};{s.Pranks};{s.Season};{s.Wear};{String.Join(",", s.Tricks)}";
                if (now != this._last)
                {
                    this._last = now;
                    foreach (var i in PetLink.Items) this._changed(i.id);
                    foreach (var i in PetLink.Stats) this._changed("stat:" + i.id);
                }
            }
            catch (Exception ex) { PluginLog.Warning(ex, "JokoPet poll failed"); }
            finally { Interlocked.Exchange(ref this._busy, 0); }
        }

        public static String Name(String id)
        {
            if (id == "pet") return PetLink.State.Running ? $"Yoko, poz. {PetLink.State.Level}" : "Obudź Yoko";
            if (id == "sleep" && PetLink.State.Sleeping) return "Obudź";
            if (id == "meet" && PetLink.State.Meeting) return "Wróć";
            if (id == "focus" && PetLink.State.Focus > 0) return "Zakończ";
            if (id == "fire" && PetLink.State.Fire) return "Zakończ";
            if (id == "seek" && PetLink.State.Seeking) return "Poddaję się";
            if (id == "walkies" && PetLink.State.Walk) return "Koniec spaceru";
            if (id == "care" && !PetLink.State.Care) return "Nie przypomina";
            if (id == "pranks" && !PetLink.State.Pranks) return "Bez psot";
            if (id == "season") return PetLink.State.Season switch { 0 => "Motylek", 1 => "Basenik", 2 => "Liście", _ => "Zima" };
            if (id == "sound" && PetLink.State.Mute) return "Wyciszone";
            if (id.StartsWith("trick:"))
            {
                var n = Array.IndexOf(new[] { "trick:sit", "trick:paw", "trick:spin", "trick:dead" }, id);
                if (n >= 0 && n < PetLink.State.Tricks.Length && PetLink.State.Tricks[n] < 3) foreach (var i in PetLink.Items) if (i.id == id) return $"{i.name} {PetLink.State.Tricks[n]}/3";
            }
            foreach (var i in PetLink.Items) if (i.id == id) return i.name;
            foreach (var i in PetLink.Stats) if ("stat:" + i.id == id) return i.name;
            return id;
        }

        public BitmapImage Image(String id, PluginImageSize size)
        {
            var s = PetLink.State;
            if (id == "pet")
            {
                var frame = !s.Running ? 4 : s.Sprite switch
                {
                    "sleep" => 4 + this._tick / 3 % 2,
                    "sleep_slipper" or "sleep_hedgehog" or "sleep_deer" => this._tick / 3 % 2 * 4,
                    "idle" => this._tick % 8 == 7 ? 1 : 0,
                    "sit" => this._tick % 8 == 7 ? 5 : 4,
                    _ => this._tick % 6,
                };
                return PetLink.Draw(size, s.Running ? s.Sprite : "sleep", frame, -1);
            }
            foreach (var i in PetLink.Stats) if ("stat:" + i.id == id) return PetLink.DrawStat(size, i.id, PetLink.Stat(i.action, s), s.Running);
            foreach (var i in PetLink.Items) if (i.id == id) return PetLink.Draw(size, i.sprite, i.frame, s.Running ? PetLink.Stat(id, s) : -1);
            return PetLink.Draw(size, "idle", 0, -1);
        }
    }

    // Osobny folder "Yoko Tamagotchi". Ekran stanu (3x3, lewy górny róg zajmuje przycisk powrotu):
    //   [powrót]  Yoko     Brzuszek
    //   Humor     Energia  Czystość
    //   Więź      Akcje    Spotkanie
    // "Akcje" to same grupy: Opieka, Smaczki, Zabawki, Zabawy (a w nich Sztuczki), Szafa, Świat, Ustawienia.
    public class YokoFolder : PluginDynamicFolder
    {
        // Każda strona mieści się na jednym ekranie (najwyżej 8 przycisków), a pierwszy zawsze cofa o jeden poziom.
        private static readonly Dictionary<String, String[]> Pages = new()
        {
            ["menu:status"] = new[] { "pet", "stat:hunger", "stat:fun", "stat:energy", "stat:clean", "stat:bond", "menu:actions", "meet" },
            ["menu:actions"] = new[] { "up:menu:status", "menu:care", "menu:treats", "menu:toys", "menu:fun", "menu:wear", "menu:world", "menu:options" },
            ["menu:care"] = new[] { "up:menu:actions", "feed", "bath", "sleep", "pet", "call", "focus" },
            ["menu:treats"] = new[] { "up:menu:actions", "treat:sausage", "treat:stick", "treat:biscuit", "treat:carrot" },
            ["menu:toys"] = new[] { "up:menu:actions", "play:slipper", "play:hedgehog", "play:long", "play:ball", "play:deer", "tidy", "toys" },
            ["menu:fun"] = new[] { "up:menu:actions", "menu:tricks", "walkies", "seek", "duet", "window" },
            ["menu:tricks"] = new[] { "up:menu:fun", "trick:sit", "trick:paw", "trick:spin", "trick:dead" },
            ["menu:wear"] = new[] { "up:menu:actions", "wear:bow", "wear:bowblue", "wear:flowers", "wear:bowgold" },
            ["menu:world"] = new[] { "up:menu:actions", "rain", "snow", "season", "shelf", "fire", "xmas", "gift" },
            ["menu:options"] = new[] { "up:menu:actions", "care", "pranks", "sound", "friend", "skin", "hide" },
        };
        private readonly PetMenu _menu;
        private String _page = "menu:status";

        public YokoFolder()
        {
            this.DisplayName = "Yoko Tamagotchi";
            this.GroupName = "Yoko";
            this._menu = new PetMenu(id => this.CommandImageChanged(id));
        }

        public override PluginDynamicFolderNavigation GetNavigationArea(DeviceType _) => PluginDynamicFolderNavigation.ButtonArea;

        public override Boolean Activate()
        {
            this._page = "menu:status"; // zawsze zaczynamy od stanu
            this._menu.Start();
            return base.Activate();
        }

        public override Boolean Deactivate() { this._menu.Stop(); return base.Deactivate(); }

        public override IEnumerable<String> GetButtonPressActionNames(DeviceType deviceType)
        {
            foreach (var id in Pages[this._page]) yield return this.CreateCommandName(id);
        }

        public override BitmapImage GetButtonImage(PluginImageSize imageSize) => PetLink.Draw(imageSize, "sit", 4, -1);

        public override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => actionParameter switch
        {
            "menu:actions" => "Akcje",
            "menu:care" => "Opieka",
            "menu:treats" => "Smaczki",
            "menu:toys" => "Zabawki",
            "menu:fun" => "Zabawy",
            "menu:tricks" => "Sztuczki",
            "menu:wear" => "Szafa",
            "menu:world" => "Świat",
            "menu:options" => "Ustawienia",
            _ when actionParameter.StartsWith("up:") => "Wstecz",
            _ => PetMenu.Name(actionParameter),
        };

        public override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) => actionParameter switch
        {
            "menu:actions" => YokoApp.Icon("stat_act", imageSize),
            "menu:care" => PetLink.Draw(imageSize, "bath", 3, -1),
            "menu:fun" => PetLink.Draw(imageSize, "happy", 2, -1),
            "menu:toys" => PetLink.Draw(imageSize, "carry_slipper", 0, -1),
            "menu:treats" => PetLink.Draw(imageSize, "treat_sausage", 1, -1),
            "menu:tricks" => PetLink.Draw(imageSize, "paw", 3, -1),
            "menu:wear" => YokoApp.Icon("wear_bow", imageSize),
            "menu:world" => PetLink.Draw(imageSize, "umbrella", 0, -1),
            "menu:options" => YokoApp.Icon("stat_care", imageSize),
            _ when actionParameter.StartsWith("up:") => YokoApp.Icon("back", imageSize),
            _ => this._menu.Image(actionParameter, imageSize),
        };

        public override void RunCommand(String actionParameter)
        {
            if (actionParameter.StartsWith("up:")) actionParameter = actionParameter.Substring(3);
            if (actionParameter.StartsWith("menu:"))
            {
                this._page = actionParameter;
                this.ButtonActionNamesChanged();
                return;
            }
            foreach (var i in PetLink.Stats) if ("stat:" + i.id == actionParameter) { PetLink.Send(i.action); return; }
            PetLink.Send(actionParameter);
        }
    }
}
