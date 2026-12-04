using Nexid.AppRegistry.Domain;
using Nexid.Auth.Contracts;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;

namespace Nexid.AppRegistry.Application.Services;

/// <summary>
/// Single source of truth for which identity data an application receives: standard claims gated by scope, plus the
/// app's claim mappings. OIDC/OAuth use the IdToken/AccessToken destinations; SAML and WS-Federation release IdToken claims.
/// </summary>
public static class ClaimResolverServices
{
    public static IReadOnlyList<ResolvedClaimContracts> Resolve(ClaimsDataDtoContracts data, TenantInfoTenancy tenant, RegisteredApp app, IReadOnlyCollection<string> scopes)
    {
        var u = data.User;
        bool profile = scopes.Contains("profile"), email = scopes.Contains("email"), roles = scopes.Contains("roles"), groups = scopes.Contains("groups");
        var claims = new List<ResolvedClaimContracts>();
        void Add(string type, string? value, bool id, bool access)
        {
            if (!string.IsNullOrEmpty(value)) claims.Add(new ResolvedClaimContracts(type, [value], id, access));
        }

        Add(ClaimNames.Subject, u.Id.ToString(), true, true);
        Add(ClaimNames.Name, u.DisplayName, profile, true);
        Add(ClaimNames.PreferredUsername, u.UserName, profile, true);
        Add(ClaimNames.GivenName, u.GivenName, profile, true);
        Add(ClaimNames.FamilyName, u.FamilyName, profile, true);
        Add(ClaimNames.Locale, u.Locale, profile, true);
        Add(ClaimNames.Email, u.Email, email, true);
        if (u.Email is not null) Add(ClaimNames.EmailVerified, u.EmailConfirmed ? "true" : "false", email, true);
        Add(ClaimNames.Tenant, tenant.Slug, true, true);
        Add(ClaimNames.TenantId, tenant.Id.ToString(), true, true);
        if (data.Roles.Count > 0) claims.Add(new ResolvedClaimContracts(ClaimNames.Role, data.Roles, roles, true));
        if (groups && data.GroupNames.Count > 0) claims.Add(new ResolvedClaimContracts(ClaimNames.Groups, data.GroupNames, true, true));

        foreach (var mapping in app.ClaimMappings)
        {
            if (ClaimNames.IsReserved(mapping.ClaimType)) continue;
            if (mapping.RequiredScope is { Length: > 0 } scope && !scopes.Contains(scope)) continue;
            IReadOnlyList<string> values = mapping.Source switch
            {
                ClaimSourceDomain.Static => mapping.Value is null ? [] : [mapping.Value],
                ClaimSourceDomain.UserAttribute => ResolveAttribute(u, tenant, mapping.Value) is { } v ? [v] : [],
                ClaimSourceDomain.GroupNames => data.GroupNames,
                ClaimSourceDomain.AppRoles => data.Roles,
                _ => [],
            };
            if (values.Count == 0) continue;
            claims.RemoveAll(c => c.Type == mapping.ClaimType);
            claims.Add(new ResolvedClaimContracts(mapping.ClaimType, values, mapping.IncludeInIdToken, mapping.IncludeInAccessToken));
        }
        return claims;
    }

    public static string? ResolveAttribute(UserDtoContracts u, TenantInfoTenancy t, string? attribute) => attribute?.Trim().ToLowerInvariant() switch
    {
        "userid" => u.Id.ToString(),
        "username" => u.UserName,
        "email" => u.Email,
        "displayname" => u.DisplayName,
        "givenname" => u.GivenName,
        "familyname" => u.FamilyName,
        "department" => u.Department,
        "jobtitle" => u.JobTitle,
        "locale" => u.Locale,
        "phonenumber" => u.PhoneNumber,
        "externalid" => u.ExternalId,
        "source" => u.Source.ToString().ToLowerInvariant(),
        "tenantslug" => t.Slug,
        "tenantname" => t.Name,
        _ => null,
    };
}
