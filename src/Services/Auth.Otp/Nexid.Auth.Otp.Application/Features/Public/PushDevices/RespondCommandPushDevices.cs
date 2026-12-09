using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Public.PushDevices;

/// <summary>POST <c>/api/auth/otp/push/challenges/{challengeId:guid}/respond</c>: Phone app: approve or deny a sign-in.</summary>
public sealed record RespondCommandPushDevices(Guid ChallengeId, DeviceRespondRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
