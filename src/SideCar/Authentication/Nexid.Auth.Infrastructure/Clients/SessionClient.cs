using Nexid.Auth.Contracts;
using Nexid.Auth.Http;

namespace Nexid.Auth.Clients;

public sealed class SessionClient(HttpClient http) : ServiceClientBaseHttp(http, ServiceNames.Session), ISessionClientClientContracts
{
    public Task<SessionIntrospectionContracts?> IntrospectAsync(string token, CancellationToken ct = default) =>
        PostAsync<SessionIntrospectionContracts>("internal/sessions/introspect", new TokenRequestContracts(token), ct);

    public async Task<bool> IsActiveAsync(Guid sessionId, CancellationToken ct = default) =>
        (await GetAsync<BoolDtoContracts>($"internal/sessions/{sessionId}/active", ct))?.Value == true;

    public Task RevokeAsync(Guid sessionId, string reason, CancellationToken ct = default) =>
        PostAsync($"internal/sessions/{sessionId}/revoke?reason={Uri.EscapeDataString(reason)}", null, ct);

    public async Task<IReadOnlyList<Guid>> GetUsersWithMfaAsync(CancellationToken ct = default) =>
        await GetAsync<List<Guid>>("internal/reports/mfa-users", ct) ?? [];

    /// <summary>Users with a given second factor ("totp" or "webauthn").</summary>
    public async Task<IReadOnlyList<Guid>> GetUsersWithFactorAsync(string method, CancellationToken ct = default) =>
        await GetAsync<List<Guid>>($"internal/reports/factor-users?method={Uri.EscapeDataString(method)}", ct) ?? [];

    public async Task<int> CountActiveSessionsAsync(CancellationToken ct = default) =>
        (await GetAsync<CountDtoContracts>("internal/reports/active-sessions", ct))?.Value ?? 0;
}
