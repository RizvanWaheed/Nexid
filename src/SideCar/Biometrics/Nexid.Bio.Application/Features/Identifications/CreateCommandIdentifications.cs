using Nexid.Bio.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Identifications;

/// <summary>1:N identification against the tenant's active subjects in this modality.</summary>
public sealed record CreateCommandIdentifications(CaptureInputContracts Capture, int? MaxCandidates, string Actor) : ICommandCqrs<IdentificationResultContracts>;
