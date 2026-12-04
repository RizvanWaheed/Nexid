using Microsoft.EntityFrameworkCore;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Security;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.Groups.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Application.Features.Grants;

/// <summary>Grants may be attached to synced groups too: the membership comes from the source, the access is defined here.</summary>
public sealed class CreateGrantCommandHandlerGrants(IGroupsDbContextAbstractions db, IRevisionWriterPersistence writer, ICallerSecurity caller, TimeProvider time)
    : ICommandHandlerCqrs<CreateGrantCommandGrants, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateGrantCommandGrants command, CancellationToken ct)
    {
        var input = command.Input;
        GroupsValidationFeatures.Grant(input);
        var scope = GroupsValidationFeatures.Scope(input.Scope);
        var now = time.GetUtcNow();
        if (input.ExpiresAt is { } e && e <= now) throw GroupsValidationFeatures.Invalid("expiresAt", "Must be in the future.");
        Guid id = default;
        var (revision, _) = await writer.WriteAsync("grant.created", async _ =>
        {
            if (!await db.Groups.AnyAsync(g => g.Name == command.Group, ct)) throw new NotFoundExceptionDomain($"group:{command.Group}");
            if (await db.Grants.AnyAsync(g => g.Group == command.Group && g.Permission == input.Permission && g.Scope == scope && g.Effect == input.Effect, ct))
                throw new ConflictExceptionDomain("The same grant exists.", "duplicate_grant");
            var grant = new GroupGrant
            {
                Group = command.Group, Permission = input.Permission, Scope = scope, Effect = input.Effect, ExpiresAt = input.ExpiresAt,
                Reason = input.Reason?.Trim(), CreatedBy = caller.Id, CreatedAt = now,
            };
            db.Grants.Add(grant);
            id = grant.Id;
            return (true, $"{input.Effect} {input.Permission} at {scope} for group {command.Group}");
        }, ct);
        return OutcomeCqrs.Created($"/v1/groups/grants/{id}", new { id, revision });
    }
}
