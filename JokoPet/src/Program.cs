// Start programu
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

static class Program
{
    public static String PipeName = "JokoPet";
    [STAThread]
    static void Main(String[] args)
    {
        String cmd = null, save = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JokoPet", "joko.txt"); bool debug = false;
        foreach (var a in args) { if (a.StartsWith("--cmd=")) cmd = a.Substring(6); if (a.StartsWith("--save=")) save = a.Substring(7); if (a == "--debug") { debug = true; PipeName = "JokoPetTest"; } }
        bool first;
        using (var mx = new Mutex(true, PipeName + "_single", out first))
        {
            if (!first)
            {
                try
                {
                    using (var c = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut))
                    {
                        c.Connect(2000); var b = Encoding.UTF8.GetBytes((cmd ?? "show") + "\n"); c.Write(b, 0, b.Length);
                        var line = new StreamReader(c).ReadLine(); if (debug) File.WriteAllText(save + ".state", line ?? "");
                    }
                }
                catch (Exception) { }
                return;
            }
            W.SetProcessDPIAware(); Application.EnableVisualStyles();
            var pet = new Pet(save); var f = new PetForm(pet, debug);
            if (cmd != null) f.Shown += delegate { f.Exec(cmd); };
            SystemEvents.SessionEnding += delegate { pet.Save(); };
            Application.Run(f); pet.Save();
        }
    }
}
