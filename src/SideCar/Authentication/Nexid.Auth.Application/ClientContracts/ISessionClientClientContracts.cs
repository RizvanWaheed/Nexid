using Nexid.Auth.SharedKernel;
using Nexid.Auth.Contracts;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Clients;

/// <summary>Port implemented by <c>SessionClient</c>.</summary>
[WireName("ISessionClient")]
public interface ISessionClientClientContracts
{
    Task<SessionIntrospectionContracts?> IntrospectAsync(string token, CancellationToken ct = default);
    Task<bool> IsActiveAsync(Guid sessionId, CancellationToken ct = default);
    Task RevokeAsync(Guid sessionId, string reason, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> GetUsersWithMfaAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> GetUsersWithFactorAsync(string method, CancellationToken ct = default);
    Task<int> CountActiveSessionsAsync(CancellationToken ct = default);
}
