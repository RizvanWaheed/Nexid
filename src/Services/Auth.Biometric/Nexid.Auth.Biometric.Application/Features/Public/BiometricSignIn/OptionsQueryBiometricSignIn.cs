using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Public.BiometricSignIn;

/// <summary>GET <c>/api/auth/biometric/options</c>: what the login and MFA pages may offer.</summary>
public sealed record OptionsQueryBiometricSignIn : IQueryCqrs<BiometricLoginOptionsContracts>;
