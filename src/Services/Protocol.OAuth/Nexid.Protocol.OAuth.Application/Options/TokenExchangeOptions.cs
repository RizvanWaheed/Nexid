namespace Nexid.Protocol.OAuth.Application.Options;

/// <summary><c>Nexid:OAuth:TokenExchange</c>: limits of OAuth 2.0 Token Exchange (RFC 8693) for the whole installation.</summary>
public sealed class TokenExchangeOptions
{
    public const string Section = "Nexid:OAuth:TokenExchange";

    /// <summary>Off: no client can exchange tokens, whatever its settings.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Most actors one token may record (nested <c>act</c>): an agent calling an API calling an API… (1–10).</summary>
    public int MaxDelegationDepth { get; set; } = 3;

    /// <summary>Longest lifetime of an exchanged token; it never outlives the subject token either.</summary>
    public TimeSpan MaxLifetime { get; set; } = TimeSpan.FromMinutes(15);
}
