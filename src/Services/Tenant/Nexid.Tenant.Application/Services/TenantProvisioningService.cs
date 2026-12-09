using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using TenantEntity = Nexid.Tenant.Domain.Tenant;
using Nexid.Tenant.Application.Abstractions;
using Microsoft.Extensions.Logging;
using Nexid.Common.SharedKernel;

namespace Nexid.Tenant.Application.Services;

/// <summary>
/// Provisioning saga: tenant (here) → first administrator (Directory) → password (Password) → Reference App (Identity) → e-mail.
/// Inputs are validated up front; a failure after the tenant row exists compensates by deleting it, which frees the slug
/// and makes anything created downstream unreachable (no tenant resolves to it).
/// </summary>
public sealed class TenantProvisioningService(
    ITenantDbContextAbstractions db,
    LicenseService license,
    LocalTenantDirectoryServices tenants,
    IDirectoryClientClientContracts directory,
    IPasswordClientClientContracts passwords,
    IAppRegistryClientClientContracts apps,
    IEventPublisherMessaging events,
    IAuditPublisherAuditing audit,
    ILogger<TenantProvisioningService> logger,
    Microsoft.Extensions.Options.IOptions<Nexid.Auth.NexidOptions> nexidOptions)
{
    public async Task<ProvisioningResultServices> ProvisionAsync(ProvisioningRequestServices request, string actorType, CancellationToken ct = default)
    {
        var slug = SlugRulesServices.Normalize(request.Slug);
        if (SlugRulesServices.Validate(slug) is { } error) throw new DomainValidationExceptionDomain(error);
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Trim().Length > 256) throw new DomainValidationExceptionDomain("Organisation name is required (max 256).");
        var email = request.AdminEmail?.Trim() ?? string.Empty;
        if (email.IndexOf('@') <= 0 || email.Length > 256) throw new DomainValidationExceptionDomain("Enter a valid administrator e-mail.");
        if (await db.Tenants.AnyAsync(t => t.Slug == slug, ct)) throw new ConflictExceptionDomain("That organisation id is already taken.");

        var plan = request.Plan;
        if (request.ParentTenantId is Guid parentId)
        {
            await license.EnsureCanCreateChildTenantAsync(parentId, ct);
            plan = (await db.Tenants.AsNoTracking().FirstAsync(t => t.Id == parentId, ct)).Plan; // children inherit the root commercial plan
        }

        var tenant = new TenantEntity
        {
            Slug = slug, Name = request.Name.Trim(), Plan = plan, ParentTenantId = request.ParentTenantId,
            Branding = new TenantBrandingDomain { DisplayName = request.Name.Trim() },
            // Data residency: an organisation belongs to the region of the installation that creates it.
            DataResidency = new DataResidencyPolicyDomain { Region = nexidOptions.Value.Residency.Enabled ? nexidOptions.Value.Residency.Region : null },
        };
        if (request.AdminPassword is { Length: > 0 } pwd)
            await passwords.ValidateAsync(new ValidatePasswordRequestContracts(pwd, email, email, tenant.PasswordPolicy), ct);

        db.Tenants.Add(tenant);
        events.Enqueue(new TenantChangedEvents(tenant.Id) { TenantId = tenant.Id });
        await db.SaveChangesAsync(ct);

        try
        {
            var admin = await directory.CreateUserAsync(new CreateUserRequestContracts(email, DisplayName: request.AdminDisplayName,
                EmailConfirmed: request.AdminEmailConfirmed, AdminRole: AdminRoleDomain.TenantAdmin, TermsAccepted: true), ct, tenant.Id);
            if (request.AdminPassword is { Length: > 0 }) await passwords.SetPasswordAsync(admin.Id, request.AdminPassword, ct, tenant.Id);
            var reference = await apps.CreateReferenceAppAsync(new CreateReferenceAppRequestContracts(tenant.Id, tenant.Slug), ct);

            await audit.RecordAsync(new AuditEntryAuditing("tenant.created")
            {
                TenantId = tenant.Id, ActorType = actorType, TargetType = "tenant", TargetId = tenant.Id.ToString(),
                Data = new { tenant.Slug, plan = plan.ToString(), parent = request.ParentTenantId, admin = admin.Id },
            }, ct);

            try
            {
                if (!admin.EmailConfirmed) await passwords.SendConfirmationEmailAsync(admin.Id, ct, tenant.Id);
                else if (request.AdminPassword is not { Length: > 0 }) await passwords.SendInvitationAsync(admin.Id, ct, tenant.Id);
            }
            catch (RemoteServiceExceptionDomain ex)
            {
                // The tenant is usable; the administrator can request a new link from the login page.
                logger.LogWarning(ex, "Provisioned tenant {Slug} but the administrator e-mail could not be sent", tenant.Slug);
            }
            return new ProvisioningResultServices(tenant, admin, reference);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Provisioning of tenant {Slug} failed; compensating", tenant.Slug);
            db.ChangeTracker.Clear();
            await db.Tenants.Where(t => t.Id == tenant.Id).ExecuteDeleteAsync(CancellationToken.None);
            events.Enqueue(new TenantChangedEvents(tenant.Id) { TenantId = tenant.Id });
            await db.SaveChangesAsync(CancellationToken.None);
            tenants.Invalidate(tenant.Id, tenant.Slug);
            throw;
        }
    }
}
