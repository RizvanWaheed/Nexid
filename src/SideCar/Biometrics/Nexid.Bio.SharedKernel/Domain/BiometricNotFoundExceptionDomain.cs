using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>A subject or template that does not exist in this tenant (404 with a specific code).</summary>
[WireName("BiometricNotFoundException")]
public sealed class BiometricNotFoundExceptionDomain(string code, string message) : NexidExceptionDomain(message, 404, code);
