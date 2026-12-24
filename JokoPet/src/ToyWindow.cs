// Zabawka albo legowisko na pulpicie: małe okienko z grawitacją, które można przeciągnąć i rzucić
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

class ToyWindow : Form
{
    public readonly String Id;
    public double X, Y, Vx, Vy;          // X = środek, Y = wysokość nad ziemią (<0 = w górze)
    public bool Held, Dragged, Boxed, Free;    // Free = może być za krawędzią ekranu, Boxed = leży w skrzynce, Held = Yoko ma ją w pyszczku albo się nią bawi
    public Action<ToyWindow> Thrown, Clicked, Settled;
    public Func<double, int> Lift;       // o ile pikseli wyżej leży, gdy jest na legowisku
    public Bitmap Blink, BlinkLcd;       // druga klatka (migające światełka)
    protected Bitmap Img { get { return img; } } protected Bitmap Lcd { get { return lcd; } } protected int ScaleNow { get { return Math.Max(1, scale); } }
    public Bitmap Face(bool retro) { return retro ? lcd : img; }
    readonly Bitmap img, lcd; readonly float dpi; readonly double bounce;
    Canvas cv; int scale; long key; bool moved, moving = true; ToyWindow pulled; Point downAt; double gx, gy; int downY;
    readonly List<KeyValuePair<double, Point>> track = new List<KeyValuePair<double, Point>>();
    readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();

    public ToyWindow(String id, Bitmap a, Bitmap b, float d)
    {
        Id = id; img = a; lcd = b; dpi = d; bounce = id == "ball" ? 0.62 : 0.22;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; TopMost = true; Text = "JokoToy"; Cursor = Cursors.Hand;
    }
    protected override CreateParams CreateParams
    { get { var c = base.CreateParams; c.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8; return c; } }
    protected override bool ShowWithoutActivation { get { return true; } }

    public int ImgWidth { get { return img.Width; } }
    public bool Moving { get { return moving || Dragged; } }
    public bool OnFloor { get { return !Dragged && Y > -2; } }
    public void Put(double x, double y) { rise = 0; step.Reset(); X = x; Y = y; Vx = Vy = 0; moving = true; }
    public void Kick() { moving = true; }

    // jeden krok ruchu; s = wielkość piksela, taka sama jak u Yoko
    public void Step(double dt, int s, bool retro)
    {
        var wa = Desk.World(X); double m = img.Width * s / 2.0 + 2;
        if (!Held && !Dragged && !Boxed && moving)
        {
            Vy += 2600 * dpi * dt; double was = X, f0 = Desk.Floor(X); X += Vx * dt; Y += Vy * dt; double df = f0 - Desk.Floor(X);
            if (df != 0) { if (Y + df > 5 * s) { X = was; Vx = -Vx * 0.5; } else Y += df; } // wyższa podłoga obok to ściana, z niższej się spada
            if (Y >= 0)
            {
                Y = 0; Vy = Vy > 260 * dpi ? -Vy * bounce : 0;
                Vx *= Math.Pow(Id == "ball" ? 0.35 : 0.004, dt); // piłka się toczy, reszta szybko hamuje
                if (Vy == 0 && Math.Abs(Vx) < 12 * dpi) { Vx = 0; X = Desk.Inside(X, m); moving = false; if (Settled != null) Settled(this); }
            }
            if (X < wa.Left + m || X > wa.Right - m) Vx = -Vx * 0.5;
        }
        X = Math.Max(wa.Left + m, Math.Min(wa.Right - m, X));
        if (Visible) Draw(s, retro);
    }

    readonly Stepper step = new Stepper(); double rise;
    public void Pushed(double dt, int s) { rise = step.Update(X, true, dt, s); if (!step.Active) rise = 0; } // popychane przez Rudzika przez próg między monitorami
    public void Draw(int s, bool retro)
    {
        if (cv == null || scale != s) { if (cv != null) cv.Dispose(); cv = new Canvas(img.Width * s, img.Height * s); scale = s; key = 0; }
        int px = (int)Math.Round(X) - cv.Wd / 2, py = (int)Math.Round(Desk.Floor(X) + Y + rise) - s - cv.Ht - (Lift == null || Dragged ? 0 : (int)(Lift(X) * Math.Max(0, 1 + Y / (90 * dpi))));
        bool alt = Blink != null && clock.ElapsedMilliseconds / 800 % 2 == 1;
        long k = 1 + (alt ? 7 : 0) + px * 100003L + py * 11L + (retro ? 5 : 0) + Extra() * 1000003L; if (k == key) return; key = k;
        Px.Sharp(cv.G); cv.G.Clear(Color.Transparent);
        DrawFace(cv.G, s, retro);
        cv.Push(Handle, px, py);
    }

    protected virtual long Extra() { return 0; }
    protected virtual void DrawFace(Graphics g, int s, bool retro)
    {
        bool alt = Blink != null && clock.ElapsedMilliseconds / 800 % 2 == 1;
        g.DrawImage(alt ? (retro ? BlinkLcd : Blink) : retro ? lcd : img, new Rectangle(0, 0, img.Width * s, img.Height * s), 0, 0, img.Width, img.Height, GraphicsUnit.Pixel);
    }
    // skrzynka oddaje tu zabawkę, za którą ktoś ją złapał; dalej ruch myszy prowadzi zabawkę
    protected virtual ToyWindow GrabAt(Point c, int localY) { return null; }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        downAt = Cursor.Position; moved = false; downY = e.Y; pulled = null; gx = X - downAt.X; gy = Desk.Floor(X) + Y - downAt.Y; track.Clear(); Capture = true;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || Held) return;
        var c = Cursor.Position; if (!moved && Math.Abs(c.X - downAt.X) + Math.Abs(c.Y - downAt.Y) <= 6) return;
        if (!moved && (pulled = GrabAt(downAt, downY)) != null) pulled.BeginPull();
        moved = true; if (pulled != null) { pulled.Follow(c); return; }
        Dragged = true; X = c.X + gx; Y = Math.Min(0, c.Y + gy - Desk.Floor(X));
        double now = clock.Elapsed.TotalSeconds; track.Add(new KeyValuePair<double, Point>(now, c)); track.RemoveAll(q => now - q.Key > 0.12);
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        if (pulled != null) { var w = pulled; pulled = null; moved = false; w.Release(); } else if (moved) Release(); else if (Clicked != null) Clicked(this);
    }
    protected override void OnMouseCaptureChanged(EventArgs e) { if (pulled != null && !Capture) { var w = pulled; pulled = null; moved = false; w.Release(); } if (Dragged && !Capture) Release(); base.OnMouseCaptureChanged(e); }

    public void BeginPull() { track.Clear(); Dragged = true; }
    public void Follow(Point c)
    {
        X = c.X; Y = Math.Min(0, c.Y - Desk.Floor(X) + img.Height * ScaleNow / 2.0);
        double now = clock.Elapsed.TotalSeconds; track.Add(new KeyValuePair<double, Point>(now, c)); track.RemoveAll(q => now - q.Key > 0.12);
    }
    public void Release()
    {
        if (!Dragged) return; Dragged = moved = false;
        double now = clock.Elapsed.TotalSeconds, vx = 0, vy = 0; track.RemoveAll(q => now - q.Key > 0.12);
        if (track.Count > 1) { var a = track[0]; var b = track[track.Count - 1]; double d = Math.Max(0.02, b.Key - a.Key); vx = (b.Value.X - a.Value.X) / d; vy = (b.Value.Y - a.Value.Y) / d; }
        Fling(vx, vy);
    }
    public void Fling(double vx, double vy)
    {
        double mx = 2600 * dpi; Vx = Math.Max(-mx, Math.Min(mx, vx)); Vy = Math.Max(-mx, Math.Min(mx, vy)); moving = true;
        if (Math.Abs(Vx) + Math.Abs(Vy) > 450 * dpi && Thrown != null) Thrown(this);
    }
    protected override void Dispose(bool d) { if (d && cv != null) { cv.Dispose(); cv = null; } base.Dispose(d); }
}
