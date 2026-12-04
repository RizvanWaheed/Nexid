using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Federation.Application.Abstractions;
using Nexid.Auth.Federation.Domain;

namespace Nexid.Auth.Federation.Application.Services;

/// <summary>Maps an external identity to a Nexid user: existing link → verified-e-mail auto-link → JIT provisioning.</summary>
public sealed class FederatedAccountService(IFederationDbContextAbstractions db, IDirectoryClientClientContracts directory, IAuditPublisherAuditing audit, TimeProvider time)
{
    public async Task<UserDtoContracts> ResolveAsync(ExternalIdentityProvider provider, ExternalProfileServices profile, CancellationToken ct)
    {
        var link = await db.Logins.FirstOrDefaultAsync(l => l.ProviderId == provider.Id && l.Subject == profile.Subject, ct);
        if (link is not null)
        {
            link.LastUsedAt = time.GetUtcNow();
            await db.SaveChangesAsync(ct);
            return await directory.GetUserAsync(link.UserId, ct) ?? throw new FederationExceptionServices("no_account");
        }

        if (provider.AutoLinkByVerifiedEmail && profile.EmailVerified && profile.Email is not null
            && await directory.LookupAsync(profile.Email, ct) is { } existing
            && string.Equals(existing.Email, profile.Email, StringComparison.OrdinalIgnoreCase))
        {
            await LinkAsync(provider, profile, existing.Id, auto: true, ct);
            return existing;
        }

        if (!provider.AutoProvision) throw new FederationExceptionServices("no_account");
        if (profile.Email is not null && await directory.LookupAsync(profile.Email, ct) is not null)
            throw new FederationExceptionServices("account_exists_link_required");

        UserDtoContracts created;
        try
        {
            created = await directory.CreateUserAsync(new CreateUserRequestContracts(
                profile.Email ?? $"{provider.Kind.ToString().ToLowerInvariant()}-{profile.Subject}@external.invalid",
                UserName: profile.Email ?? $"{provider.Kind.ToString().ToLowerInvariant()}-{profile.Subject}",
                DisplayName: profile.Name,
                GivenName: profile.GivenName,
                FamilyName: profile.FamilyName,
                Source: IdentitySourceDomain.External,
                SourceConnectorId: provider.Id,
                ExternalId: profile.Subject,
                EmailConfirmed: profile.EmailVerified,
                TermsAccepted: true,
                DefaultGroupId: provider.DefaultGroupId), ct);
        }
        catch (RemoteServiceExceptionDomain ex) when (ex.Code == "plan_limit")
        {
            throw new FederationExceptionServices("plan_limit");
        }

        await LinkAsync(provider, profile, created.Id, auto: false, ct);
        return created;
    }

    public async Task LinkAsync(ExternalIdentityProvider provider, ExternalProfileServices profile, Guid userId, bool auto, CancellationToken ct)
    {
        if (await db.Logins.AnyAsync(l => l.ProviderId == provider.Id && l.Subject == profile.Subject, ct))
            throw new FederationExceptionServices("already_linked");
        db.Logins.Add(new ExternalLogin
        {
            TenantId = provider.TenantId,
            ProviderId = provider.Id,
            Subject = profile.Subject,
            UserId = userId,
            Email = profile.Email,
            CreatedAt = time.GetUtcNow(),
            LastUsedAt = time.GetUtcNow(),
        });
        audit.Enqueue(new AuditEntryAuditing("user.external_login.linked")
        {
            TargetType = "user", TargetId = userId.ToString(), Data = new { provider = provider.DisplayName, auto },
        });
        await db.SaveChangesAsync(ct);
    }
}
