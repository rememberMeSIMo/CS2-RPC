using System.IO;
using System.Net;
using System.Text;

namespace CS2RPC_WPF;

public class GsiServer : IDisposable
{
    private const string AuthToken = "46e55bee36e40663c735590d69f06ffb";

    private readonly HttpListener _listener;
    private readonly CancellationTokenSource _cts = new();
    private Task? _listenTask;

    // Dedup: ignore identical payloads arriving within this window (CS2 sometimes
    // fires the same state twice if two GSI cfg files are present in the cfg folder)
    private string   _lastBodyHash   = "";
    private DateTime _lastBodyTime   = DateTime.MinValue;
    private const int DedupWindowMs  = 400;

    public event Action<GsiPayload>? OnPayload;

    public GsiServer(int port)
    {
        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://127.0.0.1:{port}/");
    }

    public void Start()
    {
        try
        {
            _listener.Start();
            AppLogger.Info($"GSI server listening on {_listener.Prefixes.First()}");
            _listenTask = ListenLoopAsync(_cts.Token);
        }
        catch (HttpListenerException ex)
        {
            AppLogger.Error($"Failed to start GSI server: {ex.Message}");
            throw;
        }
    }

    private async Task ListenLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var ctx = await _listener.GetContextAsync().WaitAsync(ct);
                _ = HandleRequestAsync(ctx);
            }
            catch (OperationCanceledException) { break; }
            catch (HttpListenerException)       { break; }
            catch (Exception ex) { AppLogger.Error($"GSI listener error: {ex.Message}"); }
        }
    }

    private async Task HandleRequestAsync(HttpListenerContext ctx)
    {
        try
        {
            if (ctx.Request.HttpMethod != "POST")
            {
                ctx.Response.StatusCode = 405;
                ctx.Response.Close();
                return;
            }

            using var reader = new StreamReader(ctx.Request.InputStream, Encoding.UTF8);
            var body = await reader.ReadToEndAsync();

            ctx.Response.StatusCode = 200;
            ctx.Response.Close();

            if (string.IsNullOrWhiteSpace(body)) return;

            // ── Dedup identical back-to-back payloads ────────────
            // CS2 will send to every GSI cfg file it finds, so if the user
            // has an old cfg alongside the new one it fires twice per tick.
            var hash = body.Length.ToString() + body[..Math.Min(64, body.Length)];
            var now  = DateTime.UtcNow;
            if (hash == _lastBodyHash && (now - _lastBodyTime).TotalMilliseconds < DedupWindowMs)
                return;   // silent drop — same payload within 400 ms window

            _lastBodyHash = hash;
            _lastBodyTime = now;

            // ── Auth + parse ─────────────────────────────────────
            var raw   = Newtonsoft.Json.Linq.JObject.Parse(body);
            var token = raw["auth"]?["token"]?.ToString();
            if (token != null && token != AuthToken)
            {
                AppLogger.Warn($"GSI auth token mismatch — ignoring. Got: {token}");
                return;
            }

            var payload = raw.ToObject<GsiPayload>();
            if (payload != null)
            {
                AppLogger.Gsi(
                    $"map={payload.Map?.Name ?? "?"} " +
                    $"phase={payload.Map?.Phase ?? "?"} " +
                    $"activity={payload.Player?.Activity ?? "?"} " +
                    $"team='{payload.Player?.Team ?? ""}' " +
                    $"slot={payload.Player?.ObserverSlot} " +
                    $"hp={payload.Player?.State?.Health ?? -1} " +
                    $"kills={payload.Player?.MatchStats?.Kills ?? -1}");

                OnPayload?.Invoke(payload);
            }
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Error processing GSI request: {ex.Message}");
        }
    }

    public void Dispose()
    {
        try { _cts.Cancel(); }           catch { }
        try { _listener.Stop(); }        catch { }
        try { _listenTask?.Wait(1000); } catch { }
        try { _cts.Dispose(); }          catch { }
        GC.SuppressFinalize(this);
    }
}
