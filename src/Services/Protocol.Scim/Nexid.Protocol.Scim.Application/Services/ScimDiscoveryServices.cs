using System.Text.Json.Nodes;

namespace Nexid.Protocol.Scim.Application.Services;

/// <summary>ServiceProviderConfig, ResourceTypes and Schemas (RFC 7643 §5–§7, RFC 7644 §4).</summary>
public static class ScimDiscoveryServices
{
    public static JsonObject ServiceProviderConfig(string baseUrl) => new()
    {
        ["schemas"] = new JsonArray("urn:ietf:params:scim:schemas:core:2.0:ServiceProviderConfig"),
        ["documentationUri"] = baseUrl,
        ["patch"] = new JsonObject { ["supported"] = true },
        ["bulk"] = new JsonObject { ["supported"] = false, ["maxOperations"] = 0, ["maxPayloadSize"] = 0 },
        ["filter"] = new JsonObject { ["supported"] = true, ["maxResults"] = 500 },
        ["changePassword"] = new JsonObject { ["supported"] = false },
        ["sort"] = new JsonObject { ["supported"] = false },
        ["etag"] = new JsonObject { ["supported"] = true },
        ["authenticationSchemes"] = new JsonArray(new JsonObject
        {
            ["type"] = "oauthbearertoken", ["name"] = "Bearer token", ["description"] = "Per-client token issued in the Nexid admin console.", ["primary"] = true,
        }),
        ["meta"] = new JsonObject { ["resourceType"] = "ServiceProviderConfig", ["location"] = $"{baseUrl}/ServiceProviderConfig" },
    };

    public static JsonObject ResourceTypes(string baseUrl) => ScimJsonServices.List(
    [
        new JsonObject
        {
            ["schemas"] = new JsonArray("urn:ietf:params:scim:schemas:core:2.0:ResourceType"), ["id"] = "User", ["name"] = "User", ["endpoint"] = "/Users",
            ["schema"] = ScimJsonServices.UserSchema,
            ["schemaExtensions"] = new JsonArray(new JsonObject { ["schema"] = ScimJsonServices.EnterpriseSchema, ["required"] = false }),
            ["meta"] = new JsonObject { ["resourceType"] = "ResourceType", ["location"] = $"{baseUrl}/ResourceTypes/User" },
        },
        new JsonObject
        {
            ["schemas"] = new JsonArray("urn:ietf:params:scim:schemas:core:2.0:ResourceType"), ["id"] = "Group", ["name"] = "Group", ["endpoint"] = "/Groups",
            ["schema"] = ScimJsonServices.GroupSchema,
            ["meta"] = new JsonObject { ["resourceType"] = "ResourceType", ["location"] = $"{baseUrl}/ResourceTypes/Group" },
        },
    ], 2, 1);

    public static JsonObject Schemas(string baseUrl) => ScimJsonServices.List(
    [
        Schema(baseUrl, ScimJsonServices.UserSchema, "User",
            Attr("userName", "string", required: true, uniqueness: "server"), Attr("displayName", "string"), Attr("title", "string"),
            Attr("preferredLanguage", "string"), Attr("externalId", "string"), Attr("active", "boolean"),
            Complex("name", Attr("givenName", "string"), Attr("familyName", "string"), Attr("formatted", "string", mutability: "readOnly")),
            Complex("emails", true, Attr("value", "string"), Attr("type", "string"), Attr("primary", "boolean")),
            Complex("phoneNumbers", true, Attr("value", "string"), Attr("type", "string")),
            Complex("groups", true, Attr("value", "string", mutability: "readOnly"), Attr("display", "string", mutability: "readOnly"))),
        Schema(baseUrl, ScimJsonServices.EnterpriseSchema, "EnterpriseUser", Attr("department", "string")),
        Schema(baseUrl, ScimJsonServices.GroupSchema, "Group", Attr("displayName", "string", required: true), Attr("externalId", "string"),
            Complex("members", true, Attr("value", "string"), Attr("display", "string", mutability: "readOnly"))),
    ], 3, 1);

    private static JsonObject Schema(string baseUrl, string id, string name, params JsonObject[] attributes)
    {
        var attrs = new JsonArray();
        foreach (var a in attributes) attrs.Add(a);
        return new JsonObject
        {
            ["schemas"] = new JsonArray("urn:ietf:params:scim:schemas:core:2.0:Schema"), ["id"] = id, ["name"] = name, ["attributes"] = attrs,
            ["meta"] = new JsonObject { ["resourceType"] = "Schema", ["location"] = $"{baseUrl}/Schemas/{id}" },
        };
    }

    private static JsonObject Attr(string name, string type, bool required = false, string mutability = "readWrite", string uniqueness = "none") => new()
    {
        ["name"] = name, ["type"] = type, ["multiValued"] = false, ["required"] = required, ["caseExact"] = false, ["mutability"] = mutability,
        ["returned"] = "default", ["uniqueness"] = uniqueness,
    };

    private static JsonObject Complex(string name, params JsonObject[] sub) => Complex(name, false, sub);

    private static JsonObject Complex(string name, bool multiValued, params JsonObject[] sub)
    {
        var subs = new JsonArray();
        foreach (var s in sub) subs.Add(s);
        return new JsonObject
        {
            ["name"] = name, ["type"] = "complex", ["multiValued"] = multiValued, ["required"] = false, ["mutability"] = "readWrite", ["returned"] = "default",
            ["subAttributes"] = subs,
        };
    }
}
