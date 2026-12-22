// Karta ze stanem (prawy klik)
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

// karta z paskami i przyciskami (prawy klik na piesku)
class Card : Form
{
    const int LW = 200, LH = 184;
    readonly PetForm pet; readonly int k; int hot = -1; bool closing;
    readonly Bitmap bmp = new Bitmap(LW, LH, PixelFormat.Format32bppPArgb);
    readonly System.Windows.Forms.Timer refresh = new System.Windows.Forms.Timer { Interval = 300 };
    static readonly String[] Ids = { "feed", "play", "bath", "sleep" };
    public Card(PetForm p, int scale)
    {
        pet = p; k = scale;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true; BackColor = Px.Ink; AutoScaleMode = AutoScaleMode.None; KeyPreview = true;
        ClientSize = new Size(LW * k, LH * k);
        var r = new Region(new Rectangle(k, 0, Width - 2 * k, Height)); r.Union(new Rectangle(0, k, Width, Height - 2 * k)); Region = r;
        refresh.Tick += delegate { Invalidate(); }; refresh.Start();
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
        FormClosing += delegate { closing = true; };
    }
    protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); if (!closing) Close(); }
    protected override void Dispose(bool d) { if (d) { refresh.Dispose(); bmp.Dispose(); } base.Dispose(d); }

    static Rectangle Btn(int i) { return new Rectangle(6 + i * 47, 159, 46, 19); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var P = pet.P;
        using (var g = Graphics.FromImage(bmp))
        {
            Px.Sharp(g);
            Px.Box(g, Px.Ink, Px.Cream, 0, 0, LW, LH);
            Px.Fill(g, Px.Tan, 1, 1, LW - 2, 19);
            Px.Text(g, P.Stage, Px.FB, Px.Ink, 7, 3, 0);
            Px.Text(g, "poz. " + P.Level + "  dzień " + P.Days, Px.F, Px.Ink, LW - 7, 3, 2);
            Px.Fill(g, Px.Ink, 1, 20, LW - 2, 3); Px.Fill(g, Color.FromArgb(255, 205, 96), 1, 21, (int)((LW - 2) * Math.Max(0, Math.Min(1, P.LevelProgress))), 1);
            String[] n = { "Brzuszek", "Humor", "Energia", "Czystość" }; double[] v = { P.Hunger, P.Fun, P.Energy, P.Clean };
            for (int i = 0; i < 4; i++)
            {
                int y = 27 + i * 20;
                Px.Text(g, n[i], Px.F, Px.Ink, 7, y, 0);
                Px.Box(g, Px.Ink, Color.FromArgb(232, 212, 192), 62, y + 2, 132, 11);
                int seg = (int)Math.Ceiling(v[i] / 10 - 0.05);
                for (int j = 0; j < 10; j++) if (j < seg) Px.Fill(g, PetForm.BarColor(v[i]), 64 + j * 13, y + 4, 11, 7);
            }
            Px.Text(g, "Więź: " + P.B.Name, Px.F, Px.Ink, 7, 107, 0); Px.Text(g, (int)P.B.Trust + "%", Px.F, Px.Pink, LW - 7, 107, 2);
            Px.Text(g, "Charakter: " + P.T.Describe(), Px.F, Px.Ink, 7, 123, 0);
            Px.Text(g, "Lubi: niebieski klapek" + (P.B.FavName == null ? "" : ", " + P.B.FavName), Px.F, Px.Ink, 7, 139, 0);
            String[] t = { "Nakarm", "Zabawa", "Kąpiel", P.Sleeping ? "Obudź" : "Drzemka" };
            for (int i = 0; i < 4; i++) { var r = Btn(i); Px.Box(g, Px.Ink, i == hot ? Px.Pink : Px.Tan, r.X, r.Y, r.Width, r.Height); Px.Text(g, t[i], Px.F, i == hot ? Color.White : Px.Ink, r.X + r.Width / 2, r.Y + 2, 1); }
        }
        Px.Sharp(e.Graphics); e.Graphics.DrawImage(bmp, new Rectangle(0, 0, LW * k, LH * k), 0, 0, LW, LH, GraphicsUnit.Pixel);
    }
    int Hit(Point p) { for (int i = 0; i < 4; i++) if (Btn(i).Contains(p.X / k, p.Y / k)) return i; return -1; }
    protected override void OnMouseMove(MouseEventArgs e) { int h = Hit(e.Location); if (h != hot) { hot = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); } }
    protected override void OnMouseLeave(EventArgs e) { hot = -1; Invalidate(); }
    protected override void OnMouseClick(MouseEventArgs e) { int h = Hit(e.Location); if (h >= 0) { pet.Exec(Ids[h]); Invalidate(); } }
}
