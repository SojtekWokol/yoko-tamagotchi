// Zabawki Yoko: piłka, jeżyk, długi jeż i ukochany niebieski klapek z futerkiem
using System;

partial class PetForm
{
    // id = końcówka nazwy animacji (play_slipper, carry_slipper…), Weight = jak często sama ją wybiera
    class Toy { public String Id, Name, Cheer; public double Weight; }
    static readonly Toy[] Toys =
    {
        new Toy { Id = "slipper", Name = "Klapek", Cheer = "Mój klapek!", Weight = 50 },
        new Toy { Id = "hedgehog", Name = "Jeżyk", Cheer = "Jeżyk!", Weight = 20 },
        new Toy { Id = "long", Name = "Długi jeż", Cheer = "Dłuuugi jeż!", Weight = 18 },
        new Toy { Id = "ball", Name = "Piłka", Cheer = "Piłka!", Weight = 12 },
    };
    String toy = "slipper", sleepToy = "";

    String PickToy()
    {
        double sum = 0; foreach (var k in Toys) sum += k.Weight;
        double r = rnd.NextDouble() * sum; foreach (var k in Toys) if ((r -= k.Weight) < 0) return k.Id;
        return "slipper";
    }
    static Toy FindToy(String id) { foreach (var k in Toys) if (k.Id == id) return k; return null; }
    String With(String anim) { return toy == "ball" ? anim : anim + "_" + toy; }

    // z czym zasypia: najczęściej z głową na klapku
    String PickSleepToy() { double r = rnd.NextDouble(); return r < 0.5 ? "slipper" : r < 0.75 ? "hedgehog" : ""; }

    // zabawa wybraną zabawką; klapka nigdy nie odmawia
    void Play(String want)
    {
        if (mode == "drag" || mode == "fall") return;
        if (P.Energy < 12) { Say("Oczka mi się kleją…", 2.5); return; }
        if (mode == "play" && (want == null || want == toy)) return;
        accepted = mode == "ask";
        String next = want ?? (accepted ? toy : PickToy());
        if (mode != "ask" && mode != "play" && next != "slipper" && Refuses(P.Fun)) return;
        Wake(); toy = next; Reward(P.Fun); Say(FindToy(toy).Cheer, 2); Mode("play", 7);
    }
}
