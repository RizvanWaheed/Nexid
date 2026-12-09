using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Nexid.AspNetCore.ResourceServer;

/// <summary>
/// Who is acting on the user's behalf (RFC 8693 §4.1): a token obtained by token exchange in delegation mode carries an
/// <c>act</c> claim naming the current actor, with earlier actors nested inside it.
/// </summary>
public static class ActorChain
{
    /// <summary>One actor: its subject and, when it used a client of another name, that client.</summary>
    public sealed record Actor(string Subject, string? ClientId);

    /// <summary>The actors, the current one first; empty when the caller acts for itself.</summary>
    public static IReadOnlyList<Actor> Of(ClaimsPrincipal user)
    {
        var actors = new List<Actor>();
        if (user.FindFirst("act")?.Value is not { Length: > 0 } json) return actors;
        JsonObject? current;
        try
        {
            current = JsonNode.Parse(json) as JsonObject;
        }
        catch (JsonException)
        {
            return actors;
        }
        while (current?["sub"]?.GetValue<string>() is { } sub)
        {
            actors.Add(new Actor(sub, current["client_id"]?.GetValue<string>()));
            current = current["act"] as JsonObject;
        }
        return actors;
    }

    /// <summary>True when the request is made by someone acting for the token's subject (delegation).</summary>
    public static bool IsDelegated(ClaimsPrincipal user) => Of(user).Count > 0;
}
