using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

namespace SteamStudio
{
    internal enum StudioButtonStyle
    {
        Primary,
        Secondary,
        Ghost,
        Danger
    }

    internal sealed class StudioButton : Control
    {
        private bool _hover, _down;
        public StudioButtonStyle Style = StudioButtonStyle.Secondary;
        public Color Accent = ThemeRenderer.DefaultAccent;
        public string Glyph = "";

        public StudioButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = ThemeRenderer.Font(9.5f, FontStyle.Bold);
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            float radius = 9f;

            Color fill, border, textColor;
            if (!Enabled)
            {
                fill = ThemeRenderer.C(29, 32, 44);
                border = ThemeRenderer.C(40, 44, 58);
                textColor = ThemeRenderer.Muted2;
            }
            else if (Style == StudioButtonStyle.Primary)
            {
                var a = _down ? ThemeRenderer.Blend(Accent, Color.Black, 0.2f) : (_hover ? ThemeRenderer.Lighten(Accent, 0.12f) : Accent);
                var b = ThemeRenderer.Blend(a, ThemeRenderer.C(34, 211, 238), 0.35f);
                fill = a;
                border = ThemeRenderer.WithAlpha(ThemeRenderer.Lighten(Accent, 0.3f), 100);
                textColor = Color.White;
                using (var br = new LinearGradientBrush(r, a, b, 0f)) ThemeRenderer.FillRounded(g, br, r, radius);
            }
            else if (Style == StudioButtonStyle.Ghost)
            {
                fill = _hover ? ThemeRenderer.C(28, 32, 45) : Color.Transparent;
                border = Color.Transparent;
                textColor = _hover ? ThemeRenderer.Text : ThemeRenderer.Muted;
            }
            else if (Style == StudioButtonStyle.Danger)
            {
                fill = _hover ? ThemeRenderer.C(70, 30, 38) : ThemeRenderer.C(45, 25, 32);
                border = ThemeRenderer.C(90, 45, 55);
                textColor = ThemeRenderer.C(255, 160, 170);
            }
            else
            {
                fill = _down ? ThemeRenderer.C(24, 28, 40) : (_hover ? ThemeRenderer.C(31, 36, 50) : ThemeRenderer.C(26, 30, 42));
                border = _hover ? ThemeRenderer.C(55, 62, 82) : ThemeRenderer.C(44, 49, 65);
                textColor = ThemeRenderer.Text;
            }

            if (Style != StudioButtonStyle.Primary && fill != Color.Transparent)
            {
                using (var br = new SolidBrush(fill)) ThemeRenderer.FillRounded(g, br, r, radius);
            }
            if (border != Color.Transparent)
            {
                using (var pen = new Pen(border, 1f)) ThemeRenderer.DrawRounded(g, pen, r, radius);
            }

            string label = Text ?? "";
            float textWidth = g.MeasureString(label, Font).Width;
            float glyphWidth = string.IsNullOrEmpty(Glyph) ? 0 : 20f;
            float total = textWidth + glyphWidth;
            float startX = (Width - total) / 2f;
            if (!string.IsNullOrEmpty(Glyph))
            {
                using (var gf = new Font("Segoe MDL2 Assets", 10f))
                using (var b = new SolidBrush(textColor))
                {
                    g.DrawString(Glyph, gf, b, startX, Height / 2f - 8f);
                }
                startX += glyphWidth;
            }
            using (var b = new SolidBrush(textColor))
            using (var area = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            {
                g.DrawString(label, Font, b, new RectangleF(startX, 0, Width - startX, Height), area);
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                OnClick(EventArgs.Empty);
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }
    }

    internal sealed class WindowButton : Control
    {
        public bool IsClose;
        private bool _hover;

        public WindowButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_hover)
            {
                using (var b = new SolidBrush(IsClose ? ThemeRenderer.C(196, 52, 70) : ThemeRenderer.C(35, 40, 54)))
                using (var p = ThemeRenderer.Rounded(new RectangleF(3, 3, Width - 7, Height - 8), 7f))
                    g.FillPath(b, p);
            }
            using (var f = new Font("Segoe MDL2 Assets", 9f))
            using (var b = new SolidBrush(_hover ? Color.White : ThemeRenderer.Muted))
            {
                string glyph = IsClose ? "\uE8BB" : "\uE921";
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(glyph, f, b, new RectangleF(0, 0, Width, Height - 2), sf);
                sf.Dispose();
            }
        }
    }

    internal sealed class PresetCard : Control
    {
        public int Index;
        public bool Selected;
        public Color Accent = ThemeRenderer.DefaultAccent;
        private bool _hover;

        public PresetCard()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(1, 1, Width - 3, Height - 3);
            Color c1, c2;
            switch (Index)
            {
                case 1: c1 = ThemeRenderer.C(13, 18, 40); c2 = ThemeRenderer.C(26, 95, 120); break;
                case 2: c1 = ThemeRenderer.C(43, 9, 45); c2 = ThemeRenderer.C(128, 28, 96); break;
                case 3: c1 = ThemeRenderer.C(22, 24, 32); c2 = ThemeRenderer.C(77, 70, 98); break;
                case 4: c1 = ThemeRenderer.C(50, 18, 10); c2 = ThemeRenderer.C(190, 96, 28); break;
                default: c1 = ThemeRenderer.C(25, 13, 58); c2 = ThemeRenderer.C(9, 105, 130); break;
            }
            using (var br = new LinearGradientBrush(r, c1, c2, 30f))
            using (var p = ThemeRenderer.Rounded(r, 7f))
                g.FillPath(br, p);
            if (_hover && !Selected)
            {
                using (var p = new Pen(ThemeRenderer.C(90, 96, 118), 1f))
                using (var gp = ThemeRenderer.Rounded(r, 7f)) g.DrawPath(p, gp);
            }
            if (Selected)
            {
                using (var p = new Pen(Accent, 2f))
                using (var gp = ThemeRenderer.Rounded(new RectangleF(0.5f, 0.5f, Width - 2, Height - 2), 8f)) g.DrawPath(p, gp);
                using (var b = new SolidBrush(Accent)) g.FillEllipse(b, Width - 13, 6, 6, 6);
            }
        }
    }

    internal sealed class ColorDot : Control
    {
        private Color _dotColor = ThemeRenderer.DefaultAccent;
        public Color DotColor
        {
            get { return _dotColor; }
            set { _dotColor = value; Invalidate(); }
        }
        public bool Selected;
        private bool _hover;

        public ColorDot()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var c = new PointF(Width / 2f, Height / 2f);
            float radius = Math.Min(Width, Height) / 2f - 4f;
            if (_hover || Selected)
            {
                using (var b = new SolidBrush(ThemeRenderer.WithAlpha(DotColor, Selected ? 90 : 45)))
                    g.FillEllipse(b, c.X - radius - 4, c.Y - radius - 4, (radius + 4) * 2, (radius + 4) * 2);
            }
            using (var b = new SolidBrush(DotColor))
                g.FillEllipse(b, c.X - radius, c.Y - radius, radius * 2, radius * 2);
            if (Selected)
            {
                using (var pen = new Pen(Color.White, 3f))
                    g.DrawEllipse(pen, c.X - radius, c.Y - radius, radius * 2, radius * 2);
                using (var pen = new Pen(Color.White, 2f))
                {
                    g.DrawLine(pen, c.X - 4, c.Y, c.X - 1, c.Y + 4);
                    g.DrawLine(pen, c.X - 1, c.Y + 4, c.X + 5, c.Y - 4);
                }
            }
        }
    }

    internal sealed class SwitchControl : Control
    {
        private bool _checked;
        private bool _hover;
        public Color Accent = ThemeRenderer.DefaultAccent;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set { if (_checked != value) { _checked = value; Invalidate(); if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty); } }
        }

        public SwitchControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Size = new Size(42, 24);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var track = new RectangleF(1, 1, Width - 3, Height - 3);
            Color trackColor = _checked ? Accent : ThemeRenderer.C(44, 49, 65);
            if (_hover) trackColor = _checked ? ThemeRenderer.Lighten(trackColor, 0.1f) : ThemeRenderer.C(54, 60, 78);
            using (var b = new SolidBrush(trackColor)) ThemeRenderer.FillRounded(g, b, track, track.Height / 2f);
            float knob = track.Height - 6;
            float x = _checked ? track.Right - knob - 3 : track.X + 3;
            using (var b = new SolidBrush(Color.White))
                g.FillEllipse(b, x, track.Y + 3, knob, knob);
        }
    }

    internal sealed class SlimSlider : Control
    {
        private int _value = 42;
        private bool _dragging, _hover;
        public Color Accent = ThemeRenderer.DefaultAccent;
        public event EventHandler ValueChanged;

        public int Value
        {
            get { return _value; }
            set
            {
                int v = Math.Max(0, Math.Min(80, value));
                if (v != _value) { _value = v; Invalidate(); if (ValueChanged != null) ValueChanged(this, EventArgs.Empty); }
            }
        }

        public SlimSlider()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Height = 24;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; if (!_dragging) Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _dragging = true; SetFromX(e.X); base.OnMouseDown(e); }
        protected override void OnMouseMove(MouseEventArgs e) { if (_dragging) SetFromX(e.X); base.OnMouseMove(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _dragging = false; Invalidate(); base.OnMouseUp(e); }

        private void SetFromX(int x)
        {
            float pad = 9;
            float t = (x - pad) / Math.Max(1f, Width - pad * 2);
            Value = (int)Math.Round(Math.Max(0f, Math.Min(1f, t)) * 80f);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float y = Height / 2f;
            float pad = 9;
            float w = Width - pad * 2;
            using (var pen = new Pen(ThemeRenderer.C(50, 56, 74), 5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawLine(pen, pad, y, pad + w, y);
            float filled = w * (_value / 80f);
            if (filled > 0)
            {
                using (var pen = new Pen(Accent, 5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    g.DrawLine(pen, pad, y, pad + filled, y);
            }
            float knobX = pad + filled;
            float kr = _hover || _dragging ? 8f : 7f;
            using (var b = new SolidBrush(Color.FromArgb(60, Accent))) g.FillEllipse(b, knobX - kr - 3, y - kr - 3, (kr + 3) * 2, (kr + 3) * 2);
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, knobX - kr, y - kr, kr * 2, kr * 2);
        }
    }

    internal sealed class StyleChip : Control
    {
        public int Index;
        public string Label = "";
        public bool Selected;
        public Color Accent = ThemeRenderer.DefaultAccent;
        private bool _hover;

        public StyleChip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = ThemeRenderer.Font(6.5f, FontStyle.Bold);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            var fill = Selected ? ThemeRenderer.WithAlpha(Accent, 45) : (_hover ? ThemeRenderer.C(30, 34, 47) : ThemeRenderer.C(22, 26, 37));
            using (var b = new SolidBrush(fill)) ThemeRenderer.FillRounded(g, b, r, 6f);
            using (var pen = new Pen(Selected ? Accent : ThemeRenderer.C(43, 48, 63), Selected ? 1.5f : 1f))
                ThemeRenderer.DrawRounded(g, pen, r, 6f);
            using (var b = new SolidBrush(Selected ? Color.White : ThemeRenderer.Muted))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };
                g.DrawString(Label, Font, b, r, sf);
                sf.Dispose();
            }
        }
    }

    internal sealed class DarkMenuColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return ThemeRenderer.C(19, 22, 32); } }
        public override Color MenuItemSelected { get { return ThemeRenderer.C(37, 42, 58); } }
        public override Color MenuItemBorder { get { return Color.Transparent; } }
        public override Color MenuBorder { get { return ThemeRenderer.C(52, 58, 76); } }
        public override Color ImageMarginGradientBegin { get { return ThemeRenderer.C(19, 22, 32); } }
        public override Color ImageMarginGradientMiddle { get { return ThemeRenderer.C(19, 22, 32); } }
        public override Color ImageMarginGradientEnd { get { return ThemeRenderer.C(19, 22, 32); } }
        public override Color SeparatorDark { get { return ThemeRenderer.C(44, 49, 64); } }
        public override Color SeparatorLight { get { return ThemeRenderer.C(44, 49, 64); } }
    }

    internal sealed class GameSelector : Control
    {
        private readonly List<string> _items = new List<string>();
        private int _selectedIndex = -1;
        private bool _hover;
        private ContextMenuStrip _openMenu;

        public event EventHandler SelectedIndexChanged;

        public GameSelector()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            Font = ThemeRenderer.Font(9.5f);
            Height = 34;
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int v = _items.Count == 0 ? -1 : Math.Max(0, Math.Min(_items.Count - 1, value));
                if (v != _selectedIndex)
                {
                    _selectedIndex = v;
                    Invalidate();
                    if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
                }
            }
        }

        public void SetItems(IEnumerable<string> items)
        {
            _items.Clear();
            _items.AddRange(items);
            _selectedIndex = _items.Count > 0 ? 0 : -1;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (_items.Count == 0) return;
            ShowMenu();
        }

        private void ShowMenu()
        {
            if (_openMenu != null)
            {
                try { _openMenu.Dispose(); } catch { }
                _openMenu = null;
            }
            var menu = new ContextMenuStrip
            {
                Renderer = new ToolStripProfessionalRenderer(new DarkMenuColorTable()),
                BackColor = ThemeRenderer.C(19, 22, 32),
                ForeColor = ThemeRenderer.Text,
                Font = Font,
                ShowImageMargin = false,
                ShowCheckMargin = true,
                Padding = new Padding(4)
            };
            menu.MaximumSize = new Size(Math.Max(Width, 320), 380);
            for (int i = 0; i < _items.Count; i++)
            {
                int index = i;
                var item = new ToolStripMenuItem(_items[i])
                {
                    Padding = new Padding(6, 4, 6, 4),
                    Checked = i == _selectedIndex,
                    Font = new Font(Font, i == _selectedIndex ? FontStyle.Bold : FontStyle.Regular)
                };
                item.Click += (s, e) => SelectedIndex = index;
                menu.Items.Add(item);
            }
            _openMenu = menu;
            menu.Show(this, new Point(0, Height + 4));
        }

        private static string Trim(string text, Graphics g, Font font, float width)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (g.MeasureString(text, font).Width <= width) return text;
            while (text.Length > 3 && g.MeasureString(text + "…", font).Width > width)
                text = text.Substring(0, text.Length - 1);
            return text.TrimEnd() + "…";
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _openMenu != null)
            {
                try { _openMenu.Dispose(); } catch { }
                _openMenu = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var r = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            using (var b = new SolidBrush(ThemeRenderer.CardBg2))
                ThemeRenderer.FillRounded(g, b, r, 8f);
            using (var pen = new Pen(_hover ? ThemeRenderer.WithAlpha(ThemeRenderer.DefaultAccent, 150) : ThemeRenderer.C(46, 52, 68), 1f))
                ThemeRenderer.DrawRounded(g, pen, r, 8f);

            string text = _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : "Нет игр";
            text = Trim(text, g, Font, Width - 42);
            using (var b = new SolidBrush(ThemeRenderer.Text))
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                g.DrawString(text, Font, b, new RectangleF(12, 0, Width - 38, Height), sf);

            using (var pen = new Pen(ThemeRenderer.Muted, 1.8f))
            {
                float x = Width - 18, y = Height / 2f - 1;
                g.DrawLine(pen, x - 4, y - 2, x, y + 2);
                g.DrawLine(pen, x, y + 2, x + 4, y - 2);
            }
        }
    }

    internal sealed class PreviewPanel : Control
    {
        public Image PreviewImage;
        public Color Accent = ThemeRenderer.DefaultAccent;
        public string GameTitle = "Вся библиотека";
        public bool Covers = true;
        public int Dim = 42;
        public IList<string> SidebarGames = new List<string>();

        public PreviewPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = ThemeRenderer.CardBg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            var outer = new RectangleF(0.5f, 0.5f, Width - 1, Height - 1);
            using (var path = ThemeRenderer.Rounded(outer, 14f))
            {
                using (var b = new SolidBrush(ThemeRenderer.CardBg)) g.FillPath(b, path);
                var old = g.Clip;
                g.SetClip(path);
                DrawContent(g, outer);
                g.Clip = old;
                using (var pen = new Pen(ThemeRenderer.C(47, 52, 70), 1f)) g.DrawPath(pen, path);
            }
        }

        private void DrawContent(Graphics g, RectangleF outer)
        {
            float top = 32f;
            float side = 178f;
            var topRect = new RectangleF(0, 0, outer.Width, top);
            using (var b = new SolidBrush(ThemeRenderer.C(20, 23, 33))) g.FillRectangle(b, topRect);
            using (var pen = new Pen(ThemeRenderer.C(38, 43, 57), 1f)) g.DrawLine(pen, 0, top, outer.Width, top);

            using (var f = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
            {
                g.DrawString("STEAM", f, b, 16, 10);
                g.DrawString("ВИД", f, b, 84, 10);
                g.DrawString("ДРУЗЬЯ", f, b, 128, 10);
                g.DrawString("ИГРЫ", f, b, 198, 10);
                g.DrawString("СПРАВКА", f, b, 246, 10);
            }
            using (var b = new SolidBrush(ThemeRenderer.C(48, 53, 69)))
                g.FillEllipse(b, outer.Width - 124, 9, 14, 14);
            using (var b = new SolidBrush(Accent))
                g.FillEllipse(b, outer.Width - 121, 12, 8, 8);
            using (var b = new SolidBrush(ThemeRenderer.C(56, 62, 80)))
                g.FillRectangle(b, outer.Width - 100, 9, 84, 14);
            using (var f = new Font("Segoe UI", 7f))
            using (var b = new SolidBrush(ThemeRenderer.Muted))
                g.DrawString("player", f, b, outer.Width - 94, 10);

            var sideRect = new RectangleF(0, top, side, outer.Height - top);
            using (var b = new SolidBrush(ThemeRenderer.C(14, 17, 25))) g.FillRectangle(b, sideRect);
            using (var pen = new Pen(ThemeRenderer.C(35, 40, 54), 1f)) g.DrawLine(pen, side, top, side, outer.Height);

            using (var f = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
                g.DrawString("БИБЛИОТЕКА", f, b, 16, top + 14);

            using (var b = new SolidBrush(ThemeRenderer.C(24, 28, 40)))
                ThemeRenderer.FillRounded(g, b, new RectangleF(14, top + 34, side - 28, 22), 6f);
            using (var f = new Font("Segoe UI", 8f))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
                g.DrawString("Поиск", f, b, 24, top + 38);

            var names = SidebarGames != null && SidebarGames.Count > 0
                ? SidebarGames.Take(7).ToList()
                : new List<string> { "Brawlhalla", "Counter-Strike 2", "ROB RUN", "Hollow Knight", "Terraria" };
            float y = top + 68;
            for (int i = 0; i < names.Count; i++)
            {
                bool active = i == 0;
                if (active)
                {
                    using (var b = new SolidBrush(ThemeRenderer.WithAlpha(Accent, 38)))
                        ThemeRenderer.FillRounded(g, b, new RectangleF(8, y - 4, side - 16, 24), 6f);
                    using (var b = new SolidBrush(Accent))
                        g.FillRectangle(b, 8, y - 4, 3, 24);
                }
                using (var b = new SolidBrush(active ? ThemeRenderer.Text : ThemeRenderer.Muted))
                    g.FillEllipse(b, 18, y + 5, 5, 5);
                using (var f = new Font("Segoe UI", 8.2f, active ? FontStyle.Bold : FontStyle.Regular))
                using (var b = new SolidBrush(active ? ThemeRenderer.Text : ThemeRenderer.Muted))
                    g.DrawString(Truncate(g, names[i], f, side - 52), f, b, 30, y + 1);
                y += 27;
            }

            var hero = new RectangleF(side, top, outer.Width - side, outer.Height - top);
            using (var b = new SolidBrush(ThemeRenderer.C(7, 9, 14))) g.FillRectangle(b, hero);
            if (PreviewImage != null)
            {
                ThemeRenderer.DrawImageCover(g, PreviewImage, hero);
            }
            else
            {
                using (var br = new LinearGradientBrush(hero, ThemeRenderer.C(34, 18, 74), ThemeRenderer.C(8, 30, 42), 25f))
                    g.FillRectangle(br, hero);
            }

            int dimAlpha = (int)(Dim * 1.4f);
            using (var br = new LinearGradientBrush(hero, Color.FromArgb(Math.Min(220, 95 + dimAlpha), 2, 3, 7), Color.FromArgb(0, 2, 3, 7), 0f))
                g.FillRectangle(br, hero);
            using (var br = new LinearGradientBrush(new RectangleF(hero.X, hero.Bottom - 120, hero.Width, 120), Color.FromArgb(0, 2, 3, 7), Color.FromArgb(200, 2, 3, 7), 90f))
                g.FillRectangle(br, hero.X, hero.Bottom - 120, hero.Width, 120);

            ThemeRenderer.DrawGlow(g, new RectangleF(hero.Right - 210, hero.Y - 70, 300, 220), Accent, 70);

            using (var b = new SolidBrush(Accent)) g.FillRectangle(b, hero.X + 22, hero.Y + 20, 24, 3);
            using (var f = new Font("Segoe UI", 7f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.C(190, 198, 214)))
                g.DrawString("БИБЛИОТЕКА", f, b, hero.X + 22, hero.Y + 30);

            using (var f = new Font("Segoe UI", 19f, FontStyle.Bold))
            using (var b = new SolidBrush(Color.White))
                g.DrawString(Truncate(g, GameTitle, f, hero.Width - 250), f, b, hero.X + 22, hero.Y + 48);
            using (var f = new Font("Segoe UI", 8f))
            using (var b = new SolidBrush(ThemeRenderer.C(185, 192, 208)))
                g.DrawString("Недавно · 12,4 ч · оформление Steam Studio", f, b, hero.X + 24, hero.Y + 82);

            var play = new RectangleF(hero.X + 22, hero.Bottom - 52, 110, 32);
            using (var br = new LinearGradientBrush(play, Accent, ThemeRenderer.Blend(Accent, ThemeRenderer.C(34, 211, 238), 0.35f), 0f))
                ThemeRenderer.FillRounded(g, br, play, 7f);
            using (var f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (var b = new SolidBrush(Color.White))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("▶  ИГРАТЬ", f, b, play, sf);
                sf.Dispose();
            }

            DrawCovers(g, hero);
        }

        private void DrawCovers(Graphics g, RectangleF hero)
        {
            if (!Covers) return;
            int n = 4;
            float cw = 52, ch = 72, gap = 8;
            float total = n * cw + (n - 1) * gap;
            float x = hero.Right - total - 18;
            float y = hero.Bottom - ch - 16;
            var names = SidebarGames != null && SidebarGames.Count > 0
                ? SidebarGames.Take(n).ToList()
                : new List<string> { "Brawlhalla", "CS2", "ROB RUN", "Hollow" };
            for (int i = 0; i < n; i++)
            {
                var r = new RectangleF(x + i * (cw + gap), y, cw, ch);
                using (var p = ThemeRenderer.Rounded(r, 5f))
                {
                    var old = g.Clip;
                    g.SetClip(p);
                    if (PreviewImage != null) ThemeRenderer.DrawImageCover(g, PreviewImage, r);
                    else
                    {
                        using (var b = new SolidBrush(ThemeRenderer.C(28, 31, 44))) g.FillRectangle(b, r);
                    }
                    using (var br = new LinearGradientBrush(new RectangleF(r.X, r.Y + ch * 0.45f, r.Width, ch * 0.55f), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(210, 0, 0, 0), 90f))
                        g.FillRectangle(br, r.X, r.Y + ch * 0.45f, r.Width, ch * 0.55f);
                    g.Clip = old;
                    using (var pen = new Pen(Color.FromArgb(70, 255, 255, 255), 1f)) g.DrawPath(pen, p);
                }
                using (var f = new Font("Segoe UI", 6.5f, FontStyle.Bold))
                using (var b = new SolidBrush(Color.White))
                {
                    var label = i < names.Count ? names[i] : "GAME";
                    g.DrawString(Truncate(g, label.ToUpperInvariant(), f, cw - 8), f, b, r.X + 4, r.Bottom - 14);
                }
            }
        }

        private static string Truncate(Graphics g, string text, Font f, float width)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (g.MeasureString(text, f).Width <= width) return text;
            while (text.Length > 3 && g.MeasureString(text + "…", f).Width > width)
                text = text.Substring(0, text.Length - 1);
            return text.TrimEnd() + "…";
        }
    }
}