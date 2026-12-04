namespace Nexid.Common.SharedKernel;

[WireName("NotFoundException")]
public sealed class NotFoundExceptionDomain(string what) : NexidExceptionDomain($"{what} was not found.", 404, "not_found");
