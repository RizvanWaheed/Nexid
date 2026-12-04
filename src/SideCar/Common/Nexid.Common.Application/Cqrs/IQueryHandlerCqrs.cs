namespace Nexid.Common.Cqrs;

public interface IQueryHandlerCqrs<in TQuery, TResult> where TQuery : IQueryCqrs<TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken ct);
}
