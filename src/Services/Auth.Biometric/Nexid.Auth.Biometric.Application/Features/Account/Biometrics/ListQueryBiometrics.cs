using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Account.Biometrics;

/// <summary>GET <c>/api/account/biometrics</c>: the signed-in user's biometrics.</summary>
public sealed record ListQueryBiometrics : IQueryCqrs<AccountBiometricsViewContracts>;
