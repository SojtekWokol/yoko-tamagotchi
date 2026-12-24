// Dźwięki, sztuczki, tryb skupienia i szafa
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;

partial class PetForm
{
    // ---- dźwięki: Yoko nie szczeka, chyba że naprawdę się wystraszy ----
    double soundT; int snores; bool scared;
    bool Quiet { get { return P.Mute || Away; } }
    void Noise(String name, int priority) { if (!Quiet) Sound.Play(name, priority); }
    bool Gallops { get { return ledge == null && hop == null && (mode == "run" || mode == "hunt" || mode == "togift" || mode == "toblanket" || mode == "duet" && yA == "run" || mode == "fetch" && FetchRuns || mode == "climb" && ClimbRuns); } }
    void SoundTick(double dt)
    {
        if (mode != "sleep") snores = 0;
        if ((soundT -= dt) > 0) return;
        bool chews = mode == "treat" && modeT > 0.8 && modeT < modeLen - 1.1 || mode == "eat" && modeT > 0.4 && modeT < modeLen - 0.8;
        if (chews) { Noise("crunch" + (1 + rnd.Next(3)), 2); soundT = 0.55; }
        else if (Gallops) { Noise("paws" + (1 + rnd.Next(2)), 1); soundT = 0.52; }
        else if (mode == "sleep" && modeT > 3 && !Focusing) { Noise("snore", 1); soundT = ++snores < 4 ? 5.2 : 60 + rnd.Next(90); } // zasypiając pochrapuje, potem tylko czasem
        else soundT = 0.05;
    }
    void ToggleSound() { P.Mute = !P.Mute; if (P.Mute) Sound.Stop(); else if (!P.Sleeping) { Noise("crunch1", 2); Say("Teraz mnie słychać!", 2.5); } }
    void Fright() { scared = false; Noise(rnd.Next(2) == 0 ? "bark1" : "bark2", 5); Bark("Hau!!!"); }

    // ---- sztuczki: każda wymaga trzech lekcji ze smaczkiem, siad umie od razu ----
    static readonly String[] TrickIds = { "sit", "paw", "spin", "dead" }, TrickNames = { "Siad", "Łapka", "Obrót", "Zdechł pies" };
    const int Lessons = 3; String trick = "", lesson = ""; double lessonUntil, trickCool; bool disobeyed;
    int Skill(String id) { int v; return P.Tricks.TryGetValue(id, out v) ? v : 0; }
    static String TrickName(String id) { return TrickNames[Array.IndexOf(TrickIds, id)]; }
    bool Learning { get { return lesson != "" && t < lessonUntil; } }
    void AskTrick(String id)
    {
        if (Array.IndexOf(TrickIds, id) < 0 || mode == "drag" || mode == "fall" || hop != null || mode == "treat" || mode == "eat" || mode == "bath" || mode == "gift" || mode == "togift") return;
        Wake(); zoom = 0; called = napAfter = greetAfter = bringBack = false; plan = ""; int s = Skill(id);
        if (s < Lessons)
        {
            lesson = id; lessonUntil = t + 60;
            if (rnd.NextDouble() * Lessons < s) { DoTrick(id); Say("Tak? Daj smaczka!", 4); }
            else { Say((s == 0 ? TrickName(id) + "? Co to?" : "Hm… jak to szło?") + " Daj smaczka!", 4); Mode("puzzled", 3); }
            return;
        }
        if (!disobeyed && rnd.NextDouble() > 0.6 + P.B.Trust * 0.004) { disobeyed = true; Say(rnd.Next(2) == 0 ? "Za chwilkę…" : "A smaczek?", 2.5); Mode("puzzled", 2); return; } // nigdy dwa razy z rzędu
        disobeyed = false; DoTrick(id);
        if (t > trickCool) { trickCool = t + 20; P.Add(0, 5, -0.5, 0); } Good("trick");
    }
    void DoTrick(String id) { trick = id; Mode("trick", id == "sit" ? 3.5 : id == "paw" ? 3 : id == "spin" ? 1.8 : 5.4); }
    // zjadła smaczka zaraz po próbie: lekcja zaliczona
    void Taught()
    {
        if (!Learning) return; var id = lesson; lesson = ""; int s = Math.Min(Lessons, Skill(id) + 1); P.Tricks[id] = s;
        if (s == Lessons) { Say("Umiem: " + TrickName(id).ToLower() + "!", 4); Burst("heart", 8); DoTrick(id); } else Say(TrickName(id) + ": " + s + " z " + Lessons + ". Jeszcze raz!", 4);
    }
    String TrickAnim(out int f)
    {
        if (mode == "puzzled") { f = Loop(modeT, 3, 1.1, 0, .5, 3, .9, 1, .13); return "idle"; }
        switch (trick)
        {
            case "sit": f = modeT < .4 ? (int)(modeT / .1) : modeLen - modeT < .4 ? (int)((modeLen - modeT) / .1) : Loop(modeT, 4, 1.6, 5, .14); return "sit";
            case "spin": f = (int)(modeT / .15) % 6; return "spin";
            case "dead": f = modeT < .45 ? 0 : modeT < .95 ? 1 : modeT < 1.25 ? 2 : modeT < 2.9 ? 3 : modeT < 3.4 ? 4 : modeT < 4.2 ? 3 : modeT < 4.7 ? 4 : 5; return "dead";
        }
        f = modeT < .3 ? 0 : modeT < .55 ? 1 : modeT < .8 ? 2 : modeT > modeLen - .4 ? 5 : Loop(modeT, 3, .7, 4, .25); return "paw";
    }

    // ---- skupienie: 25 minut ciszy, Yoko śpi, a potem przynosi zabawkę na przerwę ----
    double focusLeft; bool breakDue;
    bool Focusing { get { return focusLeft > 0; } }
    int FocusMinutes { get { return (int)Math.Ceiling(focusLeft / 60); } }
    void ToggleFocus(double seconds)
    {
        if (Focusing) { focusLeft = 0; TrayText(); Wake(); Say("Koniec skupienia!", 3); return; }
        focusLeft = seconds; breakDue = false; TrayText(); if (mode == "drag" || mode == "fall" || hop != null) return;
        if (P.Sleeping) Say("Zzz… nie przeszkadzam.", 3); else { zoom = 0; called = napAfter = greetAfter = false; Say("Pracuj, ja będę cichutko!", 3.5); GoSleep(0); }
    }
    void FocusTick(double real)
    {
        if (Focusing) { int m = FocusMinutes; focusLeft -= real; if (FocusMinutes != m) TrayText(); if (focusLeft <= 0) { focusLeft = 0; breakDue = true; TrayText(); } }
        if (!breakDue || Away || mode == "drag" || mode == "fall" || hop != null) return;
        breakDue = false; Wake(); Fetch("slipper", "break"); Say("Przerwa! Chodź się pobawić!", 6); P.Save();
    }
    void TrayText() { tray.Text = meeting ? "Yoko: tryb spotkania" : Focusing ? "Yoko: skupienie, jeszcze " + FocusMinutes + " min" : "Piesek Yoko"; }

    // ---- szafa: dodatki odblokowują się z poziomem ----
    static readonly String[] WearIds = { "bow", "bowblue", "flowers", "bowgold" }, WearNames = { "Różowa kokardka", "Niebieska kokardka", "Wianek", "Złota kokardka" }; static readonly int[] WearLevel = { 2, 3, 4, 5 };
    void Dress(String id)
    {
        int i = Array.IndexOf(WearIds, id); if (i < 0) return;
        if (P.Level < WearLevel[i]) { if (!P.Sleeping) Say(WearNames[i] + " od poziomu " + WearLevel[i] + "!", 3); return; }
        P.Wear = P.Wear == id ? "" : id; if (P.Sleeping) return;
        if (P.Wear != "") { Say(new[] { "Ładnie mi?", "Pasuje do klapka!", "Pachnie łąką!", "Jestem królewną!" }[i], 3); Burst("heart", 4); }
    }
    String Unlocked(int from, int to) { for (int i = 0; i < WearIds.Length; i++) if (WearLevel[i] > from && WearLevel[i] <= to) return WearNames[i]; return null; }
    bool WearsHat { get { return P.Wear == "flowers"; } } // te zastępują czapkę Mikołaja
    // osobny rysunek przypięty do główki, tak jak czapka: 9 gotowych obrotów co 10 stopni
    void DrawWear(Graphics g, String anim, int f, int s)
    {
        int[][] h; if (P.Wear == "" || anim == "bath" || !heads.TryGetValue(anim, out h) || f >= h.Length || h[f][0] < 0) return;
        bool back = anim == "spin" && f >= 4, mirror = anim == "spin" && (f == 3 || f == 4); if (back && P.Wear == "flowers") return;
        int k = (Math.Max(-60, Math.Min(20, h[f][2])) + 60) / 10, x = (h[f][0] - FW / 2) * s, y = (h[f][1] - 39) * s;
        var st = g.Save(); g.TranslateTransform(x, y); if (mirror) g.ScaleTransform(-1, 1);
        g.DrawImage(src[(P.Lcd ? "lcd_" : "") + "wear_" + P.Wear], new Rectangle(-30 * s, 0, 60 * s, 60 * s), k * 60, 0, 60, 60, GraphicsUnit.Pixel); g.Restore(st);
    }
}
