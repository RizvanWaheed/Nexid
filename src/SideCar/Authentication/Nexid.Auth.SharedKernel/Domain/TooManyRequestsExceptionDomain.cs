using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

/// <summary>A per-user or per-destination send limit was reached (HTTP 429).</summary>
[WireName("TooManyRequestsException")]
public sealed class TooManyRequestsExceptionDomain(string message, string code = "rate_limited") : NexidExceptionDomain(message, 429, code);
