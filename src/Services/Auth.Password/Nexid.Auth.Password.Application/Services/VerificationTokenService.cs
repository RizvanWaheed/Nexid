using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Password.Application.Abstractions;
using Nexid.Auth.Password.Domain;

namespace Nexid.Auth.Password.Application.Services;

public sealed class VerificationTokenService(IPasswordDbContextAbstractions db, TimeProvider time)
{
    public async Task<string> IssueAsync(Guid userId, Guid tenantId, TokenPurpose purpose, TimeSpan lifetime, CancellationToken ct)
    {
        // Only the newest token of a purpose is valid.
        await db.Tokens.Where(t => t.UserId == userId && t.Purpose == purpose && t.UsedAt == null).ExecuteDeleteAsync(ct);
        var raw = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        db.Tokens.Add(new VerificationToken
        {
            UserId = userId,
            TenantId = tenantId,
            Purpose = purpose,
            TokenHash = Hash(raw),
            ExpiresAt = time.GetUtcNow().Add(lifetime),
        });
        await db.SaveChangesAsync(ct);
        return raw;
    }

    public async Task<bool> ConsumeAsync(Guid userId, TokenPurpose purpose, string? raw, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(raw)) return false;
        var hash = Hash(raw);
        var now = time.GetUtcNow();
        var token = await db.Tokens.FirstOrDefaultAsync(t => t.UserId == userId && t.Purpose == purpose && t.TokenHash == hash && t.UsedAt == null && t.ExpiresAt > now, ct);
        if (token is null) return false;
        token.UsedAt = now;
        await db.SaveChangesAsync(ct);
        return true;
    }

    private static string Hash(string raw) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
}
