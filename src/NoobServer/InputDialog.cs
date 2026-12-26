using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace NoobRAT
{
    public partial class InputDialog : Window
    {
        public string Value { get; private set; }

        private readonly TextBox _box;
        private readonly TextBlock _label;

        public static string Show(Window owner, string title, string label, string defaultValue = "")
        {
            var dlg = new InputDialog();
            dlg.Title = title;
            dlg._label.Text = label;
            dlg._box.Text = defaultValue;
            dlg.Owner = owner;
            if (dlg.ShowDialog() == true) return dlg.Value;
            return null;
        }

        public InputDialog()
        {
            Width = 380;
            Height = 250;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            FontFamily = new FontFamily("Microsoft YaHei UI");
            Foreground = new SolidColorBrush(Color.FromRgb(0x1B, 0x24, 0x33));

            _label = new TextBlock { Margin = new Thickness(0, 0, 0, 10) };
            _box = new TextBox
            {
                Background = new SolidColorBrush(Color.FromRgb(0xF5, 0xF8, 0xFC)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(0xE3, 0xE9, 0xF2)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 8, 12, 8),
                FontSize = 14
            };

            var cancel = new Button { Content = "取消", Width = 84, Height = 34, Margin = new Thickness(10, 0, 0, 0) };
            cancel.Click += (s, e) => { DialogResult = false; };

            var ok = new Button
            {
                Content = "确定", Width = 84, Height = 34, Margin = new Thickness(10, 0, 0, 0),
                Background = new SolidColorBrush(Color.FromRgb(0x2F, 0x6B, 0xFF)),
                Foreground = Brushes.White, BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand
            };
            ok.Click += (s, e) => { Value = _box.Text; DialogResult = true; };

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 20, 0, 0)
            };
            buttons.Children.Add(cancel);
            buttons.Children.Add(ok);

            var panel = new StackPanel { Margin = new Thickness(22) };
            panel.Children.Add(_label);
            panel.Children.Add(_box);
            panel.Children.Add(buttons);
            Content = panel;
        }
    }
}
