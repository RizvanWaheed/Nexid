namespace Nexid.Auth.Kerberos.Domain;

/// <summary>How a Kerberos principal (name@REALM) is matched to a Nexid user.</summary>
public enum KerberosUserMapping
{
    /// <summary>The full principal (alice@CORP.EXAMPLE.COM, lower-cased) is the user's e-mail / UPN.</summary>
    PrincipalAsEmail,
    /// <summary>The name part (alice) is the Nexid user name — typical when users are synced from AD by sAMAccountName.</summary>
    NameAsUserName,
    /// <summary>name + "@" + configured domain is the user's e-mail (realm and mail domain differ).</summary>
    NameWithEmailDomain,
}
