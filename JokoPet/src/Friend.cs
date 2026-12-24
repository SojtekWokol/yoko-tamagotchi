// Rudzik: rudy kotek, który mieszka na pulpicie razem z Yoko. Podkrada klapka, goni się z nią i śpi obok.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

class CatWindow : Form
{
    public static readonly String[] Anims = { "cat_idle", "cat_walk", "cat_run", "cat_sit", "cat_sleep", "cat_carry", "cat_pounce", "cat_stretch" };
    const int FW = 96, FH = 84, FG = 82;
    public double X, Y, Target, T, Len = 3; public new bool Left; public bool Dragged; public String Mode = "idle"; public ToyWindow Loot; public Action Clicked; public Func<double, int> Lift;
    readonly Dictionary<String, Bitmap> src = new Dictionary<String, Bitmap>(); readonly float dpi; double vy; Canvas cv; int scale; long key; bool moved, down; Point at; double gx, gy;

    public CatWindow(float d)
    {
        dpi = d; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "JokoCat"; Cursor = Cursors.Hand;
        foreach (var a in Anims) foreach (var n in new[] { a, "lcd_" + a }) using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(n + ".png")) using (var b = new Bitmap(s)) src[n] = new Bitmap(b);
    }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8; return c; } }
    protected override bool ShowWithoutActivation { get { return true; } }
    public bool OnFloor { get { return !Dragged && Y > -2; } }
    public bool Fast { get { return Mode == "run" || Mode == "steal" || Mode == "flee"; } }
    public bool Moving { get { return Dragged || Y < 0 || Fast || Mode == "walk" || Mode == "tosleep" || Mode == "pounce"; } }
    public void Go(String m, double len) { Mode = m; T = 0; Len = len; }

    // ruch; zwraca true, gdy dotarł do celu albo skończył zajęcie
    public bool Step(double dt, int s)
    {
        T += dt; var wa = Screen.PrimaryScreen.WorkingArea; if (Dragged) return false;
        if (Y < 0) { vy += 2600 * dpi * dt; Y = Math.Min(0, Y + vy * dt); if (Y == 0) vy = 0; return false; }
        double m = 34 * s; bool done = false;
        if (Fast || Mode == "walk" || Mode == "tosleep")
        {
            double to = Math.Max(wa.Left + m, Math.Min(wa.Right - m, Target)), d = to - X, sp = (Mode == "flee" ? 215 : Fast ? 245 : 30) * s * dt;
            if (Math.Abs(d) > 1) Left = d < 0; if (Math.Abs(d) <= sp) { X = to; done = true; } else X += Math.Sign(d) * sp;
        }
        else done = T > Len;
        X = Math.Max(wa.Left + m, Math.Min(wa.Right - m, X)); if (Loot != null) Loot.Put(X + (Left ? -1 : 1) * 24 * s, 0); return done;
    }
    static int Loop(double t, params double[] fd) { double sum = 0; for (int i = 1; i < fd.Length; i += 2) sum += fd[i]; t %= sum; for (int i = 0; i < fd.Length; i += 2) { if (t < fd[i + 1]) return (int)fd[i]; t -= fd[i + 1]; } return (int)fd[0]; }
    String Anim(out int f)
    {
        if (Dragged || Y < 0) { f = 2; return "cat_pounce"; }
        if (Loot != null) { f = Fast ? (int)(T * 14) % 6 : 0; return "cat_carry"; }
        switch (Mode)
        {
            case "walk": case "tosleep": f = (int)(T * 9) % 6; return "cat_walk";
            case "run": case "steal": case "flee": f = (int)(T * 15) % 6; return "cat_run";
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
        int px = (int)Math.Round(X) - FW * s / 2, py = (int)Math.Round(Screen.PrimaryScreen.WorkingArea.Bottom + Y) - s - FG * s - (Dragged || Lift == null ? 0 : Lift(X));
        long k = 1 + a.GetHashCode() * 31L + f + px * 100003L + py * 1009L + (Left ? 7 : 0) + (retro ? 13 : 0); if (k == key) return; key = k;
        var g = cv.G; Px.Sharp(g); g.Clear(Color.Transparent);
        if (OnFloor && Mode != "pounce") { var c = Color.FromArgb(46, 40, 20, 30); Px.Fill(g, c, (FW / 2 - 22) * s, FG * s, 44 * s, s); }
        var st = g.Save(); g.TranslateTransform(FW / 2 * s, 0); if (Left) g.ScaleTransform(-1, 1);
        g.DrawImage(src[(retro ? "lcd_" : "") + a], new Rectangle(-FW / 2 * s, 0, FW * s, FH * s), f * FW, 0, FW, FH, GraphicsUnit.Pixel); g.Restore(st); cv.Push(Handle, px, py);
    }
    protected override void OnMouseDown(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; at = Cursor.Position; down = true; moved = false; gx = X - at.X; gy = Y - at.Y; Capture = true; }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!down || e.Button != MouseButtons.Left) return; var c = Cursor.Position; if (!moved && Math.Abs(c.X - at.X) + Math.Abs(c.Y - at.Y) <= 6) return;
        moved = Dragged = true; X = c.X + gx; Y = Math.Min(0, c.Y + gy);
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
            cat = new CatWindow(dpi) { Lift = LiftAt }; bool right = x < Work.Left + Work.Width / 2; cat.X = right ? Work.Right : Work.Left; cat.Target = x + (right ? 1 : -1) * 2.2 * Cell; cat.Go("walk", 0);
            if (Math.Abs(cat.X - cat.Target) > 5 * Cell) cat.X = cat.Target + (right ? 5 : -5) * Cell;
            cat.Clicked = delegate { Noise(rnd.Next(2) == 0 ? "meow1" : "meow2", 3); if (cat.Loot == null && cat.OnFloor) cat.Go(rnd.Next(2) == 0 ? "stretch" : "sit", rnd.Next(2) == 0 ? 2 : 8); };
        }
        if (cat == null) return; if (!on) GiveBack(); if (cat.Visible != on) cat.Visible = on;
        if (P.NoFriend) { cat.Close(); cat.Dispose(); cat = null; }
    }
    void GiveBack() { if (cat == null || cat.Loot == null) return; var w = cat.Loot; cat.Loot = null; w.Held = false; w.Put(cat.X + (cat.Left ? -1 : 1) * 24 * S, -10 * S); ShowToys(); }
    bool YokoFree { get { return !P.Sleeping && !Focusing && ledge == null && hop == null && (mode == "idle" || mode == "walk" || mode == "sniff" || mode == "stretch") && !Sad; } }
    double Away2(double from, double cells) { double l = Work.Left + Cell, r = Work.Right - Cell; bool right = from < l + (r - l) * 0.35 || from < l + (r - l) * 0.65 && rnd.Next(2) == 0; return Math.Max(l, Math.Min(r, from + (right ? 1 : -1) * cells * Cell)); }

    void Steal()
    {
        var w = Win("slipper"); if (cat == null || P.ToysAway || w.Held || w.Boxed || !w.OnFloor || cat.Loot != null || !cat.OnFloor) return;
        cat.Target = w.X; cat.Go("steal", 0); catCool = 90 + rnd.Next(150);
    }
    void PlayTag()
    {
        if (cat == null || !cat.OnFloor || cat.Loot != null || ledge != null || hop != null || P.Sleeping) return;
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
        bool done = cat.Step(dt, S);
        if (cat.Loot != null && (cat.Dragged || !P.NoFriend && P.ToysAway)) GiveBack();
        if (Focusing && cat.OnFloor && cat.Mode != "sleep" && cat.Mode != "tosleep") { GiveBack(); CatNap(); done = false; }
        if ((catCool -= dt) <= 0 && YokoFree && cat.OnFloor && cat.Loot == null && cat.Mode != "steal") { if (rnd.Next(5) < 3) Steal(); else PlayTag(); if (catCool <= 0) catCool = 20; }
        if (done) CatNext();
        cat.Draw(S, P.Lcd);
    }
    void CatNap() { double side = cat.X < x ? -1 : 1; cat.Target = x + side * 52 * S; if (cat.Target < Work.Left + 34 * S || cat.Target > Work.Right - 34 * S) cat.Target = x - side * 52 * S; cat.Go("tosleep", 0); }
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
            case "tosleep": if (P.Sleeping || Focusing || Booming) { cat.Left = x < cat.X; cat.Go("sleep", 20); } else cat.Go("sit", 6); return;
            case "sleep": if (P.Sleeping || Focusing || Booming) { cat.T = 1.7; return; } cat.Go("stretch", 2); return;
        }
        if (P.Sleeping && mode == "sleep" && rnd.Next(2) == 0) { CatNap(); return; }
        double r = rnd.NextDouble();
        if (r < 0.4) { cat.Target = rnd.Next(3) == 0 ? x + (rnd.Next(2) * 2 - 1) * 60 * S : cat.X + (rnd.NextDouble() - 0.5) * 8 * Cell; cat.Go("walk", 0); }
        else if (r < 0.7) cat.Go("sit", 6 + rnd.NextDouble() * 12); else if (r < 0.78) cat.Go("stretch", 2); else if (r < 0.84) cat.Go("pounce", 0.9); else cat.Go("idle", 4 + rnd.NextDouble() * 8);
    }
}
