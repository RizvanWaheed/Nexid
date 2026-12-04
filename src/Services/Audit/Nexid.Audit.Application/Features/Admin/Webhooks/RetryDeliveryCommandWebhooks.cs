using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>POST <c>/api/admin/webhooks/deliveries/{deliveryId:guid}/retry</c>: Retry a webhook delivery.</summary>
public sealed record RetryDeliveryCommandWebhooks(Guid DeliveryId) : ICommandCqrs<OutcomeCqrs>;
