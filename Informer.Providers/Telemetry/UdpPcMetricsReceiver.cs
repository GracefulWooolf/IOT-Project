using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Informer.Core.Models;

namespace Informer.Providers.Telemetry;

public class UdpPcMetricsReceiver
{
    private readonly int _port;

    public UdpPcMetricsReceiver(int port = 5005)
    {
        _port = port;
    }

    public async Task StartListeningAsync(Action<PcMetrics> onMetricsReceived, CancellationToken cancellationToken)
    {
        using var udpClient = new UdpClient(_port);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var result = await udpClient.ReceiveAsync(cancellationToken);
                string json = Encoding.UTF8.GetString(result.Buffer);

                var metrics = JsonSerializer.Deserialize<PcMetrics>(json);
                if (metrics != null)
                {
                    metrics.LastReceived = DateTime.Now;
                    onMetricsReceived(metrics);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {

            }
        }
    }
}