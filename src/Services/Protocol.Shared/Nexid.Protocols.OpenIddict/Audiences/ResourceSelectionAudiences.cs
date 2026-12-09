namespace Nexid.Protocols.OpenIddict.Audiences;

/// <summary>
/// Which resource (audience) and scopes an access token gets (RFC 8707), with one audience per token. A null
/// <see cref="Resource"/> without error means no resource indicator is involved: the token keeps its scope-derived audiences.
/// </summary>
public sealed record ResourceSelectionAudiences(string? Error, string? Description, string? Resource, IReadOnlyList<string> Scopes)
{
    private static ResourceSelectionAudiences Fail(string description) => new(ResourceGrantAudiences.InvalidTarget, description, null, []);

    /// <summary>Authorization request: every requested resource must be one the client may ask for (several are allowed).</summary>
    public static ResourceSelectionAudiences? ValidateAuthorization(IEnumerable<string> requested, IReadOnlyDictionary<string, IReadOnlyList<string>> permitted)
    {
        foreach (var raw in requested)
        {
            var resource = ResourceGrantAudiences.Normalize(raw);
            if (resource is null) return Fail($"'{raw}' is not a valid resource indicator (absolute https URI without fragment or query).");
            if (!permitted.ContainsKey(resource)) return Fail($"The application may not request tokens for '{resource}'.");
        }
        return null;
    }

    /// <summary>
    /// Token request. <paramref name="requested"/>: the <c>resource</c> parameters of this request; <paramref name="granted"/>:
    /// the resources granted at authorization (empty for client credentials or when none were named);
    /// <paramref name="grantedScopes"/>: the scopes of the grant; <paramref name="permitted"/>: the client's resources.
    /// </summary>
    public static ResourceSelectionAudiences Select(IReadOnlyCollection<string> requested, IReadOnlyCollection<string> granted,
        IReadOnlyCollection<string> grantedScopes, IReadOnlyDictionary<string, IReadOnlyList<string>> permitted)
    {
        string resource;
        if (requested.Count > 1) return Fail("Ask for one resource per token: each access token has a single audience.");
        if (requested.Count == 1)
        {
            var raw = requested.First();
            if (ResourceGrantAudiences.Normalize(raw) is not { } normalized) return Fail($"'{raw}' is not a valid resource indicator.");
            if (!permitted.ContainsKey(normalized)) return Fail($"The application may not request tokens for '{normalized}'.");
            if (granted.Count > 0 && !granted.Contains(normalized)) return Fail($"'{normalized}' was not part of the authorization.");
            resource = normalized;
        }
        else if (granted.Count == 1)
        {
            resource = granted.First();
            if (!permitted.ContainsKey(resource)) return Fail($"The application may no longer request tokens for '{resource}'.");
        }
        else if (granted.Count > 1)
        {
            return Fail("Several resources were authorized: ask for one of them with the resource parameter.");
        }
        else
        {
            return new(null, null, null, grantedScopes.ToList());
        }

        var accepted = permitted[resource];
        var scopes = grantedScopes.Where(s => accepted.Contains(s, StringComparer.Ordinal) || ResourceGrantAudiences.GrantScopes.Contains(s)).Distinct().ToList();
        return new(null, null, resource, scopes);
    }
}
