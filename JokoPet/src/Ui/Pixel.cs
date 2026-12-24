// Rysowanie w stylu pixel-art
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

class Particle { public String Kind; public double X, Y, Vx, Vy, Life, Max; }

// rysowanie w stylu pixel-art: wszystko powstaje w małej skali i jest powiększane bez wygładzania
static class Px
{
    public static readonly Color Ink = Color.FromArgb(78, 42, 54), Cream = Color.FromArgb(255, 246, 230), Tan = Color.FromArgb(247, 214, 178), Pink = Color.FromArgb(238, 120, 138);
    public static readonly Font F = new Font("Tahoma", 11, GraphicsUnit.Pixel), FB = new Font("Tahoma", 11, FontStyle.Bold, GraphicsUnit.Pixel);
    static readonly Dictionary<String, String[]> Art = new Dictionary<String, String[]>
    {
        { "heart", new[] { ".##.##.", "#oo#oo#", "#owooo#", "#ooooo#", ".#ooo#.", "..#o#..", "...#..." } },
        { "bubble", new[] { ".www.", "w...w", "w.w.w", "w...w", ".www." } },
        { "ball", new[] { "..###..", ".#yyy#.", "#ywyyy#", "#yyyyy#", "#yyyyk#", ".#ykk#.", "..###.." } },
        { "bone", new[] { ".##.....##.", "#ww#####ww#", "#wwwwwwwww#", "#ww#####ww#", ".##.....##." } },
        { "dirt", new[] { ".##.", "#kk#", ".##." } },
        { "z", new[] { "#######", "#wwwww#", "####w##", "..#w#..", "##w####", "#wwwww#", "#######" } },
    };
    static readonly Dictionary<String, Bitmap> cache = new Dictionary<String, Bitmap>();
    public static void Put(String n, Bitmap b) { cache[n] = b; }
    static Px() { var c = new[] { Color.FromArgb(255, 120, 150), Color.FromArgb(255, 209, 84), Color.FromArgb(120, 200, 255), Color.FromArgb(150, 230, 140) }; for (int i = 0; i < 4; i++) { var b = new Bitmap(2, 2); for (int k = 0; k < 4; k++) b.SetPixel(k % 2, k / 2, c[i]); Put("bit" + (i + 1), b); } }
    public static Bitmap Get(String n)
    {
        Bitmap b; if (cache.TryGetValue(n, out b)) return b;
        var a = Art[n]; b = new Bitmap(a[0].Length, a.Length, PixelFormat.Format32bppPArgb);
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++)
            { char c = a[y][x]; if (c != '.') b.SetPixel(x, y, c == '#' ? Ink : c == 'o' ? Pink : c == 'y' ? Color.FromArgb(255, 220, 70) : c == 'k' ? Color.FromArgb(196, 130, 52) : Color.White); }
        return cache[n] = b;
    }
    public static void Sharp(Graphics g) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.SmoothingMode = SmoothingMode.None; g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit; }
    public static void Fill(Graphics g, Color c, int x, int y, int w, int h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }
    // ramka ze ściętymi rogami
    public static void Box(Graphics g, Color line, Color fill, int x, int y, int w, int h)
    { Fill(g, line, x + 1, y, w - 2, h); Fill(g, line, x, y + 1, w, h - 2); Fill(g, fill, x + 1, y + 1, w - 2, h - 2); }
    public static void Text(Graphics g, String s, Font f, Color c, int x, int y, int align)
    {
        var sf = StringFormat.GenericTypographic; int w = (int)Math.Ceiling(g.MeasureString(s, f, 999, sf).Width);
        using (var b = new SolidBrush(c)) g.DrawString(s, f, b, align == 0 ? x : align == 1 ? x - w / 2 : x - w, y, sf);
    }
}
