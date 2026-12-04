using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("SessionPolicy")]
public sealed class SessionPolicyDomain
{
    public int IdleTimeoutMinutes { get; set; } = 60;
    public int AbsoluteLifetimeHours { get; set; } = 12;
    public int RememberMeDays { get; set; } = 14;
    public int MaxSessionsPerUser { get; set; } = 20;
}
