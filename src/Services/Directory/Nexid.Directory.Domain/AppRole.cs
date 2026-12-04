using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Directory.Domain;

public sealed class AppRole : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid ApplicationId { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public bool Requestable { get; set; }
    public int? MaxDurationDays { get; set; }
    public bool Privileged { get; set; }
}
