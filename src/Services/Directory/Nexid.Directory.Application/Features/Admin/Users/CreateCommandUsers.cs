using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>POST <c>/api/admin/users</c>: Create user.</summary>
public sealed record CreateCommandUsers(AdminCreateUserRequestContracts Input) : ICommandCqrs<OutcomeCqrs>;
