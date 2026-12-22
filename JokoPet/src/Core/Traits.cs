// Charakter Yoko i pora dnia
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

static class DayTime
{
    public static int Force = -1; // tylko do testów
    public static int Hour { get { return Force >= 0 ? Force : DateTime.Now.Hour; } }
    public static bool Night { get { return Hour >= 22 || Hour < 6; } }
    public static bool Evening { get { return Hour >= 19 && Hour < 22; } }
    public static bool Morning { get { return Hour >= 6 && Hour < 11; } }
}

// Cechy 0-100. Startują blisko charakteru Yoko, z małą losową różnicą, i powoli zmieniają się od wspólnych zabaw.
class Traits
{
    public double Stubborn, Lazy, Greedy, Curious, Social;
    static readonly String[] Ids = { "stubborn", "lazy", "greedy", "curious", "social" };
    static readonly String[] Names = { "uparta", "leniwa", "łakoma", "ciekawska", "towarzyska" };
    static readonly double[] Start = { 65, 58, 76, 55, 52 };

    public Traits() { var r = new Random(); for (int i = 0; i < 5; i++) this[i] = Start[i] + r.Next(-10, 11); }

    public double this[int i]
    {
        get { return i == 0 ? Stubborn : i == 1 ? Lazy : i == 2 ? Greedy : i == 3 ? Curious : Social; }
        set { value = C(value); if (i == 0) Stubborn = value; else if (i == 1) Lazy = value; else if (i == 2) Greedy = value; else if (i == 3) Curious = value; else Social = value; }
    }
    public static double C(double v) { return Math.Max(0, Math.Min(100, v)); }
    public void Set(String id, double v) { int i = Array.IndexOf(Ids, id); if (i >= 0) this[i] = v; }
    public void Load(Func<String, double, double> n) { for (int i = 0; i < 5; i++) this[i] = n(Ids[i], this[i]); }
    public String Save() { var s = ""; for (int i = 0; i < 5; i++) s += Ids[i] + "=" + this[i].ToString("0.##", CultureInfo.InvariantCulture) + "\r\n"; return s; }

    // dwie najsilniejsze cechy
    public String Describe()
    {
        int a = 0, b = -1;
        for (int i = 1; i < 5; i++) if (this[i] > this[a]) a = i;
        for (int i = 0; i < 5; i++) if (i != a && (b < 0 || this[i] > this[b])) b = i;
        return Names[a] + " i " + Names[b];
    }
}
