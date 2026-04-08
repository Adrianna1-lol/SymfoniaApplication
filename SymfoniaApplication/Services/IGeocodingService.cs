namespace SymfoniaApplication.Services;

public interface IGeocodingService
{
    Task<GeocodingResult?> SearchCityAsync(string city);
}

public record GeocodingResult(string Name, string Country, double Latitude, double Longitude);
