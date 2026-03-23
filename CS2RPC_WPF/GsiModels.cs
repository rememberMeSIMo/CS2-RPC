using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace CS2RPC_WPF;

// ── Top-level GSI payload ──────────────────────────────────
public class GsiPayload
{
    [JsonProperty("provider")]
    public GsiProvider? Provider { get; set; }

    [JsonProperty("map")]
    public GsiMap? Map { get; set; }

    [JsonProperty("round")]
    public GsiRound? Round { get; set; }

    [JsonProperty("player")]
    public GsiPlayer? Player { get; set; }

    [JsonProperty("allplayers")]
    public Dictionary<string, GsiPlayerFull>? AllPlayers { get; set; }

    [JsonProperty("previously")]
    public JObject? Previously { get; set; }
}

// ── Provider (game info) ───────────────────────────────────
public class GsiProvider
{
    [JsonProperty("name")]
    public string Name { get; set; } = "";

    [JsonProperty("appid")]
    public int AppId { get; set; }

    [JsonProperty("version")]
    public int Version { get; set; }

    [JsonProperty("steamid")]
    public string SteamId { get; set; } = "";

    [JsonProperty("timestamp")]
    public long Timestamp { get; set; }
}

// ── Map ────────────────────────────────────────────────────
public class GsiMap
{
    [JsonProperty("mode")]
    public string Mode { get; set; } = "";

    [JsonProperty("name")]
    public string Name { get; set; } = "";

    [JsonProperty("phase")]
    public string Phase { get; set; } = "";   // warmup | live | intermission | gameover

    [JsonProperty("round")]
    public int Round { get; set; }

    [JsonProperty("team_ct")]
    public GsiTeamScore? TeamCt { get; set; }

    [JsonProperty("team_t")]
    public GsiTeamScore? TeamT { get; set; }

    [JsonProperty("num_matches_to_win_series")]
    public int NumMatchesToWinSeries { get; set; }

    [JsonProperty("current_spectators")]
    public int CurrentSpectators { get; set; }

    [JsonProperty("souvenirs_total")]
    public int SouvenirsTotal { get; set; }
}

public class GsiTeamScore
{
    [JsonProperty("score")]
    public int Score { get; set; }

    [JsonProperty("consecutive_round_losses")]
    public int ConsecutiveRoundLosses { get; set; }

    [JsonProperty("timeouts_remaining")]
    public int TimeoutsRemaining { get; set; }

    [JsonProperty("matches_won_this_series")]
    public int MatchesWonThisSeries { get; set; }
}

// ── Round ──────────────────────────────────────────────────
public class GsiRound
{
    [JsonProperty("phase")]
    public string Phase { get; set; } = "";   // freezetime | live | over | bomb

    [JsonProperty("bomb")]
    public string Bomb { get; set; } = "";    // planted | exploded | defused

    [JsonProperty("win_team")]
    public string WinTeam { get; set; } = "";
}

// ── Player (the local/observed player) ────────────────────
public class GsiPlayer
{
    [JsonProperty("steamid")]
    public string SteamId { get; set; } = "";

    [JsonProperty("name")]
    public string Name { get; set; } = "";

    [JsonProperty("clan")]
    public string Clan { get; set; } = "";

    [JsonProperty("observer_slot")]
    public int ObserverSlot { get; set; }

    [JsonProperty("team")]
    public string Team { get; set; } = "";   // CT | T | Spectate

    [JsonProperty("activity")]
    public string Activity { get; set; } = "";   // playing | menu | textinput

    [JsonProperty("state")]
    public GsiPlayerState? State { get; set; }

    [JsonProperty("match_stats")]
    public GsiMatchStats? MatchStats { get; set; }

    [JsonProperty("weapons")]
    public Dictionary<string, GsiWeapon>? Weapons { get; set; }

    // Helper: active weapon name
    public string ActiveWeapon
    {
        get
        {
            if (Weapons == null) return "";
            var active = Weapons.Values.FirstOrDefault(w => w.State == "active");
            return active?.Name ?? "";
        }
    }
}

public class GsiPlayerState
{
    [JsonProperty("health")]
    public int Health { get; set; }

    [JsonProperty("armor")]
    public int Armor { get; set; }

    [JsonProperty("helmet")]
    public bool Helmet { get; set; }

    [JsonProperty("flashed")]
    public int Flashed { get; set; }

    [JsonProperty("smoked")]
    public int Smoked { get; set; }

    [JsonProperty("burning")]
    public int Burning { get; set; }

    [JsonProperty("money")]
    public int Money { get; set; }

    [JsonProperty("round_kills")]
    public int RoundKills { get; set; }

    [JsonProperty("round_killhs")]
    public int RoundKillHeadshots { get; set; }

    [JsonProperty("round_totaldmg")]
    public int RoundTotalDamage { get; set; }

    [JsonProperty("equip_value")]
    public int EquipValue { get; set; }

    [JsonProperty("defusekit")]
    public bool DefuseKit { get; set; }
}

public class GsiMatchStats
{
    [JsonProperty("kills")]
    public int Kills { get; set; }

    [JsonProperty("assists")]
    public int Assists { get; set; }

    [JsonProperty("deaths")]
    public int Deaths { get; set; }

    [JsonProperty("mvps")]
    public int Mvps { get; set; }

    [JsonProperty("score")]
    public int Score { get; set; }
}

// ── Full player (allplayers dict) ─────────────────────────
public class GsiPlayerFull : GsiPlayer
{
    [JsonProperty("forward")]
    public string Forward { get; set; } = "";
}

// ── Weapon ─────────────────────────────────────────────────
public class GsiWeapon
{
    [JsonProperty("name")]
    public string Name { get; set; } = "";

    [JsonProperty("paintkit")]
    public string PaintKit { get; set; } = "";

    [JsonProperty("type")]
    public string Type { get; set; } = "";

    [JsonProperty("ammo_clip")]
    public int AmmoClip { get; set; }

    [JsonProperty("ammo_clip_max")]
    public int AmmoClipMax { get; set; }

    [JsonProperty("ammo_reserve")]
    public int AmmoReserve { get; set; }

    [JsonProperty("state")]
    public string State { get; set; } = "";  // active | holstered
}
