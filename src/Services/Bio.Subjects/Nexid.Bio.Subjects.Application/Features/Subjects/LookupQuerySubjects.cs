using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>The subject with this external id (404 when none).</summary>
public sealed record LookupQuerySubjects(string ExternalId) : IQueryCqrs<SubjectViewContracts>;
