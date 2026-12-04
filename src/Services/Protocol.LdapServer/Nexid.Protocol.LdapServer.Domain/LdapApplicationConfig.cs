using System.Text.RegularExpressions;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.LdapServer.Domain;

/// <summary>LDAP settings of an App Registry application (protocol LDAP): its subtree name and released attributes.</summary>
public sealed partial class LdapApplicationConfig : ITenantOwnedDomain
{
    public static readonly IReadOnlyList<string> StandardAttributes =
        ["mail", "givenName", "sn", "displayName", "title", "departmentNumber", "telephoneNumber", "preferredLanguage", "employeeNumber", "memberOf", "nexidRole"];

    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid ApplicationId { get; set; }
    /// <summary>The <c>o=</c> value of the application's subtree (lower-case, unique per tenant).</summary>
    public required string Organization { get; set; }
    /// <summary>User attributes visible to the application in addition to uid, cn, objectClass and entryUUID.</summary>
    public List<string> ReleasedAttributes { get; set; } = [.. StandardAttributes];
    /// <summary>When false, a bound end user can read only their own entry and groups (service accounts always see the subtree).</summary>
    public bool UsersCanSearch { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public void Validate()
    {
        if (!OrgPattern().IsMatch(Organization)) throw new DomainValidationExceptionDomain("The LDAP organisation name must be 1–63 lower-case letters, digits or hyphens.");
        var unknown = ReleasedAttributes.Except(StandardAttributes, StringComparer.OrdinalIgnoreCase).ToList();
        if (unknown.Count > 0) throw new DomainValidationExceptionDomain($"Unknown attributes: {string.Join(", ", unknown)}.");
    }

    [GeneratedRegex("^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?$")]
    private static partial Regex OrgPattern();
}
