using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Nexid.Common.Cqrs;

/// <summary>Outermost behaviour: one trace span per command/query, debug timing, warning when slow, error on failure.</summary>
public sealed class LoggingBehaviorCqrs<TRequest, TResult>(ILogger<LoggingBehaviorCqrs<TRequest, TResult>> logger) : IPipelineBehaviorCqrs<TRequest, TResult>
    where TRequest : IRequestCqrs<TResult>
{
    private static readonly TimeSpan SlowThreshold = TimeSpan.FromSeconds(1);

    public async Task<TResult> HandleAsync(TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken ct)
    {
        var name = typeof(TRequest).FullName ?? typeof(TRequest).Name;
        var kind = request is IQueryCqrs<TResult> ? "query" : "command";
        using var activity = CqrsTelemetryCqrs.Source.StartActivity(typeof(TRequest).Name);
        activity?.SetTag("nexid.cqrs.kind", kind);
        activity?.SetTag("nexid.cqrs.request", name);
        var started = Stopwatch.GetTimestamp();
        try
        {
            var result = await next();
            var elapsed = Stopwatch.GetElapsedTime(started);
            if (elapsed > SlowThreshold)
                logger.LogWarning("Slow {Kind} {Request} took {ElapsedMs:0} ms", kind, name, elapsed.TotalMilliseconds);
            else
                logger.LogDebug("{Kind} {Request} handled in {ElapsedMs:0.0} ms", kind, name, elapsed.TotalMilliseconds);
            return result;
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            logger.LogDebug(ex, "{Kind} {Request} failed after {ElapsedMs:0.0} ms", kind, name, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            throw;
        }
    }
}
