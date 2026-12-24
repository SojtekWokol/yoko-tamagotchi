// Więź i pamięć: zaufanie rośnie od wspólnych chwil i nigdy nie spada, nieobecność nic nie kosztuje
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

class Bond
{
    public const double DailyCap = 12;
    public static readonly int[] Steps = { 0, 20, 40, 60, 80 };
    public static readonly String[] Names = { "Nieufna", "Znajoma", "Przywiązana", "Ufna", "Najlepsza przyjaciółka" };
    public static readonly String[] Plays = { "ball", "run", "dig" }, PlayNames = { "zabawki", "gonitwa", "kopanie" };

    public double Trust = 20;
    public String Fav = "", LastPlay = "";
    public DateTime LastTouch = DateTime.MinValue, LastPlayAt = DateTime.MinValue;
    public readonly int[] Count = new int[3];
    public readonly List<String> Events = new List<String>(); // "czas|co", najwyżej 20 ostatnich
    public Func<DateTime> Now = () => DateTime.Now; // podmieniane w testach
    readonly Random rnd = new Random();
    int step = 1, today; double gained; String day = ""; DateTime petAt = DateTime.MinValue, treatAt = DateTime.MinValue, trickAt = DateTime.MinValue, calmAt = DateTime.MinValue, walkAt = DateTime.MinValue, careAt = DateTime.MinValue, favAt = DateTime.MinValue;

    public int Step { get { int s = 0; for (int i = 0; i < Steps.Length; i++) if (Trust >= Steps[i]) s = i; return s; } }
    public String Name { get { return Names[Step]; } }
    public String FavName { get { int i = Array.IndexOf(Plays, Fav); return i < 0 ? null : PlayNames[i]; } }

    static double Points(String kind)
    {
        switch (kind) { case "calm": return 6; case "walk": case "play": return 3; case "feed": case "accept": return 2; case "pet": case "treat": case "care": case "bath": case "wake": case "run": case "dig": case "trick": return 1; }
        return 0;
    }

    // Miła chwila. Zwraca próg więzi, jeśli właśnie został przekroczony po raz pierwszy, inaczej 0.
    public int Good(String kind)
    {
        var n = Now(); var d = n.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        if (d != day) { day = d; gained = 0; today = 0; }
        LastTouch = n;
        if (kind == "pet") { if ((n - petAt).TotalMinutes < 2 && n >= petAt) return 0; petAt = n; }
        if (kind == "treat") { if ((n - treatAt).TotalMinutes < 30 && n >= treatAt) return 0; treatAt = n; } // przekupić się nie da
        if (kind == "trick") { if ((n - trickAt).TotalMinutes < 10 && n >= trickAt) return 0; trickAt = n; }
        if (kind == "calm") { if ((n - calmAt).TotalHours < 6 && n >= calmAt) return 0; calmAt = n; }
        if (kind == "walk") { if ((n - walkAt).TotalMinutes < 60 && n >= walkAt) return 0; walkAt = n; }
        if (kind == "care") { if ((n - careAt).TotalMinutes < 30 && n >= careAt) return 0; careAt = n; }
        Remember(kind);
        Add(Points(kind));
        if (++today == 3) Add(2); // dzień z trzema miłymi chwilami
        if (Step > step) { step = Step; return step; }
        return 0;
    }
    void Add(double v) { v = Math.Max(0, Math.Min(v, DailyCap - gained)); gained += v; Trust = Math.Min(100, Trust + v); }

    void Remember(String what) { Events.Add(Now().Ticks + "|" + what); while (Events.Count > 20) Events.RemoveAt(0); }

    // ukończona zabawa; po pięciu Yoko ma ulubioną i zmienia zdanie najwyżej raz na 3 dni
    public void Played(String what)
    {
        int i = Array.IndexOf(Plays, what); if (i < 0) return;
        Count[i]++; LastPlay = what; LastPlayAt = Now();
        if (Count.Sum() < 5 || Fav != "" && (Now() - favAt).TotalDays < 3) return;
        int max = Count.Max(); var best = Plays.Where((p, k) => Count[k] == max).ToArray();
        if (best.Contains(Fav)) return;
        Fav = best[rnd.Next(best.Length)]; favAt = Now();
    }

    public int PlaysYesterday
    {
        get
        {
            var y = Now().Date.AddDays(-1); int c = 0;
            foreach (var e in Events) { var p = e.Split('|'); long t; if (p.Length == 2 && long.TryParse(p[0], out t) && new DateTime(t).Date == y && (p[1] == "play" || p[1] == "run" || p[1] == "dig")) c++; }
            return c;
        }
    }
    public bool LongNoPlay { get { return LastPlayAt != DateTime.MinValue && (Now() - LastPlayAt).TotalDays > 2; } }
    // 0 = zwykły powrót, 1 = krótkie powitanie, 2 = wielka radość
    public static int Welcome(double hours) { return hours < 4 ? 0 : hours <= 24 ? 1 : 2; }

    public String Save()
    {
        var I = CultureInfo.InvariantCulture;
        return "trust=" + Trust.ToString("0.##", I) + "\r\nbondstep=" + step + "\r\nfav=" + Fav + "\r\nfavat=" + favAt.Ticks + "\r\nlastplay=" + LastPlay + "\r\nlastplayat=" + LastPlayAt.Ticks
            + "\r\nlasttouch=" + LastTouch.Ticks + "\r\npetat=" + petAt.Ticks + "\r\nplays=" + String.Join(",", Count) + "\r\nday=" + day + "\r\ngained=" + gained.ToString("0.##", I) + "\r\ntoday=" + today
            + "\r\nevents=" + String.Join(",", Events) + "\r\n";
    }
    public void Load(Dictionary<String, String> d)
    {
        Func<String, String> s = k => { String v; return d.TryGetValue(k, out v) ? v : ""; };
        Func<String, double, double> n = (k, def) => { double v; return double.TryParse(s(k), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def; };
        Func<String, DateTime> t = k => { long v; return long.TryParse(s(k), out v) && v > 0 && v < DateTime.MaxValue.Ticks ? new DateTime(v) : DateTime.MinValue; };
        Trust = Math.Max(0, Math.Min(100, n("trust", 20))); step = (int)n("bondstep", Step); gained = n("gained", 0); today = (int)n("today", 0); day = s("day");
        Fav = Array.IndexOf(Plays, s("fav")) >= 0 ? s("fav") : ""; LastPlay = s("lastplay"); favAt = t("favat"); LastPlayAt = t("lastplayat"); LastTouch = t("lasttouch"); petAt = t("petat");
        var c = s("plays").Split(','); for (int i = 0; i < 3 && i < c.Length; i++) int.TryParse(c[i], out Count[i]);
        Events.Clear(); foreach (var e in s("events").Split(',')) if (e.Contains("|")) Events.Add(e);
    }
}
