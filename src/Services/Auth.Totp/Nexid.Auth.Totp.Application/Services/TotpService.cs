using Nexid.Auth.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Tenancy;
using Nexid.Auth.Totp.Application.Abstractions;
using Nexid.Auth.Totp.Application.Contracts;
using Nexid.Auth.Totp.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Totp.Application.Services;

public sealed class TotpService(ITotpDbContextAbstractions db, ISecretProtectorSecurity secrets, IEventPublisherMessaging events, IAuditPublisherAuditing audit, TimeProvider time)
{
    public const string Method = "totp";
    private const int MaxFailures = 5;
    private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(5);

    public async Task<TotpStatusResponseContracts> GetStatusAsync(Guid userId, CancellationToken ct)
    {
        var enabled = await db.Enrollments.AnyAsync(e => e.UserId == userId && e.Enabled, ct);
        var codes = enabled ? await db.RecoveryCodes.CountAsync(c => c.UserId == userId && c.UsedAt == null, ct) : 0;
        return new TotpStatusResponseContracts(enabled, codes);
    }

    public async Task<TotpSetupResponseContracts> BeginSetupAsync(UserDtoContracts user, TenantInfoTenancy tenant, CancellationToken ct)
    {
        var existing = await db.Enrollments.FirstOrDefaultAsync(e => e.UserId == user.Id, ct);
        if (existing is { Enabled: true }) throw new ConflictExceptionDomain("An authenticator app is already enrolled.");

        var secret = RandomNumberGenerator.GetBytes(20);
        var key = Base32Services.Encode(secret);
        if (existing is null)
        {
            existing = new TotpEnrollment { UserId = user.Id, TenantId = user.TenantId, SecretProtected = string.Empty };
            db.Enrollments.Add(existing);
        }
        existing.SecretProtected = secrets.Protect(key)!;
        existing.CreatedAt = time.GetUtcNow();
        existing.LastUsedStep = 0;
        await db.SaveChangesAsync(ct);

        var issuer = tenant.Branding.DisplayName ?? tenant.Name;
        var label = $"{issuer}:{user.Email ?? user.UserName}";
        var uri = $"otpauth://totp/{UrlEncoder.Default.Encode(label)}?secret={key}&issuer={UrlEncoder.Default.Encode(issuer)}&algorithm=SHA1&digits={TotpAlgorithmServices.Digits}&period={TotpAlgorithmServices.Period}";
        return new TotpSetupResponseContracts(FormatKey(key), uri);
    }

    public async Task<IReadOnlyList<string>> EnableAsync(Guid userId, string code, CancellationToken ct)
    {
        var enrollment = await db.Enrollments.FirstOrDefaultAsync(e => e.UserId == userId, ct) ?? throw new DomainValidationExceptionDomain("Start the setup first.");
        if (enrollment.Enabled) throw new ConflictExceptionDomain("An authenticator app is already enrolled.");
        var step = TotpAlgorithmServices.Verify(Secret(enrollment), Normalize(code), time.GetUtcNow(), enrollment.LastUsedStep)
                   ?? throw new DomainValidationExceptionDomain("That code is not valid. Check the time on your device.");

        enrollment.Enabled = true;
        enrollment.EnabledAt = time.GetUtcNow();
        enrollment.LastUsedStep = step;
        var codes = await ReplaceRecoveryCodesAsync(userId, enrollment.TenantId, ct);
        events.Enqueue(new FactorEnrolledEvents(userId, Method) { TenantId = enrollment.TenantId });
        audit.Enqueue(new AuditEntryAuditing("user.mfa.enrolled") { TargetType = "user", TargetId = userId.ToString(), Data = new { method = Method } });
        await db.SaveChangesAsync(ct);
        return codes;
    }

    public async Task RemoveAsync(Guid userId, string reason, CancellationToken ct)
    {
        var enrollment = await db.Enrollments.IgnoreQueryFilters().FirstOrDefaultAsync(e => e.UserId == userId, ct);
        if (enrollment is null) return;
        db.Enrollments.Remove(enrollment);
        await db.RecoveryCodes.IgnoreQueryFilters().Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);
        if (enrollment.Enabled)
        {
            events.Enqueue(new FactorRemovedEvents(userId, Method) { TenantId = enrollment.TenantId });
            audit.Enqueue(new AuditEntryAuditing("user.mfa.removed") { TenantId = enrollment.TenantId, TargetType = "user", TargetId = userId.ToString(), Data = new { method = Method, reason } });
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<string>> RegenerateRecoveryCodesAsync(Guid userId, CancellationToken ct)
    {
        var enrollment = await db.Enrollments.FirstOrDefaultAsync(e => e.UserId == userId && e.Enabled, ct)
                         ?? throw new DomainValidationExceptionDomain("Enrol an authenticator app first.");
        var codes = await ReplaceRecoveryCodesAsync(userId, enrollment.TenantId, ct);
        audit.Enqueue(new AuditEntryAuditing("user.mfa.recovery_codes_regenerated") { TargetType = "user", TargetId = userId.ToString() });
        await db.SaveChangesAsync(ct);
        return codes;
    }

    /// <summary>Second-factor verification with replay protection and a short lockout after repeated failures.</summary>
    public async Task<bool> VerifyAsync(Guid userId, string code, CancellationToken ct)
    {
        var enrollment = await db.Enrollments.FirstOrDefaultAsync(e => e.UserId == userId && e.Enabled, ct)
                         ?? throw new DomainValidationExceptionDomain("No authenticator app is enrolled.");
        var now = time.GetUtcNow();
        if (enrollment.LockedUntil > now) throw new ForbiddenExceptionDomain("Too many failed attempts. Try again in a few minutes.");

        var step = TotpAlgorithmServices.Verify(Secret(enrollment), Normalize(code), now, enrollment.LastUsedStep);
        if (step is null)
        {
            enrollment.FailedAttempts++;
            if (enrollment.FailedAttempts >= MaxFailures)
            {
                enrollment.LockedUntil = now.Add(LockDuration);
                enrollment.FailedAttempts = 0;
            }
            await db.SaveChangesAsync(ct);
            return false;
        }

        enrollment.LastUsedStep = step.Value;
        enrollment.FailedAttempts = 0;
        enrollment.LockedUntil = null;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> RedeemRecoveryCodeAsync(Guid userId, string code, CancellationToken ct)
    {
        var hash = HashCode(code);
        var match = await db.RecoveryCodes.FirstOrDefaultAsync(c => c.UserId == userId && c.CodeHash == hash && c.UsedAt == null, ct);
        if (match is null) return false;
        match.UsedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return true;
    }

    private async Task<IReadOnlyList<string>> ReplaceRecoveryCodesAsync(Guid userId, Guid tenantId, CancellationToken ct)
    {
        await db.RecoveryCodes.Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);
        var codes = Enumerable.Range(0, 10).Select(_ => NewRecoveryCode()).ToList();
        db.RecoveryCodes.AddRange(codes.Select(c => new RecoveryCode { UserId = userId, TenantId = tenantId, CodeHash = HashCode(c) }));
        return codes;
    }

    private byte[] Secret(TotpEnrollment enrollment) => Base32Services.Decode(secrets.Unprotect(enrollment.SecretProtected)!);

    private static string Normalize(string? code) => new((code ?? string.Empty).Where(char.IsAsciiDigit).ToArray());

    private static string NewRecoveryCode()
    {
        var raw = Base32Services.Encode(RandomNumberGenerator.GetBytes(7)).ToLowerInvariant()[..10];
        return $"{raw[..5]}-{raw[5..]}";
    }

    private static string HashCode(string code) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(code.Trim().Replace("-", string.Empty).ToLowerInvariant())));

    private static string FormatKey(string key) =>
        string.Join(' ', Enumerable.Range(0, (key.Length + 3) / 4).Select(i => key.Substring(i * 4, Math.Min(4, key.Length - i * 4)))).ToLowerInvariant();
}
