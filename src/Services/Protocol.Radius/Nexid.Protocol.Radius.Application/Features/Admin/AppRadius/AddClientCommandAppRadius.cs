using Nexid.Common.Cqrs;
using Nexid.Protocol.Radius.Application.Contracts;

namespace Nexid.Protocol.Radius.Application.Features.Admin.AppRadius;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/radius/clients</c>: Add a RADIUS client (NAS).</summary>
public sealed record AddClientCommandAppRadius(Guid AppId, RadiusClientInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
