// Skrzynka na zabawki: wrzuca się do niej zabawki, wyciąga je myszką albo robi to sama Yoko
using System;
using System.Collections.Generic;
using System.Drawing;

partial class PetForm
{
    BoxWindow box; const int BoxReach = 22; // odległość Yoko od środka skrzynki, taka jak na rysunku

    void MakeBox(Dictionary<String, double> pos)
    {
        var wa = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
        box = new BoxWindow(src["toy_box"], src["lcd_toy_box"], dpi) { Lift = LiftAt };
        foreach (var id in P.Boxed.Split(',')) { var w = Win(id); if (w != null && Owned(id)) { w.Boxed = true; box.Inside.Add(w); } }
        box.Put(wa.Left + wa.Width * (pos.ContainsKey("box") ? pos["box"] : FreeSpot(30)), 0);
        box.Settled = delegate { KeepPositions(); };
        box.Clicked = delegate
        {
            var w = box.Under(System.Windows.Forms.Cursor.Position.X); if (w == null) { Say("Pusta! Wrzuć coś!", 2.5); return; }
            double k = rnd.Next(2) * 2 - 1; TakeOut(w); w.Put(box.X, -box.Rim * S); w.Vx = k * (150 + rnd.Next(120)) * dpi; w.Vy = -620 * dpi; w.Kick(); ShowToys(); // wyskakuje obok
        };
        box.Pulled = w => { TakeOut(w); ShowToys(); };
    }

    // najdalej od legowiska, zabawek i reszty rzeczy; half = połowa szerokości w pikselach rysunku
    double FreeSpot(int half)
    {
        var wa = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea; double spot = 0.13, room = -1e9;
        for (double c = 0.08; c < 0.9; c += 0.02)
        {
            double at = wa.Left + wa.Width * c, near = Math.Abs(bed.X - at) - 56 * S;
            foreach (var w in toys) if (Owned(w.Id) && !w.Boxed) near = Math.Min(near, Math.Abs(w.X - at) - 20 * S);
            if (tree != null) near = Math.Min(near, Math.Min(Math.Abs(tree.X - at) - 36 * S, Math.Abs(present.X - at) - 12 * S));
            near -= half * S; if (near > room + 1) { room = near; spot = c; }
        }
        return spot;
    }

    void TakeOut(ToyWindow w) { if (!w.Boxed) return; w.Boxed = false; box.Inside.Remove(w); w.Put(box.X, -box.Rim * S); KeepBox(); }
    void PutIn(ToyWindow w)
    {
        w.Boxed = true; w.Vx = w.Vy = 0; box.Inside.Remove(w); box.Inside.Add(w); KeepBox(); ShowToys();
        if (!Away && !P.Sleeping && mode == "idle" && rnd.Next(3) == 0) Say("Hop do skrzynki!", 2);
    }
    void KeepBox() { var l = new List<String>(); foreach (var w in box.Inside) l.Add(w.Id); P.Boxed = String.Join(",", l); }

    // co krok: zabawka spadająca z góry na otwór wpada do środka
    void CatchToys()
    {
        if (!box.Visible || box.Dragged || !box.OnFloor) return;
        double w2 = box.ImgWidth * S * 0.46, top = -box.Rim * S;
        foreach (var w in toys)
            if (w.Visible && !w.Held && !w.Boxed && !w.Dragged && w.Vy > 0 && w.Y < -3 * S && w.Y > top - 14 * S && Math.Abs(w.X - box.X) < w2) { PutIn(w); break; }
    }

    // sprzątanie: wszystko, co leży luzem, wskakuje do skrzynki
    void Tidy()
    {
        if (P.ToysAway) P.ToysAway = false;
        if (mode == "fetch" || mode == "play" || mode == "carry" || mode == "ask") { plan = ""; Mode("idle", 3); }
        int n = 0; foreach (var w in toys) if (Owned(w.Id) && !w.Held && !w.Boxed && !w.Dragged) { n++; PutIn(w); }
        ShowToys(); if (!P.Sleeping) Say(n > 0 ? "Porządek!" : "Już posprzątane!", 2.5);
    }

    // Yoko szuka zabawki w skrzynce
    void BehaveRummage(double dt)
    {
        if (want == null || !want.Boxed) { Mode("idle", 2); return; }
        if (modeT <= modeLen) return;
        TakeOut(want);
        if (plan != "play") { Got(); ShowToys(); return; }
        // z zabawką w pyszczku odchodzi kawałek, żeby nie bawić się na skrzynce
        double go = Clamp(x + (left ? 1 : -1) * 55 * S); if (Math.Abs(go - x) < 30 * S) go = Clamp(x - (left ? 1 : -1) * 100 * S);
        plan = "playnow"; bringBack = false; Hold(toy); target = go; Mode("carry", 1e9); ShowToys();
    }
    int RummageFrame() { return modeT < .45 ? 0 : modeT < .9 ? 1 : modeT > modeLen - .5 ? 5 : Loop(modeT, 2, .2, 3, .16, 2, .16, 4, .2, 3, .16); }
}

// okienko skrzynki: w otworze widać zabawki, które są w środku
class BoxWindow : ToyWindow
{
    public const int Pad = 16;                                  // miejsce nad skrzynką na wystające zabawki
    public readonly List<ToyWindow> Inside = new List<ToyWindow>();
    public Action<ToyWindow> Pulled;
    readonly int rim;                                           // wiersz rysunku, od którego zaczyna się przednia ścianka
    public BoxWindow(Bitmap a, Bitmap b, float d) : base("box", Padded(a), Padded(b), d) { rim = Pad + FrontRow; }
    public const int FrontRow = 7, Wall = 5;
    static Bitmap Padded(Bitmap b) { var o = new Bitmap(b.Width, b.Height + Pad); using (var g = Graphics.FromImage(o)) { Px.Sharp(g); g.DrawImage(b, new Rectangle(0, Pad, b.Width, b.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel); } return o; }
    public int Rim { get { return Img.Height - Pad; } }         // wysokość otworu nad ziemią

    int SlotX(int i) { int n = Math.Max(1, Inside.Count), w = Img.Width - 2 * Wall; return Wall + w * (2 * i + 1) / (2 * n); }
    public ToyWindow Under(int screenX)
    {
        ToyWindow best = null; double d = 1e9; double px = (screenX - X) / ScaleNow + Img.Width / 2.0;
        for (int i = 0; i < Inside.Count; i++) if (Math.Abs(SlotX(i) - px) < d) { d = Math.Abs(SlotX(i) - px); best = Inside[i]; }
        return best;
    }
    protected override long Extra() { long h = 0; foreach (var w in Inside) h = h * 31 + w.Id.GetHashCode(); return h; }
    protected override void DrawFace(Graphics g, int s, bool retro)
    {
        base.DrawFace(g, s, retro);
        var im = retro ? Lcd : Img; g.SetClip(new Rectangle(Wall * s, 0, (Img.Width - 2 * Wall) * s, (rim + 1) * s));
        for (int i = 0; i < Inside.Count; i++)
        {
            var t = Inside[i].Face(retro); int y = rim + 5 - Math.Min(t.Height, Pad + 4) + i % 2 * 2;
            g.DrawImage(t, new Rectangle((SlotX(i) - t.Width / 2) * s, y * s, t.Width * s, t.Height * s), 0, 0, t.Width, t.Height, GraphicsUnit.Pixel);
        }
        g.ResetClip();
        g.DrawImage(im, new Rectangle(0, rim * s, im.Width * s, (im.Height - rim) * s), 0, rim, im.Width, im.Height - rim, GraphicsUnit.Pixel);
    }
    public void TestPull() { var c = new Point((int)X - 15, System.Windows.Forms.Screen.PrimaryScreen.WorkingArea.Bottom - Img.Height * ScaleNow + 4); var w = GrabAt(c, 4); if (w == null) return; w.BeginPull(); w.Follow(new Point(c.X - 200, c.Y - 150)); w.Release(); }
    // chwyt za wystającą zabawkę wyciąga ją, chwyt za ściankę przesuwa skrzynkę
    protected override ToyWindow GrabAt(Point c, int localY)
    {
        if (Inside.Count == 0 || localY >= rim * ScaleNow) return null;
        var w = Under(c.X); if (Pulled != null) Pulled(w); return w;
    }
}
