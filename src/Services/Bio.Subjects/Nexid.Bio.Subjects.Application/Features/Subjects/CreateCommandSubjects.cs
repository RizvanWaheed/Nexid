using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>Registers a subject. Only administrators may link a Nexid user (<paramref name="AllowUserLink"/>).</summary>
public sealed record CreateCommandSubjects(CreateSubjectInputContracts Input, string Actor, bool AllowUserLink) : ICommandCqrs<SubjectViewContracts>;
