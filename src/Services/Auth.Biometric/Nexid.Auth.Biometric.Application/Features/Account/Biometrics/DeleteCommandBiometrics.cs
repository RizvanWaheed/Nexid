using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Account.Biometrics;

/// <summary>DELETE <c>/api/account/biometrics/{modality}</c>: remove a biometric (all its samples).</summary>
public sealed record DeleteCommandBiometrics(string Modality) : ICommandCqrs<OutcomeCqrs>;
