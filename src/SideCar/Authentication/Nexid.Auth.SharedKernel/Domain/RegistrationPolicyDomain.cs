using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

[WireName("RegistrationPolicy")]
public sealed class RegistrationPolicyDomain
{
    public bool SelfRegistrationEnabled { get; set; }
    public bool RequireEmailConfirmation { get; set; } = true;
    public List<string> AllowedEmailDomains { get; set; } = [];
    public string? PrivacyPolicyVersion { get; set; }
}
