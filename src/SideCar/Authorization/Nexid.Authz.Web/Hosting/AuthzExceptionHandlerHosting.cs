using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Hosting;

/// <summary>Maps domain, concurrency and downstream errors to RFC 9457 problem responses.</summary>
public sealed class AuthzExceptionHandlerHosting(IProblemDetailsService problems, ILogger<AuthzExceptionHandlerHosting> logger) : IExceptionHandler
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
            case NexidExceptionDomain a:
                (status, code, title) = (a.StatusCode, a.Code, a.Message);
                break;
            case DbUpdateConcurrencyException:
                (status, code, title) = (409, "concurrent_update", "The item was changed by another request. Reload and try again.");
                break;
            case BadHttpRequestException b:
                (status, code, title) = (b.StatusCode, "bad_request", "The request could not be read.");
                break;
            case HttpRequestException h:
                logger.LogError(h, "Downstream call failed for {Path}", http.Request.Path);
                (status, code, title) = (503, "dependency_unavailable", "A required Authz service is temporarily unavailable.");
                break;
            case OperationCanceledException when http.RequestAborted.IsCancellationRequested:
                return true;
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
