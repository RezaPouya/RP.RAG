namespace RP.Rag.Infrastructure.Data;

/// <summary>
/// Coordinates persistence across repositories within one unit of work.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Persists all pending changes tracked by the current DbContext.</summary>
    Task<int> SaveChangesAsync(CancellationToken ct = default);

    /// <summary>Starts a database transaction that spans multiple repository operations.</summary>
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken ct = default);
}

/// <summary>A database transaction started by <see cref="IUnitOfWork"/>.</summary>
public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);
}
