namespace Nexid.Auth.Security;

/// <summary>Issuer naming and lifetimes of internal tokens (shared by policy code and the token infrastructure).</summary>
public static class TokenIssuersSecurity
{
    public const string Prefix = "nexid:";
    public const string AssertionAudience = "nexid:session";
    public static readonly TimeSpan AssertionLifetime = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan PendingLifetime = TimeSpan.FromMinutes(5);

    public static string For(string service) => Prefix + service;
}
