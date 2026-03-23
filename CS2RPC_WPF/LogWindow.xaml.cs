using System.Text;
using System.Windows;
using System.Windows.Input;

namespace CS2RPC_WPF;

public partial class LogWindow : Window
{
    private int _count = 0;
    private readonly StringBuilder _sb = new();

    public LogWindow() => InitializeComponent();

    public void AppendLog(string line, AppLogger.LogLevel level)
    {
        if (!Dispatcher.CheckAccess()) { Dispatcher.Invoke(() => AppendLog(line, level)); return; }

        _count++;
        var prefix = level switch
        {
            AppLogger.LogLevel.Error => "[ERR ] ",
            AppLogger.LogLevel.Warn  => "[WARN] ",
            AppLogger.LogLevel.Rpc   => "[RPC ] ",
            AppLogger.LogLevel.Gsi   => "[GSI ] ",
            _                        => "[INFO] "
        };

        _sb.AppendLine($"{prefix}{line}");
        var lines = _sb.ToString().Split('\n');
        if (lines.Length > 200) { _sb.Clear(); _sb.AppendJoin('\n', lines[^200..]); }

        TxtLog.Text   = _sb.ToString();
        TxtCount.Text = $"{_count} entries";
        Scroll.ScrollToBottom();
    }

    private void BtnClear_Click(object sender, RoutedEventArgs e)
    {
        _sb.Clear();
        TxtLog.Text   = "";
        _count        = 0;
        TxtCount.Text = "0 entries";
    }

    private void BtnCopy_Click(object sender, RoutedEventArgs e)
    {
        if (_sb.Length == 0) return;
        System.Windows.Clipboard.SetText(_sb.ToString());

        // Brief visual feedback
        BtnCopy.Content = "Copied!";
        var timer = new System.Windows.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1200)
        };
        timer.Tick += (_, _) => { BtnCopy.Content = "Copy"; timer.Stop(); };
        timer.Start();
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e) => Hide();
}
