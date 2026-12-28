using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GeminiWindowsTray
{
    internal sealed class TraySettings
    {
        public bool HideOnMinimize = true;
        public bool HideOnClose = true;
        public bool HideOnAltF4 = true;
        public bool EnableHotkey = true;
        public bool HideDuplicateTrayIcon = true;

        private static string SettingsPath
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json"); }
        }

        private static bool ReadBool(string text, string key, bool fallback)
        {
            var m = Regex.Match(text, "\"" + Regex.Escape(key) + "\"\\s*:\\s*(true|false)", RegexOptions.IgnoreCase);
            if (!m.Success) return fallback;
            return string.Equals(m.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
        }

        public static TraySettings Load()
        {
            var s = new TraySettings();
            try
            {
                if (!File.Exists(SettingsPath)) return s;
                string text = File.ReadAllText(SettingsPath, Encoding.UTF8);
                s.HideOnMinimize = ReadBool(text, "HideOnMinimize", true);
                s.HideOnClose = ReadBool(text, "HideOnClose", true);
                s.HideOnAltF4 = ReadBool(text, "HideOnAltF4", true);
                s.EnableHotkey = ReadBool(text, "EnableHotkey", true);
                s.HideDuplicateTrayIcon = ReadBool(text, "HideDuplicateTrayIcon", true);
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                string json = string.Format(
                    "{{\r\n  \"HideOnMinimize\": {0},\r\n  \"HideOnClose\": {1},\r\n  \"HideOnAltF4\": {2},\r\n  \"EnableHotkey\": {3},\r\n  \"HideDuplicateTrayIcon\": {4}\r\n}}\r\n",
                    HideOnMinimize ? "true" : "false",
                    HideOnClose ? "true" : "false",
                    HideOnAltF4 ? "true" : "false",
                    EnableHotkey ? "true" : "false",
                    HideDuplicateTrayIcon ? "true" : "false"
                );
                File.WriteAllText(SettingsPath, json, new UTF8Encoding(false));
            }
            catch { }
        }
    }

    internal static class Native
    {
        public const int SW_HIDE = 0;
        public const int SW_SHOW = 5;
        public const int SW_RESTORE = 9;

        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const uint GW_OWNER = 4;

        public const uint EVENT_SYSTEM_MINIMIZESTART = 0x0016;
        public const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        public const uint WINEVENT_SKIPOWNPROCESS = 0x0002;

        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_NOREPEAT = 0x4000;

        public const int WH_KEYBOARD_LL = 13;
        public const int WH_MOUSE_LL = 14;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_LBUTTONUP = 0x0202;
        public const int VK_F4 = 0x73;
        public const int VK_MENU = 0x12;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        public delegate void WinEventDelegate(
            IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
            int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);
        public delegate IntPtr LowLevelHookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern IntPtr SetWinEventHook(
            uint eventMin, uint eventMax, IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);

        [DllImport("user32.dll")]
        public static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        [DllImport("user32.dll")]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelHookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr hwnd);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern uint ExtractIconEx(string lpszFile, int nIconIndex, out IntPtr phiconLarge, out IntPtr phiconSmall, uint nIcons);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr hIcon);
    }

    internal sealed class MessageWindow : NativeWindow, IDisposable
    {
        public event Action HotkeyPressed;
        private const int HOTKEY_ID = 0x4745;
        private bool _registered;
        private readonly SynchronizationContext _sync;

        public MessageWindow()
        {
            _sync = SynchronizationContext.Current;
            CreateHandle(new CreateParams());
        }

        public void Post(Action action)
        {
            if (_sync != null)
            {
                _sync.Post(_ => action(), null);
            }
            else
            {
                action();
            }
        }

        public bool RegisterHotkey()
        {
            if (_registered) return true;
            _registered = Native.RegisterHotKey(
                Handle, HOTKEY_ID,
                Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_NOREPEAT,
                (uint)Keys.G
            );
            return _registered;
        }

        public void UnregisterHotkey()
        {
            if (!_registered) return;
            try { Native.UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
            _registered = false;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
            {
                var handler = HotkeyPressed;
                if (handler != null) handler();
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            UnregisterHotkey();
            DestroyHandle();
        }
    }

    internal sealed class SettingsForm : Form
    {
        private readonly TrayAppContext _ctx;
        private readonly Label _lblStatus;
        private readonly CheckBox _chkMin;
        private readonly CheckBox _chkClose;
        private readonly CheckBox _chkAltF4;
        private readonly CheckBox _chkHotkey;
        private readonly CheckBox _chkSingleIcon;
        private readonly CheckBox _chkAutoStart;
        private bool _suppressEvents;

        public SettingsForm(TrayAppContext ctx)
        {
            _ctx = ctx;
            Text = "Gemini 托盘助手 - 设置";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(410, 315);
            Font = new Font("Microsoft YaHei UI", 9F);

            _lblStatus = new Label
            {
                Left = 18, Top = 14, Width = 374, Height = 40,
                ForeColor = Color.FromArgb(40, 80, 140)
            };

            _chkMin = new CheckBox { Left = 20, Top = 62, Width = 360, Text = "最小化时自动收入系统托盘" };
            _chkClose = new CheckBox { Left = 20, Top = 90, Width = 360, Text = "点击窗口关闭按钮 (×) 时改为收入托盘" };
            _chkAltF4 = new CheckBox { Left = 20, Top = 118, Width = 360, Text = "按 Alt+F4 时改为收入托盘" };
            _chkHotkey = new CheckBox { Left = 20, Top = 146, Width = 360, Text = "全局快捷键 Ctrl+Alt+G 唤起 / 隐藏 Gemini" };
            _chkSingleIcon = new CheckBox { Left = 20, Top = 174, Width = 370, Text = "检测到官方托盘时隐藏重复图标（推荐，保持单图标）" };
            _chkAutoStart = new CheckBox { Left = 20, Top = 202, Width = 360, Text = "开机自动启动 Gemini 托盘助手" };

            _chkMin.CheckedChanged += (s, e) => { if (!_suppressEvents) _ctx.SetHideOnMinimize(_chkMin.Checked); };
            _chkClose.CheckedChanged += (s, e) => { if (!_suppressEvents) _ctx.SetHideOnClose(_chkClose.Checked); };
            _chkAltF4.CheckedChanged += (s, e) => { if (!_suppressEvents) _ctx.SetHideOnAltF4(_chkAltF4.Checked); };
            _chkHotkey.CheckedChanged += (s, e) => { if (!_suppressEvents) _ctx.SetEnableHotkey(_chkHotkey.Checked); };
            _chkSingleIcon.CheckedChanged += (s, e) => { if (!_suppressEvents) _ctx.SetHideDuplicateIcon(_chkSingleIcon.Checked); };
            _chkAutoStart.CheckedChanged += (s, e) => { if (!_suppressEvents) _ctx.SetAutoStart(_chkAutoStart.Checked); };

            var btnToggle = new Button { Left = 18, Top = 240, Width = 115, Height = 30, Text = "显示/隐藏 Gemini" };
            var btnRestore = new Button { Left = 143, Top = 240, Width = 115, Height = 30, Text = "恢复全部窗口" };
            var btnExit = new Button { Left = 268, Top = 240, Width = 124, Height = 30, Text = "退出助手并恢复" };

            var lblTip = new Label
            {
                Left = 18, Top = 280, Width = 374, Height = 24,
                ForeColor = Color.DimGray,
                Text = "提示：单图标模式下，随时再次双击 GeminiWindowsTray.exe 可打开此设置。"
            };

            btnToggle.Click += (s, e) => { _ctx.ToggleOrLaunch(); RefreshState(); };
            btnRestore.Click += (s, e) => { _ctx.RestoreAllHidden(true); RefreshState(); };
            btnExit.Click += (s, e) => { _ctx.RequestExit(); };

            Controls.AddRange(new Control[]
            {
                _lblStatus, _chkMin, _chkClose, _chkAltF4, _chkHotkey,
                _chkSingleIcon, _chkAutoStart, btnToggle, btnRestore, btnExit, lblTip
            });

            FormClosing += (s, e) =>
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    Hide();
                }
            };
        }

        public void RefreshState()
        {
            _suppressEvents = true;
            try
            {
                _lblStatus.Text = _ctx.GetStatusSummary();
                _chkMin.Checked = _ctx.Settings.HideOnMinimize;
                _chkClose.Checked = _ctx.Settings.HideOnClose;
                _chkAltF4.Checked = _ctx.Settings.HideOnAltF4;
                _chkHotkey.Checked = _ctx.Settings.EnableHotkey;
                _chkSingleIcon.Checked = _ctx.Settings.HideDuplicateTrayIcon;
                _chkAutoStart.Checked = TrayAppContext.IsAutoStartEnabled();
            }
            finally
            {
                _suppressEvents = false;
            }
        }
    }

    internal sealed class TrayAppContext : ApplicationContext
    {
        private const string RunRegPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "GeminiWindowsTray";
        public const string ShowSettingsEventName = @"Local\GeminiWindowsTray_ShowSettings";

        public readonly TraySettings Settings;
        private readonly NotifyIcon _notifyIcon;
        private readonly ToolStripMenuItem _miHideOnMin;
        private readonly ToolStripMenuItem _miHideOnClose;
        private readonly ToolStripMenuItem _miHideOnAltF4;
        private readonly ToolStripMenuItem _miHotkey;
        private readonly ToolStripMenuItem _miSingleIcon;
        private readonly ToolStripMenuItem _miAutoStart;
        private readonly System.Windows.Forms.Timer _pollTimer;
        private readonly MessageWindow _msgWindow;
        private readonly HashSet<IntPtr> _hiddenWindows = new HashSet<IntPtr>();
        private readonly EventWaitHandle _showSettingsEvent;
        private readonly Thread _signalThread;

        private SettingsForm _settingsForm;
        private Native.WinEventDelegate _winEventDelegate;
        private IntPtr _winEventHook = IntPtr.Zero;
        private Native.LowLevelHookProc _mouseHookProc;
        private IntPtr _mouseHook = IntPtr.Zero;
        private Native.LowLevelHookProc _kbdHookProc;
        private IntPtr _kbdHook = IntPtr.Zero;
        private bool _suppressNextLeftUp;
        private volatile bool _stopping;
        private bool _disposed;

        public TrayAppContext(bool openSettingsOnStart)
        {
            Settings = TraySettings.Load();
            _msgWindow = new MessageWindow();
            _msgWindow.HotkeyPressed += ToggleOrLaunch;

            var menu = new ContextMenuStrip();
            var miToggle = new ToolStripMenuItem("显示 / 隐藏 Gemini", null, (s, e) => ToggleOrLaunch());
            miToggle.Font = new Font(miToggle.Font, FontStyle.Bold);
            var miSettings = new ToolStripMenuItem("打开设置窗口...", null, (s, e) => ShowSettingsWindow());
            var miRestoreAll = new ToolStripMenuItem("恢复全部 Gemini 窗口", null, (s, e) => RestoreAllHidden(true));
            var miHideAll = new ToolStripMenuItem("立即隐藏到托盘", null, (s, e) => HideAllVisible());

            _miHideOnMin = new ToolStripMenuItem("最小化时自动收入托盘", null, (s, e) => SetHideOnMinimize(!Settings.HideOnMinimize));
            _miHideOnClose = new ToolStripMenuItem("点击关闭按钮 (×) 收入托盘", null, (s, e) => SetHideOnClose(!Settings.HideOnClose));
            _miHideOnAltF4 = new ToolStripMenuItem("按 Alt+F4 收入托盘", null, (s, e) => SetHideOnAltF4(!Settings.HideOnAltF4));
            _miHotkey = new ToolStripMenuItem("全局快捷键 Ctrl+Alt+G", null, (s, e) => SetEnableHotkey(!Settings.EnableHotkey));
            _miSingleIcon = new ToolStripMenuItem("单图标模式（隐藏重复图标）", null, (s, e) => SetHideDuplicateIcon(!Settings.HideDuplicateTrayIcon));
            _miAutoStart = new ToolStripMenuItem("开机自动启动", null, (s, e) => SetAutoStart(!IsAutoStartEnabled()));
            var miExit = new ToolStripMenuItem("退出托盘助手并恢复窗口", null, (s, e) => RequestExit());

            menu.Items.AddRange(new ToolStripItem[]
            {
                miToggle, miSettings, miRestoreAll, miHideAll,
                new ToolStripSeparator(),
                _miHideOnMin, _miHideOnClose, _miHideOnAltF4, _miHotkey, _miSingleIcon, _miAutoStart,
                new ToolStripSeparator(),
                miExit
            });

            _notifyIcon = new NotifyIcon
            {
                Icon = LoadCrispGeminiIcon(),
                Text = "Gemini 托盘助手（单击显示/隐藏）",
                ContextMenuStrip = menu,
                Visible = false
            };
            _notifyIcon.MouseClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) ToggleOrLaunch();
            };

            if (Settings.EnableHotkey && !_msgWindow.RegisterHotkey())
            {
                Settings.EnableHotkey = false;
            }

            SyncMenuChecks();
            UpdateTrayIconVisibility();
            UpdateHooks();

            _winEventDelegate = OnWinEvent;
            _winEventHook = Native.SetWinEventHook(
                Native.EVENT_SYSTEM_MINIMIZESTART,
                Native.EVENT_SYSTEM_MINIMIZESTART,
                IntPtr.Zero,
                _winEventDelegate,
                0,
                0,
                Native.WINEVENT_OUTOFCONTEXT | Native.WINEVENT_SKIPOWNPROCESS
            );

            _pollTimer = new System.Windows.Forms.Timer { Interval = 500 };
            _pollTimer.Tick += (s, e) => PollWindows();
            _pollTimer.Start();

            // Listen for second-instance double-click to pop up Settings window
            _showSettingsEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowSettingsEventName);
            _signalThread = new Thread(SignalListenerLoop) { IsBackground = true };
            _signalThread.Start();

            SystemEvents.SessionEnding += OnSessionEnding;

            if (openSettingsOnStart)
            {
                _msgWindow.Post(ShowSettingsWindow);
            }
        }

        private void SignalListenerLoop()
        {
            while (!_stopping)
            {
                try
                {
                    if (_showSettingsEvent.WaitOne(500) && !_stopping)
                    {
                        _msgWindow.Post(ShowSettingsWindow);
                    }
                }
                catch { break; }
            }
        }

        public void ShowSettingsWindow()
        {
            if (_settingsForm == null || _settingsForm.IsDisposed)
            {
                _settingsForm = new SettingsForm(this);
                _settingsForm.Icon = _notifyIcon.Icon;
            }
            _settingsForm.RefreshState();
            if (!_settingsForm.Visible) _settingsForm.Show();
            if (_settingsForm.WindowState == FormWindowState.Minimized)
                _settingsForm.WindowState = FormWindowState.Normal;
            _settingsForm.Activate();
        }

        public string GetStatusSummary()
        {
            bool hasOfficialTray = IsOfficialGeminiTrayRunning();
            int visibleCount = FindGeminiWindows(includeHidden: false).Count;
            string iconMode = (Settings.HideDuplicateTrayIcon && hasOfficialTray)
                ? "单图标静默模式（共用 Gemini 官方托盘图标）"
                : "独立托盘图标模式";
            return string.Format("当前模式：{0}\r\nGemini 可见窗口：{1} 个  |  已收入托盘：{2} 个",
                iconMode, visibleCount, _hiddenWindows.Count);
        }

        private void SyncMenuChecks()
        {
            _miHideOnMin.Checked = Settings.HideOnMinimize;
            _miHideOnClose.Checked = Settings.HideOnClose;
            _miHideOnAltF4.Checked = Settings.HideOnAltF4;
            _miHotkey.Checked = Settings.EnableHotkey;
            _miSingleIcon.Checked = Settings.HideDuplicateTrayIcon;
            _miAutoStart.Checked = IsAutoStartEnabled();
        }

        private static bool IsOfficialGeminiTrayRunning()
        {
            try
            {
                var procs = Process.GetProcessesByName("GeminiAppLauncher");
                bool running = procs.Length > 0;
                foreach (var p in procs) p.Dispose();
                return running;
            }
            catch { return false; }
        }

        private void UpdateTrayIconVisibility()
        {
            bool shouldHide = Settings.HideDuplicateTrayIcon && IsOfficialGeminiTrayRunning();
            bool desired = !shouldHide;
            if (_notifyIcon.Visible != desired)
            {
                _notifyIcon.Visible = desired;
            }
        }

        private void UpdateHooks()
        {
            IntPtr hMod = Native.GetModuleHandle(null);
            if (Settings.HideOnClose && _mouseHook == IntPtr.Zero)
            {
                _mouseHookProc = OnMouseHook;
                _mouseHook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _mouseHookProc, hMod, 0);
            }
            else if (!Settings.HideOnClose && _mouseHook != IntPtr.Zero)
            {
                Native.UnhookWindowsHookEx(_mouseHook);
                _mouseHook = IntPtr.Zero;
            }

            if (Settings.HideOnAltF4 && _kbdHook == IntPtr.Zero)
            {
                _kbdHookProc = OnKeyboardHook;
                _kbdHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _kbdHookProc, hMod, 0);
            }
            else if (!Settings.HideOnAltF4 && _kbdHook != IntPtr.Zero)
            {
                Native.UnhookWindowsHookEx(_kbdHook);
                _kbdHook = IntPtr.Zero;
            }
        }

        private IntPtr OnMouseHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && Settings.HideOnClose)
            {
                int msg = wParam.ToInt32();
                if (msg == Native.WM_LBUTTONUP && _suppressNextLeftUp)
                {
                    _suppressNextLeftUp = false;
                    return (IntPtr)1;
                }
                if (msg == Native.WM_LBUTTONDOWN)
                {
                    IntPtr fg = Native.GetForegroundWindow();
                    if (fg != IntPtr.Zero && IsGeminiMainWindow(fg))
                    {
                        var info = (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.MSLLHOOKSTRUCT));
                        Native.RECT r;
                        if (Native.GetWindowRect(fg, out r))
                        {
                            double scale = 1.0;
                            try
                            {
                                uint dpi = Native.GetDpiForWindow(fg);
                                if (dpi >= 96) scale = dpi / 96.0;
                            }
                            catch { }

                            int closeW = (int)Math.Ceiling(48 * scale);
                            int closeH = (int)Math.Ceiling(40 * scale);
                            // Top-right close button area of Gemini window
                            if (info.pt.X >= r.Right - closeW && info.pt.X <= r.Right &&
                                info.pt.Y >= r.Top && info.pt.Y <= r.Top + closeH)
                            {
                                _suppressNextLeftUp = true;
                                IntPtr target = fg;
                                _msgWindow.Post(() => HideWindow(target));
                                return (IntPtr)1;
                            }
                        }
                    }
                }
            }
            return Native.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private IntPtr OnKeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && Settings.HideOnAltF4)
            {
                int msg = wParam.ToInt32();
                if (msg == Native.WM_SYSKEYDOWN || msg == Native.WM_KEYDOWN)
                {
                    var info = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
                    bool altDown = (info.flags & 0x20) != 0 || (Native.GetAsyncKeyState(Native.VK_MENU) & 0x8000) != 0;
                    if (info.vkCode == Native.VK_F4 && altDown)
                    {
                        IntPtr fg = Native.GetForegroundWindow();
                        if (fg != IntPtr.Zero && IsGeminiMainWindow(fg))
                        {
                            IntPtr target = fg;
                            _msgWindow.Post(() => HideWindow(target));
                            return (IntPtr)1;
                        }
                    }
                }
            }
            return Native.CallNextHookEx(_kbdHook, nCode, wParam, lParam);
        }

        public void SetHideOnMinimize(bool value)
        {
            Settings.HideOnMinimize = value;
            Settings.Save();
            SyncMenuChecks();
        }

        public void SetHideOnClose(bool value)
        {
            Settings.HideOnClose = value;
            Settings.Save();
            UpdateHooks();
            SyncMenuChecks();
        }

        public void SetHideOnAltF4(bool value)
        {
            Settings.HideOnAltF4 = value;
            Settings.Save();
            UpdateHooks();
            SyncMenuChecks();
        }

        public void SetEnableHotkey(bool value)
        {
            if (value)
            {
                if (!_msgWindow.RegisterHotkey())
                {
                    MessageBox.Show("快捷键 Ctrl+Alt+G 已被其他程序占用，无法注册。", "Gemini 托盘助手",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    value = false;
                }
            }
            else
            {
                _msgWindow.UnregisterHotkey();
            }
            Settings.EnableHotkey = value;
            Settings.Save();
            SyncMenuChecks();
            if (_settingsForm != null && !_settingsForm.IsDisposed) _settingsForm.RefreshState();
        }

        public void SetHideDuplicateIcon(bool value)
        {
            Settings.HideDuplicateTrayIcon = value;
            Settings.Save();
            UpdateTrayIconVisibility();
            SyncMenuChecks();
            if (_settingsForm != null && !_settingsForm.IsDisposed) _settingsForm.RefreshState();
        }

        public void SetAutoStart(bool enable)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunRegPath, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        string selfExe = Process.GetCurrentProcess().MainModule.FileName;
                        key.SetValue(RunValueName, "\"" + selfExe + "\"");
                    }
                    else
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                }
                SyncMenuChecks();
            }
            catch (Exception ex)
            {
                MessageBox.Show("修改开机自启失败：" + ex.Message, "Gemini 托盘助手",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        public static bool IsAutoStartEnabled()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(RunRegPath, false))
                {
                    if (key == null) return false;
                    return !string.IsNullOrEmpty(key.GetValue(RunValueName) as string);
                }
            }
            catch { return false; }
        }

        public void RequestExit()
        {
            ExitThread();
        }

        private void OnSessionEnding(object sender, SessionEndingEventArgs e)
        {
            CleanupAndRestore();
        }

        private void OnWinEvent(
            IntPtr hWinEventHook, uint eventType, IntPtr hwnd,
            int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            if (!Settings.HideOnMinimize || hwnd == IntPtr.Zero) return;
            if (IsGeminiMainWindow(hwnd))
            {
                HideWindow(hwnd);
            }
        }

        private void PollWindows()
        {
            // Prune closed or externally restored windows (e.g. user clicked official Gemini tray icon!)
            _hiddenWindows.RemoveWhere(h => !Native.IsWindow(h) || Native.IsWindowVisible(h));

            if (Settings.HideOnMinimize)
            {
                foreach (var hWnd in FindGeminiWindows(includeHidden: false))
                {
                    if (Native.IsIconic(hWnd))
                    {
                        HideWindow(hWnd);
                    }
                }
            }

            UpdateTrayIconVisibility();
            UpdateTooltip();
        }

        private void UpdateTooltip()
        {
            if (!_notifyIcon.Visible) return;
            string tip = _hiddenWindows.Count > 0
                ? string.Format("Gemini 托盘助手（已隐藏 {0} 个窗口，单击恢复）", _hiddenWindows.Count)
                : "Gemini 托盘助手（单击显示/隐藏）";
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            if (_notifyIcon.Text != tip) _notifyIcon.Text = tip;
        }

        private void HideWindow(IntPtr hWnd)
        {
            if (!Native.IsWindow(hWnd)) return;
            Native.ShowWindow(hWnd, Native.SW_HIDE);
            _hiddenWindows.Add(hWnd);
            UpdateTooltip();
        }

        private void HideAllVisible()
        {
            foreach (var hWnd in FindGeminiWindows(includeHidden: false))
            {
                HideWindow(hWnd);
            }
        }

        public void RestoreAllHidden(bool bringToFront)
        {
            var toRestore = new List<IntPtr>(_hiddenWindows);
            _hiddenWindows.Clear();
            foreach (var hWnd in toRestore)
            {
                if (!Native.IsWindow(hWnd)) continue;
                Native.ShowWindow(hWnd, Native.SW_RESTORE);
                Native.ShowWindow(hWnd, Native.SW_SHOW);
                if (bringToFront) Native.SetForegroundWindow(hWnd);
            }
            UpdateTooltip();
        }

        public void ToggleOrLaunch()
        {
            _hiddenWindows.RemoveWhere(h => !Native.IsWindow(h) || Native.IsWindowVisible(h));

            if (_hiddenWindows.Count > 0)
            {
                RestoreAllHidden(true);
                return;
            }

            var visible = FindGeminiWindows(includeHidden: false);
            if (visible.Count == 0)
            {
                var all = FindGeminiWindows(includeHidden: true);
                if (all.Count > 0)
                {
                    foreach (var hWnd in all)
                    {
                        Native.ShowWindow(hWnd, Native.SW_RESTORE);
                        Native.ShowWindow(hWnd, Native.SW_SHOW);
                        Native.SetForegroundWindow(hWnd);
                    }
                    return;
                }
                LaunchGemini();
                return;
            }

            IntPtr fg = Native.GetForegroundWindow();
            bool anyMinimized = false;
            bool isForeground = false;
            foreach (var hWnd in visible)
            {
                if (Native.IsIconic(hWnd)) anyMinimized = true;
                if (hWnd == fg) isForeground = true;
            }

            if (anyMinimized)
            {
                foreach (var hWnd in visible)
                {
                    Native.ShowWindow(hWnd, Native.SW_RESTORE);
                    Native.SetForegroundWindow(hWnd);
                }
            }
            else if (isForeground)
            {
                HideAllVisible();
            }
            else
            {
                foreach (var hWnd in visible)
                {
                    Native.ShowWindow(hWnd, Native.SW_SHOW);
                    Native.SetForegroundWindow(hWnd);
                }
            }
        }

        private static string GetGeminiLauncherPath()
        {
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string launcher = Path.Combine(localAppData, @"Google\Gemini\Gemini.exe");
            if (File.Exists(launcher)) return launcher;

            try
            {
                foreach (var p in Process.GetProcessesByName("Gemini"))
                {
                    try
                    {
                        string path = p.MainModule.FileName;
                        if (!string.IsNullOrEmpty(path) && File.Exists(path)) return path;
                    }
                    catch { }
                    finally { p.Dispose(); }
                }
            }
            catch { }

            return launcher;
        }

        private void LaunchGemini()
        {
            string exe = GetGeminiLauncherPath();
            if (!File.Exists(exe)) return;
            try
            {
                Process.Start(new ProcessStartInfo { FileName = exe, UseShellExecute = true });
            }
            catch { }
        }

        private static Icon LoadCrispGeminiIcon()
        {
            try
            {
                string exe = GetGeminiLauncherPath();
                if (File.Exists(exe))
                {
                    IntPtr hLarge, hSmall;
                    uint count = Native.ExtractIconEx(exe, 0, out hLarge, out hSmall, 1);
                    if (count > 0)
                    {
                        try
                        {
                            IntPtr pick = hSmall != IntPtr.Zero ? hSmall : hLarge;
                            if (pick != IntPtr.Zero)
                            {
                                using (Icon temp = Icon.FromHandle(pick))
                                {
                                    return (Icon)temp.Clone();
                                }
                            }
                        }
                        finally
                        {
                            if (hLarge != IntPtr.Zero) Native.DestroyIcon(hLarge);
                            if (hSmall != IntPtr.Zero) Native.DestroyIcon(hSmall);
                        }
                    }
                }
            }
            catch { }
            return SystemIcons.Application;
        }

        public static bool IsGeminiMainWindow(IntPtr hWnd)
        {
            if (!Native.IsWindow(hWnd)) return false;
            if (Native.GetWindow(hWnd, Native.GW_OWNER) != IntPtr.Zero) return false;

            int exStyle = Native.GetWindowLong(hWnd, Native.GWL_EXSTYLE);
            if ((exStyle & Native.WS_EX_TOOLWINDOW) != 0) return false;

            if (Native.GetWindowTextLength(hWnd) <= 0) return false;

            var cls = new StringBuilder(128);
            Native.GetClassName(hWnd, cls, cls.Capacity);
            if (!string.Equals(cls.ToString(), "Chrome_WidgetWin_1", StringComparison.Ordinal)) return false;

            uint pid;
            Native.GetWindowThreadProcessId(hWnd, out pid);
            if (pid == 0) return false;

            try
            {
                using (var proc = Process.GetProcessById((int)pid))
                {
                    return string.Equals(proc.ProcessName, "Gemini", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        public static List<IntPtr> FindGeminiWindows(bool includeHidden)
        {
            var result = new List<IntPtr>();
            Native.EnumWindows((hWnd, lParam) =>
            {
                if (!includeHidden && !Native.IsWindowVisible(hWnd)) return true;
                if (IsGeminiMainWindow(hWnd)) result.Add(hWnd);
                return true;
            }, IntPtr.Zero);
            return result;
        }

        public static int RestoreCommand()
        {
            foreach (var hWnd in FindGeminiWindows(includeHidden: true))
            {
                if (!Native.IsWindowVisible(hWnd) || Native.IsIconic(hWnd))
                {
                    Native.ShowWindow(hWnd, Native.SW_RESTORE);
                    Native.ShowWindow(hWnd, Native.SW_SHOW);
                }
            }
            return 0;
        }

        private void CleanupAndRestore()
        {
            if (_disposed) return;
            _disposed = true;
            _stopping = true;
            try { _showSettingsEvent.Set(); } catch { }
            try { SystemEvents.SessionEnding -= OnSessionEnding; } catch { }
            try { _pollTimer.Stop(); _pollTimer.Dispose(); } catch { }
            if (_winEventHook != IntPtr.Zero)
            {
                try { Native.UnhookWinEvent(_winEventHook); } catch { }
                _winEventHook = IntPtr.Zero;
            }
            if (_mouseHook != IntPtr.Zero)
            {
                try { Native.UnhookWindowsHookEx(_mouseHook); } catch { }
                _mouseHook = IntPtr.Zero;
            }
            if (_kbdHook != IntPtr.Zero)
            {
                try { Native.UnhookWindowsHookEx(_kbdHook); } catch { }
                _kbdHook = IntPtr.Zero;
            }
            try { _msgWindow.Dispose(); } catch { }
            try { if (_settingsForm != null && !_settingsForm.IsDisposed) _settingsForm.Dispose(); } catch { }
            try { RestoreAllHidden(false); } catch { }
            try { _notifyIcon.Visible = false; _notifyIcon.Dispose(); } catch { }
            try { _showSettingsEvent.Dispose(); } catch { }
        }

        protected override void ExitThreadCore()
        {
            CleanupAndRestore();
            base.ExitThreadCore();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            try { Native.SetProcessDPIAware(); } catch { }

            bool openSettings = false;
            if (args != null)
            {
                foreach (var a in args)
                {
                    if (string.Equals(a, "--restore", StringComparison.OrdinalIgnoreCase))
                    {
                        return TrayAppContext.RestoreCommand();
                    }
                    if (string.Equals(a, "--settings", StringComparison.OrdinalIgnoreCase))
                    {
                        openSettings = true;
                    }
                }
            }

            bool createdNew;
            using (var mutex = new Mutex(true, @"Local\GeminiWindowsTray_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    // Signal existing instance to pop up the Settings dialog
                    try
                    {
                        using (var ev = EventWaitHandle.OpenExisting(TrayAppContext.ShowSettingsEventName))
                        {
                            ev.Set();
                        }
                    }
                    catch { }
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayAppContext(openSettings));
            }
            return 0;
        }
    }
}
