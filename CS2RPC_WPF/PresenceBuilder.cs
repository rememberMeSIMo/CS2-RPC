using DiscordRPC;
using RpcButton = DiscordRPC.Button;

namespace CS2RPC_WPF;

public static class PresenceBuilder
{
    public static RichPresence Build(GsiPayload payload, AppConfig cfg,
                                     DateTimeOffset? matchStart, bool confirmedDead)
    {
        var player = payload.Player;
        var map    = payload.Map;
        var round  = payload.Round;
        var state  = player?.State;
        var stats  = player?.MatchStats;

        bool hasMap     = map != null && !string.IsNullOrEmpty(map.Name);
        bool mapIsLive  = map?.Phase is "live" or "warmup" or "intermission" or "gameover";
        var rawActivity = player?.Activity?.ToLowerInvariant() ?? "";
        var team        = player?.Team?.ToUpperInvariant() ?? "";

        // Spectating: only when CS2 explicitly sets team="spectate"
        // (Casual bot-swap keeps team as CT/T — not spectating)
        bool isSpectating = hasMap && mapIsLive && team == "SPECTATE";

        string activity;
        if (rawActivity == "playing" || (hasMap && mapIsLive)) activity = "playing";
        else if (rawActivity == "textinput")                    activity = "textinput";
        else                                                    activity = "menu";

        // ── Large image ──────────────────────────────────────────
        string largeImage = "cs2_logo";
        string largeText  = "Counter-Strike 2";

        if (activity == "playing" && map != null)
        {
            var mapInfo = MapAssets.Get(map.Name);
            if (cfg.ShowMap) largeImage = mapInfo.ImageKey;

            var mode = map.Mode?.ToLowerInvariant() switch
            {
                "competitive"        => "Competitive",
                "casual"             => "Casual",
                "wingman"            => "Wingman",
                "deathmatch"         => "Deathmatch",
                "gungameprogressive" => "Arms Race",
                "armsrace"           => "Arms Race",
                "retakes"            => "Retakes",
                "scrimcomp2v2"       => "Wingman",
                "scrimcomp5v5"       => "Competitive",
                _                    => map.Mode ?? ""
            };
            largeText = string.IsNullOrEmpty(mode) ? mapInfo.DisplayName : $"{mode}  •  {mapInfo.DisplayName}";
        }

        // ── Small image ──────────────────────────────────────────
        // IMPORTANT: key names must match exactly what's uploaded in Discord Developer Portal
        // Current portal keys: cs2_logo, team_ct, team_t, spectating, map_*, map_unknown
        string? smallImage = null, smallText = null;
        if (activity == "playing")
        {
            if (isSpectating)
            {
                smallImage = "spectating";       // matches portal key "spectating"
                smallText  = "Spectating";
            }
            else if (confirmedDead)
            {
                smallImage = "spectating";       // reuse same icon for dead (upload "icon_dead" separately if wanted)
                smallText  = "Dead";
            }
            else
            {
                smallImage = team switch { "CT" => "team_ct", "T" => "team_t", _ => null };
                smallText  = team switch { "CT" => "Counter-Terrorist", "T" => "Terrorist", _ => null };
            }
        }

        // ── Lobby / queue detection ──────────────────────────────
        var mapMode = map?.Mode?.ToLowerInvariant() ?? "";
        bool inLobby = activity == "menu" && !string.IsNullOrEmpty(mapMode);

        int partySize = inLobby && payload.AllPlayers != null ? payload.AllPlayers.Count : 0;
        int maxSize   = mapMode switch
        {
            "competitive" or "scrimcomp5v5" => 5,
            "wingman"     or "scrimcomp2v2" => 2,
            "casual"                        => 10,
            "deathmatch"                    => 10,
            "retakes"                       => 10,
            "gungameprogressive" or "armsrace" => 10,
            _                               => 0
        };
        string lobbyModeLabel = mapMode switch
        {
            "competitive"        => "Competitive",
            "wingman"            => "Wingman",
            "casual"             => "Casual",
            "deathmatch"         => "Deathmatch",
            "dangerzone"         => "Danger Zone",
            "gungameprogressive" => "Arms Race",
            "armsrace"           => "Arms Race",
            "retakes"            => "Retakes",
            "scrimcomp2v2"       => "Wingman",
            "scrimcomp5v5"       => "Competitive",
            _                    => ""
        };

        // ── Details line ─────────────────────────────────────────
        string details;
        if (inLobby)
            details = string.IsNullOrEmpty(lobbyModeLabel) ? "In Lobby" : $"Searching  •  {lobbyModeLabel}";
        else if (activity == "menu")
            details = "Counter-Strike 2";
        else if (activity == "playing")
        {
            if (isSpectating) details = cfg.WatchingMessage;
            else
            {
                details = MapAssets.FormatDetails(map);
                if      (map?.Phase == "warmup")   details = "Warmup  •  "    + details;
                else if (map?.Phase == "gameover") details = "Game Over  •  " + details;
            }
        }
        else details = cfg.WatchingMessage;

        // ── State line ───────────────────────────────────────────
        var statParts = new List<string>();

        if (inLobby)
        {
            // Show party slot info — CS2 doesn't send allplayers pre-match so always ?/N
            if (partySize > 1 && maxSize > 0)
                statParts.Add($"🎮 {partySize} / {maxSize}");
            else if (partySize > 1)
                statParts.Add($"🎮 {partySize} in lobby");
            else if (maxSize > 0)
                statParts.Add($"🎮 ? / {maxSize}");
            else
                statParts.Add("🎮 Searching...");
        }
        else if (activity == "playing")
        {
            // Score + Round — always show regardless of dead/spectating
            var gameMode = map?.Mode?.ToLowerInvariant() ?? "";
            bool isArmsRace = gameMode is "gungameprogressive" or "armsrace";

            if (cfg.ShowScore && !isArmsRace && map?.TeamCt != null && map.TeamT != null)
                statParts.Add($"🏆 CT {map.TeamCt.Score}  :  {map.TeamT.Score} T");
            if (cfg.ShowRound && map != null && map.Round >= 0 && !isArmsRace)
                statParts.Add($"Round {map.Round + 1}");

            if (isSpectating)
            {
                statParts.Add("👁 Spectating");
            }
            else
            {
                // HP
                if (cfg.ShowHealth && state != null)
                {
                    bool visuallyDead = confirmedDead || state.Health <= 0;
                    statParts.Add(visuallyDead ? "☠ Dead" : $"❤ {state.Health}");
                }

                // K/D/A — alive always, dead only if ShowStatsWhenDead
                bool showStats = !confirmedDead || cfg.ShowStatsWhenDead;
                if (showStats && cfg.ShowKills && stats != null)
                {
                    if (cfg.UseKdRatio && stats.Kills > 0)
                    {
                        var kd = stats.Deaths > 0 ? stats.Kills / (double)stats.Deaths : (double)stats.Kills;
                        statParts.Add($"K/D {kd:F2}");
                    }
                    else statParts.Add($"K {stats.Kills}  D {stats.Deaths}");

                    if (cfg.ShowAssists && stats.Assists > 0) statParts.Add($"A {stats.Assists}");
                }
                if (showStats && cfg.ShowMvpStars && stats?.Mvps > 0) statParts.Add($"★ {stats.Mvps}");

                if      (round?.Bomb == "planted")  statParts.Add("💣 Planted");
                else if (round?.Bomb == "defused")  statParts.Add("✅ Defused");
                else if (round?.Bomb == "exploded") statParts.Add("💥 Exploded");
            }
        }
        else if (activity == "menu")
        {
            statParts.Add("Not in a match");
        }

        var stateStr = statParts.Count > 0 ? string.Join("  |  ", statParts) : "Loading...";

        // ── Timestamps ───────────────────────────────────────────
        Timestamps? timestamps = null;
        if (activity == "playing" && matchStart.HasValue)
            timestamps = new Timestamps(matchStart.Value.UtcDateTime);

        // ── Buttons ──────────────────────────────────────────────
        var buttonList = new List<RpcButton>();
        if (cfg.ShowSteamButton && !string.IsNullOrWhiteSpace(cfg.SteamProfileUrl))
        {
            var label = !string.IsNullOrWhiteSpace(cfg.SteamButtonLabel)
                ? cfg.SteamButtonLabel.Trim() : "Steam Profile";
            if (label.Length > 32) label = label[..32];
            buttonList.Add(new RpcButton { Label = label, Url = cfg.SteamProfileUrl.Trim() });
        }
        buttonList.Add(new RpcButton { Label = "Get CS2", Url = "https://store.steampowered.com/app/730/CounterStrike_2/" });

        return new RichPresence
        {
            Details    = Truncate(details, 128),
            State      = Truncate(stateStr, 128),
            Timestamps = timestamps,
            Buttons    = [.. buttonList],
            Assets = new Assets
            {
                LargeImageKey  = largeImage,
                LargeImageText = Truncate(largeText, 128),
                SmallImageKey  = smallImage,
                SmallImageText = smallText != null ? Truncate(smallText, 128) : null,
            },
        };
    }

    private static string Truncate(string s, int max) =>
        s.Length <= max ? s : s[..(max - 1)] + "…";
}
