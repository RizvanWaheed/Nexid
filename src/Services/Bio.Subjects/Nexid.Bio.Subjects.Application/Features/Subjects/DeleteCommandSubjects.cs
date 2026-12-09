using Nexid.Common.Cqrs;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>Right to erasure: deletes the subject; every modality erases its templates when it consumes the event.</summary>
public sealed record DeleteCommandSubjects(Guid Id, string Actor) : ICommandCqrs<UnitCqrs>;
