using Microsoft.EntityFrameworkCore;
using Nexid.AppRegistry.Application.Abstractions;
using Nexid.AppRegistry.Application.Contracts;
using Nexid.AppRegistry.Domain;
using Nexid.Auth;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Microsoft.Extensions.Options;
using Nexid.Common.SharedKernel;

namespace Nexid.AppRegistry.Application.Services;

/// <summary>Application lifecycle; publishes ApplicationChanged/ApplicationDeleted for the Directory and the protocol services.</summary>
public sealed class ApplicationCatalogServices(IAppRegistryDbContextAbstractions db, ITenantContextTenancy tenantContext, IDirectoryClientClientContracts directory, IOAuthRegistrarAbstractions oauth,
    IEventPublisherMessaging events, IAuditPublisherAuditing audit, IOptions<NexidOptions> options)
{
    public async Task<RegisteredApp> CreateAsync(AppInputContracts input, CancellationToken ct)
    {
        var name = ValidName(input.DisplayName);
        var app = new RegisteredApp
        {
            TenantId = tenantContext.Require().Id, DisplayName = name, Description = input.Description, Protocol = input.Protocol,
        };
        db.Apps.Add(app);
        Changed(app);
        audit.Enqueue(new AuditEntryAuditing("admin.app.created") { TargetType = "application", TargetId = app.Id.ToString(), Data = new { protocol = app.Protocol.ToString() } });
        await db.SaveChangesAsync(ct);
        return app;
    }

    public async Task UpdateDetailsAsync(RegisteredApp app, AppDetailsInputContracts input, CancellationToken ct)
    {
        app.DisplayName = ValidName(input.DisplayName);
        app.Description = input.Description;
        Changed(app);
        audit.Enqueue(new AuditEntryAuditing("admin.app.updated") { TargetType = "application", TargetId = app.Id.ToString() });
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdatePolicyAsync(RegisteredApp app, PolicyInputContracts input, CancellationToken ct)
    {
        if (input.AllowedLoginMethods == LoginMethodsDomain.None) throw new DomainValidationExceptionDomain("Allow at least one login method.");
        if (input.MfaPolicy == MfaPolicyModeDomain.RequiredForGroups && input.MfaGroupIds.Count == 0)
            throw new DomainValidationExceptionDomain("Select at least one group for group-based MFA.");
        var requested = input.MfaGroupIds.Distinct().ToList();
        var valid = await directory.GetExistingGroupIdsAsync(requested, ct);
        if (valid.Count != requested.Count) throw new DomainValidationExceptionDomain("Unknown group in MFA policy.");
        if (input.OwnerUserId is Guid owner && await directory.GetUserAsync(owner, ct) is null) throw new DomainValidationExceptionDomain("Unknown owner.");

        app.MfaPolicy = input.MfaPolicy;
        app.MfaGroupIds = [.. valid];
        app.AllowedLoginMethods = input.AllowedLoginMethods;
        app.RequireAssignment = input.RequireAssignment;
        app.OwnerUserId = input.OwnerUserId;
        app.Enabled = input.Enabled;
        app.LogoUrl = string.IsNullOrWhiteSpace(input.LogoUrl) ? null : input.LogoUrl.Trim();
        app.RequireConsent = input.RequireConsent;
        app.PrivacyPolicyUrl = HttpsUrl(input.PrivacyPolicyUrl, "privacy policy");
        app.TermsUrl = HttpsUrl(input.TermsUrl, "terms");
        Changed(app);
        audit.Enqueue(new AuditEntryAuditing("admin.app.policy_updated")
        {
            TargetType = "application", TargetId = app.Id.ToString(),
            Data = new { mfa = input.MfaPolicy.ToString(), groups = valid, methods = input.AllowedLoginMethods.ToString(), input.RequireAssignment, input.Enabled, input.RequireConsent },
        });
        await db.SaveChangesAsync(ct);
    }

    private static string? HttpsUrl(string? url, string what)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps || url.Length > 2048)
            throw new DomainValidationExceptionDomain($"The {what} link must be an https:// URL.");
        return u.ToString();
    }

    public async Task UpdateClaimsAsync(RegisteredApp app, List<ClaimMapping> mappings, CancellationToken ct)
    {
        foreach (var m in mappings)
        {
            if (string.IsNullOrWhiteSpace(m.ClaimType) || m.ClaimType.Length > 256) throw new DomainValidationExceptionDomain("Claim type is required.");
            if (ClaimNames.IsReserved(m.ClaimType)) throw new DomainValidationExceptionDomain($"'{m.ClaimType}' is a reserved protocol claim.");
            if (m.Source == ClaimSourceDomain.UserAttribute && !ClaimNames.UserAttributes.Contains(m.Value?.Trim().ToLowerInvariant() ?? string.Empty))
                throw new DomainValidationExceptionDomain($"Unknown user attribute '{m.Value}'. Allowed: {string.Join(", ", ClaimNames.UserAttributes)}.");
            if (m.Source == ClaimSourceDomain.Static && string.IsNullOrEmpty(m.Value)) throw new DomainValidationExceptionDomain("Static claims need a value.");
        }
        if (mappings.GroupBy(m => m.ClaimType).Any(x => x.Count() > 1)) throw new DomainValidationExceptionDomain("Each claim type may be mapped once.");
        app.ClaimMappings = mappings;
        audit.Enqueue(new AuditEntryAuditing("admin.app.claims_updated") { TargetType = "application", TargetId = app.Id.ToString(), Data = new { claims = mappings.Select(m => m.ClaimType) } });
        await db.SaveChangesAsync(ct);
    }

    public async Task SetProtocolKeyAsync(RegisteredApp app, SetProtocolKeyRequestContracts request, CancellationToken ct)
    {
        if (app.Protocol != request.Protocol) throw new ConflictExceptionDomain($"The application uses {app.Protocol}, not {request.Protocol}.");
        var key = request.ProtocolKey.Trim();
        var scope = ProtocolKeyScope.IsGlobal(request.Protocol) ? db.Apps.IgnoreQueryFilters() : db.Apps;
        if (await scope.AnyAsync(a => a.Id != app.Id && a.Protocol == request.Protocol && a.ProtocolKey == key, ct))
            throw new ConflictExceptionDomain($"'{key}' is already registered for another application.");
        app.ProtocolKey = key;
        Changed(app);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(RegisteredApp app, CancellationToken ct)
    {
        if (app.IsReferenceApp) throw new ConflictExceptionDomain("The Reference App is required by onboarding; disable it instead.");
        db.Apps.Remove(app);
        events.Enqueue(new ApplicationDeletedEvents(app.Id) { TenantId = app.TenantId });
        audit.Enqueue(new AuditEntryAuditing("admin.app.deleted") { TargetType = "application", TargetId = app.Id.ToString(), Data = new { app.DisplayName, app.ProtocolKey } });
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// The application of a self-registered client: consent always required (the organisation did not choose it), no
    /// assignment required (any user of the organisation may use it after consenting), every sign-in method.
    /// </summary>
    public async Task<DynamicAppDtoContracts> CreateDynamicAsync(CreateDynamicAppRequestContracts request, CancellationToken ct)
    {
        if (!AppSources.IsSelfRegistered(request.Source)) throw new DomainValidationExceptionDomain("Unknown application source.");
        var app = new RegisteredApp
        {
            TenantId = request.TenantId, DisplayName = ValidName(request.DisplayName), Protocol = AppProtocolDomain.Oidc, Source = request.Source,
            Description = request.Source == AppSources.Dynamic ? "Registered itself (OAuth 2.0 Dynamic Client Registration)." : "Identified by its client metadata document.",
            RequireConsent = true, RequireAssignment = false, LogoUrl = SafeHttps(request.LogoUrl), PrivacyPolicyUrl = SafeHttps(request.PrivacyPolicyUrl),
            TermsUrl = SafeHttps(request.TermsUrl),
        };
        db.Apps.Add(app);
        Changed(app);
        audit.Enqueue(new AuditEntryAuditing("app.self_registered") { TargetType = "application", TargetId = app.Id.ToString(), Data = new { app.DisplayName, request.Source } });
        await db.SaveChangesAsync(ct);
        return new DynamicAppDtoContracts(app.Id);
    }

    public async Task UpdateDynamicAsync(Guid id, UpdateDynamicAppRequestContracts request, CancellationToken ct)
    {
        var app = await SelfRegisteredAsync(id, ct);
        app.DisplayName = ValidName(request.DisplayName);
        app.LogoUrl = SafeHttps(request.LogoUrl);
        app.PrivacyPolicyUrl = SafeHttps(request.PrivacyPolicyUrl);
        app.TermsUrl = SafeHttps(request.TermsUrl);
        Changed(app);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteDynamicAsync(Guid id, CancellationToken ct) => await DeleteAsync(await SelfRegisteredAsync(id, ct), ct);

    private async Task<RegisteredApp> SelfRegisteredAsync(Guid id, CancellationToken ct)
    {
        var app = await db.Apps.FirstOrDefaultAsync(a => a.Id == id, ct) ?? throw new NotFoundExceptionDomain("Application");
        return AppSources.IsSelfRegistered(app.Source) ? app : throw new ConflictExceptionDomain("Only self-registered applications can be changed this way.");
    }

    /// <summary>A client-supplied link: kept only when it is an https URL (it is shown to users).</summary>
    private static string? SafeHttps(string? url) =>
        Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps && url!.Length <= 2048 ? u.ToString() : null;

    /// <summary>Provisioning step of the tenant onboarding saga; idempotent for retries.</summary>
    public async Task<ReferenceAppDtoContracts> EnsureReferenceAppAsync(CreateReferenceAppRequestContracts request, CancellationToken ct)
    {
        if (await db.Apps.AsNoTracking().FirstOrDefaultAsync(a => a.IsReferenceApp, ct) is { ProtocolKey: { } existingKey } existing)
            return new ReferenceAppDtoContracts(existing.Id, existingKey);

        var app = await db.Apps.FirstOrDefaultAsync(a => a.IsReferenceApp, ct);
        if (app is null)
        {
            app = new RegisteredApp
            {
                TenantId = request.TenantId, DisplayName = "Reference App", Protocol = AppProtocolDomain.Oidc, IsReferenceApp = true,
                Description = "Sample PKCE single-page client that demonstrates the OIDC integration.",
            };
            db.Apps.Add(app);
            await db.SaveChangesAsync(ct);
        }

        var origin = options.Value.PublicOrigin.TrimEnd('/');
        var client = await oauth.RegisterAsync(new RegisterOAuthClientRequestContracts(app.Id, request.TenantSlug, app.DisplayName, ApplicationKindDomain.SinglePage,
            [$"{origin}/reference/callback"], [$"{origin}/reference"], true, $"{request.TenantSlug}-reference"), ct);
        app.ProtocolKey = client.ClientId;
        Changed(app);
        await db.SaveChangesAsync(ct);
        return new ReferenceAppDtoContracts(app.Id, client.ClientId);
    }

    private void Changed(RegisteredApp app) =>
        events.Enqueue(new ApplicationChangedEvents(app.Id, app.DisplayName, app.OwnerUserId, app.Enabled) { TenantId = app.TenantId });

    private static string ValidName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 256) throw new DomainValidationExceptionDomain("A name is required (max 256).");
        return name.Trim();
    }
}
