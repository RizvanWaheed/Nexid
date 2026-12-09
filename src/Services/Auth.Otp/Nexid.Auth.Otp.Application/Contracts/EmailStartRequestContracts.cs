namespace Nexid.Auth.Otp.Application.Contracts;

/// <param name="Mode"><c>link</c> (magic link) or <c>code</c>.</param>
public sealed record EmailStartRequestContracts(string Login, string Mode, string? ReturnUrl, string? Locale);
