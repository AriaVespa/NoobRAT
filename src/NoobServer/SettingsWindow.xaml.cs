using System.Windows;
using System.Windows.Media;

namespace NoobRAT
{
    public partial class SettingsWindow : Window
    {
        public string Port { get; private set; }

        public SettingsWindow(string port)
        {
            InitializeComponent();
            PortBox.Text = port;
            Background = Brushes.White;
            Foreground = new SolidColorBrush(Color.FromRgb(0x1B, 0x24, 0x33));
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(PortBox.Text.Trim(), out int p) || p < 1 || p > 65535)
            {
                MessageBox.Show("端口号无效（1-65535）", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            Port = p.ToString();
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
