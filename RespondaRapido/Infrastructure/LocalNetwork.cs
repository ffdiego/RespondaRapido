using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace RespondaRapido.Infrastructure;

public static class LocalNetwork
{
    /// <summary>IPv4 desta máquina na rede local. Prefere interfaces com gateway, para evitar adaptadores virtuais.</summary>
    public static string? FindAddress()
    {
        try
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(nic => nic.OperationalStatus == OperationalStatus.Up && nic.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .Select(nic => nic.GetIPProperties())
                .OrderByDescending(ip => ip.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork && !g.Address.Equals(System.Net.IPAddress.Any)))
                .SelectMany(ip => ip.UnicastAddresses)
                .FirstOrDefault(address => address.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString();
        }
        catch (NetworkInformationException) { return null; }
    }
}
