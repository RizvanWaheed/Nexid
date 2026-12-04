using Microsoft.Extensions.DependencyInjection;

namespace Nexid.Common.Cqrs;

internal static class PipelineCqrs
{
    /// <summary>Wraps the handler in the registered behaviours; the first registered behaviour is the outermost.</summary>
    public static Task<TResult> Run<TRequest, TResult>(TRequest request, IServiceProvider services, RequestHandlerDelegate<TResult> handler, CancellationToken ct)
        where TRequest : IRequestCqrs<TResult>
    {
        var behaviors = services.GetServices<IPipelineBehaviorCqrs<TRequest, TResult>>().ToArray();
        var next = handler;
        for (var i = behaviors.Length - 1; i >= 0; i--)
        {
            var behavior = behaviors[i];
            var inner = next;
            next = () => behavior.HandleAsync(request, inner, ct);
        }
        return next();
    }
}
