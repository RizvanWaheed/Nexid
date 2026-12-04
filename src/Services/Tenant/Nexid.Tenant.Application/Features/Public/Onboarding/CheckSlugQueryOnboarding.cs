using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Public.Onboarding;

/// <summary>GET <c>/api/onboarding/slug-available</c>: Get slug available.</summary>
public sealed record CheckSlugQueryOnboarding(string? Slug) : IQueryCqrs<SlugAvailabilityResponseContracts>;
