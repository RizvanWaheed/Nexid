using Nexid.Auth.Contracts;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Domain;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.Saml.Application.Services;

/// <summary>Turns released claims into SAML attributes and a NameID according to the service provider's profile.</summary>
public static class AssertionClaimsServices
{
    /// <summary>Assertion protocols always ask the policy point for the full standard attribute set.</summary>
    public static readonly IReadOnlyList<string> Scopes = ["openid", "profile", "email", "roles", "groups"];

    private const string Basic = "urn:oasis:names:tc:SAML:2.0:attrname-format:basic";
    private const string Uri = "urn:oasis:names:tc:SAML:2.0:attrname-format:uri";

    public static IReadOnlyList<SamlAttributeModelContracts> Attributes(IReadOnlyList<ResolvedClaimContracts> claims, AttributeProfile profile) =>
        claims.Where(c => c.IdToken && !ClaimTypeUrisDomain.IsInternal(c.Type) && c.Values.Count > 0)
            .Select(c =>
            {
                var names = ClaimTypeUrisDomain.For(c.Type);
                return profile switch
                {
                    AttributeProfile.Oid when names is not null => new SamlAttributeModelContracts(names.Oid, Uri, names.OidFriendlyName, c.Values),
                    AttributeProfile.Microsoft when names is not null => new SamlAttributeModelContracts(names.Microsoft, Uri, null, c.Values),
                    AttributeProfile.Basic => new SamlAttributeModelContracts(c.Type, Basic, null, c.Values),
                    _ => new SamlAttributeModelContracts(c.Type, Basic, null, c.Values), // custom mapped claims keep their configured name
                };
            })
            .ToList();

    /// <summary>NameID value and format URN. Transient ids are random per assertion; Persistent uses the opaque user id.</summary>
    public static (string Value, string Format) NameId(SamlServiceProvider sp, IReadOnlyList<ResolvedClaimContracts> claims)
    {
        string? Claim(string type) => claims.FirstOrDefault(c => c.Type == type)?.Values.FirstOrDefault();
        var format = SamlUris.For(sp.NameIdFormat);
        var value = sp.NameIdFormat switch
        {
            NameIdFormat.Transient => "_" + Guid.NewGuid().ToString("N"),
            NameIdFormat.Persistent => Claim("sub"),
            NameIdFormat.EmailAddress => Claim("email"),
            _ => Claim(sp.NameIdClaim) ?? Claim("sub"),
        };
        return string.IsNullOrEmpty(value)
            ? throw new SamlProtocolException(SamlStatusCodes.Responder, "The user has no value for the configured NameID.", SamlStatusCodes.InvalidNameIdPolicy)
            : (value, format);
    }
}
