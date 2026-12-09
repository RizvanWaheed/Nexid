using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Public.PushDevices;

/// <summary>GET <c>/api/auth/otp/push/devices/{deviceId:guid}/challenges</c>: Phone app: pending approval requests (signed: <c>challenges\n{deviceId}\n{timestamp}</c>).</summary>
public sealed record ChallengesCommandPushDevices(Guid DeviceId, long Timestamp, string? Signature) : ICommandCqrs<IReadOnlyList<DeviceChallengeViewContracts>>;
