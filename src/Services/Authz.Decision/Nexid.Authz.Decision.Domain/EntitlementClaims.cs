using System.Text.Json;

namespace Nexid.Authz.Decision.Domain;

/// <summary>Claims added to a token, and how they were chosen.</summary>
/// <param name="Mode"><c>api</c>, <c>token</c> or <c>cache</c> (also the value of the <c>authz_mode</c> claim).</param>
/// <param name="Overage">Token delivery was configured but the claims exceeded <see cref="AccessProfile.MaxTokenBytes"/>.</param>
public sealed record TokenClaimSet(string Mode, IReadOnlyDictionary<string, JsonElement> Claims, bool Overage, int Bytes, bool IdToken)
{
    /// <summary>True when the entitlements must be written to the cache under <see cref="EntitlementClaims.Context"/>.</summary>
    public bool NeedsCache => Mode == EntitlementClaims.ModeCache;
}

/// <summary>
/// Claim names and their construction. Prefixed <c>authz_</c> so they never collide with Nexid's own <c>roles</c> and
/// <c>groups</c> claims (application roles and directory groups released by the application policy).
/// </summary>
public static class EntitlementClaims
{
    public const string Mode = "authz_mode";
    public const string Roles = "authz_roles";
    public const string Groups = "authz_groups";
    public const string Permissions = "authz_permissions";
    public const string Denied = "authz_denied";
    public const string Attributes = "authz_attributes";
    public const string Revisions = "authz_rev";
    public const string Context = "authz_ctx";
    public const string Overage = "authz_overage";

    public const string ModeApi = "api";
    public const string ModeToken = "token";
    public const string ModeCache = "cache";

    public static TokenClaimSet Build(AccessProfile profile, SubjectEntitlements? entitlements, string cacheContext)
    {
        var claims = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        if (profile.Delivery == EntitlementDelivery.Api || entitlements is null)
        {
            claims[Mode] = Json(ModeApi);
            return new TokenClaimSet(ModeApi, claims, false, 0, false);
        }

        if (profile.Delivery == EntitlementDelivery.Token)
        {
            var content = Content(profile, entitlements);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(content).Length;
            if (bytes <= profile.MaxTokenBytes)
            {
                foreach (var (k, v) in content) claims[k] = v;
                claims[Mode] = Json(ModeToken);
                claims[Revisions] = Json(entitlements.Revisions);
                return new TokenClaimSet(ModeToken, claims, false, bytes, profile.IncludeInIdToken);
            }
            // Too large for a token (like the groups overage of other identity providers): fall back to the cache.
            claims[Overage] = Json(true);
        }

        claims[Mode] = Json(ModeCache);
        claims[Context] = Json(cacheContext);
        claims[Revisions] = Json(entitlements.Revisions);
        return new TokenClaimSet(ModeCache, claims, claims.ContainsKey(Overage), 0, profile.IncludeInIdToken);
    }

    /// <summary>Only the content the profile asks for; empty lists are left out.</summary>
    public static Dictionary<string, JsonElement> Content(AccessProfile profile, SubjectEntitlements e)
    {
        var c = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        if (profile.Content.Contains(EntitlementContent.Roles) && e.Roles.Count > 0) c[Roles] = Json(e.Roles);
        if (profile.Content.Contains(EntitlementContent.Groups) && e.Groups.Count > 0) c[Groups] = Json(e.Groups);
        if (profile.Content.Contains(EntitlementContent.Permissions))
        {
            if (e.Permissions.Count > 0) c[Permissions] = Json(e.Permissions);
            if (e.DeniedPermissions.Count > 0) c[Denied] = Json(e.DeniedPermissions);
        }
        if (profile.Content.Contains(EntitlementContent.Attributes) && e.Attributes.Count > 0) c[Attributes] = Json(e.Attributes);
        return c;
    }

    private static JsonElement Json<T>(T value) => JsonSerializer.SerializeToElement(value);
}
