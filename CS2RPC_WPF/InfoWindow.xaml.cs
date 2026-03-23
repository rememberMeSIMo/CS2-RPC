using System.Diagnostics;
using System.Windows;
using System.Windows.Input;

namespace CS2RPC_WPF;

public partial class InfoWindow : Window
{
    public InfoWindow() => InitializeComponent();

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();

    private void BtnGitHub_Click(object sender, RoutedEventArgs e)
        => Process.Start(new ProcessStartInfo("https://github.com/rememberMeSIMo") { UseShellExecute = true });

    private void BtnSteamProfile_Click(object sender, RoutedEventArgs e)
        => Process.Start(new ProcessStartInfo("https://steamcommunity.com/id/rememberMeSIMo/") { UseShellExecute = true });
}
