// Wszystkie monitory jako jeden świat: stoją obok siebie, a każdy może mieć podłogę na innej wysokości
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

static class Desk
{
    public static bool One;                       // tylko główny monitor
    public static List<Rectangle> Force;          // tylko testy; pierwszy = główny
    static List<Rectangle> areas; static Rectangle main;

    // nakładka przez kilka ekranów zakrywa cały główny; bez tego znacznika Windows bierze ją za grę na pełnym ekranie
    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern bool SetProp(IntPtr h, String name, IntPtr v);
    public static void NotFullscreen(IntPtr h) { SetProp(h, "NonRudeHWND", new IntPtr(1)); }

    public static void Refresh()
    {
        if (Force != null) { main = Force[0]; areas = One ? new List<Rectangle> { main } : Row(Force); return; }
        main = Screen.PrimaryScreen.WorkingArea; var l = new List<Rectangle> { main };
        if (!One) foreach (var s in Screen.AllScreens) if (!s.Primary) l.Add(s.WorkingArea); areas = Row(l);
    }
    // monitory obok siebie, od lewej; ekran stojący nad albo pod innym odpada, bo nie ma do niego przejścia
    public static List<Rectangle> Row(List<Rectangle> l)
    {
        var r = new List<Rectangle>(); foreach (var a in l) if (!r.Exists(b => Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left) > Math.Min(a.Width, b.Width) / 5)) r.Add(a);
        return r.OrderBy(a => a.Left).ToList();
    }
    public static List<Rectangle> Areas { get { if (areas == null) Refresh(); return areas; } }
    public static Rectangle Main { get { if (areas == null) Refresh(); return main; } }
    // monitor, na którym leży x, a za krawędzią najbliższy
    public static Rectangle At(double x)
    {
        var l = Areas; Rectangle best = l[0]; double d = 1e18;
        foreach (var a in l) { double q = x < a.Left ? a.Left - x : x >= a.Right ? x - a.Right + 1 : 0; if (q < d) { d = q; best = a; } } return best;
    }
    public static int Floor(double x) { return At(x).Bottom; }
    public static int Left { get { return Areas[0].Left; } }
    public static int Right { get { return Areas.Max(a => a.Right); } }
    public static Rectangle Bounds { get { var r = Areas[0]; foreach (var a in Areas) r = Rectangle.Union(r, a); return r; } }
    // cała szerokość świata, ale góra i podłoga z monitora, na którym jest x
    public static Rectangle World(double x) { var a = At(x); return Rectangle.FromLTRB(Left, a.Top, Right, a.Bottom); }
    // coś szerokiego na 2*half stoi w całości na jednym monitorze
    public static double Inside(double x, double half) { var a = At(x); return a.Width < 2 * half ? a.Left + a.Width / 2.0 : Math.Max(a.Left + half, Math.Min(a.Right - half, x)); }
}

// przejście między podłogami na różnej wysokości: krótki skok tylko na obrazku, logika dalej idzie po ziemi
class Stepper
{
    double floor = double.NaN, lastX, off, t, len;
    public bool Active { get { return len > 0; } }
    public double Phase { get { return len > 0 ? t / len : 1; } }
    public void Reset() { floor = double.NaN; len = 0; }
    // przesunięcie rysunku w pikselach (minus = wyżej)
    public double Update(double x, bool walks, double dt, int s)
    {
        double now = Desk.Floor(x); if (!walks) { Reset(); return 0; }
        if (!double.IsNaN(floor) && now != floor && Math.Abs(x - lastX) < 90 * s) { off = Offset(s) + floor - now; t = 0; len = 0.32 + Math.Abs(off) / (900.0 * s); }
        floor = now; lastX = x; if (len > 0 && (t += dt) >= len) len = 0; return Offset(s);
    }
    double Offset(int s) { if (len <= 0) return 0; double q = Math.Min(1, t / len), e = off > 0 ? 1 - (1 - q) * (1 - q) : q * q; return off * (1 - e) - Math.Sin(q * Math.PI) * 18 * s; }
}
