using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nexid.Auth.Auditing;
using Nexid.Auth.SharedKernel;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Application.Options;
using Nexid.Protocol.OAuth.Domain;

namespace Nexid.Protocol.OAuth.Application.Services;

/// <summary>
/// Decides OAuth 2.0 Token Exchange requests (RFC 8693). An application that serves an API exchanges an access token
/// issued for that API for a token to call another API on the same user's behalf:
/// <list type="bullet">
/// <item>the client must have token exchange turned on; only access tokens are exchanged, and only those whose audience
/// is an API the client serves;</item>
/// <item>the target must be one of the client's granted API resources (validated by the shared resource handler);</item>
/// <item>scopes never exceed the subject token's and are limited to what the target accepts; the lifetime never
/// exceeds the subject token's;</item>
/// <item>delegation records the actor in <c>act</c> (chain depth limited); impersonation is opt-in and cannot erase an
/// existing chain; <c>may_act</c> in the subject token is honoured.</item>
/// </list>
/// Every decision, allowed or refused, is audited with the full actor chain.
/// </summary>
public sealed class TokenExchangeService(IOAuthDbContextAbstractions db, IOptions<TokenExchangeOptions> options, IAuditPublisherAuditing audit, TimeProvider time)
{
    /// <summary>What the subject token says.</summary>
    public sealed record SubjectToken(string Subject, IReadOnlyCollection<string> Audiences, IReadOnlyCollection<string> Scopes, string? Act, string? MayAct,
        DateTimeOffset? ExpiresAt, string? ClientId);

    /// <summary>Who the actor token says is acting (an agent proving its own identity).</summary>
    public sealed record ActorToken(string Subject, string? ClientId);

    public sealed record Outcome(string? Error, string? Description, string Resource, IReadOnlyList<string> Scopes, JsonObject? Act, TimeSpan Lifetime, string Mode)
    {
        public bool Allowed => Error is null;
    }

    public async Task<Outcome> DecideAsync(string clientId, string? subjectTokenType, SubjectToken subject, ActorToken? actor, string target,
        IReadOnlyCollection<string> requestedScopes, IReadOnlyDictionary<string, IReadOnlyList<string>> permitted, CancellationToken ct)
    {
        var client = await db.Clients.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(c => c.ClientId == clientId, ct);
        var resource = ResourceIndicatorDomain.Normalize(target) ?? target;
        var outcome = Decide(client, subjectTokenType, subject, actor, resource, requestedScopes, permitted);

        await audit.RecordAsync(new AuditEntryAuditing(outcome.Allowed ? "oauth.token.exchanged" : "oauth.token.exchange_refused",
            outcome.Allowed ? AuditOutcomeDomain.Success : AuditOutcomeDomain.Failure)
        {
            TenantId = client?.TenantId, ActorType = "client", ActorId = clientId, TargetType = "api_resource", TargetId = resource,
            Data = new
            {
                subject = subject.Subject, from = subject.Audiences, to = resource, scopes = outcome.Scopes, mode = outcome.Mode,
                actor = actor?.Subject ?? clientId, chain = outcome.Act?.ToJsonString() ?? subject.Act, error = outcome.Error, reason = outcome.Description,
            },
        }, ct);
        return outcome;
    }

    private Outcome Decide(OAuthClient? client, string? subjectTokenType, SubjectToken subject, ActorToken? actor, string resource,
        IReadOnlyCollection<string> requestedScopes, IReadOnlyDictionary<string, IReadOnlyList<string>> permitted)
    {
        var settings = options.Value;
        var mode = client?.TokenExchangeMode ?? TokenExchangePolicy.Delegation;
        Outcome Fail(string error, string description) => new(error, description, resource, [], null, TimeSpan.Zero, mode);

        if (!settings.Enabled) return Fail("unsupported_grant_type", "Token exchange is turned off on this installation.");
        if (client is not { TokenExchange: true }) return Fail("unauthorized_client", "This application may not exchange tokens.");
        if (subjectTokenType != TokenExchangePolicy.AccessTokenType) return Fail("invalid_request", "Only access tokens can be exchanged.");

        // The subject token must have been issued for an API this client serves: an API exchanges its callers' tokens,
        // never a token it intercepted on its way to someone else.
        var served = client.ServedResources.ToHashSet(StringComparer.Ordinal);
        if (!subject.Audiences.Select(a => ResourceIndicatorDomain.Normalize(a) ?? a).Any(served.Contains))
            return Fail("invalid_grant", "The subject token was not issued for an API this application serves.");
        if (!permitted.TryGetValue(resource, out var accepted)) return Fail("invalid_target", $"The application may not request tokens for '{resource}'.");

        var actorSubject = actor?.Subject ?? client.ClientId;
        if (!TokenExchangePolicy.MayAct(Parse(subject.MayAct), actorSubject, client.ClientId))
            return Fail("invalid_grant", "The subject token does not allow this party to act for it (may_act).");

        var previous = Parse(subject.Act);
        JsonObject? act = null;
        if (mode == TokenExchangePolicy.Impersonation)
        {
            if (previous is not null) return Fail("invalid_grant", "A delegated token cannot be exchanged by impersonation: its actor chain would be lost.");
        }
        else
        {
            var depth = TokenExchangePolicy.Depth(previous) + 1;
            var max = Math.Clamp(settings.MaxDelegationDepth, 1, 10);
            if (depth > max) return Fail("invalid_grant", $"The delegation chain would have {depth} actors; at most {max} are allowed.");
            act = TokenExchangePolicy.Act(actorSubject, client.ClientId, previous);
        }

        var (scopeError, scopeDescription, scopes) = TokenExchangePolicy.Scopes(requestedScopes, subject.Scopes, accepted.ToHashSet(StringComparer.Ordinal));
        if (scopeError is not null) return Fail(scopeError, scopeDescription!);

        if (TokenExchangePolicy.Lifetime(subject.ExpiresAt, time.GetUtcNow(), settings.MaxLifetime) is not { } lifetime)
            return Fail("invalid_grant", "The subject token has expired.");
        return new Outcome(null, null, resource, scopes, act, lifetime, mode);
    }

    private static JsonObject? Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            return JsonNode.Parse(json) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
