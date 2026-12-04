using Nexid.Common.Cqrs;

namespace Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;

/// <summary>DELETE <c>/api/admin/apps/{appId:guid}/radius/clients/{clientId:guid}</c>: Delete a RADIUS client (NAS).</summary>
public sealed record RemoveClientCommandAppRadius(Guid AppId, Guid ClientId) : ICommandCqrs<OutcomeCqrs>;
