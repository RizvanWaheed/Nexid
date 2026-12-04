using System.Text.RegularExpressions;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Kerberos.Domain;

/// <summary>A Kerberos realm trusted for Integrated Windows Authentication; a realm belongs to exactly one tenant.</summary>
public sealed partial class KerberosRealm : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public required string Realm { get; set; }
    public KerberosUserMapping UserMapping { get; set; } = KerberosUserMapping.PrincipalAsEmail;
    public string? EmailDomain { get; set; }
    public bool Enabled { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    /// <summary>The login (user name or e-mail) to look up for <paramref name="principal"/>.</summary>
    public string LoginFor(KerberosPrincipal principal) => UserMapping switch
    {
        KerberosUserMapping.NameAsUserName => principal.Name,
        KerberosUserMapping.NameWithEmailDomain => $"{principal.Name}@{EmailDomain}",
        _ => $"{principal.Name}@{principal.Realm}".ToLowerInvariant(),
    };

    public void Validate()
    {
        Realm = Realm.Trim().ToUpperInvariant();
        if (!RealmPattern().IsMatch(Realm)) throw new DomainValidationExceptionDomain("Enter the realm in upper case, e.g. CORP.EXAMPLE.COM.");
        if (UserMapping == KerberosUserMapping.NameWithEmailDomain && string.IsNullOrWhiteSpace(EmailDomain))
            throw new DomainValidationExceptionDomain("An e-mail domain is required for this mapping.");
        EmailDomain = string.IsNullOrWhiteSpace(EmailDomain) ? null : EmailDomain.Trim().TrimStart('@').ToLowerInvariant();
    }

    [GeneratedRegex(@"^[A-Z0-9]([A-Z0-9-]*[A-Z0-9])?(\.[A-Z0-9]([A-Z0-9-]*[A-Z0-9])?)*$")]
    private static partial Regex RealmPattern();
}
