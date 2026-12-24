// Przezroczysta nakładka na cały pulpit, która przepuszcza kliknięcia; rysuje się na niej kropkami
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

class Overlay : Form
{
    static readonly Color Key = Color.FromArgb(1, 2, 3); static readonly Brush KeyBrush = new SolidBrush(Key);
    readonly List<Rectangle> old = new List<Rectangle>(); readonly Dictionary<IntPtr, List<Rectangle>> batch = new Dictionary<IntPtr, List<Rectangle>>(); bool dirty = true;
    protected readonly int U; protected Rectangle Area;
    public Overlay(float dpi, String name)
    {
        U = Math.Max(1, (int)Math.Round(2 * dpi)); Area = Desk.Bounds;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Bounds = Area; TopMost = true; Text = name; BackColor = Key; TransparencyKey = Key;
    }
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80 | 0x20 | 0x80000 | 0x08000000 | 0x8; return c; } }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Desk.NotFullscreen(Handle); }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.FillRectangle(KeyBrush, e.ClipRectangle); }
    // zmiana rozdzielczości albo paska zadań
    protected bool Resized() { var now = Desk.Bounds; if (now == Area) return false; Area = now; Bounds = now; old.Clear(); dirty = true; return true; }
    protected void Dot(IntPtr color, double x, double y, int w, int h)
    { List<Rectangle> l; if (!batch.TryGetValue(color, out l)) batch[color] = l = new List<Rectangle>(); l.Add(new Rectangle((int)Math.Floor((x - Area.Left) / U) * U, (int)Math.Floor((y - Area.Top) / U) * U, w * U, h * U)); }
    protected void Flush()
    {
        using (var g = CreateGraphics())
        {
            if (dirty) { dirty = false; g.Clear(Key); } var dc = g.GetHdc();
            FireWindow.Fill(dc, old, FireWindow.KeyGdi); old.Clear();
            foreach (var q in batch) { FireWindow.Fill(dc, q.Value, q.Key); old.AddRange(q.Value); q.Value.Clear(); }
            g.ReleaseHdc(dc);
        }
    }
}
