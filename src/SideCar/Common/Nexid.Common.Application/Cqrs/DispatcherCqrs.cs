using System.Collections.Concurrent;

namespace Nexid.Common.Cqrs;

/// <summary>
/// In-process mediator. Resolves the handler from the current DI scope, so handlers share the request's tenant
/// context, current user and DbContext instances. No reflection on the hot path after the first call per request type.
/// </summary>
public sealed class DispatcherCqrs(IServiceProvider services) : IDispatcherCqrs
{
    private static readonly ConcurrentDictionary<Type, object> Invokers = new();

    public Task<TResult> SendAsync<TResult>(ICommandCqrs<TResult> command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var invoker = (HandlerInvokerCqrs<TResult>)Invokers.GetOrAdd(command.GetType(),
            static t => Activator.CreateInstance(typeof(CommandInvokerCqrs<,>).MakeGenericType(t, typeof(TResult)))!);
        return invoker.InvokeAsync(command, services, ct);
    }

    public Task<TResult> QueryAsync<TResult>(IQueryCqrs<TResult> query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var invoker = (HandlerInvokerCqrs<TResult>)Invokers.GetOrAdd(query.GetType(),
            static t => Activator.CreateInstance(typeof(QueryInvokerCqrs<,>).MakeGenericType(t, typeof(TResult)))!);
        return invoker.InvokeAsync(query, services, ct);
    }
}
