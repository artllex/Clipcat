using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Clipcat.Services;

public static class NetworkHelpers
{
    public static IPAddress GetActiveLocalIPv4()
    {
        var candidates = new List<(IPAddress Address, bool HasGateway, bool IsLan, string Id)>();
        foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
            {
                continue;
            }

            var properties = nic.GetIPProperties();
            var hasGateway = properties.GatewayAddresses.Any(gateway =>
                gateway.Address.AddressFamily == AddressFamily.InterNetwork &&
                !gateway.Address.Equals(IPAddress.Any));
            var isLan = nic.NetworkInterfaceType is NetworkInterfaceType.Wireless80211 or NetworkInterfaceType.Ethernet;
            foreach (var unicast in properties.UnicastAddresses)
            {
                if (unicast.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(unicast.Address) &&
                    !unicast.Address.Equals(IPAddress.Any) &&
                    !(unicast.Address.GetAddressBytes()[0] == 169 && unicast.Address.GetAddressBytes()[1] == 254))
                {
                    candidates.Add((unicast.Address, hasGateway, isLan, nic.Id));
                }
            }
        }

        return SelectLocalIPv4(candidates);
    }

    internal static IPAddress SelectLocalIPv4(IEnumerable<(IPAddress Address, bool HasGateway, bool IsLan, string Id)> candidates)
    {
        // A host-only adapter has no router. Prefer the LAN connected to a router,
        // regardless of the order Windows returns VirtualBox/WSL interfaces in.
        return candidates.OrderByDescending(candidate => candidate.HasGateway && candidate.IsLan)
            .ThenByDescending(candidate => candidate.HasGateway)
            .ThenByDescending(candidate => candidate.IsLan)
            .ThenBy(candidate => candidate.Id, StringComparer.Ordinal)
            .ThenBy(candidate => candidate.Address.ToString(), StringComparer.Ordinal)
            .Select(candidate => candidate.Address)
            .FirstOrDefault() ?? IPAddress.Loopback;
    }

    public static int BindWithPortFallback(IPAddress ipAddress, int startPort, out TcpListener listener)
    {
        var port = startPort;

        while (true)
        {
            try
            {
                listener = new TcpListener(ipAddress, port);
                listener.Start();
                return port;
            }
            catch (SocketException)
            {
                port++;
            }
        }
    }
}
