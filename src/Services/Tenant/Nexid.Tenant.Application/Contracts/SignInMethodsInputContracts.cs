namespace Nexid.Tenant.Application.Contracts;

public sealed record SignInMethodsInputContracts(bool EmailMfa, bool SmsMfa, bool PushMfa, bool MagicLinks, bool EmailCodes, bool MagicLinkSameBrowser,
    bool PushNumberMatching, List<string>? SmsCountryCodes);
