namespace Nexid.Authz.Security;

/// <summary>
/// Service-to-service trust (<c>Authz:Internal</c>): short-lived HS256 tokens signed with a key shared by the Authz
/// services only. Put the services on a private network as well; the key is the second line of defence.
/// </summary>
public sealed class InternalTokenOptionsSecurity
{
    public const string Section = "Authz:Internal";
    public const string Issuer = "nexid-authz-internal";
    public const string Audience = "nexid-authz";

    /// <summary>At least 32 bytes (UTF-8). Required outside Development; a fixed development key is used otherwise.</summary>
    public string? SigningKey { get; set; }

    public TimeSpan Lifetime { get; set; } = TimeSpan.FromMinutes(2);

    internal const string DevelopmentKey = "nexid-authz-development-only-signing-key-0123456789";
}
