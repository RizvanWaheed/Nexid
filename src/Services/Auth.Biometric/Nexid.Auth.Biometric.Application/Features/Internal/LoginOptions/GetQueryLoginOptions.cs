using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Internal.LoginOptions;

/// <summary>GET <c>/internal/login-options</c>: biometric sign-in for the tenant's auth context.</summary>
public sealed record GetQueryLoginOptions : IQueryCqrs<BiometricLoginOptionsContracts>;
