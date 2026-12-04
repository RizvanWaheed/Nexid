using System.Net;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Security;
using Nexid.Protocol.Radius.Application.Abstractions;
using Nexid.Protocol.Radius.Application.Contracts;

namespace Nexid.Protocol.Radius.Application.Services;

/// <summary>
/// NAS clients of all tenants, matched by source address (most specific range wins). Refreshed periodically and on change;
/// UDP packets from unknown sources are dropped silently, as RFC 2865 requires.
/// </summary>
public sealed class RadiusClientRegistryServices(IServiceScopeFactory scopes, TimeProvider time)
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(30);
    private volatile IReadOnlyList<RadiusClientInfoContracts> _clients = [];
    private DateTimeOffset _loadedAt = DateTimeOffset.MinValue;
    private readonly SemaphoreSlim _lock = new(1, 1);

    public async Task<RadiusClientInfoContracts?> FindAsync(IPAddress source, CancellationToken ct)
    {
        if (time.GetUtcNow() - _loadedAt > RefreshInterval) await ReloadAsync(ct);
        var address = source.IsIPv4MappedToIPv6 ? source.MapToIPv4() : source;
        return _clients.Where(c => c.Network.BaseAddress.AddressFamily == address.AddressFamily && c.Network.Contains(address))
            .OrderByDescending(c => c.Network.PrefixLength).FirstOrDefault();
    }

    public void Invalidate() => _loadedAt = DateTimeOffset.MinValue;

    private async Task ReloadAsync(CancellationToken ct)
    {
        await _lock.WaitAsync(ct);
        try
        {
            if (time.GetUtcNow() - _loadedAt <= RefreshInterval) return;
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IRadiusDbContextAbstractions>();
            var protector = scope.ServiceProvider.GetRequiredService<ISecretProtectorSecurity>();
            var rows = await db.Clients.IgnoreQueryFilters().AsNoTracking().Where(c => c.Enabled).ToListAsync(ct);
            _clients = rows.Select(c => new RadiusClientInfoContracts(c.Id, c.TenantId, c.ApplicationId, c.Name, c.Network,
                Encoding.UTF8.GetBytes(protector.Unprotect(c.ProtectedSecret) ?? ""), c.RequireMessageAuthenticator, c.MfaMode, c.SendRolesAsFilterId)).ToList();
            _loadedAt = time.GetUtcNow();
        }
        finally
        {
            _lock.Release();
        }
    }
}
