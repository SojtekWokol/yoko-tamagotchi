// Spacer na smyczy za kursorem, znaleziska i półka
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

// smycz: zwisająca linka od obroży do kursora
class LeashWindow : Overlay
{
    static readonly IntPtr Red = FireWindow.Br(214, 64, 72), Dark = FireWindow.Br(84, 41, 54);
    public LeashWindow(float dpi) : base(dpi, "JokoLeash") { }
    public void Show(double x0, double y0, double x1, double y1, double length)
    {
        Resized(); double dx = x1 - x0, dy = y1 - y0, d = Math.Sqrt(dx * dx + dy * dy), sag = Math.Sqrt(Math.Max(0, length * length - d * d)) * 0.45; int n = (int)Math.Max(12, (d + sag) / U);
        for (int i = 0; i <= n; i++) { double q = (double)i / n, px = x0 + dx * q, py = Math.Min(Desk.Floor(px) - 2 * U, y0 + dy * q + 4 * sag * q * (1 - q)); Dot(Dark, px, py + U, 2, 1); Dot(Red, px, py, 2, 1); }
        Flush();
    }
}

// półka na 12 skarbów; czego jeszcze nie ma, widać jako cień
class ShelfWindow : ToyWindow
{
    public Func<String, int> Have; public Func<String, bool, Bitmap> Pic; readonly Dictionary<String, Bitmap> shade = new Dictionary<String, Bitmap>();
    public ShelfWindow(Bitmap a, Bitmap b, float d) : base("shelf", a, b, d) { }
    static Point Slot(int i) { return new Point(5 + 90 * (2 * (i % 4) + 1) / 8, 25 + 24 * (i / 4)); } // środek i dół miejsca
    public int At(Point local) { int c = (local.X / ScaleNow - 5) * 4 / 90, r = (local.Y / ScaleNow - 4) / 24; return c < 0 || c > 3 || r < 0 || r > 2 ? -1 : r * 4 + c; }
    protected override long Extra() { long h = 0; foreach (var f in PetForm.Finds) h = h * 2 + (Have(f.Id) > 0 ? 1 : 0); return h; }
    protected override void DrawFace(Graphics g, int s, bool retro)
    {
        base.DrawFace(g, s, retro);
        for (int i = 0; i < PetForm.Finds.Length; i++)
        {
            var id = PetForm.Finds[i].Id; var b = Have(id) > 0 ? Pic(id, retro) : Shade(id); var p = Slot(i);
            g.DrawImage(b, new Rectangle((p.X - b.Width / 2) * s, (p.Y - b.Height) * s, b.Width * s, b.Height * s), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel);
        }
    }
    Bitmap Shade(String id)
    {
        Bitmap o; if (shade.TryGetValue(id, out o)) return o; var b = Pic(id, false); o = new Bitmap(b.Width, b.Height);
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) if (b.GetPixel(x, y).A > 0) o.SetPixel(x, y, Color.FromArgb(92, 56, 54));
        return shade[id] = o;
    }
}

partial class PetForm
{
    public class Find { public String Id, Name; public double Odds; }
    public static readonly Find[] Finds =
    {
        new Find { Id = "stick", Name = "Patyk", Odds = 20 }, new Find { Id = "cone", Name = "Szyszka", Odds = 18 }, new Find { Id = "acorn", Name = "Żołądź", Odds = 16 }, new Find { Id = "pebble", Name = "Kamyk", Odds = 16 },
        new Find { Id = "feather", Name = "Piórko", Odds = 10 }, new Find { Id = "shell", Name = "Muszelka", Odds = 8 }, new Find { Id = "button", Name = "Guzik", Odds = 6 }, new Find { Id = "clover", Name = "Koniczynka", Odds = 3 },
        new Find { Id = "coin", Name = "Moneta", Odds = 3.5 }, new Find { Id = "key", Name = "Stary klucz", Odds = 2 }, new Find { Id = "star", Name = "Gwiazdka", Odds = 1 }, new Find { Id = "gem", Name = "Klejnot", Odds = 1 },
    };
    ShelfWindow shelf; LeashWindow leash; double walkT, walkWay, sniffAt, stillT, offerUntil; bool sniffs, runs;
    bool Leashed { get { return mode == "leash"; } }
    int FindKinds { get { int n = 0; foreach (var f in Finds) if (P.Count(f.Id) > 0) n++; return n; } }

    void LoadWorld()
    {
        var asm = Assembly.GetExecutingAssembly(); var names = new List<String> { "shelf", "cake", "butterfly" }; foreach (var f in Finds) names.Add(f.Id);
        foreach (var n in names) foreach (var pre in new[] { "toy_find_", "lcd_toy_find_" }) using (var s = asm.GetManifestResourceStream(pre + n + ".png")) using (var b = new Bitmap(s)) src[pre + n] = new Bitmap(b);
        foreach (var f in Finds) Px.Put(f.Id, src["toy_find_" + f.Id]);
        var fly = src["toy_find_butterfly"]; Px.Put("fly1", fly); var thin = new Bitmap(fly.Width, fly.Height); using (var g = Graphics.FromImage(thin)) { Px.Sharp(g); g.DrawImage(fly, new Rectangle(fly.Width / 4, 0, fly.Width / 2, fly.Height), 0, 0, fly.Width, fly.Height, GraphicsUnit.Pixel); } Px.Put("fly2", thin);
    }
    void MakeShelf(Dictionary<String, double> pos)
    {
        shelf = new ShelfWindow(src["toy_find_shelf"], src["lcd_toy_find_shelf"], dpi) { Have = P.Count, Pic = (id, r) => src[(r ? "lcd_" : "") + "toy_find_" + id] };
        shelf.Put(Home.Left + Home.Width * (pos.ContainsKey("shelf") ? pos["shelf"] : FreeSpot(50)), 0); shelf.Settled = delegate { KeepPositions(); };
        shelf.Clicked = delegate
        {
            int i = shelf.At(shelf.PointToClient(Cursor.Position)); if (i < 0) return; int n = P.Count(Finds[i].Id);
            Say(n == 0 ? "Tego jeszcze nie mam…" : Finds[i].Name + (n > 1 ? " ×" + n : "") + "! (" + FindKinds + " z " + Finds.Length + ")", 3);
        };
    }
    bool ShelfOn { get { return !P.NoShelf && !P.ToysAway && FindKinds > 0; } }
    void ToggleShelf()
    {
        if (FindKinds == 0) { Say("Półka czeka na skarby ze spaceru!", 3); return; }
        if (P.ToysAway) { P.ToysAway = false; P.NoShelf = false; } else P.NoShelf = !P.NoShelf; ShowToys();
    }
    // nowy skarb: odlatuje nad główkę i ląduje na półce
    void Treasure(String id)
    {
        if (id == null) { double sum = 0; foreach (var f in Finds) sum += f.Odds; double r = rnd.NextDouble() * sum; id = Finds[0].Id; foreach (var f in Finds) if ((r -= f.Odds) < 0) { id = f.Id; break; } }
        var q = Array.Find(Finds, f => f.Id == id); bool first = P.Count(id) == 0; P.Finds[id] = P.Count(id) + 1;
        parts.Add(new Particle { Kind = id, X = 0, Y = -Cell * 0.8, Vy = -14, Max = 2.4 }); Say(first ? "Nowy skarb: " + q.Name.ToLower() + "!" : q.Name + "! Biorę!", 3);
        if (first) { Burst("heart", 5); if (FindKinds == Finds.Length) Say("Mam już wszystkie skarby!", 5); } ShowToys(); KeepPositions(); P.Save();
    }

    Point? mouseTest; Point Mouse { get { return mouseTest ?? Cursor.Position; } } // w testach zamiast prawdziwego kursora
    void MoveMouse(int px, int py) { if (mouseTest != null) mouseTest = new Point(px, py); else SetCursorPos(px, py); }

    // ---- spacer ----
    void ToggleWalk()
    {
        if (Leashed) { EndWalk("Fajny spacer!"); return; }
        if (mode == "drag" || mode == "fall" || hop != null) return; if (Focusing) { Say("Po skupieniu!", 2.5); return; } if (Booming) { Say("Nie teraz, boję się!", 2.5); return; }
        if (P.Energy < 12) { Say("Oczka mi się kleją…", 2.5); return; }
        Calm(); if (ledge != null) HopDown(); Say("Spacer! Prowadź!", 3); Burst("heart", 4); walkT = walkWay = stillT = 0; sniffs = false; sniffAt = 5 * Cell; Mode("leash", 1e9);
    }
    // przerywa to, co robiła, przed wspólnym zajęciem
    void Calm() { P.Sleeping = false; zoom = 0; called = napAfter = greetAfter = bringBack = false; plan = ""; offerUntil = 0; }
    void EndWalk(String words)
    {
        CloseLeash(); Say(words, 3); Burst("heart", 4); P.B.Played("run");
        if (walkWay > 6 * Cell) { P.Add(-3, Math.Min(30, walkWay / Cell), -Math.Min(12, walkWay / Cell / 3), -4); Good("walk"); }
        Mode("happy", 1.32); P.Save();
    }
    void CloseLeash() { if (leash == null) return; leash.Close(); leash.Dispose(); leash = null; }
    void WalkTick() { if (leash != null && (!Leashed || Away)) { CloseLeash(); if (Leashed) Mode("idle", 3); } }
    void BehaveLeash(double dt)
    {
        walkT += dt; var c = Mouse; double neckX = x + (left ? -1 : 1) * 10 * S, neckY = Work.Bottom + y + rise - 24 * S, len = 75 * S; runs = false;
        if (sniffs)
        {
            if (modeT > 2.2) { sniffs = false; modeT = 0; sniffAt = walkWay + (4 + rnd.NextDouble() * 5) * Cell; if (rnd.NextDouble() < 0.6) Treasure(null); else Say("Tu był jakiś piesek!", 2); }
        }
        else
        {
            double d = c.X - x, far = Math.Abs(d), sp = 0;
            if (far > 45 * S) { runs = far > 3 * Cell; sp = Math.Min((runs ? 230 : 70) * S * dt, far - 44 * S); left = d < 0; double x0 = x; x = Clamp(x + Math.Sign(d) * sp); sp = Math.Abs(x - x0); walkWay += sp; }
            if (sp < 0.01) { if ((stillT += dt) > 25) { EndWalk("Wracamy? Dobra!"); return; } if (stillT > 8 && stillT - dt <= 8) Say("Idziemy? Rusz kursorem!", 4); } else stillT = 0;
            if (walkWay > sniffAt) { sniffs = true; modeT = 0; Say("Niuch, niuch…", 2); }
            if (walkT > 180) { EndWalk("Uff, wystarczy! Super było!"); return; }
        }
        if (Away) return; if (leash == null) { leash = new LeashWindow(dpi); leash.Show(); W.Raise(this); }
        double hx = Math.Max(Work.Left, Math.Min(Work.Right - 1, c.X)), hy = Math.Max(Desk.At(hx).Top, Math.Min(Desk.Floor(hx) - 1, c.Y)); leash.Show(neckX, neckY, hx, hy, len);
    }
    String LeashAnim(out int f)
    {
        if (sniffs) { f = 1 + (int)(modeT * 6) % 5; return "sniff"; }
        if (stillT > 0.15) { f = Loop(t, 0, 1.8, 1, .13, 4, .2, 0, .2, 4, .2); return "idle"; }
        f = (int)(t * (runs ? 15 : 12)) % 6; return runs ? "run" : Raining ? "umbrella" : "walk";
    }
}
