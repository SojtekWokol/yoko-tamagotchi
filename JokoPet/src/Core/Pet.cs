// Potrzeby, poziomy i zapis stanu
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

// potrzeby pieska + zapis
class Pet
{
    public double Hunger = 75, Fun = 75, Energy = 85, Clean = 90, Xp = 0;
    public bool Sleeping, Lcd, ToysAway, Deer, NoWindows, Mute, Snow, NoFriend; // Deer = reniferek z prezentu już rozpakowany
    public int XmasMode;                       // 0 = według kalendarza, 1 = zawsze, 2 = nigdy
    public int SeekBest, YearSeen;   // rekord w chowanego (sekundy) i rok, w którym były fajerwerki
    public bool Rain, NoCare, NoPranks, NoShelf, OneScreen; public int SeasonMode, CareMin = 60, HomeSeen; // SeasonMode: 0 = według kalendarza, 1-4 = wiosna…zima
    public String City = "", Home = ""; public double Lat, Lon;                                 // miasto do pogody i dzień zamieszkania (rrrr-MM-dd), oba puste, dopóki ktoś ich nie poda
    public readonly Dictionary<String, int> Finds = new Dictionary<String, int>();              // skarb -> ile sztuk
    public int Count(String id) { int v; return Finds.TryGetValue(id, out v) ? v : 0; }
    public String Wear = "";   // dodatek: bow, bowblue, flowers, bowgold albo nic
    public readonly Dictionary<String, int> Tricks = new Dictionary<String, int> { { "sit", 3 } }; // sztuczka -> zaliczone lekcje
    public String Boxed = "";  // co leży w skrzynce, po przecinku
    public String ToyPos = ""; // gdzie leżą zabawki: "klapek:0.62,…" (ułamek szerokości ekranu)
    public readonly Traits T = new Traits();
    public readonly Bond B = new Bond();
    public double AwayHours; // jak długo program był wyłączony
    public DateTime Born = DateTime.UtcNow, Saved = DateTime.UtcNow;
    readonly String file;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public Pet(String f) { file = f; Load(); }

    public int Level { get { return 1 + (int)Math.Sqrt(Xp / 40); } }
    public double LevelProgress { get { double a = 40.0 * (Level - 1) * (Level - 1), b = 40.0 * Level * Level; return (Xp - a) / (b - a); } }
    public String Stage { get { int l = Level; return l < 3 ? "Szczeniak" : l < 6 ? "Podrostek" : l < 10 ? "Yoko" : "Legenda"; } }
    public int Days { get { return Math.Max(1, (int)(DateTime.UtcNow - Born).TotalDays + 1); } }

    static double C(double v) { return Math.Max(0, Math.Min(100, v)); }

    public void Advance(double h)
    {
        // łakoma szybciej głodnieje, w nocy energia ucieka prędzej
        double g = 0.85 + T.Greedy / 333, n = DayTime.Night ? 1.7 : 1;
        if (Sleeping) { Energy = C(Energy + 150 * h); Hunger = C(Hunger - 6 * g * h); Clean = C(Clean - 2 * h); }
        else { Energy = C(Energy - 8 * n * h); Hunger = C(Hunger - 12 * g * h); Fun = C(Fun - 14 * h); Clean = C(Clean - 4 * h); }
    }

    public void Add(double hunger, double fun, double energy, double clean)
    { Hunger = C(Hunger + hunger); Fun = C(Fun + fun); Energy = C(Energy + energy); Clean = C(Clean + clean); }

    void Load()
    {
        try
        {
            if (!File.Exists(file)) return;
            var d = new Dictionary<String, String>();
            foreach (var l in File.ReadAllLines(file)) { int i = l.IndexOf('='); if (i > 0) d[l.Substring(0, i)] = l.Substring(i + 1); }
            Func<String, double, double> n = (k, def) => { double v; return d.ContainsKey(k) && double.TryParse(d[k], NumberStyles.Float, Inv, out v) ? v : def; };
            Hunger = C(n("hunger", Hunger)); Fun = C(n("fun", Fun)); Energy = C(n("energy", Energy)); Clean = C(n("clean", Clean)); Xp = Math.Max(0, n("xp", 0));
            Sleeping = n("sleeping", 0) > 0; Lcd = n("lcd", 0) > 0; T.Load(n); B.Load(d);
            ToysAway = n("toysaway", 0) > 0; Deer = n("deer", 0) > 0; NoWindows = n("nowindows", 0) > 0; Mute = n("mute", 0) > 0; Snow = n("snow", 0) > 0; NoFriend = n("nofriend", 0) > 0; SeekBest = (int)Math.Max(0, n("seekbest", 0)); YearSeen = (int)n("yearseen", 0); if (d.ContainsKey("wear")) Wear = d["wear"];
            foreach (var k in new[] { "paw", "spin", "dead" }) Tricks[k] = (int)Math.Max(0, Math.Min(3, n("trick_" + k, 0))); XmasMode = (int)Math.Max(0, Math.Min(2, n("xmas", 0))); if (d.ContainsKey("boxed")) Boxed = d["boxed"]; if (d.ContainsKey("toypos")) ToyPos = d["toypos"];
            Rain = n("rain", 0) > 0; NoCare = n("nocare", 0) > 0; NoPranks = n("nopranks", 0) > 0; NoShelf = n("noshelf", 0) > 0; OneScreen = n("onescreen", 0) > 0; SeasonMode = (int)Math.Max(0, Math.Min(4, n("season", 0))); CareMin = (int)Math.Max(15, Math.Min(240, n("caremin", 60))); HomeSeen = (int)n("homeseen", 0);
            if (d.ContainsKey("city")) City = d["city"]; if (d.ContainsKey("home")) Home = d["home"]; Lat = n("lat", 0); Lon = n("lon", 0);
            if (d.ContainsKey("finds")) foreach (var q in d["finds"].Split(',')) { var a = q.Split(':'); int v; if (a.Length == 2 && int.TryParse(a[1], out v) && v > 0) Finds[a[0]] = v; }
            long now = DateTime.UtcNow.Ticks;
            Born = new DateTime(Math.Min(now, (long)n("born", now)), DateTimeKind.Utc);
            Saved = new DateTime(Math.Min(now, (long)n("saved", now)), DateTimeKind.Utc);
            // gdy program był wyłączony, piesek odpoczywa: potrzeby spadają wolniej i najwyżej za 10 godzin
            AwayHours = (DateTime.UtcNow - Saved).TotalHours;
            double h = Math.Min(10, (DateTime.UtcNow - Saved).TotalHours);
            Add(-6 * h, -5 * h, 20 * h, -2 * h);
            if (Energy >= 99) Sleeping = false;
        }
        catch (Exception) { }
    }

    String WorldLines()
    {
        var l = new List<String>(); foreach (var k in Finds) l.Add(k.Key + ":" + k.Value);
        return String.Format(Inv, "\r\nrain={0}\r\nnocare={1}\r\nnopranks={2}\r\nnoshelf={3}\r\nonescreen={12}\r\nseason={4}\r\ncaremin={5}\r\nhomeseen={6}\r\ncity={7}\r\nhome={8}\r\nlat={9}\r\nlon={10}\r\nfinds={11}", Rain ? 1 : 0, NoCare ? 1 : 0, NoPranks ? 1 : 0, NoShelf ? 1 : 0, SeasonMode, CareMin, HomeSeen, City, Home, Lat, Lon, String.Join(",", l), OneScreen ? 1 : 0);
    }
    String TrickLines() { var s = ""; foreach (var k in Tricks) s += "\r\ntrick_" + k.Key + "=" + k.Value; return s; }
    public void Save()
    {
        try
        {
            Saved = DateTime.UtcNow;
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var s = String.Format(Inv, "hunger={0:0.###}\r\nfun={1:0.###}\r\nenergy={2:0.###}\r\nclean={3:0.###}\r\nxp={4:0.###}\r\nsleeping={5}\r\nborn={6}\r\nsaved={7}\r\nlcd={8}\r\n",
                Hunger, Fun, Energy, Clean, Xp, Sleeping ? 1 : 0, Born.Ticks, Saved.Ticks, Lcd ? 1 : 0) + "toysaway=" + (ToysAway ? 1 : 0) + "\r\ndeer=" + (Deer ? 1 : 0) + "\r\nnowindows=" + (NoWindows ? 1 : 0) + "\r\nmute=" + (Mute ? 1 : 0) + "\r\nsnow=" + (Snow ? 1 : 0) + "\r\nnofriend=" + (NoFriend ? 1 : 0) + "\r\nseekbest=" + SeekBest + "\r\nyearseen=" + YearSeen + "\r\nwear=" + Wear + TrickLines() + WorldLines() + "\r\nxmas=" + XmasMode + "\r\nboxed=" + Boxed + "\r\ntoypos=" + ToyPos + "\r\n" + T.Save() + B.Save();
            File.WriteAllText(file + ".tmp", s);
            if (File.Exists(file)) File.Replace(file + ".tmp", file, null); else File.Move(file + ".tmp", file);
        }
        catch (Exception) { }
    }
}
