using Nexid.Authz.Contracts;

namespace Nexid.Authz.Persistence;

/// <summary>
/// Unit of work of a configuration write: one transaction that increments the tenant revision, applies the change,
/// records who did it and commits. Load the entities you change inside <c>work</c>: the change tracker is reset first.
/// </summary>
public interface IRevisionWriterPersistence
{
    Task<(long Revision, T Result)> WriteAsync<T>(string kind, Func<long, Task<(T Result, string Summary)>> work, CancellationToken ct);

    Task<long> CurrentAsync(CancellationToken ct);
}

/// <summary>History of configuration changes of the current tenant.</summary>
public interface IChangeLogPersistence
{
    Task<PageContracts<ChangeViewPersistence>> ListAsync(long? afterRevision, int limit, CancellationToken ct);
}

public sealed record ChangeViewPersistence(long Revision, DateTimeOffset At, string Actor, string Kind, string Summary);
