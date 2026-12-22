using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace ClassroomQuiz.Server;

internal sealed class ServerLogEntry
{
    public required string Timestamp { get; init; }
    public required string Message { get; init; }
}

internal sealed class ServerLogBuffer
{
    private readonly object _sync = new();
    private readonly Queue<ServerLogEntry> _entries = new();
    private readonly int _capacity;

    public ServerLogBuffer(int capacity = 120)
    {
        _capacity = Math.Max(10, capacity);
    }

    public void Add(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        lock (_sync)
        {
            if (_entries.Count >= _capacity)
            {
                _entries.Dequeue();
            }

            _entries.Enqueue(new ServerLogEntry
            {
                Timestamp = DateTime.Now.ToString("HH:mm:ss"),
                Message = message.TrimEnd('\r', '\n')
            });
        }
    }

    public ServerLogEntry[] Snapshot()
    {
        lock (_sync)
        {
            return _entries.ToArray();
        }
    }
}

internal sealed class TeeTextWriter : TextWriter
{
    private readonly TextWriter _inner;
    private readonly ServerLogBuffer _buffer;
    private readonly StringBuilder _lineBuilder = new();
    private readonly object _sync = new();

    public TeeTextWriter(TextWriter inner, ServerLogBuffer buffer)
    {
        _inner = inner;
        _buffer = buffer;
    }

    public override Encoding Encoding => _inner.Encoding;

    public override void Write(char value)
    {
        lock (_sync)
        {
            _inner.Write(value);
            if (value == '\n')
            {
                FlushLineBuffer();
            }
            else if (value != '\r')
            {
                _lineBuilder.Append(value);
            }
        }
    }

    public override void Write(string? value)
    {
        if (value == null)
        {
            return;
        }

        lock (_sync)
        {
            _inner.Write(value);
            foreach (var ch in value)
            {
                if (ch == '\n')
                {
                    FlushLineBuffer();
                }
                else if (ch != '\r')
                {
                    _lineBuilder.Append(ch);
                }
            }
        }
    }

    public override void WriteLine(string? value)
    {
        lock (_sync)
        {
            _inner.WriteLine(value);
            if (!string.IsNullOrEmpty(value))
            {
                _lineBuilder.Append(value);
            }
            FlushLineBuffer();
        }
    }

    public override void Flush()
    {
        lock (_sync)
        {
            _inner.Flush();
        }
    }

    private void FlushLineBuffer()
    {
        if (_lineBuilder.Length == 0)
        {
            return;
        }

        _buffer.Add(_lineBuilder.ToString());
        _lineBuilder.Clear();
    }
}

internal sealed class DashboardSnapshot
{
    public required DashboardServerInfo Server { get; init; }
    public required DashboardStats Stats { get; init; }
    public required List<DashboardRoomInfo> Rooms { get; init; }
    public required List<DashboardClientInfo> Clients { get; init; }
    public required List<DashboardActivityInfo> Activities { get; init; }
    public required ServerLogEntry[] Logs { get; init; }
}

internal sealed class DashboardServerInfo
{
    public string Status { get; init; } = "running";
    public DateTimeOffset StartedAtUtc { get; init; }
    public long UptimeSeconds { get; init; }
    public string BindIp { get; init; } = "0.0.0.0";
    public int TcpPort { get; init; }
    public int WebPort { get; init; }
    public string WebUrl { get; init; } = string.Empty;
    public List<string> LanIps { get; init; } = new();
    public int StudentCapacity { get; init; }
    public string XamppApiUrl { get; init; } = string.Empty;
}

internal sealed class DashboardStats
{
    public int ConnectedClients { get; init; }
    public int AuthenticatedClients { get; init; }
    public int ActiveRooms { get; init; }
    public int PlayingRooms { get; init; }
}

internal sealed class DashboardRoomInfo
{
    public string RoomCode { get; init; } = string.Empty;
    public string RoomName { get; init; } = string.Empty;
    public string LessonTitle { get; init; } = string.Empty;
    public string RoomIp { get; init; } = string.Empty;
    public string HostIp { get; init; } = string.Empty;
    public string CreatedAt { get; init; } = string.Empty;
    public string Mode { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public int CurrentQuestionNumber { get; init; }
    public int QuestionCount { get; init; }
    public int DurationSeconds { get; init; }
    public int StudentCount { get; init; }
    public int StudentCapacity { get; init; }
    public double BossHpPercent { get; init; }
    public bool BossDefeated { get; init; }
    public List<DashboardRoomPlayerInfo> Players { get; init; } = new();
}

internal sealed class DashboardRoomPlayerInfo
{
    public string PlayerId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string IpAddress { get; init; } = string.Empty;
    public string AvatarKey { get; init; } = "A";
    public string Role { get; init; } = "Student";
    public int TeamIndex { get; init; } = -1;
    public int Score { get; init; }
    public int CorrectCount { get; init; }
    public string JoinedAt { get; init; } = string.Empty;
}

internal sealed class DashboardClientInfo
{
    public string PlayerId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string IpAddress { get; init; } = string.Empty;
    public long AccountId { get; init; }
    public string Role { get; init; } = "Student";
    public string RoomCode { get; init; } = string.Empty;
    public string RoomIp { get; init; } = string.Empty;
    public string JoinedAt { get; init; } = string.Empty;
    public string ConnectedAt { get; init; } = string.Empty;
    public int Score { get; init; }
    public bool Authenticated { get; init; }
}

internal sealed class DashboardActivityInfo
{
    public string ActivityId { get; init; } = string.Empty;
    public string PlayerId { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string IpAddress { get; init; } = string.Empty;
    public string Role { get; init; } = "Student";
    public string RoomCode { get; init; } = string.Empty;
    public string RoomIp { get; init; } = string.Empty;
    public string JoinedAt { get; init; } = string.Empty;
    public string LeftAt { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public bool CanKick { get; init; }
}

internal sealed class DisconnectRoomRequest
{
    public string RoomCode { get; set; } = string.Empty;
}

internal sealed class KickPlayerRequest
{
    public string PlayerId { get; set; } = string.Empty;
}

internal sealed class ServerWebDashboard
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly TcpGameServer _gameServer;
    private readonly ServerLogBuffer _logBuffer;
    private readonly CancellationTokenSource _serverShutdown;
    private TcpListener? _listener;

    public int WebPort { get; private set; }
    public string WebUrl => $"http://127.0.0.1:{WebPort}/";

    public ServerWebDashboard(
        TcpGameServer gameServer,
        ServerLogBuffer logBuffer,
        CancellationTokenSource serverShutdown)
    {
        _gameServer = gameServer;
        _logBuffer = logBuffer;
        _serverShutdown = serverShutdown;
    }

    public bool Start(int preferredPort, bool allowPortFallback)
    {
        var maxAttempts = allowPortFallback ? 20 : 1;
        for (var offset = 0; offset < maxAttempts; offset++)
        {
            var candidatePort = preferredPort + offset;
            if (candidatePort > 65535)
            {
                break;
            }

            var listener = new TcpListener(IPAddress.Loopback, candidatePort);
            try
            {
                listener.Start();
                _listener = listener;
                WebPort = candidatePort;
                return true;
            }
            catch (SocketException)
            {
                listener.Stop();
            }
        }

        return false;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (_listener == null)
        {
            return;
        }

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var client = await _listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
                _ = HandleHttpClientAsync(client, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            _listener.Stop();
        }
    }

    public static void OpenBrowser(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Could not open browser automatically ({url}): {exception.Message}");
        }
    }

    public static List<string> GetLanIpv4Addresses()
    {
        var ips = new List<string>();
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up
                    || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                {
                    continue;
                }

                foreach (var unicast in nic.GetIPProperties().UnicastAddresses)
                {
                    if (unicast.Address.AddressFamily == AddressFamily.InterNetwork
                        && !IPAddress.IsLoopback(unicast.Address))
                    {
                        var text = unicast.Address.ToString();
                        if (!ips.Contains(text))
                        {
                            ips.Add(text);
                        }
                    }
                }
            }
        }
        catch
        {
        }

        return ips;
    }

    private async Task HandleHttpClientAsync(TcpClient client, CancellationToken cancellationToken)
    {
        using (client)
        {
            try
            {
                client.ReceiveTimeout = 5000;
                client.SendTimeout = 5000;
                using var stream = client.GetStream();
                var requestLine = await ReadHttpHeaderLineAsync(stream, cancellationToken).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(requestLine))
                {
                    return;
                }

                var contentLength = 0;
                while (true)
                {
                    var line = await ReadHttpHeaderLineAsync(stream, cancellationToken).ConfigureAwait(false);
                    if (string.IsNullOrEmpty(line))
                    {
                        break;
                    }

                    var colonIndex = line.IndexOf(':');
                    if (colonIndex > 0)
                    {
                        var headerName = line[..colonIndex].Trim();
                        var headerValue = line[(colonIndex + 1)..].Trim();
                        if (string.Equals(headerName, "Content-Length", StringComparison.OrdinalIgnoreCase)
                            && int.TryParse(headerValue, out var parsedLength))
                        {
                            contentLength = Math.Clamp(parsedLength, 0, 65536);
                        }
                    }
                }

                var requestBody = contentLength > 0
                    ? await ReadHttpBodyAsync(stream, contentLength, cancellationToken).ConfigureAwait(false)
                    : string.Empty;

                var parts = requestLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2)
                {
                    await WriteResponseAsync(stream, "400 Bad Request", "text/plain; charset=utf-8", "Bad Request").ConfigureAwait(false);
                    return;
                }

                var method = parts[0].ToUpperInvariant();
                var rawTarget = parts[1];
                var path = rawTarget.Split('?', 2)[0];

                if (method == "GET" && path == "/favicon.ico")
                {
                    await WriteResponseAsync(stream, "204 No Content", "text/plain", string.Empty).ConfigureAwait(false);
                    return;
                }

                if (method == "GET" && (path == "/" || path == "/index.html"))
                {
                    await WriteResponseAsync(stream, "200 OK", "text/html; charset=utf-8", DashboardHtml).ConfigureAwait(false);
                    return;
                }

                if (method == "GET" && path == "/api/status")
                {
                    var snapshot = await _gameServer.GetDashboardSnapshotAsync(WebPort, WebUrl, _logBuffer.Snapshot()).ConfigureAwait(false);
                    var json = JsonSerializer.Serialize(snapshot, JsonOptions);
                    await WriteResponseAsync(stream, "200 OK", "application/json; charset=utf-8", json).ConfigureAwait(false);
                    return;
                }

                if (method == "GET" && path == "/api/xampp-health")
                {
                    var (ok, message) = await DatabaseApi.CheckHealthAsync().ConfigureAwait(false);
                    var json = JsonSerializer.Serialize(new
                    {
                        ok,
                        url = DatabaseApi.ConfiguredApiUrl,
                        message
                    }, JsonOptions);
                    await WriteResponseAsync(stream, "200 OK", "application/json; charset=utf-8", json).ConfigureAwait(false);
                    return;
                }

                if (method == "POST" && path == "/api/rooms/disconnect")
                {
                    var body = DeserializeRequest<DisconnectRoomRequest>(requestBody);
                    var (ok, message) = await _gameServer.DisconnectRoomFromDashboardAsync(body?.RoomCode ?? string.Empty).ConfigureAwait(false);
                    var json = JsonSerializer.Serialize(new { success = ok, message }, JsonOptions);
                    await WriteResponseAsync(stream, ok ? "200 OK" : "404 Not Found", "application/json; charset=utf-8", json).ConfigureAwait(false);
                    return;
                }

                if (method == "POST" && path == "/api/players/kick")
                {
                    var body = DeserializeRequest<KickPlayerRequest>(requestBody);
                    var (ok, message) = await _gameServer.KickPlayerFromDashboardAsync(body?.PlayerId ?? string.Empty).ConfigureAwait(false);
                    var json = JsonSerializer.Serialize(new { success = ok, message }, JsonOptions);
                    await WriteResponseAsync(stream, ok ? "200 OK" : "404 Not Found", "application/json; charset=utf-8", json).ConfigureAwait(false);
                    return;
                }

                if (method == "POST" && path == "/api/stop")
                {
                    var json = JsonSerializer.Serialize(new
                    {
                        success = true,
                        message = "Server đang dừng..."
                    }, JsonOptions);
                    await WriteResponseAsync(stream, "200 OK", "application/json; charset=utf-8", json).ConfigureAwait(false);
                    Console.WriteLine("Stop requested from local web dashboard.");
                    _serverShutdown.Cancel();
                    return;
                }

                await WriteResponseAsync(stream, "404 Not Found", "application/json; charset=utf-8", "{\"error\":\"Not found\"}").ConfigureAwait(false);
            }
            catch
            {
            }
        }
    }

    private static async Task<string?> ReadHttpHeaderLineAsync(NetworkStream stream, CancellationToken cancellationToken)
    {
        var bytes = new List<byte>(128);
        var single = new byte[1];
        while (bytes.Count < 8192)
        {
            var read = await stream.ReadAsync(single, cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                return bytes.Count == 0 ? null : Encoding.ASCII.GetString(bytes.ToArray());
            }

            if (single[0] == (byte)'\n')
            {
                break;
            }

            if (single[0] != (byte)'\r')
            {
                bytes.Add(single[0]);
            }
        }

        return Encoding.ASCII.GetString(bytes.ToArray());
    }

    private static async Task<string> ReadHttpBodyAsync(NetworkStream stream, int contentLength, CancellationToken cancellationToken)
    {
        var buffer = new byte[contentLength];
        var offset = 0;
        while (offset < contentLength)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(offset, contentLength - offset), cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }
            offset += read;
        }
        return offset > 0 ? Encoding.UTF8.GetString(buffer, 0, offset) : string.Empty;
    }

    private static T? DeserializeRequest<T>(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return default;
        }
        try
        {
            return JsonSerializer.Deserialize<T>(body, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch
        {
            return default;
        }
    }

    private static async Task WriteResponseAsync(NetworkStream stream, string status, string contentType, string body)
    {
        var payload = Encoding.UTF8.GetBytes(body);
        var headers =
            $"HTTP/1.1 {status}\r\n" +
            $"Content-Type: {contentType}\r\n" +
            $"Content-Length: {payload.Length}\r\n" +
            "Cache-Control: no-store\r\n" +
            "Connection: close\r\n\r\n";
        var headerBytes = Encoding.ASCII.GetBytes(headers);
        await stream.WriteAsync(headerBytes).ConfigureAwait(false);
        if (payload.Length > 0)
        {
            await stream.WriteAsync(payload).ConfigureAwait(false);
        }
        await stream.FlushAsync().ConfigureAwait(false);
    }

    private const string DashboardHtml = """
<!DOCTYPE html>
<html lang="vi">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1" />
  <title>ClassroomQuiz Server</title>
  <style>
    :root {
      --bg: #f4f7fb;
      --surface: #ffffff;
      --border: #dde5f0;
      --navy: #14213d;
      --muted: #5c6b82;
      --blue: #2563eb;
      --green: #16a34a;
      --amber: #d97706;
      --red: #dc2626;
      --soft-blue: #eff6ff;
      --soft-green: #ecfdf5;
      --soft-amber: #fffbeb;
      --soft-red: #fef2f2;
    }
    * { box-sizing: border-box; }
    body {
      margin: 0;
      font-family: "Segoe UI", system-ui, -apple-system, sans-serif;
      background: var(--bg);
      color: var(--navy);
      line-height: 1.45;
    }
    .container {
      max-width: 1120px;
      margin: 0 auto;
      padding: 24px 18px 40px;
    }
    header {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 12px;
      margin-bottom: 20px;
    }
    .title-wrap {
      display: flex;
      align-items: center;
      gap: 12px;
      flex-wrap: wrap;
    }
    h1 {
      margin: 0;
      font-size: 24px;
      font-weight: 700;
    }
    .badge {
      display: inline-flex;
      align-items: center;
      gap: 6px;
      padding: 4px 10px;
      border-radius: 999px;
      font-size: 13px;
      font-weight: 600;
      background: var(--soft-green);
      color: var(--green);
      border: 1px solid #bbf7d0;
    }
    .badge.offline {
      background: var(--soft-red);
      color: var(--red);
      border-color: #fecaca;
    }
    .badge.warn {
      background: var(--soft-amber);
      color: var(--amber);
      border-color: #fde68a;
    }
    .dot {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      background: currentColor;
    }
    .actions {
      display: flex;
      gap: 8px;
      flex-wrap: wrap;
    }
    button {
      border: 1px solid var(--border);
      background: var(--surface);
      color: var(--navy);
      padding: 8px 14px;
      border-radius: 8px;
      font-size: 13px;
      font-weight: 600;
      cursor: pointer;
    }
    button:hover { background: #f8fafc; }
    button.primary {
      background: var(--blue);
      border-color: var(--blue);
      color: #fff;
    }
    button.primary:hover { background: #1d4ed8; }
    button.danger {
      background: var(--red);
      border-color: var(--red);
      color: #fff;
    }
    button.danger:hover { background: #b91c1c; }
    button:disabled { opacity: 0.55; cursor: not-allowed; }
    .grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
      gap: 14px;
      margin-bottom: 18px;
    }
    .card {
      background: var(--surface);
      border: 1px solid var(--border);
      border-radius: 12px;
      padding: 16px;
      box-shadow: 0 1px 2px rgba(20, 33, 61, 0.04);
    }
    .card-label {
      font-size: 12px;
      text-transform: uppercase;
      letter-spacing: 0.04em;
      color: var(--muted);
      font-weight: 700;
      margin-bottom: 6px;
    }
    .card-value {
      font-size: 22px;
      font-weight: 700;
      margin-bottom: 6px;
    }
    .muted {
      color: var(--muted);
      font-size: 13px;
      word-break: break-word;
    }
    .ip-list {
      display: flex;
      flex-direction: column;
      gap: 6px;
      margin-top: 6px;
    }
    .ip-item {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      background: var(--soft-blue);
      border-radius: 8px;
      padding: 6px 10px;
      font-size: 13px;
      font-weight: 600;
    }
    .copy-btn {
      padding: 3px 8px;
      font-size: 12px;
    }
    section {
      margin-bottom: 18px;
    }
    .section-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      margin-bottom: 10px;
    }
    .section-title {
      margin: 0;
      font-size: 16px;
      font-weight: 700;
    }
    table {
      width: 100%;
      border-collapse: collapse;
      font-size: 13px;
    }
    th, td {
      text-align: left;
      padding: 10px 12px;
      border-bottom: 1px solid var(--border);
      vertical-align: top;
    }
    th {
      font-size: 12px;
      color: var(--muted);
      text-transform: uppercase;
      letter-spacing: 0.03em;
      background: #f8fafc;
    }
    tr:last-child td { border-bottom: none; }
    .pill {
      display: inline-block;
      padding: 2px 8px;
      border-radius: 999px;
      font-size: 12px;
      font-weight: 600;
      background: var(--soft-blue);
      color: var(--blue);
    }
    .pill.green { background: var(--soft-green); color: var(--green); }
    .pill.amber { background: var(--soft-amber); color: var(--amber); }
    .pill.red { background: var(--soft-red); color: var(--red); }
    .btn-sm {
      padding: 4px 10px;
      font-size: 12px;
      border-radius: 6px;
    }
    .notice {
      margin-bottom: 14px;
      padding: 10px 14px;
      border-radius: 10px;
      font-size: 13px;
      font-weight: 600;
      display: none;
    }
    .notice.ok {
      display: block;
      background: var(--soft-green);
      color: var(--green);
      border: 1px solid #bbf7d0;
    }
    .notice.err {
      display: block;
      background: var(--soft-red);
      color: var(--red);
      border: 1px solid #fecaca;
    }
    .players-mini {
      display: flex;
      flex-direction: column;
      gap: 6px;
      margin-top: 6px;
    }
    .player-chip {
      display: flex;
      align-items: center;
      justify-content: space-between;
      gap: 8px;
      font-size: 12px;
      padding: 5px 8px;
      border-radius: 6px;
      background: #f1f5f9;
      border: 1px solid var(--border);
    }
    .logs-box {
      background: #0f172a;
      color: #e2e8f0;
      border-radius: 10px;
      padding: 12px 14px;
      font-family: Consolas, "Courier New", monospace;
      font-size: 12px;
      max-height: 280px;
      overflow-y: auto;
      white-space: pre-wrap;
      word-break: break-word;
    }
    .log-line { margin-bottom: 3px; }
    .log-time { color: #94a3b8; margin-right: 8px; }
    .empty {
      padding: 18px;
      text-align: center;
      color: var(--muted);
      font-size: 14px;
    }
  </style>
</head>
<body>
  <div class="container">
    <header>
      <div class="title-wrap">
        <h1>ClassroomQuiz Server</h1>
        <span id="serverBadge" class="badge"><span class="dot"></span><span id="serverStateText">Đang kết nối...</span></span>
        <span id="uptimeText" class="muted"></span>
      </div>
      <div class="actions">
        <button id="checkXamppBtn" class="primary" onclick="checkXampp()">Kiểm tra XAMPP API</button>
        <button id="togglePollBtn" onclick="togglePolling()">Tạm dừng tự làm mới</button>
        <button onclick="refreshStatus()">Làm mới</button>
        <button id="stopServerBtn" class="danger" onclick="stopServer()">Dừng Server</button>
      </div>
    </header>

    <div class="grid">
      <div class="card">
        <div class="card-label">Cổng TCP & IP LAN cho máy khác</div>
        <div class="card-value" id="tcpEndpoint">0.0.0.0:7777</div>
        <div class="muted">Nhập IPv4 LAN bên dưới vào ô Địa chỉ server trên client:</div>
        <div class="ip-list" id="lanIpList"></div>
      </div>

      <div class="card">
        <div class="card-label">Hoạt động hiện tại</div>
        <div class="card-value" id="activitySummary">0 phòng · 0 client</div>
        <div class="muted" id="activityDetails">Đang tải thông tin...</div>
      </div>

      <div class="card">
        <div class="card-label">XAMPP API</div>
        <div style="margin-bottom:8px;">
          <span id="xamppBadge" class="badge warn"><span class="dot"></span><span id="xamppStatusText">Chưa kiểm tra</span></span>
        </div>
        <div class="muted" id="xamppUrlText">...</div>
      </div>

      <div class="card">
        <div class="card-label">Trang quản lý local</div>
        <div class="card-value" id="webPortText">127.0.0.1:7780</div>
        <div class="muted" id="lastUpdatedText">Cập nhật tự động mỗi 2 giây</div>
      </div>
    </div>

    <div id="actionNotice" class="notice"></div>

    <section class="card">
      <div class="section-header">
        <h2 class="section-title">Phòng đang chơi / đang mở</h2>
        <span id="roomCountBadge" class="pill">0 phòng</span>
      </div>
      <div id="roomsContainer" class="empty">Chưa có phòng nào đang mở.</div>
    </section>

    <section class="card">
      <div class="section-header">
        <h2 class="section-title">Người chơi & Thời gian Join / Out</h2>
        <span id="clientCountBadge" class="pill">0 online</span>
      </div>
      <div id="activitiesContainer" class="empty">Chưa có dữ liệu người chơi.</div>
    </section>

    <section class="card">
      <div class="section-header">
        <h2 class="section-title">Nhật ký Server</h2>
        <span class="muted" id="logCountText">0 dòng</span>
      </div>
      <div id="logsBox" class="logs-box">Chưa có nhật ký.</div>
    </section>
  </div>

  <script>
    let polling = true;
    let pollTimer = null;
    let serverStopped = false;

    function esc(value) {
      return String(value ?? "")
        .replace(/&/g, "&amp;")
        .replace(/</g, "&lt;")
        .replace(/>/g, "&gt;")
        .replace(/"/g, "&quot;")
        .replace(/'/g, "&#39;");
    }

    function formatUptime(seconds) {
      const s = Math.max(0, Number(seconds || 0));
      const h = Math.floor(s / 3600);
      const m = Math.floor((s % 3600) / 60);
      const rem = s % 60;
      if (h > 0) return `Uptime: ${h}g ${m}p ${rem}s`;
      if (m > 0) return `Uptime: ${m}p ${rem}s`;
      return `Uptime: ${rem}s`;
    }

    function modeText(mode) {
      switch (mode) {
        case "Exam": return "Kiểm tra";
        case "TeamBattle": return "Đấu tổ đội";
        case "BossRaid": return "Đoàn kết";
        case "Study": return "Tự học";
        default: return mode || "—";
      }
    }

    async function copyText(text, btn) {
      try {
        await navigator.clipboard.writeText(text);
        const old = btn.textContent;
        btn.textContent = "Đã copy";
        setTimeout(() => { btn.textContent = old; }, 1200);
      } catch {
        prompt("Sao chép địa chỉ:", text);
      }
    }

    let noticeTimer = null;

    function showNotice(text, isError) {
      const el = document.getElementById("actionNotice");
      el.textContent = text;
      el.className = "notice " + (isError ? "err" : "ok");
      clearTimeout(noticeTimer);
      noticeTimer = setTimeout(() => { el.className = "notice"; }, 4000);
    }

    function statusPillClass(status) {
      if (status === "Trong phòng" || status === "Đang online") return "green";
      if (status === "Bị kick" || status === "Ngắt kết nối phòng") return "red";
      return "amber";
    }

    async function disconnectRoom(roomCode) {
      if (!confirm(`Ngắt kết nối phòng ${roomCode}? Tất cả người chơi trong phòng sẽ bị đưa ra ngoài.`)) return;
      try {
        const res = await fetch("/api/rooms/disconnect", {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ roomCode })
        });
        const data = await res.json();
        showNotice(data.message || "Đã ngắt kết nối phòng.", !data.success);
        document.addEventListener("click", (event) => {
      const kickBtn = event.target.closest(".js-kick-btn");
      if (kickBtn) {
        kickPlayer(kickBtn.dataset.playerId || "", kickBtn.dataset.playerName || "");
        return;
      }
      const disconnectBtn = event.target.closest(".js-disconnect-room-btn");
      if (disconnectBtn) {
        disconnectRoom(disconnectBtn.dataset.roomCode || "");
      }
    });

    refreshStatus();
      } catch (err) {
        showNotice("Không thể ngắt kết nối phòng.", true);
      }
    }

    async function kickPlayer(playerId, displayName) {
      if (!confirm(`Kick người chơi "${displayName}" khỏi server?`)) return;
      try {
        const res = await fetch("/api/players/kick", {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ playerId })
        });
        const data = await res.json();
        showNotice(data.message || "Đã kick người chơi.", !data.success);
        document.addEventListener("click", (event) => {
      const kickBtn = event.target.closest(".js-kick-btn");
      if (kickBtn) {
        kickPlayer(kickBtn.dataset.playerId || "", kickBtn.dataset.playerName || "");
        return;
      }
      const disconnectBtn = event.target.closest(".js-disconnect-room-btn");
      if (disconnectBtn) {
        disconnectRoom(disconnectBtn.dataset.roomCode || "");
      }
    });

    refreshStatus();
      } catch (err) {
        showNotice("Không thể kick người chơi.", true);
      }
    }

    function renderStatus(data) {
      const srv = data.server || {};
      const stats = data.stats || {};
      const rooms = data.rooms || [];
      const clients = data.clients || [];
      const activities = data.activities || [];
      const logs = data.logs || [];

      const badge = document.getElementById("serverBadge");
      badge.className = "badge";
      document.getElementById("serverStateText").textContent = "Đang chạy";
      document.getElementById("uptimeText").textContent = formatUptime(srv.uptimeSeconds);
      document.getElementById("tcpEndpoint").textContent = `${srv.bindIp || "0.0.0.0"}:${srv.tcpPort || 7777}`;
      document.getElementById("webPortText").textContent = `127.0.0.1:${srv.webPort || 7780}`;
      document.getElementById("xamppUrlText").textContent = srv.xamppApiUrl || "";

      const lanIps = srv.lanIps && srv.lanIps.length ? srv.lanIps : ["127.0.0.1"];
      document.getElementById("lanIpList").innerHTML = lanIps.map(ip => `
        <div class="ip-item">
          <span>${esc(ip)}</span>
          <button class="copy-btn" onclick="copyText('${esc(ip)}', this)">Copy IP</button>
        </div>
      `).join("");

      document.getElementById("activitySummary").textContent = `${stats.activeRooms ?? 0} phòng · ${stats.connectedClients ?? 0} client`;
      document.getElementById("activityDetails").textContent =
        `${stats.playingRooms ?? 0} phòng đang thi · ${stats.authenticatedClients ?? 0} đã xác thực · Tối đa ${srv.studentCapacity ?? 16} HS/phòng`;

      document.getElementById("roomCountBadge").textContent = `${rooms.length} phòng`;
      const roomsEl = document.getElementById("roomsContainer");
      if (!rooms.length) {
        roomsEl.className = "empty";
        roomsEl.textContent = "Chưa có phòng nào đang mở.";
      } else {
        roomsEl.className = "";
        roomsEl.innerHTML = `
          <table>
            <thead>
              <tr>
                <th>Mã</th>
                <th>Phòng & Bài học</th>
                <th>IP phòng đang chơi</th>
                <th>Trạng thái</th>
                <th>Người chơi trong phòng</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              ${rooms.map(r => `
                <tr>
                  <td><span class="pill">${esc(r.roomCode)}</span></td>
                  <td>
                    <strong>${esc(r.roomName)}</strong><br>
                    <span class="muted">${esc(r.lessonTitle)} · ${esc(modeText(r.mode))} (${r.durationSeconds}s/câu)</span>
                    <div class="muted">Tạo lúc: ${esc(r.createdAt || "—")}</div>
                  </td>
                  <td>
                    <div><strong>${esc(r.roomIp || "—")}</strong></div>
                    <div class="muted">IP Host: ${esc(r.hostIp || "—")}</div>
                  </td>
                  <td>
                    <span class="pill ${r.status === "Đang chơi" ? "green" : "amber"}">${esc(r.status)}</span>
                    <div class="muted" style="margin-top:4px;">Câu ${r.currentQuestionNumber}/${r.questionCount}</div>
                  </td>
                  <td>
                    <strong>${r.studentCount}/${r.studentCapacity} học sinh</strong>
                    <div class="players-mini">
                      ${(r.players || []).map(p => `
                        <div class="player-chip">
                          <span>
                            <strong>${p.role === "Teacher" ? "GV" : "HS"}: ${esc(p.displayName)}</strong>
                            · IP: ${esc(p.ipAddress || "—")}
                            · Join: ${esc(p.joinedAt || "—")}
                            · ${p.score}đ
                          </span>
                          <button class="danger btn-sm js-kick-btn" data-player-id="${esc(p.playerId)}" data-player-name="${esc(p.displayName)}">Kick</button>
                        </div>
                      `).join("")}
                    </div>
                  </td>
                  <td>
                    <button class="danger btn-sm js-disconnect-room-btn" data-room-code="${esc(r.roomCode)}">Ngắt kết nối phòng</button>
                  </td>
                </tr>
              `).join("")}
            </tbody>
          </table>`;
      }

      document.getElementById("clientCountBadge").textContent = `${clients.length} online`;
      const activitiesEl = document.getElementById("activitiesContainer");
      if (!activities.length) {
        activitiesEl.className = "empty";
        activitiesEl.textContent = "Chưa có dữ liệu người chơi.";
      } else {
        activitiesEl.className = "";
        activitiesEl.innerHTML = `
          <table>
            <thead>
              <tr>
                <th>Tên người chơi</th>
                <th>IP người chơi</th>
                <th>Phòng & IP phòng</th>
                <th>Thời gian join</th>
                <th>Thời gian out</th>
                <th>Trạng thái</th>
                <th>Thao tác</th>
              </tr>
            </thead>
            <tbody>
              ${activities.map(a => `
                <tr>
                  <td>
                    <strong>${esc(a.displayName)}</strong>
                    <div class="muted">${a.role === "Teacher" ? "Giáo viên" : "Học sinh"}</div>
                  </td>
                  <td>${esc(a.ipAddress || "—")}</td>
                  <td>
                    ${a.roomCode
                      ? `<span class="pill">${esc(a.roomCode)}</span><div class="muted" style="margin-top:4px;">${esc(a.roomIp || "—")}</div>`
                      : "—"}
                  </td>
                  <td>${esc(a.joinedAt || "—")}</td>
                  <td>${a.leftAt ? esc(a.leftAt) : '<span class="muted">Đang online</span>'}</td>
                  <td><span class="pill ${statusPillClass(a.status)}">${esc(a.status)}</span></td>
                  <td>
                    ${a.canKick
                      ? `<button class="danger btn-sm js-kick-btn" data-player-id="${esc(a.playerId)}" data-player-name="${esc(a.displayName)}">Kick</button>`
                      : '<span class="muted">—</span>'}
                  </td>
                </tr>
              `).join("")}
            </tbody>
          </table>`;
      }

      document.getElementById("logCountText").textContent = `${logs.length} dòng`;
      const logsBox = document.getElementById("logsBox");
      if (!logs.length) {
        logsBox.textContent = "Chưa có nhật ký.";
      } else {
        const atBottom = logsBox.scrollHeight - logsBox.scrollTop - logsBox.clientHeight < 24;
        logsBox.innerHTML = logs.map(l =>
          `<div class="log-line"><span class="log-time">[${esc(l.timestamp)}]</span><span>${esc(l.message)}</span></div>`
        ).join("");
        if (atBottom) logsBox.scrollTop = logsBox.scrollHeight;
      }

      document.getElementById("lastUpdatedText").textContent = `Cập nhật lúc ${new Date().toLocaleTimeString("vi-VN")}`;
    }

    async function refreshStatus() {
      if (serverStopped) return;
      try {
        const res = await fetch("/api/status", { cache: "no-store" });
        if (!res.ok) throw new Error(`HTTP ${res.status}`);
        const data = await res.json();
        renderStatus(data);
      } catch (err) {
        document.getElementById("serverBadge").className = "badge offline";
        document.getElementById("serverStateText").textContent = "Mất kết nối";
      }
    }

    async function checkXampp() {
      const badge = document.getElementById("xamppBadge");
      const text = document.getElementById("xamppStatusText");
      const btn = document.getElementById("checkXamppBtn");
      btn.disabled = true;
      badge.className = "badge warn";
      text.textContent = "Đang kiểm tra...";
      try {
        const res = await fetch("/api/xampp-health", { cache: "no-store" });
        const data = await res.json();
        if (data.ok) {
          badge.className = "badge";
          text.textContent = "Sẵn sàng";
        } else {
          badge.className = "badge offline";
          text.textContent = `Lỗi: ${data.message || "Không kết nối được"}`;
        }
      } catch (err) {
        badge.className = "badge offline";
        text.textContent = "Không kiểm tra được";
      } finally {
        btn.disabled = false;
      }
    }

    async function stopServer() {
      if (!confirm("Bạn có chắc muốn dừng ClassroomQuiz TCP Server?")) return;
      const btn = document.getElementById("stopServerBtn");
      btn.disabled = true;
      try {
        await fetch("/api/stop", { method: "POST" });
        serverStopped = true;
        polling = false;
        clearInterval(pollTimer);
        document.getElementById("serverBadge").className = "badge offline";
        document.getElementById("serverStateText").textContent = "Đã dừng";
      } catch {
        btn.disabled = false;
      }
    }

    function togglePolling() {
      polling = !polling;
      document.getElementById("togglePollBtn").textContent = polling ? "Tạm dừng tự làm mới" : "Bật tự làm mới";
      if (polling) {
        document.addEventListener("click", (event) => {
      const kickBtn = event.target.closest(".js-kick-btn");
      if (kickBtn) {
        kickPlayer(kickBtn.dataset.playerId || "", kickBtn.dataset.playerName || "");
        return;
      }
      const disconnectBtn = event.target.closest(".js-disconnect-room-btn");
      if (disconnectBtn) {
        disconnectRoom(disconnectBtn.dataset.roomCode || "");
      }
    });

    refreshStatus();
        pollTimer = setInterval(refreshStatus, 2000);
      } else {
        clearInterval(pollTimer);
      }
    }

    document.addEventListener("click", (event) => {
      const kickBtn = event.target.closest(".js-kick-btn");
      if (kickBtn) {
        kickPlayer(kickBtn.dataset.playerId || "", kickBtn.dataset.playerName || "");
        return;
      }
      const disconnectBtn = event.target.closest(".js-disconnect-room-btn");
      if (disconnectBtn) {
        disconnectRoom(disconnectBtn.dataset.roomCode || "");
      }
    });

    refreshStatus();
    checkXampp();
    pollTimer = setInterval(refreshStatus, 2000);
  </script>
</body>
</html>
""";
}
