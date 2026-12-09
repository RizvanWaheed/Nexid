using Microsoft.Extensions.Logging;
using Nexid.Auth.Clients;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Otp.Application.Services;

/// <summary>
/// Reaches a user about a client's backchannel authentication request (CIBA), on the OAuth service's behalf: push to
/// the phones registered for push approval, an e-mail to the confirmed address, a text to the phone confirmed for SMS
/// codes. E-mail and SMS carry a link to My Account › Agent approvals, where the user answers signed in. Each channel is
/// skipped when the organisation has it off, data residency forbids its processor, or the user has nothing registered.
/// </summary>
public sealed class ApprovalService(IDirectoryClientClientContracts directory, ITenantDirectoryTenancy tenants, ITenantContextTenancy tenantContext,
    PushService push, OtpFactorService factors, OtpDeliveryService delivery, ILogger<ApprovalService> logger)
{
    public async Task<ApprovalNotifyResultContracts> NotifyAsync(ApprovalNotifyRequestContracts request, CancellationToken ct)
    {
        var user = await directory.GetUserAsync(request.UserId, ct);
        if (user is null || user.Status != UserStatusDomain.Active) return new ApprovalNotifyResultContracts(0, false, false);
        var tenant = await tenants.GetByIdAsync(user.TenantId, ct);
        if (tenant is not { Status: TenantStatusDomain.Active }) return new ApprovalNotifyResultContracts(0, false, false);
        tenantContext.Set(tenant);

        var devices = 0;
        if (request.Push)
            devices = await Try(() => push.StartApprovalAsync(user.Id, tenant, request.RequestId,
                new ApprovalContextContracts(request.ClientName, request.BindingMessage, request.Scopes), request.ExpiresAt, ct), 0, "push");

        var emailed = false;
        if (request.Email && user is { EmailConfirmed: true, Email: { Length: > 0 } } && delivery.EmailAvailable(tenant))
            emailed = await Try(async () =>
            {
                await delivery.SendApprovalEmailAsync(user, tenant, request.ClientName, request.BindingMessage, request.Link, ct);
                return true;
            }, false, "e-mail");

        var texted = false;
        if (request.Sms && delivery.SmsAvailable(tenant) && await factors.FindAsync(user.Id, OtpChannel.Sms, ct) is { } factor && factors.PhoneOf(factor) is { } phone)
            texted = await Try(async () =>
            {
                await delivery.SendApprovalSmsAsync(phone, tenant, request.ClientName, request.Link, user.Locale, ct);
                return true;
            }, false, "SMS");

        return new ApprovalNotifyResultContracts(devices, emailed, texted);
    }

    /// <summary>One channel failing does not stop the others: the user can still answer in My Account.</summary>
    private async Task<T> Try<T>(Func<Task<T>> action, T fallback, string channel)
    {
        try
        {
            return await action();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not send a backchannel authentication approval by {Channel}", channel);
            return fallback;
        }
    }
}
