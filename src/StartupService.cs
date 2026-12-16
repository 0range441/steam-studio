using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace SteamStudio
{
    internal static class StartupService
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "SteamStudio";

        public static string InstalledDir
        {
            get
            {
                var path = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrWhiteSpace(path)) path = Environment.GetEnvironmentVariable("LOCALAPPDATA");
                if (string.IsNullOrWhiteSpace(path))
                    path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "Local");
                return Path.Combine(path, "Steam Studio");
            }
        }

        public static string InstalledExe
        {
            get { return Path.Combine(InstalledDir, "SteamStudio.exe"); }
        }

        public static string StartupShortcut
        {
            get
            {
                var startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                return Path.Combine(startup, "Steam Studio.lnk");
            }
        }

        public static string StartupVbs
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Steam Studio.vbs"); }
        }

        public static string StartupCmd
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Steam Studio.cmd"); }
        }

        public static bool IsEnabled()
        {
            return HasRegistryValue() || File.Exists(StartupShortcut) || File.Exists(StartupVbs) || File.Exists(StartupCmd);
        }

        private static bool HasRegistryValue()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey))
                {
                    if (key == null) return false;
                    return !string.IsNullOrWhiteSpace(key.GetValue(ValueName) as string);
                }
            }
            catch { return false; }
        }

        public static bool Enable(out string error)
        {
            error = "";
            string target = Application.ExecutablePath;

            try
            {
                var installed = InstalledExe;
                bool runningFromInstall = string.Equals(Path.GetFullPath(target), Path.GetFullPath(installed), StringComparison.OrdinalIgnoreCase);
                if (!runningFromInstall)
                {
                    try
                    {
                        Directory.CreateDirectory(InstalledDir);
                        File.Copy(target, installed, true);
                        target = installed;
                    }
                    catch { }
                }
            }
            catch { }

            string regError = "";
            string fileError = "";
            string shortcutError = "";

            if (TryRegistry(target, out regError)) return true;
            if (TryStartupFiles(target, out fileError)) return true;
            if (TryShortcut(target, out shortcutError)) return true;

            error = "Не удалось включить автозапуск.";
            if (!string.IsNullOrEmpty(regError)) error += " Реестр: " + regError;
            if (!string.IsNullOrEmpty(fileError)) error += " Файл: " + fileError;
            if (!string.IsNullOrEmpty(shortcutError)) error += " Ярлык: " + shortcutError;
            return false;
        }

        private static bool TryRegistry(string target, out string error)
        {
            error = "";
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    key.SetValue(ValueName, "\"" + target + "\" --startup", RegistryValueKind.String);
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static bool TryStartupFiles(string target, out string error)
        {
            error = "";
            try
            {
                string startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                Directory.CreateDirectory(startup);
                string vbs = "Set sh = CreateObject(\"WScript.Shell\")\r\n" +
                             "sh.Run \"\"\"" + target + "\"\" --startup\", 0, False\r\n";
                File.WriteAllText(StartupVbs, vbs, System.Text.Encoding.Default);
                if (File.Exists(StartupCmd)) File.Delete(StartupCmd);
                return true;
            }
            catch (Exception ex) { error = ex.Message; }

            try
            {
                string startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                Directory.CreateDirectory(startup);
                string cmd = "@echo off\r\nstart \"\" \"" + target + "\" --startup\r\n";
                File.WriteAllText(StartupCmd, cmd, System.Text.Encoding.Default);
                return true;
            }
            catch (Exception ex) { error += " / cmd: " + ex.Message; }
            return false;
        }

        private static bool TryShortcut(string target, out string error)
        {
            error = "";
            object shell = null;
            object shortcut = null;
            try
            {
                var startup = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                Directory.CreateDirectory(startup);
                var type = Type.GetTypeFromProgID("WScript.Shell");
                if (type == null) { error = "WScript.Shell недоступен"; return false; }
                shell = Activator.CreateInstance(type);
                shortcut = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell,
                    new object[] { StartupShortcut });
                var st = shortcut.GetType();
                st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { target });
                st.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { "--startup" });
                st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut,
                    new object[] { Path.GetDirectoryName(target) });
                st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut,
                    new object[] { target + ",0" });
                st.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut,
                    new object[] { "Steam Studio — фон и оформление библиотеки Steam" });
                st.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                if (shortcut != null) Marshal.ReleaseComObject(shortcut);
                if (shell != null) Marshal.ReleaseComObject(shell);
            }
        }

        public static bool Disable(out string error)
        {
            error = "";
            bool ok = true;
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (key != null) key.DeleteValue(ValueName, false);
                }
            }
            catch (Exception ex) { error = ex.Message; ok = false; }

            foreach (var path in new[] { StartupShortcut, StartupVbs, StartupCmd })
            {
                try { if (File.Exists(path)) File.Delete(path); }
                catch (Exception ex) { error = ex.Message; ok = false; }
            }
            return ok;
        }
    }
}