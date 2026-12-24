// Kryteria akceptacji ze specyfikacji 0.3 (uruchamia tests.ps1)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.IO;

static class BondTests
{
    static int bad; static void Ok(bool c, String s) { Console.WriteLine((c ? "OK    " : "BLAD  ") + s); if (!c) bad++; }
    static int Main()
    {
        var t = new DateTime(2026, 12, 20, 12, 0, 0); Func<Bond> mk = () => new Bond { Now = () => t };
        var b = mk(); for (int i = 0; i < 10; i++) { b.Good("pet"); t = t.AddSeconds(5); } Ok(b.Trust == 21, "10 glaskan w minute = +1");
        b = mk(); for (int i = 0; i < 3; i++) b.Good("play"); Ok(b.Trust == 31, "3 zabawy = +9 i +2 za dobry dzien");
        for (int i = 0; i < 9; i++) b.Good("play"); Ok(b.Trust == 32, "limit dzienny 12"); t = t.AddDays(1); b.Good("play"); Ok(b.Trust == 35, "nastepnego dnia limit od nowa");
        b = mk(); b.Trust = 38; Ok(b.Good("wake") == 0 && b.Step == 1, "zaufanie 39: brak progu 40"); Ok(b.Good("wake") == 2 && b.Step == 2, "zaufanie 40: prog od razu"); b.Trust = 39; Ok(b.Good("wake") == 0, "ponowne przekroczenie bez ogloszenia");
        b = mk(); for (int i = 0; i < 5; i++) b.Good("treat"); Ok(b.Trust == 21, "5 smaczkow pod rzad = +1"); t = t.AddMinutes(31); b.Good("treat"); Ok(b.Trust == 22, "smaczek po pol godzinie = +1");
        b = mk(); b.Good("bath"); Ok(b.Trust == 21, "kapiel = +1");
        b = mk(); for (int i = 0; i < 27; i++) b.Good("feed"); Ok(b.Events.Count == 20, "pamiec max 20 wpisow");
        b = mk(); for (int i = 0; i < 4; i++) b.Played("run"); Ok(b.Fav == "", "4 zabawy: brak ulubionej"); b.Played("ball"); Ok(b.Fav == "run", "5 zabaw: ulubiona gonitwa");
        for (int i = 0; i < 9; i++) b.Played("ball"); Ok(b.Fav == "run", "bez zmiany przed 3 dniami"); t = t.AddDays(3); b.Played("ball"); Ok(b.Fav == "ball", "po 3 dniach zmiana");
        var seen = new HashSet<String>(); for (int i = 0; i < 40; i++) { b = new Bond { Now = () => t }; System.Threading.Thread.Sleep(16); foreach (var p in new[] { "run", "run", "ball", "ball", "dig" }) b.Played(p); seen.Add(b.Fav); } Ok(seen.Count == 2 && !seen.Contains("dig"), "remis rozstrzyga losowanie");
        Ok(Bond.Welcome(3.9) == 0 && Bond.Welcome(4) == 1 && Bond.Welcome(24) == 1 && Bond.Welcome(72) == 2, "powitania 4 h / 24 h");
        var f = Path.Combine(Path.GetTempPath(), "yoko_bond_test.txt"); File.Delete(f);
        var p1 = new Pet(f); p1.B.Trust = 55; for (int i = 0; i < 5; i++) p1.B.Played("dig"); p1.B.Good("dig"); p1.Save(); var p2 = new Pet(f);
        Ok(p2.B.Fav == "dig" && p2.B.Trust == 56 && p2.B.Events.Count == 1 && p2.B.Count[2] == 5, "restart zachowuje pamiec");
        File.WriteAllText(f, String.Join("\r\n", File.ReadAllLines(f).Select(l => l.StartsWith("saved=") ? "saved=" + DateTime.UtcNow.AddHours(-168).Ticks : l))); p2 = new Pet(f);
        Ok(p2.B.Trust == 56 && p2.Xp == p1.Xp && p2.AwayHours > 167, "7 dni nieobecnosci: zaufanie i XP bez zmian"); p2.Save(); Ok(new Pet(f).AwayHours < 0.1, "drugie wlaczenie nie wita ponownie");
        File.WriteAllText(f, "hunger=50\r\nxp=100\r\n"); p2 = new Pet(f); Ok(p2.B.Trust == 20 && p2.Xp == 100, "stary zapis 0.2 sie wczytuje");
        p2 = new Pet(f) { Sleeping = true, Energy = 40 }; p2.Advance(0.2); Ok(Math.Abs(p2.Energy - 70) < 0.01, "12 minut drzemki = +30 energii"); File.Delete(f);
        p1 = new Pet(f) { ToysAway = true, ToyPos = "slipper:0.31,bed:0.9" }; p1.Save(); p2 = new Pet(f); Ok(p2.ToysAway && p2.ToyPos == "slipper:0.31,bed:0.9", "miejsca zabawek i legowiska zapamietane"); File.Delete(f);
        p1 = new Pet(f) { Boxed = "slipper,long" }; p1.Save(); Ok(new Pet(f).Boxed == "slipper,long", "zawartosc skrzynki zapamietana"); File.Delete(f);
        Func<int, int, int, int, Ledges.RECT> rc = (l, tp, r, bt) => new Ledges.RECT { L = l, T = tp, R = r, B = bt }; Func<List<Ledges.RECT>, String> fr = q => String.Join(" ", Ledges.Free(100, 0, 1000, q).Select(z => z.X + "-" + z.Y));
        Ok(fr(new List<Ledges.RECT>()) == "0-1000" && fr(new List<Ledges.RECT> { rc(300, 50, 500, 400) }) == "0-300 500-1000", "krawedz okna minus okno nad nia");
        Ok(fr(new List<Ledges.RECT> { rc(-50, 0, 200, 900), rc(800, 100, 1200, 300), rc(400, 120, 600, 300) }) == "200-800" && fr(new List<Ledges.RECT> { rc(-5, 0, 1005, 900) }) == "", "zaslonieta krawedz znika, nizsze okno nie przeszkadza");
        p1 = new Pet(f) { Mute = true, Snow = true, NoFriend = true, Wear = "bowgold" }; p1.Tricks["spin"] = 2; p1.Save(); p2 = new Pet(f); Ok(p2.Mute && p2.Snow && p2.NoFriend && p2.Wear == "bowgold" && p2.Tricks["spin"] == 2 && p2.Tricks["sit"] == 3 && p2.Tricks["dead"] == 0, "sztuczki, dodatek i ustawienia zapamietane"); File.Delete(f);
        p1 = new Pet(f); { double t0 = p1.B.Trust; p1.B.Good("trick"); double t1 = p1.B.Trust; p1.B.Good("trick"); Ok(t1 == t0 + 1 && p1.B.Trust == t1, "sztuczka daje wiez raz na 10 minut"); } File.Delete(f);
        p1 = new Pet(f) { SeekBest = 12, YearSeen = 2027 }; { double t0 = p1.B.Trust; p1.B.Good("calm"); double t1 = p1.B.Trust; p1.B.Good("calm"); Ok(t1 == t0 + 6 && p1.B.Trust == t1, "uspokojenie daje wiez raz na 6 godzin"); } p1.Save(); p2 = new Pet(f); Ok(p2.SeekBest == 12 && p2.YearSeen == 2027, "rekord w chowanego i Sylwester zapamietane"); File.Delete(f);
        p1 = new Pet(f) { NoWindows = true }; p1.Save(); Ok(new Pet(f).NoWindows, "wylaczone spacery zapamietane"); File.Delete(f);
        p1 = new Pet(f) { Deer = true, XmasMode = 2 }; p1.Save(); p2 = new Pet(f); Ok(p2.Deer && p2.XmasMode == 2, "reniferek i ustawienie swiat zapamietane"); File.Delete(f);
        Func<int, int, String> se = (m, d) => { Season.Force = new DateTime(2026, m, d); return (Season.Xmas ? "S" : "-") + (Season.GiftTime ? "P" : "-"); };
        Ok(se(12, 5) == "--" && se(12, 6) == "S-" && se(12, 23) == "S-" && se(12, 24) == "SP" && se(1, 6) == "SP" && se(1, 7) == "--" && se(7, 1) == "--", "kalendarz swiat i prezentu");
        var rs = new Rest(); var q1 = ""; for (int i = 0; i < 3599; i++) q1 += rs.Tick(1, 0, 3600); Ok(q1 == "" && rs.Tick(1, 0, 3600) == "stand", "po godzinie pracy: przerwa"); q1 = ""; for (int i = 0; i < 1799; i++) q1 += rs.Tick(1, 0, 3600); Ok(q1 == "" && rs.Tick(1, 0, 3600) == "water", "po poltorej godziny: woda"); q1 = ""; for (int i = 0; i < 1800; i++) q1 += rs.Tick(1, 0, 3600); Ok(q1 == "stand", "po drugiej godzinie: znowu przerwa");
        rs = new Rest(); for (int i = 0; i < 3000; i++) rs.Tick(1, 0, 3600); rs.Tick(1, 299, 3600); Ok(rs.Work > 2900, "krotka chwila bez ruchu nie zeruje"); rs.Tick(1, 300, 3600); Ok(rs.Work == 0, "5 minut odejscia zeruje licznik"); for (int i = 0; i < 100; i++) rs.Tick(1, 0, 3600); rs.Tick(7200, 0, 3600); Ok(rs.Work == 0, "uspienie komputera zeruje licznik");
        p1 = new Pet(f) { Rain = true, NoCare = true, NoPranks = true, NoShelf = true, SeasonMode = 3, CareMin = 45, HomeSeen = 2027, City = "Łódź", Home = "2024-02-29", Lat = 51.8, Lon = 19.5 }; p1.Finds["key"] = 2; p1.Save(); p2 = new Pet(f);
        Ok(p2.Rain && p2.NoCare && p2.NoPranks && p2.NoShelf && p2.SeasonMode == 3 && p2.CareMin == 45 && p2.HomeSeen == 2027 && p2.City == "Łódź" && p2.Home == "2024-02-29" && p2.Lat == 51.8 && p2.Lon == 19.5 && p2.Count("key") == 2 && p2.Count("gem") == 0, "pogoda, skarby i Dzien Yoko zapamietane"); File.Delete(f);
        b = mk(); b.Good("walk"); b.Good("walk"); b.Good("care"); b.Good("care"); Ok(b.Trust == 24, "spacer raz na godzine +3, przerwa raz na pol godziny +1");
        Desk.Force = new List<System.Drawing.Rectangle> { new System.Drawing.Rectangle(0, 0, 1920, 1040), new System.Drawing.Rectangle(-1920, 100, 1920, 1080), new System.Drawing.Rectangle(1920, -300, 1080, 1880), new System.Drawing.Rectangle(100, -1080, 1920, 1040) }; Desk.Refresh();
        Ok(Desk.Areas.Count == 3 && Desk.Left == -1920 && Desk.Right == 3000 && Desk.Main.Left == 0, "trzy monitory obok siebie, czwarty nad glownym odpada"); Ok(Desk.Floor(-5) == 1180 && Desk.Floor(0) == 1040 && Desk.Floor(1919.9) == 1040 && Desk.Floor(1920) == 1580 && Desk.Floor(9999) == 1580 && Desk.Floor(-9999) == 1180, "kazdy monitor ma swoja podloge");
        Ok(Desk.Inside(1910, 100) == 1820 && Desk.Inside(1930, 100) == 2020 && Desk.Inside(500, 100) == 500, "rzecz stoi w calosci na jednym monitorze");
        var sp = new Stepper(); sp.Update(1900, true, .02, 3); double u0 = sp.Update(1925, true, .02, 3); Ok(sp.Active && u0 < -450, "schodek w dol zaczyna sie na starej wysokosci"); for (int i = 0; i < 60; i++) u0 = sp.Update(1930, true, .02, 3); Ok(!sp.Active && u0 == 0, "schodek konczy sie na nowej podlodze"); Desk.One = true; Desk.Refresh(); Ok(Desk.Areas.Count == 1 && Desk.Right == 1920, "tylko glowny monitor"); Desk.One = false;
        p1 = new Pet(f) { OneScreen = true, SeasonMode = 2 }; p1.Save(); p2 = new Pet(f); Ok(p2.OneScreen && p2.SeasonMode == 2, "ustawienie monitorow zapamietane"); File.Delete(f);
        Console.WriteLine(bad == 0 ? "WSZYSTKO OK" : bad + " BLEDOW"); return bad;
    }
}
