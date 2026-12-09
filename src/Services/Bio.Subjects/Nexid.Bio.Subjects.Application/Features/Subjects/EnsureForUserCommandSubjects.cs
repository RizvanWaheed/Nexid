using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>The subject of a Nexid user, created on first use (self-service enrollment). Its id is the user id.</summary>
public sealed record EnsureForUserCommandSubjects(Guid UserId, string Actor) : ICommandCqrs<SubjectViewContracts>;
