using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Auth.Otp.Application.Services;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Internal.Approvals;

/// <summary>Handles <see cref="NotifyCommandApprovals"/> (POST <c>/internal/otp/approvals</c>).</summary>
public sealed class NotifyCommandHandlerApprovals(ApprovalService approvals) : ICommandHandlerCqrs<NotifyCommandApprovals, ApprovalNotifyResultContracts>
{
    public Task<ApprovalNotifyResultContracts> HandleAsync(NotifyCommandApprovals command, CancellationToken ct) => approvals.NotifyAsync(command.Request, ct);
}
