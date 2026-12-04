namespace Nexid.Common.Cqrs;

/// <summary>Sends commands and queries to their single handler through the registered pipeline behaviours.</summary>
public interface IDispatcherCqrs
{
    Task<TResult> SendAsync<TResult>(ICommandCqrs<TResult> command, CancellationToken ct = default);

    Task<TResult> QueryAsync<TResult>(IQueryCqrs<TResult> query, CancellationToken ct = default);
}
