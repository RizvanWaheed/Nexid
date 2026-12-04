using Nexid.Auth.Ldap.Application.Contracts;
using Nexid.Auth.Ldap.Domain;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Ldap.Application.Features.Admin;

public static class AdminLdapSupportAdmin
{
    public static void Validate(LdapConnectorInputContracts input)
    {
        if (string.IsNullOrWhiteSpace(input.Name) || string.IsNullOrWhiteSpace(input.Host) || string.IsNullOrWhiteSpace(input.BindDn) || string.IsNullOrWhiteSpace(input.BaseDn))
            throw new DomainValidationExceptionDomain("Name, host, bind DN and base DN are required.");
        if (input.Port is < 1 or > 65535) throw new DomainValidationExceptionDomain("Invalid port.");
        if (!input.UseSsl) throw new DomainValidationExceptionDomain("LDAPS (TLS) is required: plain LDAP would expose user passwords on the network.");
        if (!input.UserFilter.StartsWith('(') || !input.UserFilter.EndsWith(')')) throw new DomainValidationExceptionDomain("The user filter must be a valid LDAP filter.");
        if (input.SyncIntervalMinutes is < 0 or > 10080) throw new DomainValidationExceptionDomain("Sync interval must be 0 (manual) – 10080 minutes.");
    }

    public static void Apply(LdapConnector c, LdapConnectorInputContracts input, ISecretProtectorSecurity secrets)
    {
        if (input.BindPassword is { Length: > 0 }) c.BindPasswordProtected = secrets.Protect(input.BindPassword);
        c.Port = input.Port;
        c.UseSsl = input.UseSsl;
        c.IsActiveDirectory = input.IsActiveDirectory;
        c.UserFilter = input.UserFilter.Trim();
        c.LoginAttribute = input.LoginAttribute.Trim();
        c.AttributeMap = input.AttributeMap;
        c.JitProvisioning = input.JitProvisioning;
        c.SyncGroups = input.SyncGroups;
        c.DeprovisionMissing = input.DeprovisionMissing;
        c.SyncIntervalMinutes = input.SyncIntervalMinutes;
        c.Enabled = input.Enabled;
    }
}
