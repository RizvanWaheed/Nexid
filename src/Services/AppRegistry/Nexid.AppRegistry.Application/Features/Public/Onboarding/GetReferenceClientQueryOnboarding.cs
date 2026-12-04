using Microsoft.Extensions.Options;
using Nexid.AppRegistry.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Public.Onboarding;

/// <summary>GET <c>/api/onboarding/reference-client</c>: Get reference client.</summary>
public sealed record GetReferenceClientQueryOnboarding : IQueryCqrs<ReferenceClientResponseContracts>;
