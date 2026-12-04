using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>GET <c>/api/admin/webhooks</c>: List webhooks.</summary>
public sealed record ListQueryWebhooks : IQueryCqrs<List<WebhookListItemContracts>>;
