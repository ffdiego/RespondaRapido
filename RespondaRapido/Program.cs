using Microsoft.Extensions.Options;
using RespondaRapido.Domain;
using RespondaRapido.Infrastructure;
var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<QuizSettings>(builder.Configuration.GetSection(QuizSettings.SectionName));
builder.Services.AddSingleton<IQuestionCatalog, CsvQuestionCatalog>();
builder.Services.AddSingleton<IPrizeLadder, PrizeLadder>();
builder.Services.AddSingleton<IScoringPolicy, CorrectAnswerScoringPolicy>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IQuestionPicker, RandomQuestionPicker>();
builder.Services.AddSingleton<GameSession>();
builder.Services.AddHostedService<GameClock>();
builder.Services.AddHostedService<BrowserLauncher>();
// Sem porta escolhida, o padrão do ASP.NET só aceitaria conexões desta máquina, e os celulares ficariam de fora.
if (string.IsNullOrEmpty(builder.Configuration["urls"])) builder.WebHost.UseUrls("http://0.0.0.0:5078");
var app = builder.Build();
var disconnectSeconds = Math.Clamp(app.Services.GetRequiredService<IOptions<QuizSettings>>().Value.DisconnectSeconds, 3, 120);
// Sem o timeout, um celular que apaga a tela ou perde o Wi-Fi seguraria a pergunta aberta até o fim do prazo.
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(disconnectSeconds / 3), KeepAliveTimeout = TimeSpan.FromSeconds(disconnectSeconds * 2 / 3) });
app.UseDefaultFiles(); app.UseStaticFiles();
app.MapFallbackToFile("index.html");
app.MapGet("/api/materias", (IQuestionCatalog catalog) => catalog.Subjects);
app.Map("/ws", async (HttpContext context, GameSession game) => {
    if (!context.WebSockets.IsWebSocketRequest) { context.Response.StatusCode = 400; return; }
    using var socket = await context.WebSockets.AcceptWebSocketAsync();
    await game.HandleConnectionAsync(socket, context.RequestAborted);
});
app.Run();
