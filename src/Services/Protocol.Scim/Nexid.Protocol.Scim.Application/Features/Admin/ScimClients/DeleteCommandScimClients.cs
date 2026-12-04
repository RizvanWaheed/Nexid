using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;

namespace Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;

/// <summary>DELETE <c>/api/admin/scim/clients/{id:guid}</c>: Delete SCIM client.</summary>
public sealed record DeleteCommandScimClients(Guid Id) : ICommandCqrs<OutcomeCqrs>;
