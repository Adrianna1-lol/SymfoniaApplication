using Microsoft.AspNetCore.Mvc;
using SymfoniaApplication.Services;

namespace SymfoniaApplication.Controllers;

[ApiController]
[Route("api/weather")]
public class WeatherController : ControllerBase
{
    private readonly IWeatherService _weatherService;

    public WeatherController(IWeatherService weatherService)
    {
        _weatherService = weatherService;
    }

    /// <summary>Fetches current weather for a city from Open-Meteo and stores the result.</summary>
    [HttpGet("current")]
    public async Task<IActionResult> GetCurrent([FromQuery] string city)
    {
        if (string.IsNullOrWhiteSpace(city))
            return BadRequest(new { error = "City name is required." });

        var result = await _weatherService.FetchAndStoreAsync(city);
        if (result is null)
            return NotFound(new { error = $"City '{city}' not found or weather data is unavailable." });

        return Ok(result);
    }

    /// <summary>Returns stored weather history, optionally filtered by city name.</summary>
    [HttpGet("history")]
    public async Task<IActionResult> GetHistory([FromQuery] string? city = null)
    {
        var history = await _weatherService.GetHistoryAsync(city);
        return Ok(history);
    }

    /// <summary>Deletes a weather record by its ID.</summary>
    [HttpDelete("history/{id:int}")]
    public async Task<IActionResult> DeleteRecord(int id)
    {
        var deleted = await _weatherService.DeleteRecordAsync(id);
        return deleted ? NoContent() : NotFound(new { error = $"Record {id} not found." });
    }

    /// <summary>Returns aggregated statistics across all stored weather records.</summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        var stats = await _weatherService.GetStatsAsync();
        if (stats is null)
            return Ok(new { message = "No data available yet. Search for some cities first!" });

        return Ok(stats);
    }
}
