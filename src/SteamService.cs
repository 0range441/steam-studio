using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace SteamStudio
{
    internal sealed class SteamGame
    {
        public string AppId;
        public string Name;
        public string InstallDir;
        public string ManifestPath;
        public int StateFlags;

        public override string ToString()
        {
            return Name;
        }
    }

    internal sealed class SteamAccount
    {
        public string Id;
        public string GridPath;
        public bool Writable = true;
    }

    internal sealed class SteamService
    {
        public string SteamPath = "";
        public readonly List<SteamAccount> Accounts = new List<SteamAccount>();
        public readonly List<SteamGame> Games = new List<SteamGame>();
        public string Error = "";

        public bool Found
        {
            get { return !string.IsNullOrEmpty(SteamPath) && File.Exists(Path.Combine(SteamPath, "steam.exe")); }
        }

        public bool IsRunning
        {
            get
            {
                try { return Process.GetProcessesByName("steam").Length > 0; }
                catch { return false; }
            }
        }

        public void Detect()
        {
            Error = "";
            SteamPath = "";
            Accounts.Clear();
            Games.Clear();

            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (key != null)
                    {
                        var path = key.GetValue("SteamPath") as string;
                        if (!string.IsNullOrWhiteSpace(path)) SteamPath = path.Replace('/', '\\');
                    }
                }
            }
            catch { }

            if (!Found)
            {
                foreach (var p in new[]
                {
                    @"C:\Program Files (x86)\Steam",
                    @"C:\Program Files\Steam",
                    @"D:\Steam",
                    @"E:\Steam"
                })
                {
                    if (File.Exists(Path.Combine(p, "steam.exe"))) { SteamPath = p; break; }
                }
            }

            if (!Found)
            {
                Error = "Steam не найден. Установи Steam или запусти клиент хотя бы раз.";
                return;
            }

            ScanAccounts();
            ScanGames();
            if (Games.Count == 0) Error = "Не удалось найти установленные игры в библиотеке Steam.";
        }

        private void ScanAccounts()
        {
            var userdata = Path.Combine(SteamPath, "userdata");
            var active = GetActiveAccountId();
            if (Directory.Exists(userdata))
            {
                foreach (var dir in Directory.GetDirectories(userdata))
                {
                    var id = Path.GetFileName(dir);
                    if (!Regex.IsMatch(id, @"^\d+$")) continue;
                    var grid = Path.Combine(dir, "config", "grid");
                    try
                    {
                        Directory.CreateDirectory(grid);
                        Accounts.Add(new SteamAccount { Id = id, GridPath = grid });
                    }
                    catch
                    {
                        Accounts.Add(new SteamAccount { Id = id, GridPath = grid, Writable = false });
                    }
                }
            }

            if (!string.IsNullOrEmpty(active) && Accounts.All(a => a.Id != active))
            {
                var grid = Path.Combine(userdata, active, "config", "grid");
                try
                {
                    Directory.CreateDirectory(grid);
                    Accounts.Add(new SteamAccount { Id = active, GridPath = grid });
                }
                catch { }
            }

            Accounts.Sort((a, b) => string.Compare(b.Id, a.Id, StringComparison.Ordinal));
        }

        private string GetActiveAccountId()
        {
            try
            {
                string autoLogin = "";
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (key != null) autoLogin = (key.GetValue("AutoLoginUser") as string) ?? "";
                }
                var file = Path.Combine(SteamPath, "config", "loginusers.vdf");
                if (!File.Exists(file)) return "";
                var text = File.ReadAllText(file);
                string bestId = "";
                long bestTime = -1;
                foreach (Match m in Regex.Matches(text, @"""(\d{17})""\s*\{(.*?)\}", RegexOptions.Singleline))
                {
                    var id64 = m.Groups[1].Value;
                    var body = m.Groups[2].Value;
                    var acc = Regex.Match(body, @"""AccountName""\s+""([^""]+)""");
                    var ts = Regex.Match(body, @"""timestamp""\s+""(\d+)""");
                    long time = 0;
                    if (ts.Success) long.TryParse(ts.Groups[1].Value, out time);
                    if (!string.IsNullOrEmpty(autoLogin) && acc.Success && string.Equals(acc.Groups[1].Value, autoLogin, StringComparison.OrdinalIgnoreCase))
                        return ToAccountId(id64);
                    if (time > bestTime) { bestTime = time; bestId = id64; }
                }
                if (!string.IsNullOrEmpty(bestId)) return ToAccountId(bestId);
            }
            catch { }
            return "";
        }

        private static string ToAccountId(string id64)
        {
            long value;
            if (!long.TryParse(id64, out value)) return "";
            return (value - 76561197960265728L).ToString();
        }

        private void ScanGames()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var roots = new List<string>();
            AddRoot(roots, SteamPath);

            var foldersFile = Path.Combine(SteamPath, "steamapps", "libraryfolders.vdf");
            if (File.Exists(foldersFile))
            {
                try
                {
                    var text = File.ReadAllText(foldersFile);
                    foreach (Match m in Regex.Matches(text, @"""path""\s+""([^""]+)"""))
                    {
                        var p = m.Groups[1].Value.Replace(@"\\", @"\").Replace('/', '\\');
                        AddRoot(roots, p);
                    }
                }
                catch { }
            }

            foreach (var root in roots)
            {
                var apps = Path.Combine(root, "steamapps");
                if (!Directory.Exists(apps)) continue;
                string[] manifests;
                try { manifests = Directory.GetFiles(apps, "appmanifest_*.acf"); }
                catch { continue; }

                foreach (var file in manifests)
                {
                    try
                    {
                        var text = File.ReadAllText(file);
                        var app = Regex.Match(text, @"""appid""\s+""(\d+)""");
                        var name = Regex.Match(text, @"""name""\s+""([^""]+)""");
                        var dir = Regex.Match(text, @"""installdir""\s+""([^""]+)""");
                        var flags = Regex.Match(text, @"""StateFlags""\s+""(\d+)""");
                        if (!app.Success || !name.Success) continue;
                        var id = app.Groups[1].Value;
                        if (id == "228980") continue;
                        int state = 0;
                        if (flags.Success) int.TryParse(flags.Groups[1].Value, out state);
                        if ((state & 4) == 0) continue;
                        if (seen.Contains(id)) continue;
                        seen.Add(id);
                        Games.Add(new SteamGame
                        {
                            AppId = id,
                            Name = name.Groups[1].Value,
                            InstallDir = dir.Success ? dir.Groups[1].Value : "",
                            ManifestPath = file,
                            StateFlags = state
                        });
                    }
                    catch { }
                }
            }

            Games.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
        }

        private static void AddRoot(List<string> roots, string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            var full = Path.GetFullPath(path);
            if (!roots.Contains(full, StringComparer.OrdinalIgnoreCase)) roots.Add(full);
        }

        public string ArtworkPath(SteamAccount account, string appId, string suffix)
        {
            return Path.Combine(account.GridPath, appId + suffix);
        }

        public bool HasCustomHero(string appId)
        {
            foreach (var a in Accounts)
            {
                foreach (var ext in new[] { ".jpg", ".jpeg", ".png" })
                    if (File.Exists(Path.Combine(a.GridPath, appId + "_hero" + ext))) return true;
            }
            return false;
        }

        public void RestartSteam(Action<string> status)
        {
            try
            {
                if (IsRunning)
                {
                    if (status != null) status("Закрываю Steam...");
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = Path.Combine(SteamPath, "steam.exe"),
                            Arguments = "-shutdown",
                            UseShellExecute = true
                        });
                    }
                    catch { }
                    for (int i = 0; i < 40; i++)
                    {
                        System.Threading.Thread.Sleep(250);
                        if (!IsRunning) break;
                    }
                    try
                    {
                        foreach (var p in Process.GetProcessesByName("steam"))
                        {
                            try { p.Kill(); } catch { }
                        }
                    }
                    catch { }
                    System.Threading.Thread.Sleep(800);
                }
                if (status != null) status("Запускаю Steam...");
                Process.Start(new ProcessStartInfo
                {
                    FileName = Path.Combine(SteamPath, "steam.exe"),
                    Arguments = "steam://open/library",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                if (status != null) status("Не удалось перезапустить Steam: " + ex.Message);
            }
        }
    }
}
