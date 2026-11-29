using FreqSweeper.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FreqSweeper.Data;

/// <summary>
/// Defines tables and configurations for the database. An instance of this
/// class is what the application uses to interface with the database. Instances
/// of repository classes receive an instance of this class through dependency
/// injection and uses it to send their queries and receive their results.
/// </summary>
/// <param name="options"></param>
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<User, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<Instrument> Instruments => Set<Instrument>();

    public DbSet<Measurement> Measurements => Set<Measurement>();

    public DbSet<FrequencySweep> FrequencySweeps => Set<FrequencySweep>();

    public DbSet<FrequencySweepPoint> FrequencySweepPoints =>
        Set<FrequencySweepPoint>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Additional database settings can be configured on modelBuilder.

        // Configures Measurements table as a base table that specific
        // measurement tables like FrequencySweeps inherit from.
        modelBuilder.Entity<Measurement>().UseTptMappingStrategy();
    }
}
