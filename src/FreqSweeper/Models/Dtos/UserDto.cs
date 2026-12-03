using FreqSweeper.Models.Enums;

namespace FreqSweeper.Models.Dtos;

/// <summary>
/// Simplified user model that is not tied to its database representation.
/// </summary>
public sealed record UserDto
{
    /// <summary>
    /// The primary key unique to this user in the database.
    /// </summary>
    public required Guid Id { get; init; }

    /// <summary>
    /// Name of this user that is safe to display to every other user.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Tells if this user have administrator privileges.
    /// </summary>
    public required bool IsAdmin { get; init; }
}
