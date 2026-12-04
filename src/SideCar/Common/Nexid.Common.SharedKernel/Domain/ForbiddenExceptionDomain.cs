namespace Nexid.Common.SharedKernel;

[WireName("ForbiddenException")]
public sealed class ForbiddenExceptionDomain(string message) : NexidExceptionDomain(message, 403, "forbidden");
