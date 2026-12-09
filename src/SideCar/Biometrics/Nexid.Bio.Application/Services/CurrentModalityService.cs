using Nexid.Bio.Domain;

namespace Nexid.Bio.Services;

/// <summary>The one modality this microservice serves.</summary>
public sealed record CurrentModalityService(ModalityRouteDomain Route)
{
    public BiometricModalityDomain Modality => Route.Modality;
}
