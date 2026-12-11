using FreqSweeper.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FreqSweeper.Services.Scoped;

/// <summary>
/// Defines tables and configurations for the database. An instance of this
/// class is what the application uses to interface with the database. This
/// service is registered with a scoped lifetime but should not be injected
/// directly since this is a Blazor SSR application, instead inject an instance
/// of IDbContextFactory. For more information, read the description for
/// <see cref="EntityFrameworkServiceCollectionExtensions.AddDbContextFactory"/>
/// </summary>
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
