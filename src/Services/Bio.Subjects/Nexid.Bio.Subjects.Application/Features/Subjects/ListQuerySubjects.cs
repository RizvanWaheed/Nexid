using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Bio.Subjects.Application.Features.Subjects;

/// <summary>Subjects of the tenant; <paramref name="Search"/> matches the external id (exact) or display name (prefix).</summary>
public sealed record ListQuerySubjects(string? Search, string? ExternalId, bool? LinkedToUser, int Skip, int Take) : IQueryCqrs<SubjectPageContracts>;
