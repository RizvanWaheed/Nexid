using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Session.Domain;

/// <summary>Projection of enrolled second factors (from FactorEnrolled/FactorRemoved events).</summary>
public sealed class UserFactor : ITenantOwnedDomain
{
    public Guid UserId { get; set; }
    public required string Method { get; set; }
    public Guid TenantId { get; set; }
    public DateTimeOffset EnrolledAt { get; set; }
}
