// Smaczki: spadają na pulpit przy kursorze, a Yoko biegnie je zjeść
using System;
using System.Collections.Generic;
using System.Windows.Forms;

partial class PetForm
{
    class Treat { public String Id, Name, Cheer; public double Food, Fun; }
    static readonly Treat[] Treats =
    {
        new Treat { Id = "sausage", Name = "Serdelek", Cheer = "Serdelek!", Food = 14, Fun = 6 },
        new Treat { Id = "stick", Name = "Kabanos", Cheer = "Kabanosik!", Food = 10, Fun = 7 },
        new Treat { Id = "biscuit", Name = "Ciasteczko", Cheer = "Ciacho!", Food = 8, Fun = 5 },
        new Treat { Id = "carrot", Name = "Marchewka", Cheer = "Chrup, chrup!", Food = 5, Fun = 4 },
    };
    const int MaxTreats = 6; const double Full = 98;
    readonly List<ToyWindow> treats = new List<ToyWindow>();
    ToyWindow snack; Treat eating;
    static Treat FindTreat(String id) { foreach (var k in Treats) if (k.Id == id) return k; return null; }

    void DropTreat(String id)
    {
        if (hiddenByUser) Exec("hide");
        if (treats.Count >= MaxTreats) { Say("Najpierw zjem te!", 2.5); return; }
        var w = new ToyWindow(id, src["item_" + id], src["lcd_item_" + id], dpi) { Lift = LiftAt };
        var wa = Screen.PrimaryScreen.WorkingArea; var c = Cursor.Position;
        // spada z wysokości kursora; kilka naraz nie ląduje jeden na drugim
        w.Put(c.X + (rnd.NextDouble() - 0.5) * 40 * S * Math.Min(1, treats.Count), Math.Max(-wa.Height * 0.7, Math.Min(-60 * S, c.Y - wa.Bottom)));
        treats.Add(w); w.Step(0, S, P.Lcd); ShowToys();
        if (P.Sleeping) { Wake(); Say("Hm? Czuję smaczka!", 2); }
        else if (P.Hunger >= Full && !Learning) Say("Zostawię na później!", 2.5);
    }

    // wołane w każdym kroku: jeśli Yoko nie jest zajęta, leci do najbliższego smaczka
    void SeekTreat()
    {
        if (treats.Count == 0 || P.Hunger >= Full && !Learning || P.Sleeping) return;
        bool free = mode == "idle" || mode == "puzzled" || mode == "perch" || mode == "climb" || mode == "walk" || mode == "run" || mode == "sniff" || mode == "bark" || mode == "stretch" || mode == "happy" || mode == "pet" || mode == "greet"
            || mode == "carry" && plan != "sleep" || mode == "ask" || mode == "play" && solo || mode == "fetch" && plan != "sleep" && plan != "play";
        if (!free) return;
        ToyWindow best = null; foreach (var w in treats) if (best == null || Math.Abs(w.X - x) < Math.Abs(best.X - x)) best = w;
        zoom = 0; called = napAfter = greetAfter = bringBack = false; snack = best; Say(FindTreat(best.Id).Cheer, 2); Mode("hunt", 1e9);
    }
    void BehaveHunt(double dt)
    {
        if (snack == null || !treats.Contains(snack)) { Mode("idle", 1); return; }
        double side = snack.X < x ? -1 : 1, d = Clamp(snack.X - side * 27 * S) - x, sp = 230 * S * dt;
        left = side < 0;
        if (Math.Abs(d) > sp) { left = d < 0; x += Math.Sign(d) * sp; return; }
        x += d; left = snack.X < x;
        if (!snack.OnFloor || Math.Abs(snack.Vx) > 60 * dpi) return; // czeka, aż spadnie albo ktoś odda
        eating = FindTreat(snack.Id); Remove(snack); snack = null; Mode("treat", 4.6);
    }
    void Remove(ToyWindow w) { treats.Remove(w); w.Close(); w.Dispose(); }
    void BehaveTreat(double dt)
    {
        P.Add(eating.Food * dt / modeLen, eating.Fun * dt / modeLen, 0, -1 * dt / modeLen);
        if (modeT <= modeLen) return;
        Burst("heart", 3); Good("treat"); var last = eating.Id; Mode("idle", 2 + rnd.NextDouble() * 3); bool taught = Learning; Taught(); P.Save(); if (!taught && mode == "idle") ShareTreat(last);
    }
    // wącha, podnosi, gryzie i gryzie, oblizuje się
    int TreatFrame()
    {
        if (modeT < 0.35) return 0; if (modeT < 0.7) return 1; if (modeT > modeLen - 1) return 5;
        double q = (modeT - 0.7) / (modeLen - 1.7);
        return q < 0.45 ? Loop(modeT, 2, .2, 3, .22) : q < 0.8 ? Loop(modeT, 3, .2, 4, .2) : 4;
    }
}
