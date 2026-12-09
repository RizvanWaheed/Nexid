using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Public.PushDevices;

/// <summary>PUT <c>/api/auth/otp/push/devices/{deviceId:guid}/token</c>: Phone app: replace its push token.</summary>
public sealed record UpdateTokenCommandPushDevices(Guid DeviceId, DeviceTokenRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
