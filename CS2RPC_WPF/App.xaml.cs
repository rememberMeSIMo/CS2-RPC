using System.Windows;
using Microsoft.Win32;
using WpfApp = System.Windows.Application;

namespace CS2RPC_WPF;

public partial class App : WpfApp
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, ex) =>
        {
            AppLogger.Error($"Unhandled UI exception: {ex.Exception.Message}");
            ex.Handled = true;
        };

        AppDomain.CurrentDomain.UnhandledException += (_, ex) =>
        {
            AppLogger.Error($"Fatal: {ex.ExceptionObject}");
        };
    }

    /// <summary>
    /// Adds or removes the app from the Windows startup registry key.
    /// </summary>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public static void SetStartWithWindows(bool enable)
    {
        const string keyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        const string appName = "CS2RPC";

        using var key = Registry.CurrentUser.OpenSubKey(keyPath, writable: true);
        if (key == null) return;

        if (enable)
        {
            var exe = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? "";
            key.SetValue(appName, $"\"{exe}\"");
            AppLogger.Info("Added to Windows startup.");
        }
        else
        {
            key.DeleteValue(appName, throwOnMissingValue: false);
            AppLogger.Info("Removed from Windows startup.");
        }
    }

    /// <summary>
    /// Checks if the app is currently registered to start with Windows.
    /// </summary>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public static bool IsStartWithWindowsEnabled()
    {
        const string keyPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        const string appName = "CS2RPC";

        using var key = Registry.CurrentUser.OpenSubKey(keyPath);
        return key?.GetValue(appName) != null;
    }
}
