using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

/// <summary>The organisation's data-residency rules forbid sending personal data to this destination (HTTP 403).</summary>
[WireName("TransferRestrictedException")]
public sealed class TransferRestrictedExceptionDomain(string message) : NexidExceptionDomain(message, 403, "transfer_restricted");
