using Nexid.Auth;
using Nexid.Auth.Clients;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Nexid.Auth.Auditing;
using Nexid.Auth.Otp.Application.Abstractions;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Options;
using Nexid.Auth.Otp.Domain;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Otp.Application.Services;

/// <summary>
/// Push approval. The signed-in user registers a phone with a short-lived activation code (QR); the phone keeps a P-256
/// key. At sign-in the browser starts a challenge and shows a two-digit number; the phone (woken by a notification or
/// polling) shows the request and, with number matching, three numbers to pick from; its answer is signed. The browser
/// polls and receives the second-factor assertion once the request is approved.
/// </summary>
public sealed class PushService(IOtpDbContextAbstractions db, IOptions<OtpSettingsOptions> options, IOptions<NexidOptions> nexid, ISecretProtectorSecurity secrets,
    IPushNotifierAbstractions notifier, OtpFactorService factors, IClientContextAbstractions client, IInternalJsonClientClientContracts services,
    IAuditPublisherAuditing audit, TimeProvider time)
{
    public bool Available(TenantInfoTenancy tenant) =>
        notifier.Enabled && ResidencyGuardTenancy.MayUseProcessor(nexid.Value.Residency, tenant, "push");

    // ------------------------------------------------------------ registration (account)
    public async Task<PushActivationResponseContracts> CreateActivationAsync(Guid userId, TenantInfoTenancy tenant, CancellationToken ct)
    {
        if (!tenant.SignInMethods.PushMfa || !Available(tenant)) throw new ForbiddenExceptionDomain("Push approval is not available for this organisation.");
        var now = time.GetUtcNow();
        var code = OtpCodeServices.NewActivationCode();
        var expires = now + options.Value.Push.ActivationLifetime;
        await db.Activations.Where(a => a.UserId == userId && a.ConsumedAt == null).ExecuteDeleteAsync(ct);
        db.Activations.Add(new PushActivation { UserId = userId, TenantId = tenant.Id, CodeHash = OtpCodeServices.HashToken(code), CreatedAt = now, ExpiresAt = expires });
        await db.SaveChangesAsync(ct);
        var origin = nexid.Value.PublicOrigin.TrimEnd('/');
        var uri = $"nexid-push://activate?origin={Uri.EscapeDataString(origin)}&tenant={Uri.EscapeDataString(tenant.Slug)}&code={code}";
        return new PushActivationResponseContracts(code, expires, origin, tenant.Slug, uri);
    }

    public async Task<PushDevice> ActivateAsync(DeviceActivateRequestContracts req, TenantInfoTenancy tenant, CancellationToken ct)
    {
        if (!tenant.SignInMethods.PushMfa || !Available(tenant)) throw new ForbiddenExceptionDomain("Push approval is not available for this organisation.");
        if (!DeviceSignatureServices.IsValidPublicKey(req.PublicKey)) throw new DomainValidationExceptionDomain("The public key must be a P-256 key (SubjectPublicKeyInfo, base64).");
        var name = (req.Name ?? string.Empty).Trim();
        if (name.Length is 0 or > 100) throw new DomainValidationExceptionDomain("Give the device a name (up to 100 characters).");
        var platform = (req.Platform ?? string.Empty).Trim().ToLowerInvariant() switch { "android" => "android", "ios" => "ios", _ => "other" };

        var now = time.GetUtcNow();
        var hash = OtpCodeServices.HashToken((req.Code ?? string.Empty).Trim().ToUpperInvariant());
        var activation = await db.Activations.FirstOrDefaultAsync(a => a.CodeHash == hash, ct);
        if (activation is null || activation.ConsumedAt is not null || activation.ExpiresAt <= now)
            throw new UnauthorizedExceptionDomain("The activation code is invalid or expired. Create a new one in your security settings.", "invalid_activation");
        activation.ConsumedAt = now;

        var first = !await db.Devices.AnyAsync(d => d.UserId == activation.UserId, ct);
        var device = new PushDevice
        {
            UserId = activation.UserId, TenantId = activation.TenantId, Name = name, Platform = platform, PublicKey = req.PublicKey.Trim(),
            PushTokenProtected = string.IsNullOrWhiteSpace(req.PushToken) ? null : secrets.Protect(req.PushToken.Trim()), CreatedAt = now,
        };
        db.Devices.Add(device);
        factors.DeviceAdded(activation.UserId, activation.TenantId, first);
        await db.SaveChangesAsync(ct);
        return device;
    }

    public async Task RemoveDeviceAsync(Guid userId, Guid deviceId, CancellationToken ct)
    {
        var device = await db.Devices.FirstOrDefaultAsync(d => d.Id == deviceId && d.UserId == userId, ct) ?? throw new NotFoundExceptionDomain("Device");
        db.Devices.Remove(device);
        var last = !await db.Devices.AnyAsync(d => d.UserId == userId && d.Id != deviceId, ct);
        factors.DeviceRemoved(userId, device.TenantId, last, "user");
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<PushDeviceViewContracts>> DevicesAsync(Guid userId, CancellationToken ct) =>
        await db.Devices.AsNoTracking().Where(d => d.UserId == userId).OrderBy(d => d.CreatedAt)
            .Select(d => new PushDeviceViewContracts(d.Id, d.Name, d.Platform, d.CreatedAt, d.LastUsedAt)).ToListAsync(ct);

    // ------------------------------------------------------------ sign-in (browser)
    public async Task<PushStartResponseContracts> StartAsync(PendingSignInSecurity pending, TenantInfoTenancy tenant, CancellationToken ct)
    {
        if (!tenant.SignInMethods.PushMfa || !Available(tenant)) throw new ForbiddenExceptionDomain("Push approval is not available for this organisation.");
        var devices = await db.Devices.Where(d => d.UserId == pending.UserId).ToListAsync(ct);
        if (devices.Count == 0) throw new DomainValidationExceptionDomain("No phone is registered for push approval.");
        var now = time.GetUtcNow();
        await db.PushChallenges.Where(c => c.UserId == pending.UserId && c.Status == PushChallengeStatus.Pending && c.Kind == PushChallenge.KindSignIn)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, PushChallengeStatus.Expired), ct);

        var challenge = new PushChallenge
        {
            UserId = pending.UserId, TenantId = pending.TenantId, PendingId = pending.PendingId, Number = RandomNumberGenerator.GetInt32(10, 100),
            NumberMatching = tenant.SignInMethods.PushNumberMatching, Status = PushChallengeStatus.Pending, CreatedAt = now,
            ExpiresAt = now + options.Value.Push.ApprovalLifetime, IpAddress = Truncate(client.IpAddress, 64), UserAgent = Truncate(client.UserAgent, 256),
        };
        db.PushChallenges.Add(challenge);
        await db.SaveChangesAsync(ct);
        foreach (var device in devices)
            await notifier.NotifyAsync(device, secrets.Unprotect(device.PushTokenProtected), challenge.Id, tenant.Slug, ct);
        return new PushStartResponseContracts(challenge.Id, challenge.NumberMatching ? challenge.Number : null, challenge.ExpiresAt, devices.Count);
    }

    /// <summary>The challenge's state; an approval is handed out once (the caller turns it into an assertion).</summary>
    public async Task<PushChallengeStatus> StatusAsync(PendingSignInSecurity pending, Guid challengeId, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var challenge = await db.PushChallenges.FirstOrDefaultAsync(c => c.Id == challengeId && c.UserId == pending.UserId && c.PendingId == pending.PendingId
                                                                         && c.Kind == PushChallenge.KindSignIn, ct)
                        ?? throw new NotFoundExceptionDomain("Push request");
        if (challenge.Status == PushChallengeStatus.Pending && challenge.ExpiresAt <= now)
        {
            challenge.Status = PushChallengeStatus.Expired;
            await db.SaveChangesAsync(ct);
        }
        if (challenge.Status != PushChallengeStatus.Approved) return challenge.Status;
        if (challenge.RedeemedAt is not null) return PushChallengeStatus.Expired;
        challenge.RedeemedAt = now;
        await db.SaveChangesAsync(ct);
        return PushChallengeStatus.Approved;
    }

    // ------------------------------------------------------------ backchannel authentication (CIBA, from the OAuth service)
    /// <summary>
    /// Asks the user's phones to approve a client's request. No number matching: the user compares the binding message
    /// with what the application shows. Returns the number of phones notified (0: none registered or push unavailable).
    /// </summary>
    public async Task<int> StartApprovalAsync(Guid userId, TenantInfoTenancy tenant, Guid requestId, ApprovalContextContracts context, DateTimeOffset expiresAt, CancellationToken ct)
    {
        if (!tenant.SignInMethods.PushMfa || !Available(tenant)) return 0;
        var devices = await db.Devices.Where(d => d.UserId == userId).ToListAsync(ct);
        if (devices.Count == 0) return 0;
        var challenge = new PushChallenge
        {
            UserId = userId, TenantId = tenant.Id, PendingId = Guid.Empty, Kind = PushChallenge.KindCiba, ExternalId = requestId, Context = context.ToJson(),
            Number = 0, NumberMatching = false, Status = PushChallengeStatus.Pending, CreatedAt = time.GetUtcNow(), ExpiresAt = expiresAt,
        };
        db.PushChallenges.Add(challenge);
        await db.SaveChangesAsync(ct);
        foreach (var device in devices)
            await notifier.NotifyAsync(device, secrets.Unprotect(device.PushTokenProtected), challenge.Id, tenant.Slug, ct);
        return devices.Count;
    }

    // ------------------------------------------------------------ phone (device-signed)
    public async Task<IReadOnlyList<DeviceChallengeViewContracts>> PendingForDeviceAsync(Guid deviceId, long timestamp, string? signature, TenantInfoTenancy tenant, CancellationToken ct)
    {
        var device = await AuthenticateAsync(deviceId, timestamp, DeviceSignatureServices.ChallengesMessage(deviceId, timestamp), signature, ct);
        var now = time.GetUtcNow();
        var pending = await db.PushChallenges.AsNoTracking()
            .Where(c => c.UserId == device.UserId && c.Status == PushChallengeStatus.Pending && c.ExpiresAt > now)
            .OrderByDescending(c => c.CreatedAt).Take(5).ToListAsync(ct);
        await db.SaveChangesAsync(ct);
        return pending.Select(c =>
        {
            var context = c.Kind == PushChallenge.KindCiba ? ApprovalContextContracts.Parse(c.Context) : null;
            return new DeviceChallengeViewContracts(c.Id, c.NumberMatching ? Choices(c) : null, c.IpAddress, c.UserAgent, tenant.Name, c.CreatedAt, c.ExpiresAt,
                c.Kind, context?.Client, context?.BindingMessage, context?.Scopes);
        }).ToList();
    }

    public async Task RespondAsync(Guid challengeId, DeviceRespondRequestContracts req, CancellationToken ct)
    {
        var message = DeviceSignatureServices.RespondMessage(challengeId, req.DeviceId, req.Approve, req.Number, req.Timestamp);
        var device = await AuthenticateAsync(req.DeviceId, req.Timestamp, message, req.Signature, ct);
        var now = time.GetUtcNow();
        var challenge = await db.PushChallenges.FirstOrDefaultAsync(c => c.Id == challengeId && c.UserId == device.UserId, ct)
                        ?? throw new NotFoundExceptionDomain("Push request");
        if (challenge.Status != PushChallengeStatus.Pending || challenge.ExpiresAt <= now)
            throw new ConflictExceptionDomain("This request was already answered or has expired.");

        var matched = !challenge.NumberMatching || req.Number == challenge.Number;
        if (challenge.Kind == PushChallenge.KindCiba && challenge.ExternalId is { } requestId)
        {
            // The OAuth service owns the request: it records the answer, or says it was answered elsewhere or expired.
            var answer = await services.PostAsync(ServiceNames.OAuth, $"/internal/oauth/ciba/{requestId}/decision",
                new { userId = device.UserId, approve = req.Approve, via = "push" }, ct);
            if (answer is not { } json || !json.TryGetProperty("ok", out var ok) || !ok.GetBoolean())
            {
                challenge.Status = PushChallengeStatus.Expired;
                await db.SaveChangesAsync(ct);
                throw new ConflictExceptionDomain("This request was already answered or has expired.");
            }
        }
        challenge.Status = req.Approve && matched ? PushChallengeStatus.Approved : PushChallengeStatus.Denied;
        challenge.RespondedAt = now;
        challenge.DeviceId = device.Id;
        device.LastUsedAt = now;
        var prefix = challenge.Kind == PushChallenge.KindCiba ? "user.ciba.push_" : "user.mfa.push_";
        audit.Enqueue(new AuditEntryAuditing(challenge.Status == PushChallengeStatus.Approved ? prefix + "approved" : prefix + "denied",
            challenge.Status == PushChallengeStatus.Approved ? AuditOutcomeDomain.Success : AuditOutcomeDomain.Failure)
        {
            TenantId = challenge.TenantId, ActorType = "user", ActorId = device.UserId.ToString(), TargetType = "user", TargetId = device.UserId.ToString(),
            Data = new { deviceId = device.Id, reason = req.Approve && !matched ? "number_mismatch" : req.Approve ? null : "denied", requestId = challenge.ExternalId },
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateTokenAsync(Guid deviceId, DeviceTokenRequestContracts req, CancellationToken ct)
    {
        var device = await AuthenticateAsync(deviceId, req.Timestamp, DeviceSignatureServices.TokenMessage(deviceId, req.PushToken, req.Timestamp), req.Signature, ct);
        device.PushTokenProtected = string.IsNullOrWhiteSpace(req.PushToken) ? null : secrets.Protect(req.PushToken.Trim());
        await db.SaveChangesAsync(ct);
    }

    private async Task<PushDevice> AuthenticateAsync(Guid deviceId, long timestamp, string message, string? signature, CancellationToken ct)
    {
        var device = await db.Devices.FirstOrDefaultAsync(d => d.Id == deviceId, ct);
        if (device is null || !DeviceSignatureServices.Verify(device.PublicKey, message, signature)
            || !DeviceSignatureServices.IsFresh(timestamp, device.LastTimestamp, time.GetUtcNow(), options.Value.Push.ClockSkew))
            throw new UnauthorizedExceptionDomain("The device signature is not valid.", "invalid_device_signature");
        device.LastTimestamp = timestamp;
        return device;
    }

    /// <summary>The right number and two decoys, in an order that stays the same for this challenge.</summary>
    internal static IReadOnlyList<int> Choices(PushChallenge c)
    {
        var random = new Random(BitConverter.ToInt32(c.Id.ToByteArray(), 8));
        var set = new List<int> { c.Number };
        while (set.Count < 3)
        {
            var n = random.Next(10, 100);
            if (!set.Contains(n)) set.Add(n);
        }
        return set.OrderBy(_ => random.Next()).ToList();
    }

    private static string? Truncate(string? s, int max) => s is null ? null : s.Length <= max ? s : s[..max];
}
