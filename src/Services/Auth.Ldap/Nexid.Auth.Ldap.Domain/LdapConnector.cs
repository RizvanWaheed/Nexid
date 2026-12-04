using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Ldap.Domain;

public sealed class LdapConnector : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public required string Name { get; set; }
    public required string Host { get; set; }
    public int Port { get; set; } = 636;
    public bool UseSsl { get; set; } = true;
    public bool IsActiveDirectory { get; set; } = true;
    public required string BindDn { get; set; }
    public string? BindPasswordProtected { get; set; }
    public required string BaseDn { get; set; }
    public string UserFilter { get; set; } = "(&(objectClass=user)(objectCategory=person))";
    public string LoginAttribute { get; set; } = "sAMAccountName";
    public LdapAttributeMap AttributeMap { get; set; } = new();
    public bool JitProvisioning { get; set; } = true;
    public bool SyncGroups { get; set; } = true;
    public bool DeprovisionMissing { get; set; }
    public int SyncIntervalMinutes { get; set; } = 60;
    public bool Enabled { get; set; } = true;
    public DateTimeOffset? LastSyncAt { get; set; }
    public bool? LastSyncSucceeded { get; set; }
    public string? LastSyncMessage { get; set; }
    public int ProvisionedUsers { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
