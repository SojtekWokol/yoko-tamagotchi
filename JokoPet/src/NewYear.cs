// Sylwester: ciche fajerwerki z pikseli, a Yoko chowa się pod kocykiem i czeka na głaskanie
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

class FireWindow : Form
{
    class Spark { public double X, Y, Vx, Vy, Life, Max; public IntPtr C; public int Size; public Rocket Head; }
    class Rocket { public double Top; public int Kind; public IntPtr A, B; }
    static readonly Color Key = Color.FromArgb(1, 2, 3); static readonly Brush KeyBrush = new SolidBrush(Key);
    
    // zwykłe GDI: przy setkach iskier na sekundę dużo szybsze niż Graphics
    [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern IntPtr CreateSolidBrush(int bgr);
    [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern bool PolyPolygon(IntPtr dc, Point[] p, int[] counts, int n);
    [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern IntPtr GetStockObject(int i);
    [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern int SetPolyFillMode(IntPtr dc, int m);
    public static IntPtr Br(int r, int g, int b) { return CreateSolidBrush(r | g << 8 | b << 16); }
    public static readonly IntPtr KeyGdi = Br(1, 2, 3);
    // wszystkie prostokąty jednego koloru w jednym wywołaniu, bo każde osobne kosztuje
    public static void Fill(IntPtr dc, List<Rectangle> l, IntPtr b)
    {
        if (l.Count == 0) return; var p = new Point[l.Count * 4]; var n = new int[l.Count];
        for (int i = 0; i < n.Length; i++) { var q = l[i]; n[i] = 4; p[i * 4] = q.Location; p[i * 4 + 1] = new Point(q.Right, q.Top); p[i * 4 + 2] = new Point(q.Right, q.Bottom); p[i * 4 + 3] = new Point(q.Left, q.Bottom); }
        var before = SelectObject(dc, b); var pen = SelectObject(dc, GetStockObject(8)); SetPolyFillMode(dc, 2); PolyPolygon(dc, p, n, n.Length); SelectObject(dc, before); SelectObject(dc, pen);
    }
    static readonly IntPtr[] Colors = { Br(255, 120, 150), Br(255, 209, 84), Br(120, 200, 255), Br(150, 230, 140), Br(200, 150, 255), Br(255, 160, 80), Br(255, 250, 240) };
    static readonly String[] Heart = { ".##.##.", "#######", "#######", ".#####.", "..###..", "...#..." }, Paw = { ".#..#..", ".#..#.#", "#.....#", "#.###..", "..####.", ".#####.", "..###.." };
    readonly List<Spark> sparks = new List<Spark>(); readonly Random rnd = new Random(); readonly int u; Rectangle wa; double next; bool dirty = true;
    readonly List<Rectangle> old = new List<Rectangle>(); readonly Dictionary<IntPtr, List<Rectangle>> batch = new Dictionary<IntPtr, List<Rectangle>>();
    public double Left2; public int Fired; // ile sekund pokazu zostało

    public FireWindow(float dpi)
    {
        foreach (var c in Colors) batch[c] = new List<Rectangle>();
        u = Math.Max(1, (int)Math.Round(2 * dpi)); wa = Desk.Bounds;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Bounds = wa; TopMost = true; Text = "JokoFire"; BackColor = Key; TransparencyKey = Key;
    }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80 | 0x20 | 0x80000 | 0x08000000 | 0x8; return c; } } // przepuszcza kliknięcia
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Desk.NotFullscreen(Handle); }
    protected override bool ShowWithoutActivation { get { return true; } }
    public bool Done { get { return Left2 <= 0 && sparks.Count == 0; } }
    public int Alive { get { return sparks.Count; } }

    void Launch()
    {
        Fired++; int a = rnd.Next(Colors.Length); double sx = wa.Left + wa.Width * (0.04 + rnd.NextDouble() * 0.92); var at = Desk.At(sx); var r = new Rocket { Top = at.Top + at.Height * (0.12 + rnd.NextDouble() * 0.33), Kind = rnd.Next(5), A = Colors[a], B = Colors[(a + 1 + rnd.Next(Colors.Length - 1)) % Colors.Length] };
        double g = 520 * u, v = Math.Sqrt(2 * g * (at.Bottom - r.Top)); // dolatuje do szczytu i tam wybucha
        sparks.Add(new Spark { X = sx, Y = at.Bottom, Vx = (rnd.NextDouble() - 0.5) * 60 * u, Vy = -v, Max = 9, C = r.A, Size = 2, Head = r });
    }
    void Boom(Spark s)
    {
        var r = s.Head;
        if (r.Kind >= 3) // serduszko albo łapka
        {
            var p = r.Kind == 3 ? Heart : Paw; for (int y = 0; y < p.Length; y++) for (int x = 0; x < 7; x++) if (p[y][x] == '#') sparks.Add(new Spark { X = s.X, Y = s.Y, Vx = (x - 3) * 42 * u, Vy = (y - 3) * 42 * u, Max = 1.7 + rnd.NextDouble() * 0.4, C = r.Kind == 3 ? Colors[0] : r.A, Size = 2 });
            return;
        }
        int n = 54 + rnd.Next(18); double sp = (110 + rnd.Next(70)) * u;
        for (int i = 0; i < n; i++)
        {
            double a = Math.PI * 2 * i / n, v = r.Kind == 0 ? sp * (i % 2 == 0 ? 1.1 : 0.6) : r.Kind == 1 ? sp * (i % 3 == 0 ? 1.1 : i % 3 == 1 ? 0.7 : 0.35) : sp * (0.35 + rnd.NextDouble() * 0.75);
            sparks.Add(new Spark { X = s.X, Y = s.Y, Vx = Math.Cos(a) * v, Vy = Math.Sin(a) * v, Max = 1.3 + rnd.NextDouble() * 0.7, C = i % 2 == 0 ? r.A : r.B, Size = rnd.Next(3) == 0 ? 2 : 1 });
        }
    }
    public void Advance(double dt)
    {
        if (!Visible) return; var now = Desk.Bounds; if (now != wa) { wa = now; Bounds = wa; sparks.Clear(); Invalidate(); return; }
        Left2 -= dt; if (Left2 > 0 && (next -= dt) <= 0) { Launch(); if (rnd.Next(3) == 0) Launch(); next = Left2 < 6 ? 0.2 : 0.35 + rnd.NextDouble() * 0.6; }
        using (var g = CreateGraphics())
        {
            if (dirty) { dirty = false; g.Clear(Key); } var dc = g.GetHdc();
            Fill(dc, old, KeyGdi); old.Clear(); foreach (var l in batch.Values) l.Clear();
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var s = sparks[i]; s.Life += dt; s.X += s.Vx * dt; s.Y += s.Vy * dt;
                if (s.Head != null)
                {
                    s.Vy += 520 * u * dt; if (s.Vy < -90 * u) { if (rnd.Next(2) == 0) sparks.Add(new Spark { X = s.X, Y = s.Y + 4 * u, Vx = (rnd.NextDouble() - 0.5) * 16 * u, Vy = 20 * u, Max = 0.35, C = Colors[1], Size = 1 }); continue; }
                    Boom(s); sparks.RemoveAt(i); continue;
                }
                double drag = Math.Pow(0.32, dt); s.Vx *= drag; s.Vy = s.Vy * drag + 26 * u * dt; if (s.Life > s.Max) sparks.RemoveAt(i);
            }
            foreach (var s in sparks)
            {
                if (s.Head == null && s.Max - s.Life < 0.5 && (int)(s.Life * 14) % 2 == 0) continue; // gaśnie mrugając
                for (int k = 2; k >= 0; k--) // iskra i dwa coraz mniejsze ślady za nią
                {
                    int z = Math.Max(1, s.Size + 2 - k) * u; double back = s.Head == null && s.Life < 0.12 ? 0 : k * 0.045;
                    var d = new Rectangle((int)((s.X - s.Vx * back) / u) * u, (int)((s.Y - s.Vy * back) / u) * u, z, z); d.Offset(-wa.Left, -wa.Top); batch[s.C].Add(d); old.Add(d);
                }
            }
            foreach (var q in batch) Fill(dc, q.Value, q.Key);
            g.ReleaseHdc(dc);
        }
    }
    protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.FillRectangle(KeyBrush, e.ClipRectangle); }
}

partial class PetForm
{
    FireWindow fire; double fear, soothT, fireT; bool soothed; int counted = -1;
    bool Booming { get { return fire != null; } }
    static readonly String[] BlanketSay = { "Za głośno…", "Przytul mnie…", "Kiedy koniec?", "Boję się…" };

    void ToggleFire() { if (Booming) { fire.Left2 = 0; return; } StartFire(60); }
    void StartFire(double seconds)
    {
        if (Booming || Away) return; EndSeek();
        fire = new FireWindow(dpi) { Left2 = seconds }; fire.Show(); ShowToys(); fear = 100; soothed = false; soothT = 0; fireT = 0;
        if (cat != null && cat.OnFloor && !cat.Dragged && !CatBusy && cat.Mode != "sleep") { GiveBack(); CatNap(); } // Rudzika nic nie rusza
        if (mode == "drag" || mode == "fall" || hop != null) return;
        P.Sleeping = false; zoom = 0; called = napAfter = greetAfter = bringBack = false; plan = ""; Say("Co to było?!", 2); Mode("scare", 1.7);
    }
    void StopFire() { if (fire == null) return; fire.Close(); fire.Dispose(); fire = null; }
    void FireTick(double dt)
    {
        if (!Booming) return; if (Away) { StopFire(); return; }
        if ((fireT += dt) >= 0.028) { fire.Advance(fireT); fireT = 0; } if (fire.Done) StopFire();
    }
    // odliczanie i pokaz o północy w Nowy Rok, raz w roku
    void MidnightTick()
    {
        var n = Season.Now; if (Away || Focusing) return;
        if (n.Month == 12 && n.Day == 31 && n.Hour == 23 && n.Minute == 59 && n.Second >= 50) { int k = 60 - n.Second; if (k != counted) { counted = k; EndSeek(); if (mode != "sleep") Say(k + "…", 1.2); } }
        if (n.Month == 1 && n.Day == 1 && n.Hour == 0 && n.Minute < 5 && P.YearSeen != n.Year) { P.YearSeen = n.Year; StartFire(150); Say("Szczęśliwego Nowego Roku!", 4); P.Save(); }
    }
    bool BlanketTime { get { return Booming && ledge == null && hop == null; } }
    void ToBlanket() { target = HasBed ? Clamp(bed.X) : x; Mode("toblanket", 1e9); }
    void BehaveFear(double dt)
    {
        switch (mode)
        {
            case "scare": if (modeT > modeLen) ToBlanket(); break;
            case "toblanket":
                if (HasBed) target = Clamp(bed.X); double d = target - x, sp = 230 * S * dt; if (Math.Abs(d) > 1) left = d < 0;
                if (Math.Abs(d) > sp) { x += Math.Sign(d) * sp; break; }
                x = target; Mode("blanket", 1e9); Say(soothed ? "Teraz popatrzę!" : "Pogłaszczesz mnie?", 3.5); break;
            case "blanket":
                if (!Booming) fear -= 9 * dt;
                if (Booming && !soothed && say == null && (soothT -= dt) <= 0) { soothT = 6 + rnd.NextDouble() * 5; Say(BlanketSay[rnd.Next(BlanketSay.Length)], 2.5); }
                if (!Booming && (fear <= 0 || soothed)) { Say(soothed ? "Razem raźniej!" : "Już cicho? Uff…", 3); Mode("stretch", 2.3); }
                break;
        }
    }
    double calmCool;
    void Soothe()
    {
        Burst("heart", 2); if (mode != "blanket" || soothed || t < calmCool) return;
        calmCool = t + 0.8; fear -= 18; soothT = 4; if (fear > 30) { Say(fear > 60 ? "Mmm… jeszcze…" : "Już trochę lepiej…", 2); return; }
        soothed = true; Say("Przy Tobie się nie boję!", 4); Burst("heart", 10); P.Add(0, 15, 0, 0); Good("calm"); P.Save();
    }
    String FearAnim(out int f)
    {
        if (mode == "toblanket") { f = (int)(modeT * 15) % 6; return "run"; }
        if (mode == "scare") { f = modeT < .5 ? 0 : Loop(modeT, 0, .09, 1, .09); return "scared"; }
        f = soothed ? Loop(modeT, 4, 2.6, 5, 1.8) : Loop(modeT, 0, .12, 1, .12, 0, .12, 1, .12, 0, .8, 2, .9, 0, .7, 3, 1.2); return "blanket";
    }
}
