using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Text.Json;
using Microsoft.Win32;

namespace DisplaySwitch
{
    public partial class MainForm : Form
    {
        private NotifyIcon? _notifyIcon;
        private ContextMenuStrip? _trayMenu;
        private ToolStripMenuItem? _menuInternal;
        private ToolStripMenuItem? _menuExternal;
        private ToolStripMenuItem? _menuClone;
        private ToolStripMenuItem? _menuExtend;
        private ToolStripMenuItem? _menuHelp;
        private ToolStripMenuItem? _menuExit;
        private ToolStripMenuItem? _menuSettingsLimit;
        private ToolStripMenuItem? _menuPinDisplay;

        public MainForm()
        {
            InitializeComponent();
            // 設定読み込み（既定を上書き）
            LoadSettings();
            InitializeTray();
            // 常に手前に表示（設定反映）
            this.TopMost = _forceTopMostEnabled;
            // 初期表示位置を希望ディスプレイへ
            try { PositionOnPreferredScreen(); } catch { /* ignore */ }
            // ディスプレイ設定が変わったら再配置
            SystemEvents.DisplaySettingsChanged += (_, __) =>
            {
                try
                {
                    // 拡張直後など構成変更時も、常に内蔵側へ
                    PositionOnPreferredScreen();
                    if (string.Equals(_lastMode, "/extend", StringComparison.OrdinalIgnoreCase))
                    {
                        // 起動時の自動トレイ移行タイマーを停止（ウィンドウを隠さない）
                        CancelStartupAutoHide();
                        // 必ずウィンドウとして表示
                        ShowAndCenter();
                    }
                }
                catch { /* ignore */ }
            };
        }

        private void InitializeTray()
        {
            _trayMenu = new ContextMenuStrip();
            BuildTrayMenu();

            _notifyIcon = new NotifyIcon
            {
                Visible = true,
                Text = "DisplaySwitch",
                ContextMenuStrip = _trayMenu,
                Icon = System.Drawing.SystemIcons.Application
            };

            // カスタムアイコン読み込み（app.ico があれば使用）
            TryLoadCustomIcon();

            _notifyIcon.DoubleClick += (s, e) =>
            {
                ShowAndCenter();
            };
        }

        private void BuildPinDisplaySubmenu(ToolStripMenuItem parent)
        {
            parent.DropDownItems.Clear();
            var none = new ToolStripMenuItem("固定しない", null, (s, e) =>
            {
                _pinnedDeviceName = null;
                SaveSettings();
                ApplyModeFilter();
            }) { Checked = string.IsNullOrEmpty(_pinnedDeviceName) };
            parent.DropDownItems.Add(none);

            parent.DropDownItems.Add(new ToolStripSeparator());
            foreach (var s in Screen.AllScreens)
            {
                var text = $"{s.DeviceName} {(s.Primary ? "(Primary)" : "")}".Trim();
                var item = new ToolStripMenuItem(text, null, (sender, e2) =>
                {
                    _pinnedDeviceName = s.DeviceName;
                    SaveSettings();
                    // チェック更新
                    foreach (ToolStripItem si in parent.DropDownItems)
                    {
                        if (si is ToolStripMenuItem mi)
                        {
                            mi.Checked = ReferenceEquals(mi, sender) || (mi.Text == "固定しない" && string.IsNullOrEmpty(_pinnedDeviceName));
                        }
                    }
                    // 即時反映
                    ShowAndCenter();
                }) { Checked = string.Equals(_pinnedDeviceName, s.DeviceName, StringComparison.OrdinalIgnoreCase) };
                parent.DropDownItems.Add(item);
            }
        }

        private void BuildTrayMenu()
        {
            _trayMenu!.Items.Clear();

            _menuInternal = new ToolStripMenuItem("内蔵のみ (Internal)", null, (s, e) => RunDisplaySwitch("/internal"));
            _menuExternal = new ToolStripMenuItem("外部のみ (External)", null, (s, e) => RunDisplaySwitch("/external"));
            _menuClone   = new ToolStripMenuItem("複製 (Clone)", null, (s, e) => RunDisplaySwitch("/clone"));
            _menuExtend  = new ToolStripMenuItem("拡張 (Extend)", null, (s, e) => RunDisplaySwitch("/extend"));

            _trayMenu.Items.AddRange(new ToolStripItem[]
            {
                _menuInternal, _menuExternal!, _menuClone!, _menuExtend!,
                new ToolStripSeparator()
            });

            // 設定サブメニュー
            var settings = new ToolStripMenuItem("設定");
            _menuSettingsLimit = new ToolStripMenuItem("モードを 内蔵/拡張 のみに制限", null, (s, e) =>
            {
                _limitToInternalExtend = !_limitToInternalExtend;
                ApplyModeFilter();
                SaveSettings();
            }) { Checked = _limitToInternalExtend, CheckOnClick = false };
            settings.DropDownItems.Add(_menuSettingsLimit);

            // 起動時自動トレイ移行の待ち時間
            var delayMenu = new ToolStripMenuItem("起動時自動トレイ移行の待ち時間");
            AddDelayOption(delayMenu, 0);
            AddDelayOption(delayMenu, 1);
            AddDelayOption(delayMenu, 2);
            AddDelayOption(delayMenu, 3);
            AddDelayOption(delayMenu, 5);
            AddDelayOption(delayMenu, 10);
            settings.DropDownItems.Add(delayMenu);
            // 起動時に内蔵のみへ自動切替
            var autoInternal = new ToolStripMenuItem("起動時に 内蔵のみ へ自動切替", null, (s, e) =>
            {
                _autoSwitchToInternalOnStartup = !_autoSwitchToInternalOnStartup;
                ((ToolStripMenuItem)s!).Checked = _autoSwitchToInternalOnStartup;
                SaveSettings();
            }) { Checked = _autoSwitchToInternalOnStartup, CheckOnClick = false };
            settings.DropDownItems.Add(autoInternal);

            // 常に手前に表示（TopMost）
            var topMostToggle = new ToolStripMenuItem("常に手前に表示 (TopMost)", null, (s, e) =>
            {
                _forceTopMostEnabled = !_forceTopMostEnabled;
                this.TopMost = _forceTopMostEnabled;
                ((ToolStripMenuItem)s!).Checked = _forceTopMostEnabled;
                SaveSettings();
            }) { Checked = _forceTopMostEnabled, CheckOnClick = false };
            settings.DropDownItems.Add(topMostToggle);

            // カスタムアイコン再読み込み
            var reloadIcon = new ToolStripMenuItem("アイコンを再読み込み", null, (s, e) =>
            {
                TryLoadCustomIcon(true);
            });
            settings.DropDownItems.Add(reloadIcon);

            // 表示先ディスプレイを固定
            _menuPinDisplay = new ToolStripMenuItem("表示先ディスプレイを固定");
            BuildPinDisplaySubmenu(_menuPinDisplay);
            settings.DropDownItems.Add(_menuPinDisplay);
            _trayMenu.Items.Add(settings);

            _trayMenu.Items.Add(new ToolStripSeparator());
            _menuHelp = new ToolStripMenuItem("ヘルプ", null, (s, e) => ShowHelp());
            _menuExit = new ToolStripMenuItem("Exit", null, (s, e) => Close());
            _trayMenu.Items.Add(_menuHelp);
            _trayMenu.Items.Add(_menuExit);

            // フィルタ適用
            ApplyModeFilter();
        }

        private void RunDisplaySwitch(string arg)
        {
            try
            {
                var exePath = Path.Combine(Environment.SystemDirectory, "DisplaySwitch.exe");
                if (!File.Exists(exePath))
                {
                    MessageBox.Show($"DisplaySwitch.exe が見つかりませんでした。\n{exePath}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                var psi = new ProcessStartInfo
                {
                    FileName = exePath,
                    Arguments = arg,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                Process.Start(psi);

                _lastMode = arg;
                if (string.Equals(arg, "/extend", StringComparison.OrdinalIgnoreCase))
                {
                    // 起動直後の自動トレイ移行は停止
                    CancelStartupAutoHide();
                    // 直ちに内蔵側中央へ表示（トレイに格納せずウィンドウのまま）
                    _suppressTrayForExtend = true;
                    ShowAndCenter();
                }
                else
                {
                    // 他モードになったら抑止解除
                    _suppressTrayForExtend = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"DisplaySwitch の実行に失敗しました:\n{ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnInternal_Click(object sender, EventArgs e)
        {
            RunDisplaySwitch("/internal");
        }

        private void btnExternal_Click(object sender, EventArgs e)
        {
            RunDisplaySwitch("/external");
        }

        private void btnClone_Click(object sender, EventArgs e)
        {
            RunDisplaySwitch("/clone");
        }

        private void btnExtend_Click(object sender, EventArgs e)
        {
            RunDisplaySwitch("/extend");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // トレイ常駐したい場合は閉じる代わりに最小化するオプションもあり。
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }
            try { SaveSettings(); } catch { /* ignore */ }
            base.OnFormClosing(e);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // 起動時に内蔵のみへ自動切替（設定）
            if (_firstShown && _autoSwitchToInternalOnStartup)
            {
                try { RunDisplaySwitch("/internal"); } catch { /* ignore */ }
            }
            // 初回表示時も確実に対象ディスプレイ中央へ
            try { PositionOnPreferredScreen(); } catch { /* ignore */ }
            // 起動時の表示ポリシー
            if (_firstShown)
            {
                _firstShown = false;
                if (_startInTray)
                {
                    // 設定がトレイのみなら即非表示
                    Hide();
                }
                else
                {
                    // 起動時のみウィンドウを数秒見せて自動でトレイに格納
                    _startupAutoHideTimer = new System.Windows.Forms.Timer();
                    _startupAutoHideTimer.Interval = Math.Max(500, _autoHideDelayMs);
                    _startupAutoHideTimer.Tick += (s2, e2) =>
                    {
                        _startupAutoHideTimer?.Stop();
                        _startupAutoHideTimer?.Dispose();
                        _startupAutoHideTimer = null;
                        // まだ開いていれば非表示
                        if (!IsDisposed && Visible && !_suppressTrayForExtend)
                        {
                            Hide();
                        }
                    };
                    _startupAutoHideTimer.Start();
                }
            }
        }

        private void ShowAndCenter()
        {
            try { PositionOnPreferredScreen(); } catch { /* ignore */ }
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
        }

        private void ScheduleRecenterAfterSwitch(int delayMs)
        {
            var t = new System.Windows.Forms.Timer();
            t.Interval = Math.Max(100, delayMs);
            t.Tick += (s, e) =>
            {
                try { PositionOnPreferredScreen(); } catch { /* ignore */ }
                t.Stop();
                t.Dispose();
            };
            t.Start();
        }

        private void ShowHelp()
        {
            var msg =
                "使い方:\n" +
                "・トレイアイコンをダブルクリック: ウィンドウを表示（内蔵側ディスプレイ中央）\n" +
                "・トレイアイコンを右クリック: メニュー表示（内蔵/外部/複製/拡張/Exit）\n\n" +
                "グローバルショートカット:\n" +
                "・Ctrl + Alt + 1: 内蔵のみ (Internal)\n" +
                "・Ctrl + Alt + 2: 外部のみ (External)\n" +
                "・Ctrl + Alt + 3: 複製 (Clone)\n" +
                "・Ctrl + Alt + 4: 拡張 (Extend)\n\n" +
                "メモ:\n" +
                "・起動時に 内蔵のみ へ自動切替（設定でON/OFF可能、既定はOFF）。ウィンドウは常に内蔵側に表示します。" +
                "\n\n診断情報:\n" + BuildDisplayDiagnostics();

            MessageBox.Show(this, msg, "ヘルプ", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private string BuildDisplayDiagnostics()
        {
            try
            {
                var map = new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                // アダプタ→モニタを列挙し、Screen.DeviceName ("\\.\\DISPLAYx") に対応付け
                for (uint i = 0; ; i++)
                {
                    var adapter = new DISPLAY_DEVICE();
                    adapter.cb = (uint)Marshal.SizeOf(adapter);
                    if (!EnumDisplayDevices(string.Empty, i, ref adapter, 0)) break;
                    if ((adapter.StateFlags & DisplayDeviceStateFlags.AttachedToDesktop) == 0) continue;

                    var aname = adapter.DeviceString ?? string.Empty;
                    var up = aname.ToUpperInvariant();
                    string gpu = up.Contains("NVIDIA") ? "NVIDIA" : (up.Contains("INTEL") || up.Contains("UHD") || up.Contains("IRIS")) ? "INTEL" : "OTHER";

                    for (uint j = 0; ; j++)
                    {
                        var monitor = new DISPLAY_DEVICE();
                        monitor.cb = (uint)Marshal.SizeOf(monitor);
                        if (!EnumDisplayDevices(adapter.DeviceName ?? string.Empty, j, ref monitor, 0)) break;
                        if ((monitor.StateFlags & DisplayDeviceStateFlags.AttachedToDesktop) == 0) continue;

                        var devName = monitor.DeviceName ?? string.Empty; // 例: \\.
                        var baseName = devName;
                        int idx = baseName.IndexOf('\\', 4);
                        if (idx >= 0) baseName = baseName.Substring(0, idx);
                        if (string.IsNullOrWhiteSpace(baseName)) continue;
                        map[baseName] = gpu;
                    }
                }

                var sb = new System.Text.StringBuilder();
                foreach (var s in Screen.AllScreens)
                {
                    var gpu = map.TryGetValue(s.DeviceName, out var g) ? g : "UNKNOWN";
                    sb.AppendLine($"・{s.DeviceName} {(s.Primary ? "(Primary)" : "")} - {gpu}");
                }
                return sb.ToString();
            }
            catch
            {
                return "（診断の取得に失敗しました）";
            }
        }

        // ========================= グローバルショートカット =========================
        private bool _firstShown = true;
        private bool _startInTray = false; // 起動時にトレイのみなら true。今はウィンドウ表示が既定
        private int _autoHideDelayMs = 5000; // 既定: 5秒でトレイへ
        private bool _autoSwitchToInternalOnStartup = false; // 既定: 起動時に自動切替しない
        private bool _limitToInternalExtend = true; // 既定で 内蔵/拡張 のみ
        private bool _forceTopMostEnabled = false; // 既定: TopMost 無効
        private string _lastMode = string.Empty;
        private bool _suppressTrayForExtend = false;
        private System.Windows.Forms.Timer? _startupAutoHideTimer = null;
        private string? _pinnedDeviceName = null; // 固定先（Screen.DeviceName）。null で未固定
        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_INTERNAL = 1;
        private const int HOTKEY_EXTERNAL = 2;
        private const int HOTKEY_CLONE = 3;
        private const int HOTKEY_EXTEND = 4;

        [Flags]
        private enum HotKeyModifiers
        {
            None = 0x0000,
            Alt = 0x0001,
            Control = 0x0002,
            Shift = 0x0004,
            Win = 0x0008
        }

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            // Ctrl+Alt+1..4 を登録
            TryRegisterHotKey(HOTKEY_INTERNAL, (int)(HotKeyModifiers.Control | HotKeyModifiers.Alt), (int)Keys.D1);
            TryRegisterHotKey(HOTKEY_EXTERNAL, (int)(HotKeyModifiers.Control | HotKeyModifiers.Alt), (int)Keys.D2);
            TryRegisterHotKey(HOTKEY_CLONE,   (int)(HotKeyModifiers.Control | HotKeyModifiers.Alt), (int)Keys.D3);
            TryRegisterHotKey(HOTKEY_EXTEND,  (int)(HotKeyModifiers.Control | HotKeyModifiers.Alt), (int)Keys.D4);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            // 念のため解除
            TryUnregisterHotKey(HOTKEY_INTERNAL);
            TryUnregisterHotKey(HOTKEY_EXTERNAL);
            TryUnregisterHotKey(HOTKEY_CLONE);
            TryUnregisterHotKey(HOTKEY_EXTEND);
            base.OnHandleDestroyed(e);
        }

        private void TryRegisterHotKey(int id, int modifiers, int key)
        {
            try { RegisterHotKey(this.Handle, id, modifiers, key); } catch { /* ignore */ }
        }

        private void TryUnregisterHotKey(int id)
        {
            try { UnregisterHotKey(this.Handle, id); } catch { /* ignore */ }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                switch (id)
                {
                    case HOTKEY_INTERNAL:
                        RunDisplaySwitch("/internal");
                        break;
                    case HOTKEY_EXTERNAL:
                        if (!_limitToInternalExtend) RunDisplaySwitch("/external");
                        break;
                    case HOTKEY_CLONE:
                        if (!_limitToInternalExtend) RunDisplaySwitch("/clone");
                        break;
                    case HOTKEY_EXTEND:
                        RunDisplaySwitch("/extend");
                        break;
                }
            }
            base.WndProc(ref m);
        }

        private void ApplyModeFilter()
        {
            // ボタン可視性
            try
            {
                // Designer 側で生成されるボタン（存在しない場合は例外を無視）
                btnExternal.Visible = !_limitToInternalExtend;
                btnClone.Visible = !_limitToInternalExtend;
                UpdateButtonLayout();
            }
            catch { /* ignore if not initialized */ }

            // トレイメニュー可視性
            if (_menuExternal != null) _menuExternal.Visible = !_limitToInternalExtend;
            if (_menuClone != null) _menuClone.Visible = !_limitToInternalExtend;
            if (_menuSettingsLimit != null) _menuSettingsLimit.Checked = _limitToInternalExtend;
            if (_menuPinDisplay != null) BuildPinDisplaySubmenu(_menuPinDisplay);
        }

        private void UpdateButtonLayout()
        {
            if (layout == null) return;
            layout.SuspendLayout();
            layout.Controls.Clear();
            if (_limitToInternalExtend)
            {
                // 横並び 2ボタン
                layout.RowCount = 1;
                layout.ColumnCount = 2;
                layout.ColumnStyles.Clear();
                layout.RowStyles.Clear();
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

                btnInternal.Text = "内蔵 (Internal)";
                btnExtend.Text = "拡張 (Extend)";
                layout.Controls.Add(btnInternal, 0, 0);
                layout.Controls.Add(btnExtend, 1, 0);
            }
            else
            {
                // 2x2 配置
                layout.RowCount = 2;
                layout.ColumnCount = 2;
                layout.ColumnStyles.Clear();
                layout.RowStyles.Clear();
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50f));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, 50f));

                layout.Controls.Add(btnInternal, 0, 0);
                layout.Controls.Add(btnExternal, 1, 0);
                layout.Controls.Add(btnClone,   0, 1);
                layout.Controls.Add(btnExtend,  1, 1);
            }
            layout.ResumeLayout();
        }

        private void AddDelayOption(ToolStripMenuItem parent, int seconds)
        {
            var item = new ToolStripMenuItem($"{seconds} 秒");
            item.Checked = _autoHideDelayMs == seconds * 1000;
            item.Click += (s, e) =>
            {
                _autoHideDelayMs = seconds * 1000;
                // チェック更新
                foreach (ToolStripItem si in parent.DropDownItems)
                {
                    if (si is ToolStripMenuItem mi)
                    {
                        mi.Checked = ReferenceEquals(mi, item);
                    }
                }
                SaveSettings();
            };
            parent.DropDownItems.Add(item);
        }

        // ========================= 設定の永続化 =========================
        private sealed class AppSettings
        {
            public bool LimitToInternalExtend { get; set; }
            public bool AutoSwitchToInternalOnStartup { get; set; }
            public int AutoHideDelayMs { get; set; }
            public bool ForceTopMostEnabled { get; set; }
            public string? PinnedDeviceName { get; set; }
        }

        private string GetSettingsPath()
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DisplaySwitch");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "settings.json");
        }

        private void LoadSettings()
        {
            try
            {
                var path = GetSettingsPath();
                if (File.Exists(path))
                {
                    var json = File.ReadAllText(path);
                    var s = JsonSerializer.Deserialize<AppSettings>(json);
                    if (s != null)
                    {
                        _limitToInternalExtend = s.LimitToInternalExtend;
                        _autoSwitchToInternalOnStartup = s.AutoSwitchToInternalOnStartup;
                        _autoHideDelayMs = s.AutoHideDelayMs;
                        _forceTopMostEnabled = s.ForceTopMostEnabled;
                        _pinnedDeviceName = s.PinnedDeviceName;
                    }
                }
            }
            catch { /* ignore and keep defaults */ }
        }

        private void SaveSettings()
        {
            try
            {
                var s = new AppSettings
                {
                    LimitToInternalExtend = _limitToInternalExtend,
                    AutoSwitchToInternalOnStartup = _autoSwitchToInternalOnStartup,
                    AutoHideDelayMs = _autoHideDelayMs,
                    ForceTopMostEnabled = _forceTopMostEnabled,
                    PinnedDeviceName = _pinnedDeviceName
                };
                var json = JsonSerializer.Serialize(s, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(GetSettingsPath(), json);
            }
            catch { /* ignore */ }
        }

        private void CancelStartupAutoHide()
        {
            if (_startupAutoHideTimer != null)
            {
                _startupAutoHideTimer.Stop();
                _startupAutoHideTimer.Dispose();
                _startupAutoHideTimer = null;
            }
        }

        // ========================= 画面配置ロジック =========================
        // 内蔵アダプタ（例: Intel）接続ディスプレイを優先。なければプライマリに表示。

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;

        private void PositionOnPreferredScreen()
        {
            // 固定先がある場合は優先
            Screen? target = null;
            if (!string.IsNullOrEmpty(_pinnedDeviceName))
            {
                foreach (var s in Screen.AllScreens)
                {
                    if (string.Equals(s.DeviceName, _pinnedDeviceName, StringComparison.OrdinalIgnoreCase))
                    {
                        target = s; break;
                    }
                }
            }
            target ??= GetInternalScreen() ?? Screen.PrimaryScreen;
            if (target == null) return;

            // 手動配置に切り替え
            StartPosition = FormStartPosition.Manual;

            // 作業領域に収まるように位置を決定（右下に少し余白）
            var wa = target.WorkingArea;
            var newX = Math.Max(wa.Left, wa.Left + (wa.Width - Width) / 2);
            var newY = Math.Max(wa.Top, wa.Top + (wa.Height - Height) / 2);
            // SetWindowPos で確実に移動（Windows が Primary へ寄せる動作を抑止）
            try
            {
                SetWindowPos(this.Handle, IntPtr.Zero, newX, newY, 0, 0, SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE);
            }
            catch
            {
                Location = new System.Drawing.Point(newX, newY);
            }
        }

        private Screen? GetInternalScreen()
        {
            // EnumDisplayDevices でアダプタ -> モニタを列挙し、"非 NVIDIA"（できれば "INTEL"）の
            // アダプタに紐づくデバイス名（\\.\\DISPLAYx）を Screen と対応付け
            Screen? intelPrimary = null;
            Screen? intelCandidate = null;
            Screen? nonNvidiaPrimary = null;
            Screen? anyNonNvidia = null;
            for (uint i = 0; ; i++)
            {
                var adapter = new DISPLAY_DEVICE();
                adapter.cb = (uint)Marshal.SizeOf(adapter);
                if (!EnumDisplayDevices(string.Empty, i, ref adapter, 0)) break;
                if ((adapter.StateFlags & DisplayDeviceStateFlags.AttachedToDesktop) == 0) continue;

                var name = adapter.DeviceString?.ToUpperInvariant() ?? string.Empty;
                bool isNvidia = name.Contains("NVIDIA");
                if (isNvidia) continue; // 内蔵優先なので NVIDIA はスキップ
                bool isIntel = name.Contains("INTEL") || name.Contains("UHD") || name.Contains("IRIS");
                bool adapterIsPrimary = (adapter.StateFlags & DisplayDeviceStateFlags.PrimaryDevice) != 0;

                // このアダプタに接続されたモニタを列挙
                for (uint j = 0; ; j++)
                {
                    var monitor = new DISPLAY_DEVICE();
                    monitor.cb = (uint)Marshal.SizeOf(monitor);
                    if (!EnumDisplayDevices(adapter.DeviceName ?? string.Empty, j, ref monitor, 0)) break;
                    if ((monitor.StateFlags & DisplayDeviceStateFlags.AttachedToDesktop) == 0) continue;

                    var devName = monitor.DeviceName ?? string.Empty; // 例: \\.\DISPLAY1\Monitor0 または \\.\DISPLAY1
                    // Screen.DeviceName は "\\.\\DISPLAYx" 形式のため、モニタサフィックスを除去
                    var baseName = devName;
                    int idx = baseName.IndexOf('\\', 4); // "\\.\\DISPLAY" の後の '\\' を検索
                    if (idx >= 0)
                        baseName = baseName.Substring(0, idx);

                    if (string.IsNullOrWhiteSpace(devName)) continue;

                    foreach (var s in Screen.AllScreens)
                    {
                        if (string.Equals(s.DeviceName, baseName, StringComparison.OrdinalIgnoreCase))
                        {
                            if (isIntel)
                            {
                                if (adapterIsPrimary)
                                    intelPrimary ??= s;
                                else
                                    intelCandidate ??= s;
                            }
                            else
                            {
                                if (adapterIsPrimary)
                                    nonNvidiaPrimary ??= s;
                                else
                                    anyNonNvidia ??= s;
                            }
                            break;
                        }
                    }
                }
            }

            // 優先順位: Intel Primary -> Intel 任意 -> 非NVIDIA Primary -> 非NVIDIA 任意
            return intelPrimary ?? intelCandidate ?? nonNvidiaPrimary ?? anyNonNvidia;
        }

        [Flags]
        private enum DisplayDeviceStateFlags : int
        {
            None = 0,
            Active = 0x1,
            MultiDriver = 0x2,
            PrimaryDevice = 0x4,
            MirroringDriver = 0x8,
            VGACompatible = 0x10,
            Removable = 0x20,
            ModesPruned = 0x8000000,
            Remote = 0x4000000,
            Disconnect = 0x2000000,
            AttachedToDesktop = 0x1
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct DISPLAY_DEVICE
        {
            public uint cb;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string DeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceString;
            public DisplayDeviceStateFlags StateFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceID;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string DeviceKey;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool EnumDisplayDevices(string lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

        // ========================= アイコン読込 =========================
        private void TryLoadCustomIcon(bool showResult = false)
        {
            try
            {
                var icoPath = Path.Combine(Application.StartupPath, "app.ico");
                if (File.Exists(icoPath))
                {
                    using (var fs = new FileStream(icoPath, FileMode.Open, FileAccess.Read))
                    {
                        var icon = new System.Drawing.Icon(fs);
                        this.Icon = icon;
                        if (_notifyIcon != null) _notifyIcon.Icon = icon;
                    }
                    if (showResult)
                        MessageBox.Show(this, $"カスタムアイコンを読み込みました:\n{icoPath}", "情報", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else if (showResult)
                {
                    MessageBox.Show(this, $"app.ico が見つかりません:\n{icoPath}", "情報", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                if (showResult)
                    MessageBox.Show(this, $"アイコンの読み込みに失敗しました:\n{ex.Message}", "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
