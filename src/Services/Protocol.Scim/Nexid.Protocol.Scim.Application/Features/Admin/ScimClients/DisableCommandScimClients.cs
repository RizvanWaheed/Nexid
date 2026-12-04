using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;

namespace Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;

/// <summary>POST <c>/api/admin/scim/clients/{id:guid}/disable</c>: Disable SCIM client.</summary>
public sealed record DisableCommandScimClients(Guid Id) : ICommandCqrs<OutcomeCqrs>;
