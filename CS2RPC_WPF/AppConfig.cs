using System.IO;
using Newtonsoft.Json;

namespace CS2RPC_WPF;

public class AppConfig
{
    // ── Core ────────────────────────────────────────────────
    [JsonProperty("discord_app_id")]
    public string DiscordAppId { get; set; } = "1484846702560284822";

    [JsonProperty("gsi_port")]
    public int GsiPort { get; set; } = 3000;

    [JsonProperty("setup_done")]
    public bool SetupDone { get; set; } = false;

    // ── Steam profile ───────────────────────────────────────
    [JsonProperty("steam_profile_url")]
    public string SteamProfileUrl { get; set; } = "";

    [JsonProperty("steam_button_label")]
    public string SteamButtonLabel { get; set; } = "";   // empty = use "Steam Profile"

    [JsonProperty("show_steam_button")]
    public bool ShowSteamButton { get; set; } = true;

    // ── Stats visibility ────────────────────────────────────
    [JsonProperty("show_kills")]
    public bool ShowKills { get; set; } = true;

    [JsonProperty("show_deaths")]
    public bool ShowDeaths { get; set; } = true;

    [JsonProperty("show_assists")]
    public bool ShowAssists { get; set; } = true;

    [JsonProperty("show_health")]
    public bool ShowHealth { get; set; } = true;

    [JsonProperty("show_armor")]
    public bool ShowArmor { get; set; } = true;

    [JsonProperty("show_money")]
    public bool ShowMoney { get; set; } = false;

    [JsonProperty("show_map")]
    public bool ShowMap { get; set; } = true;

    [JsonProperty("show_score")]
    public bool ShowScore { get; set; } = true;

    [JsonProperty("show_round")]
    public bool ShowRound { get; set; } = true;

    // ── Idle / watching state ───────────────────────────────
    [JsonProperty("idle_message")]
    public string IdleMessage { get; set; } = "Counter-Strike 2";

    [JsonProperty("watching_message")]
    public string WatchingMessage { get; set; } = "Spectating";

    // ── Display tweaks ──────────────────────────────────────
    [JsonProperty("use_kd_ratio")]
    public bool UseKdRatio { get; set; } = true;

    [JsonProperty("show_mvp_stars")]
    public bool ShowMvpStars { get; set; } = true;

    // ── Startup behaviour ──────────────────────────────────
    [JsonProperty("start_minimized")]
    public bool StartMinimized { get; set; } = false;

    [JsonProperty("start_with_windows")]
    public bool StartWithWindows { get; set; } = false;

    // ── Dead / spectator behaviour ─────────────────────────
    [JsonProperty("show_stats_when_dead")]
    public bool ShowStatsWhenDead { get; set; } = true;   // keep K/D/A visible after death

    // ── Internal ────────────────────────────────────────────
    private static readonly string ConfigPath =
        Path.Combine(AppContext.BaseDirectory, "config.json");

    public static AppConfig LoadOrCreate()
    {
        if (File.Exists(ConfigPath))
        {
            try
            {
                var json = File.ReadAllText(ConfigPath);
                var cfg  = JsonConvert.DeserializeObject<AppConfig>(json);
                if (cfg != null)
                {
                    AppLogger.Info($"Config loaded from {ConfigPath}");
                    return cfg;
                }
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"Could not parse config: {ex.Message} — using defaults.");
            }
        }

        var fresh = new AppConfig();
        fresh.Save();
        AppLogger.Info("Created default config.json");
        return fresh;
    }

    public void Save()
    {
        var json = JsonConvert.SerializeObject(this, Formatting.Indented);
        File.WriteAllText(ConfigPath, json);
        AppLogger.Info("Config saved.");
    }
}
