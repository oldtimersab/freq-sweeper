using FreqSweeper.Models;
using FreqSweeper.Models.Entities;
using FreqSweeper.Models.Enums;
// Disambiguates the entity from FreqSweeper.Models.FrequencySweepPoint.
using FrequencySweepPoint = FreqSweeper.Models.Entities.FrequencySweepPoint;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FreqSweeper.Data.Seeding;

/// <summary>
/// Development-only seeder that inserts a few completed mock frequency sweeps
/// (with points) so the measurement pages can be developed without a physical
/// RTB22. Only runs when the Measurements data is empty, so restarting the app
/// never duplicates rows. Must only be invoked from
/// <c>Program.cs</c> behind <c>builder.Environment.IsDevelopment()</c>.
/// </summary>
public static class MockMeasurementSeeder
{
  private const string AdminUserName = "admin@localhost";
  private const string AdminPassword = "Admin123!"; // Development-only mock credential.

  /// <summary>
  /// Seeds 3 completed frequency sweeps (10 Hz to 100 kHz, 100 log-spaced
  /// points each) with different cutoff frequencies and quality factors so
  /// the Bode plots look visibly different. Does nothing if any measurement
  /// already exists in the database.
  /// </summary>
  public static async Task SeedAsync(
      IServiceProvider services, CancellationToken ct = default)
  {
    var db = services.GetRequiredService<ApplicationDbContext>();
    var userManager = services.GetRequiredService<UserManager<User>>();
    var logger = services.GetRequiredService<ILoggerFactory>()
        .CreateLogger("FreqSweeper.Data.Seeding.MockMeasurementSeeder");

    // Apply pending migrations so a fresh Development database is usable
    // without visiting /efcore-migrations first. No-op when up to date.
    var pendingMigrations = await db.Database.GetPendingMigrationsAsync(ct);
    if (pendingMigrations.Any())
    {
      logger.LogInformation("Applying pending database migrations.");
      await db.Database.MigrateAsync(ct);
    }

    if (await db.Measurements.AnyAsync(ct))
    {
      logger.LogInformation(
          "Measurements data is not empty; skipping mock measurement seeding.");
      return;
    }

    var user = await EnsureAdminUserAsync(userManager, ct);
    var instrument = await EnsureInstrumentAsync(db, ct);

    const double startFrequency = 10.0;
    const double stopFrequency = 100_000.0;
    const int pointCount = 100;

    // (name, cutoff frequency Hz, quality factor) — chosen so the passband,
    // resonance peak and roll-off are visually distinguishable on a Bode plot.
    var sweepDefinitions = new[]
    {
            ("Lågpassfilter fc=1 kHz", 1_000.0, 0.707),
            ("Lågpassfilter fc=5 kHz (resonans)", 5_000.0, 2.0),
            ("Lågpassfilter fc=10 kHz", 10_000.0, 0.5)
        };

    var now = DateTime.UtcNow;

    for (int i = 0; i < sweepDefinitions.Length; i++)
    {
      var (name, cutoffFrequency, qualityFactor) = sweepDefinitions[i];

      var points = LowPassSweepGenerator.Generate(
          startFrequency, stopFrequency, pointCount, cutoffFrequency, qualityFactor);

      // Mock passband ripple: deviation between the largest and smallest
      // gain in dB among the points below the cutoff frequency.
      double maxGain = 0.0;
      double minGain = double.MaxValue;
      foreach (var p in points)
      {
        if (p.Frequency >= cutoffFrequency)
        {
          continue;
        }
        maxGain = Math.Max(maxGain, p.OutputVoltage);
        minGain = Math.Min(minGain, p.OutputVoltage);
      }
      double rippleDb = 20.0 * Math.Log10(maxGain / minGain);

      var startedAt = now.AddHours(-6.0 * i);
      var sweep = new FrequencySweep
      {
        Name = name,
        UserId = user.Id,
        User = user,
        InstrumentId = instrument.Id,
        Instrument = instrument,
        StartedAt = startedAt,
        CompletedAt = startedAt.AddMinutes(2),
        StartFrequency = startFrequency,
        StopFrequency = stopFrequency,
        NumberOfPoints = points.Count,
        Ripple = rippleDb,
        CutoffFrequency = cutoffFrequency
      };
      foreach (var p in points)
      {
        sweep.Points.Add(new FrequencySweepPoint
        {
          Frequency = p.Frequency,
          OutputVoltage = p.OutputVoltage,
          Phase = p.Phase
        });
      }
      db.FrequencySweeps.Add(sweep);
    }

    await db.SaveChangesAsync(ct);

    logger.LogInformation(
        "Seeded {SweepCount} mock frequency sweeps ({PointCount} points each) for user '{UserName}'.",
        sweepDefinitions.Length, pointCount, AdminUserName);
  }

  private static async Task<User> EnsureAdminUserAsync(
      UserManager<User> userManager, CancellationToken ct)
  {
    var user = await userManager.FindByNameAsync(AdminUserName);
    if (user is not null)
    {
      return user;
    }

    // No admin account exists yet (the initial-admin creation from the
    // project guidelines is not implemented), so create one for the mock
    // data to reference. Development-only.
    var candidate = new User
    {
      UserName = AdminUserName,
      DisplayName = "Admin",
      Email = "admin@localhost",
      EmailConfirmed = true,
      IsAdmin = true
    };
    var result = await userManager.CreateAsync(candidate, AdminPassword);
    if (!result.Succeeded)
    {
      throw new InvalidOperationException(
          "Failed to create mock admin user: " +
          string.Join("; ", result.Errors.Select(e => e.Description)));
    }

    return candidate;
  }

  private static async Task<Instrument> EnsureInstrumentAsync(
      ApplicationDbContext db, CancellationToken ct)
  {
    var instrument = await db.Instruments.FirstOrDefaultAsync(ct);
    if (instrument is not null)
    {
      return instrument;
    }

    // No instrument configured yet; create a mock one for the seeded
    // measurements to reference. Development-only.
    instrument = new Instrument
    {
      Name = "RTB22 (simulerad)",
      InstrumentType = InstrumentType.RTB2,
      UseTcp = false
    };
    db.Instruments.Add(instrument);
    // Save now so the generated key is available before the seeded sweeps
    // reference it through their foreign keys.
    await db.SaveChangesAsync(ct);
    return instrument;
  }
}
