// Zabawki Yoko: piłka, jeżyk, długi jeż i ukochany niebieski klapek z futerkiem
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

partial class PetForm
{
    // id = końcówka nazwy animacji (play_slipper, carry_slipper…), Weight = jak często sama ją wybiera
    class Toy { public String Id, Name, Cheer; public double Weight; }
    static readonly Toy[] Toys =
    {
        new Toy { Id = "slipper", Name = "Klapek", Cheer = "Mój klapek!", Weight = 50 },
        new Toy { Id = "hedgehog", Name = "Jeżyk", Cheer = "Jeżyk!", Weight = 20 },
        new Toy { Id = "long", Name = "Długi jeż", Cheer = "Dłuuugi jeż!", Weight = 18 },
        new Toy { Id = "ball", Name = "Piłka", Cheer = "Piłka!", Weight = 12 },
        new Toy { Id = "deer", Name = "Reniferek", Cheer = "Reniferek!", Weight = 20 }, // z prezentu pod choinką
    };
    String toy = "slipper", sleepToy = "";

    String PickToy()
    {
        double sum = 0; foreach (var k in Toys) if (Owned(k.Id)) sum += k.Weight;
        double r = rnd.NextDouble() * sum; foreach (var k in Toys) if (Owned(k.Id) && (r -= k.Weight) < 0) return k.Id;
        return "slipper";
    }
    static Toy FindToy(String id) { foreach (var k in Toys) if (k.Id == id) return k; return null; }
    String With(String anim) { return toy == "ball" ? anim : anim + "_" + toy; }

    // z czym zasypia: najczęściej z głową na klapku
    String PickSleepToy() { double r = rnd.NextDouble(); if (P.Deer && r > 0.8) return "deer"; return r < 0.45 ? "slipper" : r < 0.7 ? "hedgehog" : ""; }

    // ---- zabawki i legowisko na pulpicie ----
    ToyWindow bed;
    readonly List<ToyWindow> toys = new List<ToyWindow>();
    ToyWindow held, want; String plan = ""; double planNap; bool solo, bringBack;
    ToyWindow Win(String id) { foreach (var w in toys) if (w.Id == id) return w; return null; }

    void MakeToys()
    {
        var wa = Home; var pos = new Dictionary<String, double>();
        foreach (var q in P.ToyPos.Split(',')) { var a = q.Split(':'); double v; if (a.Length == 2 && double.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) pos[a[0]] = v; }
        double def = 0.62;
        foreach (var k in Toys)
        {
            var w = new ToyWindow(k.Id, src["toy_" + k.Id], src["lcd_toy_" + k.Id], dpi);
            w.Put(wa.Left + wa.Width * (pos.ContainsKey(k.Id) ? pos[k.Id] : def), 0); def += 0.055;
            w.Clicked = q => Exec("play:" + q.Id); w.Thrown = Chase; w.Settled = delegate { KeepPositions(); };
            w.Lift = LiftAt; toys.Add(w);
        }
        bed = new ToyWindow("bed", src["toy_bed"], src["lcd_toy_bed"], dpi);
        bed.Put(wa.Left + wa.Width * (pos.ContainsKey("bed") ? pos["bed"] : 0.88), 0);
        bed.Clicked = delegate { Exec("nap"); }; bed.Settled = delegate { KeepPositions(); };
        if (pos.ContainsKey("catbed")) catBedAt = pos["catbed"];
        MakeXmas(pos); MakeBox(pos); MakeShelf(pos);
    }
    void KeepPositions()
    {
        var wa = Home; var l = new List<String>();
        foreach (var w in new List<ToyWindow>(toys) { bed, tree, present, box, shelf }) if (w != shelf || FindKinds > 0) l.Add(w.Id + ":" + ((w.X - wa.Left) / wa.Width).ToString("0.####", CultureInfo.InvariantCulture));
        if (catBed != null && !catBed.Held && !catBed.Free && !catLeaving) catBedAt = (catBed.X - wa.Left) / wa.Width; if (catBedAt >= 0) l.Add("catbed:" + catBedAt.ToString("0.####", CultureInfo.InvariantCulture));
        P.ToyPos = String.Join(",", l);
    }
    void ShowToys()
    {
        bool on = !(Away || P.ToysAway), xt = on && Xmas, xp = on && HasPresent && mode != "gift";
        if (tree.Visible != xt) tree.Visible = xt; if (present.Visible != xp) present.Visible = xp; W.Raise(tree); bool xs = on && ShelfOn; if (shelf.Visible != xs) shelf.Visible = xs; W.Raise(shelf);
        foreach (var w in toys) { bool v = on && !w.Held && !w.Boxed && Owned(w.Id); if (w.Visible != v) w.Visible = v; }
        if (bed.Visible != on) bed.Visible = on; bool xb = on && mode != "rummage"; if (box.Visible != xb) box.Visible = xb; W.Raise(bed);
        if (catBed != null) { bool cb = on && cat != null && cat.Visible; if (catBed.Visible != cb) catBed.Visible = cb; W.Raise(catBed); }
        W.Raise(present); W.Raise(box);
        foreach (var w in treats) { bool v = !Away; if (w.Visible != v) w.Visible = v; }
        foreach (var w in toys) W.Raise(w); foreach (var w in treats) W.Raise(w); if (cat != null) W.Raise(cat); W.Raise(this); // legowisko pod spodem, Yoko na samej górze
    }
    List<ToyWindow> AllThings() { var l = new List<ToyWindow>(toys) { bed, tree, present, box, shelf }; if (catBed != null) l.Add(catBed); l.AddRange(treats); return l; }
    bool HasBed { get { return !P.ToysAway && !bed.Dragged; } }
    // miękkie futro: kto wejdzie na legowisko, stoi trochę wyżej
    int LiftAt(double px)
    {
        return Math.Max(LiftOn(bed, px), LiftOn(catBed, px));
    }
    int LiftOn(ToyWindow bed, double px)
    {
        if (bed == null || bed.Held || P.ToysAway || bed.Dragged || bed.Y < -2) return 0;
        double edge = bed.ImgWidth * S / 2.0 - Math.Abs(px - bed.X); return (int)(Math.Max(0, Math.Min(1, edge / (16.0 * S))) * 9 * S);
    }
    bool ToysMoving { get { if (catBed != null && catBed.Visible && catBed.Moving || bed.Visible && bed.Moving || tree.Visible && tree.Moving || present.Visible && present.Moving || box.Visible && box.Moving || shelf.Visible && shelf.Moving || cake != null && cake.Visible && cake.Moving) return true; foreach (var w in treats) if (w.Visible && w.Moving) return true; foreach (var w in toys) if (w.Visible && w.Moving) return true; return false; } }

    static bool Holds(String m, String withToy) { return m == "play" || m == "carry" || m == "ask" || m == "sleep" && withToy != ""; }
    // zabawka znika z pulpitu, bo jest na rysunku Yoko
    void Hold(String id)
    {
        var w = Win(id); if (held == w) return;
        Drop(); held = w; if (w != null) { TakeOut(w); w.Held = true; ShowToys(); }
    }
    // odkłada ją przed sobą, dokładnie tam, gdzie była na rysunku
    void Drop()
    {
        if (held == null) return; var w = held; held = null; w.Held = false;
        w.Put(x + (left ? -1 : 1) * 29 * S, Math.Min(0, y) - (mode == "carry" ? 14 * S : 0)); w.Step(0, S, P.Lcd); ShowToys();
    }

    // idzie (albo biegnie) po zabawkę, a potem: play, ask, wander, return, sleep
    void Fetch(String id, String then)
    {
        toy = id; plan = then; want = Win(id);
        if (P.ToysAway || held == want) { Got(); return; }
        Mode("fetch", 1e9);
    }
    bool FetchRuns { get { return want != null && (plan == "play" || plan == "return" || Math.Abs((want.Boxed ? box.X : want.X) - x) > 4 * Cell); } }
    void BehaveFetch(double dt)
    {
        if (want == null) { Mode("idle", 3); return; }
        ToyWindow at = want.Boxed ? box : want; // zabawka w skrzynce: najpierw do skrzynki
        double side = at.X < x ? -1 : 1, d = Clamp(at.X - side * (want.Boxed ? BoxReach : 27) * S) - x, sp = (FetchRuns ? 230 : 30) * S * dt;
        left = side < 0;
        if (Math.Abs(d) > sp) { left = d < 0; x += Math.Sign(d) * sp; }
        else { x += d; left = at.X < x; if (at.OnFloor && Math.Abs(at.Vx) < 60 * dpi && !(cat != null && cat.Loot == at && cat.Mode == "flee")) { if (want.Boxed) { Mode("rummage", 3.4); ShowToys(); } else { if (cat != null && cat.Loot == want) { cat.Loot = null; cat.Go("sit", 7); Noise("meow1", 3); Say("Oddawaj, Rudzik!", 2); } Got(); } return; } }
        if (modeT > 25) { if (plan == "sleep") { sleepToy = ""; Doze(); } else { Say("Oddaj…", 2); Mode("idle", Pause()); } }
    }
    void Got()
    {
        switch (plan)
        {
            case "play": Reward(P.Fun); solo = false; Mode("play", 7); Hold(toy); break;
            case "sleep": Hold(toy); if (HasBed) Mode("carry", 1e9); else Doze(); break;
            case "break": Hold(toy); bringBack = solo = false; target = Clamp(Cursor.Position.X); Mode("carry", 1e9); break;
            default:
                Hold(toy); bringBack = plan == "return"; solo = plan == "wander";
                target = Clamp(solo && HasBed && rnd.NextDouble() < 0.45 ? bed.X + (rnd.NextDouble() - 0.5) * 60 * S : solo ? x + (rnd.Next(2) * 2 - 1) * (3 + rnd.NextDouble() * 5) * Cell : Cursor.Position.X); Mode("carry", 1e9); break;
        }
    }
    // doniosła zabawkę na miejsce
    void Delivered()
    {
        if (plan == "sleep") { Doze(); return; }
        if (plan == "playnow") { plan = "play"; Got(); return; }
        if (bringBack)
        {
            bringBack = false; P.Add(-1, 12, -2, -1); P.B.Played("ball"); Say(rnd.Next(2) == 0 ? "Rzuć jeszcze!" : "Przyniosłam!", 2.5); Burst("heart", 4);
            Mode("happy", 1.32); Good("play"); P.Save();
        }
        else if (!solo) Start("ask");
        else if (rnd.NextDouble() < 0.7) { Mode("play", 6 + rnd.NextDouble() * 6); }
        else Mode("idle", Pause());
    }
    // ktoś rzucił zabawkę: aport!
    void Chase(ToyWindow w)
    {
        bool free = mode == "idle" || mode == "puzzled" || mode == "perch" || mode == "climb" || mode == "walk" || mode == "run" || mode == "sniff" || mode == "bark" || mode == "stretch" || mode == "happy" || mode == "pet" || mode == "fetch" && plan != "sleep";
        if (!free || P.Sleeping || P.Energy < 12 || w.Id != "slipper" && Refuses(P.Fun)) return;
        zoom = 0; called = napAfter = greetAfter = false; Say(w.Id == "slipper" ? "Mój klapek!" : "Aport!", 1.8); Fetch(w.Id, "return");
    }

    bool GoingToSleep { get { return plan == "sleep" && (mode == "fetch" || mode == "rummage" || mode == "carry" || mode == "tobed"); } }
    // zasypianie: po klapka albo jeżyka, z nim na legowisko i lulu
    void GoSleep(double nap)
    {
        planNap = nap; sleepToy = PickSleepToy();
        if (sleepToy == "") { plan = "sleep"; if (HasBed) Mode("tobed", 1e9); else Doze(); } else Fetch(sleepToy, "sleep");
    }
    void Doze() { napT = planNap; P.Sleeping = true; if (sleepToy != "") Hold(sleepToy); Mode("sleep", 1e9); }

    // zabawa wybraną zabawką; klapka nigdy nie odmawia
    void Play(String id)
    {
        if (mode == "drag" || mode == "fall") return;
        if (id != null && !Owned(id)) { Say(HasPresent ? "Hm… zajrzyj pod choinkę!" : "Nie mam jeszcze reniferka!", 3); return; }
        if (P.Energy < 12) { Say("Oczka mi się kleją…", 2.5); return; }
        if (mode == "play" && !solo && (id == null || id == toy) || (mode == "fetch" || mode == "rummage" || mode == "carry" && plan == "playnow") && plan.StartsWith("play") && (id == null || id == toy)) return;
        accepted = mode == "ask";
        String next = id ?? (Holds(mode, "") ? toy : PickToy());
        if (!Holds(mode, "") && next != "slipper" && Refuses(P.Fun)) return;
        Wake(); zoom = 0; called = napAfter = greetAfter = false; Say(FindToy(next).Cheer, 2); Fetch(next, "play");
    }
}
