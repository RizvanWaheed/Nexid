using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;
namespace Nexid.Auth.Clients;

/// <summary>Second-factor checks for non-browser protocols (RADIUS challenge, LDAP bind with appended code).</summary>
[WireName("ITotpClient")]
public interface ITotpClientClientContracts
{
    Task<bool> IsEnabledAsync(Guid userId, CancellationToken ct = default);
    Task<bool> VerifyAsync(Guid userId, string code, CancellationToken ct = default);
}
