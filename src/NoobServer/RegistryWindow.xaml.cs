using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using NoobRAT.Net;

namespace NoobRAT
{
    public partial class RegistryWindow : Window
    {
        private readonly ServerCore _server;
        private readonly OnlineClient _client;
        private readonly ObservableCollection<RegValueEntry> _values = new ObservableCollection<RegValueEntry>();
        private readonly List<string> _subKeys = new List<string>();
        private string _hive = "HKCU";
        private string _path = "";

        public RegistryWindow(ServerCore server, OnlineClient client)
        {
            InitializeComponent();
            _server = server;
            _client = client;
            Title = $"注册表管理 - {client.Host} ({client.Ip})";
            ValueList.ItemsSource = _values;
            _server.FileFrame += OnFrame;
            Navigate(_hive, "");
        }

        private RegValueEntry Selected => ValueList.SelectedItem as RegValueEntry;

        private void Navigate(string hive, string path)
        {
            _hive = hive;
            _path = path ?? "";
            PathText.Text = _hive + (string.IsNullOrEmpty(_path) ? "" : "\\" + _path);
            _server.Send(_client.Id, "REGKEYS|" + _hive + "|" + _path);
            _server.Send(_client.Id, "REGVALS|" + _hive + "|" + _path);
            SetStatus("正在读取注册表…");
        }

        private void OnFrame(long id, string header, byte[] payload)
        {
            if (id != _client.Id) return;
            Dispatcher.Invoke(() =>
            {
                try
                {
                    if (header.StartsWith("REGKEYS|"))
                    {
                        FillKeys(payload);
                    }
                    else if (header.StartsWith("REGVALS|"))
                    {
                        FillValues(payload);
                    }
                    else if (header == "REGOK")
                    {
                        SetStatus("操作成功");
                        _server.Send(_client.Id, "REGVALS|" + _hive + "|" + _path);
                    }
                    else if (header.StartsWith("REGERR|"))
                    {
                        SetStatus("注册表错误：" + header.Substring(7));
                    }
                }
                catch (Exception ex)
                {
                    SetStatus("处理注册表数据出错：" + ex.Message);
                }
            });
        }

        private void FillKeys(byte[] payload)
        {
            _subKeys.Clear();
            string text = Encoding.UTF8.GetString(payload);
            foreach (var line in text.Split('\n'))
            {
                if (!string.IsNullOrWhiteSpace(line)) _subKeys.Add(line);
            }
            KeyList.Items.Clear();
            if (!string.IsNullOrEmpty(_path)) KeyList.Items.Add("..");
            foreach (var k in _subKeys.OrderBy(x => x)) KeyList.Items.Add(k);
            SetStatus($"共 {_subKeys.Count} 个子项");
        }

        private void FillValues(byte[] payload)
        {
            _values.Clear();
            string text = Encoding.UTF8.GetString(payload);
            foreach (var line in text.Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                var p = line.Split('|');
                if (p.Length < 3) continue;
                _values.Add(new RegValueEntry { Name = p[0], Kind = p[1], Data = p[2] });
            }
            SetStatus($"共 {_values.Count} 个值");
        }

        private void KeyList_DoubleClick(object sender, RoutedEventArgs e)
        {
            if (!(KeyList.SelectedItem is string key)) return;
            if (key == "..")
            {
                var parts = _path.Split('\\').ToList();
                parts.RemoveAt(parts.Count - 1);
                Navigate(_hive, string.Join("\\", parts));
                return;
            }
            Navigate(_hive, string.IsNullOrEmpty(_path) ? key : _path + "\\" + key);
        }

        private void Up_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_path)) return;
            KeyList_DoubleClick(sender, e);
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => Navigate(_hive, _path);

        private void HiveBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_server == null) return;
            if (HiveBox.SelectedItem is ComboBoxItem item)
                Navigate(item.Content.ToString(), "");
        }

        private void NewKey_Click(object sender, RoutedEventArgs e)
        {
            string name = InputDialog.Show(this, "新建项", "项名称：");
            if (string.IsNullOrWhiteSpace(name)) return;
            string full = string.IsNullOrEmpty(_path) ? name.Trim() : _path + "\\" + name.Trim();
            _server.Send(_client.Id, "REGNEWKEY|" + _hive + "|" + full);
            SetStatus("正在新建项：" + name.Trim());
            Refresh_Click(sender, e);
        }

        private void DelKey_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_path)) { SetStatus("根目录不能删除"); return; }
            var result = MessageBox.Show($"确认删除注册表项「{PathText.Text}」及其所有子项？",
                "删除项", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (result != MessageBoxResult.OK) return;
            _server.Send(_client.Id, "REGDELKEY|" + _hive + "|" + _path);
            SetStatus("已发送删除项指令");
            Up_Click(sender, e);
        }

        private void AddValue_Click(object sender, RoutedEventArgs e)
        {
            string name = InputDialog.Show(this, "添加值", "值名称：");
            if (string.IsNullOrWhiteSpace(name)) return;
            string data = InputDialog.Show(this, "添加值", "数据：", "");
            if (data == null) return;
            SendValue(name.Trim(), data);
        }

        private void EditValue_Click(object sender, RoutedEventArgs e)
        {
            var entry = Selected;
            if (entry == null) { SetStatus("请先选择一个值"); return; }
            string realName = entry.Name == "(默认)" ? "" : entry.Name;
            string data = InputDialog.Show(this, "修改值", "数据：", entry.Data);
            if (data == null) return;
            SendValue(realName, data);
        }

        private void DelValue_Click(object sender, RoutedEventArgs e)
        {
            var entry = Selected;
            if (entry == null) { SetStatus("请先选择一个值"); return; }
            var result = MessageBox.Show($"确认删除值「{entry.Name}」？",
                "删除值", MessageBoxButton.OKCancel, MessageBoxImage.Warning);
            if (result != MessageBoxResult.OK) return;
            string realName = entry.Name == "(默认)" ? "" : entry.Name;
            _server.Send(_client.Id, "REGDELVAL|" + _hive + "|" + _path + "|" + realName);
            SetStatus("已发送删除值指令：" + entry.Name);
            Refresh_Click(sender, e);
        }

        private void SendValue(string name, string data)
        {
            var payload = Encoding.UTF8.GetBytes(data ?? "");
            _server.Send(_client.Id, "REGADD|" + _hive + "|" + _path + "|" + name + "|String", payload);
            SetStatus("正在写入值：" + name);
        }

        private void SetStatus(string s) => StatusText.Text = s;

        protected override void OnClosed(EventArgs e)
        {
            _server.FileFrame -= OnFrame;
            base.OnClosed(e);
        }
    }
}
