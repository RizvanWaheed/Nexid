namespace Nexid.Common.Cqrs;

/// <summary>Closed-generic bridge from a runtime request type to its handler and behaviours (one instance cached per request type).</summary>
internal abstract class HandlerInvokerCqrs<TResult>
{
    public abstract Task<TResult> InvokeAsync(object request, IServiceProvider services, CancellationToken ct);
}
