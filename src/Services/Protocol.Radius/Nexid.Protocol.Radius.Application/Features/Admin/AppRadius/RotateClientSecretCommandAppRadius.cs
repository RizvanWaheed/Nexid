using Nexid.Common.Cqrs;
using Nexid.Protocol.Radius.Application.Contracts;

namespace Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/radius/clients/{clientId:guid}/rotate-secret</c>: Rotate a RADIUS shared secret.</summary>
public sealed record RotateClientSecretCommandAppRadius(Guid AppId, Guid ClientId) : ICommandCqrs<RadiusClientSavedContracts>;
