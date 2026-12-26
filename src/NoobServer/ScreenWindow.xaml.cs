using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using NoobRAT.Net;

namespace NoobRAT
{
    public partial class ScreenWindow : Window
    {
        private readonly ServerCore _server;
        private readonly OnlineClient _client;
        private readonly DispatcherTimer _pullTimer;
        private readonly bool _desktopMode;
        private int _screenIndex;

        public ScreenWindow(ServerCore server, OnlineClient client, bool desktopMode = false)
        {
            InitializeComponent();
            SourceInitialized += (s, e) => GlassHelper.SetDarkMode(this, false);
            _server = server;
            _client = client;
            _desktopMode = desktopMode;
            Title = (_desktopMode ? $"远程桌面 - {client.Host} ({client.Ip})" : $"远程屏幕 - {client.Host} ({client.Ip})");

            _server.FileFrame += OnFileFrame;

            _pullTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            _pullTimer.Tick += (s, e) => _server.Send(_client.Id, CmdPrefix + _screenIndex);
            _pullTimer.Start();

            _server.Send(_client.Id, "SCREENS");
        }

        private string CmdPrefix => _desktopMode ? "DESKTOP|" : "SCREEN|";

        private void OnFileFrame(long id, string header, byte[] payload)
        {
            if (id != _client.Id) return;
            Dispatcher.Invoke(() =>
            {
                if (header.StartsWith("SCREENS|")) ParseMonitors(header.Substring("SCREENS|".Length));
            });
        }

        private void ParseMonitors(string data)
        {
            var entries = data.Split('|');
            MonitorBox.Items.Clear();
            for (int i = 0; i + 4 < entries.Length; i += 5)
            {
                string name = entries[i];
                string w = entries[i + 3];
                string h = entries[i + 4];
                MonitorBox.Items.Add($"显示器 {i / 5 + 1}  {w}×{h}");
            }
            if (MonitorBox.Items.Count > 0) MonitorBox.SelectedIndex = 0;
        }

        private void MonitorBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (MonitorBox.SelectedIndex < 0) return;
            _screenIndex = MonitorBox.SelectedIndex;
            _server.Send(_client.Id, CmdPrefix + _screenIndex);
        }

        private void FpsSlider_ValueChanged(object sender, System.Windows.RoutedPropertyChangedEventArgs<double> e)
        {
            if (_pullTimer == null) return;
            int fps = (int)FpsSlider.Value;
            FpsText.Text = fps + " 帧";
            _pullTimer.Interval = TimeSpan.FromMilliseconds(1000.0 / fps);
        }

        public void PushFrame(byte[] jpeg)
        {
            try
            {
                using (var ms = new System.IO.MemoryStream(jpeg))
                {
                    var frame = BitmapFrame.Create(ms, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    ScreenImage.Source = frame;
                }
                Placeholder.Visibility = Visibility.Collapsed;
            }
            catch { }
        }

        protected override void OnClosed(EventArgs e)
        {
            _server.FileFrame -= OnFileFrame;
            _pullTimer.Stop();
            base.OnClosed(e);
        }
    }
}
