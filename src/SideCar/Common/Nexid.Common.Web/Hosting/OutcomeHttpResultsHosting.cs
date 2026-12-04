using Microsoft.AspNetCore.Http;
using Nexid.Common.Cqrs;

namespace Nexid.Common.Hosting;

/// <summary>Maps the transport-neutral <see cref="OutcomeCqrs"/> returned by handlers to ASP.NET Core results.</summary>
public static class OutcomeHttpResultsHosting
{
    public static IResult ToHttpResult(this OutcomeCqrs outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        return outcome.Kind switch
        {
            OutcomeKindCqrs.Ok => outcome.Value is null ? Results.Ok() : Results.Ok(outcome.Value),
            OutcomeKindCqrs.Created => Results.Created(outcome.Location, outcome.Value),
            OutcomeKindCqrs.Accepted => Results.Accepted(outcome.Location, outcome.Value),
            OutcomeKindCqrs.NoContent => Results.NoContent(),
            OutcomeKindCqrs.NotFound => outcome.Value is null ? Results.NotFound() : Results.NotFound(outcome.Value),
            OutcomeKindCqrs.Problem => ProblemResultsHosting.Problem(outcome.StatusCode ?? StatusCodes.Status400BadRequest, outcome.ProblemCode ?? "error", outcome.ProblemTitle ?? "Error"),
            OutcomeKindCqrs.Content => Results.Content(outcome.Text, outcome.ContentType, statusCode: outcome.StatusCode),
            OutcomeKindCqrs.File => Results.File(outcome.Bytes ?? [], outcome.ContentType, outcome.FileName),
            OutcomeKindCqrs.Redirect => Results.Redirect(outcome.Location!, outcome.Permanent),
            OutcomeKindCqrs.Empty => Results.Empty,
            _ => throw new InvalidOperationException($"Unknown outcome {outcome.Kind}."),
        };
    }

    public static async Task<IResult> ToHttpResultAsync(this Task<OutcomeCqrs> outcome) => (await outcome).ToHttpResult();
}
