using Microsoft.EntityFrameworkCore;
using Npgsql;
using Wane.Application.Common;
using Wane.Application.Common.Abstractions;

namespace Wane.Infrastructure.Persistence;

/// <summary>
/// Saves the changes recorded by the repositories, using the same <see cref="WaneDbContext"/> they use.
/// EF Core writes everything in a single call as one transaction, so a use case saves all of its
/// changes or none.
/// </summary>
public sealed class UnitOfWork(WaneDbContext context) : IUnitOfWork
{
    /// <summary>
    /// Writes the pending changes to the database.
    /// </summary>
    /// <param name="cancellationToken">Token used to cancel the save.</param>
    /// <exception cref="ConflictException">
    /// A unique index was violated, for example by two requests creating the same username at the same time.
    /// </exception>
    /// <exception cref="ConcurrencyException">
    /// A row was changed by another request after it was read, for example two requests refreshing with the same refresh token.
    /// </exception>
    public async Task SaveChanges(CancellationToken cancellationToken = default)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConcurrencyException("The data was changed by another request.");
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("A resource with the same unique value already exists.");
        }
    }
}
