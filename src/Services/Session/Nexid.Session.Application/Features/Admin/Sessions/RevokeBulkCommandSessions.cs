using Nexid.Common.Cqrs;
using Nexid.Session.Application.Contracts;

namespace Nexid.Session.Application.Features.Admin.Sessions;

/// <summary>POST <c>/api/admin/sessions/revoke</c>: Revoke sessions in bulk.</summary>
public sealed record RevokeBulkCommandSessions(BulkRevokeRequestContracts Input) : ICommandCqrs<OutcomeCqrs>;
