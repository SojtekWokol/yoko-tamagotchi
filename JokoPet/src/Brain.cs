// Własne życie Yoko: co robi, kiedy nikt jej nie dotyka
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

partial class PetForm
{
    int zoom; bool accepted, called, cheered, napAfter, greetAfter; double calmUntil; double napT, watchT, barkCool = 30, refuseCool; bool found;

    // Szanse zachowań zależą od charakteru, potrzeb i pory dnia
    List<KeyValuePair<String, double>> Weights()
    {
        var T = P.T; double active = (100 - T.Lazy) / 100, m = DayTime.Night ? 0.35 : DayTime.Evening ? 0.75 : DayTime.Morning ? 1.4 : 1;
        var w = new List<KeyValuePair<String, double>>(); Action<String, double> a = (k, v) => { if (v > 0) w.Add(new KeyValuePair<String, double>(k, v)); };
        if (ledge != null) { LedgeWeights(a, m); return w; }
        a("window", P.Energy > 25 && Others().Count > 0 ? (6 + 12 * active + T.Curious * 0.06) * m : 0); // spacer po okienkach
        a("walk", 18 + 20 * active);
        a("rest", 8 + T.Lazy * 0.25);
        a("sniff", (6 + T.Curious * 0.3) * m);
        double fd = P.B.Fav == "dig" ? 2 : 1, fr = P.B.Fav == "run" ? 2 : 1, fb = P.B.Fav == "ball" ? 2 : 1; // ulubiona zabawa dwa razy częściej
        if (P.B.PlaysYesterday >= 2 || P.B.LongNoPlay) fb *= 1.5;
        if (P.B.Step >= 4) fb *= 1.5;
        a("dig", (2 + T.Curious * 0.12) * m * fd);
        a("tag", cat != null && P.Energy > 30 ? 5 * active * m : 0); // berek z kotkiem
        a("duet", cat != null && cat.Visible && !CatBusy ? 9 * m : 0);          // coś razem z Rudzikiem
        a("flakes", Snowing ? 12 * m : 0);
        a("walkies", P.Energy > 35 && Idle < 60 ? 1.5 * m : 0);                       // zaprasza na spacer
        if (SeasonPlay != "" && SeasonPlay != "flakes") a(SeasonPlay, Raining ? 0 : 5 * m); // motylek, basenik albo liście
        a("yawn", P.Energy < 45 || DayTime.Night ? 4 : 0);
        a("mud", !P.NoPranks && mudCool <= 0 && P.Clean < 70 && Idle < 300 ? 4 * m : 0);
        a("snatch", CanSnatch ? 6 : 0);
        a("spin", Skill("spin") == Lessons ? 3 : 0); a("dead", Skill("dead") == Lessons ? 1.5 : 0);
        a("zoom", P.Energy > 45 ? 14 * active * m * fr : 0);
        a("carry", P.Fun < 75 && P.Energy > 20 ? T.Social * 0.2 * m * fb : 0);
        a("toy", P.Energy > 20 ? (10 + 14 * active + (100 - P.Fun) * 0.15) * m : 0); // sama bierze zabawkę i się nią zajmuje
        a("peek", HasPresent && !P.ToysAway ? 6 : 0); // ciekawe, co jest pod choinką
        a("visit", P.B.Step >= 2 ? T.Social * 0.15 * m : 0); // od progu "Przywiązana" sama przychodzi
        a("paw", P.B.Step >= 4 ? 5 : 0);
        a("nap", P.Energy < 85 ? T.Lazy * (DayTime.Night ? 0.9 : DayTime.Evening ? 0.3 : P.Energy < 45 ? 0.25 : 0.04) : 0);
        return w;
    }
    String Choose()
    {
        var w = Weights(); double sum = 0; foreach (var k in w) sum += k.Value;
        double r = rnd.NextDouble() * sum; foreach (var k in w) if ((r -= k.Value) < 0) return k.Key;
        return "walk";
    }

    void Start(String what)
    {
        var wa = Work; zoom = 0; called = cheered = napAfter = greetAfter = false;
        if (Focusing && ledge == null) { GoSleep(0); return; }
        if (StartLedge(what)) return;
        switch (what)
        {
            case "rest": if (HasBed && Math.Abs(bed.X - x) > Cell / 2 && rnd.Next(5) < 2) { target = Clamp(bed.X); Mode("walk", 1e9); break; } // poleżeć na swoim
                Mode("idle", 15 + rnd.NextDouble() * 20); break;
            case "sniff": target = Clamp(x + (rnd.Next(2) * 2 - 1) * (2 + rnd.NextDouble() * 3) * Cell); Mode("sniff", 1e9); break;
            case "dig": found = rnd.NextDouble() < 0.35; Mode("dig", 5); break;
            case "bark": Fright(); break;
            case "duet": StartDuet(PickDuet()); if (mode != "duet") Mode("idle", Pause()); break;
            case "tag": PlayTag(); if (mode != "tag") Mode("idle", Pause()); break;
            case "flakes": caught = 0; Say("Płatki!", 2); Mode("flakes", 1.32 * 4); break;
            case "walkies": Say("Spacer? Kliknij mnie!", 6); offerUntil = t + 7; Mode("greet", 0); break;
            case "pool": case "leaves": case "butterfly": StartSeason(what); break;
            case "yawn": Yawn(null); break;
            case "mud": StartMud(); break;
            case "snatch": StartSnatch(); break;
            case "spin": case "dead": DoTrick(what); break;
            case "zoom": zoom = 2 + rnd.Next(3); target = ZoomTarget(); Say("Wrrruuum!", 2); Mode("run", 1e9); break;
            case "carry": Fetch(PickToy(), "ask"); break;
            case "toy": Fetch(PickToy(), "wander"); break;
            case "ask": Say(toy == "slipper" ? "Mam klapka! Pobawisz się?" : "Pobawisz się?", 4); Mode("ask", 9); break;
            case "peek": target = Clamp(present.X - (present.X < x ? -1 : 1) * 27 * S); Say(Season.GiftTime ? "Mogę już otworzyć? Kliknij!" : "Co tam jest…?", 3.5); Mode("sniff", 1e9); break;
            case "visit": greetAfter = true; target = Clamp(Cursor.Position.X); Mode("walk", 1e9); break;
            case "greet": case "belly": case "paw": Mode(what, 0); break;
            case "nap": // ufna Yoko woli zasypiać blisko kursora
                if (P.B.Step >= 3 && Math.Abs(Cursor.Position.X - x) > Cell && rnd.Next(4) == 0) { napAfter = true; target = Clamp(Cursor.Position.X); Mode("walk", 1e9); break; }
                Nap(); break;
            case "napnow": GoSleep((DayTime.Night ? 30 : 8) * 60 * (1 + rnd.NextDouble())); break;
            case "stretch": Mode("stretch", 2.3); break;
            default: target = Whole(x + (rnd.NextDouble() - 0.5) * wa.Width * 0.5); Mode("walk", 1e9); break;
        }
    }
    double ZoomTarget() { var wa = Work; double d = Cell * (4 + rnd.NextDouble() * 5); return Whole(x > wa.Left + wa.Width / 2 ? x - d : x + d); }
    double Whole(double v) { return ledge != null ? Clamp(v) : Desk.Inside(Clamp(v), Cell * 0.5); } // nie staje na styku monitorów
    void Nap() { Start("napnow"); }

    // miła chwila + ewentualny nowy próg więzi (każdy ogłaszany tylko raz)
    void Good(String kind)
    {
        int s = P.B.Good(kind); if (s == 0) return;
        Say(s == 4 ? "Jesteśmy najlepszymi przyjaciółmi!" : "Nowa więź: " + Bond.Names[s] + "!", 5); Burst("heart", 10);
    }
    String PetReaction(bool fresh)
    {
        if (fresh && P.B.Step >= 1) return "greet";
        double r = rnd.NextDouble();
        return P.B.Step >= 4 && r < 0.25 ? "paw" : P.B.Step >= 3 && r < 0.55 ? "belly" : "pet";
    }
    // powrót po przerwie: im dłuższa, tym większa radość, nigdy wyrzuty
    void Welcome(double hours)
    {
        int w = Bond.Welcome(hours); if (w == 0) return; EndSeek();
        P.Sleeping = false; Mode("greet", w == 2 ? 3.6 : 1.8); Burst("heart", w == 2 ? 10 : 4);
        Say(w == 1 ? "O, hej!" : P.B.Step >= 4 ? "To Ty! To Ty!" : "Jesteś! Nareszcie!", 3.5); fetchAfter = w == 2;
    }
    bool fetchAfter;

    void Bark(String s) { Say(s, 1.6); Mode("bark", 1.7); }
    double Pause() { return 6 + rnd.NextDouble() * (8 + P.T.Lazy * 0.2); }

    // koniec chodzenia albo biegu
    void Arrived()
    {
        if (mode != "run") { if (napAfter) { napAfter = false; planNap = (DayTime.Night ? 30 : 8) * 60 * (1 + rnd.NextDouble()); sleepToy = ""; Doze(); } else if (greetAfter) { greetAfter = false; Mode("greet", 0); Burst("heart", 2); } else Mode("idle", Pause()); return; }
        if (zoom > 0 && --zoom > 0) { target = ZoomTarget(); Mode("run", 1e9); return; }
        if (called) { called = false; P.B.Played("run"); Good("run"); }
        Burst("heart", 3); Mode("happy", 1.32);
    }

    // upartość: czasem odmówi zabawy albo przyjścia, ale nigdy dwa razy z rzędu i nie wtedy, gdy się nudzi
    bool Refuses(double fun)
    {
        if (t < refuseCool || fun < 40 || P.Sleeping || rnd.NextDouble() > P.T.Stubborn * 0.003) return false;
        refuseCool = t + 120; Say(rnd.Next(2) == 0 ? "Nie chce mi się…" : "Hmpf. Za chwilę.", 2.5); return true;
    }

    // kursor kręci się tuż obok: Yoko patrzy na niego i zaprasza do zabawy
    bool WatchCursor(double dt)
    {
        var c = Cursor.Position; double dx = c.X - x, dy = c.Y - (Work.Bottom + y - Cell / 2);
        if (t < barkCool || Math.Abs(dx) < Cell * 0.45 || Math.Abs(dx) > Cell * 1.6 || Math.Abs(dy) > Cell * 0.9) { watchT = 0; return false; }
        if ((watchT += dt) < 1.2) return false;
        watchT = 0; barkCool = t + 150 - P.T.Social; left = dx < 0; Say(rnd.Next(2) == 0 ? "Hm?" : "Bawimy się?", 2); Mode("stretch", 2.3); return true;
    }

    void BehaveNew(double dt)
    {
        switch (mode)
        {
            case "sniff": case "carry": case "tobed":
                if (GoingToSleep) { if (!HasBed) { Doze(); break; } target = Clamp(bed.X); }
                double sp = (mode == "sniff" ? 14 : bringBack ? 90 : GoingToSleep && Math.Abs(target - x) > 2 * Cell ? 90 : 34) * S * dt, d = target - x; if (Math.Abs(d) > 1) left = d < 0;
                if (Math.Abs(d) > sp) { x += Math.Sign(d) * sp; break; }
                x = target;
                if (mode != "sniff") Delivered();
                else if (rnd.NextDouble() < P.T.Curious * 0.004) Start("dig");
                else Mode("idle", Pause());
                break;
            case "dig":
                if (modeT > 1 && modeT < modeLen - 0.6 && (partT -= dt) <= 0)
                { partT = 0.18; int k = left ? 1 : -1; parts.Add(new Particle { Kind = "dirt", X = -k * Cell * 0.1, Y = -Cell * 0.08, Vx = k * (60 + rnd.Next(80)), Vy = -70 - rnd.Next(60), Max = 0.7 }); }
                if (modeT > modeLen)
                {
                    P.Add(0, found ? 12 : 3, -1, -4);
                    if (found && rnd.Next(2) == 0) { Treasure(null); Mode("happy", 1.32); break; }
                    if (found) { parts.Add(new Particle { Kind = "bone", X = 0, Y = -Cell * 0.8, Vy = -18, Max = 2 }); Say("Kość! Moja!", 2.5); Mode("happy", 1.32); }
                    else { Say("Nic tu nie ma…", 2); Mode("idle", Pause()); }
                }
                break;
            case "ask": if (modeT > modeLen) { Say("Phi. To nie.", 2); Mode("idle", Pause()); } break;
            default:
                if (modeT > modeLen) { if (mode == "greet" && fetchAfter) { fetchAfter = false; Start("carry"); } else Mode("idle", Pause()); }
                break;
        }
    }

    // każda zabawka ma własny rytm
    int PlayFrame()
    {
        if (toy == "slipper") return Loop(modeT, 0, .35, 1, .16, 2, .16, 1, .16, 2, .16, 3, .4, 2, .16, 3, .4, 4, .6);  // skubie i ciągnie futerko
        if (toy == "hedgehog") return Loop(modeT, 0, .3, 1, .25, 2, .2, 3, .12, 4, .12, 3, .12, 4, .12, 3, .12, 4, .12, 5, .6); // potrząsa
        if (toy == "deer") return Loop(modeT, 0, .35, 1, .25, 2, .13, 3, .13, 2, .13, 3, .13, 2, .13, 3, .13, 4, .3, 5, .7); // potrząsa i podrzuca
        return Loop(modeT, 0, .35, 1, .2, 2, .18, 3, .18, 4, .18, 3, .18, 2, .18, 1, .2, 5, .9);  // macha w górę i w dół
    }

    String AnimNew(out int f)
    {
        switch (mode)
        {
            case "carry": f = (int)(modeT * 10) % 6; return With("carry");
            case "greet": f = Loop(modeT, 0, .2, 1, .2, 2, .22, 3, .5, 4, .25, 5, .43); return "greet";
            case "belly": f = modeT < .25 ? 0 : modeT < .5 ? 1 : modeT < .8 ? 2 : modeT > modeLen - .5 ? 5 : Loop(modeT, 3, .4, 4, .4); return "belly";
            case "paw": f = modeT < .3 ? 0 : modeT < .55 ? 1 : modeT < .8 ? 2 : modeT > modeLen - .4 ? 5 : Loop(modeT, 3, .7, 4, .25); return "paw";
            case "ask": f = toy == "slipper" ? Loop(modeT, 0, .7, 4, .9) : Loop(modeT, 0, .7, 5, .9); return With("play");
            case "sniff": f = 1 + (int)(modeT * 6) % 5; return "sniff";
            case "stretch": f = Loop(Math.Min(modeT, 2.29), 0, .3, 1, .25, 2, .5, 3, .75, 4, .25, 5, .3); return "stretch";
            case "dig": f = modeT < 0.35 ? 0 : modeT < 0.7 ? 1 : modeT > modeLen - 0.5 ? 5 : modeT < modeLen * 0.5 ? Loop(modeT, 2, .13, 1, .13) : Loop(modeT, 3, .13, 4, .13); return "dig";
        }
        f = Loop(Math.Min(modeT, 1.69), 0, .12, 1, .1, 2, .2, 3, .16, 1, .1, 4, .22, 3, .16, 5, .7); return "bark";
    }

    // tylko test: rozkład 20 tys. losowań
    void Simulate()
    {
        var n = new SortedDictionary<String, int>(); for (int i = 0; i < 20000; i++) { var c = Choose(); int v; n.TryGetValue(c, out v); n[c] = v + 1; }
        var s = "godz " + DayTime.Hour + " lazy " + P.T.Lazy.ToString("0") + ":"; foreach (var k in n) s += " " + k.Key + "=" + (k.Value / 200.0).ToString("0.0") + "%";
        int no = 0; for (int i = 0; i < 5000; i++) { refuseCool = 0; if (Refuses(80)) no++; }
        refuseCool = 0; int hungry = 0; for (int i = 0; i < 1000; i++) if (Refuses(30)) hungry++;
        File.AppendAllText(Path.Combine(Path.GetTempPath(), "yoko_sim.txt"), s + " | odmowy " + (no / 50.0).ToString("0.0") + "%, gdy sie nudzi " + hungry + "\r\n"); say = null;
    }
}
