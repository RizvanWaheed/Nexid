using Nexid.Auth.Contracts;
using Nexid.Protocol.Scim.Domain;

namespace Nexid.Protocol.Scim.Application.Services;

/// <summary>Maps SCIM attribute paths and operators onto the Directory's provisioning query.</summary>
public static class ScimQueryTranslatorServices
{
    public const int DefaultCount = 100;

    public static ProvisioningQueryContracts Users(string? filter, int? startIndex, int? count) => Build(filter, startIndex, count, path => path.ToLowerInvariant() switch
    {
        "id" => ProvisioningFieldContracts.Id,
        "username" => ProvisioningFieldContracts.UserName,
        "externalid" => ProvisioningFieldContracts.ExternalId,
        "emails" or "emails.value" or "emails[type eq \"work\"].value" or "emails[primary eq true].value" => ProvisioningFieldContracts.Email,
        "displayname" => ProvisioningFieldContracts.DisplayName,
        "name.givenname" => ProvisioningFieldContracts.GivenName,
        "name.familyname" => ProvisioningFieldContracts.FamilyName,
        "active" => ProvisioningFieldContracts.Active,
        _ => throw ScimException.InvalidFilter($"Filtering on '{path}' is not supported."),
    });

    public static ProvisioningQueryContracts Groups(string? filter, int? startIndex, int? count) => Build(filter, startIndex, count, path => path.ToLowerInvariant() switch
    {
        "id" => ProvisioningFieldContracts.Id,
        "displayname" => ProvisioningFieldContracts.DisplayName,
        "externalid" => ProvisioningFieldContracts.ExternalId,
        _ => throw ScimException.InvalidFilter($"Filtering groups on '{path}' is not supported."),
    });

    private static ProvisioningQueryContracts Build(string? filter, int? startIndex, int? count, Func<string, ProvisioningFieldContracts> field)
    {
        var conditions = ScimFilterParser.Parse(filter).Select(c => new ProvisioningConditionContracts(field(c.AttributePath.Replace("'", "\"")), c.Operator switch
        {
            "eq" => ProvisioningOperatorContracts.Eq,
            "ne" => ProvisioningOperatorContracts.Ne,
            "co" => ProvisioningOperatorContracts.Co,
            "sw" => ProvisioningOperatorContracts.Sw,
            "ew" => ProvisioningOperatorContracts.Ew,
            "pr" => ProvisioningOperatorContracts.Pr,
            _ => throw ScimException.InvalidFilter($"Operator '{c.Operator}' is not supported on this attribute."),
        }, c.Value)).ToList();
        return new ProvisioningQueryContracts(conditions, Math.Max(startIndex ?? 1, 1), Math.Clamp(count ?? DefaultCount, 0, 500));
    }
}
