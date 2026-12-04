namespace Nexid.Gateway.Security;

public sealed class SecurityHeadersMiddlewareSecurity(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext http)
    {
        http.Response.OnStarting(() =>
        {
            var h = http.Response.Headers;
            h["X-Content-Type-Options"] = "nosniff";
            h["Referrer-Policy"] = "strict-origin-when-cross-origin";
            h["X-Frame-Options"] = "DENY";
            h["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), publickey-credentials-get=(self), publickey-credentials-create=(self)";
            // Protocol services (SAML/WS-Fed auto-post pages, sign-out pages) send their own, stricter, hash-pinned policy.
            if (!h.ContainsKey("Content-Security-Policy"))
                h["Content-Security-Policy"] =
                    "default-src 'self'; img-src 'self' data: https:; style-src 'self' 'unsafe-inline'; script-src 'self'; " +
                    "connect-src 'self'; frame-ancestors 'none'; form-action 'self' https:; base-uri 'self'; object-src 'none'";
            h.Remove("Server");
            return Task.CompletedTask;
        });
        return next(http);
    }
}
