using Informer.Core.Models;

namespace Informer.Core.Interfaces
{
    public interface IWeatherProvider
    {
        Task<WeatherData?> GetCurrentWeatherAsync(double latitude, double longitude, CancellationToken cancelattionToken = default);
    }
}
