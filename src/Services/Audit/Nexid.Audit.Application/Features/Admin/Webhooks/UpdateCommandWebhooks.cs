using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>PUT <c>/api/admin/webhooks/{id:guid}</c>: Update webhook.</summary>
public sealed record UpdateCommandWebhooks(Guid Id, WebhookInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
