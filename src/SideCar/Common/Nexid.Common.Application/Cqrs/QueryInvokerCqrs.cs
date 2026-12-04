using Microsoft.Extensions.DependencyInjection;

namespace Nexid.Common.Cqrs;

internal sealed class QueryInvokerCqrs<TQuery, TResult> : HandlerInvokerCqrs<TResult> where TQuery : IQueryCqrs<TResult>
{
    public override Task<TResult> InvokeAsync(object request, IServiceProvider services, CancellationToken ct)
    {
        var query = (TQuery)request;
        var handler = services.GetService<IQueryHandlerCqrs<TQuery, TResult>>()
            ?? throw new InvalidOperationException($"No query handler is registered for {typeof(TQuery).FullName}.");
        return PipelineCqrs.Run(query, services, () => handler.HandleAsync(query, ct), ct);
    }
}
