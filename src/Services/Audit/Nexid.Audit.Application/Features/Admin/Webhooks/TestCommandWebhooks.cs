using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>POST <c>/api/admin/webhooks/{id:guid}/test</c>: Send a test event.</summary>
public sealed record TestCommandWebhooks(Guid Id) : ICommandCqrs<OutcomeCqrs>;
