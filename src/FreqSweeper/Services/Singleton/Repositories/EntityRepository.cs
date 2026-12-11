using FreqSweeper.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace FreqSweeper.Services.Singleton.Repositories;

public class EntityRepository(IDbContextFactory<ApplicationDbContext> factory)
{
    public async Task<TEntity> LoadAsync<TEntity>(Guid id,
        CancellationToken ct = default)
        where TEntity : class, IEntity
    {
        using var db = await factory.CreateDbContextAsync(ct);
        return await db.Set<TEntity>().SingleAsync(e => e.Id == id, ct);
    }

    public async Task<List<TEntity>> LoadAsync<TEntity>(
        CancellationToken ct = default)
        where TEntity : class, IEntity
    {
        using var db = await factory.CreateDbContextAsync(ct);
        return await db.Set<TEntity>().ToListAsync(ct);
    }
}
