using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Informer.Core.Models;
using LibreHardwareMonitor.Hardware;

const string TargetIp = "127.0.0.1"; //Поменять на 192.168.56.101 когда перекину на VirtualBox
const int TargetPort = 5005;

var computer = new Computer
{
    IsCpuEnabled = true,
    IsGpuEnabled = true,
    IsMemoryEnabled = true
};

computer.Open();
using var udpClient = new UdpClient();

try
{
    while (true)
    {
        var metrics = CollectMetrics(computer);
        string json = JsonSerializer.Serialize(metrics);
        byte[] bytes = Encoding.UTF8.GetBytes(json);

        await udpClient.SendAsync(bytes, bytes.Length, TargetIp, TargetPort);
        await Task.Delay(2000);
    }
}
finally
{
    computer.Close();
}

static PcMetrics CollectMetrics(Computer computer)
{
    var metrics = new PcMetrics();
    float ramAvailable = 0;

    foreach (var hardware in computer.Hardware)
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
                else if (sensor.SensorType == SensorType.Temperature && sensor.Value.HasValue && sensor.Value > 0)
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

    metrics.RamTotalGb = metrics.RamUsedGb + ramAvailable;
    return metrics;
}