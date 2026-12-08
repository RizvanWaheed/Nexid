using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>The subject's templates in every deployed modality (fan-out).</summary>
public sealed record ListTemplatesQuerySubjects(Guid Id) : IQueryCqrs<IReadOnlyList<ModalityTemplatesContracts>>;
