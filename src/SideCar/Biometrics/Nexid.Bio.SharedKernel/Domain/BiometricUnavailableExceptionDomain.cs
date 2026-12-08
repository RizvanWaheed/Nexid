using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>The modality is disabled by policy or its engine/models are not configured (503).</summary>
[WireName("BiometricUnavailableException")]
public sealed class BiometricUnavailableExceptionDomain(string code, string message) : NexidExceptionDomain(message, 503, code);
