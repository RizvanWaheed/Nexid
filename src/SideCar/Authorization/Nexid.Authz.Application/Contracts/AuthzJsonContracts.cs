using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nexid.Authz.Contracts;

/// <summary>
/// JSON conventions of every Authz API (public and internal): camelCase properties, snake_case enum values
/// (<c>"not_applicable"</c>, <c>"deny_overrides"</c>), nulls omitted. Internal clients must use the same options.
/// </summary>
public static class AuthzJsonContracts
{
    public static readonly JsonSerializerOptions Options = Configure(new JsonSerializerOptions(JsonSerializerDefaults.Web));

    public static JsonSerializerOptions Configure(JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower));
        options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
        return options;
    }
}
