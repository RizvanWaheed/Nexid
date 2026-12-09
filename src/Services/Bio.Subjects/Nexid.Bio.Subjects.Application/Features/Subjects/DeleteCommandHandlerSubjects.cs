using Nexid.Common.Cqrs;
using Nexid.Bio.Subjects.Application.Services;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>Handles <see cref="DeleteCommandSubjects"/>.</summary>
public sealed class DeleteCommandHandlerSubjects(SubjectLifecycleService lifecycle) : ICommandHandlerCqrs<DeleteCommandSubjects, UnitCqrs>
{
    public async Task<UnitCqrs> HandleAsync(DeleteCommandSubjects command, CancellationToken ct)
    {
        await lifecycle.DeleteAsync(command.Id, null, command.Actor, required: true, ct);
        return UnitCqrs.Value;
    }
}
