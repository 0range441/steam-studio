using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;

namespace SteamStudio
{
    internal static class ThemeRenderer
    {
        public static readonly Color WindowBg = Color.FromArgb(9, 10, 15);
        public static readonly Color SidebarBg = Color.FromArgb(12, 14, 21);
        public static readonly Color CardBg = Color.FromArgb(18, 21, 31);
        public static readonly Color CardBg2 = Color.FromArgb(23, 27, 40);
        public static readonly Color Border = Color.FromArgb(38, 43, 58);
        public static readonly Color Text = Color.FromArgb(242, 244, 249);
        public static readonly Color Muted = Color.FromArgb(139, 146, 166);
        public static readonly Color Muted2 = Color.FromArgb(101, 108, 128);
        public static readonly Color Green = Color.FromArgb(52, 211, 153);
        public static readonly Color DefaultAccent = Color.FromArgb(139, 92, 246);

        public static Font Font(float size, FontStyle style = FontStyle.Regular)
        {
            return new Font("Segoe UI", size, style, GraphicsUnit.Point);
        }

        public static Font DisplayFont(float size, FontStyle style = FontStyle.Bold)
        {
            return new Font("Segoe UI", size, style, GraphicsUnit.Point);
        }

        public static Color C(int r, int g, int b, int a = 255)
        {
            return Color.FromArgb(a, r, g, b);
        }

        public static Color WithAlpha(Color c, int a)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, a)), c.R, c.G, c.B);
        }

        public static Color Blend(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static Color Lighten(Color c, float amount)
        {
            return Blend(c, Color.White, amount);
        }

        public static GraphicsPath Rounded(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Max(1f, Math.Min(radius * 2f, Math.Min(r.Width, r.Height)));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRounded(Graphics g, Brush b, RectangleF r, float radius)
        {
            using (var p = Rounded(r, radius)) g.FillPath(b, p);
        }

        public static void DrawRounded(Graphics g, Pen pen, RectangleF r, float radius)
        {
            using (var p = Rounded(r, radius)) g.DrawPath(pen, p);
        }

        public static void DrawGlow(Graphics g, RectangleF rect, Color color, int alpha)
        {
            int w = (int)rect.Width, h = (int)rect.Height;
            if (w <= 0 || h <= 0) return;
            using (var bmp = new Bitmap(w, h))
            using (var gg = Graphics.FromImage(bmp))
            {
                gg.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(0, 0, w - 1, h - 1);
                    using (var br = new PathGradientBrush(path))
                    {
                        br.CenterColor = Color.FromArgb(alpha, color);
                        br.SurroundColors = new[] { Color.FromArgb(0, color) };
                        br.CenterPoint = new PointF(w / 2f, h / 2f);
                        gg.FillPath(br, path);
                    }
                }
                g.DrawImage(bmp, rect);
            }
        }

        public static Bitmap CreatePreset(int index, Color accent)
        {
            int w = 1920, h = 1080;
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;

                Color a, b, c;
                switch (index)
                {
                    case 1:
                        a = C(8, 12, 27); b = C(29, 27, 75); c = C(14, 116, 144);
                        break;
                    case 2:
                        a = C(26, 7, 32); b = C(91, 18, 87); c = C(8, 145, 178);
                        break;
                    case 3:
                        a = C(14, 16, 22); b = C(45, 48, 60); c = C(88, 72, 130);
                        break;
                    case 4:
                        a = C(32, 12, 8); b = C(122, 45, 18); c = C(190, 96, 28);
                        break;
                    default:
                        a = C(13, 10, 34); b = C(47, 23, 93); c = C(10, 105, 128);
                        break;
                }

                using (var br = new LinearGradientBrush(new Rectangle(0, 0, w, h), a, b, 38f))
                {
                    g.FillRectangle(br, 0, 0, w, h);
                }

                DrawBlob(g, w * 0.18f, h * 0.28f, 520, WithAlpha(accent, 100));
                DrawBlob(g, w * 0.78f, h * 0.22f, 620, WithAlpha(c, 95));
                DrawBlob(g, w * 0.66f, h * 0.86f, 700, WithAlpha(Blend(accent, Color.Black, 0.25f), 70));
                DrawBlob(g, w * 0.30f, h * 0.92f, 460, WithAlpha(c, 55));

                using (var pen = new Pen(Color.FromArgb(11, 255, 255, 255), 1f))
                {
                    for (int x = 0; x < w; x += 120) g.DrawLine(pen, x, 0, x, h);
                    for (int y = 0; y < h; y += 120) g.DrawLine(pen, 0, y, w, y);
                }

                using (var br = new LinearGradientBrush(new Rectangle(0, h / 2, w, h / 2), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(165, 3, 5, 10), 90f))
                {
                    g.FillRectangle(br, 0, h / 2, w, h / 2);
                }
                using (var br = new LinearGradientBrush(new Rectangle(0, 0, w, 240), Color.FromArgb(100, 2, 4, 8), Color.FromArgb(0, 2, 4, 8), 90f))
                {
                    g.FillRectangle(br, 0, 0, w, 240);
                }
            }
            return bmp;
        }

        private static void DrawBlob(Graphics g, float cx, float cy, float radius, Color color)
        {
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(cx - radius, cy - radius, radius * 2, radius * 2);
                using (var br = new PathGradientBrush(path))
                {
                    br.CenterColor = color;
                    br.SurroundColors = new[] { Color.FromArgb(0, color) };
                    br.CenterPoint = new PointF(cx, cy);
                    g.FillPath(br, path);
                }
            }
        }

        public static Bitmap LoadBackground(string path, int maxSize = 2560)
        {
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var src = Image.FromStream(fs))
            {
                double scale = Math.Min(1.0, (double)maxSize / Math.Max(src.Width, src.Height));
                int w = Math.Max(1, (int)(src.Width * scale));
                int h = Math.Max(1, (int)(src.Height * scale));
                var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(src, 0, 0, w, h);
                }
                return bmp;
            }
        }

        public static void DrawImageCover(Graphics g, Image img, RectangleF dest)
        {
            if (img == null) return;
            float scale = Math.Max(dest.Width / img.Width, dest.Height / img.Height);
            float dw = img.Width * scale, dh = img.Height * scale;
            float dx = dest.X + (dest.Width - dw) / 2f;
            float dy = dest.Y + (dest.Height - dh) / 2f;
            var oldClip = g.Clip;
            g.SetClip(dest);
            g.DrawImage(img, dx, dy, dw, dh);
            g.Clip = oldClip;
        }

        public static Bitmap RenderHero(Image bg, Color accent)
        {
            int w = 1920, h = 620;
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(C(6, 8, 13));
                DrawImageCover(g, bg, new RectangleF(0, 0, w, h));

                using (var br = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(190, 4, 6, 12), Color.FromArgb(20, 4, 6, 12), 8f))
                {
                    g.FillRectangle(br, 0, 0, w, h);
                }
                using (var br = new LinearGradientBrush(new Rectangle(0, h - 240, w, 240), Color.FromArgb(0, 2, 3, 6), Color.FromArgb(210, 2, 3, 6), 90f))
                {
                    g.FillRectangle(br, 0, h - 240, w, 240);
                }
                DrawBlob(g, w * 0.92f, h * 0.08f, 360, WithAlpha(accent, 70));
                using (var pen = new Pen(WithAlpha(accent, 120), 2f))
                {
                    g.DrawLine(pen, 0, h - 2, w, h - 2);
                }
            }
            return bmp;
        }

        public static Bitmap RenderPortrait(Image bg, Color accent, string title)
        {
            int w = 600, h = 900;
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                Setup(g);
                DrawImageCover(g, bg, new RectangleF(0, 0, w, h));
                using (var br = new LinearGradientBrush(new Rectangle(0, 240, w, h - 240), Color.FromArgb(10, 3, 5, 10), Color.FromArgb(245, 3, 5, 10), 90f))
                {
                    g.FillRectangle(br, 0, 240, w, h - 240);
                }
                using (var br = new LinearGradientBrush(new Rectangle(0, 0, w, 220), Color.FromArgb(130, 2, 3, 7), Color.FromArgb(0, 2, 3, 7), 90f))
                {
                    g.FillRectangle(br, 0, 0, w, 220);
                }

                using (var b = new SolidBrush(accent)) g.FillRectangle(b, 44, 48, 10, 10);
                using (var f = Font(15f, FontStyle.Bold))
                using (var b = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                {
                    g.DrawString("STEAM LIBRARY", f, b, 64, 43);
                }

                using (var b = new SolidBrush(accent)) g.FillRectangle(b, 44, h - 246, 64, 5);
                DrawWrappedTitle(g, title, new RectangleF(44, h - 224, w - 88, 120), Color.White, 52f, 26f, FontStyle.Bold, 2);
                using (var f = Font(13f, FontStyle.Bold))
                using (var b = new SolidBrush(Color.FromArgb(150, 235, 238, 245)))
                {
                    g.DrawString("STEAM STUDIO", f, b, 44, h - 74);
                }
                using (var b = new SolidBrush(WithAlpha(accent, 210))) g.FillRectangle(b, w - 110, h - 74, 66, 4);
            }
            return bmp;
        }

        public static Bitmap RenderLandscape(Image bg, Color accent, string title)
        {
            int w = 920, h = 430;
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                Setup(g);
                DrawImageCover(g, bg, new RectangleF(0, 0, w, h));
                using (var br = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(40, 2, 4, 8), Color.FromArgb(220, 2, 4, 8), 0f))
                {
                    g.FillRectangle(br, 0, 0, w, h);
                }
                using (var br = new LinearGradientBrush(new Rectangle(0, 220, w, 210), Color.FromArgb(0, 3, 5, 10), Color.FromArgb(230, 3, 5, 10), 90f))
                {
                    g.FillRectangle(br, 0, 220, w, 210);
                }
                using (var b = new SolidBrush(accent)) g.FillRectangle(b, 34, 36, 42, 4);
                using (var f = Font(12f, FontStyle.Bold))
                using (var b = new SolidBrush(Color.FromArgb(210, 255, 255, 255)))
                {
                    g.DrawString("STEAM STUDIO", f, b, 34, 48);
                }
                DrawWrappedTitle(g, title, new RectangleF(34, h - 132, w - 68, 70), Color.White, 36f, 20f, FontStyle.Bold, 1);
                using (var f = Font(11f, FontStyle.Bold))
                using (var b = new SolidBrush(Color.FromArgb(150, 235, 238, 245)))
                {
                    g.DrawString("BIBLIOTECA", f, b, 34, h - 44);
                }
            }
            return bmp;
        }

        public static Bitmap RenderLogo(Color accent, string title)
        {
            int w = 1200, h = 300;
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                Setup(g);
                float size = 132f;
                SizeF measured;
                Font f = Font(size, FontStyle.Bold);
                while (size > 42f)
                {
                    measured = g.MeasureString(title, f);
                    if (measured.Width <= w - 80) break;
                    f.Dispose();
                    size -= 4f;
                    f = Font(size, FontStyle.Bold);
                }
                using (f)
                using (var shadow = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
                using (var brush = new SolidBrush(Color.White))
                {
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString(title, f, shadow, new RectangleF(4, 6, w, h), sf);
                    g.DrawString(title, f, brush, new RectangleF(0, 0, w, h), sf);
                    sf.Dispose();
                }
                using (var b = new SolidBrush(accent))
                {
                    float lw = Math.Min(260, w - 80);
                    g.FillRectangle(b, (w - lw) / 2f, h - 32, lw, 5);
                }
            }
            return bmp;
        }

        private static void Setup(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }

        private static void DrawWrappedTitle(Graphics g, string text, RectangleF rect, Color color, float maxSize, float minSize, FontStyle style, int maxLines)
        {
            if (string.IsNullOrWhiteSpace(text)) text = "Steam";
            for (float size = maxSize; size >= minSize; size -= 2f)
            {
                using (var f = Font(size, style))
                {
                    var lines = Wrap(g, text, f, rect.Width, maxLines);
                    float lineH = g.MeasureString("Ag", f).Height * 0.92f;
                    if (lines.Count * lineH <= rect.Height || size <= minSize)
                    {
                        using (var shadow = new SolidBrush(Color.FromArgb(170, 0, 0, 0)))
                        using (var brush = new SolidBrush(color))
                        {
                            for (int i = 0; i < lines.Count; i++)
                            {
                                g.DrawString(lines[i], f, shadow, rect.X + 2, rect.Y + i * lineH + 3);
                                g.DrawString(lines[i], f, brush, rect.X, rect.Y + i * lineH);
                            }
                        }
                        return;
                    }
                }
            }
        }

        private static System.Collections.Generic.List<string> Wrap(Graphics g, string text, Font f, float maxWidth, int maxLines)
        {
            var words = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var lines = new System.Collections.Generic.List<string>();
            string current = "";
            foreach (var word in words)
            {
                string tryLine = string.IsNullOrEmpty(current) ? word : current + " " + word;
                if (g.MeasureString(tryLine, f).Width <= maxWidth || string.IsNullOrEmpty(current))
                {
                    current = tryLine;
                }
                else
                {
                    lines.Add(current);
                    current = word;
                    if (lines.Count == maxLines - 1) break;
                }
            }
            if (!string.IsNullOrEmpty(current))
            {
                if (lines.Count == maxLines)
                {
                    lines[maxLines - 1] = TrimToWidth(g, lines[maxLines - 1] + " " + current, f, maxWidth);
                }
                else if (lines.Count == maxLines - 1 && words.Length > 0)
                {
                    // If more words remain than fit, this is the last line.
                    lines.Add(TrimToWidth(g, current, f, maxWidth));
                }
                else
                {
                    lines.Add(current);
                }
            }
            if (lines.Count == 0) lines.Add(text);
            return lines;
        }

        private static string TrimToWidth(Graphics g, string text, Font f, float maxWidth)
        {
            while (text.Length > 3 && g.MeasureString(text + "...", f).Width > maxWidth)
                text = text.Substring(0, text.Length - 1);
            return text.TrimEnd() + "...";
        }

        public static string Hex(Color c)
        {
            return "#" + c.R.ToString("x2") + c.G.ToString("x2") + c.B.ToString("x2");
        }

        public static string JpegBase64(Image source, long quality = 84)
        {
            using (var flat = new Bitmap(source.Width, source.Height, PixelFormat.Format24bppRgb))
            {
                using (var g = Graphics.FromImage(flat))
                {
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(source, 0, 0, flat.Width, flat.Height);
                }
                using (var ms = new MemoryStream())
                {
                    var enc = GetEncoder(ImageFormat.Jpeg);
                    var ep = new EncoderParameters(1);
                    ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
                    flat.Save(ms, enc, ep);
                    ep.Dispose();
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        public static void SaveJpeg(Bitmap bmp, string path, long quality = 90)
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var enc = GetEncoder(ImageFormat.Jpeg);
                if (enc == null) throw new InvalidOperationException("JPEG-кодек недоступен.");
                var ep = new EncoderParameters(1);
                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality);
                byte[] bytes;
                using (var ms = new MemoryStream())
                {
                    bmp.Save(ms, enc, ep);
                    bytes = ms.ToArray();
                }
                ep.Dispose();
                File.WriteAllBytes(tmp, bytes);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception ex)
            {
                throw new IOException("Не удалось сохранить " + Path.GetFileName(path) + ": " + ex.Message, ex);
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            }
        }

        public static void SavePng(Bitmap bmp, string path)
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                byte[] bytes;
                using (var ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    bytes = ms.ToArray();
                }
                File.WriteAllBytes(tmp, bytes);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception ex)
            {
                throw new IOException("Не удалось сохранить " + Path.GetFileName(path) + ": " + ex.Message, ex);
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            }
        }

        private static ImageCodecInfo GetEncoder(ImageFormat format)
        {
            foreach (var codec in ImageCodecInfo.GetImageEncoders())
                if (codec.FormatID == format.Guid) return codec;
            return null;
        }
    }
}