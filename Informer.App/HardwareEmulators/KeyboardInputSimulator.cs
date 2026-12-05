using Informer.Core.Enums;
using Informer.Core.Interfaces;

namespace Informer.App.HardwareEmulators
{
    public class KeyboardInputSimulator : IInputController
    {
        public event Action<InputAction>? ActionTriggered;
        public event Action? ExitRequested;

        public Task StartListeningAsync(CancellationToken cancellationToken)
        {
            return Task.Run(() =>
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    if (!Console.KeyAvailable)
                    {
                        Thread.Sleep(50);
                        continue;
                    }

                    var keyInfo = Console.ReadKey(intercept: true);
                    var action = keyInfo.Key switch
                    {
                        ConsoleKey.LeftArrow => InputAction.Left,
                        ConsoleKey.RightArrow => InputAction.Right,
                        ConsoleKey.UpArrow => InputAction.Up,
                        ConsoleKey.DownArrow => InputAction.Down,
                        ConsoleKey.Enter => InputAction.CenterPress,
                        ConsoleKey.D1 or ConsoleKey.NumPad1 => InputAction.Key1,
                        ConsoleKey.D2 or ConsoleKey.NumPad2 => InputAction.Key2,
                        ConsoleKey.D3 or ConsoleKey.NumPad3 => InputAction.Key3,
                        _ => InputAction.None
                    };

                    if (keyInfo.Key == ConsoleKey.Escape)
                    {
                        ExitRequested?.Invoke();
                        break;
                    }

                    if (action != InputAction.None)
                    {
                        ActionTriggered?.Invoke(action);
                    }
                }
            }, cancellationToken);
        }
    }
}
