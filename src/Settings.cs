using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace SteamStudio
{
    internal sealed class Settings
    {
        public static readonly string AppDataDir = ResolveAppData();
        public static readonly string DataDir = ResolveDataDir();

        public static string ConfigPath { get { return Path.Combine(DataDir, "settings.ini"); } }
        public static string BackgroundFile { get { return Path.Combine(DataDir, "background.jpg"); } }

        public string BackgroundPath = "";
        public int PresetIndex = 0;
        public Color Accent = ThemeRenderer.DefaultAccent;
        public int Overlay = 42;
        public bool CoversEnabled = true;
        public bool AutoStart = true;
        public bool InterfaceEnabled = true;
        public int InterfaceStyle = 0;
        public int InterfacePort = 27333;
        public bool SteamAutostartManaged = false;
        public string SteamAutostartOriginal = "";
        public string SelectedAppId = "0";
        public bool FirstRun = true;

        private static string ResolveAppData()
        {
            var path = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (string.IsNullOrWhiteSpace(path)) path = Environment.GetEnvironmentVariable("APPDATA");
            if (string.IsNullOrWhiteSpace(path))
                path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "Roaming");
            return Path.Combine(path, "Steam Studio");
        }

        private static string ResolveDataDir()
        {
            var candidates = new[]
            {
                AppDataDir,
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data"),
                Path.Combine(Path.GetTempPath(), "Steam Studio")
            };

            foreach (var dir in candidates)
            {
                try
                {
                    Directory.CreateDirectory(dir);
                    var probe = Path.Combine(dir, ".write-test");
                    File.WriteAllText(probe, "ok");
                    File.Delete(probe);
                    return dir;
                }
                catch { }
            }
            return Path.GetTempPath();
        }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (!File.Exists(ConfigPath)) return s;
                foreach (var raw in File.ReadAllLines(ConfigPath, Encoding.UTF8))
                {
                    if (string.IsNullOrWhiteSpace(raw) || raw.StartsWith("#")) continue;
                    int idx = raw.IndexOf('=');
                    if (idx <= 0) continue;
                    var key = raw.Substring(0, idx).Trim();
                    var val = raw.Substring(idx + 1).Trim();
                    switch (key)
                    {
                        case "background": s.BackgroundPath = val; break;
                        case "preset": s.PresetIndex = ParseInt(val, 0); break;
                        case "accent": s.Accent = Color.FromArgb(ParseInt(val, ThemeRenderer.DefaultAccent.ToArgb())); break;
                        case "overlay": s.Overlay = Math.Max(0, Math.Min(80, ParseInt(val, 42))); break;
                        case "covers": s.CoversEnabled = val == "1"; break;
                        case "autostart": s.AutoStart = val == "1"; break;
                        case "interface": s.InterfaceEnabled = val == "1"; break;
                        case "uistyle": s.InterfaceStyle = Math.Max(0, Math.Min(3, ParseInt(val, 0))); break;
                        case "uiport": s.InterfacePort = ParseInt(val, 27333); break;
                        case "steammanaged": s.SteamAutostartManaged = val == "1"; break;
                        case "steamrun": s.SteamAutostartOriginal = val; break;
                        case "game": s.SelectedAppId = val; break;
                        case "firstrun": s.FirstRun = val == "1"; break;
                    }
                }
            }
            catch { }
            if (s.PresetIndex < 0 || s.PresetIndex > 4) s.PresetIndex = 0;
            return s;
        }

        private static int ParseInt(string s, int fallback)
        {
            int v;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                var sb = new StringBuilder();
                sb.AppendLine("# Steam Studio settings");
                sb.AppendLine("background=" + BackgroundPath);
                sb.AppendLine("preset=" + PresetIndex.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("accent=" + Accent.ToArgb().ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("overlay=" + Overlay.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("covers=" + (CoversEnabled ? "1" : "0"));
                sb.AppendLine("autostart=" + (AutoStart ? "1" : "0"));
                sb.AppendLine("interface=" + (InterfaceEnabled ? "1" : "0"));
                sb.AppendLine("uistyle=" + InterfaceStyle.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("uiport=" + InterfacePort.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("steammanaged=" + (SteamAutostartManaged ? "1" : "0"));
                sb.AppendLine("steamrun=" + (SteamAutostartOriginal ?? ""));
                sb.AppendLine("game=" + SelectedAppId);
                sb.AppendLine("firstrun=" + (FirstRun ? "1" : "0"));
                File.WriteAllText(ConfigPath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
        }

        public string ImportBackground(string sourcePath)
        {
            Directory.CreateDirectory(DataDir);
            using (var bmp = ThemeRenderer.LoadBackground(sourcePath, 2560))
            {
                ThemeRenderer.SaveJpeg(bmp, BackgroundFile, 92);
            }
            BackgroundPath = BackgroundFile;
            PresetIndex = -1;
            Save();
            return BackgroundPath;
        }
    }
}