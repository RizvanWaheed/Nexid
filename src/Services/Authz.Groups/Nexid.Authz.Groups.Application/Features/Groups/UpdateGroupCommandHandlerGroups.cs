using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Groups.Application.Abstractions;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Application.Features.Groups;

public sealed class UpdateGroupCommandHandlerGroups(IGroupsDbContextAbstractions db, IRevisionWriterPersistence writer, TimeProvider time) : ICommandHandlerCqrs<UpdateGroupCommandGroups, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateGroupCommandGroups command, CancellationToken ct)
    {
        var (revision, _) = await writer.WriteAsync("group.updated", async _ =>
        {
            var group = await db.Groups.SingleOrDefaultAsync(g => g.Name == command.Name, ct) ?? throw new NotFoundExceptionDomain($"group:{command.Name}");
            GroupsValidationFeatures.Writable(group);
            var input = command.Input with { Name = group.Name, Kind = group.Kind };
            GroupsValidationFeatures.Group(input);
            group.DisplayName = input.DisplayName?.Trim();
            group.Description = input.Description?.Trim();
            var ruleChanged = group.Rule != input.Rule?.Trim();
            group.Rule = input.Rule?.Trim();
            group.UpdatedAt = time.GetUtcNow();
            return (true, $"Updated group {group.Name}" + (ruleChanged ? $"; rule: {group.Rule}" : ""));
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}
