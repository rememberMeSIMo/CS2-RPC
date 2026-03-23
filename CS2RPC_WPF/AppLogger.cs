namespace CS2RPC_WPF;

public static class AppLogger
{
    public static event Action<string, LogLevel>? OnLog;

    public enum LogLevel { Info, Warn, Error, Rpc, Gsi }

    public static void Info(string msg)  => Fire(msg, LogLevel.Info);
    public static void Warn(string msg)  => Fire(msg, LogLevel.Warn);
    public static void Error(string msg) => Fire(msg, LogLevel.Error);
    public static void Rpc(string msg)   => Fire(msg, LogLevel.Rpc);
    public static void Gsi(string msg)   => Fire(msg, LogLevel.Gsi);

    private static void Fire(string msg, LogLevel level)
    {
        var line = $"{DateTime.Now:HH:mm:ss}  {msg}";
        Console.WriteLine($"[{level,-4}] {line}");
        OnLog?.Invoke(line, level);
    }
}
