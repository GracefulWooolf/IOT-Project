using Informer.App.HardwareEmulators;
using Informer.Core.Models;
using Informer.Core.Services;
using Informer.Providers.Weather;

const double Latitude = 58.01; //Широта Перми
const double Longitude = 56.25; //Долгота Перми

var state = new AppState
{
    CityName = "Пермь",
    Weather = new WeatherData { ConditionText = "Загрузка..."},
    //{
    //    Temperature = -5.4,
    //    ApparentTemperature = -9.1,
    //    WindSpeed = 3.5,
    //    Humidity = 84,
    //    PressureMmHg = 754,
    //    ConditionText = "Небольшой снег",
    //    IsOnline = true
    //},
    PcStats = new PcMetrics()
    //{
    //    CpuLoadPercent = 28,
    //    CpuTempCelsius = 52,
    //    GpuLoadPercent = 64,
    //    GpuTempCelsius = 61,
    //    RamUsedGb = 12.4f,
    //    RamTotalGb = 32.0f,
    //    LastReceived = DateTime.Now
    //}
};

var weatherProvider = new OpenMeteoProvider();
var navigation = new NavigationService(state);
var display = new ConsoleDisplayDriver();
var input = new KeyboardInputSimulator();

using var cts = new CancellationTokenSource();

async Task RefreshWeatherAsync()
{
    var freshWeather = await weatherProvider.GetCurrentWeatherAsync(Latitude, Longitude, cts.Token);
    if (freshWeather != null)
    {
        state.Weather = freshWeather;
    }
    else
    {
        state.Weather.IsOnline = false;
    }
    display.Render(state);
}

input.ActionTriggered += action =>
{
    navigation.HandleInput(action);
    display.Render(state);
};

navigation.ForceRefreshRequested += async () =>
{
    state.Weather.ConditionText = "Обновление...";
    display.Render(state);
    await RefreshWeatherAsync();
};

input.ExitRequested += () => cts.Cancel();
_ = input.StartListeningAsync(cts.Token);

await RefreshWeatherAsync();

_ = Task.Run(async () =>
{
    while (!cts.Token.IsCancellationRequested)
    {
        await Task.Delay(TimeSpan.FromMinutes(15), cts.Token);
        await RefreshWeatherAsync();
    }
}, cts.Token);

try
{
    while (!cts.Token.IsCancellationRequested)
    {
        state.PcStats.LastReceived = DateTime.Now;

        display.Render(state);
        await Task.Delay(1000, cts.Token);
    }
}
catch (TaskCanceledException)
{

}
finally
{
    display.Clear();
    Console.WriteLine("Информер остановлен.");
}