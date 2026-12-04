using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Contracts;

/// <summary>A user created by an administrator (<c>POST /api/admin/users</c>).</summary>
/// <param name="Email">Sign-in e-mail address, unique in the tenant.</param>
/// <param name="AdminRole">Console role: <c>None</c> for ordinary users.</param>
/// <param name="Password">Initial password, checked against the tenant's password policy. When it is refused the user is still created and the response's <c>passwordError</c> says why. Leave empty to let the user choose one from the invitation.</param>
/// <param name="SendInvitation">Send the set-password invitation e-mail. Always sent when no password is given.</param>
public sealed record AdminCreateUserRequestContracts(string Email, string? DisplayName, string? GivenName, string? FamilyName, string? Department, string? JobTitle,
    AdminRoleDomain AdminRole, string? Password, bool SendInvitation);
