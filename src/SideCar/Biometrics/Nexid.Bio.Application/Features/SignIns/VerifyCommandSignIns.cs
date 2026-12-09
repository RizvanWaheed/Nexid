using Nexid.Bio.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.SignIns;

/// <summary>POST <c>/api/auth/biometric/{modality}/sign-in</c>: user name + this biometric (1:1) as the first factor.</summary>
public sealed record VerifyCommandSignIns(string Login, CaptureInputContracts Capture) : ICommandCqrs<OutcomeCqrs>;
