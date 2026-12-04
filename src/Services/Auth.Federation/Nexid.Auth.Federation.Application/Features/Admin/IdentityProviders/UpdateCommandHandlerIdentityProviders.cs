using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Federation.Application.Abstractions;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.Tenancy;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;
using static Nexid.Auth.Federation.Application.Features.Admin.AdminIdentityProviderSupportAdmin;

namespace Nexid.Auth.Federation.Application.Features.Admin.IdentityProviders;

/// <summary>Handles <see cref="UpdateCommandIdentityProviders"/> (PUT <c>/api/admin/identity-providers/{id:guid}</c>: Update identity provider).</summary>
public sealed class UpdateCommandHandlerIdentityProviders(ITenantContextTenancy tc, IFederationDbContextAbstractions db, ISecretProtectorSecurity secrets, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<UpdateCommandIdentityProviders, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateCommandIdentityProviders command, CancellationToken ct)
    {
        var id = command.Id;
        var input = command.Input;
        var provider = await db.Providers.FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NotFoundExceptionDomain("Identity provider");
        if (input.Kind != provider.Kind) throw new DomainValidationExceptionDomain("The provider kind cannot be changed.");
        Validate(input, tc.Require());
        provider.DisplayName = input.DisplayName.Trim();
        provider.ClientId = input.ClientId.Trim();
        Apply(provider, input, secrets);
        audit.Enqueue(new AuditEntryAuditing("admin.idp.updated") { TargetType = "identity_provider", TargetId = id.ToString(), Data = new { secretRotated = input.ClientSecret is { Length: > 0 } } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
