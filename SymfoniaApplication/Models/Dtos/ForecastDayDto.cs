namespace SymfoniaApplication.Models.Dtos;

public record ForecastDayDto(
    DateOnly Date,
    double MaxTemperature,
    double MinTemperature,
    string WeatherDescription,
    double PrecipitationSum);
