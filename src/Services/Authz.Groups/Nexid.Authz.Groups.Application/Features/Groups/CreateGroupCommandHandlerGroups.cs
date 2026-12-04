using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.Groups.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Application.Features.Groups;

public sealed class CreateGroupCommandHandlerGroups(IGroupsDbContextAbstractions db, IRevisionWriterPersistence writer, TimeProvider time) : ICommandHandlerCqrs<CreateGroupCommandGroups, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateGroupCommandGroups command, CancellationToken ct)
    {
        var input = command.Input;
        GroupsValidationFeatures.Group(input);
        var (revision, _) = await writer.WriteAsync("group.created", async _ =>
        {
            if (await db.Groups.AnyAsync(g => g.Name == input.Name, ct)) throw new ConflictExceptionDomain($"group:{input.Name} exists.");
            var now = time.GetUtcNow();
            db.Groups.Add(new Group
            {
                Name = input.Name, DisplayName = input.DisplayName?.Trim(), Description = input.Description?.Trim(),
                Kind = input.Kind, Rule = input.Rule?.Trim(), Source = GroupSource.Local, CreatedAt = now, UpdatedAt = now,
            });
            return (true, $"Created {input.Kind.ToString().ToLowerInvariant()} group {input.Name}");
        }, ct);
        return OutcomeCqrs.Created($"/v1/groups/{input.Name}", new WriteResultContracts(revision));
    }
}
