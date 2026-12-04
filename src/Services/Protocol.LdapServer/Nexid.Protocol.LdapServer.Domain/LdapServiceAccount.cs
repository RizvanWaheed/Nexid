using System.Text.RegularExpressions;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.LdapServer.Domain;

/// <summary>Bind identity of an LDAP application (cn={name},o={app},dc={tenant},{suffix}). The secret is stored hashed.</summary>
public sealed partial class LdapServiceAccount : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid ApplicationId { get; set; }
    public required string Name { get; set; }
    public required string SecretHash { get; set; }
    public bool Enabled { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }

    public static string ValidateName(string name)
    {
        var n = name.Trim().ToLowerInvariant();
        return NamePattern().IsMatch(n) ? n : throw new DomainValidationExceptionDomain("Service account names are 1–64 lower-case letters, digits, '.', '_' or '-'.");
    }

    [GeneratedRegex("^[a-z0-9][a-z0-9._-]{0,63}$")]
    private static partial Regex NamePattern();
}
