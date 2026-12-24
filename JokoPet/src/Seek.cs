// Zabawa w chowanego: Yoko znika, a zza okna, skrzynki albo dolnej krawędzi ekranu wystaje jej czasem ogon
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

partial class PetForm
{
    class Hideout { public IntPtr H; public ToyWindow Thing; public int Top, Dx; public double X; }
    Hideout spot; String seek = ""; double seekT, showT, sink; bool peeking; int spotSeen;   // seek: dive, count, hidden; sink = o ile jest schowana pod krawędzią
    const double SeekLimit = 75; const int Deep = 84;
    bool Seeking { get { return seek != ""; } }

    void ToggleSeek()
    {
        if (Seeking) { ComeOut("Dobra, wychodzę!"); return; }
        if (mode == "drag" || mode == "fall" || hop != null || Refuses(P.Fun)) return;
        if (Booming) { Say("Nie teraz, boję się!", 2.5); return; }
        if (P.Energy < 12) { Say("Jestem zbyt śpiąca…", 2.5); return; }
        P.Sleeping = false; zoom = 0; called = napAfter = greetAfter = bringBack = false; plan = ""; if (card != null) card.Close();
        seek = "dive"; seekT = 0; sink = 0; ledge = null; Say("Szukaj mnie!", 1.6); Mode("seek", 1e9);
    }
    // polecenia, które nie wywabiają jej z kryjówki
    static bool Harmless(String c) { return c == "seek" || c == "state" || c == "show" || c == "hide" || c == "meet" || c == "skin" || c == "sound" || c == "snow" || c == "friend" || c == "xmas" || c == "log" || c == "quit" || c == "found" || c == "peekon" || c == "rain" || c == "care" || c == "pranks" || c == "shelf" || c == "city" || c == "home" || c.StartsWith("hideat:") || c.StartsWith("seekt:") || c.StartsWith("wear:") || c.StartsWith("only:"); }
    void EndSeek() { if (!Seeking) return; seek = ""; spot = null; sink = 0; ledge = null; hop = null; y = 0; vy = 0; x = Ground(x); if (mode == "seek") Mode("idle", 3); }

    // kryjówki: krawędzie okien, dół ekranu i rzeczy stojące na ziemi
    Hideout PickSpot()
    {
        var l = new List<Hideout>(); double far = 3 * Cell;
        foreach (var q in FindLedges()) if (!P.NoWindows) for (int i = 0; i < 2; i++) { double v = q.L + Edge + rnd.NextDouble() * Math.Max(0, q.R - q.L - 2 * Edge); Ledges.RECT r; if (Ledges.Where(q.H, out r)) l.Add(new Hideout { H = q.H, Top = q.Top, X = v, Dx = (int)v - r.L }); }
        for (int i = 0; i < 2; i++) l.Add(new Hideout { X = Work.Left + Cell + rnd.NextDouble() * (Work.Width - 2 * Cell) });
        if (!P.ToysAway) { l.Add(new Hideout { Thing = box }); l.Add(new Hideout { Thing = bed }); }
        if (HasPresent && present.Visible) l.Add(new Hideout { Thing = present });
        foreach (var h in l) Follow(h);
        var ok = l.FindAll(h => Math.Abs(h.X - x) > far || Math.Abs(h.Top - Desk.Floor(h.X)) > far); if (ok.Count == 0) ok = l; return ok[rnd.Next(ok.Count)];
    }
    // kryjówka może się ruszyć razem z oknem albo rzeczą; false = zniknęła
    bool Follow(Hideout h)
    {
        if (h.Thing != null) { h.X = h.Thing.X; h.Top = (int)(Desk.Floor(h.X) + h.Thing.Y) - (h.Thing == box ? 25 : h.Thing.Face(false).Height - (h.Thing == bed ? 9 : 3)) * S; return h.Thing.Visible; }
        if (h.H == IntPtr.Zero) { h.Top = Desk.Floor(h.X); return true; }
        Ledges.RECT r; if (!Ledges.Where(h.H, out r)) return false; var at = Desk.At(r.L + h.Dx); if (r.T < at.Top + 20 * S || r.T > at.Bottom) return false; h.Top = r.T; h.X = r.L + h.Dx; return h.X > r.L && h.X < r.R;
    }

    void BehaveSeek(double dt)
    {
        seekT += dt;
        if (seek == "dive") // daje nura pod krawędź, na której stoi
        {
            sink = Math.Max(0, (seekT - 0.7) * 260); if (sink < Deep) return;
            sink = Deep; seek = "count"; seekT = 0; return;
        }
        if (seek == "count")
        {
            if (seekT < 2.5) return;
            spot = PickSpot(); x = spot.X; y = spot.Top - Work.Bottom; seek = "hidden"; seekT = 0; showT = 0; peeking = false; spotSeen = 0; return;
        }
        if (!Follow(spot)) { spot = PickSpot(); sink = Deep; showT = 0; return; } // okno zamknięte: po cichu zmienia kryjówkę
        x = Clamp2(spot.X); y = spot.Top - Work.Bottom;
        var c = Cursor.Position; double dx = c.X - x, dy = c.Y - (spot.Top - 18 * S); bool near = Math.Abs(dx) < 1.3 * Cell && Math.Abs(dy) < 1.1 * Cell;
        // co kilka sekund coś wystaje: najpierw sam ogon, potem coraz częściej uszka; blisko kursora nie wytrzymuje
        showT += dt; double wait = Math.Max(1.6, 4.5 - seekT / 20), show = 2.4 + seekT / 40; double q = showT % (wait + show);
        bool up = near || q > wait; if (!up && sink >= Deep - 1 && q < dt * 2) { spotSeen++; peeking = spotSeen > 2 && rnd.Next(2) == 0; }
        double goal = up ? 0 : Deep; double sp = (up ? 150 : 110) * dt; sink = sink < goal ? Math.Min(goal, sink + sp) : Math.Max(goal, sink - sp); if (up && sink > 40) sink = 40;
        if (seekT > SeekLimit) { ComeOut("Tu jestem! Wygrałam!"); P.Add(0, 12, -2, 0); }
    }
    double Clamp2(double v) { double m = Cell * 0.5; return Math.Max(Work.Left + m, Math.Min(Work.Right - m, v)); }

    void ComeOut(String words)
    {
        if (seek == "dive" || seek == "count") { EndSeek(); Say(words, 2.5); return; }
        double sx = x, sy = spot.Top - Work.Bottom; EndSeek(); x = sx; y = sy; Say(words, 3.5); StartHop(Ground(x + (rnd.Next(2) * 2 - 1) * 30 * S), 0, null); Mode("happy", 1.32);
    }
    void Found()
    {
        if (seek != "hidden") return; int s = Math.Max(1, (int)Math.Round(seekT)); bool best = P.SeekBest == 0 || s < P.SeekBest; if (best) P.SeekBest = s;
        ComeOut("Masz mnie! " + s + " s" + (best ? ", rekord!" : " (rekord " + P.SeekBest + " s)")); Burst("heart", 6);
        P.Add(-1, 30, -4, 0); Good("play"); P.Save();
    }
    bool PeekFace { get { return peeking && seekT > 0; } }
    String SeekAnim(out int f)
    {
        if (seek == "dive") { f = 0; return "happy"; }
        if (PeekFace) { f = seekT > 40 ? Loop(t, 4, 1.2, 5, 1) : Loop(t, 2, .8, 3, .8); return "peek"; }
        f = Loop(t, 0, .1, 1, .1, 2, .14, 1, .1, 3, .1, 4, .1, 5, .14, 4, .1); return "tail";
    }
}
