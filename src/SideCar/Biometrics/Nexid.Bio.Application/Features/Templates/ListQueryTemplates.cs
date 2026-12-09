using Nexid.Bio.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Templates;

/// <summary>A subject's templates in this modality (metadata only; never template data).</summary>
public sealed record ListQueryTemplates(Guid SubjectId) : IQueryCqrs<IReadOnlyList<TemplateSummaryContracts>>;
