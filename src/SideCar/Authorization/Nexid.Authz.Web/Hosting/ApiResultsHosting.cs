using Microsoft.AspNetCore.Http;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Hosting;

/// <summary>Result helpers of the authorization services; outcomes map with <see cref="OutcomeHttpResultsHosting"/>.</summary>
public static class ApiResultsHosting
{
    /// <summary>RFC 9457 problem with a machine-readable <c>code</c> extension (<see cref="ProblemResultsHosting"/>).</summary>
    public static IResult Problem(int status, string code, string title) => ProblemResultsHosting.Problem(status, code, title);

    /// <summary>200 with the value, or 404 when the query returned null.</summary>
    public static async Task<IResult> OkOrNotFoundAsync<T>(this Task<T?> value) where T : class =>
        await value is { } v ? Results.Ok(v) : Results.NotFound();
}
