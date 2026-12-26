using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Windows;
using NoobRAT.Net;

namespace NoobRAT
{
    public partial class ProcessManagerWindow : Window
    {
        private readonly ServerCore _server;
        private readonly OnlineClient _client;
        private readonly ObservableCollection<ProcEntry> _procs = new ObservableCollection<ProcEntry>();
        private List<ProcEntry> _all = new List<ProcEntry>();
        private string _filter = "全部进程";

        public ProcessManagerWindow(ServerCore server, OnlineClient client)
        {
            InitializeComponent();
            _server = server;
            _client = client;
            Title = $"进程管理 - {client.Host} ({client.Ip})";
            ProcList.ItemsSource = _procs;
            _server.FileFrame += OnFrame;
            _server.Send(_client.Id, "PROCS");
            SetStatus("正在读取进程列表…");
        }

        private ProcEntry Selected => ProcList.SelectedItem as ProcEntry;

        private void OnFrame(long id, string header, byte[] payload)
        {
            if (id != _client.Id) return;
            Dispatcher.Invoke(() =>
            {
                try
                {
                    if (header.StartsWith("PROCS|"))
                    {
                        ParseProcs(payload);
                    }
                    else if (header.StartsWith("ERR|"))
                    {
                        SetStatus("错误：" + header.Substring(4));
                    }
                }
                catch (Exception ex)
                {
                    SetStatus("处理进程数据出错：" + ex.Message);
                }
            });
        }

        private void ParseProcs(byte[] payload)
        {
            _all.Clear();
            string text = Encoding.UTF8.GetString(payload);
            foreach (var line in text.Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var p = line.Split('|');
                if (p.Length < 4) continue;
                int.TryParse(p[0], out int pid);
                bool.TryParse(p[3] == "1" ? "true" : "false", out bool isWindow);
                _all.Add(new ProcEntry
                {
                    Pid = pid,
                    Name = p[1],
                    Title = p[2],
                    IsWindow = isWindow
                });
            }
            ApplyFilter();
            SetStatus($"共 {_all.Count} 个进程");
        }

        private void ApplyFilter()
        {
            IEnumerable<ProcEntry> q = _all;
            if (_filter == "窗口进程") q = _all.Where(x => x.IsWindow);
            else if (_filter == "后台进程") q = _all.Where(x => !x.IsWindow);
            _procs.Clear();
            foreach (var e in q.OrderBy(x => x.IsWindow ? 0 : 1).ThenBy(x => x.Name)) _procs.Add(e);
        }

        private void FilterBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            var cb = FilterBox.SelectedItem as System.Windows.Controls.ComboBoxItem;
            if (cb == null) return;
            _filter = cb.Content.ToString();
            ApplyFilter();
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            _server.Send(_client.Id, "PROCS");
            SetStatus("正在刷新进程列表…");
        }

        private void Kill_Click(object sender, RoutedEventArgs e)
        {
            var entry = Selected;
            if (entry == null) { SetStatus("请先选择一个进程"); return; }
            var result = MessageBox.Show($"确认结束进程「{entry.Name}」(PID {entry.Pid})？",
                "结束进程", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (result != MessageBoxResult.OK) return;
            _server.Send(_client.Id, "KILL|" + entry.Pid);
            SetStatus("已发送结束指令：" + entry.Name);
            Refresh_Click(sender, e);
        }

        private void SetStatus(string s) => StatusText.Text = s;

        protected override void OnClosed(EventArgs e)
        {
            _server.FileFrame -= OnFrame;
            base.OnClosed(e);
        }
    }
}
