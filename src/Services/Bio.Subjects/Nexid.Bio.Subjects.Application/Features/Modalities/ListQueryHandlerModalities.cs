using Microsoft.Extensions.Logging;
using Nexid.Auth.Clients;
using Nexid.Bio.Domain;
using Nexid.Common.Cqrs;
using Nexid.Common.Deployment;

namespace Nexid.Bio.Subjects.Application.Features.Modalities;

/// <summary>Handles <see cref="ListQueryModalities"/>: the modality services' own capabilities documents, in display order.</summary>
public sealed class ListQueryHandlerModalities(IInternalJsonClientClientContracts client, DeployedModulesDeployment modules, ILogger<ListQueryHandlerModalities> logger)
    : IQueryHandlerCqrs<ListQueryModalities, IReadOnlyList<object>>
{
    public async Task<IReadOnlyList<object>> HandleAsync(ListQueryModalities query, CancellationToken ct) =>
        await Task.WhenAll(ModalityRoutesDomain.All.Select(async route =>
        {
            if (modules.IsDeployed(route.ServiceName))
            {
                try
                {
                    if (await client.GetAsync(route.ServiceName, $"internal/biometrics/{route.Slug}/capabilities", ct) is { } capabilities) return (object)capabilities;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
                {
                    logger.LogWarning(ex, "Capabilities of {Service} are unavailable", route.ServiceName);
                }
            }
            return Unavailable(route);
        }));

    /// <summary>Same shape as a modality's capabilities, marked unavailable.</summary>
    private static object Unavailable(ModalityRouteDomain route) => new
    {
        modality = route.Modality.ToString(),
        category = ModalityRulesDomain.Category(route.Modality).ToString(),
        slug = route.Slug,
        enabled = false,
        available = false,
        algorithm = (string?)null,
        threshold = (double?)null,
        minFrames = 1,
        maxFrames = 1,
        livenessAvailable = false,
        livenessRequiredForEnrollment = false,
        livenessRequiredForMatching = false,
        requiresPosition = ModalityRulesDomain.RequiresPosition(route.Modality),
        allowedPositions = ModalityRulesDomain.AllowedPositions(route.Modality).Select(p => p.ToString()).ToArray(),
        minQuality = 0.0,
        minWidth = 0,
        minHeight = 0,
    };
}
