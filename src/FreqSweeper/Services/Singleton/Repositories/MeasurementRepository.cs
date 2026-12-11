using FreqSweeper.Models.Dtos;
using FreqSweeper.Models.Entities;
using FreqSweeper.Models.Enums;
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
        using var db = await factory.CreateDbContextAsync(ct);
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
}
