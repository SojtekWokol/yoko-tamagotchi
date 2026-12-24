// Śnieg na pulpicie: przepuszcza kliknięcia, osiada na oknach i na ziemi, a Yoko zostawia w nim ślady
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

class SnowWindow : Form
{
    class Flake { public double X, Y, V, Sway, Phase; public int Size; public Rectangle Drawn; }
    class Pile { public IntPtr H; public int Left, Top, Right; public double[] Col; public int[] Shown; public List<Point> Free = new List<Point>(); }
    static readonly Color Key = Color.FromArgb(1, 2, 3); static readonly Brush KeyBrush = new SolidBrush(Key), White = new SolidBrush(Color.FromArgb(250, 252, 255)), Blue = new SolidBrush(Color.FromArgb(206, 224, 244));
    readonly List<Flake> flakes = new List<Flake>(); readonly Dictionary<IntPtr, Pile> piles = new Dictionary<IntPtr, Pile>();
    readonly Random rnd = new Random(); readonly int u; readonly List<Pile> grounds = new List<Pile>(); double time, lookT; Rectangle wa;
    readonly Ink ink = new Ink();
    // zbiera prostokąty i maluje je naraz (tło, biel, błękit); osobno każdy płatek zjadał jedną trzecią rdzenia
    class Ink
    {
        static readonly IntPtr WhiteGdi = FireWindow.Br(250, 252, 255), BlueGdi = FireWindow.Br(206, 224, 244);
        public Graphics G; public int Dx, Dy; readonly List<Rectangle> key = new List<Rectangle>(), white = new List<Rectangle>(), blue = new List<Rectangle>();
        public void FillRectangle(Brush b, Rectangle r) { r.Offset(Dx, Dy); (b == KeyBrush ? key : b == White ? white : blue).Add(r); }
        public void FillRectangle(Brush b, int x, int y, int w, int h) { FillRectangle(b, new Rectangle(x, y, w, h)); }
        public void Flush()
        {
            var dc = G.GetHdc(); FireWindow.Fill(dc, key, FireWindow.KeyGdi); FireWindow.Fill(dc, white, WhiteGdi); FireWindow.Fill(dc, blue, BlueGdi); G.ReleaseHdc(dc); key.Clear(); white.Clear(); blue.Clear();
        }
    }
    int Step { get { return 3 * u; } } // szerokość kolumny zaspy

    public SnowWindow(float dpi)
    {
        u = Math.Max(1, (int)Math.Round(2 * dpi)); wa = Desk.Bounds;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Bounds = wa; TopMost = true; Text = "JokoSnow"; BackColor = Key; TransparencyKey = Key;
        MakeGround();
        for (int i = 0; i < wa.Width / 34; i++) { var f = new Flake(); Reset(f); f.Y += rnd.Next(Desk.At(f.X).Height); flakes.Add(f); }
    }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80 | 0x20 | 0x80000 | 0x08000000 | 0x8; return c; } }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Desk.NotFullscreen(Handle); }
    protected override bool ShowWithoutActivation { get { return true; } }
    Pile NewPile(IntPtr h, int l, int t, int r) { int n = Math.Max(1, (r - l) / Step + 1); return new Pile { H = h, Left = l, Top = t, Right = r, Col = new double[n], Shown = new int[n] }; }
    void MakeGround() { grounds.Clear(); foreach (var a in Desk.Areas) { var p = NewPile(IntPtr.Zero, a.Left, a.Bottom, a.Right); p.Free.Add(new Point(a.Left, a.Right)); grounds.Add(p); } }
    Pile GroundAt(double x) { foreach (var p in grounds) if (x >= p.Left && x < p.Right) return p; return x < grounds[0].Left ? grounds[0] : grounds[grounds.Count - 1]; }
    void Reset(Flake f) { f.X = wa.Left + rnd.Next(wa.Width); f.Y = Desk.At(f.X).Top - 4 * u; f.Size = rnd.Next(4) == 0 ? 2 : 1; f.V = (26 + rnd.Next(30)) * u * (f.Size == 2 ? 1.2 : 0.85); f.Sway = rnd.Next(4, 14) * u; f.Phase = rnd.NextDouble() * 6.3; }

    // wyspa śniegu znika pod łapkami
    public void Dent(double x, int half) { var ground = GroundAt(x); int a = (int)(x - half - ground.Left) / Step, b = (int)(x + half - ground.Left) / Step; for (int i = Math.Max(0, a); i <= b && i < ground.Col.Length; i++) ground.Col[i] = Math.Min(ground.Col[i], (i & 3) < 2 ? 0 : 1); }
    public bool Near(double x, double y, double r) { foreach (var f in flakes) if (Math.Abs(f.X - x) < r && Math.Abs(f.Y - y) < r) return true; return false; }
    public bool Catch(double x, double y, double r) { foreach (var f in flakes) if (Math.Abs(f.X - x) < r && Math.Abs(f.Y - y) < r) { Reset(f); return true; } return false; }
    public int Settled { get { double s = 0; foreach (var p in piles.Values) foreach (var c in p.Col) s += c; return (int)s; } } public int OnGround { get { double s = 0; foreach (var p in grounds) foreach (var c in p.Col) s += c; return (int)s; } }

    public void Advance(double dt, Func<List<Ledge>> look)
    {
        if (!Visible) return; time += dt; var now = Desk.Bounds; if (now != wa) { wa = now; Bounds = wa; piles.Clear(); MakeGround(); foreach (var f in flakes) Reset(f); Invalidate(); return; }
        using (var gr0 = CreateGraphics())
        {
            var g = ink; g.Dx = -wa.Left; g.Dy = -wa.Top; g.G = gr0;
            foreach (var f in flakes) if (!f.Drawn.IsEmpty) { Restore(g, f.Drawn); f.Drawn = Rectangle.Empty; }
            g.Flush();
            if ((lookT -= dt) <= 0) { lookT = 0.3; Refresh(g, look()); }
            foreach (var p in piles.Values) FollowWindow(g, p); g.Flush();
            foreach (var f in flakes)
            {
                double y0 = f.Y; f.Y += f.V * dt; double x = f.X + Math.Sin(time * 1.1 + f.Phase) * f.Sway;
                bool landed = false; foreach (var p in piles.Values) if (y0 <= p.Top && f.Y >= p.Top - 2 && Settle(p, x)) { landed = true; break; }
                var gr = GroundAt(x); if (!landed && f.Y >= gr.Top - 2) { Settle(gr, x); landed = true; }
                if (landed) Reset(f);
            }
            foreach (var p in piles.Values) DrawPile(g, p, false); foreach (var p in grounds) DrawPile(g, p, false);
            foreach (var f in flakes)
            {
                int s = f.Size * u, x = (int)(f.X + Math.Sin(time * 1.1 + f.Phase) * f.Sway); f.Drawn = new Rectangle(x / u * u, (int)f.Y / u * u, s, s); g.FillRectangle(f.Size == 2 ? White : Blue, f.Drawn);
            }
            g.Flush(); g.G = null;
        }
    }
    bool Settle(Pile p, double x)
    {
        bool ok = false; foreach (var q in p.Free) if (x >= q.X && x < q.Y) ok = true; if (!ok) return false;
        int i = (int)(x - p.Left) / Step; if (i < 0 || i >= p.Col.Length) return false; double max = p.H == IntPtr.Zero ? 5 : 4;
        for (int k = 0; k < 3; k++) { if (i > 0 && p.Col[i - 1] < p.Col[i]) i--; else if (i + 1 < p.Col.Length && p.Col[i + 1] < p.Col[i]) i++; } // osypuje się w dołki
        for (int k = -1; k <= 1; k++) if (i + k >= 0 && i + k < p.Col.Length) p.Col[i + k] = Math.Min(max, p.Col[i + k] + (k == 0 ? 0.8 : 0.4));
        return true;
    }
    // okna mogły się pojawić, zniknąć albo zasłonić
    void Refresh(Ink g, List<Ledge> found)
    {
        var seen = new Dictionary<IntPtr, List<Ledge>>(); foreach (var l in found) { if (!seen.ContainsKey(l.H)) seen[l.H] = new List<Ledge>(); seen[l.H].Add(l); }
        foreach (var h in new List<IntPtr>(piles.Keys)) if (!seen.ContainsKey(h)) { Wipe(g, piles[h]); piles.Remove(h); }
        foreach (var k in seen)
        {
            Ledges.RECT r; if (!Ledges.Where(k.Key, out r)) continue; Pile p; if (!piles.TryGetValue(k.Key, out p)) piles[k.Key] = p = NewPile(k.Key, r.L, r.T, r.R);
            var free = new List<Point>(); foreach (var l in k.Value) free.Add(new Point((int)l.L, (int)l.R));
            bool same = free.Count == p.Free.Count; for (int i = 0; same && i < free.Count; i++) same = free[i] == p.Free[i];
            if (!same) { Wipe(g, p); p.Free = free; }
        }
    }
    void FollowWindow(Ink g, Pile p)
    {
        Ledges.RECT r; bool there = Ledges.Where(p.H, out r); if (there && r.L == p.Left && r.T == p.Top && r.R == p.Right) return;
        Wipe(g, p); if (!there) { p.Free.Clear(); Array.Clear(p.Col, 0, p.Col.Length); return; }
        int dx = r.L - p.Left, dy = r.T - p.Top; bool size = r.R - r.L != p.Right - p.Left;
        for (int i = 0; i < p.Free.Count; i++) p.Free[i] = new Point(p.Free[i].X + dx, p.Free[i].Y + dx);
        if (size) { var n = NewPile(p.H, r.L, r.T, r.R); Array.Copy(p.Col, n.Col, Math.Min(n.Col.Length, p.Col.Length)); p.Col = n.Col; p.Shown = n.Shown; }
        if (Math.Abs(dx) + Math.Abs(dy) > 40 * u) for (int i = 0; i < p.Col.Length; i++) p.Col[i] *= 0.3; // szarpnięcie strząsa śnieg
        p.Left = r.L; p.Top = r.T; p.Right = r.R; lookT = Math.Min(lookT, 0.05);
    }
    const int High = 6;
    void Wipe(Ink g, Pile p) { g.FillRectangle(KeyBrush, p.Left - Step, p.Top - High * u, p.Right - p.Left + 3 * Step, High * u); Array.Clear(p.Shown, 0, p.Shown.Length); }
    void DrawPile(Ink g, Pile p, bool all) { for (int i = 0; i < p.Col.Length; i++) if (all || p.Shown[i] != (int)p.Col[i]) DrawColumn(g, p, i); }
    void DrawColumn(Ink g, Pile p, int i)
    {
        int x = p.Left + i * Step, h = (int)p.Col[i]; bool ok = false; foreach (var q in p.Free) if (x >= q.X && x + Step <= q.Y + Step / 2) ok = true;
        g.FillRectangle(KeyBrush, x, p.Top - High * u, Step, High * u); p.Shown[i] = h; if (!ok || h == 0) return;
        g.FillRectangle(White, x, p.Top - h * u, Step, h * u); if (h > 1) g.FillRectangle(Blue, x, p.Top - u, Step, u);
    }
    // ściera płatek i oddaje zaspę, która była pod nim
    void Restore(Ink g, Rectangle r)
    {
        g.FillRectangle(KeyBrush, r); foreach (var p in piles.Values) Mend(g, p, r); foreach (var p in grounds) Mend(g, p, r);
    }
    void Mend(Ink g, Pile p, Rectangle r)
    { if (r.Bottom <= p.Top - High * u || r.Top >= p.Top) return; for (int i = Math.Max(0, (r.Left - p.Left) / Step); i <= (r.Right - p.Left) / Step && i < p.Col.Length; i++) if (r.Right > p.Left) DrawColumn(g, p, i); }
    protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.FillRectangle(KeyBrush, e.ClipRectangle); }
protected override void OnPaint(PaintEventArgs e) { var g = new Ink { G = e.Graphics, Dx = -wa.Left, Dy = -wa.Top }; foreach (var p in piles.Values) DrawPile(g, p, true); foreach (var p in grounds) DrawPile(g, p, true); g.Flush(); }
}

partial class PetForm
{
    SnowWindow snow;
    bool Snowing { get { return snow != null && snow.Visible; } }
    void ToggleSnow() { if (SnowOn) { P.Snow = false; skyOff = true; } else P.Snow = true; ShowSnow(); if (P.Snow && !P.Sleeping) Say("Śnieg! Śnieg!", 3); }
    void ShowSnow()
    {
        bool on = SnowOn && !Away; if (on && snow == null) snow = new SnowWindow(dpi);
        if (snow != null && snow.Visible != on) { snow.Visible = on; if (on) W.Raise(snow); }
        if (!SnowOn && snow != null) { snow.Close(); snow.Dispose(); snow = null; }
    }
    double snowT;
    void SnowTick(double dt)
    {
        if (!Snowing) return; if ((snowT += dt) < 0.03) return; double d = snowT; snowT = 0;
        snow.Advance(d, () => Ledges.Find(Desk.Areas, 8 * S, 20 * S, 12 * S));
        if (ledge == null && hop == null && y > -2 && mode != "drag") snow.Dent(x, 16 * S); if (cat != null && cat.OnFloor) snow.Dent(cat.X, 13 * S);
        if (mode == "flakes" && snow.Catch(x + (left ? -1 : 1) * 12 * S, Work.Bottom + y - 62 * S, 13 * S)) { caught++; Burst("heart", 1); }
    }
    int caught;
    void BehaveFlakes()
    {
        if (modeT <= modeLen) return;
        P.Add(0, 6, -1, 0); Say(caught > 0 ? "Mam! Zimne w nosek!" : "Uciekły…", 2.5); Mode("idle", Pause());
    }
}
