using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Security;

/// <summary>
/// Signs every outgoing service-to-service call with a fresh internal token carrying the calling service,
/// the ambient tenant and the acting user, and propagates the original client address and user agent.
/// </summary>
public sealed class ServiceTokenHandlerSecurity(InternalTokenServiceSecurity tokens, IHttpContextAccessor accessor) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var http = accessor.HttpContext;
        var claims = new List<Claim> { new(NexidClaimsSecurity.Service, tokens.ServiceName) };

        var tenant = AmbientTenantTenancy.Current;
        if (request.Options.TryGetValue(ServiceRequestOptionsSecurity.TenantOverride, out var overrideTenant)) tenant = overrideTenant;
        if (tenant is Guid tid) claims.Add(new Claim(NexidClaimsSecurity.TenantId, tid.ToString()));

        var user = http?.User;
        var actor = user?.FindFirstValue(NexidClaimsSecurity.Use) == TokenUsesSecurity.User
            ? user.FindFirstValue(NexidClaimsSecurity.Subject)
            : user?.FindFirstValue(NexidClaimsSecurity.Actor);
        if (actor is not null) claims.Add(new Claim(NexidClaimsSecurity.Actor, actor));

        request.Headers.Remove(NexidHeadersSecurity.Context);
        request.Headers.TryAddWithoutValidation(NexidHeadersSecurity.Context, tokens.Issue(claims, TokenUsesSecurity.Service, TimeSpan.FromMinutes(2)));

        if (http?.Connection.RemoteIpAddress is { } ip) request.Headers.TryAddWithoutValidation("X-Forwarded-For", ip.ToString());
        var ua = http?.Request.Headers.UserAgent.ToString();
        request.Headers.UserAgent.Clear();
        if (!string.IsNullOrEmpty(ua)) request.Headers.TryAddWithoutValidation("User-Agent", ua);
        else request.Headers.UserAgent.Add(new ProductInfoHeaderValue("nexid-" + tokens.ServiceName, "1.0"));

        return base.SendAsync(request, cancellationToken);
    }
}
