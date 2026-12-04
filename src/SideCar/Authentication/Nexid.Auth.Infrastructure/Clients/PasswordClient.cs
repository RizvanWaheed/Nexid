using Nexid.Auth.Contracts;
using Nexid.Auth.Http;

namespace Nexid.Auth.Clients;

public sealed class PasswordClient(HttpClient http) : ServiceClientBaseHttp(http, ServiceNames.Password), IPasswordClientClientContracts
{
    public Task SetPasswordAsync(Guid userId, string password, CancellationToken ct = default, Guid? tenant = null) =>
        PostAsync($"internal/passwords/{userId}", new SetPasswordRequestContracts(password), ct, tenant);

    public Task SendConfirmationEmailAsync(Guid userId, CancellationToken ct = default, Guid? tenant = null) =>
        PostAsync($"internal/passwords/{userId}/confirmation-email", null, ct, tenant);

    public Task SendInvitationAsync(Guid userId, CancellationToken ct = default, Guid? tenant = null) =>
        PostAsync($"internal/passwords/{userId}/invitation", null, ct, tenant);

    /// <summary>Throws <see cref="SharedKernel.RemoteServiceExceptionDomain"/> (400) with the policy violations.</summary>
    public Task ValidateAsync(ValidatePasswordRequestContracts request, CancellationToken ct = default) =>
        PostAsync("internal/passwords/validate", request, ct);

    public async Task<bool> HasPasswordAsync(Guid userId, CancellationToken ct = default) =>
        (await GetAsync<BoolDtoContracts>($"internal/passwords/{userId}/exists", ct))?.Value == true;

    public async Task<CredentialCheckResultContracts> CheckCredentialsAsync(CredentialCheckRequestContracts request, CancellationToken ct = default) =>
        await PostAsync<CredentialCheckResultContracts>("internal/credentials/check", request, ct) ?? new CredentialCheckResultContracts("invalid", null, []);
}
