// Święta: czapka Mikołaja, choinka i prezent z nową zabawką. Oraz tryb spotkania.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;

partial class PetForm
{
    ToyWindow tree, present; bool meeting;
    readonly Dictionary<String, int[][]> heads = new Dictionary<String, int[][]>(); // animacja -> klatka -> x, y, kąt

    bool Xmas { get { return P.XmasMode == 0 ? Season.Xmas : P.XmasMode == 1; } }
    bool Away { get { return hiddenByUser || hiddenByGame || meeting; } }
    bool Owned(String id) { return id != "deer" || P.Deer; }
    bool HasPresent { get { return Xmas && !P.Deer; } }

    void LoadXmas()
    {
        var asm = Assembly.GetExecutingAssembly();
        foreach (var n in new[] { "hat", "lcd_hat", "toy_tree", "lcd_toy_tree", "toy_tree2", "lcd_toy_tree2", "toy_gift", "lcd_toy_gift" })
            using (var s = asm.GetManifestResourceStream(n + ".png")) using (var b = new Bitmap(s)) src[n] = new Bitmap(b);
        using (var r = new StreamReader(asm.GetManifestResourceStream("heads.txt")))
            for (String l; (l = r.ReadLine()) != null; )
            { var a = l.Split('='); if (a.Length == 2) heads[a[0]] = Array.ConvertAll(a[1].Split(';'), q => Array.ConvertAll(q.Split(','), int.Parse)); }
    }
    void MakeXmas(Dictionary<String, double> pos)
    {
        var wa = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea;
        // pierwszy raz: choinka staje tam, gdzie jest najwięcej wolnego miejsca, a prezent tuż obok
        double spot = 0.13, room = -1;
        for (double c = 0.08; c < 0.9; c += 0.04)
        {
            double near = Math.Abs(bed.X - wa.Left - wa.Width * c) - 40 * S; foreach (var w in toys) if (Owned(w.Id)) near = Math.Min(near, Math.Abs(w.X - wa.Left - wa.Width * c));
            if (near > room) { room = near; spot = c; }
        }
        if (pos.ContainsKey("tree")) spot = pos["tree"];
        tree = new ToyWindow("tree", src["toy_tree"], src["lcd_toy_tree"], dpi) { Blink = src["toy_tree2"], BlinkLcd = src["lcd_toy_tree2"] };
        tree.Put(wa.Left + wa.Width * spot, 0);
        present = new ToyWindow("gift", src["toy_gift"], src["lcd_toy_gift"], dpi) { Lift = LiftAt };
        present.Put(pos.ContainsKey("gift") ? wa.Left + wa.Width * pos["gift"] : tree.X + 52 * S, 0);
        tree.Clicked = delegate { if (!P.Sleeping) { Say("Wesołych Świąt!", 3); Burst("heart", 3); } };
        present.Clicked = delegate { Exec("gift"); };
        tree.Settled = present.Settled = delegate { KeepPositions(); };
    }

    // przycisk Święta: przełącza; gdy wychodzi na to samo co kalendarz, wraca na automat
    void ToggleXmas()
    {
        bool on = !Xmas; P.XmasMode = on == Season.Xmas ? 0 : on ? 1 : 2;
        if (mode == "togift" || mode == "gift") Mode("idle", 3);
        ShowToys(); if (on && !P.Sleeping) { Say("Ho, ho, hau!", 3); Burst("heart", 3); }
    }

    // czapka: osobny rysunek nakładany na główkę, 9 gotowych obrotów co 10 stopni
    void DrawHat(Graphics g, String anim, int f, int s)
    {
        int[][] h; if (!heads.TryGetValue(anim, out h) || f >= h.Length) return;
        int k = (Math.Max(-60, Math.Min(20, h[f][2])) + 60) / 10;
        g.DrawImage(src[(P.Lcd ? "lcd_" : "") + "hat"], new Rectangle((h[f][0] - FW / 2 - 30) * s, (h[f][1] - 39) * s, 60 * s, 60 * s), k * 60, 0, 60, 60, GraphicsUnit.Pixel);
    }

    // ---- prezent ----
    void OpenPresent()
    {
        if (mode == "drag" || mode == "fall" || mode == "togift" || mode == "gift") return;
        if (!HasPresent) { Say(P.Deer ? "Już rozpakowany!" : "Prezent? Gdzie?", 2.5); return; }
        if (!Season.GiftTime) { Say(P.Sleeping ? "Zzz… prezenty…" : "Jeszcze nie! Dopiero w Wigilię!", 3); return; }
        if (P.ToysAway) { P.ToysAway = false; ShowToys(); }
        Wake(); zoom = 0; called = napAfter = greetAfter = bringBack = false; plan = ""; Say("Dla mnie?!", 2); Mode("togift", 1e9);
    }
    void BehaveToGift(double dt)
    {
        if (!HasPresent) { Mode("idle", 2); return; }
        double side = present.X < x ? -1 : 1, d = Clamp(present.X - side * 25 * S) - x, sp = 230 * S * dt;
        if (Math.Abs(d) > sp) { left = d < 0; x += Math.Sign(d) * sp; return; }
        x += d; left = present.X < x;
        if (present.OnFloor && Math.Abs(present.Vx) < 60 * dpi) { Mode("gift", 6.4); ShowToys(); }
    }
    void BehaveGift()
    {
        if (modeT <= modeLen) return;
        P.Deer = true; toy = "deer"; int k = left ? -1 : 1;
        var w = Win("deer"); w.Put(x + k * 27 * S, -12 * S);
        P.Add(0, 25, 0, 0); Good("play"); Burst("heart", 10);
        Fetch("deer", "play"); w.Step(0, S, P.Lcd); ShowToys(); Say("Reniferek! Dziękuję!", 4); KeepPositions(); P.Save();
    }
    int GiftFrame() { double[] at = { .9, 1.7, 2.6, 3.5, 4.6 }; for (int i = 0; i < 5; i++) if (modeT < at[i]) return i; return 5; }

    // ---- tryb spotkania: znika wszystko, żaden przycisk nie wywoła Yoko, a potrzeby stoją w miejscu ----
    void ToggleMeeting()
    {
        meeting = !meeting; if (meeting && card != null) card.Close();
        tray.Text = meeting ? "Yoko: tryb spotkania" : "Piesek Yoko";
        if (meeting) { say = null; parts.Clear(); }
        ApplyVisible();
        if (!meeting && !Away && !P.Sleeping && (mode == "idle" || mode == "walk")) { Mode("greet", 0); Say("Już po? Hau!", 2.5); }
    }
}
