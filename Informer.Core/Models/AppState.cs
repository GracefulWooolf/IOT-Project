using Informer.Core.Enums;

namespace Informer.Core.Models
{
    public class AppState
    {
        public string CityName { get; set; } = "Пермь";

        //Открытый сейчас слайд
        public ScreenType CurrentScreen { get; set; } = ScreenType.MainWeather;

        //Номер подстраницы внутри слайда (для прокрутки вверх/вниз)
        public int SubPage { get; set; } = 0;
        //Включен ли ночной спящий режим
        public bool IsSleepMode { get; set; } = false;
        //Актуальная погода
        public WeatherData Weather { get; set; } = new();
        //Актуальная нагрузка ПК
        public PcMetrics PcStats { get; set; } = new();
    }
}
