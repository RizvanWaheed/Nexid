using Nexid.Privacy.Application.Abstractions;

namespace Nexid.Privacy.Api.Adapters;

public sealed class HttpClientContextAdapters(IHttpContextAccessor accessor) : IClientContextAbstractions
{
    public string? IpAddress => accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
    public string? UserAgent => accessor.HttpContext?.Request.Headers.UserAgent.ToString();
}
