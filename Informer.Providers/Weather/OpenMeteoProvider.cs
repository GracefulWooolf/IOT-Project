//using System.Diagnostics;
//using System.Globalization;
//using System.Text.Json;
//using Informer.Core.Interfaces;
//using Informer.Core.Models;

//namespace Informer.Providers.Weather;

//public class OpenMeteoProvider : IWeatherProvider
//{
//    public async Task<WeatherData?> GetCurrentWeatherAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
//    {
//        // Используем надежный открытый сервис wttr.in в формате JSON (j1)
//        string url = "https://wttr.in";

//        try
//        {
//            var startInfo = new ProcessStartInfo
//            {
//                FileName = "curl.exe",
//                Arguments = $"-s -k -L --max-time 8 \"{url}\"",
//                RedirectStandardOutput = true,
//                UseShellExecute = false,
//                CreateNoWindow = true
//            };

//            using var process = Process.Start(startInfo);
//            if (process == null) return null;

//            string json = await process.StandardOutput.ReadToEndAsync(cancellationToken);
//            await process.WaitForExitAsync(cancellationToken);

//            if (string.IsNullOrWhiteSpace(json))
//            {
//                return new WeatherData
//                {
//                    ConditionText = "Пустой ответ от curl",
//                    IsOnline = false
//                };
//            }

//            using var doc = JsonDocument.Parse(json);
//            var current = doc.RootElement.GetProperty("current_condition")[0];

//            double temp = double.Parse(current.GetProperty("temp_C").GetString() ?? "0", CultureInfo.InvariantCulture);
//            double feelsLike = double.Parse(current.GetProperty("FeelsLikeC").GetString() ?? "0", CultureInfo.InvariantCulture);
//            int humidity = int.Parse(current.GetProperty("humidity").GetString() ?? "0", CultureInfo.InvariantCulture);
//            double windKmph = double.Parse(current.GetProperty("windspeedKmph").GetString() ?? "0", CultureInfo.InvariantCulture);
//            double pressureMb = double.Parse(current.GetProperty("pressure").GetString() ?? "1013", CultureInfo.InvariantCulture);

//            string desc = "Облачно";
//            if (current.TryGetProperty("lang_ru", out var langRu) && langRu.GetArrayLength() > 0)
//            {
//                desc = langRu[0].GetProperty("value").GetString() ?? desc;
//            }
//            else if (current.TryGetProperty("weatherDesc", out var wDesc) && wDesc.GetArrayLength() > 0)
//            {
//                desc = wDesc[0].GetProperty("value").GetString() ?? desc;
//            }

//            return new WeatherData
//            {
//                Temperature = temp,
//                ApparentTemperature = feelsLike,
//                Humidity = humidity,
//                WindSpeed = Math.Round(windKmph / 3.6, 1), // Переводим км/ч в м/с
//                PressureMmHg = Math.Round(pressureMb * 0.75006, 0),
//                ConditionText = desc,
//                LastUpdated = DateTime.Now,
//                IsOnline = true
//            };
//        }
//        catch (Exception ex)
//        {
//            return new WeatherData
//            {
//                ConditionText = ex.Message,
//                IsOnline = false
//            };
//        }
//    }
//}

using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Informer.Core.Interfaces;
using Informer.Core.Models;

namespace Informer.Providers.Weather;

public class OpenMeteoProvider : IWeatherProvider
{
    public async Task<WeatherData?> GetCurrentWeatherAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        string lat = latitude.ToString(CultureInfo.InvariantCulture);
        string lon = longitude.ToString(CultureInfo.InvariantCulture);

        string host = "api" + "." + "open-meteo" + "." + "com";

        var uriBuilder = new UriBuilder("https", host)
        {
            Path = "v1/forecast",
            Query = $"latitude={lat}&longitude={lon}&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,surface_pressure,wind_speed_10m&wind_speed_unit=ms"
        };
        string fullUrl = uriBuilder.Uri.ToString();

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = OperatingSystem.IsWindows() ? "curl.exe" : "curl",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            startInfo.ArgumentList.Add("-s");
            startInfo.ArgumentList.Add("-k");
            startInfo.ArgumentList.Add("-L");
            startInfo.ArgumentList.Add("--max-time");
            startInfo.ArgumentList.Add("8");
            startInfo.ArgumentList.Add(fullUrl);

            using var process = Process.Start(startInfo);
            if (process == null) return null;

            string json = await process.StandardOutput.ReadToEndAsync(cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            if (string.IsNullOrWhiteSpace(json)) return null;

            var dto = JsonSerializer.Deserialize<OpenMeteoResponse>(json);
            if (dto?.Current == null) return null;

            return new WeatherData
            {
                Temperature = dto.Current.Temperature,
                ApparentTemperature = dto.Current.ApparentTemperature,
                Humidity = dto.Current.Humidity,
                WindSpeed = dto.Current.WindSpeed,
                PressureMmHg = Math.Round(dto.Current.Pressure * 0.75006, 0),
                ConditionText = DecodeWeatherCode(dto.Current.WeatherCode),
                LastUpdated = DateTime.Now,
                IsOnline = true
            };
        }
        catch
        {
            return null;
        }
    }

    private static string DecodeWeatherCode(int code) => code switch
    {
        0 => "Ясно",
        1 or 2 => "Малооблачно",
        3 => "Пасмурно",
        45 or 48 => "Туман",
        51 or 53 or 55 => "Морось",
        61 or 63 or 65 => "Дождь",
        71 or 73 or 75 or 77 => "Снег",
        80 or 81 or 82 => "Ливень",
        85 or 86 => "Снегопад",
        95 or 96 or 99 => "Гроза",
        _ => "Облачно"
    };

    private class OpenMeteoResponse
    {
        [JsonPropertyName("current")]
        public CurrentBlock? Current { get; set; }
    }

    private class CurrentBlock
    {
        [JsonPropertyName("temperature_2m")]
        public double Temperature { get; set; }

        [JsonPropertyName("relative_humidity_2m")]
        public int Humidity { get; set; }

        [JsonPropertyName("apparent_temperature")]
        public double ApparentTemperature { get; set; }

        [JsonPropertyName("weather_code")]
        public int WeatherCode { get; set; }

        [JsonPropertyName("surface_pressure")]
        public double Pressure { get; set; }

        [JsonPropertyName("wind_speed_10m")]
        public double WindSpeed { get; set; }
    }
}