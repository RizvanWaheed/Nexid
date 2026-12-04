namespace Nexid.Authz.Rbac.Application.Contracts;

public sealed record RoleInputContracts(
    string Name,
    string? DisplayName = null,
    string? Description = null,
    IReadOnlyList<string>? Permissions = null,
    IReadOnlyList<string>? Inherits = null,
    string? AssignableScope = null);

public sealed record RoleViewContracts(
    string Name, string? DisplayName, string? Description, IReadOnlyList<string> Permissions, IReadOnlyList<string> Inherits,
    string AssignableScope, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, int Assignments);

public sealed record AssignmentInputContracts(string Subject, string Role, string? Scope = null, DateTimeOffset? ExpiresAt = null, string? Reason = null);

public sealed record AssignmentViewContracts(Guid Id, string Subject, string Role, string Scope, DateTimeOffset? ExpiresAt, string? Reason,
    string CreatedBy, DateTimeOffset CreatedAt, bool Active);

public sealed record SodInputContracts(string Name, IReadOnlyList<string> Roles, int MaxRoles = 1, string? Description = null);

public sealed record SodViewContracts(Guid Id, string Name, string? Description, IReadOnlyList<string> Roles, int MaxRoles, DateTimeOffset CreatedAt);

public sealed record SodViolationViewContracts(string Subject, string Constraint, IReadOnlyList<string> Roles, string Scope);

/// <summary>Roles and permissions that apply to a subject at a scope (directly and through its groups).</summary>
public sealed record SubjectAccessViewContracts(string Subject, string Scope, IReadOnlyList<string> Groups, IReadOnlyList<SubjectRoleViewContracts> Roles,
    IReadOnlyList<string> Permissions, long Revision);

public sealed record SubjectRoleViewContracts(string Role, string Via, string Scope, IReadOnlyList<string> Inherited);
