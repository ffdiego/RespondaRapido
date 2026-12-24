using System.Diagnostics;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Options;
using RespondaRapido.Domain;

namespace RespondaRapido.Infrastructure;

public sealed class BrowserLauncher(
    IOptions<QuizSettings> settings,
    IServer server,
    IHostApplicationLifetime lifetime,
    ILogger<BrowserLauncher> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!settings.Value.OpenBrowserOnStart) return Task.CompletedTask;
        lifetime.ApplicationStarted.Register(OpenBrowser);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private void OpenBrowser()
    {
        var addresses = server.Features.Get<IServerAddressesFeature>()?.Addresses ?? [];
        if (ScreenAddress.Resolve(settings.Value.BrowserUrl, addresses) is not { } address) return;

        // Por SSH não há onde abrir janela, e um navegador de texto tomaria conta do terminal.
        if (OperatingSystem.IsLinux() && !HasDisplay())
        {
            logger.LogInformation("Abra {Address} no navegador da tela grande", ScreenAddress.ForOtherDevices(address, LocalNetwork.FindAddress()));
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(address.ToString()) { UseShellExecute = true });
            logger.LogInformation("Abrindo o navegador em {Address}", address);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Não foi possível abrir o navegador automaticamente em {Address}", address);
        }
    }

    private static bool HasDisplay() =>
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY")) || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"));
}
