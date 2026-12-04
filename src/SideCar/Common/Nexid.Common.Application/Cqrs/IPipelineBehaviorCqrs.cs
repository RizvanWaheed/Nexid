namespace Nexid.Common.Cqrs;

/// <summary>Cross-cutting step around every handler (logging, validation, tracing…). Registered as an open generic.</summary>
public interface IPipelineBehaviorCqrs<in TRequest, TResult> where TRequest : IRequestCqrs<TResult>
{
    Task<TResult> HandleAsync(TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken ct);
}
