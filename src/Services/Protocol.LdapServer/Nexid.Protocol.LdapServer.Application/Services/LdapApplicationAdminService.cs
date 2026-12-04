using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.LdapServer.Application.Abstractions;
using Nexid.Protocol.LdapServer.Application.Contracts;
using Nexid.Protocol.LdapServer.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.LdapServer.Application.Services;

/// <summary>LDAP settings and service accounts of App Registry applications whose protocol is LDAP.</summary>
public sealed class LdapApplicationAdminService(ILdapServerDbContextAbstractions db, ISecretHasherAbstractions hasher, IAppRegistryClientClientContracts apps, ITenantContextTenancy tenantContext, LdapDit dit,
    LdapServerSettingsContracts settings, IAuditPublisherAuditing audit, TimeProvider time)
{
    public async Task<LdapApplicationViewContracts?> GetAsync(Guid applicationId, CancellationToken ct)
    {
        var config = await db.Applications.AsNoTracking().FirstOrDefaultAsync(a => a.ApplicationId == applicationId, ct);
        return config is null ? null : await ViewAsync(config, ct);
    }

    public async Task<LdapApplicationViewContracts> SaveAsync(Guid applicationId, LdapApplicationInputContracts input, CancellationToken ct)
    {
        var app = await apps.GetAsync(applicationId, ct) ?? throw new NotFoundExceptionDomain("Application");
        if (app.Protocol != AppProtocolDomain.Ldap) throw new ConflictExceptionDomain($"This application uses {app.Protocol}.");
        var config = await db.Applications.FirstOrDefaultAsync(a => a.ApplicationId == applicationId, ct);
        var created = config is null;
        config ??= db.Applications.Add(new LdapApplicationConfig { TenantId = tenantContext.Require().Id, ApplicationId = applicationId, Organization = "" }).Entity;
        config.Organization = input.Organization.Trim().ToLowerInvariant();
        config.ReleasedAttributes = input.ReleasedAttributes.Select(a => LdapApplicationConfig.StandardAttributes
            .FirstOrDefault(s => string.Equals(s, a, StringComparison.OrdinalIgnoreCase)) ?? a).Distinct().ToList();
        config.UsersCanSearch = input.UsersCanSearch;
        config.Validate();
        if (await db.Applications.AnyAsync(a => a.Id != config.Id && a.Organization == config.Organization, ct))
            throw new ConflictExceptionDomain($"The LDAP organisation '{config.Organization}' is already used by another application.");

        await apps.SetProtocolKeyAsync(applicationId, new SetProtocolKeyRequestContracts(AppProtocolDomain.Ldap, config.Organization), ct);
        audit.Enqueue(new AuditEntryAuditing(created ? "admin.app.ldap_registered" : "admin.app.ldap_updated")
        {
            TargetType = "application", TargetId = applicationId.ToString(), Data = new { config.Organization, config.ReleasedAttributes, config.UsersCanSearch },
        });
        await db.SaveChangesAsync(ct);
        return await ViewAsync(config, ct);
    }

    public async Task<ServiceAccountCreatedContracts> CreateServiceAccountAsync(Guid applicationId, ServiceAccountInputContracts input, CancellationToken ct)
    {
        var config = await LoadAsync(applicationId, ct);
        var name = LdapServiceAccount.ValidateName(input.Name);
        if (await db.ServiceAccounts.AnyAsync(a => a.ApplicationId == applicationId && a.Name == name, ct))
            throw new ConflictExceptionDomain($"A service account named '{name}' already exists.");
        var secret = SecretGeneratorSecurity.Generate(32);
        var account = new LdapServiceAccount
        {
            TenantId = config.TenantId, ApplicationId = applicationId, Name = name, SecretHash = hasher.Hash(secret), CreatedAt = time.GetUtcNow(),
        };
        db.ServiceAccounts.Add(account);
        audit.Enqueue(new AuditEntryAuditing("admin.ldap.service_account_created") { TargetType = "application", TargetId = applicationId.ToString(), Data = new { name } });
        await db.SaveChangesAsync(ct);
        return new ServiceAccountCreatedContracts(View(config, account), secret);
    }

    public async Task<ServiceAccountCreatedContracts> RotateSecretAsync(Guid applicationId, Guid accountId, CancellationToken ct)
    {
        var config = await LoadAsync(applicationId, ct);
        var account = await db.ServiceAccounts.FirstOrDefaultAsync(a => a.Id == accountId && a.ApplicationId == applicationId, ct)
                      ?? throw new NotFoundExceptionDomain("Service account");
        var secret = SecretGeneratorSecurity.Generate(32);
        account.SecretHash = hasher.Hash(secret);
        audit.Enqueue(new AuditEntryAuditing("admin.ldap.service_account_rotated") { TargetType = "application", TargetId = applicationId.ToString(), Data = new { account.Name } });
        await db.SaveChangesAsync(ct);
        return new ServiceAccountCreatedContracts(View(config, account), secret);
    }

    public async Task DeleteServiceAccountAsync(Guid applicationId, Guid accountId, CancellationToken ct)
    {
        var account = await db.ServiceAccounts.FirstOrDefaultAsync(a => a.Id == accountId && a.ApplicationId == applicationId, ct)
                      ?? throw new NotFoundExceptionDomain("Service account");
        db.ServiceAccounts.Remove(account);
        audit.Enqueue(new AuditEntryAuditing("admin.ldap.service_account_deleted") { TargetType = "application", TargetId = applicationId.ToString(), Data = new { account.Name } });
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteForApplicationAsync(Guid applicationId, CancellationToken ct)
    {
        db.ServiceAccounts.RemoveRange(await db.ServiceAccounts.IgnoreQueryFilters().Where(a => a.ApplicationId == applicationId).ToListAsync(ct));
        db.Applications.RemoveRange(await db.Applications.IgnoreQueryFilters().Where(a => a.ApplicationId == applicationId).ToListAsync(ct));
        await db.SaveChangesAsync(ct);
    }

    private async Task<LdapApplicationConfig> LoadAsync(Guid applicationId, CancellationToken ct) =>
        await db.Applications.AsNoTracking().FirstOrDefaultAsync(a => a.ApplicationId == applicationId, ct)
        ?? throw new NotFoundExceptionDomain("LDAP settings (save them before creating service accounts)");

    private async Task<LdapApplicationViewContracts> ViewAsync(LdapApplicationConfig config, CancellationToken ct)
    {
        var accounts = await db.ServiceAccounts.AsNoTracking().Where(a => a.ApplicationId == config.ApplicationId).OrderBy(a => a.Name).ToListAsync(ct);
        var tenant = tenantContext.Require().Slug;
        var connection = new LdapConnectionInfoContracts(settings.PublicHost, settings.PlainPort, settings.TlsPort, settings.TlsAvailable && settings.PlainPort is not null,
            settings.RequireSecureBind, dit.Application(tenant, config.Organization).ToString(), dit.Users(tenant, config.Organization).ToString(),
            dit.Groups(tenant, config.Organization).ToString(), dit.User(tenant, config.Organization, "{username}").ToString(),
            "(&(objectClass=inetOrgPerson)(uid={username}))", "(&(objectClass=groupOfNames)(member={dn}))",
            "If the application requires MFA, users append their 6-digit authenticator code to the password.");
        return new LdapApplicationViewContracts(config.ApplicationId, new LdapApplicationInputContracts(config.Organization, config.ReleasedAttributes, config.UsersCanSearch),
            accounts.Select(a => View(config, a)).ToList(), connection, LdapApplicationConfig.StandardAttributes);
    }

    private ServiceAccountViewContracts View(LdapApplicationConfig config, LdapServiceAccount a) =>
        new(a.Id, a.Name, dit.ServiceAccount(tenantContext.Require().Slug, config.Organization, a.Name).ToString(), a.Enabled, a.CreatedAt, a.LastUsedAt);
}
