using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SymfoniaApplication.Data;
using SymfoniaApplication.Models;
using SymfoniaApplication.Models.Dtos;

namespace SymfoniaApplication.Services;

public class WeatherService : IWeatherService
{
    private readonly HttpClient _httpClient;
    private readonly WeatherDbContext _db;
    private readonly IGeocodingService _geocoding;
    private readonly ILogger<WeatherService> _logger;

    public WeatherService(
        HttpClient httpClient,
        WeatherDbContext db,
        IGeocodingService geocoding,
        ILogger<WeatherService> logger)
    {
        _httpClient = httpClient;
        _db = db;
        _geocoding = geocoding;
        _logger = logger;
    }

    public async Task<WeatherResponseDto?> FetchAndStoreAsync(string city)
    {
        var location = await _geocoding.SearchCityAsync(city);
        if (location is null)
            return null;

        try
        {
            var lat = location.Latitude.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var lon = location.Longitude.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var url = $"https://api.open-meteo.com/v1/forecast?latitude={lat}&longitude={lon}" +
                      "&current=temperature_2m,relative_humidity_2m,wind_speed_10m,weather_code" +
                      "&daily=temperature_2m_max,temperature_2m_min,weather_code,precipitation_sum" +
                      "&forecast_days=7&timezone=auto";

            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var current = doc.RootElement.GetProperty("current");
            var daily = doc.RootElement.GetProperty("daily");

            var times = daily.GetProperty("time");
            var maxTemps = daily.GetProperty("temperature_2m_max");
            var minTemps = daily.GetProperty("temperature_2m_min");
            var dayCodes = daily.GetProperty("weather_code");
            var precips = daily.GetProperty("precipitation_sum");

            var forecast = new List<ForecastDayDto>(times.GetArrayLength());
            for (int i = 0; i < times.GetArrayLength(); i++)
            {
                forecast.Add(new ForecastDayDto(
                    DateOnly.Parse(times[i].GetString()!),
                    Math.Round(maxTemps[i].GetDouble(), 1),
                    Math.Round(minTemps[i].GetDouble(), 1),
                    GetWeatherDescription(dayCodes[i].GetInt32()),
                    Math.Round(precips[i].GetDouble(), 1)
                ));
            }

            var record = new WeatherRecord
            {
                City = location.Name,
                Country = location.Country,
                Latitude = location.Latitude,
                Longitude = location.Longitude,
                Temperature = current.GetProperty("temperature_2m").GetDouble(),
                RelativeHumidity = current.GetProperty("relative_humidity_2m").GetInt32(),
                WindSpeed = current.GetProperty("wind_speed_10m").GetDouble(),
                WeatherCode = current.GetProperty("weather_code").GetInt32(),
                WeatherDescription = GetWeatherDescription(current.GetProperty("weather_code").GetInt32()),
                FetchedAt = DateTime.UtcNow
            };

            _db.WeatherRecords.Add(record);
            await _db.SaveChangesAsync();

            return ToDto(record, forecast);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to fetch weather for city: {City}", city);
            return null;
        }
    }

    public async Task<IEnumerable<WeatherResponseDto>> GetHistoryAsync(string? city = null)
    {
        var query = _db.WeatherRecords.AsQueryable();

        if (!string.IsNullOrWhiteSpace(city))
            query = query.Where(r => r.City.ToLower().Contains(city.ToLower()));

        var records = await query.OrderByDescending(r => r.FetchedAt).ToListAsync();
        return records.Select(r => ToDto(r));
    }

    public async Task<bool> DeleteRecordAsync(int id)
    {
        var record = await _db.WeatherRecords.FindAsync(id);
        if (record is null) return false;

        _db.WeatherRecords.Remove(record);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<WeatherStatsDto?> GetStatsAsync()
    {
        var records = await _db.WeatherRecords.ToListAsync();
        if (records.Count == 0) return null;

        var mostQueried = records
            .GroupBy(r => r.City)
            .OrderByDescending(g => g.Count())
            .First().Key;

        return new WeatherStatsDto(
            records.Count,
            mostQueried,
            Math.Round(records.Average(r => r.Temperature), 1),
            records.Min(r => r.Temperature),
            records.Max(r => r.Temperature)
        );
    }

    private static WeatherResponseDto ToDto(WeatherRecord r, IReadOnlyList<ForecastDayDto>? forecast = null) => new(
        r.Id, r.City, r.Country, r.Latitude, r.Longitude,
        r.Temperature, r.RelativeHumidity, r.WindSpeed,
        r.WeatherDescription, r.FetchedAt,
        forecast ?? []);

    private static string GetWeatherDescription(int code) => code switch
    {
        0 => "Clear sky",
        1 => "Mainly clear",
        2 => "Partly cloudy",
        3 => "Overcast",
        45 or 48 => "Foggy",
        51 or 53 or 55 => "Drizzle",
        56 or 57 => "Freezing drizzle",
        61 or 63 or 65 => "Rain",
        66 or 67 => "Freezing rain",
        71 or 73 or 75 => "Snow fall",
        77 => "Snow grains",
        80 or 81 or 82 => "Rain showers",
        85 or 86 => "Snow showers",
        95 => "Thunderstorm",
        96 or 99 => "Thunderstorm with hail",
        _ => "Unknown"
    };
}
