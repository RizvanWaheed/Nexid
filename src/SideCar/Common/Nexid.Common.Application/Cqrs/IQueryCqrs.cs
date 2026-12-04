namespace Nexid.Common.Cqrs;

/// <summary>
/// A request that only reads. Exactly one <see cref="IQueryHandlerCqrs{TQuery,TResult}"/> handles it. Query handlers may
/// resolve the service's DbContext port with <c>[FromKeyedServices(DataSources.Read)]</c> to read from a replica.
/// </summary>
public interface IQueryCqrs<TResult> : IRequestCqrs<TResult>;
