using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NoobRAT
{
    public class GroupSelect : Window
    {
        public string SelectedGroup { get; private set; }

        private readonly ComboBox _combo;

        public static string Show(Window owner, IList<string> groups, string current)
        {
            var dlg = new GroupSelect(groups, current);
            dlg.Owner = owner;
            if (dlg.ShowDialog() == true) return dlg.SelectedGroup;
            return null;
        }

        private GroupSelect(IList<string> groups, string current)
        {
            Width = 380;
            Height = 230;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Title = "设置分组";
            FontFamily = new FontFamily("Microsoft YaHei UI");
            Foreground = new SolidColorBrush(Color.FromRgb(0x1B, 0x24, 0x33));

            var label = new TextBlock { Text = "选择目标分组：", Margin = new Thickness(0, 0, 0, 10), FontSize = 13 };
            _combo = new ComboBox
            {
                Margin = new Thickness(0, 0, 0, 0),
                Height = 36,
                FontSize = 14,
                Background = new SolidColorBrush(Color.FromRgb(0xF5, 0xF8, 0xFC)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE3, 0xE9, 0xF2)),
                BorderThickness = new Thickness(1)
            };
            foreach (var g in groups) _combo.Items.Add(g);
            if (!string.IsNullOrEmpty(current) && groups.Contains(current)) _combo.Text = current;
            else if (groups.Count > 0) _combo.Text = groups[0];

            var cancel = new Button { Content = "取消", Width = 88, Height = 36, Margin = new Thickness(10, 0, 0, 0) };
            cancel.Click += (s, e) => { DialogResult = false; };
            var ok = new Button
            {
                Content = "确定", Width = 88, Height = 36, Margin = new Thickness(10, 0, 0, 0),
                Background = new SolidColorBrush(Color.FromRgb(0x2F, 0x6B, 0xFF)),
                Foreground = Brushes.White, BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand
            };
            ok.Click += (s, e) => { SelectedGroup = _combo.Text.Trim(); DialogResult = true; };

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 22, 0, 0)
            };
            buttons.Children.Add(cancel);
            buttons.Children.Add(ok);

            var panel = new StackPanel { Margin = new Thickness(24) };
            panel.Children.Add(label);
            panel.Children.Add(_combo);
            panel.Children.Add(buttons);
            Content = panel;
        }
    }
}
