using SymfoniaApplication.Models.Dtos;

namespace SymfoniaApplication.Services;

public interface IWeatherService
{
    Task<WeatherResponseDto?> FetchAndStoreAsync(string city);
    Task<IEnumerable<WeatherResponseDto>> GetHistoryAsync(string? city = null);
    Task<bool> DeleteRecordAsync(int id);
    Task<WeatherStatsDto?> GetStatsAsync();
}
