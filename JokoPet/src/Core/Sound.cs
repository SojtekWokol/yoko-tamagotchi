// Ciche dźwięki z zasobów programu. Naraz gra jeden; ważniejszy (np. szczeknięcie ze strachu) przerywa mniej ważny.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

static class Sound
{
    [DllImport("winmm.dll", SetLastError = true)] static extern bool PlaySound(IntPtr data, IntPtr mod, uint flags);
    static readonly Dictionary<String, KeyValuePair<IntPtr, int>> clips = new Dictionary<String, KeyValuePair<IntPtr, int>>(); // pamięć musi zostać na miejscu, dopóki gra
    static int until, rank; public static int Played; public static String Last = "";

    public static void Play(String name, int priority)
    {
        int now = Environment.TickCount; if (now - until < 0 && priority < rank) return;
        KeyValuePair<IntPtr, int> c;
        if (!clips.TryGetValue(name, out c))
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name + ".wav"))
            {
                if (s == null) return; var b = new byte[s.Length]; s.Read(b, 0, b.Length);
                var p = Marshal.AllocHGlobal(b.Length); Marshal.Copy(b, 0, p, b.Length); clips[name] = c = new KeyValuePair<IntPtr, int>(p, (b.Length - 44) * 1000 / 44100);
            }
        if (PlaySound(c.Key, IntPtr.Zero, 1 | 2 | 4)) { until = now + c.Value; rank = priority; Played++; Last = name; } // ASYNC | NODEFAULT | MEMORY
    }
    public static void Stop() { PlaySound(IntPtr.Zero, IntPtr.Zero, 0); until = Environment.TickCount; }
}
