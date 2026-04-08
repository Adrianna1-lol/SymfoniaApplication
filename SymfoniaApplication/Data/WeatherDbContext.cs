using Microsoft.EntityFrameworkCore;
using SymfoniaApplication.Models;

namespace SymfoniaApplication.Data;

public class WeatherDbContext : DbContext
{
    public WeatherDbContext(DbContextOptions<WeatherDbContext> options) : base(options) { }

    public DbSet<WeatherRecord> WeatherRecords => Set<WeatherRecord>();
}
