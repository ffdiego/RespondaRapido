namespace RespondaRapido.Infrastructure;

/// <summary>Endereço da tela grande, a partir de onde o servidor realmente está escutando.</summary>
public static class ScreenAddress
{
    /// <summary>`configured` só serve para apontar a outro servidor, como o do Vite; vazio, vale a porta real.</summary>
    public static Uri? Resolve(string configured, IEnumerable<string> listening)
    {
        if (!string.IsNullOrWhiteSpace(configured)) return new Uri(configured);
        if (listening.OrderBy(address => address.StartsWith("https:")).FirstOrDefault() is not { } first) return null;
        // 0.0.0.0, [::], + e * querem dizer "todas as interfaces": não são endereços que se possa abrir.
        return new Uri(first.Replace("://0.0.0.0", "://localhost").Replace("://[::]", "://localhost").Replace("://+", "://localhost").Replace("://*", "://localhost"));
    }

    public static Uri ForOtherDevices(Uri address, string? localNetworkAddress) =>
        address.IsLoopback && localNetworkAddress is not null ? new UriBuilder(address) { Host = localNetworkAddress }.Uri : address;
}
