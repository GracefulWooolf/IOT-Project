using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Informer.Core.Models;
using LibreHardwareMonitor.Hardware;

const string TargetIp = "192.168.56.101";
const int TelemetryPort = 5005;
const int ApiPort = 5000;

var computer = new Computer
{
    IsCpuEnabled = true,
    IsGpuEnabled = true,
    IsMemoryEnabled = true
};

computer.Open();
using var udpClient = new UdpClient();

int failedChecks = 0;

try
{
    while (true)
    {
        bool isInformerAlive = await IsTcpPortOpenAsync(TargetIp, ApiPort, timeoutMs: 500);

        if (!isInformerAlive)
        {
            failedChecks++;
            if (failedChecks >= 5)
            {
                break;
            }
        }
        else
        {
            failedChecks = 0;

            var metrics = CollectMetrics(computer);
            string json = JsonSerializer.Serialize(metrics);
            byte[] bytes = Encoding.UTF8.GetBytes(json);

            await udpClient.SendAsync(bytes, bytes.Length, TargetIp, TelemetryPort);
        }

        await Task.Delay(2000);
    }
}
finally
{
    computer.Close();
}

static async Task<bool> IsTcpPortOpenAsync(string host, int port, int timeoutMs)
{
    try
    {
        using var client = new TcpClient();
        var connectTask = client.ConnectAsync(host, port);
        var completed = await Task.WhenAny(connectTask, Task.Delay(timeoutMs));
        return completed == connectTask && client.Connected;
    }
    catch
    {
        return false;
    }
}

static PcMetrics CollectMetrics(Computer computer)
{
    var metrics = new PcMetrics();
    float ramAvailable = 0;

    foreach (var hardware in computer.Hardware)
    {
        try
        {
            hardware.Update();

            if (hardware.HardwareType == HardwareType.Cpu)
            {
                foreach (var sensor in hardware.Sensors)
                {
                    if (sensor.SensorType == SensorType.Load && sensor.Name.Contains("Total"))
                    {
                        metrics.CpuLoadPercent = sensor.Value ?? 0;
                    }
                    else if (sensor.SensorType == SensorType.Temperature && sensor.Value is > 0)
                    {
                        if (sensor.Name.Contains("Package") || sensor.Name.Contains("Tctl") || sensor.Name.Contains("Tdie") || metrics.CpuTempCelsius == 0)
                        {
                            metrics.CpuTempCelsius = sensor.Value.Value;
                        }
                    }
                }
            }
            else if (hardware.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd or HardwareType.GpuIntel)
            {
                foreach (var sensor in hardware.Sensors)
                {
                    if (sensor.SensorType == SensorType.Load && sensor.Name.Contains("Core"))
                        metrics.GpuLoadPercent = sensor.Value ?? 0;
                    else if (sensor.SensorType == SensorType.Temperature && sensor.Name.Contains("Core"))
                        metrics.GpuTempCelsius = sensor.Value ?? 0;
                }
            }
            else if (hardware.HardwareType == HardwareType.Memory)
            {
                foreach (var sensor in hardware.Sensors)
                {
                    if (sensor.SensorType == SensorType.Data && sensor.Name.Contains("Memory Used"))
                        metrics.RamUsedGb = sensor.Value ?? 0;
                    else if (sensor.SensorType == SensorType.Data && sensor.Name.Contains("Memory Available"))
                        ramAvailable = sensor.Value ?? 0;
                }
            }
        }
        catch { }
    }

    metrics.RamTotalGb = metrics.RamUsedGb + ramAvailable;
    return metrics;
}