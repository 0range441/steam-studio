using System;
using System.Drawing;
using System.Security.Cryptography;
using System.Text;

namespace SteamStudio
{
    internal static class ThemeCssBuilder
    {
        public static string Build(Settings settings, Image background, out string version)
        {
            var accent = settings.Accent;
            int style = Math.Max(0, Math.Min(3, settings.InterfaceStyle));
            string top, mid, bottom, bar, side, panel, pborder, shadow, blur, line;
            Style(style, accent, out top, out mid, out bottom, out bar, out side, out panel, out pborder, out shadow, out blur, out line);

            float extra = Math.Max(0, Math.Min(80, settings.Overlay)) / 80f * 0.28f;
            string dim = extra.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
            string b64 = ThemeRenderer.JpegBase64(background, 82);
            string accentHex = ThemeRenderer.Hex(accent);
            var shades = new string[12];
            for (int i = 0; i < 12; i++) shades[i] = ThemeRenderer.Hex(Shade(accent, i));

            string css = Template
                .Replace("__ACCENT__", accentHex)
                .Replace("__A1__", shades[0]).Replace("__A2__", shades[1]).Replace("__A3__", shades[2])
                .Replace("__A4__", shades[3]).Replace("__A5__", shades[4]).Replace("__A6__", shades[5])
                .Replace("__A7__", shades[6]).Replace("__A8__", shades[7]).Replace("__A9__", shades[8])
                .Replace("__A10__", shades[9]).Replace("__A11__", shades[10]).Replace("__A12__", shades[11])
                .Replace("__TOP__", top).Replace("__MID__", mid).Replace("__BOTTOM__", bottom)
                .Replace("__DIM__", dim)
                .Replace("__BAR__", bar).Replace("__SIDE__", side).Replace("__PANEL__", panel)
                .Replace("__PBORDER__", pborder).Replace("__SHADOW__", shadow)
                .Replace("__BLUR__", blur).Replace("__LINE__", line)
                .Replace("__BG__", b64);

            version = Hash(css);
            return css;
        }

        private static void Style(int style, Color accent, out string top, out string mid, out string bottom,
            out string bar, out string side, out string panel, out string pborder, out string shadow, out string blur, out string line)
        {
            string ar = accent.R + "," + accent.G + "," + accent.B;
            switch (style)
            {
                case 1:
                    top = ".24"; mid = ".05"; bottom = ".54";
                    bar = "rgba(7, 9, 14, .48)"; side = "rgba(6, 8, 14, .12)";
                    panel = "rgba(10, 12, 20, .20)"; pborder = "rgba(255,255,255,.09)";
                    shadow = "0 24px 70px rgba(0,0,0,.14)"; blur = "18"; line = "3";
                    break;
                case 2:
                    top = ".56"; mid = ".28"; bottom = ".72";
                    bar = "rgba(5, 6, 11, .80)"; side = "rgba(4, 6, 11, .42)";
                    panel = "rgba(7, 9, 15, .50)"; pborder = "rgba(" + ar + ",.30)";
                    shadow = "0 0 0 1px rgba(" + ar + ",.16), 0 0 36px rgba(" + ar + ",.20)";
                    blur = "28"; line = "4";
                    break;
                case 3:
                    top = ".46"; mid = ".18"; bottom = ".58";
                    bar = "rgba(8, 10, 15, .68)"; side = "rgba(6, 8, 14, .30)";
                    panel = "rgba(10, 12, 20, .34)"; pborder = "rgba(255,255,255,.045)";
                    shadow = "none"; blur = "0"; line = "2";
                    break;
                default:
                    top = ".38"; mid = ".12"; bottom = ".62";
                    bar = "rgba(7, 9, 14, .62)"; side = "rgba(6, 8, 14, .22)";
                    panel = "rgba(10, 12, 20, .30)"; pborder = "rgba(255,255,255,.06)";
                    shadow = "0 18px 50px rgba(0,0,0,.18)"; blur = "22"; line = "3";
                    break;
            }
            if (style == 2) { /* neon keeps a stronger border */ }
        }

        private static Color Shade(Color c, int index)
        {
            switch (index)
            {
                case 0: return ThemeRenderer.Blend(c, Color.White, 0.92f);
                case 1: return ThemeRenderer.Blend(c, Color.White, 0.84f);
                case 2: return ThemeRenderer.Blend(c, Color.White, 0.72f);
                case 3: return ThemeRenderer.Blend(c, Color.White, 0.55f);
                case 4: return ThemeRenderer.Blend(c, Color.White, 0.34f);
                case 5: return c;
                case 6: return ThemeRenderer.Blend(c, Color.Black, 0.12f);
                case 7: return ThemeRenderer.Blend(c, Color.Black, 0.26f);
                case 8: return ThemeRenderer.Blend(c, Color.Black, 0.40f);
                case 9: return ThemeRenderer.Blend(c, Color.Black, 0.54f);
                case 10: return ThemeRenderer.Blend(c, Color.White, 0.50f);
                default: return ThemeRenderer.Blend(c, Color.Black, 0.68f);
            }
        }

        private static string Hash(string s)
        {
            using (var sha = SHA1.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(s));
                var sb = new StringBuilder();
                foreach (var b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString(0, 12);
            }
        }

        private const string Template = @":root { --oblock-accent: __ACCENT__ !important; }
[data-accent-color] {
  --color-accent-1: __A1__ !important; --color-accent-2: __A2__ !important; --color-accent-3: __A3__ !important;
  --color-accent-4: __A4__ !important; --color-accent-5: __A5__ !important; --color-accent-6: __A6__ !important;
  --color-accent-7: __A7__ !important; --color-accent-8: __A8__ !important; --color-accent-9: __A9__ !important;
  --color-accent-10: __A10__ !important; --color-accent-11: __A11__ !important; --color-accent-12: __A12__ !important;
}
html { background: #06070c !important; }
#popup_target { position: relative !important; z-index: 1 !important; }
body { background: transparent !important; color: #e9ecf5 !important; }
body::before {
  content: ''; position: fixed; inset: 0; z-index: 0; pointer-events: none;
  background-image:
    linear-gradient(rgba(0,0,0,__DIM__), rgba(0,0,0,__DIM__)),
    linear-gradient(180deg, rgba(4,6,12,__TOP__) 0%, rgba(4,6,12,__MID__) 45%, rgba(4,6,12,__BOTTOM__) 100%),
    url('data:image/jpeg;base64,__BG__');
  background-size: cover, cover, cover; background-position: center, center, center;
}
body::after {
  content: ''; position: fixed; top: 0; left: 0; right: 0; height: __LINE__px; z-index: 99999; pointer-events: none;
  background: linear-gradient(90deg, transparent, var(--oblock-accent), #22d3ee, transparent);
  opacity: .95;
}
[data-oblock-root] { background: transparent !important; }
[data-oblock-topbar], [data-oblock-bottombar] {
  background: __BAR__ !important;
  backdrop-filter: none !important;
  border-color: rgba(255,255,255,.07) !important;
}
[data-oblock-side] {
  background: __SIDE__ !important;
  backdrop-filter: none !important;
  border-right: 1px solid rgba(255,255,255,.05) !important;
}
[data-oblock-main] { background: transparent !important; }
[data-oblock-panel] {
  background-color: __PANEL__ !important;
  backdrop-filter: none !important;
  border: 1px solid __PBORDER__ !important;
  box-shadow: __SHADOW__ !important;
}
._3Sb2o_mQ30IDRh0C72QUUu, ._3Sb2o_mQ30IDRh0C72QUUu > div, ._3VQUewWB8g6Z5qB4C7dGFr, ._17uEBe5Ri8TMsnfELvs8-N { background: transparent !important; }
._2Dd4T78PcCTUVgOtDGFY5j { background: transparent !important; }
._3NH9aXAeVjt_j6_vKppevN { background: transparent !important; }
._1MLnCKY5VReEr12aesfO4P { background-image: url('data:image/jpeg;base64,__BG__') !important; background-size: cover !important; background-position: center !important; }
._1TR3CCCdSmI-0MXucYBuP2, ._1ijPzYVvhP7myKHrnJA9Z0 { background: transparent !important; }
button { transition: transform .16s ease, box-shadow .16s ease, background-color .16s ease !important; }
button:hover { box-shadow: 0 0 0 1px rgba(255,255,255,.12), 0 0 24px rgba(139,92,246,.22) !important; }
a:hover { color: var(--oblock-accent) !important; }
::selection { background: rgba(139,92,246,.45) !important; color: #fff !important; }
::-webkit-scrollbar { width: 10px !important; height: 10px !important; }
::-webkit-scrollbar-thumb { background: rgba(139,92,246,.45) !important; border-radius: 8px !important; }
::-webkit-scrollbar-track { background: rgba(0,0,0,.18) !important; }
";
    }
}