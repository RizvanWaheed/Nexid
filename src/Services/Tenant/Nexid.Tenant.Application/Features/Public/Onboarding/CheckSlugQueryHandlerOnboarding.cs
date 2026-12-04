using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Abstractions;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Features.Public.Onboarding;

/// <summary>Handles <see cref="CheckSlugQueryOnboarding"/> (GET <c>/api/onboarding/slug-available</c>: Get slug available).</summary>
public sealed class CheckSlugQueryHandlerOnboarding([FromKeyedServices(DataSourcesCqrs.Read)] ITenantDbContextAbstractions db) : IQueryHandlerCqrs<CheckSlugQueryOnboarding, SlugAvailabilityResponseContracts>
{
    public async Task<SlugAvailabilityResponseContracts> HandleAsync(CheckSlugQueryOnboarding query, CancellationToken ct)
    {
        var slug = query.Slug;
        var normalized = SlugRulesServices.Normalize(slug);
        var error = SlugRulesServices.Validate(normalized);
        var available = error is null && !await db.Tenants.AnyAsync(t => t.Slug == normalized, ct);
        return new SlugAvailabilityResponseContracts(normalized, available, error ?? (available ? null : "Already taken."));
    }
}
