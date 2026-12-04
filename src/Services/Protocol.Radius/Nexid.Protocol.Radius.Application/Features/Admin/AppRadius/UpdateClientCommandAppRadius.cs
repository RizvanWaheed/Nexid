using Nexid.Common.Cqrs;
using Nexid.Protocol.Radius.Application.Contracts;

namespace Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;

/// <summary>PUT <c>/api/admin/apps/{appId:guid}/radius/clients/{clientId:guid}</c>: Update a RADIUS client (NAS).</summary>
public sealed record UpdateClientCommandAppRadius(Guid AppId, Guid ClientId, RadiusClientInputContracts Input) : ICommandCqrs<RadiusClientSavedContracts>;
