using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SteamStudio
{
    internal sealed class StudioForm : Form
    {
        private const int ContentX = 244;
        private const int ContentW = 872;
        private const int TitleH = 50;

        private readonly Settings _settings;
        private readonly SteamService _steam;
        private readonly ArtworkService _art = new ArtworkService();
        private readonly SteamSkinService _skin;
        private Image _background;
        private bool _busy;
        private bool _loading;
        private bool _startHidden;
        private string _status = "";
        private bool _statusError;

        private PreviewPanel _preview;
        private StudioButton _btnChoose;
        private StudioButton _btnApply;
        private StudioButton _btnReset;
        private StudioButton _btnRestart;
        private readonly List<PresetCard> _presets = new List<PresetCard>();
        private readonly List<ColorDot> _dots = new List<ColorDot>();
        private SlimSlider _slider;
        private SwitchControl _switchCovers;
        private SwitchControl _switchAuto;
        private SwitchControl _switchInterface;
        private readonly List<StyleChip> _styleChips = new List<StyleChip>();
        private bool _skinActive;
        private string _skinMessage = "";
        private GameSelector _combo;
        private WindowButton _btnMin;
        private WindowButton _btnClose;
        private NotifyIcon _tray;
        private Timer _startupTimer;

        private static readonly Color[] Accents =
        {
            Color.FromArgb(139, 92, 246),
            Color.FromArgb(34, 211, 238),
            Color.FromArgb(244, 114, 182),
            Color.FromArgb(52, 211, 153),
            Color.FromArgb(245, 158, 11),
            Color.FromArgb(239, 68, 68)
        };

        public StudioForm(bool startHidden)
        {
            _startHidden = startHidden;
            _settings = Settings.Load();
            _steam = new SteamService();
            _steam.Detect();
            _skin = new SteamSkinService(_steam, _settings);
            _skin.StateChanged += OnSkinState;

            Text = "Steam Studio";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1140, 720);
            MinimumSize = MaximumSize = new Size(1140, 720);
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = ThemeRenderer.WindowBg;
            DoubleBuffered = true;
            KeyPreview = true;
            AllowDrop = true;

            BuildUi();
            LoadBackground();
            RefreshGameList();
            ApplySettings();
            EnsureAutostart();
            SetupTray();
            _skin.Start();

            DragEnter += OnImageDragEnter;
            DragDrop += OnImageDragDrop;
            Shown += (s, e) =>
            {
                if (_startHidden)
                {
                    Hide();
                    ShowInTaskbar = false;
                }
                else
                {
                    ShowInTaskbar = true;
                }
                Invalidate();
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x20000;
                return cp;
            }
        }

        protected override void SetVisibleCore(bool value)
        {
            if (!IsHandleCreated && _startHidden)
            {
                CreateHandle();
                value = false;
            }
            base.SetVisibleCore(value);
        }

        private void BuildUi()
        {
            _preview = new PreviewPanel
            {
                Location = new Point(ContentX, 132),
                Size = new Size(ContentW, 286)
            };
            _preview.AllowDrop = true;
            _preview.DragEnter += OnImageDragEnter;
            _preview.DragDrop += OnImageDragDrop;
            Controls.Add(_preview);

            _btnChoose = new StudioButton
            {
                Text = "Выбрать изображение",
                Style = StudioButtonStyle.Secondary,
                Glyph = "\uE8B9",
                Location = new Point(262, 474),
                Size = new Size(220, 36)
            };
            _btnChoose.Click += (s, e) => ChooseBackground();
            Controls.Add(_btnChoose);

            for (int i = 0; i < 4; i++)
            {
                var card = new PresetCard
                {
                    Index = i,
                    Location = new Point(262 + i * 52, 538),
                    Size = new Size(44, 32)
                };
                card.Click += (s, e) =>
                {
                    var c = (PresetCard)s;
                    SelectPreset(c.Index);
                };
                _presets.Add(card);
                Controls.Add(card);
            }

            for (int i = 0; i < Accents.Length; i++)
            {
                var dot = new ColorDot
                {
                    DotColor = Accents[i],
                    Location = new Point(512 + i * 29, 476),
                    Size = new Size(26, 26)
                };
                dot.Click += (s, e) =>
                {
                    var d = (ColorDot)s;
                    _settings.Accent = d.DotColor;
                    _settings.Save();
                    RefreshDots();
                    UpdatePreview();
                    SetStatus("Акцент обновлён.");
                };
                _dots.Add(dot);
                Controls.Add(dot);
            }

            _slider = new SlimSlider
            {
                Location = new Point(512, 534),
                Size = new Size(250, 24)
            };
            _slider.ValueChanged += (s, e) =>
            {
                _settings.Overlay = _slider.Value;
                _settings.Save();
                UpdatePreview();
                Invalidate(new Rectangle(770, 520, 60, 30));
            };
            Controls.Add(_slider);

            _switchCovers = new SwitchControl
            {
                Location = new Point(512, 572)
            };
            _switchCovers.CheckedChanged += (s, e) =>
            {
                if (_loading) return;
                _settings.CoversEnabled = _switchCovers.Checked;
                _settings.Save();
                UpdatePreview();
            };
            Controls.Add(_switchCovers);

            _switchAuto = new SwitchControl
            {
                Location = new Point(244, 674)
            };
            _switchAuto.CheckedChanged += (s, e) => ToggleAutostart();
            Controls.Add(_switchAuto);

            _combo = new GameSelector
            {
                Location = new Point(842, 474),
                Size = new Size(256, 34)
            };
            _combo.SelectedIndexChanged += (s, e) =>
            {
                if (_loading) return;
                var game = SelectedGame();
                _settings.SelectedAppId = game != null ? game.AppId : "0";
                _settings.Save();
                UpdatePreview();
            };
            Controls.Add(_combo);

            _btnRestart = new StudioButton
            {
                Text = "Перезапустить Steam",
                Style = StudioButtonStyle.Secondary,
                Glyph = "\uE72C",
                Location = new Point(842, 596),
                Size = new Size(256, 28)
            };
            _btnRestart.Font = ThemeRenderer.Font(8f, FontStyle.Bold);
            _btnRestart.Click += (s, e) => RestartSteam();
            Controls.Add(_btnRestart);

            _switchInterface = new SwitchControl
            {
                Location = new Point(1056, 532)
            };
            _switchInterface.CheckedChanged += (s, e) => ToggleInterface();
            Controls.Add(_switchInterface);

            string[] styleNames = { "Стекло", "Аврора", "Неон", "Минимал" };
            for (int i = 0; i < 4; i++)
            {
                var chip = new StyleChip
                {
                    Index = i,
                    Label = styleNames[i],
                    Location = new Point(842 + i * 64, 562),
                    Size = new Size(58, 24)
                };
                chip.Click += (s, e) =>
                {
                    var c = (StyleChip)s;
                    _settings.InterfaceStyle = c.Index;
                    _settings.Save();
                    RefreshStyleChips();
                    if (_settings.InterfaceEnabled)
                    {
                        var ignored = _skin.ApplyNow(true);
                        SetStatus("Стиль интерфейса: " + c.Label);
                    }
                };
                _styleChips.Add(chip);
                Controls.Add(chip);
            }

            _btnReset = new StudioButton
            {
                Text = "Сбросить",
                Style = StudioButtonStyle.Ghost,
                Location = new Point(760, 672),
                Size = new Size(120, 36)
            };
            _btnReset.Click += (s, e) => ResetArtwork();
            Controls.Add(_btnReset);

            _btnApply = new StudioButton
            {
                Text = "Применить",
                Style = StudioButtonStyle.Primary,
                Glyph = "\uE768",
                Location = new Point(896, 666),
                Size = new Size(220, 44)
            };
            _btnApply.Click += (s, e) => ApplyTheme();
            Controls.Add(_btnApply);

            _btnMin = new WindowButton { IsClose = false, Location = new Point(1050, 8), Size = new Size(38, 30) };
            _btnMin.Click += (s, e) => WindowState = FormWindowState.Minimized;
            Controls.Add(_btnMin);

            _btnClose = new WindowButton { IsClose = true, Location = new Point(1092, 8), Size = new Size(38, 30) };
            _btnClose.Click += (s, e) => CloseApp();
            Controls.Add(_btnClose);
        }

        private void ApplySettings()
        {
            _loading = true;
            _switchCovers.Checked = _settings.CoversEnabled;
            _switchAuto.Checked = _settings.AutoStart;
            _switchInterface.Checked = _settings.InterfaceEnabled;
            _slider.Value = _settings.Overlay;
            _loading = false;
            RefreshPresets();
            RefreshDots();
            RefreshStyleChips();
            UpdatePreview();
        }

        private void LoadBackground()
        {
            if (_background != null)
            {
                _background.Dispose();
                _background = null;
            }

            if (!string.IsNullOrEmpty(_settings.BackgroundPath) && File.Exists(_settings.BackgroundPath))
            {
                try
                {
                    _background = ThemeRenderer.LoadBackground(_settings.BackgroundPath, 2200);
                }
                catch
                {
                    _settings.BackgroundPath = "";
                    _settings.PresetIndex = 0;
                }
            }
            if (_background == null)
            {
                int idx = _settings.PresetIndex < 0 ? 0 : _settings.PresetIndex;
                _background = ThemeRenderer.CreatePreset(idx, _settings.Accent);
            }
        }

        private void RefreshGameList()
        {
            _loading = true;
            var names = new List<string> { "Вся библиотека" };
            names.AddRange(_steam.Games.Select(g => g.Name));
            _combo.SetItems(names);

            int index = 0;
            if (!string.IsNullOrEmpty(_settings.SelectedAppId) && _settings.SelectedAppId != "0")
            {
                for (int i = 0; i < _steam.Games.Count; i++)
                {
                    if (_steam.Games[i].AppId == _settings.SelectedAppId) { index = i + 1; break; }
                }
            }
            _combo.SelectedIndex = index;
            _loading = false;
        }

        private SteamGame SelectedGame()
        {
            int i = _combo != null ? _combo.SelectedIndex : 0;
            if (i <= 0 || i - 1 >= _steam.Games.Count) return null;
            return _steam.Games[i - 1];
        }

        private void RefreshPresets()
        {
            foreach (var p in _presets)
            {
                p.Selected = p.Index == _settings.PresetIndex;
                p.Accent = _settings.Accent;
                p.Invalidate();
            }
        }

        private void RefreshDots()
        {
            foreach (var d in _dots)
            {
                d.Selected = d.DotColor.ToArgb() == _settings.Accent.ToArgb();
                d.Invalidate();
            }
        }

        private void RefreshStyleChips()
        {
            foreach (var chip in _styleChips)
            {
                chip.Selected = chip.Index == _settings.InterfaceStyle;
                chip.Accent = _settings.Accent;
                chip.Invalidate();
            }
        }

        private void ToggleInterface()
        {
            if (_loading) return;
            _settings.InterfaceEnabled = _switchInterface.Checked;
            _settings.Save();

            string error;
            if (_settings.InterfaceEnabled)
            {
                if (!_skin.ConfigureSteamAutostart(out error))
                    SetStatus("Автозапуск Steam: " + error, true);
                var ignored = _skin.ApplyNow(true);
                SetStatus("Интерфейс включён. Если не применился — перезапусти Steam.");
            }
            else
            {
                var ignored = _skin.RemoveNow();
                _skin.RestoreSteamAutostart(out error);
                SetStatus("Интерфейс выключен.");
            }
            Invalidate();
        }

        private void OnSkinState(bool active, string message)
        {
            _skinActive = active;
            _skinMessage = message;
            if (!IsHandleCreated) return;
            try
            {
                BeginInvoke(new Action(() =>
                {
                    _skinActive = active;
                    _skinMessage = message;
                    Invalidate();
                    if (active)
                    {
                        if (_status.IndexOf("Интерфейс", StringComparison.OrdinalIgnoreCase) >= 0)
                            SetStatus("Интерфейс активен.");
                    }
                    else if (!active && _settings.InterfaceEnabled &&
                        (message.IndexOf("перезапусти", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         message.IndexOf("ошибка", StringComparison.OrdinalIgnoreCase) >= 0))
                        SetStatus(message, true);
                }));
            }
            catch { }
        }

        private void UpdatePreview()
        {
            if (_preview == null) return;
            _preview.PreviewImage = _background;
            _preview.Accent = _settings.Accent;
            _preview.Covers = _settings.CoversEnabled;
            _preview.Dim = _settings.Overlay;
            var game = SelectedGame();
            _preview.GameTitle = game != null ? game.Name : "Вся библиотека";
            _preview.SidebarGames = _steam.Games.Take(7).Select(g => g.Name).ToList();
            _preview.Invalidate();
        }

        private void SelectPreset(int index)
        {
            _settings.PresetIndex = index;
            _settings.BackgroundPath = "";
            _settings.Save();
            LoadBackground();
            RefreshPresets();
            UpdatePreview();
            SetStatus("Пресет применён.");
        }

        private void ChooseBackground(string path = null)
        {
            if (string.IsNullOrEmpty(path))
            {
                using (var dlg = new OpenFileDialog())
                {
                    dlg.Title = "Фон для библиотеки Steam";
                    dlg.Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp|Все файлы|*.*";
                    dlg.Multiselect = false;
                    if (dlg.ShowDialog(this) != DialogResult.OK) return;
                    path = dlg.FileName;
                }
            }

            try
            {
                _settings.ImportBackground(path);
                LoadBackground();
                RefreshPresets();
                UpdatePreview();
                SetStatus("Фон загружен: " + Path.GetFileName(path));
            }
            catch (Exception ex)
            {
                SetStatus("Не удалось открыть изображение: " + ex.Message, true);
            }
        }

        private void ToggleAutostart()
        {
            if (_loading) return;
            bool desired = _switchAuto.Checked;
            string error;
            bool ok = desired ? StartupService.Enable(out error) : StartupService.Disable(out error);
            if (!ok)
            {
                _loading = true;
                _switchAuto.Checked = !desired;
                _loading = false;
                SetStatus("Автозапуск: " + ShortPath(error, 90), true);
                return;
            }

            _settings.AutoStart = desired;
            _settings.Save();
            SetStatus(desired ? "Автозапуск включён." : "Автозапуск отключён.");
        }

        private void EnsureAutostart()
        {
            if (_settings.FirstRun)
            {
                _settings.FirstRun = false;
                _settings.AutoStart = true;
                _settings.Save();
            }

            if (_settings.AutoStart)
            {
                string error;
                if (!StartupService.Enable(out error) && !StartupService.IsEnabled())
                {
                    _settings.AutoStart = false;
                    _settings.Save();
                    _loading = true;
                    _switchAuto.Checked = false;
                    _loading = false;
                    SetStatus("Автозапуск недоступен: " + error, true);
                }
            }

            if (_settings.InterfaceEnabled)
            {
                string skinError;
                _skin.ConfigureSteamAutostart(out skinError);
            }
            else
            {
                string skinError;
                _skin.RestoreSteamAutostart(out skinError);
            }
        }

        private async void ApplyTheme()
        {
            if (_busy) return;
            if (!_steam.Found)
            {
                MessageBox.Show(this, _steam.Error + "\n\nУстанови Steam и запусти его один раз, затем открой Steam Studio снова.",
                    "Steam не найден", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (_steam.Accounts.Count == 0)
            {
                MessageBox.Show(this, "Не найдены профили Steam. Запусти Steam и войди в аккаунт.",
                    "Нет профилей", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var game = SelectedGame();
            var games = game == null ? _steam.Games.ToList() : new List<SteamGame> { game };
            if (games.Count == 0)
            {
                MessageBox.Show(this, "В библиотеке не найдено установленных игр.", "Пустая библиотека",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _busy = true;
            _btnApply.Enabled = false;
            _btnReset.Enabled = false;
            _btnApply.Text = "Применяю...";
            SetStatus("Применяю оформление: " + games.Count + " " + Plural(games.Count, "игра", "игры", "игр") + "...");

            var bg = (Image)_background.Clone();
            var accent = _settings.Accent;
            var covers = _settings.CoversEnabled;
            var overlay = _settings.Overlay;
            bool artOk = true;
            string artError = "";
            try
            {
                try
                {
                    int done = 0;
                    await Task.Run(() =>
                    {
                        done = _art.Apply(_steam, games, bg, accent, covers, overlay, null);
                    });
                }
                catch (Exception ex)
                {
                    artOk = false;
                    artError = ex.Message;
                }

                if (_settings.InterfaceEnabled)
                    await ApplyInterfaceAsync(true);
                else
                    await _skin.RemoveNow();

                if (!artOk)
                    SetStatus("Интерфейс оформлен. Обложки: " + artError, true);
                else if (_tray != null && _tray.Visible)
                    _tray.ShowBalloonTip(2500, "Steam Studio", "Оформление применено.", ToolTipIcon.Info);
            }
            catch (Exception ex)
            {
                SetStatus("Ошибка: " + ex.Message, true);
            }
            finally
            {
                bg.Dispose();
                _btnApply.Text = "Применить";
                _btnApply.Enabled = true;
                _btnReset.Enabled = true;
                _busy = false;
            }
        }

        private async void ResetArtwork()
        {
            if (_busy) return;
            if (!_art.HasBackups() && !_settings.InterfaceEnabled && !_settings.SteamAutostartManaged)
            {
                SetStatus("Нечего сбрасывать: изменений нет.");
                return;
            }
            if (MessageBox.Show(this, "Вернуть стандартные обложки и отключить оформление интерфейса?\nВсе изменения Steam Studio будут отменены.",
                    "Сброс оформления", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            _busy = true;
            _btnApply.Enabled = false;
            _btnReset.Enabled = false;
            SetStatus("Возвращаю стандартный вид...");
            int count = 0;
            try
            {
                if (_art.HasBackups())
                    await Task.Run(() => { count = _art.Restore(_steam, null); });

                _settings.InterfaceEnabled = false;
                _settings.Save();
                _loading = true;
                _switchInterface.Checked = false;
                _loading = false;

                await _skin.RemoveNow();
                string error;
                _skin.RestoreSteamAutostart(out error);
                SetStatus("Сброшено. Файлов: " + count + ". Перезапусти Steam.");
            }
            catch (Exception ex)
            {
                SetStatus("Ошибка сброса: " + ex.Message, true);
            }
            finally
            {
                _btnApply.Enabled = true;
                _btnReset.Enabled = true;
                _busy = false;
                Invalidate();
            }
        }

        private async Task<bool> ApplyInterfaceAsync(bool interactive)
        {
            if (!_settings.InterfaceEnabled)
            {
                await _skin.RemoveNow();
                return false;
            }

            string error;
            _skin.ConfigureSteamAutostart(out error);

            if (!_skin.IsCdpAvailable())
            {
                bool restart = !_steam.IsRunning;
                if (_steam.IsRunning && interactive)
                {
                    restart = MessageBox.Show(this,
                        "Чтобы оформить интерфейс, Steam нужно один раз перезапустить с режимом оформления.\nПерезапустить сейчас?",
                        "Оформление интерфейса", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
                }
                if (!restart)
                {
                    SetStatus("Обложки применены. Для интерфейса перезапусти Steam.", true);
                    return false;
                }

                SetStatus(_steam.IsRunning ? "Перезапускаю Steam с оформлением..." : "Запускаю Steam с оформлением...");
                bool ok = await Task.Run(() => _skin.RestartSteamWithDebug(out error));
                if (!ok)
                {
                    SetStatus("Steam не перезапустился: " + error, true);
                    return false;
                }
            }

            bool applied = await _skin.ApplyNow(true);
            if (applied)
                SetStatus("Готово: обложки и интерфейс оформлены.");
            else
                SetStatus("Обложки применены. Интерфейс ждёт перезапуска Steam.", true);
            return applied;
        }

        private async void RestartSteam()
        {
            if (_busy) return;
            if (!_steam.Found) return;
            if (MessageBox.Show(this, "Закрыть и снова открыть Steam?\nНесохранённые данные в играх могут быть потеряны.",
                    "Перезапуск Steam", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            _busy = true;
            _btnRestart.Enabled = false;
            SetStatus("Перезапускаю Steam...");
            try
            {
                await Task.Run(() =>
                {
                    if (_settings.InterfaceEnabled)
                    {
                        string error;
                        _skin.RestartSteamWithDebug(out error);
                    }
                    else _steam.RestartSteam(null);
                });
                if (_settings.InterfaceEnabled) await _skin.ApplyNow(true);
                SetStatus("Steam перезапущен.");
            }
            catch (Exception ex)
            {
                SetStatus("Не удалось перезапустить Steam: " + ex.Message, true);
            }
            finally
            {
                _btnRestart.Enabled = true;
                _busy = false;
            }
        }

        private static string Plural(int n, string one, string few, string many)
        {
            int mod10 = n % 10, mod100 = n % 100;
            if (mod10 == 1 && mod100 != 11) return one;
            if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return few;
            return many;
        }

        private void SetStatus(string text, bool error = false)
        {
            _status = text ?? "";
            _statusError = error;
            Invalidate(new Rectangle(ContentX, 660, ContentW, 50));
        }

        private void SetupTray()
        {
            Icon icon = null;
            try { icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { }
            if (icon == null) icon = SystemIcons.Application;

            var menu = new ContextMenuStrip();
            menu.Items.Add("Открыть Steam Studio", null, (s, e) => ShowFromTray());
            menu.Items.Add("Применить оформление", null, (s, e) => { ShowFromTray(); ApplyTheme(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Выход", null, (s, e) => CloseApp());

            _tray = new NotifyIcon
            {
                Icon = icon,
                Text = "Steam Studio — фон и оформление библиотеки",
                Visible = true,
                ContextMenuStrip = menu
            };
            _tray.DoubleClick += (s, e) => ShowFromTray();

            if (_startHidden)
            {
                _startupTimer = new Timer { Interval = 700 };
                _startupTimer.Tick += (s, e) =>
                {
                    _startupTimer.Stop();
                    _startupTimer.Dispose();
                    _startupTimer = null;
                    try { _tray.ShowBalloonTip(2500, "Steam Studio", "Приложение работает в фоне. Оформление Steam готово.", ToolTipIcon.Info); }
                    catch { }
                };
                _startupTimer.Start();
            }
        }

        private void ShowFromTray()
        {
            _startHidden = false;
            ShowInTaskbar = true;
            if (!Visible) Show();
            WindowState = FormWindowState.Normal;
            Show();
            Activate();
            BringToFront();
        }

        private void CloseApp()
        {
            if (_tray != null) _tray.Visible = false;
            Close();
        }

        private void OnImageDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0 && IsImage(files[0]))
                {
                    e.Effect = DragDropEffects.Copy;
                    return;
                }
            }
            e.Effect = DragDropEffects.None;
        }

        private void OnImageDragDrop(object sender, DragEventArgs e)
        {
            if (e.Data == null) return;
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files != null && files.Length > 0 && IsImage(files[0])) ChooseBackground(files[0]);
        }

        private static bool IsImage(string path)
        {
            var ext = Path.GetExtension(path).ToLowerInvariant();
            return ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".bmp";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (var b = new SolidBrush(ThemeRenderer.WindowBg)) g.FillRectangle(b, ClientRectangle);
            ThemeRenderer.DrawGlow(g, new RectangleF(ClientSize.Width - 520, -260, 720, 620), _settings.Accent, 26);

            DrawSidebar(g);
            DrawHeader(g);
            DrawCards(g);
            DrawFooter(g);
            DrawTitleBar(g);
        }

        private void DrawTitleBar(Graphics g)
        {
            using (var pen = new Pen(ThemeRenderer.C(28, 32, 44), 1f))
                g.DrawLine(pen, 0, TitleH - 1, Width, TitleH - 1);

            var logoRect = new RectangleF(22, 12, 26, 26);
            using (var br = new LinearGradientBrush(logoRect, _settings.Accent, ThemeRenderer.Blend(_settings.Accent, ThemeRenderer.C(34, 211, 238), 0.5f), 25f))
            using (var p = ThemeRenderer.Rounded(logoRect, 7f)) g.FillPath(br, p);
            using (var f = new Font("Segoe UI", 12f, FontStyle.Bold))
            using (var b = new SolidBrush(Color.White))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("S", f, b, logoRect, sf);
                sf.Dispose();
            }

            using (var f = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Text))
                g.DrawString("STEAM STUDIO", f, b, 58, 15);
            using (var f = new Font("Segoe UI", 7.5f))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
                g.DrawString("custom library", f, b, 167, 18);

            var pill = new RectangleF(244, 14, 154, 22);
            using (var b = new SolidBrush(ThemeRenderer.C(20, 24, 34)))
                ThemeRenderer.FillRounded(g, b, pill, 11f);
            using (var b = new SolidBrush(_steam.Found ? ThemeRenderer.Green : ThemeRenderer.C(239, 68, 68)))
                g.FillEllipse(b, 254, 22, 6, 6);
            using (var f = new Font("Segoe UI", 7.5f, FontStyle.Bold))
            using (var b = new SolidBrush(_steam.Found ? ThemeRenderer.C(160, 235, 210) : ThemeRenderer.C(255, 170, 178)))
                g.DrawString(_steam.Found ? "STEAM НАЙДЕН" : "STEAM НЕ НАЙДЕН", f, b, 266, 18);
        }

        private void DrawSidebar(Graphics g)
        {
            using (var b = new SolidBrush(ThemeRenderer.SidebarBg))
                g.FillRectangle(b, 0, TitleH, 220, Height - TitleH);
            using (var pen = new Pen(ThemeRenderer.C(28, 32, 44), 1f))
                g.DrawLine(pen, 219, TitleH, 219, Height);

            var mark = new RectangleF(24, 80, 38, 38);
            using (var br = new LinearGradientBrush(mark, _settings.Accent, ThemeRenderer.Blend(_settings.Accent, ThemeRenderer.C(34, 211, 238), 0.55f), 25f))
            using (var p = ThemeRenderer.Rounded(mark, 10f)) g.FillPath(br, p);
            using (var f = new Font("Segoe UI", 17f, FontStyle.Bold))
            using (var b = new SolidBrush(Color.White))
            {
                var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("S", f, b, mark, sf);
                sf.Dispose();
            }

            using (var f = new Font("Segoe UI", 13f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Text))
                g.DrawString("STEAM", f, b, 74, 82);
            using (var f = new Font("Segoe UI", 7f, FontStyle.Bold))
            using (var b = new SolidBrush(_settings.Accent))
                g.DrawString("S T U D I O", f, b, 75, 103);

            using (var f = new Font("Segoe UI", 8f))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
            {
                g.DrawString("ФОН И ОФОРМЛЕНИЕ", f, b, 24, 145);
                g.DrawString("БИБЛИОТЕКИ STEAM", f, b, 24, 160);
            }

            using (var pen = new Pen(ThemeRenderer.C(30, 34, 47), 1f))
                g.DrawLine(pen, 24, 190, 196, 190);

            using (var f = new Font("Segoe UI", 7f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
                g.DrawString("СОСТОЯНИЕ", f, b, 24, 208);

            var statusCard = new RectangleF(24, 226, 172, 116);
            using (var b = new SolidBrush(ThemeRenderer.C(17, 20, 29)))
                ThemeRenderer.FillRounded(g, b, statusCard, 12f);
            using (var pen = new Pen(ThemeRenderer.C(35, 40, 54), 1f))
                ThemeRenderer.DrawRounded(g, pen, statusCard, 12f);
            using (var b = new SolidBrush(_steam.Found ? ThemeRenderer.Green : ThemeRenderer.C(239, 68, 68)))
                g.FillEllipse(b, 38, 243, 7, 7);
            using (var f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Text))
                g.DrawString(_steam.Found ? "Steam найден" : "Steam не найден", f, b, 52, 238);
            using (var f = new Font("Segoe UI", 7.5f))
            using (var b = new SolidBrush(ThemeRenderer.Muted))
            {
                g.DrawString(_steam.Games.Count + " " + Plural(_steam.Games.Count, "игра", "игры", "игр"), f, b, 38, 262);
                g.DrawString(_steam.Accounts.Count + " " + Plural(_steam.Accounts.Count, "профиль", "профиля", "профилей"), f, b, 38, 280);
                var path = string.IsNullOrEmpty(_steam.SteamPath) ? "путь не найден" : ShortPath(_steam.SteamPath, 24);
                g.DrawString(path, f, b, 38, 316);
            }

            string skinText = !_settings.InterfaceEnabled ? "Интерфейс: выкл" : (_skinActive ? "Интерфейс: активен" : "Интерфейс: ожидает");
            Color skinColor = !_settings.InterfaceEnabled ? ThemeRenderer.Muted2 : (_skinActive ? ThemeRenderer.Green : ThemeRenderer.C(245, 180, 80));
            using (var f = new Font("Segoe UI", 7.2f, FontStyle.Bold))
            using (var b = new SolidBrush(skinColor))
                g.DrawString(skinText, f, b, 38, 298);

            using (var f = new Font("Segoe UI", 7f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
                g.DrawString("СОВЕТ", f, b, 24, 354);
            var tip = new RectangleF(24, 372, 172, 106);
            using (var b = new SolidBrush(ThemeRenderer.C(17, 20, 29)))
                ThemeRenderer.FillRounded(g, b, tip, 12f);
            using (var pen = new Pen(ThemeRenderer.C(35, 40, 54), 1f))
                ThemeRenderer.DrawRounded(g, pen, tip, 12f);
            using (var b = new SolidBrush(_settings.Accent))
                g.FillRectangle(b, 38, 388, 18, 3);
            using (var f = new Font("Segoe UI", 7.7f))
            using (var b = new SolidBrush(ThemeRenderer.Muted))
            {
                g.DrawString("Первый раз перезапусти", f, b, 38, 402);
                g.DrawString("Steam — дальше тема", f, b, 38, 418);
                g.DrawString("и обложки держатся", f, b, 38, 434);
                g.DrawString("сами.", f, b, 38, 450);
            }

            using (var f = new Font("Segoe UI", 7f))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
            {
                g.DrawString("v1.0  ·  O'Block", f, b, 24, 662);
                g.DrawString("Все изменения обратимы", f, b, 24, 679);
            }
        }

        private void DrawHeader(Graphics g)
        {
            using (var f = new Font("Segoe UI", 7f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
                g.DrawString("STEAM STUDIO  /  ОФОРМЛЕНИЕ", f, b, ContentX, 64);
            using (var f = new Font("Segoe UI", 20f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Text))
                g.DrawString("Оформление Steam", f, b, ContentX, 78);
            using (var f = new Font("Segoe UI", 8.5f))
            using (var b = new SolidBrush(ThemeRenderer.Muted))
                g.DrawString("Фон, обложки и стеклянный интерфейс. Работает поверх клиента — файлы Steam не меняются.", f, b, ContentX, 110);

            var pill = new RectangleF(986, 78, 130, 24);
            using (var b = new SolidBrush(ThemeRenderer.C(20, 24, 34)))
                ThemeRenderer.FillRounded(g, b, pill, 12f);
            Color pc = !_settings.InterfaceEnabled ? ThemeRenderer.Muted2 : (_skinActive ? ThemeRenderer.Green : ThemeRenderer.C(245, 180, 80));
            using (var b = new SolidBrush(pc)) g.FillEllipse(b, 997, 87, 6, 6);
            using (var f = new Font("Segoe UI", 6.8f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Muted))
                g.DrawString(!_settings.InterfaceEnabled ? "ИНТЕРФЕЙС ВЫКЛ" : (_skinActive ? "ИНТЕРФЕЙС АКТИВЕН" : "ИНТЕРФЕЙС ОЖИДАЕТ"), f, b, 1009, 82);
        }

        private void DrawCards(Graphics g)
        {
            var left = new RectangleF(ContentX, 432, 560, 214);
            var right = new RectangleF(824, 432, 292, 214);
            DrawCard(g, left);
            DrawCard(g, right);

            using (var f = new Font("Segoe UI", 7f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
            {
                g.DrawString("ФОН", f, b, 262, 456);
                g.DrawString("ПРЕСЕТЫ", f, b, 262, 520);
                g.DrawString("АКЦЕНТ", f, b, 512, 456);
                g.DrawString("ЗАТЕМНЕНИЕ", f, b, 512, 516);
                g.DrawString("ОБЛОЖКИ", f, b, 512, 570);
                g.DrawString("ИГРА", f, b, 842, 456);
                g.DrawString("СТИЛЬ", f, b, 842, 546);
            }

            using (var f = new Font("Segoe UI", 7f))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
            {
                g.DrawString("JPG, PNG, BMP · до 20 МБ", f, b, 262, 580);
                g.DrawString(_settings.Overlay + "%", f, b, 760, 537);
            }

            using (var f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Text))
                g.DrawString("Создавать обложки", f, b, 562, 572);
            using (var f = new Font("Segoe UI", 7f))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
            {
                g.DrawString("Портрет, фон и логотип", f, b, 562, 590);
                g.DrawString("с названием игры", f, b, 562, 604);
            }

            int count = _steam.Games.Count;
            int accounts = _steam.Accounts.Count;
            using (var f = new Font("Segoe UI", 7.5f))
            using (var b = new SolidBrush(ThemeRenderer.Muted))
            {
                g.DrawString(count + " " + Plural(count, "игра", "игры", "игр") + "  ·  " +
                             accounts + " " + Plural(accounts, "профиль", "профиля", "профилей"), f, b, 842, 514);
            }
            using (var f = new Font("Segoe UI", 8.2f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Text))
                g.DrawString("Оформлять интерфейс", f, b, 842, 530);
            using (var f = new Font("Segoe UI", 7f))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
                g.DrawString("Перезапусти Steam один раз — тема держится сама.", f, b, 842, 630);
        }

        private static void DrawCard(Graphics g, RectangleF r)
        {
            using (var b = new SolidBrush(ThemeRenderer.CardBg))
                ThemeRenderer.FillRounded(g, b, r, 16f);
            using (var pen = new Pen(ThemeRenderer.Border, 1f))
                ThemeRenderer.DrawRounded(g, pen, r, 16f);
        }

        private void DrawFooter(Graphics g)
        {
            using (var pen = new Pen(ThemeRenderer.C(31, 35, 48), 1f))
                g.DrawLine(pen, ContentX, 658, 1116, 658);

            using (var f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (var b = new SolidBrush(ThemeRenderer.Text))
                g.DrawString("Запускать с Windows", f, b, 294, 670);
            using (var f = new Font("Segoe UI", 7f))
            using (var b = new SolidBrush(ThemeRenderer.Muted2))
                g.DrawString("Steam Studio стартует вместе с системой", f, b, 294, 688);

            if (!string.IsNullOrEmpty(_status))
            {
                using (var f = new Font("Segoe UI", 7.5f))
                using (var b = new SolidBrush(_statusError ? ThemeRenderer.C(255, 145, 155) : ThemeRenderer.C(150, 220, 196)))
                    g.DrawString(ShortPath(_status, 48), f, b, 512, 680);
            }
        }

        private static string ShortPath(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (text.Length <= max) return text;
            return text.Substring(0, Math.Max(0, max - 1)) + "…";
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Handle != IntPtr.Zero)
            {
                IntPtr rgn = CreateRoundRectRgn(0, 0, Width + 1, Height + 1, 18, 18);
                SetWindowRgn(Handle, rgn, true);
            }
            if (_btnClose != null)
            {
                _btnClose.Location = new Point(ClientSize.Width - 48, 8);
                _btnMin.Location = new Point(ClientSize.Width - 90, 8);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && e.Y < TitleH)
            {
                ReleaseCapture();
                SendMessage(Handle, 0xA1, (IntPtr)0x2, IntPtr.Zero);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_skin != null) _skin.Stop();
            if (_tray != null)
            {
                _tray.Visible = false;
                _tray.Dispose();
                _tray = null;
            }
            if (_startupTimer != null)
            {
                _startupTimer.Stop();
                _startupTimer.Dispose();
                _startupTimer = null;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _background != null)
            {
                _background.Dispose();
                _background = null;
            }
            base.Dispose(disposing);
        }

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateRoundRectRgn(int nLeft, int nTop, int nRight, int nBottom, int nWidth, int nHeight);
        [DllImport("user32.dll")]
        private static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);
    }
}