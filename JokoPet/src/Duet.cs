// Wspólne scenki Yoko i Rudzika: noski, mycie, ocieranie się, piłka we dwoje, zaczajka, kłótnia o legowisko i dzielenie się smaczkiem
using System;
using System.Collections.Generic;
using System.Drawing;

partial class PetForm
{
    String duet = "", yA = "idle"; int dP, kicks; double dT, dAll, side = 1; bool catTurn; ToyWindow crumb;
    static readonly String[] Duets = { "noses", "groom", "rub", "ball", "ambush", "bed" };
    const int Touch = 52;   // odległość między nimi (piksele rysunku), gdy stykają się noskami

    bool DuetOk(String k)
    {
        if (k == "bed") return HasBed && HasCatBed && Math.Abs(catBed.X - bed.X) > 70 * S && !LongBusy;
        if (k == "ball") { var w = Win("ball"); return !P.ToysAway && w != null && !w.Held && !w.Boxed && !w.Dragged && P.Energy > 20; }
        return k != "ambush" || P.Energy > 20;
    }
    bool LongBusy { get { return P.Energy < 12; } }
    String lastDuet = "";
    String PickDuet() { var l = new List<String>(); foreach (var k in Duets) if (k != lastDuet && DuetOk(k)) l.Add(k); return l.Count == 0 ? "noses" : l[rnd.Next(l.Count)]; }
    // przycisk "Razem": od razu jakaś wspólna scenka
    void Together()
    {
        if (cat == null || P.NoFriend) { if (P.NoFriend) ToggleFriend(); return; }
        if (duet != "" || CatBusy || mode == "drag" || mode == "fall" || hop != null || mode == "treat" || mode == "eat" || mode == "bath" || mode == "gift" || mode == "togift" || Booming) return;
        if (!cat.OnFloor) return; if (P.Energy < 8) { Say("Jestem zbyt śpiąca…", 2.5); return; }
        Wake(); zoom = 0; called = napAfter = greetAfter = bringBack = false; plan = ""; StartDuet(PickDuet());
    }
    void StartDuet(String k)
    {
        if (cat == null || !cat.Visible || CatBusy || !cat.OnFloor || Focusing || Away) return;
        GiveBack(); if (k != "share") lastDuet = k; duet = k; dAll = 0; Go2(0); yA = "idle"; kicks = 0; Mode("duet", 1e9);
        if (k == "ambush") { Say("La la la…", 2); yA = "sit"; }
        else if (k == "ball") { Say("Rudzik, łap!", 2); catTurn = false; }
        else if (k == "bed") { cat.Target = bed.X; cat.Go("gorun", 0); }
        else if (k != "share" && k != "noses") Say("O, Rudzik!", 1.8);
        catCool = 60 + rnd.Next(100);
    }
    void Go2(int p) { dP = p; dT = 0; }
    void EndDuet(bool happy)
    {
        if (duet == "") return; duet = ""; if (crumb != null) { crumb.Close(); crumb.Dispose(); crumb = null; }
        W.Raise(this);
        if (cat != null && !cat.Dragged && !CatBusy) cat.Go("sit", 6); if (mode != "duet") return;
        if (happy) { Burst("heart", 4); P.Add(0, 12, -2, 0); Mode("happy", 1.32); } else Mode("idle", 4);
    }
    // idą do siebie; true = Rudzik stoi obok Yoko, zwrócony do niej
    // scenka mieści się na jednym monitorze; na wąskim ekranie szerokie zabawy przenoszą się na główny
    static Rectangle Here(double at) { return Desk.At(at); }
    Rectangle Wide(double at) { var q = Desk.At(at); return q.Width >= 8.4 * Cell ? q : Home; }
    bool CatBeside(int gap, bool run)
    {
        if (dT == 0 || cat.Mode != "wait" && cat.Mode != (run ? "gorun" : "go"))
        {
            side = cat.X < x ? -1 : 1; double lim = 36 * S; if (x + side * gap * S < Here(x).Left + lim || x + side * gap * S > Here(x).Right - lim) side = -side;
            cat.Target = x + side * gap * S; cat.Go(run ? "gorun" : "go", 0);
        }
        left = cat.X < x; if (cat.Mode != "wait") return false; left = side < 0; cat.Left = side > 0; return true;
    }
    bool YokoTo(double to, double dt)
    {
        double d = Clamp(to) - x, sp = 230 * S * dt; if (Math.Abs(d) > 1) left = d < 0; if (Math.Abs(d) <= sp) { x += d; return true; } x += Math.Sign(d) * sp; yA = "run"; return false;
    }

    void BehaveDuet(double dt)
    {
        if (duet == "" || cat == null || !cat.Visible || cat.Dragged || CatBusy || Focusing || Away || (dAll += dt) > 40) { EndDuet(false); if (mode == "duet") Mode("idle", 3); return; }
        switch (duet)
        {
            case "noses":
                if (dP == 0) { yA = "idle"; if (CatBeside(Touch + 9, true)) { Go2(1); cat.Go("wait", 1e9); yA = "noses"; Say("Noski!", 2); return; } }
                else { if (dT > 1 && kicks == 0) { kicks = 1; Burst("heart", 3); Noise("meow2", 2); } if (dT > 3.6) { EndDuet(true); return; } }
                break;
            case "groom":
            case "rub":
                if (dP == 0) { yA = "sit"; if (CatBeside(duet == "rub" ? Touch - 4 : Touch + 1, false)) { Go2(1); cat.Go(duet, 1e9); W.Raise(cat); yA = "licked"; Say(duet == "rub" ? "Mruczy!" : "Hihi, łaskocze!", 2.5); return; } }
                else
                {
                    if (duet == "groom") P.Add(0, 0, 0, 1.2 * dt); if ((partT -= dt) <= 0) { partT = 1.3; Burst("heart", 1); }
                    if (dT > 5.5) { if (duet == "groom") Say("Teraz jestem czysta!", 2.5); EndDuet(true); return; }
                }
                break;
            case "ball": DuetBall(dt); break;
            case "ambush":
                if (dP == 0) { side = cat.X < x ? -1 : 1; if (x + side * 5 * Cell < Here(x).Left + 60 * S || x + side * 5 * Cell > Here(x).Right - 60 * S) side = -side; left = side > 0; cat.Target = x + side * 3.6 * Cell; cat.Go("gorun", 0); Go2(1); return; }
                if (dP == 1) { if (cat.Mode == "wait") { cat.Left = side > 0; cat.Go("crouch", 1.7); Go2(2); } }
                else if (dP == 2) { if (cat.Mode == "wait") { cat.Target = x + side * 40 * S; cat.Go("gorun", 0); Go2(3); } }
                else if (dP == 3) { if (cat.Mode == "wait") { cat.Go("pounce", 0.7); yA = "scared"; left = side < 0; Say("Aaa!", 1.2); Go2(4); } }
                else if (dT > 1.5) { EndDuet(false); Say("Ty rozrabiako!", 2); PlayTag(); return; }
                break;
            case "bed": DuetBed(dt); break;
            case "share":
                crumb.Draw(S, P.Lcd);
                if (dP == 0) { yA = "sit"; left = crumb.X < x; if (cat.Mode != "gorun" && cat.Mode != "wait") { side = crumb.X < x ? -1 : 1; cat.Target = crumb.X + side * 34 * S; cat.Go("gorun", 0); } if (cat.Mode == "wait") { cat.Left = side > 0; cat.Go("groom", 1e9); W.Raise(crumb); Go2(1); return; } }
                else if (dT > 2.6) { crumb.Close(); crumb.Dispose(); crumb = null; Noise("meow1", 3); EndDuet(true); Say("Smacznego, Rudzik!", 2.5); return; }
                else if ((partT -= dt) <= 0) { partT = 0.6; Noise("crunch" + (1 + rnd.Next(3)), 2); }
                break;
        }
        dT += dt;
    }
    // odbijają piłkę do siebie: kto ma kolej, dobiega do niej i popycha ją w stronę drugiego
    void DuetBall(double dt)
    {
        var w = Win("ball"); if (w == null || w.Held || w.Boxed || w.Dragged || P.ToysAway) { EndDuet(false); return; }
        double who = catTurn ? cat.X : x, other = catTurn ? x : cat.X;
        if (dP == 0) // miejsca: Yoko przy piłce, Rudzik kawałek dalej
        {
            double mid = Math.Max(Wide(w.X).Left + 4.2 * Cell, Math.Min(Wide(w.X).Right - 4.2 * Cell, w.X)); side = cat.X < x ? -1 : 1;
            if (cat.Mode != "gorun" && cat.Mode != "wait" || dT == 0) { cat.Target = mid + side * 3 * Cell; cat.Go("gorun", 0); }
            if (YokoTo(w.X - side * 27 * S, dt)) { yA = "idle"; left = side < 0; if (cat.Mode == "wait" && w.OnFloor) { cat.Left = side > 0; Go2(1); dT = 0.5; } } return;
        }
        double toward = other < who ? -1 : 1; bool mine = catTurn ? cat.Mode == "wait" : true; double gap = Math.Abs(w.X - who);
        if (dP == 1) // czeka na piłkę, a jak się zatrzyma, sam do niej podbiega
        {
            if (!catTurn) { yA = "idle"; left = w.X < x; } else cat.Left = w.X < cat.X;
            bool slow = Math.Abs(w.Vx) < 70 * dpi || gap < 42 * S; if (dT < 0.35 || !slow) return;
            double spot = w.X - toward * 27 * S;
            if (catTurn) { if (Math.Abs(cat.X - spot) > 14 * S) { if (cat.Mode != "gorun") cat.Go("gorun", 0); cat.Target = spot; return; } }
            else if (!YokoTo(spot, dt) && Math.Abs(x - spot) > 8 * S) return;
            double d = Math.Abs(other - w.X) - 30 * S, v = Math.Max(120 * S, d * 1.15); w.Fling(toward * v, 0); w.Vy = -420 * dpi; w.Kick();
            if (catTurn) { cat.Left = toward < 0; cat.Go("pounce", 0.6); } else { left = toward < 0; yA = "happy"; }
            kicks++; Go2(2); if (kicks == 3) Say("Hop!", 1.2); return;
        }
        if (dT < 0.65) return; if (kicks >= 6) { Say("Dobry mecz!", 2.5); EndDuet(true); P.B.Played("ball"); return; }
        catTurn = !catTurn; yA = "idle"; Go2(1);
    }
    void DuetBed(double dt)
    {
        if (!HasBed || !HasCatBed) { EndDuet(false); return; }
        if (dP == 0) { yA = "idle"; left = cat.X < x; if (cat.Mode == "wait") { cat.Left = x < bed.X; cat.Go("sleep", 1e9); Go2(1); } return; }
        if (dP == 1) { if (dT < 1.8) { yA = "sit"; left = bed.X < x; return; } side = x < bed.X ? -1 : 1; if (bed.X + side * 78 * S < Here(bed.X).Left + 40 * S || bed.X + side * 78 * S > Here(bed.X).Right - 40 * S) side = -side; if (YokoTo(bed.X + side * 78 * S, dt)) { left = side > 0; yA = "sit"; Say("Ej! To moje legowisko!", 2.5); Go2(2); } return; }
        if (dP == 2)
        {
            yA = dT > 1.4 ? "paw" : "sit"; if (dT < 4.2) return;
            if (kicks == 0) kicks = rnd.Next(2) + 1; Go2(3);
            if (kicks == 1) { Noise("meow1", 3); cat.Go("stretch", 2); Say("No już, sio!", 2); } else Say("Dobra, to biorę Twoje!", 2.5); return;
        }
        if (dP == 3) // ustąpił: każde idzie do siebie; nie ustąpił: Yoko kładzie się u niego
        {
            double to = kicks == 1 ? bed.X : catBed.X; if (kicks == 1 && dT < 2) { yA = "sit"; return; }
            if (kicks == 1 && dT < 2.1) { cat.Target = catBed.X; cat.Go("gorun", 0); }
            if (!YokoTo(to, dt)) return; bool own = kicks == 1; duet = ""; if (own) { catNapBed = false; CatNap(); } else cat.Go("sleep", 14);
            Say(own ? "Moje, moje!" : "Trochę ciasne…", 3); P.Add(0, 8, -1, 0); Mode("perch", 13);
        }
    }

    // czasem zostawia Rudzikowi połowę smaczka
    bool ShareTreat(String id)
    {
        if (cat == null || !cat.Visible || CatBusy || !cat.OnFloor || Learning || treats.Count > 0 || rnd.NextDouble() > shareOdds) return false;
        foreach (var pre in new[] { "", "lcd_" }) if (!src.ContainsKey(pre + "half_" + id)) { var b = src[pre + "item_" + id]; src[pre + "half_" + id] = b.Clone(new Rectangle(0, 0, (b.Width + 1) / 2, b.Height), b.PixelFormat); }
        crumb = new ToyWindow("half", src["half_" + id], src["lcd_half_" + id], dpi) { Held = true, Lift = LiftAt }; crumb.Put(x + (left ? -1 : 1) * 34 * S, 0); crumb.Step(0, S, P.Lcd); crumb.Show(); W.Raise(cat); W.Raise(this);
        StartDuet("share"); if (duet != "share") { crumb.Close(); crumb.Dispose(); crumb = null; return false; } Say("Masz, Rudzik, to dla Ciebie!", 3); return true;
    }
    double shareOdds = 0.4;

    String DuetAnim(out int f)
    {
        switch (yA)
        {
            case "run": f = (int)(modeT * 15) % 6; return yA;
            case "noses": f = Loop(dT, 0, .5, 1, .3, 2, 1.1, 3, .15, 4, .15, 3, .15, 4, .15, 3, .15, 4, .15, 5, .6); return yA;
            case "licked": f = Loop(dT, 0, .35, 1, .4, 2, .9, 3, .6, 4, .7, 2, .6, 5, .7); return yA;
            case "scared": f = Loop(dT, 0, .6, 2, .4, 1, .3); return yA;
            case "happy": f = Math.Min(5, (int)(dT / .1)); return yA;
            case "paw": f = Loop(dT, 0, .2, 1, .2, 2, .4, 3, .3, 2, .3, 3, .4); return yA;
            case "sit": f = Loop(modeT, 4, 2.2, 5, .14); return "sit";
        }
        f = Loop(modeT, 0, 1.4, 1, .13, 0, .7, 2, .3); return "idle";
    }
}
