using Nexid.Bio.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.SignIns;

/// <summary>POST <c>/api/auth/biometric/{modality}/identify</c>: this biometric alone (1:N search) as the first factor.</summary>
public sealed record IdentifyCommandSignIns(CaptureInputContracts Capture) : ICommandCqrs<OutcomeCqrs>;
