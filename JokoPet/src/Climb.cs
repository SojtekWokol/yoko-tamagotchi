// Spacery po okienkach: skok na krawędź okna, chodzenie po niej, leżenie i zeskok
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class PetForm
{
    Ledge ledge, goal; double ledgeT, ledgeCheck, goalX; readonly HashSet<IntPtr> only = new HashSet<IntPtr>(); // only = w testach wolno skakać tylko na te okna
    class Hop { public double X0, Y0, X1, Y1, T, Len, Up; public Ledge To; }
    Hop hop;

    Rectangle Work { get { return Desk.World(x); } }     // cały świat na szerokość, podłoga pod Yoko
    static Rectangle Home { get { return Desk.Main; } }    // główny monitor: tu stoją rzeczy na początku
    double Ground(double v) { var wa = Work; double m = Cell * 0.5; return Math.Max(wa.Left + m, Math.Min(wa.Right - m, v)); }
    static double Within(Ledge l, double v, double m) { double a = l.L + m, b = l.R - m; return a > b ? (l.L + l.R) / 2 : Math.Max(a, Math.Min(b, v)); }
    double Edge { get { return Cell * 0.32; } }
    double Lift0(Ledge l) { return OnTop(l.Top); }
    double OnTop(int top) { return top - Work.Bottom + 3 * S; } // łapki dotykają okna

    List<Ledge> FindLedges() { var l = Ledges.Find(Desk.Areas, Cell * 0.9, Cell * 0.8, Cell * 1.3); if (only.Count > 0) l.RemoveAll(q => !only.Contains(q.H)); return l; }
    List<Ledge> seen = new List<Ledge>(); double seenAt = -9;
    List<Ledge> Others() { if (t - seenAt > 1 || t < seenAt) { seenAt = t; seen = P.NoWindows ? new List<Ledge>() : FindLedges(); } return ledge == null ? seen : seen.FindAll(q => q.H != ledge.H && Reach(q)); }
    // z okienka na okienko: tylko tam, gdzie da się doskoczyć
    bool Reach(Ledge q) { double gap = Math.Max(0, Math.Max(q.L - ledge.R, ledge.L - q.R)); return gap < 4 * Cell && Math.Abs(q.Top - ledge.Top) < 3.5 * Cell; }

    void Climb()
    {
        var l = Others(); if (l.Count == 0) { if (ledge != null) HopDown(); else { Say("Nie widzę okienka!", 2.5); Mode("idle", 4); } return; }
        // częściej wybiera to, co bliżej
        double sum = 0; foreach (var q in l) sum += Near(q); double r = rnd.NextDouble() * sum; goal = l[0]; foreach (var q in l) if ((r -= Near(q)) < 0) { goal = q; break; }
        double w = goal.R - goal.L; goalX = Ground(Within(goal, Math.Max(goal.L, Math.Min(goal.R, x)) + (rnd.NextDouble() - 0.5) * Math.Min(w, 4 * Cell), Edge));
        if (goalX < goal.L || goalX > goal.R) goalX = Within(goal, goalX, 0);
        target = Clamp(goalX); Mode("climb", 1e9);
    }
    double Near(Ledge q) { return 1 / (Cell + Math.Abs(Within(q, x, 0) - x) + Math.Abs(Work.Bottom + y - q.Top) * 0.5); }
    bool ClimbRuns { get { return Math.Abs(target - x) > 4 * Cell; } }
    void BehaveClimb(double dt)
    {
        double d = target - x, sp = (ClimbRuns ? 230 : 34) * S * dt; if (Math.Abs(d) > 1) left = d < 0;
        if (Math.Abs(d) > sp) { x += Math.Sign(d) * sp; if (modeT > 30) Mode("idle", 3); return; }
        x = target; goal = FindLedges().Find(q => q.H == goal.H && goalX >= q.L && goalX <= q.R); // okno mogło się przesunąć, zanim doszła
        if (goal == null) { Say("Uciekło!", 2); Mode("idle", 4); return; }
        StartHop(goalX, 0, goal); Mode("idle", 5 + rnd.NextDouble() * 6);
    }

    // w skoku wysokości są bezwzględne, bo po drodze może się zmienić monitor; y1 = nad ziemią, gdy nie skacze na okno
    void StartHop(double x1, double y1, Ledge to)
    {
        double y0 = Desk.Floor(x) + y; y1 = to != null ? to.Top + 3 * S : Desk.Floor(x1) + y1; double up = Math.Max(0, y0 - y1), down = Math.Max(0, y1 - y0);
        hop = new Hop { X0 = x, Y0 = y0, X1 = x1, Y1 = y1, To = to, Up = (up > 0 ? 26 : 16) * S, Len = Math.Min(1.15, 0.42 + (up + down) / (1700 * dpi) + Math.Abs(x1 - x) / (3000 * dpi)) };
        if (Math.Abs(x1 - x) > 4) left = x1 < x; ledge = null; ledgeT = 0;
    }
    void HopDown()
    {
        if (ledge == null) return;
        StartHop(Ground(x + (left ? -1 : 1) * 14 * S), 0, null);
    }
    // w czasie skoku reszta zachowania czeka; po lądowaniu idzie dalej
    void BehaveHop(double dt)
    {
        var h = hop; h.T += dt; double q = Math.Min(1, h.T / h.Len), e = h.Y1 < h.Y0 ? 1 - (1 - q) * (1 - q) : q * q; // w górę zwalnia, w dół przyspiesza
        if (h.To != null) // okno rusza się pod nią jeszcze w locie
        {
            Ledges.RECT r; if (Ledges.Where(h.To.H, out r)) { h.Y1 = r.T + 3 * S; }
            else { hop = null; vy = 0; Mode("fall", 1e9); return; }
        }
        x = h.X0 + (h.X1 - h.X0) * q; y = Math.Min(0, h.Y0 + (h.Y1 - h.Y0) * e - Math.Sin(q * Math.PI) * h.Up - Desk.Floor(x));
        if (q < 1) return;
        x = h.X1; y = h.Y1 - Desk.Floor(x); hop = null; if (h.To != null) Land(h.To);
    }
    void Land(Ledge l)
    {
        ledge = l; ledgeT = 0; ledgeCheck = 0; y = Lift0(l); vy = 0; Ledges.RECT r; if (Ledges.Where(l.H, out r)) lastRect = r;
        if (!P.Sleeping && rnd.Next(3) == 0) Say(rnd.Next(2) == 0 ? "Ale widok!" : "Hop!", 2);
    }
    int HopFrame() { double q = hop.T / hop.Len; return q < .2 ? 1 : q < .5 ? 2 : q < .8 ? 3 : 4; }

    Ledges.RECT lastRect; bool ledgeMoving;
    // pilnuje krawędzi pod łapkami: jedzie z oknem, gdy rusza się powoli, a spada, gdy zniknie albo ktoś szarpnie
    bool HoldLedge(double dt)
    {
        ledgeT += dt; Ledges.RECT r; ledgeMoving = false;
        if (!Ledges.Where(ledge.H, out r)) { FallOff(); return false; }
        int dx = r.L - lastRect.L, dy = r.T - lastRect.T; bool moved = dx != 0 || dy != 0 || r.R != lastRect.R;
        if (moved)
        {
            ledgeMoving = true; if (Math.Abs(dx) + Math.Abs(dy) > Math.Max(70 * dpi, 1500 * dpi * dt)) { FallOff(); return false; }
            bool size = dx != 0 && r.R == lastRect.R; if (!size) { x += dx; target += dx; } // zmiana rozmiaru nie wozi
            ledge.L += dx; ledge.R += r.R - lastRect.R; ledge.Top = r.T; lastRect = r; ledgeCheck = 0.25;
            if (x < r.L || x > r.R || r.T < Work.Top + 20 * S || r.T > Work.Bottom - 8 * S) { FallOff(); return false; }
        }
        y = Lift0(ledge);
        if ((ledgeCheck -= dt) <= 0)
        {
            ledgeCheck = 0.5; int px = (int)x; var now = Ledges.Find(Desk.Areas, 20 * S, 8 * S, 8 * S).Find(q => q.H == ledge.H && px >= q.L - 2 && px <= q.R + 2);
            if (now == null) { if (P.Sleeping) FallOff(); else HopDown(); return hop == null && ledge != null; } // inne okno zasłoniło krawędź
            ledge = now;
        }
        return true;
    }
    void FallOff() { scared = !P.Sleeping; ledge = null; hop = null; vy = 0; if (!P.Sleeping) Say("Ojej!", 1.5); Mode("fall", 1e9); }

    // spadając (także upuszczona myszką) ląduje na pierwszej krawędzi po drodze
    List<Ledge> under = new List<Ledge>(); double underAt = -9;
    bool LandOn(double y0, double y1)
    {
        if (P.NoWindows) return false;
        if (t - underAt > 0.25 || modeT < 0.05) { underAt = t; under = FindLedges(); }
        foreach (var l in under) { double h = Lift0(l); if (y0 < h - 1 && y1 >= h && x >= l.L && x <= l.R) { Land(l); return true; } }
        return false;
    }

    // te zajęcia są na ziemi, więc najpierw zeskakuje
    bool OnGroundOnly { get { return mode == "fetch" || mode == "hunt" || mode == "togift" || mode == "tobed" || mode == "run" || mode == "carry" || mode == "rummage" || mode == "tag" || mode == "duet" || mode == "toblanket" || mode == "blanket" || mode == "leash" || mode == "remind" || mode == "mud" || mode == "snatch" || mode == "pool" || mode == "leaves" || mode == "butterfly"; } }

    void LedgeWeights(Action<String, double> a, double m)
    {
        var T = P.T; double lazy = T.Lazy;
        a("walk", 26); a("perch", 18 + lazy * 0.3); a("rest", 6); a("sniff", 4 + T.Curious * 0.12);
        a("window", Others().Count > 0 ? 14 * m : 0); a("down", 5 + Math.Min(25, ledgeT / 12)); a("toy", P.Energy > 20 ? 5 * m : 0);
        a("napledge", P.Energy < 85 ? lazy * (DayTime.Night ? 0.6 : P.Energy < 45 ? 0.25 : 0.05) : 0);
    }
    bool StartLedge(String what)
    {
        switch (what)
        {
            case "window": Climb(); return true;
            case "tag": case "duet": case "flakes": case "pool": case "leaves": case "butterfly": case "mud": case "snatch": if (ledge == null) return false; HopDown(); Mode("idle", 2); return true;
            case "down": HopDown(); Mode("idle", Pause()); return true;
            case "perch": Mode("perch", 14 + rnd.NextDouble() * 25); return true;
            case "napledge": sleepToy = ""; planNap = 8 * 60 * (1 + rnd.NextDouble()); Doze(); return true; // drzemka na okienku
        }
        if (ledge == null) return false;
        if (what == "dig") { Mode("idle", Pause()); return true; }
        if (what == "rest") { Mode("idle", 12 + rnd.NextDouble() * 15); return true; }
        return false;
    }

    // przycisk: w górę albo z powrotem na ziemię
    void ToggleWindow()
    {
        if (mode == "drag" || mode == "fall" || hop != null) return; Wake();
        if (ledge != null) { HopDown(); Mode("idle", 4); return; }
        if (P.NoWindows) P.NoWindows = false; seenAt = -9; Climb();
    }
}
