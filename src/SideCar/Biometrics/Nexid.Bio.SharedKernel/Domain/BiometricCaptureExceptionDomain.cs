using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>The capture was rejected (quality, liveness, position, no face…): the subject should retake it (422).</summary>
[WireName("BiometricCaptureException")]
public sealed class BiometricCaptureExceptionDomain(string code, string message) : NexidExceptionDomain(message, 422, code);
