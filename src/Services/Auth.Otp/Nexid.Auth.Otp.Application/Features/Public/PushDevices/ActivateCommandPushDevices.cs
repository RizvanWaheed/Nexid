using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Public.PushDevices;

/// <summary>POST <c>/api/auth/otp/push/devices/activate</c>: Phone app: register with an activation code.</summary>
public sealed record ActivateCommandPushDevices(DeviceActivateRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
