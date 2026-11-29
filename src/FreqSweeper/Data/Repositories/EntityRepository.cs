using FreqSweeper.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace FreqSweeper.Data.Repositories;

public class EntityRepository(ApplicationDbContext db)
{
    public async Task<TEntity> LoadAsync<TEntity>(Guid id,
        CancellationToken ct = default)
        where TEntity : class, IEntity
    {
        return await db.Set<TEntity>().SingleAsync(e => e.Id == id, ct);
    }

    public async Task<List<TEntity>> LoadAsync<TEntity>(
        CancellationToken ct = default)
        where TEntity : class, IEntity
    {
        return await db.Set<TEntity>().ToListAsync(ct);
    }
}
