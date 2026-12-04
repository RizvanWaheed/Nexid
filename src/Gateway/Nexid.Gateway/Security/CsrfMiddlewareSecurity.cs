using Nexid.Auth.Security;

namespace Nexid.Gateway.Security;

/// <summary>
/// CSRF defence for the cookie-authenticated JSON API: unsafe methods must carry X-Nexid-Csrf, which a cross-site form or
/// simple request cannot set. The federation callback (form_post from an external IdP) is protected by its signed state instead.
/// </summary>
public sealed class CsrfMiddlewareSecurity(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext http)
    {
        var request = http.Request;
        if (request.Path.StartsWithSegments("/api")
            && !HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method) && !HttpMethods.IsOptions(request.Method)
            && !request.Path.StartsWithSegments("/api/auth/external/callback")
            && !request.Headers.ContainsKey(NexidHeadersSecurity.Csrf))
        {
            http.Response.StatusCode = StatusCodes.Status400BadRequest;
            return http.Response.WriteAsJsonAsync(new { title = "Missing anti-forgery header.", code = "csrf", status = 400 });
        }
        return next(http);
    }
}
