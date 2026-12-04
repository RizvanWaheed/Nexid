using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;

namespace Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;

/// <summary>POST <c>/api/admin/scim/clients/{id:guid}/enable</c>: Enable SCIM client.</summary>
public sealed record EnableCommandScimClients(Guid Id) : ICommandCqrs<OutcomeCqrs>;
