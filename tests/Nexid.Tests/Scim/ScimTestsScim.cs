using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Protocol.Scim.Application.Services;
using Nexid.Protocol.Scim.Domain;

namespace Nexid.Tests.Scim;

public sealed class ScimTestsScim
{
    [Fact]
    public void Filters_parse_into_conjunctions()
    {
        var conditions = ScimFilterParser.Parse("userName eq \"alice@example.com\" and (active eq true) and externalId pr");
        Assert.Equal(3, conditions.Count);
        Assert.Equal(new ScimComparison("userName", "eq", "alice@example.com"), conditions[0]);
        Assert.Equal(new ScimComparison("externalId", "pr", null), conditions[2]);
        Assert.Equal("emails[type eq \"work\"].value", ScimFilterParser.Parse("emails[type eq \"work\"].value eq \"a@b.c\"")[0].AttributePath);
    }

    [Theory]
    [InlineData("userName eq \"a\" or userName eq \"b\"")]
    [InlineData("not (userName eq \"a\")")]
    [InlineData("userName xx \"a\"")]
    [InlineData("userName eq \"unterminated")]
    public void Unsupported_filters_are_invalidFilter(string filter)
    {
        var ex = Assert.Throws<ScimException>(() => ScimFilterParser.Parse(filter));
        Assert.Equal("invalidFilter", ex.ScimType);
    }

    [Fact]
    public void Query_translation_maps_attributes()
    {
        var q = ScimQueryTranslatorServices.Users("emails.value eq \"a@b.c\"", 11, 25);
        Assert.Equal(new ProvisioningConditionContracts(ProvisioningFieldContracts.Email, ProvisioningOperatorContracts.Eq, "a@b.c"), q.Conditions.Single());
        Assert.Equal((11, 25), (q.StartIndex, q.Count));
        Assert.Throws<ScimException>(() => ScimQueryTranslatorServices.Users("nickName eq \"x\"", null, null));
    }

    [Fact]
    public void Entra_style_patch_is_applied()
    {
        var state = new ScimUserStateServices { UserName = "alice", Email = "alice@old.com", Active = true };
        ScimUserMapperServices.ApplyPatch(state, JsonNode.Parse("""
            {"schemas":["urn:ietf:params:scim:api:messages:2.0:PatchOp"],"Operations":[
              {"op":"Replace","path":"active","value":"False"},
              {"op":"Add","path":"emails[type eq \"work\"].value","value":"alice@new.com"},
              {"op":"Replace","path":"urn:ietf:params:scim:schemas:extension:enterprise:2.0:User:department","value":"IT"},
              {"op":"replace","value":{"name.givenName":"Alice","displayName":"Alice A."}},
              {"op":"Remove","path":"title"}
            ]}
            """)!.AsObject());
        Assert.False(state.Active);
        Assert.Equal("alice@new.com", state.Email);
        Assert.Equal("IT", state.Department);
        Assert.Equal(("Alice", "Alice A."), (state.GivenName, state.DisplayName));
        Assert.Null(state.Title);
    }

    [Fact]
    public void Group_member_patch_operations()
    {
        var id = Guid.NewGuid();
        var other = Guid.NewGuid();
        var (_, _, _, add, remove, replace) = ScimGroupMapperServices.ApplyPatch(JsonNode.Parse($$"""
            {"Operations":[
              {"op":"add","path":"members","value":[{"value":"{{id}}"}]},
              {"op":"remove","path":"members[value eq \"{{other}}\"]"}
            ]}
            """)!.AsObject());
        Assert.Equal(new[] { id }, add);
        Assert.Equal(new[] { other }, remove);
        Assert.Null(replace);
    }

    [Fact]
    public void User_resource_round_trip()
    {
        var user = new ProvisionedUserContracts(Guid.NewGuid(), "alice", "alice@example.com", "Alice", "Alice", "Smith", "IT", "Engineer", "+1", "en", "E1", true,
            DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, []);
        var resource = ScimUserMapperServices.ToResource(user, "https://idp/scim/v2/acme");
        var state = ScimUserMapperServices.FromResource(resource);
        Assert.Equal(("alice", "alice@example.com", "IT", "Smith"), (state.UserName, state.Email, state.Department, state.FamilyName));
        Assert.Equal("https://idp/scim/v2/acme/Users/" + user.Id, resource["meta"]!["location"]!.GetValue<string>());
    }

    [Fact]
    public void Tokens_hash_deterministically_and_hint_hides_the_secret()
    {
        Assert.Equal(ScimClient.Hash("nxscim_abc"), ScimClient.Hash("nxscim_abc"));
        Assert.DoesNotContain("SECRETPART", ScimClient.Hint("nxscim_SECRETPARTxyz1234"));
    }
}
