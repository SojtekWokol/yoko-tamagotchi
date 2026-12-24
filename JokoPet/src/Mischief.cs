// Psoty (do wyłączenia): błotniste łapki i porwanie kursora. Oraz Dzień Yoko: rocznica zamieszkania w domu.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class PetForm
{
    // ---- błotniste łapki: klik ściera ślad, same znikają po 10 minutach ----
    readonly List<ToyWindow> mud = new List<ToyWindow>(); double mudCool = 600, mudT, mudAge; int mudLeft; Bitmap paw, pawLcd;
    static readonly String[] PawArt = { "...##.##...", "...##.##...", ".##.....##.", ".##.###.##.", "...#####...", "..#######..", "..#######..", "...##.##..." };
    static Bitmap PawPic(Color c) { var b = new Bitmap(11, 8); for (int y = 0; y < 8; y++) for (int x = 0; x < 11; x++) if (PawArt[y][x] == '#') b.SetPixel(x, y, c); return b; }
    void StartMud() { mudCool = 3600 + rnd.Next(3600); mudLeft = 5; mudT = 0; mudAge = 0; target = Clamp(x + (x > Work.Left + Work.Width / 2 ? -1 : 1) * 3 * Cell); Say("Tup, tup, tup…", 2.5); Mode("mud", 1e9); }
    void BehaveMud(double dt)
    {
        double d = target - x, sp = 55 * S * dt; left = d < 0; x += Math.Sign(d) * Math.Min(sp, Math.Abs(d));
        if ((mudT -= dt) <= 0 && mudLeft > 0)
        {
            mudT = 0.8; mudLeft--; if (paw == null) { paw = PawPic(Color.FromArgb(132, 88, 58)); pawLcd = PawPic(Color.FromArgb(34, 52, 38)); }
            var w = new ToyWindow("mud", paw, pawLcd, dpi) { Held = true }; w.Put(x - (left ? -1 : 1) * 26 * S, -(mudLeft % 2 == 0 ? 6 : 14) * S); w.Clicked = Wipe; mud.Add(w); w.Show(); w.Step(0, S, P.Lcd); W.Raise(this);
        }
        if (Math.Abs(d) <= sp && mudLeft == 0) { Say("To nie ja! (klik ściera łapki)", 4); Mode("sad", 2.5); }
    }
    void Wipe(ToyWindow w)
    {
        mud.Remove(w); w.Hide(); BeginInvoke(new Action(w.Dispose)); if (mud.Count > 0) return;
        if (P.Sleeping) return; Say("Czyściutko! Dziękuję!", 3); Burst("heart", 4); P.Add(0, 6, 0, 0); Good("care"); P.Save();
    }
    void MudTick(double sec)
    {
        mudCool -= sec; snatchCool -= sec; if (mud.Count == 0) return; bool on = !Away; mudAge += sec;
        if (mudAge > 600 || P.NoPranks) { foreach (var w in mud) w.Dispose(); mud.Clear(); return; }
        foreach (var w in mud) { if (w.Visible != on) w.Visible = on; w.Step(0, S, P.Lcd); }
    }

    // ---- porwanie kursora: tylko gdy od chwili nikt nie rusza myszą; pierwszy ruch natychmiast go zwraca ----
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    double snatchCool = 1200, tug; Point stolen, put; bool grabbed;
    bool CanSnatch { get { var c = Mouse; double i = Idle; return !P.NoPranks && snatchCool <= 0 && i > 8 && i < 240 && Control.MouseButtons == MouseButtons.None && Desk.At(c.X).Contains(c) && c.Y > Desk.Floor(c.X) - 1.3 * Cell; } }
    void StartSnatch() { snatchCool = 2 * 3600; stolen = put = Mouse; grabbed = false; tug = 0; target = Clamp(stolen.X); Mode("snatch", 12); }
    void BehaveSnatch(double dt)
    {
        var c = Mouse; if (Control.MouseButtons != MouseButtons.None || Math.Abs(c.X - put.X) + Math.Abs(c.Y - put.Y) > 3 || modeT > modeLen) { grabbed = false; Say("Oddaję, oddaję!", 2); Mode("happy", 1.32); return; } // ktoś ruszył myszą
        double sp = (grabbed ? 60 : 200) * S * dt, side = left ? -1 : 1, d = target - x;
        if (!grabbed)
        {
            d = stolen.X - (stolen.X < x ? -1 : 1) * 24 * S - x; if (Math.Abs(d) > sp) { left = d < 0; x += Math.Sign(d) * sp; return; }
            x += d; left = stolen.X < x; grabbed = true; target = Clamp(x + (x > Work.Left + Work.Width / 2 ? -1 : 1) * 2.5 * Cell); Say("Mój kursorek!", 2.5); return;
        }
        tug += dt; if (Math.Abs(d) > 1) left = d < 0; x += Math.Sign(d) * Math.Min(sp, Math.Abs(d));
        if (Math.Abs(d) <= sp) { MoveMouse(stolen.X, stolen.Y); grabbed = false; Say("Żartowałam! Masz z powrotem!", 3); Burst("heart", 3); Mode("happy", 1.32); return; }
        put = new Point((int)(x + side * 24 * S), Desk.Floor(x + side * 24 * S) - 30 * S); MoveMouse(put.X, put.Y); put = Mouse;
    }
    void TogglePranks() { P.NoPranks = !P.NoPranks; if (!P.Sleeping) Say(P.NoPranks ? "Będę grzeczna!" : "Hihi, uważaj!", 3); if (P.NoPranks) MudTick(0); }

    // ---- Dzień Yoko ----
    ToyWindow cake; bool cakeEaten; double partyT = 1;
    bool HomeDay { get { DateTime d; var n = Season.Now; if (!DateTime.TryParseExact(P.Home, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) || n.Year <= d.Year) return false; int day = d.Month == 2 && d.Day == 29 && !DateTime.IsLeapYear(n.Year) ? 28 : d.Day; return n.Month == d.Month && n.Day == day; } }
    public static String Years(int n) { int a = n % 10, b = n % 100; return n == 1 ? "rok" : n + (a >= 2 && a <= 4 && (b < 12 || b > 14) ? " lata" : " lat"); }
    void AskHome()
    {
        var d = Ask.Date("Dzień Yoko", "Kiedy Yoko z Wami zamieszkała?\nCo roku tego dnia będzie tort i konfetti.", P.Home); if (d == null) return; P.Home = d; P.HomeSeen = 0; P.Save();
        Say(d == "" ? "Dobrze, bez daty." : "Zapamiętam ten dzień!", 3); if (d != "") Burst("heart", 6);
    }
    void PartyTick(double sec)
    {
        bool on = HomeDay && !cakeEaten;
        if (on && cake == null) { cake = new ToyWindow("cake", src["toy_find_cake"], src["lcd_toy_find_cake"], dpi) { Lift = LiftAt }; cake.Put(Home.Left + Home.Width * FreeSpot(18), 0); cake.Clicked = delegate { EatCake(); }; }
        if (!on && cake != null) { cake.Dispose(); cake = null; }
        if (!HomeDay) { cakeEaten = false; return; } if (cake != null) { bool v = !Away; if (cake.Visible != v) { cake.Visible = v; W.Raise(cake); W.Raise(this); } }
        if (Busy) return; int y0 = Season.Now.Year;
        if (P.HomeSeen != y0)
        {
            P.HomeSeen = y0; Calm(); if (ledge != null) HopDown(); int n = y0 - int.Parse(P.Home.Substring(0, 4)); Say((n == 1 ? "Rok" : Years(n)) + " w domu! Najlepszym na świecie!", 7); Confetti(26); Burst("heart", 8); Mode("greet", 3.6); P.Add(0, 40, 0, 0); P.Save(); partyT = 40; return;
        }
        if ((partyT -= sec) <= 0) { partyT = 25 * 60; if (!P.Sleeping && mode == "idle") { Say("To mój dzień!", 3); Confetti(14); } }
    }
    static readonly String[] Bits = { "bit1", "bit2", "bit3", "bit4" };
    void Confetti(int n) { for (int i = 0; i < n; i++) parts.Add(new Particle { Kind = Bits[rnd.Next(4)], X = (rnd.NextDouble() - .5) * Cell * .9, Y = -Cell * (.85 + rnd.NextDouble() * .3), Vx = (rnd.NextDouble() - .5) * 50, Vy = 25 + rnd.Next(45), Max = 1.6 + rnd.NextDouble() }); }
    void EatCake()
    {
        if (cake == null || Busy) return; Calm(); cakeEaten = true; cake.Dispose(); cake = null; Say("Tort! Dla mnie!", 3); Confetti(20); Mode("eat", 6);
        if (cat != null && cat.Visible && P.Count("gem") == 0) { Treasure("gem"); Say("Rudzik dał mi klejnot!", 4); }
    }
}
