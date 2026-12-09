using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Otp.Application.Abstractions;
using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Services;
using Nexid.Auth.Otp.Domain;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Otp.Application.Features.Public.OtpSignIn;

/// <summary>Handles <see cref="StartEmailCommandOtpSignIn"/> (POST <c>/api/auth/otp/email/start</c>: Passwordless: e-mail a sign-in link or code.)</summary>
public sealed class StartEmailCommandHandlerOtpSignIn(ITenantContextTenancy tc, IDirectoryClientClientContracts directory, IInternalJsonClientClientContracts internalApi, IOtpDbContextAbstractions db, OtpChallengeService challenges, OtpDeliveryService delivery, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<StartEmailCommandOtpSignIn, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(StartEmailCommandOtpSignIn command, CancellationToken ct)
    {
        var req = command.Req;
        var tenant = tc.Require();
        var link = string.Equals(req.Mode, "link", StringComparison.OrdinalIgnoreCase);
        if (link ? !tenant.SignInMethods.MagicLinks : !tenant.SignInMethods.EmailCodes)
            return OutcomeCqrs.Problem(403, "method_not_allowed", "This sign-in method is not available.");
        if (!delivery.EmailAvailable(tenant)) return OutcomeCqrs.Problem(403, "transfer_restricted", "This sign-in method is not available.");
        var login = req.Login?.Trim();
        if (string.IsNullOrEmpty(login) || login.Length > 256) return OutcomeCqrs.Problem(400, "validation_failed", "Enter your e-mail address.");

        // Unknown, inactive, unconfirmed and SSO-only accounts get the same answer; nothing is sent to them.
        var user = await directory.LookupAsync(login, ct);
        var usable = user is { Status: UserStatusDomain.Active, EmailConfirmed: true, Email: not null }
                     && !await SsoRequiredAsync(internalApi, user.Email!, ct);
        var secret = OtpCodeServices.NewToken();
        var (challenge, code, token) = await challenges.IssueAsync(usable ? user!.Id : null, null, OtpChannel.Email, OtpPurpose.SignIn, link, secret, null, req.ReturnUrl, ct);
        if (usable)
        {
            if (link) await delivery.SendMagicLinkAsync(user!, tenant, token!, req.Locale, ct);
            else await delivery.SendCodeEmailAsync(user!, tenant, code, req.Locale, ct);
            audit.Enqueue(new AuditEntryAuditing(link ? "user.login.link_sent" : "user.login.code_sent")
            {
                ActorType = "user", ActorId = user!.Id.ToString(), TargetType = "user", TargetId = user.Id.ToString(),
            });
        }
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.Ok(new EmailStartResponseContracts(challenge.Id, secret, challenges.ResendAfterSeconds));
    }

    /// <summary>Users of an e-mail domain routed to the company identity provider with "SSO only" must use it.</summary>
    internal static async Task<bool> SsoRequiredAsync(IInternalJsonClientClientContracts internalApi, string email, CancellationToken ct)
    {
        var match = await internalApi.GetAsync(ServiceNames.Tenant, $"internal/domain-routes/match?email={Uri.EscapeDataString(email)}", ct);
        return match is { ValueKind: System.Text.Json.JsonValueKind.Object } m && m.TryGetProperty("forceSso", out var force) && force.GetBoolean();
    }
}
