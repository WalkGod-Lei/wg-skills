using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Win32;

namespace CodexSwitcherUI
{
    static class NativeMethods
    {
        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HTCAPTION = 0x2;
        public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        public const int DWMWCP_ROUND = 2;
        public const int DWMWA_BORDER_COLOR = 34;

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("gdi32.dll")]
        public static extern IntPtr CreateRoundRectRgn(int x1, int y1, int x2, int y2, int cx, int cy);

        [DllImport("user32.dll")]
        public static extern int SetWindowRgn(IntPtr hWnd, IntPtr hRgn, bool bRedraw);

        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("shcore.dll")]
        public static extern int SetProcessDpiAwareness(int awareness);
    }

    static class Program
    {
        private const string MutexName = "Local\\CodexSwitcherUI-WarmInstrument-SingleInstance";
        private const string WakeEventName = "Local\\CodexSwitcherUI-WarmInstrument-WakeEvent";

        [STAThread]
        static void Main(string[] args)
        {
            try { NativeMethods.SetProcessDpiAwareness(2); }
            catch { try { NativeMethods.SetProcessDPIAware(); } catch { } }

            bool startBackground = args.Any(a => string.Equals(a, "--background", StringComparison.OrdinalIgnoreCase));

            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (var wake = EventWaitHandle.OpenExisting(WakeEventName))
                        {
                            wake.Set();
                        }
                    }
                    catch { }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += (s, e) => LogErr("ThreadException: " + e.Exception);
                AppDomain.CurrentDomain.UnhandledException += (s, e) => LogErr("UnhandledException: " + e.ExceptionObject);
                try
                {
                    Application.Run(new SwitcherAppContext(startBackground, WakeEventName));
                }
                catch (Exception ex)
                {
                    LogErr("MainRun: " + ex);
                }
            }
        }

        public static void LogErr(string msg)
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Codex Account Switcher");
                Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "ui-debug.log"), DateTime.Now.ToString("HH:mm:ss.fff ") + msg + Environment.NewLine);
            }
            catch { }
        }
    }

    sealed class SwitcherAppContext : ApplicationContext
    {
        private readonly string _dataDir;
        private readonly string _noAgDir;
        private readonly string _hostExePath;
        private readonly string _uiHtmlPath;
        private readonly string _selfExePath;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };

        private NotifyIcon _trayIcon;
        private Icon _currentIcon;
        private SwitcherWindow _window;
        private Process _hostProcess;
        private StreamWriter _hostInput;
        private readonly object _hostWriteLock = new object();
        private volatile bool _isExiting;

        private string _latestSnapshotJson;
        private int? _lastTrayPct;
        private bool _lastShowPct = true;
        private string _lastActiveTitle = "Codex Switcher";
        private int _nextCmdId = 1;

        private EventWaitHandle _wakeEvent;
        private RegisteredWaitHandle _wakeReg;

        public SwitcherAppContext(bool startBackground, string wakeEventName)
        {
            _selfExePath = Application.ExecutablePath;
            string appDir = Path.GetDirectoryName(_selfExePath);
            _uiHtmlPath = Path.Combine(appDir, "ui", "index.html");

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _dataDir = Path.Combine(localAppData, "Codex Account Switcher");
            _noAgDir = Path.Combine(_dataDir, ".no-antigravity");
            Directory.CreateDirectory(_noAgDir);

            _hostExePath = FindSwitcherHostExe(localAppData);

            SetupTray();
            _window = new SwitcherWindow(this, _uiHtmlPath);

            // Listen for second-instance activation
            try
            {
                _wakeEvent = new EventWaitHandle(false, EventResetMode.AutoReset, wakeEventName);
                _wakeReg = ThreadPool.RegisterWaitForSingleObject(_wakeEvent, (state, timedOut) =>
                {
                    if (!_isExiting) RunOnUi(() => ShowPanel());
                }, null, -1, false);
            }
            catch { }

            StartHostProcess();

            // Force handle creation and defer initial ShowPanel to message loop
            var dummy = _window.Handle;
            if (!startBackground)
            {
                var t = new System.Windows.Forms.Timer { Interval = 120 };
                t.Tick += (s, e) =>
                {
                    t.Stop();
                    t.Dispose();
                    ShowPanel();
                };
                t.Start();
            }
        }

        private static string FindSwitcherHostExe(string localAppData)
        {
            string patched = Path.Combine(localAppData, "Codex Account Switcher", "patched-runtime", "SwitcherHost.exe");
            if (File.Exists(patched)) return patched;

            string runtimeRoot = Path.Combine(localAppData, "Codex Account Switcher Runtime");
            if (Directory.Exists(runtimeRoot))
            {
                foreach (string dir in Directory.GetDirectories(runtimeRoot))
                {
                    string candidate = Path.Combine(dir, "SwitcherHost.exe");
                    if (File.Exists(candidate)) return candidate;
                }
            }
            return patched;
        }

        private void SetupTray()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("打开 Codex Switcher", null, (s, e) => ShowPanel());
            menu.Items.Add("刷新额度", null, (s, e) => SendHostCommand(new Dictionary<string, object> { { "command", "refresh" } }));
            menu.Items.Add("打开 Codex 桌面端", null, (s, e) => OpenCodexDesktop());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出", null, (s, e) => ExitAll());

            _currentIcon = BuildTrayIcon(null, false);
            _trayIcon = new NotifyIcon
            {
                Icon = _currentIcon,
                Text = "Codex Switcher",
                Visible = true,
                ContextMenuStrip = menu
            };
            _trayIcon.MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    TogglePanel();
                }
            };

            // Ensure Windows 11 promotes our tray icon out of the ^ overflow menu
            Task.Run(() =>
            {
                Thread.Sleep(1200);
                if (PromoteTrayIconInRegistry())
                {
                    RunOnUi(() =>
                    {
                        if (_trayIcon != null)
                        {
                            _trayIcon.Visible = false;
                            _trayIcon.Visible = true;
                        }
                    });
                }
            });
        }

        private bool PromoteTrayIconInRegistry()
        {
            bool changed = false;
            try
            {
                using (var root = Registry.CurrentUser.OpenSubKey("Control Panel\\NotifyIconSettings", true))
                {
                    if (root == null) return false;
                    foreach (string subName in root.GetSubKeyNames())
                    {
                        using (var sub = root.OpenSubKey(subName, true))
                        {
                            if (sub == null) continue;
                            string exe = sub.GetValue("ExecutablePath") as string ?? "";
                            string tip = sub.GetValue("InitialTooltip") as string ?? "";
                            if (exe.IndexOf("CodexSwitcherUI.exe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                string.Equals(tip, "Codex Switcher", StringComparison.OrdinalIgnoreCase))
                            {
                                object cur = sub.GetValue("IsPromoted");
                                if (cur == null || Convert.ToInt32(cur) != 1)
                                {
                                    sub.SetValue("IsPromoted", 1, RegistryValueKind.DWord);
                                    changed = true;
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            return changed;
        }

        public void RunOnUi(Action action)
        {
            if (_window == null || _window.IsDisposed) return;
            if (_window.InvokeRequired)
            {
                try { _window.BeginInvoke(action); } catch { }
            }
            else
            {
                try { action(); } catch { }
            }
        }

        public void TogglePanel()
        {
            if (_window.Visible)
            {
                _window.Hide();
            }
            else
            {
                ShowPanel();
            }
        }

        public void ShowPanel()
        {
            _window.PositionNearTray();
            _window.MarkShownNow();
            if (!_window.Visible)
            {
                _window.Show();
            }
            if (_window.WindowState == FormWindowState.Minimized)
            {
                _window.WindowState = FormWindowState.Normal;
            }
            _window.Activate();
            _window.BringToFront();
            try { NativeMethods.SetForegroundWindow(_window.Handle); } catch { }
            if (!string.IsNullOrEmpty(_latestSnapshotJson))
            {
                _window.PostToWeb(_latestSnapshotJson);
            }
            PushHostMetaToWeb();
        }

        public void HidePanel()
        {
            if (_window != null && !_window.IsDisposed)
            {
                _window.Hide();
            }
        }

        private void StartHostProcess()
        {
            if (!File.Exists(_hostExePath))
            {
                PostErrorToWeb("未找到 SwitcherHost.exe：" + _hostExePath);
                return;
            }

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = _hostExePath,
                    WorkingDirectory = Path.GetDirectoryName(_hostExePath),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                // Isolate Antigravity completely inside this child process only
                psi.EnvironmentVariables["ANTIGRAVITY_HOME"] = _noAgDir;

                _hostProcess = Process.Start(psi);
                _hostInput = new StreamWriter(_hostProcess.StandardInput.BaseStream, new UTF8Encoding(false))
                {
                    AutoFlush = true
                };

                var outThread = new Thread(ReadHostStdoutLoop) { IsBackground = true };
                outThread.Start();

                var errThread = new Thread(ReadHostStderrLoop) { IsBackground = true };
                errThread.Start();

                SendHostCommand(new Dictionary<string, object> { { "command", "initialize" } });
            }
            catch (Exception ex)
            {
                PostErrorToWeb("启动 SwitcherHost 失败：" + ex.Message);
            }
        }

        private void ReadHostStderrLoop()
        {
            try
            {
                while (_hostProcess != null && !_hostProcess.HasExited)
                {
                    string line = _hostProcess.StandardError.ReadLine();
                    if (line == null) break;
                }
            }
            catch { }
        }

        private void ReadHostStdoutLoop()
        {
            try
            {
                while (_hostProcess != null && !_isExiting)
                {
                    string line = _hostProcess.StandardOutput.ReadLine();
                    if (line == null) break;
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    HandleHostMessage(line);
                }
            }
            catch { }

            if (!_isExiting)
            {
                RunOnUi(() => PostErrorToWeb("SwitcherHost 后台核心已停止，请点击重连或重启应用。"));
            }
        }

        private void HandleHostMessage(string rawLine)
        {
            Dictionary<string, object> msg = null;
            try { msg = _json.Deserialize<Dictionary<string, object>>(rawLine); }
            catch { return; }
            if (msg == null) return;

            string kind = msg.ContainsKey("kind") ? Convert.ToString(msg["kind"]) : "";

            if (kind == "platform")
            {
                Task.Run(() => HandlePlatformRequest(msg));
                return;
            }

            if (kind == "snapshot")
            {
                _latestSnapshotJson = rawLine;
                UpdateTrayFromSnapshot(msg);
                RunOnUi(() =>
                {
                    _window.PostToWeb(rawLine);
                    PushHostMetaToWeb();
                });
                return;
            }

            if (kind == "lowUsage")
            {
                string title = msg.ContainsKey("title") ? Convert.ToString(msg["title"]) : "Codex 额度提醒";
                string body = msg.ContainsKey("message") ? Convert.ToString(msg["message"]) : "";
                RunOnUi(() =>
                {
                    try { _trayIcon.ShowBalloonTip(5000, title, body, ToolTipIcon.Warning); } catch { }
                    _window.PostToWeb(rawLine);
                });
                return;
            }

            // completed / protocolError
            RunOnUi(() => _window.PostToWeb(rawLine));
        }

        private void HandlePlatformRequest(Dictionary<string, object> msg)
        {
            int reqId = msg.ContainsKey("id") ? Convert.ToInt32(msg["id"]) : 0;
            string method = msg.ContainsKey("method") ? Convert.ToString(msg["method"]) : "";
            string error = null;

            try
            {
                if (method == "openBrowser")
                {
                    string url = msg.ContainsKey("url") ? Convert.ToString(msg["url"]) : "";
                    Uri uri;
                    if (Uri.TryCreate(url, UriKind.Absolute, out uri) &&
                        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                    {
                        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
                    }
                    else
                    {
                        error = "Invalid sign-in address.";
                    }
                }
                else if (method == "closeDesktop")
                {
                    CloseCodexDesktop();
                }
                else if (method == "reopenDesktop")
                {
                    OpenCodexDesktop();
                }
                else
                {
                    error = "Unknown platform operation.";
                }
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }

            var reply = new Dictionary<string, object>
            {
                { "id", reqId },
                { "command", "platformReply" }
            };
            if (!string.IsNullOrEmpty(error))
            {
                reply["error"] = error;
            }
            WriteHostRaw(reply);
        }

        private void CloseCodexDesktop()
        {
            var targets = new List<Process>();
            foreach (var proc in Process.GetProcesses())
            {
                try
                {
                    string path = proc.MainModule != null ? proc.MainModule.FileName : "";
                    if (!string.IsNullOrEmpty(path) &&
                        (path.IndexOf("OpenAI.Codex", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         path.IndexOf("OpenAI\\Codex\\Codex.exe", StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        targets.Add(proc);
                    }
                }
                catch { }
            }

            foreach (var p in targets)
            {
                try { p.CloseMainWindow(); } catch { }
            }

            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < 3500)
            {
                if (targets.All(p => { try { return p.HasExited; } catch { return true; } }))
                    break;
                Thread.Sleep(150);
            }

            foreach (var p in targets)
            {
                try { if (!p.HasExited) p.Kill(); } catch { }
            }

            Thread.Sleep(350);
        }

        public void OpenCodexDesktop()
        {
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "shell:AppsFolder\\OpenAI.Codex_2p2nqsd0c76g0!App")
                {
                    UseShellExecute = true
                });
                return;
            }
            catch { }

            try
            {
                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Codex.lnk");
                if (File.Exists(desktopLnk))
                {
                    Process.Start(new ProcessStartInfo(desktopLnk) { UseShellExecute = true });
                }
            }
            catch { }
        }

        public void OpenResetLogFolder()
        {
            try
            {
                string logFile = Path.Combine(_dataDir, "auto-reset.jsonl");
                if (File.Exists(logFile))
                {
                    Process.Start("explorer.exe", "/select,\"" + logFile + "\"");
                }
                else if (Directory.Exists(_dataDir))
                {
                    Process.Start("explorer.exe", "\"" + _dataDir + "\"");
                }
            }
            catch { }
        }

        public bool GetLaunchAtLogin()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", false))
                {
                    if (key == null) return false;
                    string val = key.GetValue("CodexAccountSwitcher") as string;
                    if (string.IsNullOrEmpty(val)) return false;
                    return val.IndexOf(_selfExePath, StringComparison.OrdinalIgnoreCase) >= 0;
                }
            }
            catch { return false; }
        }

        public void SetLaunchAtLogin(bool enabled)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", true))
                {
                    if (key == null) return;
                    if (enabled)
                    {
                        key.SetValue("CodexAccountSwitcher", "\"" + _selfExePath + "\" --background");
                    }
                    else
                    {
                        key.DeleteValue("CodexAccountSwitcher", false);
                    }
                }
            }
            catch { }
            PushHostMetaToWeb();
        }

        public void PushHostMetaToWeb()
        {
            var meta = new Dictionary<string, object>
            {
                { "kind", "hostMeta" },
                { "launchAtLogin", GetLaunchAtLogin() },
                { "pinned", _window != null && _window.IsPinned },
                { "version", "Warm-Instrument 1.0" }
            };
            _window.PostToWeb(_json.Serialize(meta));
        }

        private void PostErrorToWeb(string message)
        {
            var err = new Dictionary<string, object>
            {
                { "kind", "bridgeError" },
                { "error", message }
            };
            _window.PostToWeb(_json.Serialize(err));
        }

        public int SendHostCommand(Dictionary<string, object> payload)
        {
            int id = Interlocked.Increment(ref _nextCmdId);
            payload["id"] = id;
            WriteHostRaw(payload);
            return id;
        }

        private void WriteHostRaw(Dictionary<string, object> payload)
        {
            lock (_hostWriteLock)
            {
                if (_hostInput == null) return;
                try
                {
                    string line = _json.Serialize(payload);
                    _hostInput.WriteLine(line);
                }
                catch { }
            }
        }

        public void HandleWebMessage(string rawJson)
        {
            Dictionary<string, object> msg = null;
            try { msg = _json.Deserialize<Dictionary<string, object>>(rawJson); }
            catch { return; }
            if (msg == null) return;

            string action = msg.ContainsKey("action") ? Convert.ToString(msg["action"]) : "";

            if (action == "ready")
            {
                if (!string.IsNullOrEmpty(_latestSnapshotJson))
                {
                    _window.PostToWeb(_latestSnapshotJson);
                }
                PushHostMetaToWeb();
                return;
            }
            if (action == "dragWindow")
            {
                _window.BeginWindowDrag();
                return;
            }
            if (action == "hideWindow")
            {
                HidePanel();
                return;
            }
            if (action == "togglePin")
            {
                _window.IsPinned = !_window.IsPinned;
                PushHostMetaToWeb();
                return;
            }
            if (action == "openCodex")
            {
                OpenCodexDesktop();
                return;
            }
            if (action == "openResetLog")
            {
                OpenResetLogFolder();
                return;
            }
            if (action == "setLaunchAtLogin")
            {
                bool val = msg.ContainsKey("value") && Convert.ToBoolean(msg["value"]);
                SetLaunchAtLogin(val);
                return;
            }
            if (action == "reconnectHost")
            {
                RestartHost();
                return;
            }
            if (action == "quitApp")
            {
                ExitAll();
                return;
            }
            if (action == "hostCommand")
            {
                var cmd = msg.ContainsKey("payload") ? msg["payload"] as Dictionary<string, object> : null;
                if (cmd != null)
                {
                    int clientReqId = msg.ContainsKey("clientReqId") ? Convert.ToInt32(msg["clientReqId"]) : 0;
                    int hostId = SendHostCommand(cmd);
                    if (clientReqId > 0)
                    {
                        var ack = new Dictionary<string, object>
                        {
                            { "kind", "commandDispatched" },
                            { "clientReqId", clientReqId },
                            { "hostId", hostId }
                        };
                        _window.PostToWeb(_json.Serialize(ack));
                    }
                }
            }
        }

        private void RestartHost()
        {
            try
            {
                if (_hostProcess != null && !_hostProcess.HasExited)
                {
                    _hostProcess.Kill();
                }
            }
            catch { }
            StartHostProcess();
        }

        private void UpdateTrayFromSnapshot(Dictionary<string, object> msg)
        {
            try
            {
                var state = msg.ContainsKey("state") ? msg["state"] as Dictionary<string, object> : null;
                if (state == null) return;

                bool showPct = true;
                var settings = state.ContainsKey("settings") ? state["settings"] as Dictionary<string, object> : null;
                if (settings != null && settings.ContainsKey("showsMenuBarPercentage"))
                {
                    showPct = Convert.ToBoolean(settings["showsMenuBarPercentage"]);
                }

                int? pct = null;
                if (state.ContainsKey("activeRemainingPercent") && state["activeRemainingPercent"] != null)
                {
                    pct = Convert.ToInt32(state["activeRemainingPercent"]);
                }

                string winMode = state.ContainsKey("activeUsageWindow") ? Convert.ToString(state["activeUsageWindow"]) : "fiveHour";
                string winLabel = winMode == "weekly" ? "7天" : "5小时";

                string activeId = state.ContainsKey("activeAccountID") ? Convert.ToString(state["activeAccountID"]) : "";
                string activeName = "Codex Switcher";
                var accounts = state.ContainsKey("accounts") ? state["accounts"] as object[] : null;
                if (accounts != null)
                {
                    foreach (var obj in accounts)
                    {
                        var row = obj as Dictionary<string, object>;
                        if (row == null) continue;
                        var prof = row.ContainsKey("profile") ? row["profile"] as Dictionary<string, object> : null;
                        if (prof != null && Convert.ToString(prof["id"]) == activeId)
                        {
                            activeName = prof.ContainsKey("displayName") && !string.IsNullOrEmpty(Convert.ToString(prof["displayName"]))
                                ? Convert.ToString(prof["displayName"])
                                : Convert.ToString(row["title"]);
                            break;
                        }
                    }
                }

                string tip = pct.HasValue
                    ? string.Format("{0} · {1}剩余 {2}%", activeName, winLabel, pct.Value)
                    : string.Format("{0} · Codex Switcher", activeName);
                if (tip.Length > 63) tip = tip.Substring(0, 63);

                bool iconChanged = (_lastTrayPct != pct) || (_lastShowPct != showPct);
                _lastTrayPct = pct;
                _lastShowPct = showPct;
                _lastActiveTitle = tip;

                RunOnUi(() =>
                {
                    if (_trayIcon == null) return;
                    _trayIcon.Text = tip;
                    if (iconChanged)
                    {
                        var nextIcon = BuildTrayIcon(pct, showPct);
                        var prev = _currentIcon;
                        _currentIcon = nextIcon;
                        _trayIcon.Icon = nextIcon;
                        if (prev != null) prev.Dispose();
                    }
                });
            }
            catch { }
        }

        private static bool IsSystemLightTaskbar()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", false))
                {
                    if (key == null) return false;
                    object val = key.GetValue("SystemUsesLightTheme");
                    return val != null && Convert.ToInt32(val) == 1;
                }
            }
            catch { return false; }
        }

        private static Icon BuildTrayIcon(int? percent, bool showPercent)
        {
            Size iconSize = SystemInformation.SmallIconSize;
            int w = Math.Max(16, iconSize.Width);
            int h = Math.Max(16, iconSize.Height);
            bool lightTaskbar = IsSystemLightTaskbar();

            Color fgColor = lightTaskbar
                ? Color.FromArgb(18, 18, 22)
                : Color.FromArgb(250, 250, 252);

            if (percent.HasValue && percent.Value <= 20)
            {
                fgColor = lightTaskbar
                    ? Color.FromArgb(194, 65, 12)
                    : Color.FromArgb(255, 183, 77);
            }

            using (var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);

                string text = (showPercent && percent.HasValue)
                    ? Math.Max(0, Math.Min(100, percent.Value)).ToString()
                    : "CX";

                // Pure bold digits on transparent background, fitted tightly to the exact tray icon size
                float emSize = h * (text.Length >= 3 ? 0.62f : 0.86f);
                using (var family = new FontFamily("Segoe UI"))
                using (var sf = new StringFormat(StringFormat.GenericTypographic)
                {
                    Alignment = StringAlignment.Near,
                    LineAlignment = StringAlignment.Near,
                    FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces
                })
                using (var path = new GraphicsPath())
                {
                    path.AddString(text, family, (int)FontStyle.Bold, emSize, PointF.Empty, sf);
                    RectangleF bounds = path.GetBounds();
                    if (bounds.Width > 0.1f && bounds.Height > 0.1f)
                    {
                        float maxW = w - (w >= 24 ? 1.5f : 0.5f);
                        float maxH = h * 0.84f;
                        float scaleX = maxW / bounds.Width;
                        float scaleY = maxH / bounds.Height;
                        // Keep natural proportions; allow slight horizontal squeeze only for 3-digit "100"
                        float scale = Math.Min(scaleX, scaleY);
                        float sx = text.Length >= 3 ? Math.Min(scaleX, scaleY * 0.92f) : scale;
                        float sy = text.Length >= 3 ? Math.Min(scaleY * 0.96f, sx * 1.25f) : scale;

                        float drawW = bounds.Width * sx;
                        float drawH = bounds.Height * sy;
                        float dx = (w - drawW) * 0.5f - bounds.X * sx;
                        float dy = (h - drawH) * 0.5f - bounds.Y * sy;

                        using (var mat = new Matrix())
                        {
                            mat.Translate(dx, dy);
                            mat.Scale(sx, sy);
                            path.Transform(mat);
                        }

                        using (var brush = new SolidBrush(fgColor))
                        {
                            g.FillPath(brush, path);
                        }
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    return (Icon)Icon.FromHandle(hIcon).Clone();
                }
                finally
                {
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }

        private static GraphicsPath CreateRoundedRectPath(RectangleF rect, float radius)
        {
            float d = radius * 2f;
            var path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public void ExitAll()
        {
            if (_isExiting) return;
            _isExiting = true;

            try { if (_wakeReg != null) _wakeReg.Unregister(null); } catch { }
            try { if (_wakeEvent != null) _wakeEvent.Dispose(); } catch { }

            try
            {
                if (_hostInput != null) _hostInput.Close();
                if (_hostProcess != null && !_hostProcess.HasExited)
                {
                    if (!_hostProcess.WaitForExit(1000)) _hostProcess.Kill();
                }
            }
            catch { }

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }
            if (_currentIcon != null) _currentIcon.Dispose();
            if (_window != null && !_window.IsDisposed) _window.Close();

            ExitThread();
        }
    }

    sealed class SwitcherWindow : Form
    {
        private readonly SwitcherAppContext _ctx;
        private readonly string _uiHtmlPath;
        private WebView2 _webView;
        private bool _webReady;
        private readonly Queue<string> _pendingMessages = new Queue<string>();
        private DateTime _lastShownAt = DateTime.MinValue;
        public bool IsPinned { get; set; }

        public void MarkShownNow()
        {
            _lastShownAt = DateTime.UtcNow;
        }

        // Logical design size matching Plan A fixed chassis (396 x 548)
        private const int LogicalWidth = 396;
        private const int LogicalHeight = 548;

        public SwitcherWindow(SwitcherAppContext ctx, string uiHtmlPath)
        {
            _ctx = ctx;
            _uiHtmlPath = uiHtmlPath;

            Text = "Codex Switcher";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.FromArgb(243, 241, 235);
            DoubleBuffered = true;

            ApplyScaledSize();

            _webView = new WebView2
            {
                Dock = DockStyle.Fill,
                DefaultBackgroundColor = Color.FromArgb(243, 241, 235)
            };
            Controls.Add(_webView);

            Deactivate += (s, e) =>
            {
                if (!IsPinned && Visible && (DateTime.UtcNow - _lastShownAt).TotalMilliseconds > 450)
                {
                    Hide();
                }
            };

            HandleCreated += (s, e) => ApplyWindowCorners();
            Resize += (s, e) => ApplyWindowCorners();
            Shown += (s, e) =>
            {
                ApplyWindowCorners();
                EnsureWebViewStarted();
            };
        }

        private bool _webInitStarted;
        private void EnsureWebViewStarted()
        {
            if (_webInitStarted) return;
            _webInitStarted = true;
            InitWebViewAsync();
        }

        private float GetDpiScale()
        {
            using (var g = CreateGraphics())
            {
                return g.DpiX / 96f;
            }
        }

        private void ApplyScaledSize()
        {
            float scale = GetDpiScale();
            Size = new Size(
                (int)Math.Round(LogicalWidth * scale),
                (int)Math.Round(LogicalHeight * scale)
            );
        }

        private void ApplyWindowCorners()
        {
            try
            {
                // Windows 11 native smooth rounded corners + drop shadow
                int pref = NativeMethods.DWMWCP_ROUND;
                NativeMethods.DwmSetWindowAttribute(Handle, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, ref pref, sizeof(int));
            }
            catch { }

            try
            {
                float scale = GetDpiScale();
                int r = (int)Math.Round(22 * scale * 2);
                IntPtr rgn = NativeMethods.CreateRoundRectRgn(0, 0, Width + 1, Height + 1, r, r);
                NativeMethods.SetWindowRgn(Handle, rgn, true);
            }
            catch { }
        }

        public void PositionNearTray()
        {
            ApplyScaledSize();
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            int margin = (int)Math.Round(12 * GetDpiScale());
            int x = area.Right - Width - margin;
            int y = area.Bottom - Height - margin;
            Location = new Point(Math.Max(area.Left + margin, x), Math.Max(area.Top + margin, y));
        }

        public void BeginWindowDrag()
        {
            NativeMethods.ReleaseCapture();
            NativeMethods.SendMessage(Handle, NativeMethods.WM_NCLBUTTONDOWN, (IntPtr)NativeMethods.HTCAPTION, IntPtr.Zero);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                Hide();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private async void InitWebViewAsync()
        {
            try
            {
                string userDataDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Codex Account Switcher",
                    "webview2-profile"
                );
                var env = await CoreWebView2Environment.CreateAsync(null, userDataDir);
                await _webView.EnsureCoreWebView2Async(env);

                var s = _webView.CoreWebView2.Settings;
                s.AreDefaultContextMenusEnabled = false;
                s.AreDevToolsEnabled = false;
                s.IsStatusBarEnabled = false;
                s.IsZoomControlEnabled = false;
                s.AreBrowserAcceleratorKeysEnabled = false;

                _webView.CoreWebView2.WebMessageReceived += (sender, args) =>
                {
                    _ctx.HandleWebMessage(args.WebMessageAsJson);
                };

                _webView.CoreWebView2.NavigationCompleted += (sender, args) =>
                {
                    _webReady = true;
                    while (_pendingMessages.Count > 0)
                    {
                        _webView.CoreWebView2.PostWebMessageAsJson(_pendingMessages.Dequeue());
                    }
                    _ctx.PushHostMetaToWeb();
                };

                if (File.Exists(_uiHtmlPath))
                {
                    _webView.Source = new Uri(_uiHtmlPath);
                }
                else
                {
                    _webView.NavigateToString("<html><body style='font-family:sans-serif;padding:24px'>Missing UI file: " + _uiHtmlPath + "</body></html>");
                }
            }
            catch (Exception ex)
            {
                Program.LogErr("InitWebViewAsync failed: " + ex);
            }
        }

        public void PostToWeb(string json)
        {
            if (string.IsNullOrEmpty(json)) return;
            if (!_webReady || _webView == null || _webView.CoreWebView2 == null)
            {
                if (_pendingMessages.Count > 16) _pendingMessages.Dequeue();
                _pendingMessages.Enqueue(json);
                return;
            }
            try
            {
                _webView.CoreWebView2.PostWebMessageAsJson(json);
            }
            catch { }
        }
    }
}
