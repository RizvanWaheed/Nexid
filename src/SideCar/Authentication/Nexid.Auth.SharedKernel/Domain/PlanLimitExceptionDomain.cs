using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("PlanLimitException")]
public sealed class PlanLimitExceptionDomain(string message) : NexidExceptionDomain(message, 403, "plan_limit");
