using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClassroomQuiz.Server;

internal static class MessageTypes
{
    public const string Hello = "Hello";
    public const string Welcome = "Welcome";
    public const string Error = "Error";
    public const string CreateRoomRequest = "CreateRoomRequest";
    public const string CreateRoomResult = "CreateRoomResult";
    public const string JoinRoomRequest = "JoinRoomRequest";
    public const string JoinRoomResult = "JoinRoomResult";
    public const string RoomStateUpdate = "RoomStateUpdate";
    public const string LeaveRoomRequest = "LeaveRoomRequest";
    public const string PlayerDisconnected = "PlayerDisconnected";
    public const string StartGameRequest = "StartGameRequest";
    public const string StartCountdown = "StartCountdown";
    public const string QuestionStarted = "QuestionStarted";
    public const string SubmitAnswerRequest = "SubmitAnswerRequest";
    public const string AnswerResult = "AnswerResult";
    public const string QuestionEnded = "QuestionEnded";
    public const string GameEnded = "GameEnded";
    public const string StudentPersonalResult = "StudentPersonalResult";
    public const string TeacherLeaderboard = "TeacherLeaderboard";
    public const string TeamLeaderboard = "TeamLeaderboard";
    public const string AssignTeamsRequest = "AssignTeamsRequest";
    public const string TeamsAssigned = "TeamsAssigned";
    public const string BossStateUpdate = "BossStateUpdate";
    public const string BossDefeated = "BossDefeated";
    public const string BossSurvived = "BossSurvived";
    public const string EndSession = "EndSession";
    public const string RestartSession = "RestartSession";
    public const string ReturnToMenu = "ReturnToMenu";
    public const string Ping = "Ping";
    public const string Pong = "Pong";
}

internal sealed class NetworkMessage
{
    public int ProtocolVersion { get; set; } = 1;
    public string Type { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public string? RoomCode { get; set; }
    public string? RoomName { get; set; }
    public string? PlayerName { get; set; }
    public string? AuthToken { get; set; }
    public string? Role { get; set; }
    public string? Mode { get; set; }
    public string? LessonTitle { get; set; }
    public int? LessonId { get; set; }
    public int? QuestionIndex { get; set; }
    public int? AnswerIndex { get; set; }
    public string? Payload { get; set; }
    public string? Error { get; set; }
    public bool? Success { get; set; }
    public int? DurationSeconds { get; set; }
    public string? ServerAddress { get; set; }
    public int? ServerPort { get; set; }
    public string? ClientIp { get; set; }
    public string? Message { get; set; }
    public string? Data { get; set; }
    public long? AccountId { get; set; }
    public int? TeamIndex { get; set; }
    public int? TeamCount { get; set; }
}

internal sealed class RoomPayload
{
    public int SchemaVersion { get; set; }
    public string LessonTitle { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public List<QuestionDefinition>? Questions { get; set; }
}

internal sealed class QuestionDefinition
{
    public int LessonId { get; set; }
    public string LessonTitle { get; set; } = string.Empty;
    public string QuestionId { get; set; } = string.Empty;
    public int SequenceIndex { get; set; }
    public string Prompt { get; set; } = string.Empty;
    public List<string>? Options { get; set; }
    public int CorrectIndex { get; set; }
    public string Explanation { get; set; } = string.Empty;
}

internal sealed class PlayerSession
{
    public required string PlayerId { get; init; }
    public required string DisplayName { get; set; }
    public required string IpAddress { get; set; }
    public required DateTimeOffset ConnectedAt { get; init; }
    public DateTimeOffset? JoinedRoomAt { get; set; }
    public required TcpClient Client { get; init; }
    public required NetworkStream Stream { get; init; }
    public required SemaphoreSlim WriteLock { get; init; }
    public RoomSession? Room { get; set; }
    public string Role { get; set; } = "Student";
    public long AccountId { get; set; }
    public string AvatarKey { get; set; } = "A";
    public long RoomJoinSequence { get; set; }
    public int CorrectCount { get; set; }
    public long TotalAnswerTimeMilliseconds { get; set; }
    public int SubmittedCount { get; set; }
    public int Score { get; set; }
    public int TeamIndex { get; set; } = -1;
    public int CurrentAssignedQuestionIndex { get; set; } = -1;
    public bool HelloReceived { get; set; }
    public string? ActiveActivityId { get; set; }
    public string? DisconnectReason { get; set; }
}

internal sealed class PlayerActivityRecord
{
    public required string ActivityId { get; init; }
    public required string PlayerId { get; init; }
    public string DisplayName { get; set; } = "Guest";
    public string IpAddress { get; set; } = string.Empty;
    public string Role { get; set; } = "Student";
    public string RoomCode { get; set; } = string.Empty;
    public string RoomIp { get; set; } = string.Empty;
    public DateTimeOffset JoinedAt { get; set; }
    public DateTimeOffset? LeftAt { get; set; }
    public string Status { get; set; } = "Đang kết nối";
    public bool IsActive { get; set; } = true;
}

internal sealed class AnswerRecord
{
    public required int AnswerIndex { get; init; }
    public required bool IsCorrect { get; init; }
    public required long AnswerTimeMilliseconds { get; init; }
    public required int ScoreAwarded { get; init; }
}

internal sealed class RoomSession
{
    public required string RoomCode { get; init; }
    public required string RoomName { get; init; }
    public required string HostPlayerId { get; set; }
    public string HostIp { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;
    public long HostAccountId { get; init; }
    public required string Mode { get; init; }
    public required int LessonId { get; init; }
    public required int DurationSeconds { get; init; }
    public required int StudentCapacity { get; init; }
    public required string LessonTitle { get; init; }
    public required List<QuestionDefinition> Questions { get; init; }
    public required Dictionary<string, PlayerSession> Players { get; init; }
    public required SemaphoreSlim Gate { get; init; }
    public long NextStudentJoinSequence { get; set; }
    public Dictionary<string, AnswerRecord> Answers { get; } = new(StringComparer.Ordinal);
    public bool Started { get; set; }
    public bool Ended { get; set; }
    public bool QuestionActive { get; set; }
    public int CurrentQuestionIndex { get; set; } = -1;
    public long CurrentQuestionStartedUnixMs { get; set; }
    public long CurrentQuestionEndsUnixMs { get; set; }
    public int TeamCount { get; init; }
    public Dictionary<int, List<string>> Teams { get; } = new();
    public Dictionary<int, List<QuestionDefinition>> TeamQuestions { get; } = new();
    public Dictionary<int, int> TeamScores { get; } = new();
    public Dictionary<string, Queue<int>> PlayerQuestionQueues { get; } = new(StringComparer.Ordinal);
    public double BossCurrentHpPercent { get; set; } = 100d;
    public const double BossMaxHpPercent = 100d;
    public string BossName { get; set; } = "Boss Kiến Thức";
    public bool BossDefeated { get; set; }
    public List<string> RecentCombatLog { get; } = new();
    public CancellationTokenSource GameCancellation { get; } = new();
}

internal sealed class TcpGameServer
{
    private const int ProtocolVersion = 1;
    private const int MaximumMessageBytes = 1_048_576;
    private const string RoomAlphabet = "ABCDEFGHJKLMNPRSTUVWXYZ23456789";
    private readonly TcpListener _listener;
    private readonly IPAddress _bindIp;
    private readonly int _port;
    private readonly int _studentCapacity;
    private readonly DateTimeOffset _startedAtUtc = DateTimeOffset.UtcNow;
    private readonly ConcurrentDictionary<string, RoomSession> _rooms = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, PlayerSession> _sessions = new(StringComparer.Ordinal);
    private readonly object _activityLock = new();
    private readonly List<PlayerActivityRecord> _activityHistory = new();
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        MaxDepth = 24
    };

    public TcpGameServer(IPAddress ipAddress, int port, int studentCapacity)
    {
        _bindIp = ipAddress;
        _port = port;
        _listener = new TcpListener(ipAddress, port);
        _studentCapacity = Math.Clamp(studentCapacity, 1, 16);
    }

    public async Task StartAsync(CancellationToken cancellationToken, Action? onStarted = null)
    {
        _listener.Start();
        Console.WriteLine($"TCP server listening on {_listener.LocalEndpoint}; capacity {_studentCapacity} students per room.");
        onStarted?.Invoke();
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var client = await _listener.AcceptTcpClientAsync(cancellationToken).ConfigureAwait(false);
                client.NoDelay = true;
                _ = HandleClientAsync(client);
            }
        }
        catch (OperationCanceledException)
        {
            Console.WriteLine("Server shutdown requested.");
        }
        catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
        {
        }
        finally
        {
            _listener.Stop();
            foreach (var session in _sessions.Values)
            {
                session.Client.Close();
            }
            Console.WriteLine("TCP server stopped.");
        }
    }

    private async Task HandleClientAsync(TcpClient client)
    {
        var remoteIp = ExtractRemoteIp(client);
        var connectedAt = DateTimeOffset.Now;
        var session = new PlayerSession
        {
            PlayerId = Guid.NewGuid().ToString("N"),
            DisplayName = "Guest",
            IpAddress = remoteIp,
            ConnectedAt = connectedAt,
            Client = client,
            Stream = client.GetStream(),
            WriteLock = new SemaphoreSlim(1, 1)
        };
        _sessions[session.PlayerId] = session;
        TrackSessionConnected(session);
        Console.WriteLine($"Client connected from {remoteIp} (id={session.PlayerId[..8]}).");

        try
        {
            while (client.Connected)
            {
                var message = await ReadMessageAsync(session.Stream).ConfigureAwait(false);
                if (message == null)
                {
                    break;
                }

                if (message.ProtocolVersion != ProtocolVersion)
                {
                    await SendErrorAsync(session, message, $"Phiên bản giao thức không hỗ trợ: {message.ProtocolVersion}.").ConfigureAwait(false);
                    break;
                }

                await ProcessMessageAsync(session, message).ConfigureAwait(false);
            }
        }
        catch (IOException exception)
        {
            Console.WriteLine($"Client {session.DisplayName} disconnected: {exception.Message}");
        }
        catch (SocketException exception)
        {
            Console.WriteLine($"Client socket error: {exception.Message}");
        }
        catch (JsonException exception)
        {
            Console.WriteLine($"Client sent invalid JSON: {exception.Message}");
            try
            {
                await SendAsync(session, new NetworkMessage { Type = MessageTypes.Error, Error = "JSON không hợp lệ." }).ConfigureAwait(false);
            }
            catch
            {
            }
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Client handler error: {exception}");
            try
            {
                await SendAsync(session, new NetworkMessage { Type = MessageTypes.Error, Error = "Lỗi xử lý yêu cầu trên server." }).ConfigureAwait(false);
            }
            catch
            {
            }
        }
        finally
        {
            await DisconnectAsync(session).ConfigureAwait(false);
        }
    }

    private async Task ProcessMessageAsync(PlayerSession session, NetworkMessage message)
    {
        if (message.Type == MessageTypes.Hello)
        {
            if (string.IsNullOrWhiteSpace(message.AuthToken))
            {
                await SendAsync(session, new NetworkMessage
                {
                    Type = MessageTypes.Welcome,
                    RequestId = message.RequestId,
                    ProtocolVersion = ProtocolVersion,
                    Success = false,
                    Error = "Hãy đăng nhập bằng tài khoản ClassroomQuiz trước khi kết nối."
                }).ConfigureAwait(false);
                return;
            }

            var account = await DatabaseApi.VerifyTokenAsync(message.AuthToken).ConfigureAwait(false);
            if (account == null)
            {
                await SendAsync(session, new NetworkMessage
                {
                    Type = MessageTypes.Welcome,
                    RequestId = message.RequestId,
                    ProtocolVersion = ProtocolVersion,
                    Success = false,
                    Error = "Phiên đăng nhập không hợp lệ hoặc XAMPP API chưa chạy."
                }).ConfigureAwait(false);
                return;
            }

            session.HelloReceived = true;
            session.AccountId = account.AccountId;
            session.DisplayName = NormalizeName(account.DisplayName);
            session.AvatarKey = NormalizeAvatar(account.AvatarKey);
            if (TryNormalizeLanIpv4(message.ClientIp, out var clientIpv4)
                && (!TryNormalizeLanIpv4(session.IpAddress, out _) || session.IpAddress == "127.0.0.1"))
            {
                session.IpAddress = clientIpv4;
            }
            UpdateActivityIdentity(session);
            await SendAsync(session, new NetworkMessage
            {
                Type = MessageTypes.Welcome,
                RequestId = message.RequestId,
                ProtocolVersion = ProtocolVersion,
                Success = true,
                Message = $"Xin chào {session.DisplayName}.",
                Data = SerializeData(new { playerId = session.PlayerId, accountId = session.AccountId, displayName = session.DisplayName })
            }).ConfigureAwait(false);
            return;
        }

        if (!session.HelloReceived)
        {
            await SendErrorAsync(session, message, "Hãy gửi Hello trước khi sử dụng server.").ConfigureAwait(false);
            return;
        }

        switch (message.Type)
        {
            case MessageTypes.CreateRoomRequest:
                await CreateRoomAsync(session, message).ConfigureAwait(false);
                break;
            case MessageTypes.JoinRoomRequest:
                await JoinRoomAsync(session, message).ConfigureAwait(false);
                break;
            case MessageTypes.LeaveRoomRequest:
                await LeaveRoomAsync(session, message).ConfigureAwait(false);
                break;
            case MessageTypes.StartGameRequest:
                await StartGameAsync(session, message).ConfigureAwait(false);
                break;
            case MessageTypes.AssignTeamsRequest:
                await AssignTeamsAsync(session, message).ConfigureAwait(false);
                break;
            case MessageTypes.SubmitAnswerRequest:
                await SubmitAnswerAsync(session, message).ConfigureAwait(false);
                break;
            case MessageTypes.EndSession:
                await EndSessionAsync(session, message).ConfigureAwait(false);
                break;
            case MessageTypes.RestartSession:
                await RestartSessionAsync(session, message).ConfigureAwait(false);
                break;
            case MessageTypes.Ping:
                await SendAsync(session, new NetworkMessage { Type = MessageTypes.Pong, RequestId = message.RequestId }).ConfigureAwait(false);
                break;
            default:
                await SendErrorAsync(session, message, $"Loại message không được hỗ trợ: {message.Type}.").ConfigureAwait(false);
                break;
        }
    }

    private async Task CreateRoomAsync(PlayerSession session, NetworkMessage message)
    {
        if (session.Room != null)
        {
            await SendCreateResultAsync(session, message, false, "Hãy rời phòng hiện tại trước khi tạo phòng mới.").ConfigureAwait(false);
            return;
        }

        var lessonId = message.LessonId ?? 0;
        var duration = message.DurationSeconds ?? 0;
        var mode = NormalizeMode(message.Mode);
        var teamCount = message.TeamCount ?? 2;
        if (lessonId < 1 || lessonId > 42)
        {
            await SendCreateResultAsync(session, message, false, "Bài học không hợp lệ.").ConfigureAwait(false);
            return;
        }
        if (duration is not (5 or 10 or 15 or 20))
        {
            await SendCreateResultAsync(session, message, false, "Thời gian mỗi câu phải là 5, 10, 15 hoặc 20 giây.").ConfigureAwait(false);
            return;
        }
        if (mode == null)
        {
            await SendCreateResultAsync(session, message, false, "Chế độ phòng không hợp lệ.").ConfigureAwait(false);
            return;
        }
        if (mode == "TeamBattle" && teamCount is < 2 or > 4)
        {
            await SendCreateResultAsync(session, message, false, "Đấu tổ đội cần chọn từ 2 đến 4 đội.").ConfigureAwait(false);
            return;
        }
        if (string.IsNullOrWhiteSpace(message.Payload) || Encoding.UTF8.GetByteCount(message.Payload) > MaximumMessageBytes / 2)
        {
            await SendCreateResultAsync(session, message, false, "Bộ câu hỏi trống hoặc quá lớn.").ConfigureAwait(false);
            return;
        }

        RoomPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<RoomPayload>(message.Payload, _jsonOptions);
        }
        catch (JsonException)
        {
            payload = null;
        }
        if (payload?.Questions == null || payload.Questions.Count is < 2 or > 20 || string.IsNullOrWhiteSpace(payload.LessonTitle))
        {
            await SendCreateResultAsync(session, message, false, "Bài học cần có tên và từ 2 đến 20 câu hợp lệ.").ConfigureAwait(false);
            return;
        }

        var questionError = ValidateQuestions(payload.Questions);
        if (questionError != null)
        {
            await SendCreateResultAsync(session, message, false, questionError).ConfigureAwait(false);
            return;
        }

        if (session.Room != null)
        {
            await SendCreateResultAsync(session, message, false, "Hãy rời phòng hiện tại trước khi tạo phòng mới.").ConfigureAwait(false);
            return;
        }

        RoomSession? room = null;
        for (var attempt = 0; attempt < 20; attempt++)
        {
            var roomCode = GenerateRoomCode();
            var candidate = new RoomSession
            {
                RoomCode = roomCode,
                RoomName = NormalizeRoomName(message.RoomName, payload.LessonTitle),
                HostPlayerId = session.PlayerId,
                HostIp = session.IpAddress,
                CreatedAt = DateTimeOffset.Now,
                HostAccountId = session.AccountId,
                Mode = mode,
                LessonId = lessonId,
                DurationSeconds = duration,
                StudentCapacity = _studentCapacity,
                LessonTitle = payload.LessonTitle.Trim(),
                Questions = payload.Questions.OrderBy(q => q.SequenceIndex).Select(CloneQuestion).ToList(),
                TeamCount = mode == "TeamBattle" ? teamCount : 0,
                Players = new Dictionary<string, PlayerSession>(StringComparer.Ordinal),
                Gate = new SemaphoreSlim(1, 1)
            };

            await candidate.Gate.WaitAsync().ConfigureAwait(false);
            candidate.Players[session.PlayerId] = session;
            session.Room = candidate;
            session.Role = "Teacher";
            session.RoomJoinSequence = 0;
            candidate.Gate.Release();
            if (_rooms.TryAdd(roomCode, candidate))
            {
                room = candidate;
                break;
            }

            session.Room = null;
            session.Role = "Student";
            candidate.Gate.Dispose();
        }

        if (room == null)
        {
            await SendCreateResultAsync(session, message, false, "Không thể tạo mã phòng lúc này. Hãy thử lại.").ConfigureAwait(false);
            return;
        }

        Console.WriteLine($"Room {room.RoomCode} created by {session.DisplayName} ({room.Mode}, lesson {room.LessonId}).");
        session.JoinedRoomAt = DateTimeOffset.Now;
        TrackJoinedRoom(session, room);
        await BroadcastRoomStateAsync(room).ConfigureAwait(false);
        await SendCreateResultAsync(session, message, true, $"Phòng {room.RoomCode} đã được tạo.", room.RoomCode).ConfigureAwait(false);
    }

    private async Task JoinRoomAsync(PlayerSession session, NetworkMessage message)
    {
        var roomCode = (message.RoomCode ?? string.Empty).Trim().ToUpperInvariant();
        if (roomCode.Length != 6 || roomCode.Any(c => !RoomAlphabet.Contains(c)))
        {
            await SendJoinResultAsync(session, message, false, "Mã phòng phải gồm 6 ký tự hợp lệ.").ConfigureAwait(false);
            return;
        }
        if (!_rooms.TryGetValue(roomCode, out var room))
        {
            await SendJoinResultAsync(session, message, false, "Không tìm thấy phòng. Kiểm tra lại mã phòng.").ConfigureAwait(false);
            return;
        }
        if (room.Started || room.Ended)
        {
            await SendJoinResultAsync(session, message, false, "Phòng đã bắt đầu hoặc đã kết thúc.").ConfigureAwait(false);
            return;
        }

        if (session.Room != null && !ReferenceEquals(session.Room, room))
        {
            await LeaveRoomAsync(session, message).ConfigureAwait(false);
        }

        string? failure = null;
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (room.Started || room.Ended)
            {
                failure = "Phòng đã bắt đầu hoặc đã kết thúc.";
            }
            else if (!room.Players.ContainsKey(session.PlayerId) && room.Players.Values.Count(p => p.Role != "Teacher") >= room.StudentCapacity)
            {
                failure = $"Phòng đã đủ {room.StudentCapacity} học sinh.";
            }
            else
            {
                session.Room = room;
                session.Role = "Student";
                session.RoomJoinSequence = ++room.NextStudentJoinSequence;
                room.Players[session.PlayerId] = session;
            }
        }
        finally
        {
            room.Gate.Release();
        }

        if (failure != null)
        {
            await SendJoinResultAsync(session, message, false, failure).ConfigureAwait(false);
            return;
        }

        Console.WriteLine($"{session.DisplayName} joined room {room.RoomCode}.");
        session.JoinedRoomAt = DateTimeOffset.Now;
        TrackJoinedRoom(session, room);
        await BroadcastRoomStateAsync(room).ConfigureAwait(false);
        await SendJoinResultAsync(session, message, true, $"Đã tham gia phòng {room.RoomCode}.", room.RoomCode).ConfigureAwait(false);
    }

    private async Task LeaveRoomAsync(PlayerSession session, NetworkMessage message)
    {
        var room = session.Room;
        if (room == null)
        {
            return;
        }

        var roomEmpty = false;
        var leftAt = DateTimeOffset.Now;
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            room.Players.Remove(session.PlayerId);
            room.Answers.Remove(session.PlayerId);
            session.Room = null;
            session.Role = "Student";
            session.JoinedRoomAt = null;

            if (room.Players.Count == 0)
            {
                roomEmpty = true;
            }
            else if (room.HostPlayerId == session.PlayerId)
            {
                var nextHost = room.Players.Values.First();
                room.HostPlayerId = nextHost.PlayerId;
                room.HostIp = nextHost.IpAddress;
                nextHost.Role = "Teacher";
            }
        }
        finally
        {
            room.Gate.Release();
        }

        MarkActivityLeft(session, leftAt, session.DisconnectReason ?? "Đã rời phòng", keepActiveIfConnected: session.DisconnectReason == null);

        if (roomEmpty)
        {
            RemoveRoom(room);
            return;
        }

        var disconnected = new NetworkMessage
        {
            Type = MessageTypes.PlayerDisconnected,
            RoomCode = room.RoomCode,
            Message = $"{session.DisplayName} đã rời phòng.",
            Data = SerializeData(new { playerId = session.PlayerId, displayName = session.DisplayName })
        };
        await BroadcastAsync(room, disconnected).ConfigureAwait(false);
        await BroadcastRoomStateAsync(room).ConfigureAwait(false);
        if (room.Started && !room.Ended)
        {
            await SendTeacherLeaderboardAsync(room).ConfigureAwait(false);
        }
    }

    private async Task StartGameAsync(PlayerSession session, NetworkMessage message)
    {
        var room = session.Room;
        if (room == null)
        {
            await SendErrorAsync(session, message, "Bạn chưa ở trong phòng.").ConfigureAwait(false);
            return;
        }

        string? failure = null;
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (room.HostPlayerId != session.PlayerId || session.Role != "Teacher")
            {
                failure = "Chỉ giáo viên của phòng mới được bắt đầu.";
            }
            else if (room.Started)
            {
                failure = "Phòng đã bắt đầu.";
            }
            else if (room.Players.Values.Count(player => player.Role != "Teacher") < 2)
            {
                failure = "Cần ít nhất 2 học sinh cùng giáo viên trong phòng mới có thể bắt đầu.";
            }
            else if (room.Questions.Count is < 2 or > 20)
            {
                failure = "Phòng không có đủ câu hỏi hợp lệ.";
            }
            else if (room.Mode == "TeamBattle" && room.Players.Values.Count(player => player.Role != "Teacher") < room.TeamCount * 2)
            {
                failure = $"Đấu tổ đội cần ít nhất {room.TeamCount * 2} học sinh để mỗi tổ có từ 2 thành viên.";
            }
            else
            {
                if (room.Mode == "TeamBattle")
                {
                    AssignTeamsBalanced(room);
                }
                room.Started = true;
                room.Ended = false;
                room.CurrentQuestionIndex = -1;
                foreach (var player in room.Players.Values)
                {
                    player.CorrectCount = 0;
                    player.TotalAnswerTimeMilliseconds = 0;
                    player.SubmittedCount = 0;
                    player.Score = 0;
                    player.CurrentAssignedQuestionIndex = -1;
                }
            }
        }
        finally
        {
            room.Gate.Release();
        }

        if (failure != null)
        {
            await SendErrorAsync(session, message, failure).ConfigureAwait(false);
            return;
        }

        await BroadcastRoomStateAsync(room).ConfigureAwait(false);
        await BroadcastCountdownAndStartAsync(room).ConfigureAwait(false);
    }

    private async Task AssignTeamsAsync(PlayerSession session, NetworkMessage message)
    {
        var room = session.Room;
        if (room == null || room.Mode != "TeamBattle")
        {
            await SendErrorAsync(session, message, "Phòng hiện tại không phải chế độ Đấu tổ đội.").ConfigureAwait(false);
            return;
        }

        if (session.Role != "Teacher" || room.HostPlayerId != session.PlayerId || room.Started)
        {
            await SendErrorAsync(session, message, "Chỉ giáo viên có thể chia đội trước khi bắt đầu.").ConfigureAwait(false);
            return;
        }

        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            AssignTeamsBalanced(room);
        }
        finally
        {
            room.Gate.Release();
        }

        await BroadcastRoomStateAsync(room).ConfigureAwait(false);
        await BroadcastAsync(room, new NetworkMessage
        {
            Type = MessageTypes.TeamsAssigned,
            RoomCode = room.RoomCode,
            TeamCount = room.TeamCount,
            Message = "Đã chia đội ngẫu nhiên, cân bằng."
        }).ConfigureAwait(false);
    }

    private static void AssignTeamsBalanced(RoomSession room)
    {
        room.Teams.Clear();
        room.TeamScores.Clear();
        for (var teamIndex = 0; teamIndex < room.TeamCount; teamIndex++)
        {
            room.Teams[teamIndex] = new List<string>();
            room.TeamScores[teamIndex] = 0;
        }

        var students = room.Players.Values
            .Where(player => player.Role != "Teacher")
            .OrderBy(_ => Random.Shared.Next())
            .ToArray();
        for (var index = 0; index < students.Length; index++)
        {
            var teamIndex = index % room.TeamCount;
            students[index].TeamIndex = teamIndex;
            room.Teams[teamIndex].Add(students[index].PlayerId);
        }
    }

    private async Task RestartSessionAsync(PlayerSession session, NetworkMessage message)
    {
        var room = session.Room;
        if (room == null)
        {
            await SendErrorAsync(session, message, "Bạn chưa ở trong phòng.").ConfigureAwait(false);
            return;
        }

        string? failure = null;
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (room.HostPlayerId != session.PlayerId || session.Role != "Teacher")
            {
                failure = "Chỉ giáo viên của phòng mới được chơi lại.";
            }
            else if (!room.Ended || !room.Started)
            {
                failure = "Chỉ có thể chơi lại sau khi buổi học kết thúc.";
            }
            else if (room.Players.Values.Count(player => player.Role != "Teacher") < 2)
            {
                failure = "Cần ít nhất 2 học sinh vẫn ở trong phòng để chơi lại.";
            }
            else
            {
                room.Started = true;
                room.Ended = false;
                room.QuestionActive = false;
                room.CurrentQuestionIndex = -1;
                room.Answers.Clear();
                if (room.Mode == "TeamBattle")
                {
                    AssignTeamsBalanced(room);
                }
                if (room.Mode == "BossRaid")
                {
                    room.BossCurrentHpPercent = RoomSession.BossMaxHpPercent;
                    room.BossDefeated = false;
                    room.RecentCombatLog.Clear();
                }
                foreach (var player in room.Players.Values)
                {
                    player.CorrectCount = 0;
                    player.TotalAnswerTimeMilliseconds = 0;
                    player.SubmittedCount = 0;
                    player.Score = 0;
                }
            }
        }
        finally
        {
            room.Gate.Release();
        }

        if (failure != null)
        {
            await SendErrorAsync(session, message, failure).ConfigureAwait(false);
            return;
        }

        await BroadcastRoomStateAsync(room).ConfigureAwait(false);
        await BroadcastCountdownAndStartAsync(room).ConfigureAwait(false);
    }

    private async Task BroadcastCountdownAndStartAsync(RoomSession room)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var countdown = new NetworkMessage
        {
            Type = MessageTypes.StartCountdown,
            RoomCode = room.RoomCode,
            RoomName = room.RoomName,
            Data = SerializeData(new
            {
                seconds = 3,
                roomCode = room.RoomCode,
                roomName = room.RoomName,
                lessonId = room.LessonId,
                lessonTitle = room.LessonTitle,
                mode = room.Mode,
                serverNowUnixMs = now,
                startAtUnixMs = now + 3000
            })
        };
        await BroadcastAsync(room, countdown).ConfigureAwait(false);
        _ = RunGameAsync(room);
    }

    private async Task RunGameAsync(RoomSession room)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(3), room.GameCancellation.Token).ConfigureAwait(false);

            if (room.Mode == "TeamBattle")
            {
                await RunTeamBattleGameAsync(room).ConfigureAwait(false);
                return;
            }
            if (room.Mode == "BossRaid")
            {
                await RunBossRaidGameAsync(room).ConfigureAwait(false);
                return;
            }

            for (var index = 0; index < room.Questions.Count; index++)
            {
                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                await room.Gate.WaitAsync(room.GameCancellation.Token).ConfigureAwait(false);
                try
                {
                    if (!room.Started || room.Ended)
                    {
                        return;
                    }
                    room.CurrentQuestionIndex = index;
                    room.CurrentQuestionStartedUnixMs = now;
                    room.CurrentQuestionEndsUnixMs = now + room.DurationSeconds * 1000L;
                    room.QuestionActive = true;
                    room.Answers.Clear();
                }
                finally
                {
                    room.Gate.Release();
                }

                var question = room.Questions[index];
                var questionStarted = new NetworkMessage
                {
                    Type = MessageTypes.QuestionStarted,
                    RoomCode = room.RoomCode,
                    RoomName = room.RoomName,
                    QuestionIndex = index,
                    LessonId = room.LessonId,
                    LessonTitle = room.LessonTitle,
                    Mode = room.Mode,
                    DurationSeconds = room.DurationSeconds,
                    Data = SerializeData(new
                    {
                        questionId = question.QuestionId,
                        sequenceIndex = question.SequenceIndex,
                        prompt = question.Prompt,
                        options = question.Options,
                        questionCount = room.Questions.Count,
                        serverNowUnixMs = now,
                        endsAtUnixMs = now + room.DurationSeconds * 1000L
                    })
                };
                await BroadcastAsync(room, questionStarted).ConfigureAwait(false);
                await SendTeacherLeaderboardAsync(room).ConfigureAwait(false);

                var waitMilliseconds = Math.Max(0, (int)Math.Min(int.MaxValue, room.CurrentQuestionEndsUnixMs - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
                await Task.Delay(waitMilliseconds, room.GameCancellation.Token).ConfigureAwait(false);
                await EndQuestionAsync(room, question, index).ConfigureAwait(false);
                await Task.Delay(TimeSpan.FromSeconds(3), room.GameCancellation.Token).ConfigureAwait(false);
            }

            await EndGameAsync(room).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            Console.WriteLine($"Game loop for room {room.RoomCode} failed: {exception}");
            await BroadcastAsync(room, new NetworkMessage { Type = MessageTypes.Error, Error = "Có lỗi khi chạy phòng. Hãy thử tạo phòng mới." }).ConfigureAwait(false);
        }
    }

    private async Task RunTeamBattleGameAsync(RoomSession room)
    {
        DistributeQuestionsToTeams(room);
        var rounds = room.TeamQuestions.Count == 0 ? 0 : room.TeamQuestions.Values.Max(questions => questions.Count);
        for (var round = 0; round < rounds; round++)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            await room.Gate.WaitAsync(room.GameCancellation.Token).ConfigureAwait(false);
            try
            {
                if (!room.Started || room.Ended) return;
                room.CurrentQuestionIndex = round;
                room.CurrentQuestionStartedUnixMs = now;
                room.CurrentQuestionEndsUnixMs = now + room.DurationSeconds * 1000L;
                room.QuestionActive = true;
                room.Answers.Clear();
            }
            finally { room.Gate.Release(); }

            foreach (var pair in room.Teams)
            {
                if (!room.TeamQuestions.TryGetValue(pair.Key, out var questions) || round >= questions.Count) continue;
                var question = questions[round];
                foreach (var playerId in pair.Value)
                {
                    if (!room.Players.TryGetValue(playerId, out var player)) continue;
                    player.CurrentAssignedQuestionIndex = room.Questions.FindIndex(candidate => candidate.QuestionId == question.QuestionId);
                    await SendAsync(player, CreateQuestionStarted(room, question, round, questions.Count, now, pair.Key)).ConfigureAwait(false);
                }
            }

            await SendTeamQuestionToTeacherAsync(room, round, rounds, now).ConfigureAwait(false);
            await SendTeamLeaderboardAsync(room).ConfigureAwait(false);
            await WaitForQuestionEndAsync(room).ConfigureAwait(false);
            await EndQuestionAsync(room, room.Questions[0], round).ConfigureAwait(false);
            await Task.Delay(TimeSpan.FromSeconds(3), room.GameCancellation.Token).ConfigureAwait(false);
        }
        await EndGameAsync(room).ConfigureAwait(false);
    }

    private async Task RunBossRaidGameAsync(RoomSession room)
    {
        await room.Gate.WaitAsync(room.GameCancellation.Token).ConfigureAwait(false);
        try
        {
            room.BossCurrentHpPercent = RoomSession.BossMaxHpPercent;
            room.BossDefeated = false;
            room.RecentCombatLog.Clear();
            DistributeQuestionsToPlayers(room);
        }
        finally { room.Gate.Release(); }

        await BroadcastBossStateAsync(room, "Boss xuất hiện! Cả lớp hãy hợp sức!").ConfigureAwait(false);
        var rounds = room.PlayerQuestionQueues.Count == 0 ? 0 : room.PlayerQuestionQueues.Values.Max(queue => queue.Count);
        for (var round = 0; round < rounds; round++)
        {
            if (room.BossDefeated) break;
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            await room.Gate.WaitAsync(room.GameCancellation.Token).ConfigureAwait(false);
            try
            {
                if (!room.Started || room.Ended) return;
                room.CurrentQuestionIndex = round;
                room.CurrentQuestionStartedUnixMs = now;
                room.CurrentQuestionEndsUnixMs = now + room.DurationSeconds * 1000L;
                room.QuestionActive = true;
                room.Answers.Clear();
            }
            finally { room.Gate.Release(); }

            foreach (var pair in room.PlayerQuestionQueues)
            {
                if (pair.Value.Count == 0 || !room.Players.TryGetValue(pair.Key, out var player)) continue;
                var assignedIndex = pair.Value.Dequeue();
                player.CurrentAssignedQuestionIndex = assignedIndex;
                await SendAsync(player, CreateQuestionStarted(room, room.Questions[assignedIndex], round, rounds, now, -1)).ConfigureAwait(false);
            }

            await SendBossQuestionToTeacherAsync(room, round, rounds, now).ConfigureAwait(false);
            await BroadcastBossStateAsync(room, $"Lượt {round + 1}/{rounds}").ConfigureAwait(false);
            await WaitForQuestionEndAsync(room).ConfigureAwait(false);
            await EndQuestionAsync(room, room.Questions[0], round).ConfigureAwait(false);
            if (room.BossDefeated) break;
            await Task.Delay(TimeSpan.FromSeconds(2), room.GameCancellation.Token).ConfigureAwait(false);
        }

        await BroadcastAsync(room, new NetworkMessage
        {
            Type = room.BossDefeated ? MessageTypes.BossDefeated : MessageTypes.BossSurvived,
            RoomCode = room.RoomCode,
            Message = room.BossDefeated ? "Cả lớp đã hạ gục Boss Kiến Thức!" : $"Boss sống sót với {room.BossCurrentHpPercent:F1}% HP.",
            Data = SerializeData(new { bossName = room.BossName, hpPercent = room.BossCurrentHpPercent, defeated = room.BossDefeated })
        }).ConfigureAwait(false);
        await EndGameAsync(room).ConfigureAwait(false);
    }

    private static NetworkMessage CreateQuestionStarted(RoomSession room, QuestionDefinition question, int round, int questionCount, long now, int teamIndex)
    {
        return new NetworkMessage
        {
            Type = MessageTypes.QuestionStarted,
            RoomCode = room.RoomCode,
            RoomName = room.RoomName,
            QuestionIndex = round,
            LessonId = room.LessonId,
            LessonTitle = room.LessonTitle,
            Mode = room.Mode,
            DurationSeconds = room.DurationSeconds,
            TeamIndex = teamIndex >= 0 ? teamIndex : null,
            TeamCount = room.TeamCount > 0 ? room.TeamCount : null,
            Data = SerializeData(new
            {
                questionId = question.QuestionId,
                sequenceIndex = question.SequenceIndex,
                prompt = question.Prompt,
                options = question.Options,
                questionCount,
                serverNowUnixMs = now,
                endsAtUnixMs = now + room.DurationSeconds * 1000L,
                teamIndex,
                teamCount = room.TeamCount,
                bossHpPercent = room.BossCurrentHpPercent,
                bossName = room.BossName
            })
        };
    }

    private async Task SendTeamQuestionToTeacherAsync(RoomSession room, int round, int rounds, long now)
    {
        var teacher = room.Players.Values.FirstOrDefault(player => player.Role == "Teacher");
        if (teacher == null) return;
        var placeholder = new QuestionDefinition { QuestionId = "team-dashboard", Prompt = "Các tổ đang nhận các câu hỏi khác nhau.", Options = new List<string> { "Theo dõi bảng điểm tổ", "", "", "" } };
        await SendAsync(teacher, CreateQuestionStarted(room, placeholder, round, rounds, now, -1)).ConfigureAwait(false);
    }

    private async Task SendBossQuestionToTeacherAsync(RoomSession room, int round, int rounds, long now)
    {
        var teacher = room.Players.Values.FirstOrDefault(player => player.Role == "Teacher");
        if (teacher == null) return;
        var placeholder = new QuestionDefinition { QuestionId = "boss-dashboard", Prompt = "Cả lớp đang cùng chiến đấu với Boss Kiến Thức.", Options = new List<string> { "Theo dõi thanh HP Boss", "", "", "" } };
        await SendAsync(teacher, CreateQuestionStarted(room, placeholder, round, rounds, now, -1)).ConfigureAwait(false);
    }

    private async Task WaitForQuestionEndAsync(RoomSession room)
    {
        while (true)
        {
            if (room.Mode == "BossRaid" && room.BossDefeated) return;
            var waitMilliseconds = room.CurrentQuestionEndsUnixMs - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (waitMilliseconds <= 0) return;
            await Task.Delay((int)Math.Min(250, waitMilliseconds), room.GameCancellation.Token).ConfigureAwait(false);
        }
    }

    private static void DistributeQuestionsToTeams(RoomSession room)
    {
        room.TeamQuestions.Clear();
        var shuffled = room.Questions.OrderBy(_ => Random.Shared.Next()).ToArray();
        for (var teamIndex = 0; teamIndex < room.TeamCount; teamIndex++)
        {
            room.TeamQuestions[teamIndex] = new List<QuestionDefinition>();
        }
        if (shuffled.Length == 0 || room.TeamCount <= 0) return;

        // Ensure every team gets at least one question even when questionCount < teamCount
        if (shuffled.Length < room.TeamCount)
        {
            for (var teamIndex = 0; teamIndex < room.TeamCount; teamIndex++)
            {
                room.TeamQuestions[teamIndex].Add(shuffled[teamIndex % shuffled.Length]);
            }
            return;
        }

        for (var index = 0; index < shuffled.Length; index++)
        {
            room.TeamQuestions[index % room.TeamCount].Add(shuffled[index]);
        }
    }

    private static void DistributeQuestionsToPlayers(RoomSession room)
    {
        room.PlayerQuestionQueues.Clear();
        var students = room.Players.Values.Where(player => player.Role != "Teacher").OrderBy(player => player.RoomJoinSequence).ToArray();
        foreach (var student in students) room.PlayerQuestionQueues[student.PlayerId] = new Queue<int>();
        var questionIndexes = Enumerable.Range(0, room.Questions.Count).OrderBy(_ => Random.Shared.Next()).ToArray();
        for (var index = 0; index < questionIndexes.Length; index++) room.PlayerQuestionQueues[students[index % students.Length].PlayerId].Enqueue(questionIndexes[index]);
    }

    private async Task EndQuestionAsync(RoomSession room, QuestionDefinition question, int questionIndex)
    {
        PlayerSession[] players;
        int answeredCount;
        int correctCount;
        Dictionary<string, AnswerRecord> answers;
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!room.Started || room.CurrentQuestionIndex != questionIndex)
            {
                return;
            }

            room.QuestionActive = false;
            players = room.Players.Values.ToArray();
            answers = new Dictionary<string, AnswerRecord>(room.Answers, StringComparer.Ordinal);
            answeredCount = answers.Count;
            correctCount = answers.Values.Count(answer => answer.IsCorrect);
        }
        finally
        {
            room.Gate.Release();
        }

        foreach (var player in players)
        {
            var data = new
            {
                answeredCount,
                correctCount = player.Role == "Teacher" ? correctCount : (int?)null,
                incorrectCount = player.Role == "Teacher" ? answeredCount - correctCount : (int?)null,
                answerReveal = room.Mode == "Study" ? new { correctIndex = question.CorrectIndex, explanation = question.Explanation } : null,
                points = players.Where(student => student.Role != "Teacher").Select(student => new
                {
                    playerId = student.PlayerId,
                    displayName = student.DisplayName,
                    avatarKey = student.AvatarKey,
                    pointsAwarded = answers.TryGetValue(student.PlayerId, out var answer) ? answer.ScoreAwarded : 0
                }).ToArray()
            };
            await SendAsync(player, new NetworkMessage
            {
                Type = MessageTypes.QuestionEnded,
                RoomCode = room.RoomCode,
                QuestionIndex = questionIndex,
                Mode = room.Mode,
                Data = SerializeData(data)
            }).ConfigureAwait(false);
        }
    }

    private async Task SubmitAnswerAsync(PlayerSession session, NetworkMessage message)
    {
        var room = session.Room;
        if (room == null)
        {
            await SendAnswerResultAsync(session, message, false, "Bạn chưa ở trong phòng.").ConfigureAwait(false);
            return;
        }

        var answerIndex = message.AnswerIndex ?? -1;
        var questionIndex = message.QuestionIndex ?? -1;
        string? failure = null;
        bool isCorrect = false;
        long answerTime = 0;
        int scoreAwarded = 0;
        int totalScore = 0;
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (session.Role == "Teacher")
            {
                failure = "Giáo viên theo dõi buổi học và không tham gia trả lời câu hỏi.";
            }
            else if (!room.Started || room.Ended || !room.QuestionActive || questionIndex != room.CurrentQuestionIndex
                || DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() >= room.CurrentQuestionEndsUnixMs)
            {
                failure = "Câu hỏi đã kết thúc hoặc không còn hiệu lực.";
            }
            else if (room.Mode == "BossRaid" && room.BossDefeated)
            {
                failure = "Boss đã bị hạ gục.";
            }
            else if (answerIndex < 0 || answerIndex > 3)
            {
                failure = "Đáp án không hợp lệ.";
            }
            else if (room.Answers.ContainsKey(session.PlayerId))
            {
                failure = "Bạn đã nộp đáp án cho câu này rồi.";
            }
            else
            {
                var scoredQuestionIndex = room.Mode is "TeamBattle" or "BossRaid"
                    ? session.CurrentAssignedQuestionIndex
                    : room.CurrentQuestionIndex;
                if (scoredQuestionIndex < 0 || scoredQuestionIndex >= room.Questions.Count)
                {
                    failure = "Không tìm thấy câu hỏi được phân cho bạn.";
                }
                else
                {
                var scoredQuestion = room.Questions[scoredQuestionIndex];
                isCorrect = answerIndex == scoredQuestion.CorrectIndex;
                answerTime = Math.Max(0, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - room.CurrentQuestionStartedUnixMs);
                var timeLimitMilliseconds = room.DurationSeconds * 1000L;
                var clampedAnswerTime = Math.Min(answerTime, timeLimitMilliseconds);
                scoreAwarded = isCorrect
                    ? 1000 + (int)(1000L * (timeLimitMilliseconds - clampedAnswerTime) / timeLimitMilliseconds)
                    : 0;
                room.Answers[session.PlayerId] = new AnswerRecord
                {
                    AnswerIndex = answerIndex,
                    IsCorrect = isCorrect,
                    AnswerTimeMilliseconds = answerTime,
                    ScoreAwarded = scoreAwarded
                };
                session.SubmittedCount++;
                session.TotalAnswerTimeMilliseconds += answerTime;
                session.Score += scoreAwarded;
                if (isCorrect)
                {
                    session.CorrectCount++;
                }
                totalScore = session.Score;
                if (room.Mode == "TeamBattle" && session.TeamIndex >= 0 && room.TeamScores.ContainsKey(session.TeamIndex))
                {
                    room.TeamScores[session.TeamIndex] += scoreAwarded;
                }
                if (room.Mode == "BossRaid")
                {
                    var effect = isCorrect ? 1d + (double)totalScore / 1000d : -1d;
                    room.BossCurrentHpPercent = Math.Clamp(room.BossCurrentHpPercent - effect, 0d, RoomSession.BossMaxHpPercent);
                    room.BossDefeated = room.BossCurrentHpPercent <= 0d;
                    var log = isCorrect
                        ? $"{session.DisplayName}: Đúng! Boss -{effect:F1}% HP"
                        : $"{session.DisplayName}: Sai! Boss +1.0% HP";
                    room.RecentCombatLog.Add(log);
                    if (room.RecentCombatLog.Count > 10) room.RecentCombatLog.RemoveAt(0);
                }
                }
            }
        }
        finally
        {
            room.Gate.Release();
        }

        if (failure != null)
        {
            await SendAnswerResultAsync(session, message, false, failure).ConfigureAwait(false);
            return;
        }

        var question = room.Mode is "TeamBattle" or "BossRaid"
            ? room.Questions[Math.Clamp(session.CurrentAssignedQuestionIndex, 0, room.Questions.Count - 1)]
            : room.Questions[questionIndex];
        var feedbackData = SerializeData(new
        {
            accepted = true,
            correct = isCorrect,
            scoreAwarded,
            totalScore,
            explanation = room.Mode == "Study" ? question.Explanation : string.Empty,
            correctIndex = room.Mode == "Study" ? question.CorrectIndex : -1
        });
        await SendAsync(session, new NetworkMessage
        {
            Type = MessageTypes.AnswerResult,
            RequestId = message.RequestId,
            QuestionIndex = questionIndex,
            Success = true,
            Mode = room.Mode,
            Message = room.Mode == "Study" ? (isCorrect ? "Chính xác!" : "Chưa chính xác.") : "Đã ghi nhận đáp án.",
            Data = feedbackData
        }).ConfigureAwait(false);

        if (room.Mode == "BossRaid")
        {
            await BroadcastBossStateAsync(room, isCorrect
                ? $"{session.DisplayName} gây sát thương cho Boss!"
                : $"{session.DisplayName} trả lời sai — Boss hồi 1% HP.").ConfigureAwait(false);
        }
        if (room.Mode == "TeamBattle")
        {
            await SendTeamLeaderboardAsync(room).ConfigureAwait(false);
        }
        await SendTeacherLeaderboardAsync(room).ConfigureAwait(false);
    }

    private async Task BroadcastBossStateAsync(RoomSession room, string statusMessage)
    {
        string[] combatLog;
        double hpPercent;
        bool defeated;
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            combatLog = room.RecentCombatLog.ToArray();
            hpPercent = room.BossCurrentHpPercent;
            defeated = room.BossDefeated;
        }
        finally { room.Gate.Release(); }
        await BroadcastAsync(room, new NetworkMessage
        {
            Type = MessageTypes.BossStateUpdate,
            RoomCode = room.RoomCode,
            Data = SerializeData(new { bossName = room.BossName, hpPercent, maxHpPercent = RoomSession.BossMaxHpPercent, defeated, statusMessage, combatLog })
        }).ConfigureAwait(false);
    }

    private async Task SendTeamLeaderboardAsync(RoomSession room)
    {
        object[] teams;
        object[] students;
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            teams = Enumerable.Range(0, room.TeamCount).Select(teamIndex => new
            {
                teamIndex,
                teamName = $"Tổ {teamIndex + 1}",
                totalScore = room.TeamScores.TryGetValue(teamIndex, out var score) ? score : 0,
                memberCount = room.Teams.TryGetValue(teamIndex, out var members) ? members.Count : 0
            }).OrderByDescending(team => team.totalScore).Cast<object>().ToArray();
            students = room.Players.Values.Where(player => player.Role != "Teacher")
                .OrderByDescending(player => player.Score).Select(player => (object)new
                {
                    playerId = player.PlayerId, displayName = player.DisplayName, teamIndex = player.TeamIndex,
                    score = player.Score, correctCount = player.CorrectCount
                }).ToArray();
        }
        finally { room.Gate.Release(); }
        await BroadcastAsync(room, new NetworkMessage
        {
            Type = MessageTypes.TeamLeaderboard,
            RoomCode = room.RoomCode,
            TeamCount = room.TeamCount,
            Data = SerializeData(new { teams, students, questionIndex = room.CurrentQuestionIndex })
        }).ConfigureAwait(false);
    }

    private async Task EndGameAsync(RoomSession room)
    {
        PlayerSession[] players;
        PlayerSession[] students;
        PlayerSession? teacher;
        var winningTeamIndex = -1;
        var winningTeamScore = 0;
        var ranking = new List<object>();
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!room.Started || room.Ended)
            {
                return;
            }

            room.QuestionActive = false;
            room.Ended = true;
            players = room.Players.Values.ToArray();
            teacher = players.FirstOrDefault(player => player.Role == "Teacher");
            students = players.Where(player => player.Role != "Teacher")
                .OrderByDescending(player => player.Score)
                .ThenByDescending(player => player.CorrectCount)
                .ThenBy(player => player.TotalAnswerTimeMilliseconds)
                .ThenBy(player => player.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            for (var i = 0; i < students.Length; i++)
            {
                ranking.Add(new
                {
                    rank = i + 1,
                    playerId = students[i].PlayerId,
                    displayName = students[i].DisplayName,
                    avatarKey = students[i].AvatarKey,
                    score = students[i].Score,
                    correctCount = students[i].CorrectCount,
                    incorrectCount = Math.Max(0, students[i].SubmittedCount - students[i].CorrectCount),
                    unansweredCount = Math.Max(0, room.Questions.Count - students[i].SubmittedCount),
                    totalQuestions = room.Questions.Count,
                    totalAnswerTimeMilliseconds = students[i].TotalAnswerTimeMilliseconds
                });
            }
            if (room.Mode == "TeamBattle" && room.TeamScores.Count > 0)
            {
                var winningTeam = room.TeamScores.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key).First();
                winningTeamIndex = winningTeam.Key;
                winningTeamScore = winningTeam.Value;
            }
        }
        finally
        {
            room.Gate.Release();
        }

        var historyRecord = new RoomHistoryRecord
        {
            Room = new RoomHistoryRoom
            {
                RoomCode = room.RoomCode,
                RoomName = room.RoomName,
                LessonTitle = room.LessonTitle,
                Mode = room.Mode,
                QuestionCount = room.Questions.Count,
                HostAccountId = room.HostAccountId,
                HostName = teacher?.DisplayName ?? "Teacher"
            },
            Details = students.Select((student, index) => new RoomHistoryDetail
            {
                AccountId = student.AccountId,
                DisplayName = student.DisplayName,
                RankPosition = index + 1,
                CorrectCount = student.CorrectCount,
                IncorrectCount = Math.Max(0, student.SubmittedCount - student.CorrectCount),
                UnansweredCount = Math.Max(0, room.Questions.Count - student.SubmittedCount),
                TotalQuestions = room.Questions.Count,
                Score = student.Score,
                ResponseTimeMs = student.TotalAnswerTimeMilliseconds
            }).ToList()
        };
        await DatabaseApi.SaveRoomAsync(historyRecord).ConfigureAwait(false);

        foreach (var student in students)
        {
            var topStudent = students.Length > 0 ? students[0] : null;
            var encouragement = student.CorrectCount == room.Questions.Count
                ? "Xuất sắc! Bạn đã hoàn thành tất cả câu hỏi."
                : student.CorrectCount >= (room.Questions.Count + 1) / 2
                    ? "Làm tốt lắm! Hãy tiếp tục luyện tập nhé."
                    : "Cảm ơn bạn đã tham gia. Hãy thử lại ở buổi học sau nhé.";
            await SendAsync(student, new NetworkMessage
            {
                Type = MessageTypes.StudentPersonalResult,
                RoomCode = room.RoomCode,
                Data = SerializeData(new
                {
                    rankPosition = Array.IndexOf(students, student) + 1,
                    totalStudents = students.Length,
                    score = student.Score,
                    correctCount = student.CorrectCount,
                    incorrectCount = Math.Max(0, student.SubmittedCount - student.CorrectCount),
                    unansweredCount = Math.Max(0, room.Questions.Count - student.SubmittedCount),
                    totalQuestions = room.Questions.Count,
                    totalAnswerTimeMilliseconds = student.TotalAnswerTimeMilliseconds,
                    topStudentName = topStudent?.DisplayName ?? "Chưa có người trả lời",
                    topStudentScore = topStudent?.Score ?? 0,
                    encouragement
                })
            }).ConfigureAwait(false);
        }

        if (teacher != null)
        {
            await SendAsync(teacher, new NetworkMessage
            {
                Type = MessageTypes.TeacherLeaderboard,
                RoomCode = room.RoomCode,
                Data = SerializeData(new
                {
                    students = ranking,
                    totalQuestions = room.Questions.Count,
                    questionIndex = -1,
                    answeredCount = students.Sum(student => student.SubmittedCount),
                    correctCount = students.Sum(student => student.CorrectCount)
                })
            }).ConfigureAwait(false);
        }

        await BroadcastAsync(room, new NetworkMessage
        {
            Type = MessageTypes.GameEnded,
            RoomCode = room.RoomCode,
            Message = "Buổi quiz đã kết thúc.",
            Data = SerializeData(new
            {
                winnerPlayerId = winningTeamIndex >= 0 ? string.Empty : (students.Length > 0 ? students[0].PlayerId : string.Empty),
                winnerName = winningTeamIndex >= 0 ? $"Tổ {winningTeamIndex + 1} chiến thắng" : (students.Length > 0 ? students[0].DisplayName : "Chưa có học sinh"),
                winnerAvatarKey = students.Length > 0 ? students[0].AvatarKey : "A",
                winnerScore = winningTeamIndex >= 0 ? winningTeamScore : (students.Length > 0 ? students[0].Score : 0),
                winningTeamIndex,
                winningTeamScore,
                bossDefeated = room.BossDefeated,
                students = ranking
            })
        }).ConfigureAwait(false);
    }

    private async Task EndSessionAsync(PlayerSession session, NetworkMessage message)
    {
        var room = session.Room;
        if (room == null)
        {
            await SendErrorAsync(session, message, "Bạn chưa ở trong phòng.").ConfigureAwait(false);
            return;
        }
        if (session.Role != "Teacher" || room.HostPlayerId != session.PlayerId)
        {
            await SendErrorAsync(session, message, "Chỉ giáo viên mới được kết thúc buổi học.").ConfigureAwait(false);
            return;
        }

        PlayerSession[] players;
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            players = room.Players.Values.ToArray();
            room.Ended = true;
            room.Started = false;
            room.QuestionActive = false;
            room.GameCancellation.Cancel();
        }
        finally
        {
            room.Gate.Release();
        }

        var returnMessage = new NetworkMessage
        {
            Type = MessageTypes.ReturnToMenu,
            RoomCode = room.RoomCode,
            Message = "Giáo viên đã kết thúc buổi học."
        };
        foreach (var player in players)
        {
            await TrySendAsync(player, returnMessage).ConfigureAwait(false);
        }

        var leftAt = DateTimeOffset.Now;
        foreach (var player in players)
        {
            player.Room = null;
            player.Role = "Student";
            player.JoinedRoomAt = null;
            MarkActivityLeft(player, leftAt, "Kết thúc buổi học", keepActiveIfConnected: true);
        }
        RemoveRoom(room);
        Console.WriteLine($"Teacher {session.DisplayName} ended room {room.RoomCode}.");
    }

    private async Task DisconnectAsync(PlayerSession session)
    {
        _sessions.TryRemove(session.PlayerId, out _);
        var leftAt = DateTimeOffset.Now;
        var reason = session.DisconnectReason ?? "Đã ngắt kết nối";
        if (session.Room != null)
        {
            session.DisconnectReason ??= reason;
            await LeaveRoomAsync(session, new NetworkMessage()).ConfigureAwait(false);
        }
        MarkActivityLeft(session, leftAt, reason, keepActiveIfConnected: false);

        try
        {
            session.Stream.Dispose();
            session.Client.Dispose();
        }
        catch
        {
        }
    }

    private async Task BroadcastRoomStateAsync(RoomSession room)
    {
        PlayerSession[] players;
        object[] playerInfos;
        string roomCode;
        string roomName;
        int lessonId;
        string lessonTitle;
        string mode;
        int duration;
        int capacity;
        int teamCount;
        bool started;
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            players = room.Players.Values
                .OrderBy(player => player.Role == "Teacher" ? 0 : 1)
                .ThenBy(player => player.Role == "Teacher" ? 0 : player.RoomJoinSequence)
                .ToArray();
            var studentSeat = 0;
            playerInfos = players.Select(player => (object)new
            {
                playerId = player.PlayerId,
                displayName = player.DisplayName,
                avatarKey = player.AvatarKey,
                role = player.Role,
                teamIndex = player.TeamIndex,
                seatIndex = player.Role == "Teacher" ? -1 : studentSeat++,
                joinSequence = player.RoomJoinSequence
            }).ToArray();
            roomCode = room.RoomCode;
            roomName = room.RoomName;
            lessonId = room.LessonId;
            lessonTitle = room.LessonTitle;
            mode = room.Mode;
            duration = room.DurationSeconds;
            capacity = room.StudentCapacity;
            teamCount = room.TeamCount;
            started = room.Started;
        }
        finally
        {
            room.Gate.Release();
        }

        foreach (var player in players)
        {
            await TrySendAsync(player, new NetworkMessage
            {
                Type = MessageTypes.RoomStateUpdate,
                RoomCode = roomCode,
                RoomName = roomName,
                Role = player.Role,
                LessonId = lessonId,
                LessonTitle = lessonTitle,
                Mode = mode,
                DurationSeconds = duration,
                TeamIndex = player.TeamIndex >= 0 ? player.TeamIndex : null,
                TeamCount = teamCount > 0 ? teamCount : null,
                Data = SerializeData(new
                {
                    roomCode,
                    roomName,
                    selfRole = player.Role,
                    players = playerInfos,
                    count = playerInfos.Length,
                    studentCapacity = capacity,
                    selfTeamIndex = player.TeamIndex,
                    teamCount,
                    lessonId,
                    lessonTitle,
                    mode,
                    durationSeconds = duration,
                    questionCount = room.Questions.Count,
                    started
                })
            }).ConfigureAwait(false);
        }
    }

    private async Task SendTeacherLeaderboardAsync(RoomSession room)
    {
        PlayerSession? teacher;
        object[] students;
        int answeredCount;
        int correctCount;
        int questionIndex;
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            teacher = room.Players.Values.FirstOrDefault(player => player.Role == "Teacher");
            var orderedStudents = room.Players.Values
                .Where(player => player.Role != "Teacher")
                .OrderByDescending(player => player.Score)
                .ThenByDescending(player => player.CorrectCount)
                .ThenBy(player => player.TotalAnswerTimeMilliseconds)
                .ThenBy(player => player.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            students = orderedStudents.Select((player, index) => (object)new
            {
                rank = index + 1,
                playerId = player.PlayerId,
                displayName = player.DisplayName,
                score = player.Score,
                correctCount = player.CorrectCount,
                totalQuestions = room.Questions.Count,
                totalAnswerTimeMilliseconds = player.TotalAnswerTimeMilliseconds
            }).ToArray();
            answeredCount = room.Answers.Count;
            correctCount = room.Answers.Values.Count(answer => answer.IsCorrect);
            questionIndex = room.CurrentQuestionIndex;
        }
        finally
        {
            room.Gate.Release();
        }

        if (teacher == null)
        {
            return;
        }

        await SendAsync(teacher, new NetworkMessage
        {
            Type = MessageTypes.TeacherLeaderboard,
            RoomCode = room.RoomCode,
            Data = SerializeData(new
            {
                students,
                totalQuestions = room.Questions.Count,
                questionIndex,
                answeredCount,
                correctCount
            })
        }).ConfigureAwait(false);
    }

    private static async Task BroadcastAsync(RoomSession room, NetworkMessage message)
    {
        PlayerSession[] players;
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            players = room.Players.Values.ToArray();
        }
        finally
        {
            room.Gate.Release();
        }

        foreach (var player in players)
        {
            await TrySendAsync(player, message).ConfigureAwait(false);
        }
    }

    private static async Task TrySendAsync(PlayerSession session, NetworkMessage message)
    {
        try
        {
            await SendAsync(session, message).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or SocketException or ObjectDisposedException)
        {
            Console.WriteLine($"Skipped send to disconnected client {session.DisplayName}: {exception.Message}");
        }
    }

    private async Task SendCreateResultAsync(PlayerSession session, NetworkMessage request, bool success, string message, string? roomCode = null)
    {
        await SendAsync(session, new NetworkMessage
        {
            Type = MessageTypes.CreateRoomResult,
            RequestId = request.RequestId,
            Success = success,
            RoomCode = roomCode,
            Message = message,
            Error = success ? null : message
        }).ConfigureAwait(false);
    }

    private async Task SendJoinResultAsync(PlayerSession session, NetworkMessage request, bool success, string message, string? roomCode = null)
    {
        await SendAsync(session, new NetworkMessage
        {
            Type = MessageTypes.JoinRoomResult,
            RequestId = request.RequestId,
            Success = success,
            RoomCode = roomCode,
            Message = message,
            Error = success ? null : message,
            Role = success ? session.Role : null
        }).ConfigureAwait(false);
    }

    private async Task SendAnswerResultAsync(PlayerSession session, NetworkMessage request, bool success, string message)
    {
        await SendAsync(session, new NetworkMessage
        {
            Type = MessageTypes.AnswerResult,
            RequestId = request.RequestId,
            QuestionIndex = request.QuestionIndex,
            Success = success,
            Message = message,
            Error = success ? null : message
        }).ConfigureAwait(false);
    }

    private static Task SendErrorAsync(PlayerSession session, NetworkMessage request, string error)
    {
        return SendAsync(session, new NetworkMessage
        {
            Type = MessageTypes.Error,
            RequestId = request.RequestId,
            Error = error,
            Message = error
        });
    }

    private static async Task SendAsync(PlayerSession session, NetworkMessage message)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(message, SerializerOptions);
        if (payload.Length == 0 || payload.Length > MaximumMessageBytes)
        {
            throw new InvalidOperationException("Outgoing TCP message exceeds the size limit.");
        }

        var buffer = new byte[payload.Length + 4];
        buffer[0] = (byte)(payload.Length & 0xff);
        buffer[1] = (byte)((payload.Length >> 8) & 0xff);
        buffer[2] = (byte)((payload.Length >> 16) & 0xff);
        buffer[3] = (byte)((payload.Length >> 24) & 0xff);
        Buffer.BlockCopy(payload, 0, buffer, 4, payload.Length);

        await session.WriteLock.WaitAsync().ConfigureAwait(false);
        try
        {
            await session.Stream.WriteAsync(buffer).ConfigureAwait(false);
            await session.Stream.FlushAsync().ConfigureAwait(false);
        }
        finally
        {
            session.WriteLock.Release();
        }
    }

    private static async Task<NetworkMessage?> ReadMessageAsync(NetworkStream stream)
    {
        var header = new byte[4];
        if (!await ReadExactlyAsync(stream, header).ConfigureAwait(false))
        {
            return null;
        }

        var payloadLength = header[0] | (header[1] << 8) | (header[2] << 16) | (header[3] << 24);
        if (payloadLength <= 0 || payloadLength > MaximumMessageBytes)
        {
            throw new InvalidDataException($"TCP message length is out of range: {payloadLength}.");
        }

        var payload = new byte[payloadLength];
        if (!await ReadExactlyAsync(stream, payload).ConfigureAwait(false))
        {
            throw new EndOfStreamException("Client disconnected in the middle of a message.");
        }

        return JsonSerializer.Deserialize<NetworkMessage>(Encoding.UTF8.GetString(payload), SerializerOptions)
            ?? throw new JsonException("Empty network message.");
    }

    private static async Task<bool> ReadExactlyAsync(NetworkStream stream, byte[] buffer)
    {
        var offset = 0;
        while (offset < buffer.Length)
        {
            var bytesRead = await stream.ReadAsync(buffer.AsMemory(offset, buffer.Length - offset)).ConfigureAwait(false);
            if (bytesRead == 0)
            {
                return false;
            }
            offset += bytesRead;
        }
        return true;
    }

    private static string? ValidateQuestions(IReadOnlyList<QuestionDefinition> questions)
    {
        for (var i = 0; i < questions.Count; i++)
        {
            var question = questions[i];
            if (string.IsNullOrWhiteSpace(question.Prompt))
            {
                return $"Câu {i + 1}: nội dung câu hỏi không được để trống.";
            }
            if (question.Options == null || question.Options.Count != 4 || question.Options.Any(string.IsNullOrWhiteSpace))
            {
                return $"Câu {i + 1}: cần đủ 4 đáp án có nội dung.";
            }
            if (question.CorrectIndex is < 0 or > 3)
            {
                return $"Câu {i + 1}: đáp án đúng không hợp lệ.";
            }
            question.SequenceIndex = i + 1;
        }
        return null;
    }

    private static QuestionDefinition CloneQuestion(QuestionDefinition source)
    {
        return new QuestionDefinition
        {
            LessonId = source.LessonId,
            LessonTitle = source.LessonTitle,
            QuestionId = string.IsNullOrWhiteSpace(source.QuestionId) ? Guid.NewGuid().ToString("N") : source.QuestionId,
            SequenceIndex = source.SequenceIndex,
            Prompt = source.Prompt.Trim(),
            Options = source.Options?.Select(option => option.Trim()).ToList() ?? new List<string>(),
            CorrectIndex = source.CorrectIndex,
            Explanation = source.Explanation?.Trim() ?? string.Empty
        };
    }

    private static string NormalizeName(string? name)
    {
        var result = string.IsNullOrWhiteSpace(name) ? "Guest" : name.Trim();
        if (result.Length > 48)
        {
            result = result[..48];
        }
        return result;
    }

    private static string NormalizeAvatar(string? avatar)
    {
        return avatar is "A" or "B" or "C" or "D" ? avatar : "A";
    }

    private static string NormalizeRoomName(string? roomName, string lessonTitle)
    {
        var result = string.IsNullOrWhiteSpace(roomName) ? lessonTitle.Trim() : roomName.Trim();
        return result.Length > 120 ? result[..120] : result;
    }

    private static string? NormalizeMode(string? mode)
    {
        var normalized = (mode ?? string.Empty).Trim();
        if (string.Equals(normalized, "Study", StringComparison.OrdinalIgnoreCase) || string.Equals(normalized, "Học", StringComparison.OrdinalIgnoreCase))
        {
            return "Study";
        }
        if (string.Equals(normalized, "Exam", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "Thi", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "Kiểm tra", StringComparison.OrdinalIgnoreCase))
        {
            return "Exam";
        }
        if (string.Equals(normalized, "TeamBattle", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "Đấu tổ đội", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "Đấu đội", StringComparison.OrdinalIgnoreCase)
            || string.Equals(normalized, "Đấu tổ", StringComparison.OrdinalIgnoreCase))
        {
            return "TeamBattle";
        }
        if (string.Equals(normalized, "BossRaid", StringComparison.OrdinalIgnoreCase) || string.Equals(normalized, "Đoàn kết", StringComparison.OrdinalIgnoreCase))
        {
            return "BossRaid";
        }
        return null;
    }

    private static string GenerateRoomCode()
    {
        Span<char> code = stackalloc char[6];
        for (var i = 0; i < code.Length; i++)
        {
            code[i] = RoomAlphabet[RandomNumberGenerator.GetInt32(RoomAlphabet.Length)];
        }
        return new string(code);
    }

    private static string SerializeData<T>(T value)
    {
        return JsonSerializer.Serialize(value, SerializerOptions);
    }

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        MaxDepth = 24
    };

    private void RemoveRoom(RoomSession room)
    {
        _rooms.TryRemove(room.RoomCode, out _);
        room.GameCancellation.Cancel();
    }

    public async Task<(bool Ok, string Message)> DisconnectRoomFromDashboardAsync(string roomCode)
    {
        var normalizedCode = (roomCode ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(normalizedCode) || !_rooms.TryGetValue(normalizedCode, out var room))
        {
            return (false, $"Không tìm thấy phòng {normalizedCode}.");
        }

        PlayerSession[] players;
        await room.Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            players = room.Players.Values.ToArray();
            room.Ended = true;
            room.Started = false;
            room.QuestionActive = false;
            room.GameCancellation.Cancel();
        }
        finally
        {
            room.Gate.Release();
        }

        var returnMessage = new NetworkMessage
        {
            Type = MessageTypes.ReturnToMenu,
            RoomCode = room.RoomCode,
            Message = "Phòng đã bị ngắt kết nối từ máy chủ."
        };
        foreach (var player in players)
        {
            await TrySendAsync(player, returnMessage).ConfigureAwait(false);
        }

        var leftAt = DateTimeOffset.Now;
        foreach (var player in players)
        {
            player.Room = null;
            player.Role = "Student";
            player.JoinedRoomAt = null;
            MarkActivityLeft(player, leftAt, "Ngắt kết nối phòng", keepActiveIfConnected: true);
        }

        RemoveRoom(room);
        Console.WriteLine($"Room {room.RoomCode} disconnected from local web dashboard.");
        return (true, $"Đã ngắt kết nối phòng {room.RoomCode}.");
    }

    public async Task<(bool Ok, string Message)> KickPlayerFromDashboardAsync(string playerId)
    {
        var normalizedId = (playerId ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(normalizedId) || !_sessions.TryGetValue(normalizedId, out var session))
        {
            return (false, "Không tìm thấy người chơi đang kết nối.");
        }

        session.DisconnectReason = "Bị kick bởi server";
        await TrySendAsync(session, new NetworkMessage
        {
            Type = MessageTypes.ReturnToMenu,
            RoomCode = session.Room?.RoomCode,
            Message = "Bạn đã bị kick khỏi server."
        }).ConfigureAwait(false);

        await Task.Delay(60).ConfigureAwait(false);

        try
        {
            session.Client.Close();
        }
        catch
        {
        }

        Console.WriteLine($"Player {session.DisplayName} ({session.IpAddress}) was kicked from local web dashboard.");
        return (true, $"Đã kick người chơi {session.DisplayName}.");
    }

    private string ResolveRoomEndpointIp()
    {
        if (!IPAddress.Any.Equals(_bindIp) && !IPAddress.IPv6Any.Equals(_bindIp))
        {
            return $"{_bindIp}:{_port}";
        }

        var lanIps = ServerWebDashboard.GetLanIpv4Addresses();
        return lanIps.Count > 0 ? $"{lanIps[0]}:{_port}" : $"127.0.0.1:{_port}";
    }

    private static string ExtractRemoteIp(TcpClient client)
    {
        try
        {
            if (client.Client.RemoteEndPoint is IPEndPoint endPoint)
            {
                var address = endPoint.Address.IsIPv4MappedToIPv6
                    ? endPoint.Address.MapToIPv4()
                    : endPoint.Address;
                if (IPAddress.IsLoopback(address))
                {
                    var lanIps = ServerWebDashboard.GetLanIpv4Addresses();
                    return lanIps.Count > 0 ? lanIps[0] : "127.0.0.1";
                }
                return address.ToString();
            }
        }
        catch
        {
        }

        return "Unknown";
    }

    private static bool TryNormalizeLanIpv4(string? value, out string ipv4)
    {
        ipv4 = string.Empty;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        if (!IPAddress.TryParse(value.Trim(), out var parsed))
        {
            return false;
        }

        if (parsed.IsIPv4MappedToIPv6)
        {
            parsed = parsed.MapToIPv4();
        }

        if (parsed.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(parsed))
        {
            return false;
        }

        ipv4 = parsed.ToString();
        return true;
    }

    private void TrackSessionConnected(PlayerSession session)
    {
        lock (_activityLock)
        {
            var record = new PlayerActivityRecord
            {
                ActivityId = Guid.NewGuid().ToString("N"),
                PlayerId = session.PlayerId,
                DisplayName = session.DisplayName,
                IpAddress = session.IpAddress,
                Role = session.Role,
                JoinedAt = session.ConnectedAt,
                Status = "Đang online",
                IsActive = true
            };
            session.ActiveActivityId = record.ActivityId;
            AddActivityRecordLocked(record);
        }
    }

    private void UpdateActivityIdentity(PlayerSession session)
    {
        lock (_activityLock)
        {
            var record = _activityHistory.FirstOrDefault(entry => entry.ActivityId == session.ActiveActivityId);
            if (record != null)
            {
                record.DisplayName = session.DisplayName;
                record.IpAddress = session.IpAddress;
                record.Role = session.Role;
            }
        }
    }

    private void TrackJoinedRoom(PlayerSession session, RoomSession room)
    {
        var roomIp = ResolveRoomEndpointIp();
        lock (_activityLock)
        {
            var current = _activityHistory.FirstOrDefault(entry => entry.ActivityId == session.ActiveActivityId);
            if (current != null && string.IsNullOrEmpty(current.RoomCode) && current.IsActive)
            {
                current.DisplayName = session.DisplayName;
                current.Role = session.Role;
                current.RoomCode = room.RoomCode;
                current.RoomIp = roomIp;
                current.JoinedAt = session.JoinedRoomAt ?? DateTimeOffset.Now;
                current.LeftAt = null;
                current.Status = "Trong phòng";
                return;
            }

            if (current != null && current.IsActive && current.LeftAt == null)
            {
                current.LeftAt = DateTimeOffset.Now;
                current.IsActive = false;
                current.Status = "Đổi phòng";
            }

            var record = new PlayerActivityRecord
            {
                ActivityId = Guid.NewGuid().ToString("N"),
                PlayerId = session.PlayerId,
                DisplayName = session.DisplayName,
                IpAddress = session.IpAddress,
                Role = session.Role,
                RoomCode = room.RoomCode,
                RoomIp = roomIp,
                JoinedAt = session.JoinedRoomAt ?? DateTimeOffset.Now,
                Status = "Trong phòng",
                IsActive = true
            };
            session.ActiveActivityId = record.ActivityId;
            AddActivityRecordLocked(record);
        }
    }

    private void MarkActivityLeft(PlayerSession session, DateTimeOffset leftAt, string status, bool keepActiveIfConnected)
    {
        lock (_activityLock)
        {
            var current = _activityHistory.FirstOrDefault(entry => entry.ActivityId == session.ActiveActivityId);
            if (current != null)
            {
                if (current.LeftAt == null)
                {
                    current.LeftAt = leftAt;
                }
                current.Status = status;
                current.IsActive = false;
            }

            if (keepActiveIfConnected)
            {
                var next = new PlayerActivityRecord
                {
                    ActivityId = Guid.NewGuid().ToString("N"),
                    PlayerId = session.PlayerId,
                    DisplayName = session.DisplayName,
                    IpAddress = session.IpAddress,
                    Role = "Student",
                    JoinedAt = leftAt,
                    Status = "Đang online",
                    IsActive = true
                };
                session.ActiveActivityId = next.ActivityId;
                AddActivityRecordLocked(next);
            }
            else
            {
                session.ActiveActivityId = null;
            }
        }
    }

    private void AddActivityRecordLocked(PlayerActivityRecord record)
    {
        _activityHistory.Insert(0, record);
        if (_activityHistory.Count > 200)
        {
            _activityHistory.RemoveRange(200, _activityHistory.Count - 200);
        }
    }

    public async Task<DashboardSnapshot> GetDashboardSnapshotAsync(int webPort, string webUrl, ServerLogEntry[] logs)
    {
        var roomEndpointIp = ResolveRoomEndpointIp();
        var rooms = new List<DashboardRoomInfo>();
        foreach (var room in _rooms.Values)
        {
            var acquired = await room.Gate.WaitAsync(200).ConfigureAwait(false);
            if (!acquired)
            {
                continue;
            }

            try
            {
                var orderedPlayers = room.Players.Values
                    .OrderBy(player => player.Role == "Teacher" ? 0 : 1)
                    .ThenByDescending(player => player.Score)
                    .ThenBy(player => player.DisplayName, StringComparer.OrdinalIgnoreCase)
                    .Select(player => new DashboardRoomPlayerInfo
                    {
                        PlayerId = player.PlayerId,
                        DisplayName = player.DisplayName,
                        IpAddress = player.IpAddress,
                        AvatarKey = player.AvatarKey,
                        Role = player.Role,
                        TeamIndex = player.TeamIndex,
                        Score = player.Score,
                        CorrectCount = player.CorrectCount,
                        JoinedAt = (player.JoinedRoomAt ?? player.ConnectedAt).ToLocalTime().ToString("HH:mm:ss dd/MM")
                    })
                    .ToList();

                var status = room.Ended
                    ? "Đã kết thúc"
                    : room.Started
                        ? "Đang chơi"
                        : "Đang chờ";

                rooms.Add(new DashboardRoomInfo
                {
                    RoomCode = room.RoomCode,
                    RoomName = room.RoomName,
                    LessonTitle = room.LessonTitle,
                    RoomIp = roomEndpointIp,
                    HostIp = room.HostIp,
                    CreatedAt = room.CreatedAt.ToLocalTime().ToString("HH:mm:ss dd/MM"),
                    Mode = room.Mode,
                    Status = status,
                    CurrentQuestionNumber = room.CurrentQuestionIndex >= 0 ? room.CurrentQuestionIndex + 1 : 0,
                    QuestionCount = room.Questions.Count,
                    DurationSeconds = room.DurationSeconds,
                    StudentCount = orderedPlayers.Count(player => player.Role != "Teacher"),
                    StudentCapacity = room.StudentCapacity,
                    BossHpPercent = room.BossCurrentHpPercent,
                    BossDefeated = room.BossDefeated,
                    Players = orderedPlayers
                });
            }
            finally
            {
                room.Gate.Release();
            }
        }

        var clients = _sessions.Values
            .OrderByDescending(session => session.HelloReceived)
            .ThenBy(session => session.DisplayName, StringComparer.OrdinalIgnoreCase)
            .Select(session => new DashboardClientInfo
            {
                PlayerId = session.PlayerId,
                DisplayName = session.DisplayName,
                IpAddress = session.IpAddress,
                AccountId = session.AccountId,
                Role = session.Role,
                RoomCode = session.Room?.RoomCode ?? string.Empty,
                RoomIp = session.Room != null ? roomEndpointIp : string.Empty,
                JoinedAt = (session.JoinedRoomAt ?? session.ConnectedAt).ToLocalTime().ToString("HH:mm:ss dd/MM"),
                ConnectedAt = session.ConnectedAt.ToLocalTime().ToString("HH:mm:ss dd/MM"),
                Score = session.Score,
                Authenticated = session.HelloReceived
            })
            .ToList();

        List<DashboardActivityInfo> activities;
        lock (_activityLock)
        {
            activities = _activityHistory
                .Select(entry => new DashboardActivityInfo
                {
                    ActivityId = entry.ActivityId,
                    PlayerId = entry.PlayerId,
                    DisplayName = entry.DisplayName,
                    IpAddress = entry.IpAddress,
                    Role = entry.Role,
                    RoomCode = entry.RoomCode,
                    RoomIp = entry.RoomIp,
                    JoinedAt = entry.JoinedAt.ToLocalTime().ToString("HH:mm:ss dd/MM"),
                    LeftAt = entry.LeftAt.HasValue ? entry.LeftAt.Value.ToLocalTime().ToString("HH:mm:ss dd/MM") : string.Empty,
                    Status = entry.Status,
                    CanKick = entry.IsActive && _sessions.ContainsKey(entry.PlayerId)
                })
                .ToList();
        }

        return new DashboardSnapshot
        {
            Server = new DashboardServerInfo
            {
                Status = "running",
                StartedAtUtc = _startedAtUtc,
                UptimeSeconds = (long)Math.Max(0, (DateTimeOffset.UtcNow - _startedAtUtc).TotalSeconds),
                BindIp = _bindIp.ToString(),
                TcpPort = _port,
                WebPort = webPort,
                WebUrl = webUrl,
                LanIps = ServerWebDashboard.GetLanIpv4Addresses(),
                StudentCapacity = _studentCapacity,
                XamppApiUrl = DatabaseApi.ConfiguredApiUrl
            },
            Stats = new DashboardStats
            {
                ConnectedClients = clients.Count,
                AuthenticatedClients = clients.Count(client => client.Authenticated),
                ActiveRooms = rooms.Count,
                PlayingRooms = rooms.Count(room => room.Status == "Đang chơi")
            },
            Rooms = rooms,
            Clients = clients,
            Activities = activities,
            Logs = logs
        };
    }
}

internal static class Program
{
    private const int DefaultPort = 7777;
    private const int DefaultWebPort = 7780;

    public static async Task Main(string[] args)
    {
        var logBuffer = new ServerLogBuffer(150);
        Console.SetOut(new TeeTextWriter(Console.Out, logBuffer));

        var address = Environment.GetEnvironmentVariable("CLASSROOM_QUIZ_BIND_IP") ?? "0.0.0.0";
        var port = ReadIntEnvironment("CLASSROOM_QUIZ_PORT", DefaultPort, 1, 65535);
        var webPort = ReadIntEnvironment("CLASSROOM_QUIZ_WEB_PORT", DefaultWebPort, 1, 65535);
        var explicitWebPort = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CLASSROOM_QUIZ_WEB_PORT"));
        var studentCapacity = ReadIntEnvironment("CLASSROOM_QUIZ_MAX_STUDENTS", 16, 1, 16);
        var openBrowser = !string.Equals(Environment.GetEnvironmentVariable("CLASSROOM_QUIZ_NO_BROWSER"), "1", StringComparison.Ordinal);

        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--ip" && i + 1 < args.Length)
            {
                address = args[++i];
            }
            else if (args[i] == "--port" && i + 1 < args.Length && int.TryParse(args[++i], out var parsedPort))
            {
                port = Math.Clamp(parsedPort, 1, 65535);
            }
            else if (args[i] == "--web-port" && i + 1 < args.Length && int.TryParse(args[++i], out var parsedWebPort))
            {
                webPort = Math.Clamp(parsedWebPort, 1, 65535);
                explicitWebPort = true;
            }
            else if (args[i] == "--no-browser")
            {
                openBrowser = false;
            }
        }

        if (!IPAddress.TryParse(address, out var ipAddress))
        {
            Console.Error.WriteLine($"Invalid bind address: {address}");
            Environment.ExitCode = 2;
            return;
        }

        using var cancellation = new CancellationTokenSource();
        Console.CancelKeyPress += (_, eventArgs) =>
        {
            eventArgs.Cancel = true;
            cancellation.Cancel();
        };

        var server = new TcpGameServer(ipAddress, port, studentCapacity);
        var dashboard = new ServerWebDashboard(server, logBuffer, cancellation);
        var webStarted = dashboard.Start(webPort, allowPortFallback: !explicitWebPort);

        Console.WriteLine("ClassroomQuiz dedicated TCP server starting.");
        if (webStarted)
        {
            Console.WriteLine($"Local web dashboard: {dashboard.WebUrl}");
        }
        else
        {
            Console.WriteLine($"Warning: could not bind local web dashboard on port {webPort}.");
        }
        Console.WriteLine("Press Ctrl+C to stop the server.");

        var webTask = webStarted
            ? dashboard.RunAsync(cancellation.Token)
            : Task.CompletedTask;

        try
        {
            await server.StartAsync(cancellation.Token, () =>
            {
                if (webStarted && openBrowser)
                {
                    ServerWebDashboard.OpenBrowser(dashboard.WebUrl);
                }
            }).ConfigureAwait(false);
        }
        catch (SocketException exception)
        {
            Console.Error.WriteLine($"Could not start TCP server on {ipAddress}:{port}: {exception.Message}");
            cancellation.Cancel();
            Environment.ExitCode = 1;
        }

        await webTask.ConfigureAwait(false);
    }

    private static int ReadIntEnvironment(string name, int fallback, int minimum, int maximum)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, out var parsed) ? Math.Clamp(parsed, minimum, maximum) : fallback;
    }
}
