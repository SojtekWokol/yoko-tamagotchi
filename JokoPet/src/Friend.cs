// Rudzik: rudy kotek, który mieszka na pulpicie razem z Yoko. Podkrada klapka, goni się z nią i śpi obok.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

class CatWindow : Form
{
    public static readonly String[] Anims = { "cat_idle", "cat_walk", "cat_run", "cat_sit", "cat_sleep", "cat_carry", "cat_pounce", "cat_stretch", "cat_groom", "cat_rub", "cat_umbrella", "cat_umbidle", "cat_umbsit" };
    const int FW = 96, FH = 84, FG = 82;
    public double X, Y, Target, T, Len = 3; public new bool Left; public bool Dragged, Free, Rain; public ToyWindow Bed; public String Mode = "idle"; public ToyWindow Loot; public Action Clicked; public Func<double, int> Lift;
    readonly Dictionary<String, Bitmap> src = new Dictionary<String, Bitmap>(); readonly float dpi; double vy; Canvas cv; int scale; long key; bool moved, down; Point at; double gx, gy;

    readonly Stepper step = new Stepper(); double rise;
    public CatWindow(float d)
    {
        dpi = d; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "JokoCat"; Cursor = Cursors.Hand;
        foreach (var a in Anims) foreach (var n in new[] { a, "lcd_" + a }) using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(n + ".png")) using (var b = new Bitmap(s)) src[n] = new Bitmap(b);
    }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8; return c; } }
    protected override bool ShowWithoutActivation { get { return true; } }
    public bool OnFloor { get { return !Dragged && Y > -2; } }
    public bool Fast { get { return Mode == "run" || Mode == "steal" || Mode == "flee" || Mode == "gorun"; } }
    public bool Moving { get { return Dragged || Y < 0 || step.Active || Fast || Mode == "walk" || Mode == "tosleep" || Mode == "push" || Mode == "toleave" || Mode == "go" || Mode == "pounce"; } }
    public void Go(String m, double len) { Mode = m; T = 0; Len = len; }

    // ruch; zwraca true, gdy dotarł do celu albo skończył zajęcie
    public bool Step(double dt, int s)
    {
        T += dt; var wa = Desk.World(X); rise = step.Update(X, !Dragged && Y == 0, dt, s); if (Dragged) return false;
        if (Y < 0) { vy += 2600 * dpi * dt; Y = Math.Min(0, Y + vy * dt); if (Y == 0) vy = 0; return false; }
        double m = 34 * s; bool done = false;
        if (Fast || Mode == "walk" || Mode == "tosleep" || Mode == "push" || Mode == "toleave" || Mode == "go")
        {
            double aim = Mode == "walk" || Mode == "run" || Mode == "flee" ? Desk.Inside(Target, m) : Target, to = Free ? Target : Math.Max(wa.Left + m, Math.Min(wa.Right - m, aim)), d = to - X, sp = (Mode == "flee" ? 215 : Fast ? 245 : Mode == "go" && Math.Abs(d) > 90 * s ? 120 : Mode == "go" ? 45 : Mode == "push" ? 75 : Mode == "toleave" || Mode == "tosleep" && Math.Abs(d) > 200 * s ? 90 : 30) * s * dt;
            if (Math.Abs(d) > 1) Left = d < 0; if (Math.Abs(d) <= sp) { X = to; done = true; } else X += Math.Sign(d) * sp;
        }
        else done = T > Len;
        if (!Free) X = Math.Max(wa.Left + m, Math.Min(wa.Right - m, X)); if (Loot != null) Loot.Put(X + (Left ? -1 : 1) * 24 * s, 0); return done;
    }
    static int Loop(double t, params double[] fd) { double sum = 0; for (int i = 1; i < fd.Length; i += 2) sum += fd[i]; t %= sum; for (int i = 0; i < fd.Length; i += 2) { if (t < fd[i + 1]) return (int)fd[i]; t -= fd[i + 1]; } return (int)fd[0]; }
    String Anim(out int f)
    {
        if (Dragged || Y < 0 || step.Active && Loot == null) { f = 2; return "cat_pounce"; }
        if (Loot != null) { f = Fast ? (int)(T * 14) % 6 : 0; return "cat_carry"; }
        if (Rain && Mode == "idle") { f = Loop(T, 0, 1.9, 1, .13, 0, .8, 2, .4, 0, .3, 3, .5, 0, 1.4); return "cat_umbidle"; }
        if (Rain && Mode == "sit") { f = Loop(T, 0, 2.2, 1, .14, 0, 1.2, 2, .15, 0, .9, 4, .5, 0, .8, 3, 1.3); return "cat_umbsit"; }
        switch (Mode)
        {
            case "push": case "toleave": f = (int)(T * 13) % 6; return "cat_walk";
            case "walk": case "tosleep": f = (int)(T * 9) % 6; return Rain ? "cat_umbrella" : "cat_walk";
            case "go": f = (int)(T * 11) % 6; return Rain ? "cat_umbrella" : "cat_walk";
            case "groom": f = Loop(T, 0, .25, 1, .16, 2, .2, 1, .16, 2, .2, 3, .16, 2, .2, 4, .5, 5, .35); return "cat_groom";
            case "rub": f = Loop(T, 0, .3, 1, .3, 2, .35, 3, .4, 2, .3, 4, .45); return "cat_rub";
            case "crouch": f = (int)(T * 5) % 2 == 0 ? 0 : 1; return "cat_pounce";
            case "run": case "steal": case "flee": case "gorun": f = (int)(T * 15) % 6; return "cat_run";
            case "sit": f = T < .3 ? (int)(T / .15) : Loop(T, 2, 2.4, 5, .14, 2, 1.2, 3, .3, 2, .15, 3, .3, 2, .15, 3, .3, 4, .3, 2, .2, 4, .3); return "cat_sit";
            case "sleep": f = T < 1.6 ? (int)(T / .4) : Loop(T, 4, 1.4, 5, 1.4); return "cat_sleep";
            case "pounce": f = Math.Min(5, (int)(T / Len * 6)); return "cat_pounce";
            case "stretch": f = Math.Min(5, (int)(T / Len * 6)); return "cat_stretch";
        }
        f = Loop(T, 0, 1.9, 1, .13, 0, .8, 2, .35, 0, .3, 4, .35, 0, .8, 3, 1.1); return "cat_idle";
    }
    public void Draw(int s, bool retro)
    {
        if (!Visible) return; int f; var a = Anim(out f);
        if (cv == null || scale != s) { if (cv != null) cv.Dispose(); cv = new Canvas(FW * s, FH * s); scale = s; key = 0; }
        int off = a.StartsWith("cat_umb") ? (Left ? -7 : 7) * s : 0; // w tych klatkach kotek stoi bliżej ogona, bo z przodu jest parasolka
        int px = (int)Math.Round(X) + off - FW * s / 2, py = (int)Math.Round(Desk.Floor(X) + Y + rise) - s - FG * s - (Dragged || Lift == null ? 0 : Lift(X));
        long k = 1 + a.GetHashCode() * 31L + f + px * 100003L + py * 1009L + (Left ? 7 : 0) + (retro ? 13 : 0) + (Bed != null && Math.Abs(Bed.X - X) < 90 * s ? (long)Bed.X * 7919L : 0); if (k == key) return; key = k;
        var g = cv.G; Px.Sharp(g); g.Clear(Color.Transparent);
        if (OnFloor && !step.Active && Mode != "pounce") { var c = Color.FromArgb(46, 40, 20, 30); Px.Fill(g, c, (FW / 2 - 22) * s - off, FG * s, 44 * s, s); }
        var st = g.Save(); g.TranslateTransform(FW / 2 * s, 0); if (Left) g.ScaleTransform(-1, 1);
        g.DrawImage(src[(retro ? "lcd_" : "") + a], new Rectangle(-FW / 2 * s, 0, FW * s, FH * s), f * FW, 0, FW, FH, GraphicsUnit.Pixel); g.Restore(st);
        if (Bed != null && !Dragged && !step.Active && Y > -2 && Math.Abs(Bed.X - X) < Bed.ImgWidth * s / 2) // przednie futerko łóżeczka zasłania łapki
        {
            var bi = Bed.Face(retro); const int rim = 11; int bx = (int)Math.Round(Bed.X) - bi.Width * s / 2 - px, by = Desk.Floor(Bed.X) - s - rim * s - py;
            g.DrawImage(bi, new Rectangle(bx, by, bi.Width * s, rim * s), 0, bi.Height - rim, bi.Width, rim, GraphicsUnit.Pixel);
        }
        cv.Push(Handle, px, py);
    }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; at = Cursor.Position; down = true; moved = false; gx = X - at.X; gy = Desk.Floor(X) + Y - at.Y; Capture = true; }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!down || e.Button != MouseButtons.Left) return; var c = Cursor.Position; if (!moved && Math.Abs(c.X - at.X) + Math.Abs(c.Y - at.Y) <= 6) return;
        moved = Dragged = true; X = c.X + gx; Y = Math.Min(0, c.Y + gy - Desk.Floor(X));
    }
    void Let() { if (Dragged) { Dragged = false; vy = 0; Go("idle", 3); } moved = down = false; }
    protected override void OnMouseUp(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; bool click = down && !moved; Let(); if (click && Clicked != null) Clicked(); }
    protected override void OnMouseCaptureChanged(EventArgs e) { if (!Capture) Let(); base.OnMouseCaptureChanged(e); }
    protected override void Dispose(bool d) { if (d) { if (cv != null) { cv.Dispose(); cv = null; } foreach (var b in src.Values) b.Dispose(); src.Clear(); } base.Dispose(d); }
}

partial class PetForm
{
    CatWindow cat; double catCool = 40;
    void ToggleFriend() { P.NoFriend = !P.NoFriend; ShowFriend(); if (!P.Sleeping) Say(P.NoFriend ? "Pa, Rudzik!" : "Rudzik! Chodź!", 3); }
    void ShowFriend()
    {
        bool on = !P.NoFriend && !Away;
        if (on && cat == null)
        {
            cat = new CatWindow(dpi) { Lift = LiftAt }; CatArrive();
            cat.Clicked = delegate { if (CatBusy) { Noise("meow1", 3); return; } Noise(rnd.Next(2) == 0 ? "meow1" : "meow2", 3); if (cat.Loot == null && cat.OnFloor) cat.Go(rnd.Next(2) == 0 ? "stretch" : "sit", rnd.Next(2) == 0 ? 2 : 8); };
        }
        if (cat == null) return;
        if (P.NoFriend) { if (Away || !cat.Visible) CatGone(); else if (!catLeaving) CatLeave(); return; }
        if (!on) GiveBack(); if (cat.Visible != on) cat.Visible = on; ShowToys();
    }
    void GiveBack() { if (cat == null || cat.Loot == null) return; var w = cat.Loot; cat.Loot = null; w.Held = false; w.Put(cat.X + (cat.Left ? -1 : 1) * 24 * S, -10 * S); ShowToys(); }
    bool YokoFree { get { return !P.Sleeping && !Focusing && ledge == null && hop == null && (mode == "idle" || mode == "walk" || mode == "sniff" || mode == "stretch") && !Sad; } }
    double Away2(double from, double cells) { double l = Work.Left + Cell, r = Work.Right - Cell; bool right = from < l + (r - l) * 0.35 || from < l + (r - l) * 0.65 && rnd.Next(2) == 0; return Math.Max(l, Math.Min(r, from + (right ? 1 : -1) * cells * Cell)); }

    void Steal()
    {
        var w = Win("slipper"); if (cat == null || CatBusy || P.ToysAway || w.Held || w.Boxed || !w.OnFloor || cat.Loot != null || !cat.OnFloor) return;
        cat.Target = w.X; cat.Go("steal", 0); catCool = 90 + rnd.Next(150);
    }
    void PlayTag()
    {
        if (cat == null || CatBusy || !cat.OnFloor || cat.Loot != null || ledge != null || hop != null || P.Sleeping) return;
        cat.Target = Away2(cat.X, 7 + rnd.NextDouble() * 4); cat.Go("run", 0); Say("Berek! Gonię cię!", 2.5); Mode("tag", 1e9); catCool = 90 + rnd.Next(150);
    }
    // Yoko biegnie za kotkiem
    void BehaveTag(double dt)
    {
        if (cat == null || modeT > 12) { Mode("idle", 3); return; }
        double d = cat.X - x, sp = 230 * S * dt; left = d < 0;
        if (Math.Abs(d) > 40 * S) { x += Math.Sign(d) * Math.Min(sp, Math.Abs(d) - 39 * S); return; }
        if (cat.Mode == "run" && modeT < 9) return;
        Say("Mam cię!", 2); Burst("heart", 5); P.Add(0, 10, -2, -1); cat.Left = !left; cat.Go("pounce", 0.9); Mode("happy", 1.32);
    }

    void CatTick(double dt)
    {
        if (cat == null || !cat.Visible) return;
        cat.Rain = Raining; bool done = cat.Step(dt, S); if (done && CatMoves()) { if (cat == null) return; done = false; } CatBedTick(dt); if (CatBusy) { cat.Draw(S, P.Lcd); return; }
        if (cat.Loot != null && (cat.Dragged || !P.NoFriend && P.ToysAway)) GiveBack();
        if (Focusing && cat.OnFloor && cat.Mode != "sleep" && cat.Mode != "tosleep") { GiveBack(); CatNap(); done = false; }
        if ((catCool -= dt) <= 0 && YokoFree && cat.OnFloor && cat.Loot == null && cat.Mode != "steal") { int q = rnd.Next(10); if (q < 2) Steal(); else if (q < 3) PlayTag(); else StartDuet(PickDuet()); if (catCool <= 0) catCool = 20; }
        if (duet != "" && mode != "duet") EndDuet(false);        // Yoko zajęła się czymś innym
        if (done) { if (duet != "") cat.Go("wait", 1e9); else CatNext(); }
        cat.Draw(S, P.Lcd);
    }
    bool cuddle; double cuddleOdds = 0.45;
    void CatNap()
    {
        if (cat == null || CatBusy) return; bool own = HasCatBed && Math.Abs(catBed.X - x) < 30 * S;       // Yoko zajęła jego łóżeczko
        cuddle = (P.Sleeping || Booming) && HasBed && Math.Abs(bed.X - x) < 30 * S && rnd.NextDouble() < cuddleOdds; // wtula się w nią na dużym legowisku
        if (cuddle) { cat.Target = x + (cat.X < x ? -1 : 1) * 44 * S; cat.Go("tosleep", 0); return; }
        if (HasCatBed && !own) { cat.Target = catBed.X; cat.Go("tosleep", 0); return; }
        double side = cat.X < x ? -1 : 1; cat.Target = x + side * 52 * S; if (cat.Target < Desk.At(x).Left + 34 * S || cat.Target > Desk.At(x).Right - 34 * S) cat.Target = x - side * 52 * S; cat.Go("tosleep", 0);
    }
    void CatNext()
    {
        switch (cat.Mode)
        {
            case "steal":
                var w = Win("slipper"); if (w.Held || w.Boxed || !w.OnFloor || Math.Abs(w.X - cat.X) > 20 * S) { cat.Go("sit", 6); return; }
                w.Held = true; cat.Loot = w; ShowToys(); cat.Target = Away2(cat.X, 6 + rnd.NextDouble() * 5); cat.Go("flee", 0);
                if (YokoFree) { Fetch("slipper", "wander"); Say("Ej! Mój klapek!", 2.5); } return;
            case "flee": cat.Go("hold", 6); return;                 // czeka z klapkiem, aż Yoko go odbierze
            case "hold": GiveBack(); cat.Go("sit", 7); return;
            case "tosleep":
                catNapBed = HasCatBed && Math.Abs(catBed.X - cat.X) < 20 * S; if (cuddle) catNapBed = false; else if (HasCatBed && !catNapBed && Math.Abs(catBed.X - x) >= 30 * S) { CatNap(); return; }
                if (catNapBed || P.Sleeping || Focusing || Booming) { cat.Left = cuddle ? cat.X < x : x < cat.X; cat.Go("sleep", 20); } else cat.Go("sit", 6); return;
            case "sleep": if (P.Sleeping || Focusing || Booming) { cat.T = 1.7; return; } cat.Go("stretch", 2); return;
        }
        if (P.Sleeping && mode == "sleep" && rnd.Next(2) == 0) { CatNap(); return; }
        double r = rnd.NextDouble();
        if (r < 0.4) { cat.Target = rnd.Next(3) == 0 ? x + (rnd.Next(2) * 2 - 1) * 60 * S : cat.X + (rnd.NextDouble() - 0.5) * 8 * Cell; cat.Go("walk", 0); }
        else if (r < 0.48 && HasCatBed) CatNap(); else if (r < 0.7) cat.Go("sit", 6 + rnd.NextDouble() * 12); else if (r < 0.78) cat.Go("stretch", 2); else if (r < 0.84) cat.Go("pounce", 0.9); else cat.Go("idle", 4 + rnd.NextDouble() * 8);
    }
}
