using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>PUT <c>/api/admin/users/{id:guid}</c>: Update user.</summary>
public sealed record UpdateCommandUsers(Guid Id, AdminUpdateUserRequestContracts Input) : ICommandCqrs<OutcomeCqrs>;
