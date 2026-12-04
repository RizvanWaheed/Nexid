using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>GET <c>/api/admin/webhooks/{id:guid}/deliveries</c>: List deliveries of webhook.</summary>
public sealed record GetDeliveriesQueryWebhooks(Guid Id) : IQueryCqrs<List<DeliveryViewContracts>>;
