using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using NoobRAT.Net;

namespace NoobRAT
{
    public class GroupInfo
    {
        public string Name { get; set; }
        public int Count { get; set; }
    }

    public partial class MainWindow : Window
    {
        private readonly ServerCore _server = new ServerCore();
        private readonly ObservableCollection<OnlineClient> _clients = new ObservableCollection<OnlineClient>();
        private readonly Dictionary<long, ScreenWindow> _screenWindows = new Dictionary<long, ScreenWindow>();
        private readonly Dictionary<long, FileManagerWindow> _fileWindows = new Dictionary<long, FileManagerWindow>();
        private readonly Dictionary<long, ProcessManagerWindow> _procWindows = new Dictionary<long, ProcessManagerWindow>();
        private readonly Dictionary<long, RegistryWindow> _regWindows = new Dictionary<long, RegistryWindow>();
        private readonly Dictionary<long, TaskManagerWindow> _taskWindows = new Dictionary<long, TaskManagerWindow>();

        private DispatcherTimer _bgTimer;
        private GradientStop _gs1, _gs2, _gs3;
        private double _phase;
        private bool _dir = true;
        private bool _isDark;
        private string _port = "888";
        private string _selectedGroup = "全部";
        private readonly List<string> _persistedGroups = new List<string>();
        public ObservableCollection<GroupInfo> Groups { get; } = new ObservableCollection<GroupInfo>();

        private Color[] _bgA, _bgB;

        private static readonly Color[] LightA =
        {
            Color.FromRgb(0xEC, 0xF1, 0xF8),
            Color.FromRgb(0xE4, 0xEB, 0xF3),
            Color.FromRgb(0xE9, 0xEE, 0xF6)
        };
        private static readonly Color[] LightB =
        {
            Color.FromRgb(0xF6, 0xF8, 0xFC),
            Color.FromRgb(0xEE, 0xF2, 0xFA),
            Color.FromRgb(0xE1, 0xE8, 0xF2)
        };
        private static readonly Color[] DarkA =
        {
            Color.FromRgb(0x14, 0x18, 0x1F),
            Color.FromRgb(0x17, 0x1C, 0x24),
            Color.FromRgb(0x13, 0x17, 0x1E)
        };
        private static readonly Color[] DarkB =
        {
            Color.FromRgb(0x1B, 0x21, 0x2B),
            Color.FromRgb(0x19, 0x1F, 0x28),
            Color.FromRgb(0x16, 0x1B, 0x23)
        };

        public MainWindow()
        {
            InitializeComponent();
            _server.ClientJoin += OnJoin;
            _server.ClientLeave += OnLeave;
            _server.FrameReceived += OnFrame;
            _server.FileFrame += OnDefenderFrame;
            _server.Log += OnLog;
            GroupList.ItemsSource = Groups;
            InitBackgroundAnimation();
            LoadSettings();
            RefreshGroups();
            RefreshList();
            TryStartServer();
        }

        private void InitBackgroundAnimation()
        {
            _bgA = LightA;
            _bgB = LightB;
            var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
            _gs1 = new GradientStop(LightA[0], 0);
            _gs2 = new GradientStop(LightA[1], 0.5);
            _gs3 = new GradientStop(LightA[2], 1);
            brush.GradientStops.Add(_gs1);
            brush.GradientStops.Add(_gs2);
            brush.GradientStops.Add(_gs3);
            RootBorder.Background = brush;

            _bgTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            _bgTimer.Tick += BgTimer_Tick;
            _bgTimer.Start();
        }

        private void BgTimer_Tick(object sender, EventArgs e)
        {
            _phase += _dir ? 0.012 : -0.012;
            if (_phase >= 1) { _phase = 1; _dir = false; }
            else if (_phase <= 0) { _phase = 0; _dir = true; }
            _gs1.Color = Lerp(_bgA[0], _bgB[0], _phase);
            _gs2.Color = Lerp(_bgA[1], _bgB[1], _phase);
            _gs3.Color = Lerp(_bgA[2], _bgB[2], _phase);
        }

        private static Color Lerp(Color a, Color b, double t)
        {
            return Color.FromRgb(
                (byte)(a.R + (b.R - a.R) * t),
                (byte)(a.G + (b.G - a.G) * t),
                (byte)(a.B + (b.B - a.B) * t));
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            GlassHelper.SetDarkMode(this, _isDark);
        }

        // ---------- 主题 ----------

        private void ApplyTheme(bool dark)
        {
            _isDark = dark;
            _bgA = dark ? DarkA : LightA;
            _bgB = dark ? DarkB : LightB;

            SetBrush("Card",       dark ? Color.FromRgb(0x1E, 0x25, 0x30) : Color.FromRgb(0xFF, 0xFF, 0xFF));
            SetBrush("CardBorder", dark ? Color.FromRgb(0x2E, 0x37, 0x46) : Color.FromRgb(0xE3, 0xE9, 0xF2));
            SetBrush("InputBg",    dark ? Color.FromRgb(0x17, 0x1D, 0x27) : Color.FromRgb(0xF5, 0xF8, 0xFC));
            SetBrush("SideBg",     dark ? Color.FromRgb(0x15, 0x1A, 0x22) : Color.FromRgb(0xFF, 0xFF, 0xFF));
            SetBrush("TextMain",   dark ? Colors.White : Colors.Black);
            SetBrush("TextSub",    dark ? Color.FromRgb(0xAA, 0xB4, 0xC4) : Color.FromRgb(0x55, 0x5F, 0x70));
            SetBrush("ItemHover",  dark ? Color.FromRgb(0x26, 0x30, 0x3F) : Color.FromRgb(0xEE, 0xF3, 0xFC));
            SetBrush("ItemSel",    dark ? Color.FromRgb(0x2A, 0x3D, 0x5C) : Color.FromRgb(0xE0, 0xEB, 0xFF));
            SetBrush("ContextBg",  dark ? Color.FromRgb(0x1E, 0x25, 0x30) : Color.FromRgb(0xFF, 0xFF, 0xFF));

            Foreground = (Brush)Resources["TextMain"];
            if (_gs1 != null) { _gs1.Color = _bgA[0]; _gs2.Color = _bgA[1]; _gs3.Color = _bgA[2]; }
            GlassHelper.SetDarkMode(this, dark);
            CtxMenu.Background = (Brush)Resources["ContextBg"];
            CtxMenu.Foreground = (Brush)Resources["TextMain"];
            CtxMenu.BorderBrush = (Brush)Resources["CardBorder"];
            GroupMenu.Background = (Brush)Resources["ContextBg"];
            GroupMenu.Foreground = (Brush)Resources["TextMain"];
            GroupMenu.BorderBrush = (Brush)Resources["CardBorder"];
        }

        private void SetBrush(string key, Color c)
        {
            var old = (SolidColorBrush)Resources[key];
            if (old.IsFrozen) Resources[key] = new SolidColorBrush(c);
            else old.Color = c;
        }

        // ---------- 设置持久化 ----------

        private static string ConfigPath =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ServerConfig.ini");

        private void LoadSettings()
        {
            string port = "888";
            string theme = "Light";
            try
            {
                if (File.Exists(ConfigPath))
                {
                    foreach (var raw in File.ReadAllLines(ConfigPath))
                    {
                        int i = raw.IndexOf('=');
                        if (i < 0) continue;
                        string k = raw.Substring(0, i).Trim();
                        string v = raw.Substring(i + 1).Trim();
                        if (k == "Port") port = v;
                        else if (k == "Theme") theme = v;
                        else if (k == "Groups") _persistedGroups.AddRange(
                            v.Split(',').Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()));
                    }
                }
            }
            catch { }

            _port = port;
            ApplyTheme(false);
        }

        private void SaveSettings()
        {
            try
            {
                string theme = _isDark ? "Dark" : "Light";
                File.WriteAllLines(ConfigPath, new[]
                {
                    "Port=" + _port,
                    "Theme=" + theme,
                    "Groups=" + string.Join(",", _persistedGroups)
                });
            }
            catch { }
        }

        private void Settings_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SettingsWindow(_port);
            dlg.Owner = this;
            if (dlg.ShowDialog() == true)
            {
                if (!_server.IsRunning) _port = dlg.Port;
                ApplyTheme(false);
                SaveSettings();
            }
        }

        // ---------- 分组 ----------

        private void RefreshGroups()
        {
            Groups.Clear();
            Groups.Add(new GroupInfo { Name = "全部", Count = _clients.Count });

            var actual = _clients.Where(c => !string.IsNullOrEmpty(c.Group))
                                 .Select(c => c.Group).Distinct().OrderBy(x => x).ToList();
            var all = _persistedGroups.Concat(actual).Distinct().OrderBy(x => x).ToList();
            foreach (var g in all)
            {
                Groups.Add(new GroupInfo { Name = g, Count = _clients.Count(c => c.Group == g) });
            }
        }

        private void RefreshList()
        {
            IEnumerable<OnlineClient> q = _clients;
            if (_selectedGroup != "全部") q = _clients.Where(c => c.Group == _selectedGroup);
            ClientList.ItemsSource = q.ToList();
        }

        private void GroupList_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            var sel = GroupList.SelectedItem as GroupInfo;
            if (sel == null) return;
            _selectedGroup = sel.Name;
            RefreshList();
        }

        private void CreateGroup_Click(object sender, RoutedEventArgs e)
        {
            string name = InputDialog.Show(this, "创建分组", "分组名称：");
            if (string.IsNullOrEmpty(name)) return;
            if (_persistedGroups.Contains(name))
            {
                MessageBox.Show("该分组已存在", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _persistedGroups.Add(name);
            SaveSettings();
            RefreshGroups();
        }

        private void DeleteGroup_Click(object sender, RoutedEventArgs e)
        {
            var sel = GroupList.SelectedItem as GroupInfo;
            if (sel == null || sel.Name == "全部") return;

            var result = MessageBox.Show($"确认删除分组「{sel.Name}」？组内客户端将归入未分组。",
                "确认删除", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (result != MessageBoxResult.OK) return;

            foreach (var c in _clients.Where(c => c.Group == sel.Name).ToList())
                c.Group = "";
            _persistedGroups.Remove(sel.Name);
            SaveSettings();
            RefreshGroups();
            RefreshList();
        }

        private void SetGroup_Click(object sender, RoutedEventArgs e)
        {
            var c = (OnlineClient)ClientList.SelectedItem;
            if (c == null) return;

            var groups = new List<string> { "全部" };
            groups.AddRange(_persistedGroups
                .Concat(_clients.Select(x => x.Group))
                .Where(x => !string.IsNullOrEmpty(x))
                .Distinct()
                .OrderBy(x => x));

            string g = GroupSelect.Show(this, groups, string.IsNullOrEmpty(c.Group) ? "全部" : c.Group);
            if (string.IsNullOrEmpty(g)) return;

            string target = g == "全部" ? "" : g;
            _server.SetGroup(c.Id, target);
            c.Group = target;
            RefreshGroups();
            RefreshList();
        }

        private void Offline_Click(object sender, RoutedEventArgs e)
        {
            var c = (OnlineClient)ClientList.SelectedItem;
            if (c == null) return;
            _server.Send(c.Id, "EXIT");
            _server.Kick(c.Id);
            OnLeave(c.Id);
            AppendLog($"已下线客户端（进程已退出，程序保留）：{c.Host} / {c.Ip}");
        }

        private void Restart_Click(object sender, RoutedEventArgs e)
        {
            var c = (OnlineClient)ClientList.SelectedItem;
            if (c == null) return;
            _server.Send(c.Id, "RESTART");
            _server.Kick(c.Id);
            OnLeave(c.Id);
            AppendLog($"已指令客户端重启：{c.Host} / {c.Ip}");
        }

        private void DefenderExcl_Click(object sender, RoutedEventArgs e)
        {
            var c = (OnlineClient)ClientList.SelectedItem;
            if (c == null) return;

            if (c.Priv != "管理员")
            {
                MessageBox.Show(
                    "当前客户端不是管理员权限，添加 Defender 排除项可能会失败。",
                    "权限提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            _server.Send(c.Id, "DEFEXCL");
            AppendLog($"已请求添加 Defender 排除项：{c.Host} / {c.Ip}");
        }

        private void Power_Click(string cmd, string label)
        {
            var c = (OnlineClient)ClientList.SelectedItem;
            if (c == null) return;
            _server.Send(c.Id, cmd);
            AppendLog($"{label}指令已发送：{c.Host} / {c.Ip}");
        }

        private void Shutdown_Click(object sender, RoutedEventArgs e) => Power_Click("SHUTDOWN", "关机");
        private void Reboot_Click(object sender, RoutedEventArgs e) => Power_Click("REBOOT", "重启");
        private void Logoff_Click(object sender, RoutedEventArgs e) => Power_Click("LOGOFF", "注销");
        private void Lock_Click(object sender, RoutedEventArgs e) => Power_Click("LOCK", "锁屏");

        private void Remark_Click(object sender, RoutedEventArgs e)
        {
            var c = (OnlineClient)ClientList.SelectedItem;
            if (c == null) return;
            string remark = InputDialog.Show(this, "编辑备注", "备注内容：", c.Remark);
            if (remark == null) return;
            _server.SetRemark(c.Id, remark);
            c.Remark = remark;
            RefreshList();
        }

        // ---------- 服务端 ----------

        private void Start_Click(object sender, RoutedEventArgs e)
        {
            if (_server.IsRunning) StopServer();
            else TryStartServer();
        }

        private void TryStartServer()
        {
            if (!int.TryParse(_port, out int port) || port < 1 || port > 65535)
            {
                MessageBox.Show("端口号无效（1-65535）", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            try
            {
                _server.Start(port);
                StartBtn.Content = "停止监听";
                SaveSettings();
            }
            catch (Exception ex)
            {
                AppendLog("启动失败：" + ex.Message);
                MessageBox.Show("启动失败：" + ex.Message, "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StopServer()
        {
            _server.Stop();
            _clients.Clear();
            RefreshGroups();
            RefreshList();
            StartBtn.Content = "启动监听";
        }

        private void OnJoin(OnlineClient c)
        {
            Dispatcher.Invoke(() =>
            {
                _clients.Add(c);
                RefreshGroups();
                RefreshList();
                RefreshCount();
            });
        }

        private void OnLeave(long id)
        {
            Dispatcher.Invoke(() =>
            {
                var f = _clients.FirstOrDefault(x => x.Id == id);
                if (f != null) _clients.Remove(f);
                RefreshGroups();
                RefreshList();
                RefreshCount();
            });
        }

        private void OnFrame(long id, byte[] jpeg)
        {
            Dispatcher.Invoke(() =>
            {
                if (_screenWindows.TryGetValue(id, out ScreenWindow w)) w.PushFrame(jpeg);
            });
        }

        private void OnDefenderFrame(long id, string header, byte[] payload)
        {
            if (header == null || !header.StartsWith("DEFEXCL")) return;
            string text = payload != null ? System.Text.Encoding.UTF8.GetString(payload) : "";
            Dispatcher.Invoke(() => AppendLog($"Defender 排除项：{header} {text}".Trim()));
        }

        private void OnLog(string s)
        {
            Dispatcher.Invoke(() => AppendLog(s));
        }

        private void ViewScreen_Click(object sender, RoutedEventArgs e)
        {
            var c = (OnlineClient)ClientList.SelectedItem;
            if (c == null) return;

            if (!_screenWindows.TryGetValue(c.Id, out ScreenWindow w) || !w.IsLoaded)
            {
                w = new ScreenWindow(_server, c);
                _screenWindows[c.Id] = w;
                w.Closed += (s, args) => _screenWindows.Remove(c.Id);
                w.Show();
            }
            _server.Send(c.Id, "SCREEN");
            AppendLog($"请求屏幕画面：{c.Host}");
        }

        private void ViewDesktop_Click(object sender, RoutedEventArgs e)
        {
            var c = (OnlineClient)ClientList.SelectedItem;
            if (c == null) return;

            if (_screenWindows.TryGetValue(c.Id, out ScreenWindow old) && old.IsLoaded)
                old.Close();

            var w = new ScreenWindow(_server, c, true);
            _screenWindows[c.Id] = w;
            w.Closed += (s, args) => _screenWindows.Remove(c.Id);
            w.Show();
            AppendLog($"请求桌面画面：{c.Host}");
        }

        private void FileManager_Click(object sender, RoutedEventArgs e)
        {
            var c = (OnlineClient)ClientList.SelectedItem;
            if (c == null) return;
            if (!_fileWindows.TryGetValue(c.Id, out FileManagerWindow w) || !w.IsLoaded)
            {
                w = new FileManagerWindow(_server, c);
                _fileWindows[c.Id] = w;
                w.Closed += (s, args) => _fileWindows.Remove(c.Id);
                w.Show();
            }
            AppendLog($"打开文件管理：{c.Host}");
        }

        private void Process_Click(object sender, RoutedEventArgs e)
        {
            var c = (OnlineClient)ClientList.SelectedItem;
            if (c == null) return;
            if (!_procWindows.TryGetValue(c.Id, out ProcessManagerWindow w) || !w.IsLoaded)
            {
                w = new ProcessManagerWindow(_server, c);
                _procWindows[c.Id] = w;
                w.Closed += (s, args) => _procWindows.Remove(c.Id);
                w.Show();
            }
            AppendLog($"打开进程管理：{c.Host}");
        }

        private void Registry_Click(object sender, RoutedEventArgs e)
        {
            var c = (OnlineClient)ClientList.SelectedItem;
            if (c == null) return;
            if (!_regWindows.TryGetValue(c.Id, out RegistryWindow w) || !w.IsLoaded)
            {
                w = new RegistryWindow(_server, c);
                _regWindows[c.Id] = w;
                w.Closed += (s, args) => _regWindows.Remove(c.Id);
                w.Show();
            }
            AppendLog($"打开注册表：{c.Host}");
        }

        private void Tasks_Click(object sender, RoutedEventArgs e)
        {
            var c = (OnlineClient)ClientList.SelectedItem;
            if (c == null) return;
            if (!_taskWindows.TryGetValue(c.Id, out TaskManagerWindow w) || !w.IsLoaded)
            {
                w = new TaskManagerWindow(_server, c);
                _taskWindows[c.Id] = w;
                w.Closed += (s, args) => _taskWindows.Remove(c.Id);
                w.Show();
            }
            AppendLog($"打开计划任务：{c.Host}");
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            var c = (OnlineClient)ClientList.SelectedItem;
            if (c == null) return;

            var result = MessageBox.Show(
                $"确认卸载客户端 {c.Host}（{c.Ip}）？该操作会删除目标上的客户端程序。",
                "确认卸载", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (result != MessageBoxResult.OK) return;

            _server.Send(c.Id, "DELETE");
            _server.Kick(c.Id);
            OnLeave(c.Id);
            AppendLog($"已发送卸载指令：{c.Host} / {c.Ip}");
        }

        private void RefreshCount()
        {
            CountText.Text = $"在线 {_clients.Count}";
        }

        private void AppendLog(string s)
        {
            LogBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}\n");
            LogBox.ScrollToEnd();
        }

        private void ClearLog_Click(object sender, RoutedEventArgs e)
        {
            LogBox.Clear();
        }
    }
}
