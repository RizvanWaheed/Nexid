using System.Globalization;
using System.Text.Json.Nodes;
using Nexid.Protocol.Scim.Domain;

namespace Nexid.Protocol.Scim.Application.Services;

/// <summary>SCIM JSON helpers: attribute names are case-insensitive (RFC 7643 §2.1).</summary>
public static class ScimJsonServices
{
    public const string UserSchema = "urn:ietf:params:scim:schemas:core:2.0:User";
    public const string GroupSchema = "urn:ietf:params:scim:schemas:core:2.0:Group";
    public const string EnterpriseSchema = "urn:ietf:params:scim:schemas:extension:enterprise:2.0:User";
    public const string ListSchema = "urn:ietf:params:scim:api:messages:2.0:ListResponse";
    public const string PatchSchema = "urn:ietf:params:scim:api:messages:2.0:PatchOp";
    public const string ErrorSchema = "urn:ietf:params:scim:api:messages:2.0:Error";

    public static JsonNode? Get(JsonObject? o, string name)
    {
        if (o is null) return null;
        foreach (var (key, value) in o)
            if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) return value;
        return null;
    }

    public static string? Str(JsonNode? n) => n switch
    {
        null => null,
        JsonValue v when v.TryGetValue<string>(out var s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim(),
        JsonValue v when v.TryGetValue<bool>(out var b) => b ? "true" : "false",
        JsonValue v when v.TryGetValue<decimal>(out var d) => d.ToString(CultureInfo.InvariantCulture),
        _ => throw ScimException.InvalidValue("Expected a string value."),
    };

    /// <summary>Booleans arrive as true/false or, from some clients, as "True"/"False" strings.</summary>
    public static bool? Bool(JsonNode? n) => n switch
    {
        null => null,
        JsonValue v when v.TryGetValue<bool>(out var b) => b,
        JsonValue v when v.TryGetValue<string>(out var s) && bool.TryParse(s, out var p) => p,
        _ => throw ScimException.InvalidValue("Expected a boolean value."),
    };

    /// <summary>The value of the primary entry, else the "work" entry, else the first one, of a multi-valued attribute.</summary>
    public static string? Primary(JsonNode? multi)
    {
        if (multi is not JsonArray array) return Str(multi);
        var items = array.OfType<JsonObject>().ToList();
        var chosen = items.FirstOrDefault(i => Bool(Get(i, "primary")) == true)
                     ?? items.FirstOrDefault(i => string.Equals(Str(Get(i, "type")), "work", StringComparison.OrdinalIgnoreCase))
                     ?? items.FirstOrDefault();
        return Str(Get(chosen, "value"));
    }

    public static JsonObject Error(int status, string? scimType, string detail)
    {
        var o = new JsonObject { ["schemas"] = new JsonArray(ErrorSchema), ["status"] = status.ToString(CultureInfo.InvariantCulture), ["detail"] = detail };
        if (scimType is not null) o["scimType"] = scimType;
        return o;
    }

    public static JsonObject List(IEnumerable<JsonObject> resources, int total, int startIndex)
    {
        var array = new JsonArray();
        foreach (var r in resources) array.Add(r);
        return new JsonObject
        {
            ["schemas"] = new JsonArray(ListSchema), ["totalResults"] = total, ["startIndex"] = startIndex, ["itemsPerPage"] = array.Count, ["Resources"] = array,
        };
    }
}
