using Nexid.Auth.Security;
using System.Text;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Persistence;
using Novell.Directory.Ldap;
using Nexid.Auth.Ldap.Application.Abstractions;
using Nexid.Auth.Ldap.Application.Services;
using Nexid.Auth.Ldap.Domain;

namespace Nexid.Auth.Ldap.Infrastructure.Services;

/// <summary>Managed LDAP v3 client (LDAPS by default) for Active Directory, OpenLDAP, FreeIPA, 389-DS.</summary>
public sealed class LdapDirectoryClientServices(ISecretProtectorSecurity secrets, ILogger<LdapDirectoryClientServices> logger) : ILdapDirectoryClientAbstractions
{
    private const int AdAccountDisabled = 0x2;

    /// <summary>Bind with the service account; used by "Test connection" in the portal.</summary>
    public async Task<(bool Ok, string Message, int SampleCount)> TestAsync(LdapConnector connector, CancellationToken ct = default)
    {
        try
        {
            using var conn = await ConnectServiceAsync(connector);
            var sample = await SearchUsersAsync(conn, connector, connector.UserFilter, 5, ct);
            return (true, $"Connected to {connector.Host}:{connector.Port} and read {sample.Count} sample user(s).", sample.Count);
        }
        catch (LdapException ex)
        {
            return (false, $"LDAP error {ex.ResultCode}: {ex.LdapErrorMessage ?? ex.Message}", 0);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (false, ex.Message, 0);
        }
    }

    /// <summary>Locate the user with the service account, then verify the password with a user bind.</summary>
    public async Task<LdapUserRecordServices?> AuthenticateAsync(LdapConnector connector, string login, string password, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(password)) return null; // an empty password would be an anonymous bind

        LdapUserRecordServices? record;
        using (var service = await ConnectServiceAsync(connector))
        {
            var filter = $"(&{connector.UserFilter}({connector.LoginAttribute}={EscapeFilter(login)}))";
            var matches = await SearchUsersAsync(service, connector, filter, 2, ct);
            if (matches.Count != 1) return null;
            record = matches[0];
        }
        if (record.Disabled) return null;

        try
        {
            using var userConn = CreateConnection(connector);
            await userConn.ConnectAsync(connector.Host, connector.Port);
            await userConn.BindAsync(record.Dn, password);
            return userConn.Bound ? record : null;
        }
        catch (LdapException ex) when (ex.ResultCode == LdapException.InvalidCredentials)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<LdapUserRecordServices>> ReadAllUsersAsync(LdapConnector connector, CancellationToken ct = default)
    {
        using var conn = await ConnectServiceAsync(connector);
        return await SearchUsersAsync(conn, connector, connector.UserFilter, 0, ct);
    }

    private async Task<LdapConnection> ConnectServiceAsync(LdapConnector connector)
    {
        var conn = CreateConnection(connector);
        try
        {
            await conn.ConnectAsync(connector.Host, connector.Port);
            await conn.BindAsync(connector.BindDn, secrets.Unprotect(connector.BindPasswordProtected) ?? string.Empty);
            return conn;
        }
        catch
        {
            conn.Dispose();
            throw;
        }
    }

    private static LdapConnection CreateConnection(LdapConnector connector)
    {
        var options = new LdapConnectionOptions();
        if (connector.UseSsl) options = options.UseSsl();
        return new LdapConnection(options) { ConnectionTimeout = 10_000 };
    }

    private async Task<List<LdapUserRecordServices>> SearchUsersAsync(LdapConnection conn, LdapConnector connector, string filter, int maxResults, CancellationToken ct)
    {
        var map = connector.AttributeMap;
        var attributes = new[]
        {
            map.UniqueId, map.Username, map.Email, map.DisplayName, map.GivenName, map.FamilyName,
            map.Department, map.JobTitle, map.MemberOf, "userAccountControl",
        }.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

        var constraints = new LdapSearchConstraints { MaxResults = maxResults, TimeLimit = 30_000, ReferralFollowing = false };
        var results = await conn.SearchAsync(connector.BaseDn, LdapConnection.ScopeSub, filter, attributes, false, constraints);
        var records = new List<LdapUserRecordServices>();

        while (await results.HasMoreAsync())
        {
            ct.ThrowIfCancellationRequested();
            LdapEntry entry;
            try
            {
                entry = await results.NextAsync();
            }
            catch (LdapReferralException)
            {
                continue;
            }
            catch (LdapException ex) when (ex.ResultCode == LdapException.SizeLimitExceeded)
            {
                logger.LogWarning("LDAP size limit reached for connector {Connector}; narrow the user filter or raise the server limit", connector.Name);
                break;
            }

            var set = entry.GetAttributeSet();
            string? Get(string name) => set.TryGetValue(name, out var a) ? a.StringValue : null;

            var uniqueId = ReadUniqueId(set, map.UniqueId) ?? entry.Dn;
            var username = Get(map.Username);
            if (string.IsNullOrWhiteSpace(username)) continue;

            var memberOf = set.TryGetValue(map.MemberOf, out var mo) ? mo.StringValueArray.ToList() : [];
            var disabled = connector.IsActiveDirectory
                && int.TryParse(Get("userAccountControl"), out var uac)
                && (uac & AdAccountDisabled) != 0;

            records.Add(new LdapUserRecordServices(entry.Dn, uniqueId, username, Get(map.Email), Get(map.DisplayName), Get(map.GivenName),
                Get(map.FamilyName), Get(map.Department), Get(map.JobTitle), memberOf, disabled));
        }

        return records;
    }

    private static string? ReadUniqueId(LdapAttributeSet set, string attribute)
    {
        if (!set.TryGetValue(attribute, out var attr)) return null;
        // AD objectGUID / OpenLDAP entryUUID (binary vs string)
        if (attribute.Equals("objectGUID", StringComparison.OrdinalIgnoreCase))
        {
            var bytes = attr.ByteValue;
            return bytes is { Length: 16 } ? new Guid(bytes).ToString() : attr.StringValue;
        }
        return attr.StringValue;
    }

    /// <summary>RFC 4515 filter value escaping (prevents LDAP injection through the login name).</summary>
    public static string EscapeFilter(string value)
    {
        var sb = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            switch (c)
            {
                case '\\': sb.Append(@"\5c"); break;
                case '*': sb.Append(@"\2a"); break;
                case '(': sb.Append(@"\28"); break;
                case ')': sb.Append(@"\29"); break;
                case '\0': sb.Append(@"\00"); break;
                default: sb.Append(c); break;
            }
        }
        return sb.ToString();
    }

}
