// Przypominajki o przerwie i wodzie, ziewanie po nocy, słaba bateria
using System;
using System.Windows.Forms;

partial class PetForm
{
    readonly Rest rest = new Rest(); String due = "", remind = ""; double idleForce = -1, lateCool, yawnLen = 2.6; bool lowSaid;
    double Idle { get { return idleForce >= 0 ? idleForce : Rest.IdleNow(); } }
    bool Busy { get { return Away || Focusing || Seeking || Booming || Leashed || mode == "drag" || mode == "fall" || hop != null || mode == "togift" || mode == "gift" || mode == "treat" || mode == "eat" || mode == "bath" || mode == "remind" || mode == "snatch" || mode == "play" && !solo || mode == "duet"; } }
    // co sekundę
    void CareTick(double sec)
    {
        double idle = Idle; bool here = idle < 60;
        if (meeting || hiddenByGame) sec = Math.Min(sec, 5);
        if (idle >= Rest.Break) due = "";
        var q = rest.Tick(sec, idle, P.CareMin * 60); if (q != "" && !P.NoCare) due = q;
        if (due != "" && here && !Busy) { Remind(due); due = ""; return; }
        if (Busy || !here) return;
        var b = SystemInformation.PowerStatus; bool has = (b.BatteryChargeStatus & (BatteryChargeStatus.NoSystemBattery | BatteryChargeStatus.Unknown)) == 0;
        Battery(has, b.PowerLineStatus == PowerLineStatus.Offline, b.BatteryLifePercent);
        lateCool -= sec; if ((DayTime.Hour >= 23 || DayTime.Hour < 5) && lateCool <= 0 && !P.Sleeping && mode == "idle" && ledge == null) { lateCool = 45 * 60; Yawn("Późno już… idziemy spać?"); }
    }
    void Battery(bool has, bool off, float level)
    {
        if (!has || !off || level > 0.3f) { if (!off || level > 0.3f) lowSaid = false; return; }
        if (level > 0.2f || lowSaid || P.Sleeping || ledge != null) return; lowSaid = true; Yawn("Bateria pada… i ja też!");
    }
    void Yawn(String words) { if (words != null) Say(words, 4); Mode("yawn", yawnLen); }

    // przychodzi do kursora z przypomnieniem; klik = zrobione, brak reakcji = odchodzi bez wyrzutów
    void Remind(String what)
    {
        remind = what; Calm(); if (ledge != null) HopDown(); target = Ground(Cursor.Position.X); Mode("remind", 25); remindAt = -1;
    }
    double remindAt;
    void BehaveRemind(double dt)
    {
        double d = target - x, sp = 120 * S * dt;
        if (remindAt < 0)
        {
            if (Math.Abs(d) > sp) { left = d < 0; x += Math.Sign(d) * sp; modeT = Math.Min(modeT, 20); return; }
            x = target; remindAt = t; modeT = 0; int h = (int)Math.Round(rest.Work / 3600);
            Say(remind == "water" ? "Napij się wody! I kliknij mnie!" : rnd.Next(2) == 0 && h >= 1 ? (h == 1 ? "Godzina pracy! Wstań na chwilę!" : h + (h < 5 ? " godziny" : " godzin") + " pracy! Wstań!") : "Wstań i popatrz w dal!", 24); return;
        }
        if (modeT > modeLen) { say = null; Mode("idle", Pause()); }
    }
    void Reminded()
    {
        if (remind == "stand") rest.Rested(); else rest.Drink = 0; Say(remind == "water" ? "Zdrówko! Chlup!" : "Brawo! Oczka dziękują!", 3); Burst("heart", 6); P.Add(0, 8, 0, 0); Good("care"); Mode("happy", 1.32); P.Save();
    }
    String CareAnim(out int f)
    {
        if (mode == "yawn") { f = Loop(Math.Min(modeT, yawnLen - .01), 0, .5, 1, .25, 2, .4, 3, .7, 4, .25, 5, .5); return "yawn"; }
        if (remindAt < 0) { f = (int)(modeT * 13) % 6; return "walk"; }
        f = modeT < .3 ? 0 : modeT < .55 ? 1 : modeT < .8 ? 2 : modeT > modeLen - .4 ? 5 : Loop(modeT, 3, 1.2, 4, .25, 3, .3, 4, .25); return "paw";
    }
    void ToggleCare() { P.NoCare = !P.NoCare; if (P.NoCare) due = ""; else { rest.Rested(); rest.Drink = 0; } if (!P.Sleeping) Say(P.NoCare ? "Dobra, nie przypominam." : "Będę pilnować przerw!", 3); }
}
