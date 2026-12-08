using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Biometric.Domain;

/// <summary>A biometric service refused or could not handle a relayed request; carries its status and problem code.</summary>
public sealed class BiometricRelayExceptionDomain(string message, int statusCode, string code) : NexidExceptionDomain(message, statusCode, code);
