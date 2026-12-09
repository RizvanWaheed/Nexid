using Nexid.Bio.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Verifications;

/// <summary>1:1 verification of a capture against a subject's enrolled templates.</summary>
public sealed record CreateCommandVerifications(Guid SubjectId, CaptureInputContracts Capture, string Actor) : ICommandCqrs<VerificationResultContracts>;
