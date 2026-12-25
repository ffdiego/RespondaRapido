using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using RespondaRapido.Domain;

namespace RespondaRapido.Infrastructure;

/// <summary>Liga os WebSockets à partida: valida mensagens, serializa o acesso ao <see cref="Match"/> e distribui o estado.</summary>
public sealed class GameSession(IQuestionCatalog catalog, IPrizeLadder ladder, IScoringPolicy scoring, IQuestionPicker picker,
    IOptions<QuizSettings> settings, TimeProvider time, ILogger<GameSession> logger)
{
    private const int MaxMessageBytes = 16384;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly object gate = new();
    private readonly Match match = new(catalog.Modules, ladder, scoring, picker,
        new PhaseTimings(settings.Value.CountdownSeconds, settings.Value.AnswerSeconds, settings.Value.SuspenseSeconds, settings.Value.RevealSeconds, settings.Value.RankingSeconds), settings.Value.QuestionCount);
    private readonly ConcurrentDictionary<WebSocket, SemaphoreSlim> sendLocks = new();
    private readonly Dictionary<string, WebSocket> phones = [];
    /// <summary>Credencial secreta guardada no celular → jogador. É o que permite voltar depois de cair.</summary>
    private readonly Dictionary<string, (string Id, string Name)> sessions = [];
    private readonly string? joinHost = string.IsNullOrWhiteSpace(settings.Value.JoinHost) ? LocalNetwork.FindAddress() : settings.Value.JoinHost.Trim();
    private WebSocket? host;

    private DateTimeOffset Now => time.GetUtcNow();

    public async Task HandleConnectionAsync(WebSocket socket, CancellationToken ct)
    {
        try
        {
            if (await ReceiveAsync(socket, ct) is not { } hello) return;
            switch (ReadString(hello, "type"))
            {
                case "host": await RunHostAsync(socket, ct); break;
                case "join": await JoinAsync(socket, ReadString(hello, "name").Trim(), ct); break;
                case "resume": await ResumeAsync(socket, ReadString(hello, "token"), ct); break;
            }
        }
        // Celular que perde o Wi-Fi ou navegador fechado à força: a conexão termina sem handshake.
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or JsonException) { logger.LogDebug(ex, "Conexão interrompida"); }
        finally
        {
            await CloseAsync(socket);
            sendLocks.TryRemove(socket, out _);
        }
    }

    public async Task TickAsync()
    {
        bool changed;
        lock (gate) changed = match.Tick(Now);
        if (changed) await BroadcastAsync();
    }

    private async Task RunHostAsync(WebSocket socket, CancellationToken ct)
    {
        bool taken;
        lock (gate) { taken = host is not null; if (!taken) host = socket; }
        if (taken) { await RejectAsync(socket, "A tela do anfitrião já está aberta em outro lugar."); return; }
        try
        {
            await BroadcastAsync();
            // A tela grande só mostra: os comandos vêm do celular de quem lidera.
            await ReadCommandsAsync(socket, _ => "Comando desconhecido.", ct);
        }
        finally { lock (gate) host = null; }
    }

    private async Task JoinAsync(WebSocket socket, string name, CancellationToken ct)
    {
        var min = Math.Clamp(settings.Value.LobbyNameMinLength, 1, 40);
        var max = Math.Clamp(settings.Value.LobbyNameMaxLength, min, 40);
        var id = Guid.NewGuid().ToString("N");
        var token = RandomNumberGenerator.GetHexString(32, lowercase: true);
        string? error;
        lock (gate)
        {
            if (host is null) error = "A tela do anfitrião ainda não está aberta.";
            else if (name.Length < min || name.Length > max || name.Any(char.IsControl)) error = $"Use um nome entre {min} e {max} caracteres.";
            else error = match.Join(id, name);
            if (error is null) { phones[id] = socket; sessions[token] = (id, name); }
        }
        if (error is not null) { await RejectAsync(socket, error); return; }
        await SendAsync(socket, () => new { type = "session", token, name });
        await RunPhoneAsync(socket, id, ct);
    }

    private async Task ResumeAsync(WebSocket socket, string token, CancellationToken ct)
    {
        string? error;
        WebSocket? replaced = null;
        (string Id, string Name) session;
        lock (gate)
        {
            error = sessions.TryGetValue(token, out session) ? match.Return(session.Id, session.Name) : "Essa sala não existe mais. Entre de novo.";
            if (error is null) { phones.TryGetValue(session.Id, out replaced); phones[session.Id] = socket; }
        }
        if (error is not null) { await RejectAsync(socket, error); return; }
        if (replaced is not null) _ = ReplaceAsync(replaced);
        await RunPhoneAsync(socket, session.Id, ct);
    }

    private async Task RunPhoneAsync(WebSocket socket, string id, CancellationToken ct)
    {
        try
        {
            await BroadcastAsync();
            await ReadCommandsAsync(socket, message => ReadString(message, "type") switch
            {
                "answer" => match.Answer(id, ReadInt(message, "option"), Now),
                "configure" => ReadTimings(message) is { } timings ? match.Configure(id, ReadString(message, "module"), ReadInt(message, "questionCount"), ReadStringArray(message, "subjects"), timings) : "Mensagem inválida.",
                "character" => match.ChooseCharacter(id, ReadInt(message, "seat")),
                "start" => match.Start(id, Now),
                // Um toque duplo ou atrasado traz a fase antiga e é ignorado, em vez de pular a seguinte.
                "next" => ReadString(message, "phase") == match.Phase.ToString() ? match.Skip(id, Now) : null,
                "restart" => match.Restart(id),
                "finish" => match.Finish(id),
                _ => "Comando desconhecido."
            }, ct);
        }
        finally
        {
            // Se o jogador já voltou por outra conexão, o fim desta não o derruba.
            lock (gate) if (phones.TryGetValue(id, out var active) && ReferenceEquals(active, socket)) { phones.Remove(id); match.Leave(id, Now); }
            await BroadcastAsync();
        }
    }

    private async Task ReadCommandsAsync(WebSocket socket, Func<JsonElement, string?> execute, CancellationToken ct)
    {
        while (await ReceiveAsync(socket, ct) is { } message)
        {
            string? error;
            lock (gate) error = execute(message);
            if (error is null) await BroadcastAsync();
            else await SendAsync(socket, () => new { type = "notice", message = error });
        }
    }

    private Task BroadcastAsync()
    {
        var sends = new List<Task>();
        lock (gate)
        {
            if (host is { } screen) sends.Add(SendAsync(screen, () => { lock (gate) return new { type = "state", joinHost, state = match.ViewForHost(Now) }; }));
            foreach (var (id, phone) in phones) sends.Add(SendAsync(phone, () => { lock (gate) return new { type = "state", state = match.ViewForPlayer(id, Now) }; }));
        }
        return Task.WhenAll(sends);
    }

    /// <summary>Encerra só o lado de envio: o laço de leitura da conexão antiga ainda está ativo e termina sozinho.</summary>
    private async Task ReplaceAsync(WebSocket socket)
    {
        await RejectAsync(socket, "Você continuou o jogo em outra aba ou aparelho.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try { await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Substituída", timeout.Token); }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException or IOException) { logger.LogDebug(ex, "Conexão antiga já encerrada"); }
    }

    private Task RejectAsync(WebSocket socket, string message) => SendAsync(socket, () => new { type = "rejected", message });

    /// <summary>A mensagem é montada já com a vez de envio garantida, para um estado antigo nunca chegar depois de um novo.</summary>
    private async Task SendAsync(WebSocket socket, Func<object> build)
    {
        // Sai do lock de quem chamou antes de serializar ou tocar a rede.
        await Task.Yield();
        if (socket.State != WebSocketState.Open) return;
        var turn = sendLocks.GetOrAdd(socket, _ => new SemaphoreSlim(1, 1));
        await turn.WaitAsync();
        try
        {
            if (socket.State != WebSocketState.Open) return;
            await socket.SendAsync(JsonSerializer.SerializeToUtf8Bytes(build(), JsonOptions), WebSocketMessageType.Text, true, CancellationToken.None);
        }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or ObjectDisposedException or IOException) { logger.LogDebug(ex, "Envio interrompido"); }
        finally { turn.Release(); }
    }

    private static async Task<JsonElement?> ReceiveAsync(WebSocket socket, CancellationToken ct)
    {
        var buffer = new byte[MaxMessageBytes];
        var length = 0;
        while (length < buffer.Length)
        {
            var result = await socket.ReceiveAsync(buffer.AsMemory(length), ct);
            if (result.MessageType != WebSocketMessageType.Text) return null;
            length += result.Count;
            if (!result.EndOfMessage) continue;
            using var document = JsonDocument.Parse(buffer.AsMemory(0, length));
            return document.RootElement.ValueKind == JsonValueKind.Object ? document.RootElement.Clone() : null;
        }
        return null;
    }

    private static async Task CloseAsync(WebSocket socket)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try { if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived) await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Encerrado", timeout.Token); }
        catch (Exception ex) when (ex is WebSocketException or OperationCanceledException or IOException) { }
    }

    private static string ReadString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";
    private static string[] ReadStringArray(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().Take(100).Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? "").ToArray() : [];
    private static PhaseTimings? ReadTimings(JsonElement message)
    {
        if (!message.TryGetProperty("timings", out var timings) || timings.ValueKind != JsonValueKind.Object) return null;
        return Read("countdownSeconds") is { } countdown && Read("answerSeconds") is { } answer && Read("suspenseSeconds") is { } suspense && Read("revealSeconds") is { } reveal && Read("rankingSeconds") is { } ranking
            ? new PhaseTimings(countdown, answer, suspense, reveal, ranking) : null;
        double? Read(string name) => timings.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number) ? number : null;
    }
    private static int ReadInt(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number) ? number : -1;
}

public sealed class GameClock(GameSession game, ILogger<GameClock> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try { await game.TickAsync(); }
                catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogError(ex, "Erro no relógio da partida"); }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
