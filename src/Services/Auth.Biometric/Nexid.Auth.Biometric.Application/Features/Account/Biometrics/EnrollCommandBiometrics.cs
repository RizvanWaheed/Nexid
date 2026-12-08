using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Account.Biometrics;

/// <summary>POST <c>/api/account/biometrics/{modality}</c> (multipart): enroll (or add a sample to) a biometric.</summary>
public sealed record EnrollCommandBiometrics(string Modality, CaptureUploadContracts Capture) : ICommandCqrs<OutcomeCqrs>;
