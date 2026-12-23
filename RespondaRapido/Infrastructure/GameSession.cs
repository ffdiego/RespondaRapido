using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using RespondaRapido.Domain;

namespace RespondaRapido.Infrastructure;

/// <summary>Liga os WebSockets à partida: valida mensagens, serializa o acesso ao <see cref="Match"/> e distribui o estado.</summary>
public sealed class GameSession(IQuestionCatalog catalog, IPrizeLadder ladder, IScoringPolicy scoring, IQuestionPicker picker,
    IOptions<QuizSettings> settings, TimeProvider time, ILogger<GameSession> logger)
{
    private const int MaxMessageBytes = 4096;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly object gate = new();
    private readonly Match match = new(catalog.Questions, catalog.Subjects, ladder, scoring, picker, PhaseTimings.From(settings.Value));
    private readonly ConcurrentDictionary<WebSocket, SemaphoreSlim> sendLocks = new();
    private readonly Dictionary<string, WebSocket> phones = [];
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
                case "join": await RunPhoneAsync(socket, ReadString(hello, "name").Trim(), ct); break;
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
            await ReadCommandsAsync(socket, message => ReadString(message, "type") switch
            {
                "start" => match.Start(ReadStringArray(message, "subjects"), Now),
                // Um toque duplo ou atrasado traz a fase antiga e é ignorado, em vez de pular a seguinte.
                "next" => ReadString(message, "phase") == match.Phase.ToString() ? match.Advance(Now) : null,
                "restart" => match.Restart(),
                _ => "Comando desconhecido."
            }, ct);
        }
        finally { lock (gate) host = null; }
    }

    private async Task RunPhoneAsync(WebSocket socket, string name, CancellationToken ct)
    {
        var min = Math.Clamp(settings.Value.LobbyNameMinLength, 1, 40);
        var max = Math.Clamp(settings.Value.LobbyNameMaxLength, min, 40);
        var id = Guid.NewGuid().ToString("N");
        string? error;
        lock (gate)
        {
            if (host is null) error = "A tela do anfitrião ainda não está aberta.";
            else if (name.Length < min || name.Length > max || name.Any(char.IsControl)) error = $"Use um nome entre {min} e {max} caracteres.";
            else error = match.Join(id, name);
            if (error is null) phones[id] = socket;
        }
        if (error is not null) { await RejectAsync(socket, error); return; }
        try
        {
            await BroadcastAsync();
            await ReadCommandsAsync(socket, message => ReadString(message, "type") == "answer"
                ? match.Answer(id, ReadInt(message, "option"), Now) : "Comando desconhecido.", ct);
        }
        finally
        {
            lock (gate) { phones.Remove(id); match.Leave(id, Now); }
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
            ? value.EnumerateArray().Take(20).Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? "").ToArray() : [];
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
