using Nexid.Auth.Contracts;
using Nexid.Auth.Http;

namespace Nexid.Auth.Clients;

public sealed class TotpClient(HttpClient http) : ServiceClientBaseHttp(http, ServiceNames.Totp), ITotpClientClientContracts
{
    public async Task<bool> IsEnabledAsync(Guid userId, CancellationToken ct = default) =>
        (await GetAsync<BoolDtoContracts>($"internal/totp/{userId}/enabled", ct))?.Value == true;

    public async Task<bool> VerifyAsync(Guid userId, string code, CancellationToken ct = default) =>
        (await PostAsync<BoolDtoContracts>($"internal/totp/{userId}/verify", new TotpCheckRequestContracts(code), ct))?.Value == true;
}
