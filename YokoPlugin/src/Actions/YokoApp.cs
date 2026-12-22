namespace Loupedeck.YokoPlugin
{
    using System;
    using System.Diagnostics;
    using System.IO;

    // Uruchamianie aplikacji JokoPet dołączonej do wtyczki
    internal static class YokoApp
    {
        private static readonly Object StartLock = new Object();

        // Usługa Logi ładuje wtyczkę z pamięci, więc Assembly.Location bywa puste:
        // szukamy JokoPet.exe w folderze instalacji wtyczki i kopiujemy go do
        // %LOCALAPPDATA%\JokoPet, żeby działający program nie blokował aktualizacji wtyczki.
        internal static String PrepareExe(String app)
        {
            lock (StartLock)
            {
                var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var src = FindSource(app);
                var dir = Path.Combine(local, app);
                var dst = Path.Combine(dir, app + ".exe");
                if (src != null)
                {
                    try
                    {
                        Directory.CreateDirectory(dir);
                        var s = new FileInfo(src);
                        var d = new FileInfo(dst);
                        if (Differs(s, d))
                        {
                            File.Copy(src, dst, true);
                        }
                    }
                    catch (Exception ex)
                    {
                        PluginLog.Warning(ex, $"Cannot copy {app}.exe");
                    }
                }

                if (File.Exists(dst)) return dst;
                return src ?? throw new FileNotFoundException($"{app}.exe not found", dst);
            }
        }

        private static String FindSource(String app)
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var own = typeof(YokoApp).Assembly.Location;
            var candidates = new[]
            {
                String.IsNullOrEmpty(own) ? null : Path.Combine(Path.GetDirectoryName(own), app + ".exe"),
                Path.Combine(local, "Logi", "LogiPluginService", "Plugins", "YokoTamagotchi", "bin", app + ".exe"),
                Path.Combine(AppContext.BaseDirectory, app + ".exe"),
            };
            foreach (var c in candidates) if (c != null && File.Exists(c)) return c;
            return null;
        }

        private static Boolean Differs(FileInfo src, FileInfo dst) => !dst.Exists || dst.Length != src.Length || dst.LastWriteTimeUtc < src.LastWriteTimeUtc;

        // Czy działa starsza kopia uruchomiona przez wtyczkę (programów uruchomionych skądinąd nie ruszamy)
        internal static Boolean IsOutdated(String app, out Process running)
        {
            running = null;
            var src = FindSource(app);
            var dst = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), app, app + ".exe");
            if (src == null || !Differs(new FileInfo(src), new FileInfo(dst))) return false;
            foreach (var p in Process.GetProcessesByName(app))
            {
                try { if (String.Equals(p.MainModule?.FileName, dst, StringComparison.OrdinalIgnoreCase)) { running = p; return true; } }
                catch (Exception) { /* proces innego użytkownika */ }
            }
            return false;
        }

        public static BitmapImage Icon(String name, PluginImageSize size)
        {
            var img = PluginResources.ReadImage(name + ".png");
            using var bb = new BitmapBuilder(size);
            bb.Clear(BitmapColor.Black);
            bb.SetBackgroundImage(img, true);
            return bb.ToImage();
        }
    }
}
