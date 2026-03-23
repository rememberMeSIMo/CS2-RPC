using DiscordRPC;
using DiscordRPC.Logging;

namespace CS2RPC_WPF;

public class RpcEngine
{
    private readonly AppConfig        _cfg;
    private readonly GsiServer        _gsi;
    private readonly DiscordRpcClient _discord;
    private readonly CancellationTokenSource _cts = new();

    private DateTimeOffset? _matchStartTime;
    private bool            _inMatch  = false;
    private DateTime?       _diedAt   = null;
    private const double    DeadThresholdSeconds = 1.8;
    private string          _lastPhase = "";   // track phase for round-boundary detection
    private bool            _gsiReceived  = false; // true after first GSI payload
    private bool            _cs2WasInGame = false; // true if CS2 ever entered a match
    private DateTime?       _botSwapStart = null; // when sustained bot-swap started
    private const double    SustainedBotSwapSeconds = 2.5; // seconds before showing spectating

    // Own SteamID — learned from provider.steamid on first payload.
    private string _ownSteamId = "";

    // Cache last known state for instant config-change refresh
    private GsiPayload? _lastPayload;
    private bool        _lastConfirmedDead;

    // Dedup: only push to Discord when something visible changed
    private string _lastPresenceDetails = "";
    private string _lastPresenceState   = "";

    // Last known OWN player data — injected into blank inter-round payloads
    private GsiPlayer? _lastKnownPlayer;

    public event Action?                   OnRpcConnected;
    public event Action?                   OnRpcDisconnected;
    public event Action<GsiPayload, bool>? OnGsiUpdate;

    public RpcEngine(AppConfig cfg)
    {
        _cfg = cfg;

        _discord = new DiscordRpcClient(cfg.DiscordAppId)
        {
            Logger = new ConsoleLogger { Level = LogLevel.Warning, Coloured = false }
        };

        _discord.OnReady            += (_, e) => { AppLogger.Info($"Discord RPC connected as {e.User.Username}"); OnRpcConnected?.Invoke(); };
        _discord.OnError            += (_, e) => { AppLogger.Error($"Discord RPC error: {e.Message}"); OnRpcDisconnected?.Invoke(); };
        _discord.OnConnectionFailed += (_, e) => { AppLogger.Warn($"Discord connection failed (pipe {e.FailedPipe})"); OnRpcDisconnected?.Invoke(); };
        _discord.OnPresenceUpdate   += (_, e) => AppLogger.Rpc($"Presence updated — {e.Presence?.Details}  |  {e.Presence?.State}");

        _gsi = new GsiServer(cfg.GsiPort);
        _gsi.OnPayload += HandleGsiPayload;
    }

    public async Task StartAsync()
    {
        try
        {
            _gsi.Start();
            GsiInstaller.Install(_cfg);
            _discord.Initialize();
            AppLogger.Info("RPC engine started.");
            // Don't show presence until CS2 sends its first GSI payload
            // This prevents showing "Counter-Strike 2" when CS2 isn't open

            while (!_cts.Token.IsCancellationRequested)
                await Task.Delay(500, _cts.Token);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { AppLogger.Error($"RpcEngine fatal: {ex.Message}"); }
        finally
        {
            try { _discord.ClearPresence(); } catch { }
            try { _discord.Deinitialize(); } catch { }
        }
    }

    private bool _stopped = false;
    public void Stop()
    {
        if (_stopped) return;
        _stopped = true;
        try { _cts.Cancel(); }    catch { }
        try { _gsi.Dispose(); }   catch { }
        try { _discord.ClearPresence(); _discord.Deinitialize(); } catch { }
    }

    public void ForcePresenceRefresh()
    {
        _lastPresenceDetails = "";
        _lastPresenceState   = "";

        if (_lastPayload != null)
        {
            AppLogger.Info("Config changed — forcing presence refresh.");
            ApplyPayload(_lastPayload, _lastConfirmedDead);
        }
        else if (_gsiReceived)
        {
            // Only show idle if CS2 has already sent at least one GSI heartbeat
            SetIdlePresence();
        }
        // If _gsiReceived=false, CS2 isn't open — don't show any presence
    }

    private void HandleGsiPayload(GsiPayload payload)
    {
        try
        {
            var phase   = payload.Map?.Phase ?? "";
            var mapName = payload.Map?.Name  ?? "";
            int hp      = payload.Player?.State?.Health ?? -1;

            var providerSteamId = payload.Provider?.SteamId ?? "";
            var playerSteamId   = payload.Player?.SteamId   ?? "";

            // ── Step 1: Learn own SteamID before any bot-swap check ──
            if (string.IsNullOrEmpty(_ownSteamId) && !string.IsNullOrEmpty(providerSteamId))
            {
                _ownSteamId = providerSteamId;
                AppLogger.Info($"Own SteamID learned: {_ownSteamId}");
            }

            // First GSI payload received — CS2 is open, now safe to show idle presence
            if (!_gsiReceived)
            {
                _gsiReceived = true;
                SetIdlePresence();
            }

            // ── Step 2: Bot-swap detection ───────────────────────────
            // CS2 swaps us to a bot slot after death in Casual.
            // player.steamid != provider.steamid is the only reliable signal.
            bool isBotSwap = !string.IsNullOrEmpty(_ownSteamId)
                          && !string.IsNullOrEmpty(playerSteamId)
                          && playerSteamId != _ownSteamId;

            if (isBotSwap)
            {
                // Only track sustained bot-swap AFTER we have received at least one
                // real payload of our own — prevents false spectating on startup.
                if (_lastKnownPlayer != null)
                    _botSwapStart ??= DateTime.UtcNow;

                var botSwapDuration = _botSwapStart.HasValue
                    ? (DateTime.UtcNow - _botSwapStart.Value).TotalSeconds
                    : 0;

                // If sustained bot-swap AND last known hp > 0 (wasn't killed),
                // this is a voluntary team-switch or spectate — show spectating state
                int lastHp = _lastKnownPlayer?.State?.Health ?? 0;
                bool isVoluntarySpectate = botSwapDuration >= SustainedBotSwapSeconds && lastHp > 0;

                if (isVoluntarySpectate)
                {
                    // Build a synthetic spectating payload using the bot's map/round data
                    // but with team="Spectate" so the UI shows the spectating badge
                    if (payload.Player != null)
                        payload.Player.Team = "Spectate";
                    OnGsiUpdate?.Invoke(payload, false);
                    var presence = PresenceBuilder.Build(payload, _cfg, _matchStartTime, false);
                    var details = presence.Details ?? "";
                    var state   = presence.State   ?? "";
                    if (details != _lastPresenceDetails || state != _lastPresenceState)
                    {
                        _lastPresenceDetails = details;
                        _lastPresenceState   = state;
                        _discord.SetPresence(presence);
                    }
                }
                else
                {
                    AppLogger.Gsi($"Bot-swap detected — own={_ownSteamId} player={playerSteamId}, suppressing.");
                    OnGsiUpdate?.Invoke(payload, true); // UI stays in dead state
                }
                return;
            }

            // Own payload received — reset bot-swap timer
            _botSwapStart = null;

            // ── Step 3: Cache OWN player data (verified by SteamID) ──
            if (payload.Player != null
                && !string.IsNullOrEmpty(payload.Player.SteamId)
                && payload.Player.SteamId == _ownSteamId)
            {
                _lastKnownPlayer = payload.Player;
            }

            // ── Step 4: Inject cached player into blank inter-round payloads ──
            if ((payload.Player == null || string.IsNullOrEmpty(payload.Player.SteamId))
                && _lastKnownPlayer != null)
            {
                payload.Player = _lastKnownPlayer;
            }

            // ── Match state tracking ──────────────────────────────────
            bool nowInMatch = !string.IsNullOrEmpty(mapName)
                           && phase is "live" or "warmup" or "intermission" or "gameover";

            if (nowInMatch && !_inMatch)
            {
                _matchStartTime  = DateTimeOffset.UtcNow;
                _diedAt          = null;
                _lastKnownPlayer = null; // clear stale pre-startup cache
                AppLogger.Info($"Match started on {mapName}");
            }
            else if (!nowInMatch && _inMatch)
            {
                _matchStartTime  = null;
                _diedAt          = null;
                _lastKnownPlayer = null;
                AppLogger.Info("Match ended.");
            }
            _inMatch = nowInMatch;

            // ── Clear player cache on round boundary ──────────────────
            // In Casual, CS2 rotates teams each round. _lastKnownPlayer keeps
            // stale team info. Clear it when phase changes (freezetime→live etc.)
            // so blank inter-round payloads don't inject outdated team data.
            if (phase != _lastPhase)
            {
                if (!string.IsNullOrEmpty(_lastPhase)) // not first ever payload
                    _lastKnownPlayer = null;
                _lastPhase = phase;
            }

            // ── Dead detection ────────────────────────────────────────
            if (hp == 0) { _diedAt ??= DateTime.UtcNow; }
            else          { _diedAt = null; }

            // Show dead immediately at hp=0 — don't wait for debounce
            // (debounce still tracked for bot-swap timing window)
            bool confirmedDead = hp == 0 || (_diedAt.HasValue
                && (DateTime.UtcNow - _diedAt.Value).TotalSeconds >= DeadThresholdSeconds);

            _lastPayload       = payload;
            _lastConfirmedDead = confirmedDead;

            ApplyPayload(payload, confirmedDead);
        }
        catch (Exception ex)
        {
            AppLogger.Error($"GSI handler error: {ex.Message}");
        }
    }

    private void ApplyPayload(GsiPayload payload, bool confirmedDead)
    {
        OnGsiUpdate?.Invoke(payload, confirmedDead);
        var presence = PresenceBuilder.Build(payload, _cfg, _matchStartTime, confirmedDead);

        var details = presence.Details ?? "";
        var state   = presence.State   ?? "";
        if (details == _lastPresenceDetails && state == _lastPresenceState)
            return;

        _lastPresenceDetails = details;
        _lastPresenceState   = state;
        _discord.SetPresence(presence);
    }

    private void SetIdlePresence()
    {
        try
        {
            var p = PresenceBuilder.Build(
                new GsiPayload { Player = new GsiPlayer { Activity = "menu" } },
                _cfg, null, false);
            _discord.SetPresence(p);
        }
        catch { }
    }
}
