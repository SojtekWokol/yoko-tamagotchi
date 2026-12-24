// Pogoda: deszcz i śnieg ręcznie albo według miasta podanego w menu, a także zabawy zależne od pory roku
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

class RainWindow : Overlay
{
    class Drop { public double X, Y, V, Floor, Roof; public int Len; }
    static readonly IntPtr Pale = FireWindow.Br(176, 212, 240), Deep = FireWindow.Br(120, 170, 220);
    readonly List<Drop> drops = new List<Drop>(); readonly List<double[]> splash = new List<double[]>(); readonly Random rnd = new Random(); List<Ledge> roofs = new List<Ledge>(); double look; public bool Heavy;
    public int Hits; public RainWindow(float dpi) : base(dpi, "JokoRainDrops") { }
    void Reset(Drop d, bool anywhere)
    {
        d.X = Area.Left + rnd.NextDouble() * Area.Width; d.V = (420 + rnd.Next(160)) * U; d.Len = 3 + rnd.Next(3); var at = Desk.At(d.X); d.Roof = at.Top; d.Y = at.Top - rnd.NextDouble() * at.Height * (anywhere ? 1 : 0.35); d.Floor = at.Bottom - U;
        foreach (var r in roofs) if (d.X >= r.L && d.X <= r.R) if (r.Top > at.Top) d.Floor = Math.Min(d.Floor, r.Top); // dach z okna
    }
    public void Advance(double dt, Func<List<Ledge>> find)
    {
        if (!Visible) return; if (Resized()) drops.Clear();
        if ((look -= dt) <= 0) { look = 0.6; roofs = find(); }
        int want = Area.Width / U / (Heavy ? 18 : 32); while (drops.Count < want) { var d = new Drop(); Reset(d, true); drops.Add(d); } while (drops.Count > want) drops.RemoveAt(drops.Count - 1);
        foreach (var d in drops)
        {
            d.Y += d.V * dt; if (d.Y >= d.Floor) { Hits++; splash.Add(new[] { d.X, d.Floor, 0.0 }); Reset(d, false); continue; }
            if (d.Y - d.Len * U > d.Roof) Dot(d.Len > 4 ? Pale : Deep, d.X, d.Y - d.Len * U, 1, d.Len);
        }
        for (int i = splash.Count - 1; i >= 0; i--) { var q = splash[i]; q[2] += dt; if (q[2] > 0.16) { splash.RemoveAt(i); continue; } int k = q[2] < 0.08 ? 1 : 2; Dot(Pale, q[0] - k * U, q[1] - k * U, 1, 1); Dot(Pale, q[0] + k * U, q[1] - k * U, 1, 1); }
        Flush();
    }
}

static class Forecast
{
    // kod pogody WMO -> co widać na pulpicie
    public static String Kind(int code)
    {
        if (code >= 95) return "storm"; if (code >= 71 && code <= 77 || code == 85 || code == 86) return "snow"; if (code >= 51 && code <= 67 || code >= 80 && code <= 82) return "rain";
        return code <= 1 ? "sun" : "cloud";
    }
    static String Get(String url)
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; var q = (HttpWebRequest)WebRequest.Create(url); q.Timeout = q.ReadWriteTimeout = 12000; if (q.Proxy != null) q.Proxy.Credentials = CredentialCache.DefaultCredentials;
        using (var a = q.GetResponse()) using (var r = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) return r.ReadToEnd();
    }
    static double Num(String json, String key) { var m = Regex.Match(json, "\"" + key + "\":(-?[0-9.]+)"); if (!m.Success) throw new FormatException(key); return double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture); }
    // null, gdy nie ma takiego miasta; współrzędne zaokrąglone do ok. 10 km, dokładniejsze nie są potrzebne
    public static double[] Place(String city)
    {
        var s = Get("https://geocoding-api.open-meteo.com/v1/search?count=1&language=pl&name=" + Uri.EscapeDataString(city)); if (!s.Contains("\"latitude\"")) return null;
        return new[] { Math.Round(Num(s, "latitude"), 1), Math.Round(Num(s, "longitude"), 1) };
    }
    public static double[] Now(double lat, double lon) // kod, temperatura
    {
        var I = CultureInfo.InvariantCulture; var s = Get("https://api.open-meteo.com/v1/forecast?current=temperature_2m,weather_code&latitude=" + lat.ToString(I) + "&longitude=" + lon.ToString(I)); s = s.Substring(s.IndexOf("\"current\":"));
        return new[] { Num(s, "weather_code"), Num(s, "temperature_2m") };
    }
}

partial class PetForm
{
    RainWindow rain; String sky = "", skyErr = ""; bool skyOff, asking, hotSaid; double skyAt = 5, rainT, degrees; const double SkyEvery = 30 * 60;   // skyOff = przycisk wyłączył opad z prognozy, wróci przy następnej zmianie
    bool SkyRain { get { return !skyOff && (sky == "rain" || sky == "storm"); } }
    bool RainOn { get { return P.Rain || SkyRain; } }
    bool SnowOn { get { return P.Snow || !skyOff && sky == "snow"; } }
    bool Raining { get { return rain != null && rain.Visible; } }

    void ToggleRain()
    {
        if (RainOn) { P.Rain = false; skyOff = true; Say("Przestało padać!", 2.5); } else { P.Rain = true; if (!P.Sleeping) Say("Kap, kap! Biorę parasolkę!", 3); }
        ShowRain();
    }
    void ShowRain()
    {
        bool on = RainOn && !Away; if (on && rain == null) rain = new RainWindow(dpi);
        if (rain != null) { rain.Heavy = P.Rain || sky == "storm"; if (rain.Visible != on) { rain.Visible = on; if (on) W.Raise(rain); } }
        if (!RainOn && rain != null) { rain.Close(); rain.Dispose(); rain = null; }
    }
    void RainTick(double dt) { if (!Raining) return; if ((rainT += dt) < 0.028) return; rain.Advance(rainT, () => Ledges.Find(Desk.Areas, 8 * S, 20 * S, 12 * S)); rainT = 0; }

    // co pół godziny pyta o pogodę; bez sieci po prostu nic się nie zmienia
    void SkyTick(double sec)
    {
        if (P.City == "" || asking || (skyAt -= sec) > 0) return; skyAt = SkyEvery; asking = true; double la = P.Lat, lo = P.Lon; var city = P.City;
        ThreadPool.QueueUserWorkItem(delegate
        {
            double[] r = null; try { r = Forecast.Now(la, lo); skyErr = ""; } catch (Exception e) { skyErr = e.Message; }
            try { BeginInvoke(new Action(() => { asking = false; if (r != null && P.City == city) NewSky(Forecast.Kind((int)r[0]), r[1]); })); } catch (InvalidOperationException) { }
        });
    }
    void NewSky(String kind, double deg)
    {
        bool changed = kind != sky; degrees = deg; sky = kind; if (changed) skyOff = false; ShowRain(); ShowSnow(); if (P.Sleeping || Away || Focusing || say != null) return;
        if (deg >= 28 && !hotSaid) { hotSaid = true; Say("Ale upał, " + (int)Math.Round(deg) + " stopni! Wody!", 4); return; }
        if (!changed) return;
        Say(kind == "storm" ? "Burza! Posiedzisz ze mną?" : kind == "rain" ? "U nas pada! Biorę parasolkę!" : kind == "snow" ? "Śnieg za oknem!" : kind == "sun" && !DayTime.Night ? "Słonko! Może spacer?" : "Pochmurno. Idealnie na drzemkę!", 4);
    }
    void AskCity()
    {
        var c = Ask.Text("Pogoda dla Yoko", "Miasto (puste = pogoda wyłączona).\nNazwa i przybliżone położenie trafią do serwisu open-meteo.com.", P.City); if (c == null) return; c = Regex.Replace(c, "[\\r\\n=]", " ").Trim();
        if (c == "") { P.City = ""; sky = ""; ShowRain(); ShowSnow(); P.Save(); return; }
        Say("Sprawdzam, co za oknem…", 3);
        ThreadPool.QueueUserWorkItem(delegate
        {
            double[] r = null; bool net = true; try { r = Forecast.Place(c); } catch (Exception) { net = false; }
            try { BeginInvoke(new Action(() => { if (r == null) { Say(net ? "Nie znam takiego miasta…" : "Nie mogę sprawdzić pogody…", 4); return; } P.City = c; P.Lat = r[0]; P.Lon = r[1]; sky = ""; skyAt = 0; P.Save(); })); } catch (InvalidOperationException) { }
        });
    }

    // ---- pory roku ----
    static readonly String[] SeasonNames = { "Wiosna: motylek", "Lato: basenik", "Jesień: liście", "Zima: śnieg" };
    int Quarter { get { if (P.SeasonMode > 0) return P.SeasonMode - 1; int m = Season.Now.Month; return m >= 3 && m <= 5 ? 0 : m >= 6 && m <= 8 ? 1 : m >= 9 && m <= 11 ? 2 : 3; } }
    String SeasonPlay { get { return new[] { "butterfly", "pool", "leaves", Snowing ? "flakes" : "" }[Quarter]; } }
    void SeasonNow()
    {
        if (mode == "drag" || mode == "fall" || hop != null || mode == SeasonPlay) return; Calm();
        if (Quarter == 3 && !Snowing) { ToggleSnow(); return; } Start(SeasonPlay);
    }
    Particle fly;
    void StartSeason(String what)
    {
        if (what == "pool") { Say("Plusk!", 2); Mode("pool", 14); }
        else if (what == "leaves") { Say("Liście! Hop!", 2); Mode("leaves", 9); }
        else { Say("Motylek!", 2); target = Clamp(x + (x > Work.Left + Work.Width / 2 ? -1 : 1) * (4 + rnd.NextDouble() * 3) * Cell); left = target < x; Mode("butterfly", 9); fly = new Particle { Kind = "fly1", Max = 9.2, Y = -Cell * 0.9 }; parts.Add(fly); }
    }
    void BehaveSeason(double dt)
    {
        if (mode == "pool") { P.Add(0, 1.2 * dt, 0, 1.5 * dt); if (modeT % 2.1 < dt) Burst("bubble", 1); }
        if (mode == "leaves") P.Add(0, 1.6 * dt, -0.2 * dt, -0.3 * dt);
        if (mode == "butterfly" && fly != null)
        {
            P.Add(0, 1.4 * dt, -0.3 * dt, 0); double d = target - x; if (Math.Abs(d) > 4) { left = d < 0; x += Math.Sign(d) * Math.Min(Math.Abs(d), 48 * S * dt); }
            fly.Kind = (int)(modeT * 9) % 2 == 0 ? "fly1" : "fly2"; fly.X = (left ? -1 : 1) * 24 * S + Math.Sin(modeT * 2.3) * 10 * S; fly.Y = -Cell * 0.95 + Math.Sin(modeT * 3.7) * 8 * S; fly.Vx = fly.Vy = 0;
        }
        if (modeT <= modeLen) return; String was = mode; fly = null;
        Say(was == "pool" ? "Otrzep, otrzep!" : was == "leaves" ? "Mam liść w uchu!" : "Odleciał… pa, motylku!", 2.5); Burst("heart", 2); Mode("happy", 1.32);
    }
    String SeasonAnim(out int f)
    {
        if (mode == "pool") { f = Loop(modeT, 0, 1, 1, .22, 2, .22, 1, .22, 2, .3, 5, .9, 3, 1.6, 4, .8); return "pool"; }
        if (mode == "leaves") { f = modeT < .6 ? 0 : modeT < .95 ? 1 : modeT < 2.1 ? 2 : modeT < 3.4 ? 3 : modeT < 4.8 ? 4 : modeT < 5.8 ? 5 : modeT < 6.3 ? 1 : modeT < 7 ? 2 : 4; return "leaves"; }
        f = Loop(modeT, 0, .1, 1, .09, 2, .1, 3, .12, 4, .1, 5, .15); return "happy";
    }
}

// małe okienka z pytaniem
static class Ask
{
    static Form Make(String title, String info, Control field, bool withClear, out Button clear)
    {
        float k; using (var g = Graphics.FromHwnd(IntPtr.Zero)) k = g.DpiX / 96f; Func<int, int> z = v => (int)(v * k);
        var f = new Form { Text = title, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen, TopMost = true, ClientSize = new Size(z(360), z(140)), Font = new Font("Segoe UI", 9) };
        f.Controls.Add(new Label { Text = info, Location = new Point(z(14), z(12)), Size = new Size(z(332), z(50)) }); field.Location = new Point(z(14), z(66)); field.Width = z(332); f.Controls.Add(field);
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(z(180), z(102)), Size = new Size(z(80), z(27)) }; var no = new Button { Text = "Anuluj", DialogResult = DialogResult.Cancel, Location = new Point(z(266), z(102)), Size = new Size(z(80), z(27)) };
        clear = new Button { Text = "Usuń datę", DialogResult = DialogResult.No, Location = new Point(z(14), z(102)), Size = new Size(z(90), z(27)), Visible = withClear };
        f.Controls.AddRange(new Control[] { clear, ok, no }); f.AcceptButton = ok; f.CancelButton = no; f.Shown += delegate { f.Activate(); field.Focus(); }; return f;
    }
    static bool open;
    public static String Text(String title, String info, String now)
    {
        if (open) return null; Button c; var t = new TextBox { Text = now, MaxLength = 60 }; open = true;
        try { using (var f = Make(title, info, t, false, out c)) return f.ShowDialog() == DialogResult.OK ? t.Text : null; } finally { open = false; }
    }
    // null = anulowano, "" = usunięto, inaczej rrrr-MM-dd
    public static String Date(String title, String info, String now)
    {
        if (open) return null; Button c; DateTime d; var t = new DateTimePicker { MaxDate = DateTime.Today, Format = DateTimePickerFormat.Long }; if (DateTime.TryParseExact(now, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) && d <= DateTime.Today) t.Value = d; open = true;
        try { using (var f = Make(title, info, t, now != "", out c)) { var r = f.ShowDialog(); return r == DialogResult.OK ? t.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : r == DialogResult.No ? "" : null; } } finally { open = false; }
    }
}
