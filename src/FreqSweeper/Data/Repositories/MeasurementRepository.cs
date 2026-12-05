using FreqSweeper.Models.Dtos;
using FreqSweeper.Models.Entities;
using FreqSweeper.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace FreqSweeper.Data.Repositories;

// Merge resolution: keeps the full savu implementation (rename/delete +
// IDisposable for the factory-created DbContext) but adopts Elias' renamed
// DTO (MeasurementListItem, formerly MeasurementListItemDto) so his
// MeasurementList component and this repository agree on one type.
public class MeasurementRepository(ApplicationDbContext db) : IDisposable
{
    public async Task<List<MeasurementListItem>> LoadMeasurementListAsync(
        Guid userId, CancellationToken ct = default)
    {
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
                Id = m.Id,
                MeasurementName = m.Name,
                Kind = m is FrequencySweep
                    ? MeasurementKind.FrequencySweep
                    : MeasurementKind.FrequencySweep,
                StartedAt = m.StartedAt,
                Duration = m.CompletedAt - m.StartedAt,
                InstrumentName = m.Instrument.Name,
                UserName = m.User.UserName,
                Status = MeasurementStatus.Completed,
                ProgressPercentage = 100
            })
            .ToListAsync(ct);
    }

    public async Task<FrequencySweepDto> LoadFrequencySweepAsync(
        Guid measurementId, CancellationToken ct = default)
    {
        return await db.FrequencySweeps
            .Where(s => s.Id == measurementId)
            .Select(s => new FrequencySweepDto
            {
                Id = s.Id,
                Name = s.Name,
                StartedAt = s.StartedAt,
                CompletedAt = s.CompletedAt,
                UserName = s.User.UserName,
                InstrumentName = s.Instrument.Name,
                StartFrequency = s.StartFrequency,
                StopFrequency = s.StopFrequency,
                NumberOfPoints = s.NumberOfPoints,
                Ripple = s.Ripple,
                CutoffFrequency = s.CutoffFrequency,
                Points = s.Points
                    .OrderBy(p => p.Frequency)
                    .Select(p => new FrequencySweepPointDto
                    {
                        Frequency = p.Frequency,
                        OutputVoltage = p.OutputVoltage,
                        Phase = p.Phase
                    })
                    .ToList()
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

    public void Dispose() => db.Dispose();
}