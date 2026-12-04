using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Hosting;

/// <summary>Maps domain and downstream-service errors to RFC 7807 problem responses.</summary>
public sealed class NexidExceptionHandlerHosting(IProblemDetailsService problems, ILogger<NexidExceptionHandlerHosting> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        int status;
        string code, title;
        IDictionary<string, string[]>? errors = null;

        switch (exception)
        {
            case DomainValidationExceptionDomain v:
                (status, code, title, errors) = (v.StatusCode, v.Code, v.Message, v.Errors);
                break;
            case NexidExceptionDomain n:
                (status, code, title) = (n.StatusCode, n.Code, n.Message);
                break;
            case BadHttpRequestException b:
                (status, code, title) = (b.StatusCode, "bad_request", "The request could not be read.");
                break;
            case HttpRequestException h:
                logger.LogError(h, "Downstream call failed for {Path}", http.Request.Path);
                (status, code, title) = (503, "dependency_unavailable", "A required service is temporarily unavailable.");
                break;
            default:
                logger.LogError(exception, "Unhandled exception for {Path}", http.Request.Path);
                (status, code, title) = (500, "server_error", "An unexpected error occurred.");
                break;
        }

        http.Response.StatusCode = status;
        var details = new ProblemDetails { Status = status, Title = title };
        details.Extensions["code"] = code;
        if (errors is { Count: > 0 }) details.Extensions["errors"] = errors;
        return await problems.TryWriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = details, Exception = exception });
    }
}
