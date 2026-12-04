using Nexid.Common.SharedKernel;

namespace Nexid.Authz.SharedKernel;

/// <summary>A dependency the answer needs is unavailable right now; retry later (503).</summary>
public sealed class ServiceUnavailableException(string message) : NexidExceptionDomain(message, 503, "unavailable");
