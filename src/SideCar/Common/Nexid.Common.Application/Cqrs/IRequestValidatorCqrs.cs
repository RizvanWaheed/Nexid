namespace Nexid.Common.Cqrs;

/// <summary>
/// Optional input validation for a command or query, run by <see cref="ValidationBehaviorCqrs{TRequest,TResult}"/> before
/// the handler. Return one entry per failed field; an empty sequence means valid.
/// </summary>
public interface IRequestValidatorCqrs<in TRequest>
{
    IEnumerable<ValidationFailureCqrs> Validate(TRequest request);
}
