// Natywne funkcje Windows i płótno okna z przezroczystością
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

static class W
{
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }
    [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int W, H; public SIZE(int w, int h) { W = w; H = h; } }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte Op, Flags, Alpha, Format; }
    [StructLayout(LayoutKind.Sequential)]
    public struct BITMAPINFO { public int Size, Width, Height; public short Planes, BitCount; public int Compression, SizeImage, XPels, YPels, ClrUsed, ClrImportant, Colors; }
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dcDst, ref POINT dst, ref SIZE sz, IntPtr dcSrc, ref POINT src, int key, ref BLENDFUNCTION bl, int flags);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
    [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFO bi, uint usage, out IntPtr bits, IntPtr sec, uint off);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int ht, uint flags);
    // na wierzch, bez zabierania fokusu
    public static void Raise(System.Windows.Forms.Form f) { if (f.Visible) SetWindowPos(f.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); }
    [DllImport("shell32.dll")] public static extern int SHQueryUserNotificationState(out int state);
}

// płótno okna z przezroczystością
class Canvas : IDisposable
{
    public readonly int Wd, Ht; public readonly Graphics G;
    readonly IntPtr dc, bmp, old; readonly Bitmap img;
    public Canvas(int w, int h)
    {
        Wd = w; Ht = h;
        var bi = new W.BITMAPINFO { Size = 40, Width = w, Height = -h, Planes = 1, BitCount = 32 };
        IntPtr bits;
        dc = W.CreateCompatibleDC(IntPtr.Zero);
        bmp = W.CreateDIBSection(dc, ref bi, 0, out bits, IntPtr.Zero, 0);
        old = W.SelectObject(dc, bmp);
        img = new Bitmap(w, h, w * 4, PixelFormat.Format32bppPArgb, bits);
        G = Graphics.FromImage(img);
        G.SmoothingMode = SmoothingMode.AntiAlias;
        G.InterpolationMode = InterpolationMode.HighQualityBilinear;
        G.PixelOffsetMode = PixelOffsetMode.HighQuality;
        G.TextRenderingHint = TextRenderingHint.AntiAlias;
    }
    public void Push(IntPtr hwnd, int x, int y)
    {
        G.Flush(FlushIntention.Sync);
        var dst = new W.POINT(x, y); var src = new W.POINT(0, 0); var sz = new W.SIZE(Wd, Ht);
        var bl = new W.BLENDFUNCTION { Alpha = 255, Format = 1 };
        W.UpdateLayeredWindow(hwnd, IntPtr.Zero, ref dst, ref sz, dc, ref src, 0, ref bl, 2);
    }
    public void Dispose() { G.Dispose(); img.Dispose(); W.SelectObject(dc, old); W.DeleteObject(bmp); W.DeleteDC(dc); }
}
