using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nexid.Auth.Otp.Application.Abstractions;
using Nexid.Auth.Otp.Application.Options;
using Nexid.Auth.Otp.Domain;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Otp.Application.Services;

/// <summary>
/// Issues and checks one-time codes and magic links. Codes are bound to their challenge, wrong answers are counted and
/// close the challenge after <c>MaxAttempts</c>, and sending is limited per user (<c>ResendAfter</c>, <c>MaxSendsPerHour</c>).
/// </summary>
public sealed class OtpChallengeService(IOtpDbContextAbstractions db, IOptions<OtpSettingsOptions> options, TimeProvider time)
{
    /// <summary>Creates (but does not save) a challenge; the caller delivers the code or link, then saves.</summary>
    public async Task<(OtpChallenge Challenge, string Code, string? LinkToken)> IssueAsync(Guid? userId, Guid? pendingId, OtpChannel channel, OtpPurpose purpose,
        bool withLink, string? browserSecret, string? destinationProtected, string? returnUrl, CancellationToken ct)
    {
        var o = options.Value;
        var now = time.GetUtcNow();
        if (userId is Guid uid) await EnsureRateAsync(uid, purpose, now, ct);

        var challenge = new OtpChallenge
        {
            UserId = userId, PendingId = pendingId, Channel = channel, Purpose = purpose, CreatedAt = now,
            ExpiresAt = now + (withLink ? o.MagicLinkLifetime : o.CodeLifetime),
            DestinationProtected = destinationProtected, ReturnUrl = ReturnUrlServices.Sanitize(returnUrl),
        };
        var code = OtpCodeServices.NewCode(o.CodeLength);
        string? link = null;
        if (withLink)
        {
            link = OtpCodeServices.NewToken();
            challenge.LinkTokenHash = OtpCodeServices.HashToken(link);
        }
        else
        {
            challenge.CodeHash = OtpCodeServices.HashCode(challenge.Id, code);
        }
        if (!string.IsNullOrEmpty(browserSecret)) challenge.BrowserBindingHash = OtpCodeServices.HashToken(browserSecret);
        db.Challenges.Add(challenge);
        return (challenge, code, link);
    }

    /// <summary>The challenge when <paramref name="code"/> is right; null otherwise (the attempt is counted).</summary>
    public async Task<OtpChallenge?> VerifyCodeAsync(Guid challengeId, string? code, OtpPurpose purpose, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var challenge = await db.Challenges.FirstOrDefaultAsync(c => c.Id == challengeId && c.Purpose == purpose, ct);
        if (challenge is null || !challenge.IsOpen(now) || challenge.CodeHash is null) return null;
        if (challenge.UserId is not null && OtpCodeServices.Normalize(code).Length > 0
            && OtpCodeServices.Same(challenge.CodeHash, OtpCodeServices.HashCode(challenge.Id, code!)))
        {
            challenge.ConsumedAt = now;
            await db.SaveChangesAsync(ct);
            return challenge;
        }
        challenge.Attempts++;
        if (challenge.Attempts >= Math.Max(1, options.Value.MaxAttempts)) challenge.ConsumedAt = now;
        await db.SaveChangesAsync(ct);
        return null;
    }

    /// <summary>
    /// The sign-in challenge of a magic link; null when unknown, used, expired or — for same-browser links — opened in
    /// another browser (then the link is not used up: the right browser can still open it).
    /// </summary>
    public async Task<OtpChallenge?> RedeemLinkAsync(string? token, string? browserSecret, bool requireSameBrowser, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var now = time.GetUtcNow();
        var hash = OtpCodeServices.HashToken(token);
        var challenge = await db.Challenges.FirstOrDefaultAsync(c => c.LinkTokenHash == hash && c.Purpose == OtpPurpose.SignIn, ct);
        if (challenge is null || !challenge.IsOpen(now) || challenge.UserId is null) return null;
        if (requireSameBrowser && challenge.BrowserBindingHash is not null
            && !OtpCodeServices.Same(challenge.BrowserBindingHash, string.IsNullOrEmpty(browserSecret) ? null : OtpCodeServices.HashToken(browserSecret)))
            return null;
        challenge.ConsumedAt = now;
        await db.SaveChangesAsync(ct);
        return challenge;
    }

    public int ResendAfterSeconds => OtpCodeServices.Seconds(options.Value.ResendAfter);

    private async Task EnsureRateAsync(Guid userId, OtpPurpose purpose, DateTimeOffset now, CancellationToken ct)
    {
        var o = options.Value;
        var hourAgo = now.AddHours(-1);
        var recent = await db.Challenges.Where(c => c.UserId == userId && c.CreatedAt > hourAgo)
            .Select(c => new { c.CreatedAt, c.Purpose }).ToListAsync(ct);
        if (recent.Count >= Math.Max(1, o.MaxSendsPerHour))
            throw new TooManyRequestsExceptionDomain("Too many codes were sent. Try again later.");
        var last = recent.Where(r => r.Purpose == purpose).Select(r => (DateTimeOffset?)r.CreatedAt).Max();
        if (last is DateTimeOffset l && now - l < o.ResendAfter)
            throw new TooManyRequestsExceptionDomain(
                $"Wait {OtpCodeServices.Seconds(o.ResendAfter - (now - l))} seconds before asking for another code.", "resend_too_soon");
    }
}
