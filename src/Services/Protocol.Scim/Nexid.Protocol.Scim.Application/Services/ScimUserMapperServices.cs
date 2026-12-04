using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Nexid.Auth.Contracts;
using Nexid.Protocol.Scim.Domain;

namespace Nexid.Protocol.Scim.Application.Services;

/// <summary>SCIM User resource ↔ directory user, including PATCH (RFC 7644 §3.5.2) on the supported attributes.</summary>
public static class ScimUserMapperServices
{
    public static JsonObject ToResource(ProvisionedUserContracts u, string baseUrl)
    {
        var location = $"{baseUrl}/Users/{u.Id}";
        var o = new JsonObject
        {
            ["schemas"] = new JsonArray(ScimJsonServices.UserSchema, ScimJsonServices.EnterpriseSchema),
            ["id"] = u.Id.ToString(),
            ["userName"] = u.UserName,
            ["active"] = u.Active,
            ["meta"] = new JsonObject
            {
                ["resourceType"] = "User", ["created"] = u.CreatedAt.ToString("O", CultureInfo.InvariantCulture),
                ["lastModified"] = u.LastModified.ToString("O", CultureInfo.InvariantCulture), ["location"] = location, ["version"] = Version(u),
            },
        };
        if (u.ExternalId is not null) o["externalId"] = u.ExternalId;
        if (u.DisplayName is not null) o["displayName"] = u.DisplayName;
        if (u.GivenName is not null || u.FamilyName is not null)
            o["name"] = new JsonObject
            {
                ["givenName"] = u.GivenName, ["familyName"] = u.FamilyName,
                ["formatted"] = string.Join(' ', new[] { u.GivenName, u.FamilyName }.Where(s => !string.IsNullOrEmpty(s))),
            };
        if (u.Email is not null) o["emails"] = new JsonArray(new JsonObject { ["value"] = u.Email, ["type"] = "work", ["primary"] = true });
        if (u.PhoneNumber is not null) o["phoneNumbers"] = new JsonArray(new JsonObject { ["value"] = u.PhoneNumber, ["type"] = "work" });
        if (u.JobTitle is not null) o["title"] = u.JobTitle;
        if (u.Locale is not null) o["preferredLanguage"] = u.Locale;
        if (u.Department is not null) o[ScimJsonServices.EnterpriseSchema] = new JsonObject { ["department"] = u.Department };
        if (u.Groups.Count > 0)
        {
            var groups = new JsonArray();
            foreach (var g in u.Groups) groups.Add(new JsonObject { ["value"] = g.Id.ToString(), ["display"] = g.Display, ["$ref"] = $"{baseUrl}/Groups/{g.Id}" });
            o["groups"] = groups;
        }
        return o;
    }

    public static string Version(ProvisionedUserContracts u) =>
        "W/\"" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('|', u.UserName, u.Email, u.DisplayName, u.GivenName, u.FamilyName,
            u.Department, u.JobTitle, u.PhoneNumber, u.Locale, u.ExternalId, u.Active, string.Join(',', u.Groups.Select(g => g.Id))))))[..16] + "\"";

    public static ScimUserStateServices FromUser(ProvisionedUserContracts u) => new()
    {
        UserName = u.UserName, Email = u.Email, DisplayName = u.DisplayName, GivenName = u.GivenName, FamilyName = u.FamilyName, Department = u.Department,
        Title = u.JobTitle, Phone = u.PhoneNumber, Locale = u.Locale, ExternalId = u.ExternalId, Active = u.Active,
    };

    /// <summary>Full representation (POST / PUT). Attributes not present are cleared, per PUT replace semantics.</summary>
    public static ScimUserStateServices FromResource(JsonObject r)
    {
        var name = ScimJsonServices.Get(r, "name") as JsonObject;
        var enterprise = ScimJsonServices.Get(r, ScimJsonServices.EnterpriseSchema) as JsonObject;
        return new ScimUserStateServices
        {
            UserName = ScimJsonServices.Str(ScimJsonServices.Get(r, "userName")) ?? throw ScimException.InvalidValue("userName is required."),
            Email = ScimJsonServices.Primary(ScimJsonServices.Get(r, "emails")),
            DisplayName = ScimJsonServices.Str(ScimJsonServices.Get(r, "displayName")),
            GivenName = ScimJsonServices.Str(ScimJsonServices.Get(name, "givenName")),
            FamilyName = ScimJsonServices.Str(ScimJsonServices.Get(name, "familyName")),
            Department = ScimJsonServices.Str(ScimJsonServices.Get(enterprise, "department")),
            Title = ScimJsonServices.Str(ScimJsonServices.Get(r, "title")),
            Phone = ScimJsonServices.Primary(ScimJsonServices.Get(r, "phoneNumbers")),
            Locale = ScimJsonServices.Str(ScimJsonServices.Get(r, "preferredLanguage")) ?? ScimJsonServices.Str(ScimJsonServices.Get(r, "locale")),
            ExternalId = ScimJsonServices.Str(ScimJsonServices.Get(r, "externalId")),
            Active = ScimJsonServices.Bool(ScimJsonServices.Get(r, "active")) ?? true,
        };
    }

    public static ProvisionUserRequestContracts ToRequest(ScimUserStateServices s, Guid connectorId) =>
        new(s.UserName ?? throw ScimException.InvalidValue("userName is required."), s.Email, s.DisplayName, s.GivenName, s.FamilyName, s.Department, s.Title,
            s.Phone, s.Locale, s.ExternalId, s.Active, connectorId);

    public static void ApplyPatch(ScimUserStateServices state, JsonObject patch)
    {
        if (ScimJsonServices.Get(patch, "Operations") is not JsonArray operations || operations.Count == 0)
            throw ScimException.InvalidValue("PatchOp requires Operations.");
        foreach (var op in operations.OfType<JsonObject>())
        {
            var kind = ScimJsonServices.Str(ScimJsonServices.Get(op, "op"))?.ToLowerInvariant();
            var path = ScimJsonServices.Str(ScimJsonServices.Get(op, "path"));
            var value = ScimJsonServices.Get(op, "value");
            if (kind is not ("add" or "replace" or "remove")) throw ScimException.InvalidValue($"Unknown patch op '{kind}'.");
            if (path is null)
            {
                if (kind == "remove") throw ScimException.NoTarget("remove requires a path.");
                if (value is not JsonObject values) throw ScimException.InvalidValue("A patch without path needs an object value.");
                foreach (var (key, v) in values) Set(state, key, v);
                continue;
            }
            Set(state, path, kind == "remove" ? null : value);
        }
    }

    private static void Set(ScimUserStateServices s, string path, JsonNode? value)
    {
        var p = path.Trim();
        if (p.StartsWith(ScimJsonServices.EnterpriseSchema, StringComparison.OrdinalIgnoreCase))
        {
            var rest = p[ScimJsonServices.EnterpriseSchema.Length..].TrimStart(':');
            if (rest.Length == 0)
            {
                if (value is JsonObject ext) s.Department = ScimJsonServices.Str(ScimJsonServices.Get(ext, "department"));
                else if (value is null) s.Department = null;
                return;
            }
            p = "enterprise." + rest;
        }
        else if (p.StartsWith(ScimJsonServices.UserSchema + ":", StringComparison.OrdinalIgnoreCase)) p = p[(ScimJsonServices.UserSchema.Length + 1)..];

        switch (Normalize(p))
        {
            case "username": s.UserName = ScimJsonServices.Str(value) ?? throw ScimException.InvalidValue("userName cannot be removed."); break;
            case "displayname": s.DisplayName = ScimJsonServices.Str(value); break;
            case "title": s.Title = ScimJsonServices.Str(value); break;
            case "externalid": s.ExternalId = ScimJsonServices.Str(value); break;
            case "preferredlanguage" or "locale": s.Locale = ScimJsonServices.Str(value); break;
            case "active": s.Active = ScimJsonServices.Bool(value) ?? false; break;
            case "name":
                s.GivenName = ScimJsonServices.Str(ScimJsonServices.Get(value as JsonObject, "givenName"));
                s.FamilyName = ScimJsonServices.Str(ScimJsonServices.Get(value as JsonObject, "familyName"));
                break;
            case "name.givenname": s.GivenName = ScimJsonServices.Str(value); break;
            case "name.familyname": s.FamilyName = ScimJsonServices.Str(value); break;
            case "name.formatted": break; // derived
            case "emails" or "emails.value" or "emails[type eq \"work\"].value" or "emails[primary eq true].value":
                s.Email = value is JsonArray ? ScimJsonServices.Primary(value) : ScimJsonServices.Str(value);
                break;
            case "phonenumbers" or "phonenumbers.value" or "phonenumbers[type eq \"work\"].value" or "phonenumbers[type eq \"mobile\"].value":
                s.Phone = value is JsonArray ? ScimJsonServices.Primary(value) : ScimJsonServices.Str(value);
                break;
            case "enterprise.department": s.Department = ScimJsonServices.Str(value); break;
            case "enterprise.manager" or "enterprise.manager.value" or "enterprise.employeenumber" or "enterprise.costcenter" or "enterprise.organization"
                or "enterprise.division" or "nickname" or "profileurl" or "usertype" or "timezone" or "addresses" or "ims" or "photos" or "x509certificates":
                break; // accepted and ignored: not part of the Nexid identity profile
            default:
                throw ScimException.InvalidPath($"Unsupported attribute path '{path}'.");
        }
    }

    private static string Normalize(string path) => path.Replace("'", "\"").Replace("  ", " ").ToLowerInvariant();
}
