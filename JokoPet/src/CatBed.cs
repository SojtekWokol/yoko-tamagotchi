// Łóżeczko Rudzika: kotek przychodzi zza krawędzi ekranu, pchając je przed sobą, i tak samo z nim wychodzi
using System;
using System.Windows.Forms;

partial class PetForm
{
    ToyWindow catBed; double catBedAt = -1; bool catLeaving; int pushDir = 1;
    int PushGap { get { return 62 * S; } }                      // odległość kotka od środka pchanego łóżeczka
    bool HasCatBed { get { return catBed != null && !P.ToysAway && !catBed.Dragged && !catBed.Held; } }
    bool CatBusy { get { return cat != null && (catLeaving || cat.Mode == "push" || cat.Mode == "toleave"); } }

    // krawędź, za którą nie ma drugiego monitora, żeby kotek nie pojawiał się na sąsiednim ekranie; dir = kierunek od krawędzi do środka
    int EdgeFor(double near)
    {
        var wa = Work; Func<int, bool> wall = px => { foreach (var q in Screen.AllScreens) if (q.Bounds.Contains(px, wa.Bottom - 20)) return false; return true; };
        bool l = wall(wa.Left - 20), r = wall(wa.Right + 20); if (l != r) return l ? 1 : -1; return near < wa.Left + wa.Width / 2.0 ? 1 : -1;
    }
    double CatHome()
    {
        double lo = Work.Left + 100 * S, hi = Work.Right - 100 * S; Func<double, double> fit = v => Math.Max(lo, Math.Min(hi, v));
        if (catBedAt >= 0) return fit(Work.Left + Work.Width * catBedAt);
        double best = fit(bed.X - 112 * S), room = -1e9; // obok legowiska Yoko, tam gdzie nic nie stoi
        foreach (var d in new[] { -112, 112, -170, 170, -230, 230 })
        {
            double at = bed.X + d * S; if (at < lo || at > hi) continue;
            double near = Math.Min(Math.Abs(box.X - at) - 66 * S, Math.Min(Math.Abs(tree.X - at) - 72 * S, Math.Abs(present.X - at) - 58 * S)); if (near > 0) return at; if (near > room) { room = near; best = at; }
        }
        return best;
    }
    void CatArrive()
    {
        double home = CatHome(); pushDir = EdgeFor(home); double start = pushDir > 0 ? Work.Left - 48 * S : Work.Right + 48 * S;
        catBed = new ToyWindow("catbed", src["toy_catbed"], src["lcd_toy_catbed"], dpi) { Held = true, Free = true };
        catBed.Clicked = delegate { if (!CatBusy && cat.OnFloor && cat.Loot == null) { Noise("meow1", 3); CatNap(); } }; catBed.Settled = delegate { KeepPositions(); };
        catBed.Put(start, 0); cat.Free = true; cat.X = start - pushDir * PushGap; cat.Target = home - pushDir * PushGap; cat.Go("push", 0);
    }
    void CatLeave() { catLeaving = true; GiveBack(); if (cat.Mode == "push") { DropCatBed(); } pushDir = -EdgeFor(catBed.X); cat.Target = catBed.X - pushDir * PushGap; cat.Go("toleave", 0); }
    void DropCatBed()
    {
        if (catBed == null || !catBed.Held) return; cat.Free = catBed.Free = catBed.Held = false; double m = catBed.ImgWidth * S / 2.0 + 2;
        catBed.Put(Math.Max(Work.Left + m, Math.Min(Work.Right - m, catBed.X)), 0); if (!catLeaving) KeepPositions();
    }
    void CatGone()
    {
        if (cat != null) { GiveBack(); cat.Close(); cat.Dispose(); cat = null; } if (catBed != null) { catBed.Close(); catBed.Dispose(); catBed = null; }
        catLeaving = false; if (!P.NoFriend) ShowFriend(); // zawołany z powrotem, zanim zdążył wyjść
    }
    void CatBedTick(double dt)
    {
        if (catBed.Held && cat.Dragged) DropCatBed();           // złapany w trakcie pchania
        if (catBed.Held) { catBed.X = cat.X + pushDir * PushGap; if (catBed.Visible) catBed.Draw(S, P.Lcd); } else catBed.Step(dt, S, P.Lcd);
        if (cat.Mode == "sleep" && catNapBed && (!HasCatBed || Math.Abs(catBed.X - cat.X) > 30 * S)) { catNapBed = false; cat.Go("sit", 5); } // ktoś zabrał łóżeczko
        cat.Bed = HasCatBed && catBed.OnFloor && LiftOn(catBed, cat.X) > 0 ? catBed : HasBed && bed.OnFloor && LiftOn(bed, cat.X) > 0 ? bed : null;
    }
    bool catNapBed;
    // true = wchodzenie albo wychodzenie zajęło się tym krokiem
    bool CatMoves()
    {
        if (cat.Mode == "push")
        {
            if (catLeaving) { CatGone(); return true; }
            DropCatBed(); Noise("meow1", 3); if (!P.Sleeping && say == null && mode != "seek") Say("Cześć, Rudzik!", 2.5); cat.Go("stretch", 2); return true;
        }
        if (!catLeaving) return false;
        if (cat.Mode != "toleave" || Math.Abs(cat.X - (catBed.X - pushDir * PushGap)) > 8 * S && catBed.X - pushDir * PushGap > Work.Left + 34 * S && catBed.X - pushDir * PushGap < Work.Right - 34 * S) { cat.Target = catBed.X - pushDir * PushGap; cat.Go("toleave", 0); return true; }
        if (catBed.Dragged) { cat.Go("toleave", 0); return true; }
        catBed.Held = catBed.Free = cat.Free = true; cat.Target = pushDir > 0 ? Work.Right + 50 * S : Work.Left - 50 * S; cat.Go("push", 0); return true;
    }
}
