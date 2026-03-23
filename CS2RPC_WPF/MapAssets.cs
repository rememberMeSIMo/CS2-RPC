namespace CS2RPC_WPF;

/// <summary>
/// Maps CS2 internal map names to:
///   - A Discord "small image" key  (map thumbnail — upload to your Discord app)
///   - A human-readable display name
///   - A game mode label
///
/// Discord image key naming convention used here:
///   map_{mapname}   e.g. map_de_dust2, map_de_mirage
///
/// Upload these PNG/JPG thumbnails in your Discord Developer Portal →
///   Applications → {your app} → Rich Presence → Art Assets
/// </summary>
public static class MapAssets
{
    private static readonly Dictionary<string, MapInfo> KnownMaps = new(StringComparer.OrdinalIgnoreCase)
    {
        // ── Active Duty ───────────────────────────────────────────
        ["de_dust2"]     = new("map_de_dust2",     "Dust II",          "Competitive"),
        ["de_mirage"]    = new("map_de_mirage",    "Mirage",           "Competitive"),
        ["de_inferno"]   = new("map_de_inferno",   "Inferno",          "Competitive"),
        ["de_nuke"]      = new("map_de_nuke",      "Nuke",             "Competitive"),
        ["de_overpass"]  = new("map_de_overpass",  "Overpass",         "Competitive"),
        ["de_vertigo"]   = new("map_de_vertigo",   "Vertigo",          "Competitive"),
        ["de_ancient"]   = new("map_de_ancient",   "Ancient",          "Competitive"),
        ["de_anubis"]    = new("map_de_anubis",    "Anubis",           "Competitive"),
        ["de_train"]     = new("map_de_train",     "Train",            "Competitive"),

        // ── Reserve Pool ─────────────────────────────────────────
        ["de_cache"]     = new("map_de_cache",     "Cache",            "Competitive"),
        ["de_cobblestone"]= new("map_de_cobblestone","Cobblestone",    "Competitive"),
        ["de_tuscan"]    = new("map_de_tuscan",    "Tuscan",           "Competitive"),
        ["de_assembly"]  = new("map_de_assembly",  "Assembly",         "Competitive"),
        ["de_basalt"]    = new("map_de_basalt",    "Basalt",           "Competitive"),
        ["de_edin"]      = new("map_de_edin",      "Edin",             "Competitive"),
        ["de_season"]    = new("map_de_season",    "Season",           "Competitive"),
        ["de_thera"]     = new("map_de_thera",     "Thera",            "Competitive"),

        // ── Wingman (2v2) ─────────────────────────────────────────
        ["de_shortnuke"] = new("map_de_shortnuke", "Short Nuke",       "Wingman"),
        ["de_shortdust"] = new("map_de_shortdust", "Short Dust",       "Wingman"),
        ["de_lake"]      = new("map_de_lake",      "Lake",             "Wingman"),
        ["de_boyard"]    = new("map_de_boyard",    "Fort Boyard",      "Wingman"),
        ["de_chalice"]   = new("map_de_chalice",   "Chalice",          "Wingman"),
        ["de_dogtown"]   = new("map_de_dogtown",   "Dogtown",          "Wingman"),

        // ── Wingman (2v2) — additional maps ──────────────────────
        ["de_poseidon"]  = new("map_de_poseidon",  "Poseidon",         "Wingman"),
        ["de_sanctum"]   = new("map_de_sanctum",   "Sanctum",          "Wingman"),

        // ── Arms Race ─────────────────────────────────────────────
        ["ar_baggage"]   = new("map_ar_baggage",   "Baggage",          "Arms Race"),
        ["ar_shoots"]    = new("map_ar_shoots",    "Shoots (Day)",     "Arms Race"),
        ["ar_shoots_night"] = new("map_ar_shoots_night","Shoots (Night)","Arms Race"),
        ["ar_pool_day"]  = new("map_ar_pool_day",  "Pool Day",         "Arms Race"),
        ["ar_dizzy"]     = new("map_ar_dizzy",     "Dizzy",            "Arms Race"),
        ["ar_monastery"] = new("map_ar_monastery", "Monastery",        "Arms Race"),

        // ── Retakes ───────────────────────────────────────────────
        ["de_inferno_retake"] = new("map_de_inferno", "Inferno",       "Retakes"),
        ["de_mirage_retake"]  = new("map_de_mirage",  "Mirage",        "Retakes"),
        ["de_dust2_retake"]   = new("map_de_dust2",   "Dust II",       "Retakes"),

        // ── Casual / Deathmatch ───────────────────────────────────
        ["cs_italy"]     = new("map_cs_italy",     "Italy",            "Casual"),
        ["de_warden"]    = new("map_de_warden",    "Warden",           "Casual"),
        ["de_palais"]    = new("map_de_palais",    "Palais",           "Casual"),
        ["de_mills"]     = new("map_de_mills",     "Mills",            "Casual"),
        ["de_whistle"]   = new("map_de_whistle",   "Whistle",          "Casual"),
        ["de_prime"]     = new("map_de_prime",     "Prime",            "Casual"),
        ["de_stronghold"] = new("map_de_stronghold", "Stronghold",       "Casual"),
        ["cs_alpine"]    = new("map_cs_alpine",    "Alpine",           "Casual"),
        ["cs_office"]    = new("map_cs_office",    "Office",           "Casual"),
        ["de_aztec"]     = new("map_de_aztec",     "Aztec",            "Casual"),

        // ── Danger Zone ───────────────────────────────────────────
        ["dz_frostbite"] = new("map_dz_frostbite", "Frostbite",        "Danger Zone"),
        ["dz_blacksite"] = new("map_dz_blacksite", "Blacksite",        "Danger Zone"),
        ["dz_sirocco"]   = new("map_dz_sirocco",   "Sirocco",          "Danger Zone"),

        // ── Workshop / Community ──────────────────────────────────
        ["aim_map"]      = new("map_aim",          "Aim Map",          "Workshop"),
        ["awp_lego2"]    = new("map_workshop",     "AWP Lego 2",       "Workshop"),
        ["surf_mesa"]    = new("map_workshop",     "Surf Mesa",        "Surf"),
        ["kz_"]          = new("map_workshop",     "KZ Map",           "KZ"),

        // ── Lobby / Menu  (fallback shown when phase = warmup early) ──
        [""]             = new("map_menu",         "Main Menu",        ""),
    };

    public static MapInfo Get(string? internalName)
    {
        if (string.IsNullOrEmpty(internalName))
            return KnownMaps[""];

        // Strip leading path artefacts (e.g. "workshop/12345/de_dust2")
        var clean = internalName.Contains('/')
            ? internalName.Split('/').Last()
            : internalName;

        if (KnownMaps.TryGetValue(clean, out var info))
            return info;

        // Partial match for kz_ surf_ etc.
        foreach (var kv in KnownMaps)
        {
            if (!string.IsNullOrEmpty(kv.Key) && clean.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase))
                return kv.Value with { DisplayName = clean };
        }

        // Unknown map — use generic asset
        return new MapInfo("map_unknown", clean, "Custom");
    }

    /// <summary>
    /// Returns a friendly "Mode  •  Map" string for RPC details line.
    /// </summary>
    public static string FormatDetails(GsiMap? map)
    {
        if (map == null) return "In Game";
        var info = Get(map.Name);
        var mode = ModeDisplayName(map.Mode);
        return string.IsNullOrEmpty(mode)
            ? info.DisplayName
            : $"{mode}  •  {info.DisplayName}";
    }

    private static string ModeDisplayName(string? mode) => mode?.ToLowerInvariant() switch
    {
        "competitive"   => "Competitive",
        "wingman"       => "Wingman",
        "casual"        => "Casual",
        "deathmatch"    => "Deathmatch",
        "dangerzone"    => "Danger Zone",
        "gungameprogressive" => "Arms Race",
        "armsrace"      => "Arms Race",
        "retakes"       => "Retakes",
        "training"      => "Training",
        "cooperative"   => "Co-op",
        "scrimcomp2v2"  => "Wingman",
        "scrimcomp5v5"  => "Competitive",
        _               => mode ?? ""
    };
}

public record MapInfo(string ImageKey, string DisplayName, string Mode);
