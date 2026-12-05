namespace Informer.Core.Models
{
    public class WeatherData
    {
        public double Temperature { get; set; }
        public double ApparentTemperature { get; set;  }
        public double WindSpeed { get; set; }
        public int Humidity { get; set; }
        public double PressureMmHg { get; set; }
        public string ConditionText { get; set; } = "Нет данных";
        public DateTime LastUpdated { get; set; } = DateTime.MinValue;
        public bool IsOnline { get; set; }
    }
}
