using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("PasswordPolicy")]
public sealed class PasswordPolicyDomain
{
    public int MinLength { get; set; } = 12;
    public bool RequireUppercase { get; set; }
    public bool RequireLowercase { get; set; }
    public bool RequireDigit { get; set; }
    public bool RequireSymbol { get; set; }
    /// <summary>Reject passwords found in the Have I Been Pwned corpus.</summary>
    public bool HibpEnabled { get; set; } = true;
    public int HibpMinBreachCount { get; set; } = 1;
    public int MaxFailedAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
}
