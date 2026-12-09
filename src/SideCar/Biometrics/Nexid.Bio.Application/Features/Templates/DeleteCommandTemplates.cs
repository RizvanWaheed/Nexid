using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.Templates;

/// <summary>Deletes one template of a subject.</summary>
public sealed record DeleteCommandTemplates(Guid SubjectId, Guid TemplateId, string Actor) : ICommandCqrs<UnitCqrs>;
