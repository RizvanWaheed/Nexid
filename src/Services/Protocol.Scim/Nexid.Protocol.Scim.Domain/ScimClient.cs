using System.Security.Cryptography;
using System.Text;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Scim.Domain;

/// <summary>
/// A provisioning client (HR system, Entra ID, Okta…) holding a bearer token. Tokens are high-entropy and stored as SHA-256
/// so each request is a single indexed lookup; the token also identifies the tenant.
/// </summary>
public sealed class ScimClient : ITenantOwnedDomain
{
    public const string TokenPrefix = "nxscim_";

    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public required string Name { get; set; }
    public required string TokenHash { get; set; }
    public required string TokenHint { get; set; }
    public bool Enabled { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }

    public bool IsUsable(DateTimeOffset now) => Enabled && (ExpiresAt is null || ExpiresAt > now);

    public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public static string Hint(string token) => token.Length > 12 ? token[..11] + "…" + token[^4..] : "…";
}
