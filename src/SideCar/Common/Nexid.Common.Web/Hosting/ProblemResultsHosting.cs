using Microsoft.AspNetCore.Http;

namespace Nexid.Common.Hosting;

public static class ProblemResultsHosting
{
    /// <summary>RFC 9457 problem with a machine-readable <c>code</c> extension.</summary>
    public static IResult Problem(int status, string code, string title) =>
        Results.Problem(statusCode: status, title: title, extensions: new Dictionary<string, object?> { ["code"] = code });
}
