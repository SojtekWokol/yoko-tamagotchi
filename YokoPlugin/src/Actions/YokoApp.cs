namespace Loupedeck.YokoPlugin
{
    using System;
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
                var candidates = new[]
                {
                    String.IsNullOrEmpty(typeof(YokoApp).Assembly.Location) ? null : Path.Combine(Path.GetDirectoryName(typeof(YokoApp).Assembly.Location), app + ".exe"),
                    Path.Combine(local, "Logi", "LogiPluginService", "Plugins", "YokoTamagotchi", "bin", app + ".exe"),
                    Path.Combine(AppContext.BaseDirectory, app + ".exe"),
                };
                String src = null;
                foreach (var c in candidates)
                {
                    if (c != null && File.Exists(c)) { src = c; break; }
                }

                var dir = Path.Combine(local, app);
                var dst = Path.Combine(dir, app + ".exe");
                if (src != null)
                {
                    try
                    {
                        Directory.CreateDirectory(dir);
                        var s = new FileInfo(src);
                        var d = new FileInfo(dst);
                        if (!d.Exists || d.Length != s.Length || d.LastWriteTimeUtc < s.LastWriteTimeUtc)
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
