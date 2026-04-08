namespace SymfoniaApplication.Models.Dtos;

public record WeatherStatsDto(
    int TotalQueries,
    string MostQueriedCity,
    double AverageTemperature,
    double MinTemperature,
    double MaxTemperature);
