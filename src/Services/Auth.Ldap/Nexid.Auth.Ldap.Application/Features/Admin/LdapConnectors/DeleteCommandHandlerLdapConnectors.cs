using Microsoft.EntityFrameworkCore;
using Nexid.Auth.Ldap.Application.Abstractions;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Ldap.Application.Features.Admin.LdapConnectors;

/// <summary>Handles <see cref="DeleteCommandLdapConnectors"/> (DELETE <c>/api/admin/ldap/{id:guid}</c>: Delete LDAP connector).</summary>
public sealed class DeleteCommandHandlerLdapConnectors(ILdapDbContextAbstractions db, IAuditPublisherAuditing audit) : ICommandHandlerCqrs<DeleteCommandLdapConnectors, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteCommandLdapConnectors command, CancellationToken ct)
    {
        var id = command.Id;
        var connector = await db.Connectors.FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundExceptionDomain("LDAP connector");
        if (connector.ProvisionedUsers > 0)
            throw new ConflictExceptionDomain("Deprovision or migrate the users sourced from this directory first (disable the connector to stop sign-ins).");
        db.Connectors.Remove(connector);
        audit.Enqueue(new AuditEntryAuditing("admin.ldap.deleted") { TargetType = "ldap_connector", TargetId = id.ToString(), Data = new { connector.Name } });
        await db.SaveChangesAsync(ct);
        return OutcomeCqrs.NoContent();
    }
}
