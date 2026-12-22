// Kiedy są święta: sama choinka od 6 grudnia do 6 stycznia, prezent do otwarcia od Wigilii
using System;

static class Season
{
    public static DateTime? Force;       // tylko testy
    public static DateTime Now { get { return Force ?? DateTime.Now; } }
    public static bool Xmas { get { var d = Now; return d.Month == 12 && d.Day >= 6 || d.Month == 1 && d.Day <= 6; } }
    public static bool GiftTime { get { var d = Now; return d.Month == 12 && d.Day >= 24 || d.Month == 1 && d.Day <= 6; } }
}
