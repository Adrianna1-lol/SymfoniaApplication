using System.Text.Json;

namespace SymfoniaApplication.Services;

public class GeocodingService : IGeocodingService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<GeocodingService> _logger;

    public GeocodingService(HttpClient httpClient, ILogger<GeocodingService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<GeocodingResult?> SearchCityAsync(string city)
    {
        try
        {
            var url = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(city)}&count=1&language=en&format=json";
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

            if (!doc.RootElement.TryGetProperty("results", out var results) || results.GetArrayLength() == 0)
                return null;

            var first = results[0];
            return new GeocodingResult(
                first.GetProperty("name").GetString()!,
                first.GetProperty("country").GetString()!,
                first.GetProperty("latitude").GetDouble(),
                first.GetProperty("longitude").GetDouble()
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Geocoding failed for city: {City}", city);
            return null;
        }
    }
}
