namespace Wane.Application.Common.Abstractions;

public interface IUnitOfWork
{
    public Task SaveChanges(CancellationToken cancellationToken = default);
}
