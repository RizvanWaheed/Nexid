using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Scim.Application.Contracts;

namespace Nexid.Protocol.Scim.Application.Features.Admin.ScimClients;

/// <summary>POST <c>/api/admin/scim/clients</c>: Create SCIM client and token.</summary>
public sealed record CreateCommandScimClients(ScimClientInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
