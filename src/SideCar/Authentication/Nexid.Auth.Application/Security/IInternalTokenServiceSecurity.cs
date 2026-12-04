using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace Nexid.Auth.Security;

/// <summary>Port implemented by <c>InternalTokenServiceSecurity</c>.</summary>
public interface IInternalTokenServiceSecurity
{
    string Issuer { get; }
    string ServiceName { get; }
    string Issue(IEnumerable<Claim> claims, string use, TimeSpan lifetime, string? audience = null);
    Task<ClaimsPrincipal?> ValidateAsync(string? token, string use, string? audience = null, IReadOnlyCollection<string>? allowedIssuers = null);
}
