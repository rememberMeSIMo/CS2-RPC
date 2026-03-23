using System.IO;
namespace CS2RPC_WPF;

public static class GsiInstaller
{
    private const string FileName = "gamestate_integration_cs2rpc.cfg";
    private const string AuthToken = "46e55bee36e40663c735590d69f06ffb";

    private static readonly string[] CandidatePaths =
    [
        @"C:\Program Files (x86)\Steam\steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg",
        @"C:\Program Files\Steam\steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg",
        @"D:\Steam\steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg",
        @"D:\SteamLibrary\steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg",
        @"E:\Steam\steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg",
        @"E:\SteamLibrary\steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg",
        @"F:\Steam\steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg",
        @"F:\SteamLibrary\steamapps\common\Counter-Strike Global Offensive\game\csgo\cfg",
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".local/share/Steam/steamapps/common/Counter-Strike Global Offensive/game/csgo/cfg"),
    ];

    public static void Install(AppConfig cfg)
    {
        string? found = null;
        foreach (var candidate in CandidatePaths)
        {
            if (Directory.Exists(candidate))
            {
                found = candidate;
                break;
            }
        }

        if (found == null)
        {
            AppLogger.Warn("Could not auto-detect CS2 cfg folder.");
            var localPath = Path.Combine(AppContext.BaseDirectory, FileName);
            WriteGsiConfig(localPath, cfg.GsiPort);
            AppLogger.Warn($"GSI cfg saved to: {localPath}");
            AppLogger.Warn($"Copy it to: <SteamLibrary>\\steamapps\\common\\Counter-Strike Global Offensive\\game\\csgo\\cfg\\");
            return;
        }

        var destPath = Path.Combine(found, FileName);
        WriteGsiConfig(destPath, cfg.GsiPort);
        AppLogger.Info($"GSI config written to: {destPath}");
    }

    private static void WriteGsiConfig(string path, int port)
    {
        // Matches the exact format CS2 expects
        var content = string.Join("\n", new[]
        {
            "\"CS2RPC\"",
            "{",
            "    \"uri\"       \"http://127.0.0.1:" + port + "\"",
            "    \"timeout\"   \"5.0\"",
            "    \"buffer\"    \"0.1\"",
            "    \"throttle\"  \"0.5\"",
            "    \"heartbeat\" \"30.0\"",
            "    \"auth\"",
            "    {",
            "        \"token\" \"" + AuthToken + "\"",
            "    }",
            "    \"data\"",
            "    {",
            "        \"provider\"            \"1\"",
            "        \"map\"                 \"1\"",
            "        \"round\"               \"1\"",
            "        \"player_id\"           \"1\"",
            "        \"player_state\"        \"1\"",
            "        \"player_weapons\"      \"1\"",
            "        \"player_match_stats\"  \"1\"",
            "        \"phase_countdowns\"    \"1\"",
            "        \"bomb\"                \"1\"",
            "    }",
            "}"
        });

        try
        {
            File.WriteAllText(path, content);
            AppLogger.Info($"GSI cfg written: {path}");
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Could not write GSI config: {ex.Message}");
        }
    }
}
