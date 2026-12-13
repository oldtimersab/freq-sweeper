using Microsoft.AspNetCore.Identity;

namespace FreqSweeper.Models.Entities;

/// <summary>
/// Represents a database row in a table called Users, containing information
/// about a user. Inherits from Microsofts definition of what a user is.
/// </summary>
public sealed class User : IdentityUser<Guid>, IEntity
{
    /// <summary>
    /// Name of this user that is safe to display to every other user.
    /// </summary>
    public required string DisplayName { get; set; }

    /// <summary>
    /// Tells if this user have administrator privileges.
    /// </summary>
    public bool IsAdmin { get; set; }

    /// <summary>
    /// One-to-many relationship from this user to every measurement they have
    /// performed.
    /// </summary>
    public List<Measurement> Measurements { get; } = [];
}
