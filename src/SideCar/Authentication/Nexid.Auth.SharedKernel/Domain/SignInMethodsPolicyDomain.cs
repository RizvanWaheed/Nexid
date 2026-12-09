using Nexid.Common.SharedKernel;

namespace Nexid.Auth.SharedKernel;

/// <summary>
/// The organisation's one-time-code, link and push sign-in methods (module <c>otp</c>). Every method is off until an
/// administrator turns it on; the installation must also configure the channel (SMTP, an SMS provider, a push provider).
/// </summary>
[WireName("SignInMethodsPolicy")]
public sealed class SignInMethodsPolicyDomain
{
    /// <summary>A code sent to the user's confirmed e-mail address as a second factor.</summary>
    public bool EmailMfa { get; set; }
    /// <summary>A code sent by SMS to a phone number the user confirmed, as a second factor.</summary>
    public bool SmsMfa { get; set; }
    /// <summary>Approval on a registered phone (push), as a second factor.</summary>
    public bool PushMfa { get; set; }
    /// <summary>Passwordless: a single-use sign-in link sent by e-mail.</summary>
    public bool MagicLinks { get; set; }
    /// <summary>Passwordless: a one-time code sent by e-mail.</summary>
    public bool EmailCodes { get; set; }
    /// <summary>A magic link works only in the browser that asked for it (protects against a forwarded or intercepted link).</summary>
    public bool MagicLinkSameBrowser { get; set; } = true;
    /// <summary>The user picks the number shown at sign-in on the phone (protects against push fatigue).</summary>
    public bool PushNumberMatching { get; set; } = true;
    /// <summary>Calling codes SMS may be sent to (e.g. <c>+92</c>, <c>+1</c>); empty allows every country.</summary>
    public List<string> SmsCountryCodes { get; set; } = [];

    public bool AnyPasswordless => MagicLinks || EmailCodes;
}
