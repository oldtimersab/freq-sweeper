using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;

namespace FreqSweeper.Services.Scoped;

public sealed class AccessController : IDisposable
{
    readonly AuthenticationStateProvider _authenticationStateProvider;
    readonly IDbContextFactory<ApplicationDbContext> _dbContextFactory;
    readonly Lock _authenticationStateLock = new();
    Task<AuthenticationState> _authenticationStateTask;

    public AccessController(
        AuthenticationStateProvider authenticationStateProvider,
        IDbContextFactory<ApplicationDbContext> dbContextFactory)
    {
        _authenticationStateProvider = authenticationStateProvider;
        _dbContextFactory = dbContextFactory;

        lock (_authenticationStateLock)
        {
            authenticationStateProvider.AuthenticationStateChanged +=
                OnAuthenticationStateChanged;
            _authenticationStateTask =
                authenticationStateProvider.GetAuthenticationStateAsync();
        }
    }

    /// <summary>
    /// Loads the active user from the database after verifying that the SignalR
    /// circuit of the current service scope has an authenticated user and that
    /// that user exists in the database.
    /// </summary>
    /// <param name="cancellationToken">
    /// A token to cancel the database query.
    /// </param>
    /// <returns>The persisted profile for the authenticated user.</returns>
    /// <exception cref="UnauthorizedAccessException">
    /// The current user is not authenticated.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The authenticated principal has no valid user ID claim.
    /// </exception>
    /// <exception cref="KeyNotFoundException">
    /// The authenticated user's ID is not present in the database.
    /// </exception>
    public async Task<UserDto> LoadActiveUserAsync(
        CancellationToken cancellationToken = default)
    {
        Task<AuthenticationState> currentAuthenticationStateTask;
        lock (_authenticationStateLock)
        {
            currentAuthenticationStateTask = _authenticationStateTask;
        }

        var principal = (await currentAuthenticationStateTask).User;

        if (principal.Identity?.IsAuthenticated != true)
        {
            throw new UnauthorizedAccessException(
                "The current user is not authenticated.");
        }

        if (!Guid.TryParse(
                principal.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                out var userId))
        {
            throw new InvalidOperationException(
                "The authenticated user does not have a valid user ID claim.");
        }

        await using var db = await _dbContextFactory.CreateDbContextAsync(
            cancellationToken);

        var user = await db.Users
            .AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => new UserDto
            {
                Id = user.Id,
                Name = user.DisplayName,
                IsAdmin = user.IsAdmin
            })
            .SingleOrDefaultAsync(cancellationToken) ??
                throw new KeyNotFoundException(
                    $"User '{userId}' does not exist.");

        return user;
    }

    void OnAuthenticationStateChanged(
        Task<AuthenticationState> authenticationStateTask)
    {
        lock (_authenticationStateLock)
        {
            _authenticationStateTask = authenticationStateTask;
        }
    }

    public void Dispose()
    {
        _authenticationStateProvider.AuthenticationStateChanged -=
            OnAuthenticationStateChanged;
    }
}
