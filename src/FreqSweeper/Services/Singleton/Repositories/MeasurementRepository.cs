using Microsoft.EntityFrameworkCore;

namespace FreqSweeper.Services.Singleton.Repositories;

public class MeasurementRepository(
    IDbContextFactory<ApplicationDbContext> factory)
{
    public async Task<List<MeasurementListItem>> LoadMeasurementListAsync(
        Guid userId, CancellationToken ct = default)
    {
        using var db = await factory.CreateDbContextAsync(ct);
        var isAdmin = await db.Users.AnyAsync(
            u => u.Id == userId && u.IsAdmin,
            ct
        );

        var query = db.Measurements.AsQueryable();
        if (!isAdmin)
        {
            query = query.Where(m => m.UserId == userId);
        }

        return await query
            .Select(m => new MeasurementListItem
            {
                MeasurementId = m.Id,
                MeasurementName = m.Name,
                Kind = m is FrequencySweep
                    ? MeasurementKind.FrequencySweep
                    : MeasurementKind.FrequencySweep,
                StartedAt = m.StartedAt,
                Duration = m.CompletedAt - m.StartedAt,
                InstrumentName = m.Instrument.Name,
                UserName = m.User.DisplayName,
                Status = MeasurementStatus.Completed,
                ProgressPercentage = 100
            })
            .ToListAsync(ct);
    }

    public async Task<FrequencySweepDto> LoadFrequencySweepAsync(
        Guid measurementId, CancellationToken ct = default)
    {
        using var db = await factory.CreateDbContextAsync(ct);
        return await db.FrequencySweeps
            .Where(s => s.Id == measurementId)
            .Select(s => new FrequencySweepDto
            {
                MeasurementId = s.Id,
                MeasurementName = s.Name,
                Kind = MeasurementKind.FrequencySweep,
                StartedAt = s.StartedAt,
                Duration = s.CompletedAt - s.StartedAt,
                UserName = s.User.DisplayName,
                InstrumentName = s.Instrument.Name,
                Parameters = new FrequencySweepParameters
                {
                    StartFrequency = s.StartFrequency,
                    StopFrequency = s.StopFrequency,
                    NumberOfPoints = s.NumberOfPoints,
                    Logarithmic = true,
                },
                Ripple = s.Ripple,
                CutoffFrequency = s.CutoffFrequency,
                Points = s.Points
                    .OrderBy(p => p.Frequency)
                    .Select(p => new FrequencySweepPointDto
                    {
                        Frequency = p.Frequency,
                        MeasuredFrequency = null,
                        InputVoltage = 1,
                        OutputVoltage = p.OutputVoltage,
                        Gain = p.OutputVoltage,
                        Phase = p.Phase
                    })
                    .ToList(),
                Status = MeasurementStatus.Completed,
                ProgressPercentage = 100,
            })
            .SingleAsync(ct);
    }

    /// <summary>
    /// Renames a measurement. Only the performing user or an admin may rename;
    /// returns false when the measurement does not exist or the caller lacks
    /// permission.
    /// </summary>
    public async Task<bool> RenameAsync(
        Guid measurementId, string newName, Guid userId, bool isAdmin,
        CancellationToken ct = default)
    {
        using var db = await factory.CreateDbContextAsync(ct);
        var measurement = await db.Measurements
            .FirstOrDefaultAsync(m => m.Id == measurementId, ct);
        if (measurement is null || (!isAdmin && measurement.UserId != userId))
        {
            return false;
        }

        measurement.Name = newName;
        await db.SaveChangesAsync(ct);
        return true;
    }

    /// <summary>
    /// Deletes a measurement (and, by cascade, its points). Only the performing
    /// user or an admin may delete; returns false when the measurement does not
    /// exist or the caller lacks permission.
    /// TODO: abort the live session via SessionManager when deleting an ongoing
    /// run. With mock data all runs are completed, so the simple path is used.
    /// </summary>
    public async Task<bool> DeleteAsync(
        Guid measurementId, Guid userId, bool isAdmin, CancellationToken ct = default)
    {
        using var db = await factory.CreateDbContextAsync(ct);
        var measurement = await db.Measurements
            .FirstOrDefaultAsync(m => m.Id == measurementId, ct);
        if (measurement is null || (!isAdmin && measurement.UserId != userId))
        {
            return false;
        }

        db.Measurements.Remove(measurement);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
