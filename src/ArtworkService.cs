using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

namespace SteamStudio
{
    internal sealed class ArtworkService
    {
        public string LastError = "";
        public static readonly string BackupRoot = Path.Combine(Settings.DataDir, "backup");
        private static readonly string[] AllExts = { ".jpg", ".jpeg", ".png" };

        public int Apply(SteamService steam, IList<SteamGame> games, Image background, Color accent, bool covers, int overlay, Action<int, int, string> progress)
        {
            if (background == null) throw new InvalidOperationException("Не выбрано фоновое изображение.");
            if (steam.Accounts.Count == 0) throw new InvalidOperationException("Не найден ни один профиль Steam.");

            var accounts = new List<SteamAccount>();
            foreach (var account in steam.Accounts)
            {
                if (CanWriteDirectory(account.GridPath)) accounts.Add(account);
            }
            if (accounts.Count == 0)
                throw new InvalidOperationException("Нет прав на запись в папку userdata Steam. Запусти Steam Studio от имени администратора.");

            int done = 0;
            int total = games.Count;
            LastError = "";
            using (var dimmed = Darken(background, overlay))
            using (var hero = ThemeRenderer.RenderHero(dimmed, accent))
            {
                foreach (var game in games)
                {
                    if (progress != null) progress(done, total, game.Name);
                    try
                    {
                        foreach (var account in accounts)
                        {
                            WriteArt(account, game.AppId, "_hero", ".jpg", hero);
                        }

                        if (covers)
                        {
                            using (var portrait = ThemeRenderer.RenderPortrait(dimmed, accent, game.Name))
                            using (var landscape = ThemeRenderer.RenderLandscape(dimmed, accent, game.Name))
                            using (var logo = ThemeRenderer.RenderLogo(accent, game.Name))
                            {
                                foreach (var account in accounts)
                                {
                                    WriteArt(account, game.AppId, "p", ".jpg", portrait);
                                    WriteArt(account, game.AppId, "", ".jpg", landscape);
                                    WriteArt(account, game.AppId, "_logo", ".png", logo);
                                }
                            }
                        }
                        done++;
                    }
                    catch (Exception ex)
                    {
                        LastError = ex.Message;
                    }
                }
            }
            if (done == 0 && games.Count > 0)
                throw new InvalidOperationException("Не удалось записать обложки. " + LastError);
            return done;
        }

        private static bool CanWriteDirectory(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                string probe = Path.Combine(dir, ".oblock-write-test");
                using (var fs = new FileStream(probe, FileMode.Create, FileAccess.Write, FileShare.None)) { }
                File.Delete(probe);
                return true;
            }
            catch { return false; }
        }

        private static Bitmap Darken(Image source, int overlay)
        {
            int w = source.Width, h = source.Height;
            var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(source, 0, 0, w, h);
                int alpha = (int)(Math.Max(0, Math.Min(80, overlay)) * 1.9f);
                if (alpha > 0)
                {
                    using (var b = new SolidBrush(Color.FromArgb(alpha, 0, 0, 0)))
                        g.FillRectangle(b, 0, 0, w, h);
                }
            }
            return bmp;
        }

        private static void WriteArt(SteamAccount account, string appId, string suffix, string targetExt, Bitmap bmp)
        {
            string baseName = appId + suffix;
            string target = Path.Combine(account.GridPath, baseName + targetExt);

            foreach (var ext in AllExts)
            {
                if (string.Equals(ext, targetExt, StringComparison.OrdinalIgnoreCase)) continue;
                string other = Path.Combine(account.GridPath, baseName + ext);
                if (File.Exists(other))
                {
                    BackupFile(account, Path.GetFileName(other));
                    try { File.Delete(other); } catch { }
                }
            }

            BackupFile(account, Path.GetFileName(target));
            if (string.Equals(targetExt, ".png", StringComparison.OrdinalIgnoreCase))
                ThemeRenderer.SavePng(bmp, target);
            else
                ThemeRenderer.SaveJpeg(bmp, target, 91);
        }

        private static void BackupFile(SteamAccount account, string fileName)
        {
            var dir = Path.Combine(BackupRoot, account.Id);
            Directory.CreateDirectory(dir);
            var bak = Path.Combine(dir, fileName);
            var missing = bak + ".missing";
            if (File.Exists(bak) || File.Exists(missing)) return;

            var source = Path.Combine(account.GridPath, fileName);
            if (File.Exists(source))
            {
                try { File.Copy(source, bak, true); }
                catch { }
            }
            else
            {
                try { File.WriteAllText(missing, ""); }
                catch { }
            }
        }

        public int Restore(SteamService steam, Action<int, int, string> progress)
        {
            int count = 0;
            if (!Directory.Exists(BackupRoot)) return 0;

            foreach (var account in steam.Accounts)
            {
                var dir = Path.Combine(BackupRoot, account.Id);
                if (!Directory.Exists(dir)) continue;
                string[] files;
                try { files = Directory.GetFiles(dir); }
                catch { continue; }

                foreach (var file in files)
                {
                    var name = Path.GetFileName(file);
                    try
                    {
                        if (name.EndsWith(".missing", StringComparison.OrdinalIgnoreCase))
                        {
                            var targetName = name.Substring(0, name.Length - ".missing".Length);
                            var target = Path.Combine(account.GridPath, targetName);
                            if (File.Exists(target)) File.Delete(target);
                        }
                        else
                        {
                            var target = Path.Combine(account.GridPath, name);
                            File.Copy(file, target, true);
                        }
                        count++;
                        if (progress != null) progress(count, 0, name);
                    }
                    catch { }
                }
            }
            return count;
        }

        public bool HasBackups()
        {
            try
            {
                return Directory.Exists(BackupRoot) && Directory.GetFiles(BackupRoot, "*", SearchOption.AllDirectories).Length > 0;
            }
            catch { return false; }
        }
    }
}