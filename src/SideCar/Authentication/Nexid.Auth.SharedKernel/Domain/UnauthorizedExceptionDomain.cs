using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("UnauthorizedException")]
public sealed class UnauthorizedExceptionDomain(string message, string code = "unauthorized") : NexidExceptionDomain(message, 401, code);
