using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using System.Net;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Clients;

/// <summary>Port implemented by <c>LdapClient</c>.</summary>
[WireName("ILdapClient")]
public interface ILdapClientClientContracts
{
    Task<string?> AuthenticateAsync(string login, string password, CancellationToken ct = default);
    Task<bool> IsEnabledAsync(CancellationToken ct = default);
}
