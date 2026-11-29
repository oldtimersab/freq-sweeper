namespace FreqSweeper.Models.Entities;

/// <summary>
/// Interface with 128-bit <see cref="Guid"/> foreign key ID that every database
/// entity implements through <see cref="Entity"/> abstract class, except
/// <see cref="User"/> which has to implement it on its own due to Microsoft
/// defined user inheritance.
/// </summary>
public interface IEntity
{
    /// <summary>
    /// Primary key of this entity in the database.
    /// </summary>
    Guid Id { get; set; }
}
