using Nexid.Auth.SharedKernel;
using Nexid.Auth.Contracts;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Clients;

/// <summary>Port implemented by <c>PasswordClient</c>.</summary>
[WireName("IPasswordClient")]
public interface IPasswordClientClientContracts
{
    Task SetPasswordAsync(Guid userId, string password, CancellationToken ct = default, Guid? tenant = null);
    Task SendConfirmationEmailAsync(Guid userId, CancellationToken ct = default, Guid? tenant = null);
    Task SendInvitationAsync(Guid userId, CancellationToken ct = default, Guid? tenant = null);
    Task ValidateAsync(ValidatePasswordRequestContracts request, CancellationToken ct = default);
    Task<bool> HasPasswordAsync(Guid userId, CancellationToken ct = default);
    /// <summary>Verifies a login/password for protocols without a browser (lockout and LDAP delegation included).</summary>
    Task<CredentialCheckResultContracts> CheckCredentialsAsync(CredentialCheckRequestContracts request, CancellationToken ct = default);
}
