using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

public sealed record GetQuerySubjects(Guid Id) : IQueryCqrs<SubjectViewContracts>;
