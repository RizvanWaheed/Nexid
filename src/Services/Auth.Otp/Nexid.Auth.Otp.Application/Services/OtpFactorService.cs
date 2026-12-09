using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Otp.Application.Abstractions;
using Nexid.Auth.Otp.Domain;
using Nexid.Auth.Security;

namespace Nexid.Auth.Otp.Application.Services;

/// <summary>
/// The user's e-mail, SMS and push second factors. Each change is published (<c>FactorEnrolled</c>/<c>FactorRemoved</c>
/// with method <c>email</c>, <c>sms</c> or <c>push</c>) so the Session service can offer it, and audited.
/// </summary>
public sealed class OtpFactorService(IOtpDbContextAbstractions db, ISecretProtectorSecurity secrets, IEventPublisherMessaging events, IAuditPublisherAuditing audit, TimeProvider time)
{
    public const string EmailMethod = "email";
    public const string SmsMethod = "sms";
    public const string PushMethod = "push";

    public Task<OtpFactor?> FindAsync(Guid userId, OtpChannel channel, CancellationToken ct) =>
        db.Factors.FirstOrDefaultAsync(f => f.UserId == userId && f.Channel == channel, ct);

    public async Task EnableEmailAsync(Guid userId, Guid tenantId, CancellationToken ct)
    {
        if (await FindAsync(userId, OtpChannel.Email, ct) is not null) return;
        db.Factors.Add(new OtpFactor { UserId = userId, TenantId = tenantId, Channel = OtpChannel.Email, CreatedAt = time.GetUtcNow() });
        Enrolled(userId, tenantId, EmailMethod);
        await db.SaveChangesAsync(ct);
    }

    public async Task SetPhoneAsync(Guid userId, Guid tenantId, string e164, CancellationToken ct)
    {
        var factor = await FindAsync(userId, OtpChannel.Sms, ct);
        if (factor is null)
        {
            factor = new OtpFactor { UserId = userId, TenantId = tenantId, Channel = OtpChannel.Sms, CreatedAt = time.GetUtcNow() };
            db.Factors.Add(factor);
            Enrolled(userId, tenantId, SmsMethod);
        }
        else
        {
            audit.Enqueue(new AuditEntryAuditing("user.mfa.phone_changed") { TargetType = "user", TargetId = userId.ToString() });
        }
        factor.DestinationProtected = secrets.Protect(e164);
        factor.DestinationHint = OtpCodeServices.MaskPhone(e164);
        await db.SaveChangesAsync(ct);
    }

    public string? PhoneOf(OtpFactor factor) => secrets.Unprotect(factor.DestinationProtected);

    public async Task RemoveAsync(Guid userId, OtpChannel channel, string reason, CancellationToken ct)
    {
        var factor = await FindAsync(userId, channel, ct);
        if (factor is null) return;
        db.Factors.Remove(factor);
        Removed(userId, factor.TenantId, channel == OtpChannel.Email ? EmailMethod : SmsMethod, reason);
        await db.SaveChangesAsync(ct);
    }

    public void DeviceAdded(Guid userId, Guid tenantId, bool first)
    {
        if (first) Enrolled(userId, tenantId, PushMethod);
        else audit.Enqueue(new AuditEntryAuditing("user.mfa.push_device_added") { TenantId = tenantId, TargetType = "user", TargetId = userId.ToString() });
    }

    public void DeviceRemoved(Guid userId, Guid tenantId, bool last, string reason)
    {
        if (last) Removed(userId, tenantId, PushMethod, reason);
        else audit.Enqueue(new AuditEntryAuditing("user.mfa.push_device_removed") { TenantId = tenantId, TargetType = "user", TargetId = userId.ToString(), Data = new { reason } });
    }

    /// <summary>Removes every e-mail, SMS and push factor of the user (MFA reset by an administrator, account erasure).</summary>
    public async Task RemoveAllAsync(Guid userId, string reason, CancellationToken ct)
    {
        var factors = await db.Factors.IgnoreQueryFilters().Where(f => f.UserId == userId).ToListAsync(ct);
        var devices = await db.Devices.IgnoreQueryFilters().Where(d => d.UserId == userId).ToListAsync(ct);
        foreach (var f in factors) Removed(userId, f.TenantId, f.Channel == OtpChannel.Email ? EmailMethod : SmsMethod, reason);
        if (devices.Count > 0) Removed(userId, devices[0].TenantId, PushMethod, reason);
        db.Factors.RemoveRange(factors);
        db.Devices.RemoveRange(devices);
        await db.Challenges.IgnoreQueryFilters().Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);
        await db.PushChallenges.IgnoreQueryFilters().Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);
        await db.Activations.IgnoreQueryFilters().Where(a => a.UserId == userId).ExecuteDeleteAsync(ct);
        await db.SaveChangesAsync(ct);
    }

    private void Enrolled(Guid userId, Guid tenantId, string method)
    {
        events.Enqueue(new FactorEnrolledEvents(userId, method) { TenantId = tenantId });
        audit.Enqueue(new AuditEntryAuditing("user.mfa.enrolled") { TenantId = tenantId, TargetType = "user", TargetId = userId.ToString(), Data = new { method } });
    }

    private void Removed(Guid userId, Guid tenantId, string method, string reason)
    {
        events.Enqueue(new FactorRemovedEvents(userId, method) { TenantId = tenantId });
        audit.Enqueue(new AuditEntryAuditing("user.mfa.removed") { TenantId = tenantId, TargetType = "user", TargetId = userId.ToString(), Data = new { method, reason } });
    }
}
