using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>POST <c>/api/admin/webhooks</c>: Create webhook.</summary>
public sealed record CreateCommandWebhooks(WebhookInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
