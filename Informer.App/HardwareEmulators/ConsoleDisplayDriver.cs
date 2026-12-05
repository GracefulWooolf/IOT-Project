using System.Text;
using Informer.Core.Enums;
using Informer.Core.Interfaces;
using Informer.Core.Models;

namespace Informer.App.HardwareEmulators
{
    public class ConsoleDisplayDriver : IDisplayDriver
    {
        private const int ScreenWidth = 22;

        public ConsoleDisplayDriver()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.CursorVisible = false;
            Console.Clear();
        }

        public void Render(AppState state)
        {
            Console.SetCursorPosition(0, 0);

            var lines = new List<string>();

            if (state.IsSleepMode)
            {
                lines.Add("");
                lines.Add("");
                lines.Add("    [ SLEEP MODE ]    ");
                lines.Add("   Экран приглушен    ");
                lines.Add(" Нажмите любую кнопку ");
                lines.Add("");
                lines.Add("");
            }
            else
            {
                switch (state.CurrentScreen)
                {
                    case ScreenType.MainWeather:
                        BuildMainWeatherScreen(state, lines);
                        break;
                    case ScreenType.WetherDetails:
                        BuildWeatherDetailsScreen(state, lines);
                        break;
                    case ScreenType.PcMonitor:
                        BuildPcMonitorScreen(state, lines);
                        break;
                }
            }

            //Отрисовка рамки устройства Waveshare 1.3" OLED
            var sb = new StringBuilder();
            sb.AppendLine("╔══════════════════════╗");
            foreach (var line in lines.Take(7))
            {
                string formatted = line.Length > ScreenWidth
                    ? line[..ScreenWidth]
                    : line.PadRight(ScreenWidth);
                sb.AppendLine($"║{formatted}║");
            }
            sb.AppendLine("╚══════════════════════╝");
            sb.AppendLine();
            sb.AppendLine("Управление (Эмулятор Waveshare HAT):");
            sb.AppendLine(" [← / →] Смена экрана    [↑ / ↓] Подстраница");
            sb.AppendLine(" [Enter] Обновить        [1] Домой [2] Сон [Esc] Выход");

            Console.Write(sb.ToString());
        }

        private void BuildMainWeatherScreen(AppState state, List<string> lines)
        {
            string time = DateTime.Now.ToString("HH:mm:ss");
            string date = DateTime.Now.ToString("dd.MM.yy");
            string status = state.Weather.IsOnline ? "●" : "○";

            lines.Add($"{time}| {date}| {status}");
            lines.Add("-----------------------");
            lines.Add("");
            lines.Add($"    Темп: {state.Weather.Temperature: +0.0; -0.0; 0.0} °C");
            lines.Add($"    {state.Weather.ConditionText}");
            lines.Add("");
            lines.Add("     [1/3] ● ○ ○     ");
        }

        private void BuildWeatherDetailsScreen(AppState state, List<string> lines)
        {
            lines.Add($" ПОГОДА: {state.CityName}");
            lines.Add("-----------------------");
            lines.Add($" Ощущ.: {state.Weather.ApparentTemperature: +0.0; -0.0; 0.0} °C");
            lines.Add($" Ветер: {state.Weather.WindSpeed:0.0} м/с");
            lines.Add($" Влажн.: {state.Weather.Humidity}%");
            lines.Add($" Давл.: {state.Weather.PressureMmHg:0}мм рт.ст.");
            lines.Add("     [2/3] ○ ● ○     ");
        }

        private void BuildPcMonitorScreen(AppState state, List<string> lines)
        {
            if (!state.PcStats.isOnline)
            {
                lines.Add(" PC HARDWARE MONITOR ");
                lines.Add("-----------------------");
                lines.Add("");
                lines.Add("     [ PC OFFLINE ]      ");
                lines.Add(" Ожидание данных... ");
                lines.Add("");
                lines.Add("     [3/3] ○ ○ ●     ");
                return;
            }

            if(state.SubPage == 0)
            {
                lines.Add(" PC MONITOR (Стр.1/2)");
                lines.Add("-----------------------");
                lines.Add($" CPU: {state.PcStats.CpuLoadPercent,4:0}%   {state.PcStats.CpuTempCelsius,4:0}°C");
                lines.Add($" GPU: {state.PcStats.GpuLoadPercent,4:0}%   {state.PcStats.GpuTempCelsius,4:0}°C");
                lines.Add($" RAM: {state.PcStats.RamUsedGb:0.0}/{state.PcStats.RamTotalGb:0.0} GB");
                lines.Add("");
                lines.Add(" [3/3] ○ ○ ● [↓] Еще");
            }
            else
            {
                lines.Add(" PC MONITOR (Стр.2/2)");
                lines.Add("-----------------------");
                lines.Add($" Пакет: {state.PcStats.LastReceived:HH:mm:ss}");
                lines.Add(" Статус: Подключен       ");
                lines.Add(" Сеть: UDP OK");
                lines.Add("");
                lines.Add("[3/3] ○ ○ ● [↑] Назад");
            }
        }

        public void Clear()
        {
            Console.Clear();
            Console.CursorVisible = true;
        }
    }
}
