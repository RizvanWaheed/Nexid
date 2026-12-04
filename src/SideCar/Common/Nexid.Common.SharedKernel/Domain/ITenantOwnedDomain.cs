namespace Nexid.Common.SharedKernel;

/// <summary>Rows isolated per tenant (the Nexid organisation): global query filter + cross-tenant write guard.</summary>
[WireName("ITenantOwned")]
public interface ITenantOwnedDomain
{
    Guid TenantId { get; set; }
}
