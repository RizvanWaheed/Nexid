using System.Security.Claims;
using System.Text.Json.Nodes;
using Nexid.AspNetCore.ResourceServer;
using Nexid.Protocol.OAuth.Domain;

namespace Nexid.Tests.OAuth;

/// <summary>OAuth 2.0 Token Exchange (RFC 8693): actor chains, may_act, narrowing scopes and lifetimes.</summary>
public sealed class TokenExchangeTestsOAuth
{
    [Fact]
    public void Delegation_records_the_current_actor_outermost()
    {
        var first = TokenExchangePolicy.Act("mcp-server", "mcp-server", null);
        Assert.Equal("""{"sub":"mcp-server"}""", first.ToJsonString());
        var second = TokenExchangePolicy.Act("agent-7", "orders-api", first);
        Assert.Equal("""{"sub":"agent-7","client_id":"orders-api","act":{"sub":"mcp-server"}}""", second.ToJsonString());
        Assert.Equal(2, TokenExchangePolicy.Depth(second));
        Assert.Equal(0, TokenExchangePolicy.Depth(null));
    }

    [Theory]
    [InlineData(null, "agent", "mcp", true)]                                  // no may_act: policy decides
    [InlineData("""{"sub":"mcp"}""", "mcp", "mcp", true)]
    [InlineData("""{"sub":"agent"}""", "agent", "mcp", true)]                 // the actor token's subject
    [InlineData("""{"sub":"other"}""", "agent", "mcp", false)]
    [InlineData("""{"client_id":"mcp"}""", "agent", "mcp", true)]
    [InlineData("""{"client_id":"other"}""", "agent", "mcp", false)]
    [InlineData("""{"sub":"agent","client_id":"other"}""", "agent", "mcp", false)] // both must match
    [InlineData("""{}""", "agent", "mcp", false)]                               // names nobody: nobody may act
    public void May_act_is_honoured(string? mayAct, string actor, string client, bool allowed) =>
        Assert.Equal(allowed, TokenExchangePolicy.MayAct(mayAct is null ? null : (JsonObject)JsonNode.Parse(mayAct)!, actor, client));

    [Fact]
    public void Exchanged_scopes_never_exceed_the_subject_tokens_and_fit_the_target()
    {
        var subject = new[] { "openid", "offline_access", "mcp:tools", "orders.read" };
        var accepted = new[] { "orders.read", "orders.write" };
        Assert.Equal(new[] { "orders.read" }, TokenExchangePolicy.Scopes([], subject, accepted).Scopes);
        Assert.Equal(new[] { "orders.read" }, TokenExchangePolicy.Scopes(["orders.read"], subject, accepted).Scopes);
        Assert.Equal("invalid_scope", TokenExchangePolicy.Scopes(["orders.write"], subject, accepted).Error);   // more than the subject had
        Assert.Equal("invalid_scope", TokenExchangePolicy.Scopes([], ["mcp:tools"], accepted).Error);          // nothing the target accepts
        Assert.DoesNotContain("offline_access", TokenExchangePolicy.Scopes(["offline_access", "orders.read"], subject, ["orders.read", "offline_access"]).Scopes);
    }

    [Fact]
    public void Exchanged_tokens_never_outlive_the_subject_token()
    {
        var now = DateTimeOffset.Parse("2026-12-09T10:00:00Z");
        var max = TimeSpan.FromMinutes(15);
        Assert.Equal(TimeSpan.FromMinutes(4), TokenExchangePolicy.Lifetime(now.AddMinutes(4), now, max));
        Assert.Equal(max, TokenExchangePolicy.Lifetime(now.AddHours(1), now, max));
        Assert.Null(TokenExchangePolicy.Lifetime(now.AddSeconds(-1), now, max));
        Assert.Equal(max, TokenExchangePolicy.Lifetime(null, now, max));
    }

    [Fact]
    public void Apis_read_the_actor_chain()
    {
        var act = TokenExchangePolicy.Act("agent-7", "orders-api", TokenExchangePolicy.Act("mcp-server", null, null));
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "alice"), new Claim("act", act.ToJsonString())], "test"));
        var chain = ActorChain.Of(user);
        Assert.Equal(2, chain.Count);
        Assert.Equal(new ActorChain.Actor("agent-7", "orders-api"), chain[0]);
        Assert.Equal(new ActorChain.Actor("mcp-server", null), chain[1]);
        Assert.True(ActorChain.IsDelegated(user));
        Assert.False(ActorChain.IsDelegated(new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", "alice")], "test"))));
    }

    [Fact]
    public void Modes()
    {
        Assert.True(TokenExchangePolicy.IsMode("delegation"));
        Assert.True(TokenExchangePolicy.IsMode("impersonation"));
        Assert.False(TokenExchangePolicy.IsMode("Delegation"));
        Assert.False(TokenExchangePolicy.IsMode(null));
    }
}
