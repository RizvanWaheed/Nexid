using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Account.OtpFactors;

/// <summary>DELETE <c>/api/account/otp/push/devices/{deviceId:guid}</c>: Remove a phone registered for push approval.</summary>
public sealed record RemoveDeviceCommandOtpFactors(Guid DeviceId) : ICommandCqrs<OutcomeCqrs>;
