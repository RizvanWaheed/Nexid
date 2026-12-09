using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.Deployment;
using Nexid.Common.SharedKernel;
using Nexid.Tenant.Application.Abstractions;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Options;
using Nexid.Tenant.Domain;

namespace Nexid.Tenant.Application.Services;

/// <summary>
/// Routes e-mail domains to the organisation's identity providers (OpenID Connect providers of the federation service,
/// SAML identity providers) and proves domain ownership with a DNS TXT record
/// <c>_nexid-verification.&lt;domain&gt; TXT "nexid-verification=&lt;token&gt;"</c>.
/// </summary>
public sealed class DomainRouteService(ITenantDbContextAbstractions db, IDomainVerifierAbstractions dns, IFederationClientClientContracts federation,
    IInternalJsonClientClientContracts internalApi, DeployedModulesDeployment modules, IOptions<DomainRoutingOptions> options, IAuditPublisherAuditing audit,
    TimeProvider time)
{
    public const string TxtPrefix = "nexid-verification=";

    public bool RequireVerification => options.Value.RequireVerification;

    public string RecordFor(string domain) => $"{options.Value.RecordName.Trim('.')}.{domain}";

    public async Task<IReadOnlyList<DomainRouteViewContracts>> ListAsync(CancellationToken ct) =>
        (await db.DomainRoutes.AsNoTracking().OrderBy(r => r.Domain).ToListAsync(ct)).Select(View).ToList();

    public DomainRouteViewContracts View(DomainRoute r) =>
        new(r.Id, r.Domain, r.IncludeSubdomains, r.ProviderKind, r.ProviderId, r.ProviderName, r.ForceSso, r.VerifiedAt, r.LastCheckedAt,
            RecordFor(r.Domain), TxtPrefix + r.VerificationToken, r.IsActive(RequireVerification));

    public async Task<DomainRoute> CreateAsync(TenantInfoTenancy tenant, DomainRouteInputContracts input, CancellationToken ct)
    {
        tenant.EnsureFeature(PlanFeatureDomain.FederationConnectors);
        var domain = DomainNameServices.Normalize(input.Domain) ?? throw new DomainValidationExceptionDomain("Enter a domain such as contoso.com.");
        if (await db.DomainRoutes.AnyAsync(r => r.Domain == domain, ct)) throw new ConflictExceptionDomain("This domain is already routed.", "domain_exists");
        var (kind, name) = await ProviderAsync(input.ProviderKind, input.ProviderId, ct);
        var route = new DomainRoute
        {
            Domain = domain, IncludeSubdomains = input.IncludeSubdomains, ProviderKind = kind, ProviderId = input.ProviderId, ProviderName = name,
            ForceSso = input.ForceSso, VerificationToken = Convert.ToHexStringLower(System.Security.Cryptography.RandomNumberGenerator.GetBytes(16)),
            CreatedAt = time.GetUtcNow(),
        };
        db.DomainRoutes.Add(route);
        audit.Enqueue(new AuditEntryAuditing("admin.domain_route.created") { TargetType = "domain", TargetId = domain, Data = new { kind, input.ProviderId, input.ForceSso } });
        await db.SaveChangesAsync(ct);
        return route;
    }

    public async Task<DomainRoute> UpdateAsync(Guid id, DomainRouteInputContracts input, CancellationToken ct)
    {
        var route = await db.DomainRoutes.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundExceptionDomain("Domain route");
        var (kind, name) = await ProviderAsync(input.ProviderKind, input.ProviderId, ct);
        route.ProviderKind = kind;
        route.ProviderId = input.ProviderId;
        route.ProviderName = name;
        route.IncludeSubdomains = input.IncludeSubdomains;
        route.ForceSso = input.ForceSso;
        audit.Enqueue(new AuditEntryAuditing("admin.domain_route.updated") { TargetType = "domain", TargetId = route.Domain, Data = new { kind, input.ProviderId, input.ForceSso } });
        await db.SaveChangesAsync(ct);
        return route;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var route = await db.DomainRoutes.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundExceptionDomain("Domain route");
        db.DomainRoutes.Remove(route);
        audit.Enqueue(new AuditEntryAuditing("admin.domain_route.deleted") { TargetType = "domain", TargetId = route.Domain });
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Looks the TXT record up; the route becomes active when it carries the token.</summary>
    public async Task<DomainRoute> VerifyAsync(Guid id, CancellationToken ct)
    {
        var route = await db.DomainRoutes.FirstOrDefaultAsync(r => r.Id == id, ct) ?? throw new NotFoundExceptionDomain("Domain route");
        var expected = TxtPrefix + route.VerificationToken;
        var records = await dns.TxtRecordsAsync(RecordFor(route.Domain), ct);
        route.LastCheckedAt = time.GetUtcNow();
        if (records.Any(r => string.Equals(r.Trim().Trim('"'), expected, StringComparison.Ordinal)))
        {
            route.VerifiedAt ??= route.LastCheckedAt;
            audit.Enqueue(new AuditEntryAuditing("admin.domain_route.verified") { TargetType = "domain", TargetId = route.Domain });
        }
        await db.SaveChangesAsync(ct);
        return route;
    }

    /// <summary>True when at least one route is in use (the login page then asks for the e-mail address first).</summary>
    public async Task<bool> AnyActiveAsync(CancellationToken ct) =>
        RequireVerification ? await db.DomainRoutes.AnyAsync(r => r.VerifiedAt != null, ct) : await db.DomainRoutes.AnyAsync(ct);

    /// <summary>The active route for <paramref name="email"/>, if any (most specific domain first).</summary>
    public async Task<DomainRoute?> MatchAsync(string? email, CancellationToken ct)
    {
        var domain = DomainNameServices.OfEmail(email);
        if (domain is null) return null;
        var candidates = await db.DomainRoutes.AsNoTracking()
            .Where(r => r.Domain == domain || (r.IncludeSubdomains && domain.EndsWith("." + r.Domain)))
            .ToListAsync(ct);
        return candidates.Where(r => r.IsActive(RequireVerification) && r.Matches(domain)).OrderByDescending(r => r.Domain.Length).FirstOrDefault();
    }

    private async Task<(string Kind, string Name)> ProviderAsync(string? kind, Guid providerId, CancellationToken ct)
    {
        switch ((kind ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "oidc":
            {
                if (!modules.IsDeployed(ServiceNames.Federation)) throw new DomainValidationExceptionDomain("OpenID Connect federation is not deployed.");
                var provider = (await federation.GetPublicProvidersAsync(ct)).FirstOrDefault(p => p.Id == providerId)
                               ?? throw new DomainValidationExceptionDomain("Unknown or disabled identity provider.");
                return ("oidc", provider.DisplayName);
            }
            case "saml":
            {
                if (!modules.IsDeployed(ServiceNames.Saml)) throw new DomainValidationExceptionDomain("SAML federation is not deployed.");
                var idps = await internalApi.GetAsync(ServiceNames.Saml, "internal/login-options", ct);
                if (idps is { ValueKind: JsonValueKind.Array } list)
                    foreach (var idp in list.EnumerateArray())
                        if (idp.GetProperty("id").GetGuid() == providerId)
                            return ("saml", idp.GetProperty("displayName").GetString() ?? "SAML");
                throw new DomainValidationExceptionDomain("Unknown or disabled SAML identity provider.");
            }
            default:
                throw new DomainValidationExceptionDomain("The provider kind must be oidc or saml.");
        }
    }
}
