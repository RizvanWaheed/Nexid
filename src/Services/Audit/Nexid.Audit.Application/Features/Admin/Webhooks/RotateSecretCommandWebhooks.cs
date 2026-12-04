using Microsoft.Extensions.Options;
using Nexid.Audit.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Audit.Application.Features.Admin.Webhooks;

/// <summary>POST <c>/api/admin/webhooks/{id:guid}/rotate-secret</c>: Rotate webhook signing secret.</summary>
public sealed record RotateSecretCommandWebhooks(Guid Id) : ICommandCqrs<SigningSecretResponseContracts>;
