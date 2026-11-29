namespace FreqSweeper.Models.Entities;

/// <summary>
/// Abstract base class that implements <see cref="IEntity"/> for all entities
/// except <see cref="User"/>.
/// </summary>
public abstract class Entity : IEntity
{
    public Guid Id { get; set; }
}
