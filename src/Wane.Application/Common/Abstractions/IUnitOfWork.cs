namespace Wane.Application.Common.Abstractions;

/// <summary>
/// Saves everything the repositories recorded, as one unit. The repositories never save, so a use case
/// calls this once at the end and saves all of its changes or none.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Writes the pending changes to the database.</summary>
    /// <param name="cancellationToken">Token used to cancel the save.</param>
    /// <exception cref="ConflictException">A unique value already exists, for example a second login.</exception>
    /// <exception cref="ConcurrencyException">A row was changed by another request after it was read.</exception>
    public Task SaveChanges(CancellationToken cancellationToken = default);
}
