using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Admin.BiometricPolicies;

public sealed record GetQueryBiometricPolicies : IQueryCqrs<BiometricPolicyViewContracts>;
