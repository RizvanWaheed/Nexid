using Nexid.Common.SharedKernel;

namespace Nexid.Common.Cqrs;

/// <summary>Runs every <see cref="IRequestValidatorCqrs{TRequest}"/> for the request; any failure becomes a 400 validation problem.</summary>
public sealed class ValidationBehaviorCqrs<TRequest, TResult>(IEnumerable<IRequestValidatorCqrs<TRequest>> validators) : IPipelineBehaviorCqrs<TRequest, TResult>
    where TRequest : IRequestCqrs<TResult>
{
    public Task<TResult> HandleAsync(TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken ct)
    {
        var failures = validators.SelectMany(v => v.Validate(request)).ToList();
        if (failures.Count == 0) return next();
        var errors = failures.GroupBy(f => f.Field, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(f => f.Message).ToArray(), StringComparer.Ordinal);
        throw new DomainValidationExceptionDomain(failures[0].Message, errors);
    }
}
