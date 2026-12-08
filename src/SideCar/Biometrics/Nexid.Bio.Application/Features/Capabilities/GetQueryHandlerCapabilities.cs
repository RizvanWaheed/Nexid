using Microsoft.Extensions.Options;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Options;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Capabilities;

/// <summary>Handles <see cref="GetQueryCapabilities"/>.</summary>
public sealed class GetQueryHandlerCapabilities(CurrentModalityService context, IBiometricEngineAbstractions engine,
    IEnumerable<ILivenessDetectorAbstractions> liveness, IOptions<ModalityPolicyOptions> options) : IQueryHandlerCqrs<GetQueryCapabilities, CapabilitiesViewContracts>
{
    public Task<CapabilitiesViewContracts> HandleAsync(GetQueryCapabilities query, CancellationToken ct)
    {
        var policy = options.Value;
        var modality = context.Modality;
        return Task.FromResult(new CapabilitiesViewContracts(modality, ModalityRulesDomain.Category(modality), context.Route.Slug, policy.Enabled,
            policy.Enabled && engine.IsAvailable, engine.Algorithm, policy.ThresholdOverride ?? engine.DefaultThreshold, engine.MinFrames, engine.MaxFrames,
            liveness.Any(d => d.Supports(modality)), policy.RequireLivenessForEnrollment, policy.RequireLivenessForMatching,
            ModalityRulesDomain.RequiresPosition(modality), ModalityRulesDomain.AllowedPositions(modality), policy.MinQuality, policy.MinWidth, policy.MinHeight));
    }
}
