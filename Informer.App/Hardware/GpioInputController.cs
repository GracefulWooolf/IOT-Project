using System.Device.Gpio;
using Informer.Core.Enums;
using Informer.Core.Interfaces;

namespace Informer.App.Hardware;

public class GpioInputController : IInputController, IDisposable
{
    private GpioController? _gpio;
    private readonly bool _isHardwareAvailable;

    private static readonly Dictionary<int, InputAction> PinMap = new()
    {
        { 6,  InputAction.Up },     // Джойстик Вверх
        { 19, InputAction.Down },   // Джойстик Вниз
        { 5,  InputAction.Left },   // Джойстик Влево
        { 26, InputAction.Right },  // Джойстик Вправо
        { 13, InputAction.Key1 },   // Нажатие на джойстик
        { 21, InputAction.Key1 },   // Кнопка KEY1 (обновить погоду)
        { 20, InputAction.Key2 },   // Кнопка KEY2 (ночной режим)
        { 16, InputAction.Key3 }    // Кнопка KEY3 (домой)
    };

    private const int StatusLedPin = 17; // Выход: светодиод тревоги при нагреве CPU > 80°C

    public event Action<InputAction>? ActionTriggered;
    public event Action? ExitRequested;

    public string ModeDescription => _isHardwareAvailable
        ? "Hardware GPIO (/dev/gpiomem)"
        : "Virtual GPIO Emulation (VirtualBox/PC)";

    public GpioInputController()
    {
        if (OperatingSystem.IsLinux() && Directory.Exists("/dev/gpiomem"))
        {
            try
            {
                _gpio = new GpioController();
                foreach (var pin in PinMap.Keys)
                {
                    _gpio.OpenPin(pin, PinMode.InputPullUp);
                    _gpio.RegisterCallbackForPinValueChangedEvent(pin, PinEventTypes.Falling, OnPinPressed);
                }
                _gpio.OpenPin(StatusLedPin, PinMode.Output);
                _gpio.Write(StatusLedPin, PinValue.Low);
                _isHardwareAvailable = true;
            }
            catch
            {
                _isHardwareAvailable = false;
            }
        }
    }

    private void OnPinPressed(object sender, PinValueChangedEventArgs args)
    {
        if (PinMap.TryGetValue(args.PinNumber, out var action))
            ActionTriggered?.Invoke(action);
    }

    public void SetAlertLed(bool isOn)
    {
        if (_isHardwareAvailable && _gpio != null)
            _gpio.Write(StatusLedPin, isOn ? PinValue.High : PinValue.Low);
    }

    public Task StartListeningAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public void Dispose() => _gpio?.Dispose();
}