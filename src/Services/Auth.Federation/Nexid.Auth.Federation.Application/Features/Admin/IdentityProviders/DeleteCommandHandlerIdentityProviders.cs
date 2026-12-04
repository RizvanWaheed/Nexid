using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Federation.Application.Abstractions;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Federation.Application.Features.Admin.IdentityProviders;

/// <summary>Handles <see cref="DeleteCommandIdentityProviders"/> (DELETE <c>/api/admin/identity-providers/{id:guid}</c>: Delete identity provider).</summary>
public sealed class DeleteCommandHandlerIdentityProviders(IFederationDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<DeleteCommandIdentityProviders, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandIdentityProviders command, CancellationToken ct)
    {
        var id = command.Id;
        var provider = await db.Providers.FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new NotFoundExceptionDomain("Identity provider");
        await db.Logins.Where(l => l.ProviderId == id).ExecuteDeleteAsync(ct);
        db.Providers.Remove(provider);
        audit.Enqueue(new AuditEntryAuditing("admin.idp.deleted") { TargetType = "identity_provider", TargetId = id.ToString(), Data = new { provider.DisplayName } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
