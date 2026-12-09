namespace Nexid.Tenant.Application.Options;

/// <summary>Home-realm discovery (<c>Nexid:DomainRouting</c>).</summary>
public sealed class DomainRoutingOptions
{
    public const string Section = "Nexid:DomainRouting";

    /// <summary>Routes are used only after the domain's DNS TXT record is found. Turn off only for closed test networks.</summary>
    public bool RequireVerification { get; set; } = true;
    /// <summary>Name of the TXT record under the domain (<c>_nexid-verification.contoso.com</c>).</summary>
    public string RecordName { get; set; } = "_nexid-verification";
}
