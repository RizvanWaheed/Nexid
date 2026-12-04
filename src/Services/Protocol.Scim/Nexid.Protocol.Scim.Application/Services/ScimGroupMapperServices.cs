using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Nexid.Auth.Contracts;
using Nexid.Protocol.Scim.Domain;

namespace Nexid.Protocol.Scim.Application.Services;

public static partial class ScimGroupMapperServices
{
    public static JsonObject ToResource(ProvisionedGroupContracts g, string baseUrl, bool includeMembers)
    {
        var o = new JsonObject
        {
            ["schemas"] = new JsonArray(ScimJsonServices.GroupSchema),
            ["id"] = g.Id.ToString(),
            ["displayName"] = g.DisplayName,
            ["meta"] = new JsonObject
            {
                ["resourceType"] = "Group", ["created"] = g.CreatedAt.ToString("O", CultureInfo.InvariantCulture), ["location"] = $"{baseUrl}/Groups/{g.Id}",
            },
        };
        if (g.ExternalId is not null) o["externalId"] = g.ExternalId;
        if (includeMembers)
        {
            var members = new JsonArray();
            foreach (var m in g.Members) members.Add(new JsonObject { ["value"] = m.Id.ToString(), ["display"] = m.Display, ["$ref"] = $"{baseUrl}/Users/{m.Id}", ["type"] = "User" });
            o["members"] = members;
        }
        return o;
    }

    public static ProvisionGroupRequestContracts FromResource(JsonObject r, Guid connectorId, bool replaceMembers) =>
        new(ScimJsonServices.Str(ScimJsonServices.Get(r, "displayName")) ?? throw ScimException.InvalidValue("displayName is required."),
            ScimJsonServices.Str(ScimJsonServices.Get(r, "externalId")),
            replaceMembers || ScimJsonServices.Get(r, "members") is not null ? MemberIds(ScimJsonServices.Get(r, "members")) : null,
            connectorId);

    /// <summary>Applies a PatchOp; returns the renamed fields (if any) and the membership delta.</summary>
    public static (string? DisplayName, string? ExternalId, bool ExternalIdChanged, List<Guid> Add, List<Guid> Remove, List<Guid>? ReplaceAll) ApplyPatch(JsonObject patch)
    {
        if (ScimJsonServices.Get(patch, "Operations") is not JsonArray operations || operations.Count == 0)
            throw ScimException.InvalidValue("PatchOp requires Operations.");
        string? displayName = null, externalId = null;
        var externalIdChanged = false;
        var add = new List<Guid>();
        var remove = new List<Guid>();
        List<Guid>? replaceAll = null;

        foreach (var op in operations.OfType<JsonObject>())
        {
            var kind = ScimJsonServices.Str(ScimJsonServices.Get(op, "op"))?.ToLowerInvariant();
            var path = ScimJsonServices.Str(ScimJsonServices.Get(op, "path"));
            var value = ScimJsonServices.Get(op, "value");
            switch (kind, path?.ToLowerInvariant())
            {
                case ("add", "members"):
                    add.AddRange(MemberIds(value));
                    break;
                case ("replace", "members"):
                    replaceAll = MemberIds(value);
                    break;
                case ("remove", "members"):
                    if (value is null) replaceAll = [];
                    else remove.AddRange(MemberIds(value));
                    break;
                case ("remove", { } p) when MemberFilter().Match(p) is { Success: true } m:
                    remove.Add(ParseId(m.Groups[1].Value));
                    break;
                case ("add" or "replace", "displayname"):
                    displayName = ScimJsonServices.Str(value);
                    break;
                case ("add" or "replace", "externalid"):
                    externalId = ScimJsonServices.Str(value);
                    externalIdChanged = true;
                    break;
                case ("add" or "replace", null) when value is JsonObject values:
                    if (ScimJsonServices.Get(values, "displayName") is { } dn) displayName = ScimJsonServices.Str(dn);
                    if (ScimJsonServices.Get(values, "externalId") is { } ext)
                    {
                        externalId = ScimJsonServices.Str(ext);
                        externalIdChanged = true;
                    }
                    if (ScimJsonServices.Get(values, "members") is { } members)
                    {
                        if (kind == "replace") replaceAll = MemberIds(members);
                        else add.AddRange(MemberIds(members));
                    }
                    break;
                default:
                    throw ScimException.InvalidPath($"Unsupported group patch '{kind} {path}'.");
            }
        }
        return (displayName, externalId, externalIdChanged, add, remove, replaceAll);
    }

    public static List<Guid> MemberIds(JsonNode? members) => members switch
    {
        null => [],
        JsonArray array => array.OfType<JsonObject>().Select(m => ParseId(ScimJsonServices.Str(ScimJsonServices.Get(m, "value")))).ToList(),
        JsonObject single => [ParseId(ScimJsonServices.Str(ScimJsonServices.Get(single, "value")))],
        _ => throw ScimException.InvalidValue("members must be an array of {value}."),
    };

    private static Guid ParseId(string? value) =>
        Guid.TryParse(value, out var id) ? id : throw ScimException.InvalidValue($"'{value}' is not a valid member id.");

    [GeneratedRegex("""^members\[\s*value\s+eq\s+"([^"]+)"\s*\]$""", RegexOptions.IgnoreCase)]
    private static partial Regex MemberFilter();
}
