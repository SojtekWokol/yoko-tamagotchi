// Liczy, jak długo ktoś pracuje bez przerwy. Wie tylko, kiedy ostatnio ruszyła się mysz albo klawiatura, nigdy co było pisane.
using System;
using System.Runtime.InteropServices;

class Rest
{
    [StructLayout(LayoutKind.Sequential)] struct LASTINPUT { public int Size; public uint Time; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUT i);
    public static double IdleNow() { var i = new LASTINPUT { Size = 8 }; return GetLastInputInfo(ref i) ? unchecked((uint)Environment.TickCount - i.Time) / 1000.0 : 0; }

    public const double Break = 5 * 60, Water = 90 * 60;
    public double Work, Told, Drink;    // sekundy: ciągła praca, praca przy ostatnim przypomnieniu, od ostatniej wody
    // zwraca "", "stand" albo "water"; każde przypomnienie pada raz na swój odstęp
    public String Tick(double sec, double idle, double every)
    {
        if (idle >= Break || sec > Break) { Work = Told = 0; return ""; }
        Work += sec; Drink += sec;
        if (Work - Told >= every) { Told = Work; return "stand"; }
        if (Drink >= Water) { Drink = 0; return "water"; }
        return "";
    }
    public void Rested() { Work = Told = 0; }
}
