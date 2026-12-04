using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Contracts;

namespace Nexid.Authz.Rbac.Application.Features.Subjects;

/// <summary>GET <c>/v1/rbac/subjects/{subject}/access?scope=</c>: Roles (with inheritance) and permissions that apply at a scope.</summary>
public sealed record SubjectAccessQuerySubjects(string Subject, string? Scope) : IQueryCqrs<SubjectAccessViewContracts>;
