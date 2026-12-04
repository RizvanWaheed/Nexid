using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>POST <c>/api/admin/users/{id:guid}/deprovision</c>: Deprovision user.</summary>
public sealed record DeprovisionCommandUsers(Guid Id, ReasonRequestContracts Input) : ICommandCqrs<OutcomeCqrs>;
