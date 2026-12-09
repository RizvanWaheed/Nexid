using System.Text.Json.Nodes;

namespace Nexid.Protocol.OAuth.Domain;

/// <summary>
/// OAuth 2.0 Token Exchange (RFC 8693) rules: who may act, how the actor chain is recorded, which scopes and lifetime
/// an exchanged token may have. Delegation records the caller in <c>act</c> (§4.1); impersonation, opt-in per
/// application, does not.
/// </summary>
public static class TokenExchangePolicy
{
    public const string Delegation = "delegation";
    public const string Impersonation = "impersonation";

    public const string AccessTokenType = "urn:ietf:params:oauth:token-type:access_token";
    public const string JwtTokenType = "urn:ietf:params:oauth:token-type:jwt";

    /// <summary>Scopes that concern a user's grant, not an API: never carried into an exchanged token.</summary>
    private static readonly HashSet<string> GrantOnly = new(StringComparer.Ordinal) { "openid", "offline_access" };

    public static bool IsMode(string? mode) => mode is Delegation or Impersonation;

    /// <summary>How many actors are recorded: each nested <c>act</c> is one hop.</summary>
    public static int Depth(JsonObject? act)
    {
        var depth = 0;
        for (var current = act; current is not null; current = current["act"] as JsonObject) depth++;
        return depth;
    }

    /// <summary>
    /// The new <c>act</c> claim: the current actor (its <c>sub</c>, and the client it used), with the previous chain nested
    /// under it (RFC 8693 §4.1: the outermost <c>act</c> is the current actor).
    /// </summary>
    public static JsonObject Act(string actorSubject, string? clientId, JsonObject? previous)
    {
        var act = new JsonObject { ["sub"] = actorSubject };
        if (!string.IsNullOrEmpty(clientId) && clientId != actorSubject) act["client_id"] = clientId;
        if (previous is not null) act["act"] = previous.DeepClone();
        return act;
    }

    /// <summary>
    /// <c>may_act</c> (RFC 8693 §4.4): when the subject token names who may act for it, the actor must be that party —
    /// matched on <c>sub</c> or <c>client_id</c>. Without <c>may_act</c>, anyone permitted by policy may.
    /// </summary>
    public static bool MayAct(JsonObject? mayAct, string actorSubject, string clientId)
    {
        if (mayAct is null) return true;
        var sub = mayAct["sub"]?.GetValue<string>();
        var client = mayAct["client_id"]?.GetValue<string>();
        if (sub is null && client is null) return false;
        return (sub is null || sub == actorSubject || sub == clientId) && (client is null || client == clientId);
    }

    /// <summary>
    /// Scopes of the exchanged token: the requested ones (default: the subject token's), never more than the subject token
    /// had, and only those the target API accepts. Errors: <c>invalid_scope</c>.
    /// </summary>
    public static (string? Error, string? Description, IReadOnlyList<string> Scopes) Scopes(IReadOnlyCollection<string> requested,
        IReadOnlyCollection<string> subject, IReadOnlyCollection<string> accepted)
    {
        var beyond = requested.Where(s => !subject.Contains(s)).ToList();
        if (beyond.Count > 0)
            return ("invalid_scope", $"An exchanged token cannot have more than the subject token: {string.Join(' ', beyond)}.", []);
        var scopes = (requested.Count > 0 ? requested : subject)
            .Where(s => !GrantOnly.Contains(s) && accepted.Contains(s)).Distinct(StringComparer.Ordinal).ToList();
        return scopes.Count == 0
            ? ("invalid_scope", "None of the subject token's scopes is accepted by the requested API.", [])
            : (null, null, scopes);
    }

    /// <summary>The exchanged token's lifetime: the server's, but never beyond the subject token's expiry. Null when expired.</summary>
    public static TimeSpan? Lifetime(DateTimeOffset? subjectExpiry, DateTimeOffset now, TimeSpan maximum)
    {
        if (subjectExpiry is null) return maximum;
        var remaining = subjectExpiry.Value - now;
        return remaining <= TimeSpan.Zero ? null : remaining < maximum ? remaining : maximum;
    }
}
