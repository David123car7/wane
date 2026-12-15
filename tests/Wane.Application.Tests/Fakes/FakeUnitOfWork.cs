namespace Wane.Application.Tests.Fakes;

using Wane.Application.Common.Abstractions;

/// <summary>
/// An <see cref="IUnitOfWork"/> that saves nothing and only counts the calls, so a test can check
/// that a use case saved once, or did not save at all.
/// </summary>
internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task SaveChanges(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}
