using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.SharedKernel;
using Nexid.Protocol.OAuth.Application.Abstractions;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Options;
using Nexid.Protocol.OAuth.Domain;

namespace Nexid.Protocol.OAuth.Application.Services;

/// <summary>
/// OpenID Connect Client-Initiated Backchannel Authentication (CIBA Core 1.0). A confidential client — typically an AI
/// agent acting for a user — posts to <c>/connect/ciba</c> naming the user (<c>login_hint</c> or <c>id_token_hint</c>);
/// Nexid asks the user out of band (push to their phones, an e-mail or SMS link, My Account › Agent approvals), and the client
/// collects the tokens at the token endpoint (poll), or when Nexid pings it (ping).
/// <para>
/// A hint that matches nobody gets the same answer as one that does, and the request simply expires: the endpoint cannot
/// be used to find out who has an account. Users can require their own <c>user_code</c> from clients configured for it.
/// </para>
/// </summary>
public sealed class CibaService(IOAuthDbContextAbstractions db, IClientRegistrationStoreAbstractions store, IAppRegistryClientClientContracts apps,
    IDirectoryClientClientContracts directory, ITenantContextTenancy tenantContext, ITenantDirectoryTenancy tenants, ApiResourceService resources,
    IIdTokenHintValidatorAbstractions idTokens, ICibaNotifierAbstractions notifier, ISecretProtectorSecurity secrets, IOptions<CibaOptions> options,
    IOptions<NexidOptions> nexid, IAuditPublisherAuditing audit, TimeProvider time, ILogger<CibaService> logger)
{
    // ── Backchannel authentication endpoint ──────────────────────────────────────────────────────────────────────────

    public async Task<ProtocolResultContracts> AuthenticateAsync(CibaAuthenticationRequestContracts request, bool basicAuth, CancellationToken ct)
    {
        var settings = options.Value;
        if (!settings.Enabled) return ProtocolResultContracts.Error(400, "invalid_request", "Backchannel authentication is not available on this server.");

        // Client authentication (client_secret_basic or client_secret_post).
        if (string.IsNullOrEmpty(request.ClientId) || string.IsNullOrEmpty(request.ClientSecret)
            || !await store.AuthenticateAsync(request.ClientId, request.ClientSecret, ct))
            return ProtocolResultContracts.Error(401, "invalid_client", "Client authentication failed.", basicAuth ? "Basic realm=\"nexid\"" : null);
        var client = await db.Clients.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(c => c.ClientId == request.ClientId, ct);
        if (client is null || await tenants.GetByIdAsync(client.TenantId, ct) is not { Status: TenantStatusDomain.Active } tenant)
            return ProtocolResultContracts.Error(401, "invalid_client", "Client authentication failed.", basicAuth ? "Basic realm=\"nexid\"" : null);
        tenantContext.Set(tenant);
        if (!client.Ciba || !client.IsConfidential)
            return ProtocolResultContracts.Error(400, "unauthorized_client", "This client is not allowed to use backchannel authentication.");
        if ((await apps.GetAsync(client.ApplicationId, ct))?.Enabled != true)
            return ProtocolResultContracts.Error(400, "unauthorized_client", "The application is not available.");
        var policy = await PolicyAsync(tenant.Id, ct);
        if (!policy.Enabled)
            return ProtocolResultContracts.Error(400, "unauthorized_client", "This organisation does not accept backchannel authentication requests.");

        if (!string.IsNullOrEmpty(request.Request))
            return ProtocolResultContracts.Error(400, "invalid_request", "Signed authentication requests (request) are not supported; send the parameters directly.");

        // Scopes and the API resource (RFC 8707): only what the client is allowed, one resource per request.
        var scopes = (request.Scope ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal).ToList();
        if (!scopes.Contains("openid")) return ProtocolResultContracts.Error(400, "invalid_scope", "The openid scope is required.");
        var (permittedScopes, permittedResources) = await store.PermittedAsync(client.ClientId, ct);
        if (scopes.FirstOrDefault(s => !permittedScopes.Contains(s)) is { } refused)
            return ProtocolResultContracts.Error(400, "invalid_scope", $"The client may not request the scope '{refused}'.");
        string? resource = null;
        if (request.Resources.Count > 1) return ProtocolResultContracts.Error(400, "invalid_target", "Ask for one resource per request: each access token has a single audience.");
        if (request.Resources.Count == 1)
        {
            resource = ResourceIndicatorDomain.Normalize(request.Resources[0]);
            if (resource is null || !permittedResources.ContainsKey(resource))
                return ProtocolResultContracts.Error(400, "invalid_target", "The client may not request tokens for this resource.");
        }

        // The user: exactly one hint.
        var hints = new[] { request.LoginHint, request.IdTokenHint, request.LoginHintToken }.Count(h => !string.IsNullOrEmpty(h));
        if (hints != 1) return ProtocolResultContracts.Error(400, "invalid_request", "Send exactly one of login_hint and id_token_hint.");
        if (!string.IsNullOrEmpty(request.LoginHintToken))
            return ProtocolResultContracts.Error(400, "invalid_request", "login_hint_token is not supported; send login_hint or id_token_hint.");
        UserDtoContracts? user = null;
        if (!string.IsNullOrEmpty(request.IdTokenHint))
        {
            var subject = await idTokens.SubjectAsync(request.IdTokenHint, client.ClientId, ct);
            if (!Guid.TryParse(subject, out var userId)) return ProtocolResultContracts.Error(400, "invalid_request", "The id_token_hint is not valid for this client.");
            user = await directory.GetUserAsync(userId, ct);
        }
        else if (request.LoginHint!.Trim() is { Length: > 0 and <= 320 } login)
        {
            user = await directory.LookupAsync(login, ct);
        }
        if (user is not null && (user.TenantId != tenant.Id || user.Status != UserStatusDomain.Active || user.Pseudonymized)) user = null;

        // What the user will compare with the agent's screen.
        var binding = string.IsNullOrWhiteSpace(request.BindingMessage) ? null : request.BindingMessage.Trim();
        if (!CibaRules.IsValidBindingMessage(binding))
            return ProtocolResultContracts.Error(400, "invalid_binding_message", $"The binding_message is 1 to {CibaRules.MaxBindingMessage} characters of plain text.");
        if (binding is null && policy.RequireBindingMessage)
            return ProtocolResultContracts.Error(400, "invalid_binding_message", "This organisation requires a binding_message.");

        // The user's own code, when this client must send it. Same answer whether the user exists or not.
        if (client.CibaUserCode)
        {
            if (string.IsNullOrEmpty(request.UserCode)) return ProtocolResultContracts.Error(400, "missing_user_code", "This client must send the user's user_code.");
            var stored = user is null ? null : await db.CibaUserCodes.AsNoTracking().FirstOrDefaultAsync(c => c.UserId == user.Id, ct);
            if (stored is null || !VerifyCode(request.UserCode, stored.CodeHash))
                return ProtocolResultContracts.Error(400, "invalid_user_code", "The user_code is not valid.");
        }

        int? requested = null;
        if (!string.IsNullOrEmpty(request.RequestedExpiry))
        {
            if (!int.TryParse(request.RequestedExpiry, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) || seconds <= 0)
                return ProtocolResultContracts.Error(400, "invalid_request", "requested_expiry is a positive number of seconds.");
            requested = seconds;
        }
        var ping = client.CibaDeliveryMode == CibaRules.ModePing;
        if (ping && (string.IsNullOrEmpty(request.ClientNotificationToken) || request.ClientNotificationToken.Length > 1024))
            return ProtocolResultContracts.Error(400, "invalid_request", "This client uses ping delivery: send a client_notification_token (up to 1024 characters).");

        var now = time.GetUtcNow();
        var authReqId = "nxc_" + SecretGeneratorSecurity.Generate(32);
        var expiry = CibaRules.Expiry(requested, policy.DefaultExpirySeconds, settings.MaxExpiry);
        var entry = new CibaRequest
        {
            TenantId = tenant.Id, AuthReqIdHash = Hash(authReqId), ClientId = client.ClientId, ApplicationId = client.ApplicationId, UserId = user?.Id, Scopes = scopes,
            Resource = resource, BindingMessage = binding, AcrValues = Truncate(request.AcrValues, 256),
            DeliveryMode = ping ? CibaRules.ModePing : CibaRules.ModePoll,
            NotificationTokenProtected = ping ? secrets.Protect(request.ClientNotificationToken) : null,
            AuthReqIdProtected = ping ? secrets.Protect(authReqId) : null,
            CreatedAt = now, ExpiresAt = now + expiry, Interval = Math.Clamp(settings.Interval, 1, 60),
        };

        // A user already asked several times is not asked again until they answer: the request is accepted and expires.
        var throttled = user is not null && await db.CibaRequests.CountAsync(r => r.UserId == user.Id && r.Status == CibaRules.StatusPending && r.ExpiresAt > now, ct)
            >= Math.Max(1, settings.MaxPendingPerUser);
        db.CibaRequests.Add(entry);
        await db.SaveChangesAsync(ct);

        CibaNotifyResultContracts? reached = null;
        if (user is not null && !throttled)
        {
            var app = await apps.GetAsync(client.ApplicationId, ct);
            var link = $"{Origin}/account/agent-approvals?request={entry.Id}&tenant={Uri.EscapeDataString(tenant.Slug)}";
            try
            {
                reached = await notifier.NotifyUserAsync(new CibaNotifyRequestContracts(user.Id, entry.Id, app?.DisplayName ?? client.ClientId, binding,
                    await ScopeLabelsAsync(scopes, resource, tenant, ct), entry.ExpiresAt, policy.Push, policy.Email && user.EmailConfirmed, policy.Sms, link), ct);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                // The request stands: the user can still answer in My Account.
                logger.LogWarning(ex, "Could not reach user {UserId} about backchannel authentication request {RequestId}", user.Id, entry.Id);
            }
        }

        await audit.RecordAsync(new AuditEntryAuditing("oauth.ciba.requested")
        {
            TenantId = tenant.Id, ActorType = "client", ActorId = client.ClientId, TargetType = "user", TargetId = user?.Id.ToString(),
            Data = new
            {
                requestId = entry.Id, scopes, resource, bindingMessage = binding, mode = entry.DeliveryMode, expiresIn = (int)expiry.TotalSeconds,
                userFound = user is not null, throttled, push = reached?.PushDevices ?? 0, email = reached?.Email ?? false, sms = reached?.Sms ?? false,
            },
        }, ct);

        return new ProtocolResultContracts(200, new Dictionary<string, object>
        {
            ["auth_req_id"] = authReqId,
            ["expires_in"] = (int)expiry.TotalSeconds,
            ["interval"] = entry.Interval,
        });
    }

    // ── Token endpoint ───────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Outcome of a CIBA token request: an error (with the interval to keep to), or the approved request.</summary>
    public sealed record Redemption(string? Error, string? Description, CibaRequest? Approved);

    public async Task<Redemption> RedeemAsync(string clientId, string? authReqId, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(authReqId)) return new Redemption("invalid_request", "auth_req_id is required.", null);
        var hash = Hash(authReqId);
        var entry = await db.CibaRequests.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.AuthReqIdHash == hash, ct);
        if (entry is null || entry.ClientId != clientId) return new Redemption("invalid_grant", "The auth_req_id is not valid.", null);

        var now = time.GetUtcNow();
        if (entry.Status == CibaRules.StatusPending && entry.ExpiresAt <= now) entry.Status = CibaRules.StatusExpired;
        Redemption result;
        switch (entry.Status)
        {
            case CibaRules.StatusPending:
                var (error, interval) = CibaRules.Pending(entry.LastPolledAt, entry.Interval, now);
                entry.Interval = interval;
                result = new Redemption(error, error == "slow_down" ? $"Wait {interval} seconds between requests." : "The user has not answered yet.", null);
                break;
            case CibaRules.StatusDenied:
                result = new Redemption("access_denied", "The user denied the request.", null);
                break;
            case CibaRules.StatusExpired:
                result = new Redemption("expired_token", "The request expired before the user answered.", null);
                break;
            case CibaRules.StatusApproved:
                entry.Status = CibaRules.StatusRedeemed;
                entry.RedeemedAt = now;
                result = new Redemption(null, null, entry);
                break;
            default:
                result = new Redemption("invalid_grant", "The tokens for this request were already issued.", null);
                break;
        }
        entry.LastPolledAt = now;
        await db.SaveChangesAsync(ct);
        return result;
    }

    // ── The user's answer ────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Requests waiting for the signed-in user (My Account › Agent approvals).</summary>
    public async Task<IReadOnlyList<CibaApprovalViewContracts>> PendingAsync(Guid userId, CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        if (!(await PolicyAsync(tenant.Id, ct)).Account) return [];
        var now = time.GetUtcNow();
        var pending = await db.CibaRequests.AsNoTracking().Where(r => r.UserId == userId && r.Status == CibaRules.StatusPending && r.ExpiresAt > now)
            .OrderByDescending(r => r.CreatedAt).Take(20).ToListAsync(ct);
        var list = new List<CibaApprovalViewContracts>();
        var catalog = pending.Any(p => p.Resource is not null) ? await resources.CatalogAsync(tenant.Id, tenant.Slug, ct) : null;
        foreach (var r in pending)
        {
            var app = await apps.GetAsync(r.ApplicationId, ct);
            list.Add(new CibaApprovalViewContracts(r.Id, app?.DisplayName ?? r.ClientId, app?.LogoUrl, r.BindingMessage, r.Scopes,
                r.Resource is { } res && catalog is not null && catalog.TryGetValue(res, out var e) ? e.Name : r.Resource, r.CreatedAt, r.ExpiresAt));
        }
        return list;
    }

    /// <summary>An answer given in My Account, with the session's authentication methods.</summary>
    public async Task DecideByUserAsync(Guid requestId, Guid userId, bool approve, IReadOnlyList<string> amr, CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        if (!(await PolicyAsync(tenant.Id, ct)).Account) throw new ForbiddenExceptionDomain("Approvals are not answered in My Account in this organisation.");
        var outcome = await DecideAsync(requestId, userId, approve, CibaRules.ViaAccount, amr, ct);
        if (!outcome.Ok) throw new ConflictExceptionDomain(outcome.Error!);
    }

    /// <summary>Records the answer; pings the client in ping mode. Fails when the request was answered already or has expired.</summary>
    public async Task<CibaDecisionResultContracts> DecideAsync(Guid requestId, Guid userId, bool approve, string via, IReadOnlyList<string> amr, CancellationToken ct)
    {
        var entry = await db.CibaRequests.IgnoreQueryFilters().FirstOrDefaultAsync(r => r.Id == requestId && r.UserId == userId, ct);
        var now = time.GetUtcNow();
        if (entry is null) return new CibaDecisionResultContracts(false, "This request does not exist.");
        if (entry.Status != CibaRules.StatusPending || entry.ExpiresAt <= now)
            return new CibaDecisionResultContracts(false, "This request was already answered or has expired.");

        entry.Status = approve ? CibaRules.StatusApproved : CibaRules.StatusDenied;
        entry.DecidedAt = now;
        entry.DecidedVia = via;
        entry.Amr = approve ? amr.Distinct(StringComparer.Ordinal).ToList() : [];
        await db.SaveChangesAsync(ct);
        await audit.RecordAsync(new AuditEntryAuditing(approve ? "oauth.ciba.approved" : "oauth.ciba.denied", approve ? AuditOutcomeDomain.Success : AuditOutcomeDomain.Failure)
        {
            TenantId = entry.TenantId, ActorType = "user", ActorId = userId.ToString(), TargetType = "application", TargetId = entry.ApplicationId.ToString(),
            Data = new { requestId, entry.ClientId, via, entry.Scopes, entry.Resource, entry.BindingMessage },
        }, ct);
        await PingAsync(entry, ct);
        return new CibaDecisionResultContracts(true);
    }

    private async Task PingAsync(CibaRequest entry, CancellationToken ct)
    {
        if (entry.DeliveryMode != CibaRules.ModePing) return;
        var client = await db.Clients.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(c => c.ClientId == entry.ClientId, ct);
        if (client?.CibaNotificationEndpoint is not { } endpoint || secrets.Unprotect(entry.NotificationTokenProtected) is not { } bearer
            || secrets.Unprotect(entry.AuthReqIdProtected) is not { } authReqId) return;
        if (await notifier.PingClientAsync(endpoint, bearer, authReqId, ct))
        {
            entry.NotifiedAt = time.GetUtcNow();
            await db.SaveChangesAsync(ct);
        }
        else
        {
            logger.LogWarning("Could not notify client {ClientId} about backchannel authentication request {RequestId}; it can still poll", entry.ClientId, entry.Id);
        }
    }

    /// <summary>Marks expired requests and deletes those finished for more than a day (every minute).</summary>
    public async Task<int> ExpireAsync(CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var expired = await db.CibaRequests.IgnoreQueryFilters().Where(r => r.Status == CibaRules.StatusPending && r.ExpiresAt <= now)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, CibaRules.StatusExpired), ct);
        var cutoff = now.AddDays(-1);
        await db.CibaRequests.IgnoreQueryFilters().Where(r => r.ExpiresAt < cutoff).ExecuteDeleteAsync(ct);
        return expired;
    }

    // ── The user's code ──────────────────────────────────────────────────────────────────────────────────────────────

    public async Task<CibaUserCodeViewContracts> GetUserCodeAsync(Guid userId, CancellationToken ct)
    {
        var code = await db.CibaUserCodes.AsNoTracking().FirstOrDefaultAsync(c => c.UserId == userId, ct);
        return new CibaUserCodeViewContracts(code is not null, code?.UpdatedAt);
    }

    public async Task<CibaUserCodeViewContracts> SetUserCodeAsync(Guid userId, CibaUserCodeInputContracts input, CancellationToken ct)
    {
        if (!CibaRules.IsValidUserCode(input.Code))
            throw new DomainValidationExceptionDomain($"Choose a code of {CibaRules.MinUserCode} to {CibaRules.MaxUserCode} characters, without spaces at the ends.");
        var tenant = tenantContext.Require();
        var code = await db.CibaUserCodes.FirstOrDefaultAsync(c => c.UserId == userId, ct);
        if (code is null) db.CibaUserCodes.Add(code = new CibaUserCode { TenantId = tenant.Id, UserId = userId, CodeHash = "" });
        code.CodeHash = HashCode(input.Code);
        code.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.RecordAsync(new AuditEntryAuditing("user.ciba.user_code_set") { ActorType = "user", ActorId = userId.ToString(), TargetType = "user", TargetId = userId.ToString() }, ct);
        return new CibaUserCodeViewContracts(true, code.UpdatedAt);
    }

    public async Task RemoveUserCodeAsync(Guid userId, CancellationToken ct)
    {
        await db.CibaUserCodes.Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);
        await audit.RecordAsync(new AuditEntryAuditing("user.ciba.user_code_removed") { ActorType = "user", ActorId = userId.ToString(), TargetType = "user", TargetId = userId.ToString() }, ct);
    }

    /// <summary>Right to erasure: the user's requests and code go.</summary>
    public async Task EraseAsync(Guid userId, CancellationToken ct)
    {
        await db.CibaRequests.IgnoreQueryFilters().Where(r => r.UserId == userId).ExecuteDeleteAsync(ct);
        await db.CibaUserCodes.IgnoreQueryFilters().Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);
    }

    // ── Policy ───────────────────────────────────────────────────────────────────────────────────────────────────────

    public async Task<CibaPolicyViewContracts> GetPolicyAsync(CancellationToken ct) => View(await PolicyAsync(tenantContext.Require().Id, ct));

    public async Task<CibaPolicyViewContracts> UpdatePolicyAsync(CibaPolicyInputContracts input, CancellationToken ct)
    {
        var tenant = tenantContext.Require();
        var max = (int)options.Value.MaxExpiry.TotalSeconds;
        if (input.DefaultExpirySeconds < 30 || input.DefaultExpirySeconds > max)
            throw new DomainValidationExceptionDomain($"Requests last between 30 and {max} seconds by default.");
        if ((input.Email || input.Sms) && !input.Account)
            throw new DomainValidationExceptionDomain("E-mail and SMS links open My Account › Agent approvals: keep answering in My Account on.");
        if (input.Enabled && !input.Push && !input.Account)
            throw new DomainValidationExceptionDomain("Choose at least one way for users to answer.");

        var policy = await db.CibaPolicies.FirstOrDefaultAsync(ct);
        if (policy is null) db.CibaPolicies.Add(policy = new CibaPolicy { TenantId = tenant.Id });
        policy.Enabled = input.Enabled;
        policy.Push = input.Push;
        policy.Email = input.Email;
        policy.Sms = input.Sms;
        policy.Account = input.Account;
        policy.RequireBindingMessage = input.RequireBindingMessage;
        policy.DefaultExpirySeconds = input.DefaultExpirySeconds;
        policy.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await audit.RecordAsync(new AuditEntryAuditing("admin.oauth.ciba_policy_updated") { TargetType = "tenant", TargetId = tenant.Id.ToString(), Data = input }, ct);
        return View(policy);
    }

    private async Task<CibaPolicy> PolicyAsync(Guid tenantId, CancellationToken ct) =>
        await db.CibaPolicies.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(p => p.TenantId == tenantId, ct) ?? new CibaPolicy { TenantId = tenantId };

    private CibaPolicyViewContracts View(CibaPolicy p) =>
        new(p.Enabled, p.Push, p.Email, p.Sms, p.Account, p.RequireBindingMessage, p.DefaultExpirySeconds, options.Value.Enabled,
            (int)options.Value.MaxExpiry.TotalSeconds, options.Value.Interval, options.Value.MaxPendingPerUser, Origin + "/connect/ciba");

    // ── Helpers ──────────────────────────────────────────────────────────────────────────────────────────────────────

    private string Origin => nexid.Value.PublicOrigin.TrimEnd('/');

    /// <summary>What the user is asked to allow, in words: the API's name and the scopes (raw scope names stay as they are).</summary>
    private async Task<IReadOnlyList<string>> ScopeLabelsAsync(IReadOnlyList<string> scopes, string? resource, TenantInfoTenancy tenant, CancellationToken ct)
    {
        var labels = scopes.Where(s => s is not ("openid" or "offline_access")).ToList();
        if (resource is not null && (await resources.CatalogAsync(tenant.Id, tenant.Slug, ct)).TryGetValue(resource, out var entry)) labels.Insert(0, entry.Name);
        return labels;
    }

    internal static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    /// <summary>User codes are chosen by people (low entropy): PBKDF2-SHA256 with a salt, like a password.</summary>
    internal static string HashCode(string code)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(code, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"pbkdf2-sha256$100000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    internal static bool VerifyCode(string code, string stored)
    {
        var parts = stored.Split('$');
        if (parts.Length != 4 || parts[0] != "pbkdf2-sha256" || !int.TryParse(parts[1], CultureInfo.InvariantCulture, out var iterations)) return false;
        try
        {
            var expected = Convert.FromBase64String(parts[3]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(code, Convert.FromBase64String(parts[2]), iterations, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string? Truncate(string? s, int max) => s is null ? null : s.Length <= max ? s : s[..max];
}
