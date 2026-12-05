namespace Informer.Core.Models
{
    public class PcMetrics
    {
        public float CpuLoadPercent { get; set; }
        public float CpuTempCelsius { get; set; }

        public float GpuLoadPercent { get; set; }
        public float GpuTempCelsius { get; set; }

        public float RamUsedGb { get; set; }
        public float RamTotalGb { get; set; }

        public DateTime LastReceived { get; set; } = DateTime.MinValue;

        public bool isOnline => (DateTime.Now - LastReceived).TotalSeconds <= 10;
    }
}
