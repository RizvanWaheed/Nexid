using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Radius.Application.Abstractions;
using Nexid.Protocol.Radius.Application.Contracts;
using Nexid.Protocol.Radius.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Radius.Application.Services;

/// <summary>NAS clients of a RADIUS application (App Registry protocol RADIUS).</summary>
public sealed class RadiusClientAdminService(IRadiusDbContextAbstractions db, ISecretProtectorSecurity protector, IAppRegistryClientClientContracts apps, ITenantContextTenancy tenantContext,
    RadiusClientRegistryServices registry, RadiusServerSettingsContracts settings, IAuditPublisherAuditing audit, TimeProvider time)
{
    public async Task<RadiusServerInfoContracts> GetAsync(Guid applicationId, CancellationToken ct)
    {
        await RequireRadiusAppAsync(applicationId, ct);
        var clients = await db.Clients.AsNoTracking().Where(c => c.ApplicationId == applicationId).OrderBy(c => c.Name).ToListAsync(ct);
        return new RadiusServerInfoContracts(settings.PublicHost, settings.PublicPort, ["PAP", "PAP + TOTP (Access-Challenge or appended code)"], clients.Select(View).ToList());
    }

    public async Task<RadiusClientSavedContracts> CreateAsync(Guid applicationId, RadiusClientInputContracts input, CancellationToken ct)
    {
        await RequireRadiusAppAsync(applicationId, ct);
        var generated = input.SharedSecret is null ? SecretGeneratorSecurity.Generate(32) : null;
        var secret = input.SharedSecret ?? generated!;
        var client = new RadiusClient
        {
            TenantId = tenantContext.Require().Id, ApplicationId = applicationId, Name = input.Name.Trim(), Address = input.Address, ProtectedSecret = "",
            CreatedAt = time.GetUtcNow(),
        };
        await ApplyAsync(client, input, secret, ct);
        db.Clients.Add(client);
        await apps.SetProtocolKeyAsync(applicationId, new SetProtocolKeyRequestContracts(AppProtocolDomain.Radius, $"radius-{applicationId:N}"), ct);
        audit.Enqueue(new AuditEntryAuditing("admin.radius_client.created")
        {
            TargetType = "application", TargetId = applicationId.ToString(), Data = new { client.Name, client.Address, mfa = client.MfaMode.ToString() },
        });
        await db.SaveChangesAsync(ct);
        registry.Invalidate();
        return new RadiusClientSavedContracts(View(client), generated);
    }

    public async Task<RadiusClientSavedContracts> UpdateAsync(Guid applicationId, Guid clientId, RadiusClientInputContracts input, CancellationToken ct)
    {
        var client = await LoadAsync(applicationId, clientId, ct);
        await ApplyAsync(client, input, input.SharedSecret, ct);
        audit.Enqueue(new AuditEntryAuditing("admin.radius_client.updated")
        {
            TargetType = "application", TargetId = applicationId.ToString(),
            Data = new { client.Name, client.Address, client.Enabled, secretChanged = input.SharedSecret is not null, client.RequireMessageAuthenticator },
        });
        await db.SaveChangesAsync(ct);
        registry.Invalidate();
        return new RadiusClientSavedContracts(View(client), null);
    }

    public async Task<RadiusClientSavedContracts> RotateSecretAsync(Guid applicationId, Guid clientId, CancellationToken ct)
    {
        var client = await LoadAsync(applicationId, clientId, ct);
        var secret = SecretGeneratorSecurity.Generate(32);
        client.ProtectedSecret = protector.Protect(secret)!;
        audit.Enqueue(new AuditEntryAuditing("admin.radius_client.secret_rotated") { TargetType = "application", TargetId = applicationId.ToString(), Data = new { client.Name } });
        await db.SaveChangesAsync(ct);
        registry.Invalidate();
        return new RadiusClientSavedContracts(View(client), secret);
    }

    public async Task DeleteAsync(Guid applicationId, Guid clientId, CancellationToken ct)
    {
        var client = await LoadAsync(applicationId, clientId, ct);
        db.Clients.Remove(client);
        audit.Enqueue(new AuditEntryAuditing("admin.radius_client.deleted") { TargetType = "application", TargetId = applicationId.ToString(), Data = new { client.Name } });
        await db.SaveChangesAsync(ct);
        registry.Invalidate();
    }

    public async Task DeleteForApplicationAsync(Guid applicationId, CancellationToken ct)
    {
        db.Clients.RemoveRange(await db.Clients.IgnoreQueryFilters().Where(c => c.ApplicationId == applicationId).ToListAsync(ct));
        await db.SaveChangesAsync(ct);
        registry.Invalidate();
    }

    private async Task ApplyAsync(RadiusClient client, RadiusClientInputContracts input, string? newSecret, CancellationToken ct)
    {
        client.Name = input.Name.Trim();
        client.Address = input.Address;
        client.RequireMessageAuthenticator = input.RequireMessageAuthenticator;
        client.MfaMode = input.MfaMode;
        client.SendRolesAsFilterId = input.SendRolesAsFilterId;
        client.Enabled = input.Enabled;
        client.Validate(newSecret);
        if (newSecret is not null) client.ProtectedSecret = protector.Protect(newSecret)!;
        // A source address identifies exactly one NAS across all tenants.
        if (await db.Clients.IgnoreQueryFilters().AnyAsync(c => c.Id != client.Id && c.Address == client.Address, ct))
            throw new ConflictExceptionDomain($"The address {client.Address} is already registered for another RADIUS client.");
        if (await db.Clients.AnyAsync(c => c.Id != client.Id && c.ApplicationId == client.ApplicationId && c.Name == client.Name, ct))
            throw new ConflictExceptionDomain($"A client named '{client.Name}' already exists.");
    }

    private async Task RequireRadiusAppAsync(Guid applicationId, CancellationToken ct)
    {
        var app = await apps.GetAsync(applicationId, ct) ?? throw new NotFoundExceptionDomain("Application");
        if (app.Protocol != AppProtocolDomain.Radius) throw new ConflictExceptionDomain($"This application uses {app.Protocol}.");
    }

    private async Task<RadiusClient> LoadAsync(Guid applicationId, Guid clientId, CancellationToken ct) =>
        await db.Clients.FirstOrDefaultAsync(c => c.Id == clientId && c.ApplicationId == applicationId, ct) ?? throw new NotFoundExceptionDomain("RADIUS client");

    private static RadiusClientViewContracts View(RadiusClient c) =>
        new(c.Id, c.Name, c.Address, c.RequireMessageAuthenticator, c.MfaMode, c.SendRolesAsFilterId, c.Enabled, c.CreatedAt);
}
