using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>POST <c>/api/admin/users/{id:guid}/suspend</c>: Suspend user.</summary>
public sealed record SuspendCommandUsers(Guid Id, ReasonRequestContracts Input) : ICommandCqrs<OutcomeCqrs>;
