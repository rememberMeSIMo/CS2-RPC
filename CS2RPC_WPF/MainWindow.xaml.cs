using System.Windows;
using System.Windows.Input;
using System.IO;
using WpfColor   = System.Windows.Media.Color;
using WpfBrush   = System.Windows.Media.SolidColorBrush;
using WpfAnim    = System.Windows.Media.Animation.DoubleAnimation;

namespace CS2RPC_WPF;

public partial class MainWindow : Window
{
    private RpcEngine?   _engine;
    private readonly AppConfig _cfg = AppConfig.LoadOrCreate();
    private System.Windows.Forms.NotifyIcon? _tray;
    private LogWindow?   _logWindow;
    private double _hpBarMaxWidth = 1;
    private bool _loadingConfig = false; // suppress Toggle_Changed during LoadConfigToUI

    public MainWindow()
    {
        InitializeComponent();
        SetupTray();

        // Start logging BEFORE LoadConfigToUI so toggle saves don't get missed
        _logWindow       = new LogWindow();
        AppLogger.OnLog += _logWindow.AppendLog;
        AppLogger.Info("CS2 RPC started.");

        // LoadConfigToUI after logging is wired — uses _loadingConfig guard internally
        LoadConfigToUI();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        // Now safe to set Owner (this window has been shown)
        _logWindow!.Owner = this;

        // Start minimized to tray if configured
        if (_cfg.StartMinimized)
        {
            WindowState = WindowState.Minimized;
            Dispatcher.BeginInvoke(() => Hide());
        }

        SetRpcStatus(false, "Connecting to Discord...");
        _engine = new RpcEngine(_cfg);
        _engine.OnRpcConnected    += () => Dispatch(() => SetRpcStatus(true,  "Discord Connected"));
        _engine.OnRpcDisconnected += () => Dispatch(() => SetRpcStatus(false, "Discord Disconnected"));
        _engine.OnGsiUpdate       += OnGsiUpdate;
        _ = Task.Run(() => _engine.StartAsync());
    }

    private void OnGsiUpdate(GsiPayload payload, bool confirmedDead)
    {
        Dispatch(() => UpdateStatsCard(payload, confirmedDead));
    }

    private void UpdateStatsCard(GsiPayload payload, bool confirmedDead)
    {
        var map    = payload.Map;
        var player = payload.Player;
        var state  = player?.State;
        var stats  = player?.MatchStats;
        var round  = payload.Round;

        bool hasMap    = map != null && !string.IsNullOrEmpty(map.Name);
        bool mapIsLive = map?.Phase is "live" or "warmup" or "intermission" or "gameover";
        bool inGame    = hasMap && mapIsLive;

        var mapMode     = map?.Mode?.ToLowerInvariant() ?? "";
        var rawActivity = player?.Activity?.ToLowerInvariant() ?? "";
        bool inLobby    = !inGame && rawActivity == "menu" && !string.IsNullOrEmpty(mapMode);

        bool isSpectating = inGame && player?.Team?.ToUpperInvariant() == "SPECTATE";

        LiveBadge.Visibility      = inGame              ? Visibility.Visible : Visibility.Collapsed;
        LobbyBadge.Visibility     = inLobby             ? Visibility.Visible : Visibility.Collapsed;
        StatsCard.Visibility      = (inGame || inLobby) ? Visibility.Visible : Visibility.Collapsed;
        SpectatorBadge.Visibility = (inGame && isSpectating) ? Visibility.Visible : Visibility.Collapsed;

        if (!inGame && !inLobby)
        {
            DotGsiColor.Color       = WpfColor.FromRgb(0x6B, 0x7A, 0x94);
            TxtGsiStatus.Text       = "Waiting for CS2...";
            TxtGsiStatus.Foreground = new WpfBrush(WpfColor.FromRgb(0x6B, 0x7A, 0x94));
            return;
        }

        // ── Lobby state ──────────────────────────────────────────
        if (inLobby)
        {
            DotGsiColor.Color       = WpfColor.FromRgb(0xF5, 0xC8, 0x42);
            TxtGsiStatus.Text       = "In Lobby";
            TxtGsiStatus.Foreground = new WpfBrush(WpfColor.FromRgb(0xF5, 0xC8, 0x42));

            string lobbyLabel = mapMode switch
            {
                "competitive" => "Competitive", "wingman"    => "Wingman",
                "casual"      => "Casual",      "deathmatch" => "Deathmatch",
                "dangerzone"  => "Danger Zone", _            => mapMode
            };
            int partySize = payload.AllPlayers?.Count ?? 0;
            int maxSize   = mapMode switch { "competitive" => 5, "wingman" => 2, "casual" => 10, _ => 0 };

            TxtMapName.Text = "IN LOBBY";
            TxtMode.Text    = lobbyLabel;
            // Show ?/N when in lobby but party size unknown (allplayers not sent pre-match)
            TxtTeam.Text    = partySize > 1 && maxSize > 0 ? $"{partySize}/{maxSize}"
                            : partySize > 1               ? $"{partySize}"
                            : maxSize > 0                 ? $"?/{maxSize}" : "?";
            TeamBadgeBg.Color      = WpfColor.FromRgb(0x1A, 0x14, 0x00);
            TeamTextColor.Color    = WpfColor.FromRgb(0xF5, 0xC8, 0x42);
            TxtScoreCT.Text        = "—";
            TxtScoreT.Text         = "—";
            TxtRound.Text          = "LOBBY";
            TxtHp.Text             = "";
            BombBanner.Visibility  = Visibility.Collapsed;
            StatsRow.Visibility    = Visibility.Collapsed;
            StatsBorderBrush.Color = WpfColor.FromRgb(0x2A, 0x20, 0x05);
            var animLobby = new WpfAnim(0, TimeSpan.FromMilliseconds(200));
            HpBar.BeginAnimation(System.Windows.FrameworkElement.WidthProperty, animLobby);
            return;
        }

        // ── In-game ──────────────────────────────────────────────
        DotGsiColor.Color       = WpfColor.FromRgb(0x3A, 0xE8, 0x7A);
        TxtGsiStatus.Text       = "CS2 Active";
        TxtGsiStatus.Foreground = new WpfBrush(WpfColor.FromRgb(0x3A, 0xE8, 0x7A));

        var mapInfo = MapAssets.Get(map!.Name);
        TxtMapName.Text = mapInfo.DisplayName.ToUpperInvariant();
        TxtMode.Text = map.Phase == "warmup"   ? "⏱ Warmup"
                     : map.Phase == "gameover" ? "🏁 Game Over"
                     : map.Mode?.ToLowerInvariant() switch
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
                         _                    => map.Mode ?? "In Match"
                     };

        var team = player?.Team?.ToUpperInvariant() ?? "";
        var displayTeam = confirmedDead ? "☠"
            : isSpectating ? "👁"
            : (team is "CT" or "T" ? team : "—");
        TxtTeam.Text = displayTeam;

        if      (isSpectating)  { TeamBadgeBg.Color = WpfColor.FromRgb(0x12,0x12,0x20); TeamTextColor.Color = WpfColor.FromRgb(0x8A,0x7A,0xC4); }
        else if (confirmedDead) { TeamBadgeBg.Color = WpfColor.FromRgb(0x1A,0x0A,0x0A); TeamTextColor.Color = WpfColor.FromRgb(0xE8,0x4B,0x3A); }
        else if (team == "CT")  { TeamBadgeBg.Color = WpfColor.FromRgb(0x0D,0x1E,0x3A); TeamTextColor.Color = WpfColor.FromRgb(0x3A,0x8F,0xE8); }
        else if (team == "T")   { TeamBadgeBg.Color = WpfColor.FromRgb(0x2A,0x10,0x0A); TeamTextColor.Color = WpfColor.FromRgb(0xE8,0x4B,0x3A); }

        TxtScoreCT.Text = map.TeamCt?.Score.ToString() ?? "0";
        TxtScoreT.Text  = map.TeamT?.Score.ToString()  ?? "0";
        TxtRound.Text   = $"RND {map.Round + 1}";

        int hp = (confirmedDead || isSpectating) ? 0 : (state?.Health ?? 0);
        TxtHp.Text = confirmedDead ? "Dead" : isSpectating ? "—" : hp.ToString();

        _hpBarMaxWidth = ((System.Windows.FrameworkElement)HpBar.Parent).ActualWidth;
        if (_hpBarMaxWidth < 10) _hpBarMaxWidth = 200;
        double targetWidth = Math.Max(0, (hp / 100.0) * _hpBarMaxWidth);
        var anim = new WpfAnim(targetWidth, TimeSpan.FromMilliseconds(200));
        HpBar.BeginAnimation(System.Windows.FrameworkElement.WidthProperty, anim);

        WpfColor hpC1, hpC2;
        if      (hp > 60) { hpC1 = WpfColor.FromRgb(0x3A,0xE8,0x7A); hpC2 = WpfColor.FromRgb(0x2A,0xCC,0x65); }
        else if (hp > 30) { hpC1 = WpfColor.FromRgb(0xF5,0xC8,0x42); hpC2 = WpfColor.FromRgb(0xDD,0xAA,0x20); }
        else              { hpC1 = WpfColor.FromRgb(0xE8,0x4B,0x3A); hpC2 = WpfColor.FromRgb(0xCC,0x30,0x20); }
        HpGrad1.Color    = hpC1;
        HpGrad2.Color    = hpC2;
        TxtHp.Foreground = new WpfBrush(hpC1);

        StatsBorderBrush.Color = team == "CT" ? WpfColor.FromRgb(0x1A,0x35,0x60)
                                : team == "T"  ? WpfColor.FromRgb(0x4A,0x1A,0x10)
                                :                WpfColor.FromRgb(0x1E,0x2D,0x45);

        if      (round?.Bomb == "planted")  { BombBanner.Visibility = Visibility.Visible; TxtBomb.Text = "💣  BOMB PLANTED"; BombBanner.Background = new WpfBrush(WpfColor.FromRgb(0x2A,0x05,0x05)); TxtBomb.Foreground = new WpfBrush(WpfColor.FromRgb(0xFF,0x44,0x44)); }
        else if (round?.Bomb == "defused")  { BombBanner.Visibility = Visibility.Visible; TxtBomb.Text = "✅  BOMB DEFUSED"; BombBanner.Background = new WpfBrush(WpfColor.FromRgb(0x05,0x2A,0x10)); TxtBomb.Foreground = new WpfBrush(WpfColor.FromRgb(0x3A,0xE8,0x7A)); }
        else if (round?.Bomb == "exploded") { BombBanner.Visibility = Visibility.Visible; TxtBomb.Text = "💥  BOMB EXPLODED"; BombBanner.Background = new WpfBrush(WpfColor.FromRgb(0x2A,0x10,0x00)); TxtBomb.Foreground = new WpfBrush(WpfColor.FromRgb(0xFF,0x88,0x00)); }
        else                                { BombBanner.Visibility = Visibility.Collapsed; }

        bool showStatsRow = stats != null && !isSpectating && (!confirmedDead || _cfg.ShowStatsWhenDead);
        if (showStatsRow)
        {
            StatsRow.Visibility = Visibility.Visible;
            TxtKills.Text   = stats!.Kills.ToString();
            TxtDeaths.Text  = stats.Deaths.ToString();
            TxtAssists.Text = stats.Assists > 0 ? stats.Assists.ToString() : "—";
            TxtMvps.Text    = stats.Mvps > 0 ? $"★{stats.Mvps}" : "—";
        }
        else StatsRow.Visibility = Visibility.Collapsed;
    }

    private void SetRpcStatus(bool connected, string text)
    {
        DotRpcColor.Color = connected ? WpfColor.FromRgb(0x3A,0xE8,0x7A) : WpfColor.FromRgb(0xE8,0x4B,0x3A);
        TxtRpcStatus.Text = text;
        TxtRpcStatus.Foreground = connected
            ? new WpfBrush(WpfColor.FromRgb(0xE8,0xED,0xF5))
            : new WpfBrush(WpfColor.FromRgb(0xE8,0x4B,0x3A));
    }

    private void LoadConfigToUI()
    {
        _loadingConfig = true;
        TxtSteamUrl.Text                 = _cfg.SteamProfileUrl;
        TxtSteamLabel.Text               = _cfg.SteamButtonLabel;
        ToggleHp.IsChecked               = _cfg.ShowHealth;
        ToggleScore.IsChecked            = _cfg.ShowScore;
        ToggleMap.IsChecked              = _cfg.ShowMap;
        ToggleRound.IsChecked            = _cfg.ShowRound;
        ToggleKills.IsChecked            = _cfg.ShowKills;
        ToggleMvp.IsChecked              = _cfg.ShowMvpStars;
        ToggleStatsDead.IsChecked        = _cfg.ShowStatsWhenDead;
        ToggleStartMinimized.IsChecked   = _cfg.StartMinimized;
        ToggleStartWithWindows.IsChecked = App.IsStartWithWindowsEnabled();
        RunPort.Text                     = _cfg.GsiPort.ToString();
        _loadingConfig = false;
    }

    private void Toggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_loadingConfig) return; // ← key fix: no saves during LoadConfigToUI
        if (_cfg == null || ToggleHp == null || ToggleScore == null ||
            ToggleMap == null || ToggleRound == null || ToggleKills == null || ToggleMvp == null ||
            ToggleStatsDead == null || ToggleStartMinimized == null || ToggleStartWithWindows == null)
            return;

        _cfg.ShowHealth        = ToggleHp.IsChecked             == true;
        _cfg.ShowScore         = ToggleScore.IsChecked           == true;
        _cfg.ShowMap           = ToggleMap.IsChecked             == true;
        _cfg.ShowRound         = ToggleRound.IsChecked           == true;
        _cfg.ShowKills         = ToggleKills.IsChecked           == true;
        _cfg.ShowDeaths        = ToggleKills.IsChecked           == true;
        _cfg.ShowMvpStars      = ToggleMvp.IsChecked             == true;
        _cfg.ShowStatsWhenDead = ToggleStatsDead.IsChecked       == true;
        _cfg.StartMinimized    = ToggleStartMinimized.IsChecked  == true;

        var startWithWin = ToggleStartWithWindows.IsChecked == true;
        if (startWithWin != _cfg.StartWithWindows)
        {
            _cfg.StartWithWindows = startWithWin;
            App.SetStartWithWindows(startWithWin);
        }
        _cfg.Save();
        _engine?.ForcePresenceRefresh();
    }

    private void BtnSaveSteam_Click(object sender, RoutedEventArgs e)
    {
        _cfg.SteamProfileUrl  = TxtSteamUrl.Text.Trim();
        _cfg.SteamButtonLabel = TxtSteamLabel.Text.Trim();
        _cfg.ShowSteamButton  = !string.IsNullOrEmpty(_cfg.SteamProfileUrl);
        _cfg.Save();
        FlashSave();
        _engine?.ForcePresenceRefresh();
    }

    private async void FlashSave()
    {
        TxtSteamUrl.BorderBrush = new WpfBrush(WpfColor.FromRgb(0x3A,0xE8,0x7A));
        await Task.Delay(600);
        TxtSteamUrl.BorderBrush = new WpfBrush(WpfColor.FromRgb(0x2A,0x35,0x50));
    }

    private void BtnLog_Click(object sender, RoutedEventArgs e)
    {
        if (_logWindow!.IsVisible) _logWindow.Activate();
        else _logWindow.Show();
    }

    private void BtnInfo_Click(object sender, RoutedEventArgs e)
    {
        var info = new InfoWindow { Owner = this };
        info.ShowDialog();
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private void SetupTray()
    {
        // Load custom tray icon — CS2_RPC.ico must be marked as Resource in csproj
        System.Drawing.Icon trayIcon;
        try
        {
            var sri = System.Windows.Application.GetResourceStream(
                new Uri("pack://application:,,,/CS2_RPC.ico"));
            trayIcon = sri != null
                ? new System.Drawing.Icon(sri.Stream)
                : System.Drawing.SystemIcons.Application;
        }
        catch
        {
            trayIcon = System.Drawing.SystemIcons.Application;
        }
        _tray = new System.Windows.Forms.NotifyIcon { Text = "CS2 RPC", Visible = true, Icon = trayIcon };
        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("Show", null, (_, _) => Dispatch(ShowFromTray));
        menu.Items.Add("Exit", null, (_, _) => Dispatch(() => { _engine?.Stop(); System.Windows.Application.Current.Shutdown(); }));
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => Dispatch(ShowFromTray);
    }

    private void ShowFromTray() { Show(); WindowState = WindowState.Normal; Activate(); }
    private void BtnTray_Click(object sender, RoutedEventArgs e)  => Hide();
    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e) { if (e.LeftButton == MouseButtonState.Pressed) DragMove(); }
    private void BtnMin_Click(object sender, RoutedEventArgs e)   => WindowState = WindowState.Minimized;
    private void BtnClose_Click(object sender, RoutedEventArgs e) { _engine?.Stop(); _tray?.Dispose(); System.Windows.Application.Current.Shutdown(); }
    private void Dispatch(Action a) => Dispatcher.Invoke(a);

    protected override void OnClosed(EventArgs e)
    {
        // Stop() is already guarded against double-call via _stopped flag
        _engine?.Stop();
        try { _tray?.Dispose(); } catch { }
        base.OnClosed(e);
    }
}
