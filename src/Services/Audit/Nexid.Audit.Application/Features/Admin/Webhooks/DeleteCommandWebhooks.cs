using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>DELETE <c>/api/admin/webhooks/{id:guid}</c>: Delete webhook.</summary>
public sealed record DeleteCommandWebhooks(Guid Id) : ICommandCqrs<OutcomeCqrs>;
