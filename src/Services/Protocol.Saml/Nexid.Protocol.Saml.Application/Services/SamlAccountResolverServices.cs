using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Auditing;
using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Protocol.Saml.Application.Abstractions;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Domain;
using Nexid.Auth.SharedKernel;

namespace Nexid.Protocol.Saml.Application.Services;

/// <summary>Maps an upstream SAML subject to a Nexid user: existing link → e-mail auto-link (if trusted) → JIT provisioning.</summary>
public sealed class SamlAccountResolverServices(ISamlDbContextAbstractions db, IDirectoryClientClientContracts directory, IAuditPublisherAuditing audit, TimeProvider time)
{
    /// <returns>The user, or an error code for the login page.</returns>
    public async Task<(UserDtoContracts? User, string? Error)> ResolveAsync(SamlIdentityProvider idp, SamlAssertionResultContracts assertion, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var link = await db.Links.FirstOrDefaultAsync(l => l.IdentityProviderId == idp.Id && l.NameId == assertion.NameId, ct);
        if (link is not null)
        {
            link.LastUsedAt = now;
            await db.SaveChangesAsync(ct);
            return await directory.GetUserAsync(link.UserId, ct) is { } linked ? (linked, null) : (null, "no_account");
        }

        var email = SamlAttributeMap.First(assertion.Attributes, idp.AttributeMap.Email)
                    ?? (assertion.NameIdFormat == SamlUris.For(NameIdFormat.EmailAddress) ? assertion.NameId : null);
        if (idp.AutoLinkByEmail && email is not null && await directory.LookupAsync(email, ct) is { } existing
            && string.Equals(existing.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            await LinkAsync(idp, assertion.NameId, existing.Id, email, auto: true, ct);
            return (existing, null);
        }

        if (!idp.AutoProvision) return (null, "no_account");
        if (email is null) return (null, "saml_no_email");
        if (await directory.LookupAsync(email, ct) is not null) return (null, "account_exists_link_required");

        UserDtoContracts created;
        try
        {
            created = await directory.CreateUserAsync(new CreateUserRequestContracts(
                email,
                UserName: email,
                DisplayName: SamlAttributeMap.First(assertion.Attributes, idp.AttributeMap.DisplayName),
                GivenName: SamlAttributeMap.First(assertion.Attributes, idp.AttributeMap.GivenName),
                FamilyName: SamlAttributeMap.First(assertion.Attributes, idp.AttributeMap.FamilyName),
                Source: IdentitySourceDomain.External,
                SourceConnectorId: idp.Id,
                ExternalId: assertion.NameId,
                EmailConfirmed: true,
                TermsAccepted: true,
                DefaultGroupId: idp.DefaultGroupId), ct);
        }
        catch (RemoteServiceExceptionDomain ex) when (ex.Code == "plan_limit")
        {
            return (null, "plan_limit");
        }
        await LinkAsync(idp, assertion.NameId, created.Id, email, auto: false, ct);
        return (created, null);
    }

    private async Task LinkAsync(SamlIdentityProvider idp, string nameId, Guid userId, string? email, bool auto, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        db.Links.Add(new SamlExternalLink
        {
            TenantId = idp.TenantId, IdentityProviderId = idp.Id, NameId = nameId, UserId = userId, Email = email, CreatedAt = now, LastUsedAt = now,
        });
        audit.Enqueue(new AuditEntryAuditing("user.external_login.linked")
        {
            TargetType = "user", TargetId = userId.ToString(), Data = new { provider = idp.DisplayName, protocol = "saml", auto },
        });
        await db.SaveChangesAsync(ct);
    }
}
