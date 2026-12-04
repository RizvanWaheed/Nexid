using System.Globalization;
using System.Security.Claims;

namespace Nexid.Auth.Security;

/// <summary>Port implemented by <c>AssertionIssuerSecurity</c>.</summary>
public interface IAssertionIssuerSecurity
{
    string Issue(Guid userId, Guid tenantId, IEnumerable<string> amr, AssertionStageSecurity stage, Guid? pendingId = null);
    Task<FactorAssertionSecurity?> ValidateAsync(string? token);
}
