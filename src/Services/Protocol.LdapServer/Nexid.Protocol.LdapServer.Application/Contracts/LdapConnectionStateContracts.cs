using Nexid.Protocol.LdapServer.Domain;

namespace Nexid.Protocol.LdapServer.Application.Contracts;

/// <summary>Authentication state of one LDAP connection (a bind replaces it).</summary>
public sealed class LdapConnectionStateContracts
{
    public required string RemoteAddress { get; init; }
    public bool IsSecure { get; set; }
    public LdapIdentityKindContracts Identity { get; private set; }
    public Guid? TenantId { get; private set; }
    public string? TenantSlug { get; private set; }
    public Guid? ApplicationId { get; private set; }
    public string? Organization { get; private set; }
    public Guid? UserId { get; private set; }
    public DistinguishedName? BoundDn { get; private set; }
    public int FailedBinds { get; set; }

    public void Reset()
    {
        Identity = LdapIdentityKindContracts.Anonymous;
        TenantId = ApplicationId = UserId = null;
        TenantSlug = Organization = null;
        BoundDn = null;
    }

    public void Authenticate(LdapIdentityKindContracts kind, Guid tenantId, string tenantSlug, Guid applicationId, string organization, DistinguishedName dn, Guid? userId)
    {
        Identity = kind;
        TenantId = tenantId;
        TenantSlug = tenantSlug;
        ApplicationId = applicationId;
        Organization = organization;
        BoundDn = dn;
        UserId = userId;
    }
}
