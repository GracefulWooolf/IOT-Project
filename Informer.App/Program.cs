using Informer.App.Hardware;
using Informer.App.HardwareEmulators;
using Informer.Core.Enums;
using Informer.Core.Models;
using Informer.Core.Services;
using Informer.Providers.Telemetry;
using Informer.Providers.Weather;

const double Latitude = 58.01;  // Широта Перми
const double Longitude = 56.25; // Долгота Перми

var state = new AppState
{
    CityName = "Пермь",
    Weather = new WeatherData { ConditionText = "Загрузка..." },
    PcStats = new PcMetrics()
};

var weatherProvider = new OpenMeteoProvider();
var navigation = new NavigationService(state);
var display = new ConsoleDisplayDriver();
var keyboardInput = new KeyboardInputSimulator();
using var gpioInput = new GpioInputController();

using var cts = new CancellationTokenSource();

async Task RefreshWeatherAsync()
{
    var fresh = await weatherProvider.GetCurrentWeatherAsync(Latitude, Longitude, cts.Token);
    if (fresh != null) state.Weather = fresh;
    else state.Weather.IsOnline = false;
    display.Render(state);
}

void HandleUserAction(InputAction action)
{
    navigation.HandleInput(action);
    display.Render(state);
}

keyboardInput.ActionTriggered += HandleUserAction;
gpioInput.ActionTriggered += HandleUserAction;
keyboardInput.ExitRequested += () => cts.Cancel();

navigation.ForceRefreshRequested += async () =>
{
    state.Weather.ConditionText = "Обновление...";
    display.Render(state);
    await RefreshWeatherAsync();
};

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5000);
});

var app = builder.Build();

app.MapGet("/api/state", () => Results.Ok(new
{
    GpioMode = gpioInput.ModeDescription,
    CurrentScreen = state.CurrentScreen.ToString(),
    SubPage = state.SubPage,
    IsSleepMode = state.IsSleepMode,
    City = state.CityName,
    Weather = state.Weather,
    PcMonitor = state.PcStats
}));

app.MapPost("/api/control/{action}", (string action) =>
{
    if (Enum.TryParse<InputAction>(action, true, out var parsedAction))
    {
        HandleUserAction(parsedAction);
        return Results.Ok(new { Executed = parsedAction.ToString(), Screen = state.CurrentScreen.ToString() });
    }
    return Results.BadRequest("Unknown action. Use: Left, Right, Up, Down, Key1, Key2, Key3");
});

app.MapPost("/api/sleep", () =>
{
    HandleUserAction(InputAction.Key2);
    return Results.Ok(new { IsSleepMode = state.IsSleepMode });
});

app.MapPost("/api/weather/refresh", async () =>
{
    await RefreshWeatherAsync();
    return Results.Ok(state.Weather);
});

_ = app.RunAsync(cts.Token);

_ = keyboardInput.StartListeningAsync(cts.Token);
_ = gpioInput.StartListeningAsync(cts.Token);

await RefreshWeatherAsync();

_ = Task.Run(async () =>
{
    while (!cts.Token.IsCancellationRequested)
    {
        await Task.Delay(TimeSpan.FromMinutes(15), cts.Token);
        await RefreshWeatherAsync();
    }
}, cts.Token);

var pcReceiver = new UdpPcMetricsReceiver(port: 5005);
_ = pcReceiver.StartListeningAsync(metrics =>
{
    state.PcStats = metrics;
    gpioInput.SetAlertLed(metrics.CpuTempCelsius > 80);
}, cts.Token);

try
{
    while (!cts.Token.IsCancellationRequested)
    {
        display.Render(state);
        await Task.Delay(1000, cts.Token);
    }
}
catch (TaskCanceledException) { }
finally
{
    display.Clear();
    Console.WriteLine("Информер остановлен.");
}