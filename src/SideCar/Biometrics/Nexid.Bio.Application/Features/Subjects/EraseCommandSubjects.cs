using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Subjects;

/// <summary>Erases every template of a subject in this modality (the subject stays registered).</summary>
public sealed record EraseCommandSubjects(Guid SubjectId, string Actor) : ICommandCqrs<int>;
