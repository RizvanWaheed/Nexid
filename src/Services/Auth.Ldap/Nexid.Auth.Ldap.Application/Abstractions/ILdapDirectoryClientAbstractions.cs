using Microsoft.Extensions.Logging;
using Nexid.Auth.Security;
using System.Text;
using Nexid.Auth.Ldap.Application.Services;
using Nexid.Auth.Ldap.Domain;

namespace Nexid.Auth.Ldap.Application.Abstractions;

/// <summary>Port implemented by <c>LdapDirectoryClientServices</c>.</summary>
public interface ILdapDirectoryClientAbstractions
{
    Task<(bool Ok, string Message, int SampleCount)> TestAsync(LdapConnector connector, CancellationToken ct = default);
    Task<LdapUserRecordServices?> AuthenticateAsync(LdapConnector connector, string login, string password, CancellationToken ct = default);
    Task<IReadOnlyList<LdapUserRecordServices>> ReadAllUsersAsync(LdapConnector connector, CancellationToken ct = default);
}
