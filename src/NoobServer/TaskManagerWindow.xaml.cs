using System;
using System.Collections.ObjectModel;
using System.Text;
using System.Windows;
using NoobRAT.Net;

namespace NoobRAT
{
    public partial class TaskManagerWindow : Window
    {
        private readonly ServerCore _server;
        private readonly OnlineClient _client;
        private readonly ObservableCollection<TaskEntry> _tasks = new ObservableCollection<TaskEntry>();

        public TaskManagerWindow(ServerCore server, OnlineClient client)
        {
            InitializeComponent();
            _server = server;
            _client = client;
            Title = $"计划任务 - {client.Host} ({client.Ip})";
            TaskList.ItemsSource = _tasks;
            _server.FileFrame += OnFrame;
            _server.Send(_client.Id, "TASKS");
            SetStatus("正在读取计划任务…");
        }

        private void OnFrame(long id, string header, byte[] payload)
        {
            if (id != _client.Id) return;
            Dispatcher.Invoke(() =>
            {
                try
                {
                    if (header.StartsWith("TASKS|"))
                    {
                        ParseTasks(payload);
                    }
                    else if (header.StartsWith("ERR|"))
                    {
                        SetStatus("错误：" + header.Substring(4));
                    }
                }
                catch (Exception ex)
                {
                    SetStatus("处理计划任务数据出错：" + ex.Message);
                }
            });
        }

        private void ParseTasks(byte[] payload)
        {
            _tasks.Clear();
            string text = Encoding.UTF8.GetString(payload);
            foreach (var line in text.Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var p = line.Split('|');
                if (p.Length < 2) continue;
                _tasks.Add(new TaskEntry
                {
                    Name = p[0],
                    State = p[1],
                    NextRun = p.Length > 2 ? p[2] : ""
                });
            }
            SetStatus($"共 {_tasks.Count} 个计划任务");
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            _server.Send(_client.Id, "TASKS");
            SetStatus("正在刷新计划任务…");
        }

        private void SetStatus(string s) => StatusText.Text = s;

        protected override void OnClosed(EventArgs e)
        {
            _server.FileFrame -= OnFrame;
            base.OnClosed(e);
        }
    }
}
