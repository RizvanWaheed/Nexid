using Nexid.Bio.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.SignIns;

/// <summary>POST <c>/api/auth/biometric/{modality}/mfa</c>: this biometric as the second factor of a pending sign-in, or a step-up.</summary>
public sealed record MfaCommandSignIns(string PendingToken, CaptureInputContracts Capture) : ICommandCqrs<OutcomeCqrs>;
