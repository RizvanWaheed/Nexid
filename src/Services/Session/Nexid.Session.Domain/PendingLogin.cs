using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Session.Domain;

/// <summary>Sign-in waiting for a second factor (or a step-up of an existing session).</summary>
public sealed class PendingLogin : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public List<string> AuthMethods { get; set; } = [];
    public bool Remember { get; set; }
    public Guid? StepUpSessionId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
