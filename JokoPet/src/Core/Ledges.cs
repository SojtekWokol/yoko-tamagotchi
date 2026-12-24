// Górne krawędzie otwartych okien. Czytamy tylko położenie okien, nigdy ich treść ani tytuły.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;

// kawałek krawędzi, którego nie zasłania inne okno
class Ledge { public IntPtr H; public int Top; public double L, R; }

static class Ledges
{
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
    [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int size);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int size);
    static readonly uint Me = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;

    static bool Shown(IntPtr h) { int c; return IsWindow(h) && IsWindowVisible(h) && !IsIconic(h) && !(DwmGetWindowAttribute(h, 14, out c, 4) == 0 && c != 0); }
    // prawdziwa ramka okna, bez niewidocznego marginesu
    static RECT Frame(IntPtr h) { RECT r; if (DwmGetWindowAttribute(h, 9, out r, 16) != 0) GetWindowRect(h, out r); return r; }
    // położenie jednego okna; false, gdy zamknięte, zminimalizowane albo na cały ekran
    public static bool Where(IntPtr h, out RECT r) { r = new RECT(); if (!Shown(h) || IsZoomed(h)) return false; r = Frame(h); return true; }

    // was = obszary robocze monitorów, room = ile miejsca musi być nad krawędzią, low = ile nad ziemią, width = najkrótszy kawałek
    public static List<Ledge> Find(List<Rectangle> was, double room, double low, double width)
    {
        var res = new List<Ledge>(); var above = new List<RECT>();
        EnumWindows((h, l) =>
        {
            const int Skip = 0x80 | 0x20 | 0x08000000; // paski narzędzi, nakładki przepuszczające mysz, okna bez fokusu
            uint pid; GetWindowThreadProcessId(h, out pid);
            if (pid == Me || !Shown(h) || (GetWindowLong(h, -20) & Skip) != 0 || GetWindowTextLength(h) == 0) return true;
            var c = new StringBuilder(40); GetClassName(h, c, 40); var n = c.ToString(); if (n == "Progman" || n == "WorkerW" || n == "Shell_TrayWnd") return true;
            var r = Frame(h); if (r.R - r.L < 60 || r.B - r.T < 40) return true;
            if (!IsZoomed(h)) foreach (var wa in was) if (r.T >= wa.Top + room && r.T <= wa.Bottom - low)
                foreach (var q in Free(r.T, Math.Max(r.L, wa.Left), Math.Min(r.R, wa.Right), above)) if (q.Y - q.X >= width) res.Add(new Ledge { H = h, Top = r.T, L = q.X, R = q.Y });
            above.Add(r); return true;
        }, IntPtr.Zero);
        return res;
    }

    // odcinek [l, r] na wysokości top minus okna leżące wyżej; Point = (początek, koniec)
    public static List<Point> Free(int top, int l, int r, List<RECT> above)
    {
        var res = new List<Point>(); if (r > l) res.Add(new Point(l, r));
        foreach (var a in above)
        {
            if (a.T > top || a.B <= top) continue; var next = new List<Point>();
            foreach (var q in res) { if (a.R <= q.X || a.L >= q.Y) { next.Add(q); continue; } if (a.L > q.X) next.Add(new Point(q.X, a.L)); if (a.R < q.Y) next.Add(new Point(a.R, q.Y)); }
            res = next;
        }
        return res;
    }
}
