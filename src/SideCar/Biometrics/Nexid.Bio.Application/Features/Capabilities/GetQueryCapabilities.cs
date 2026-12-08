using Nexid.Bio.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Capabilities;

/// <summary>What this modality accepts (frames, positions, quality, liveness).</summary>
public sealed record GetQueryCapabilities : IQueryCqrs<CapabilitiesViewContracts>;
