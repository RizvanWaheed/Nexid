using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Internal.Approvals;

/// <summary>POST <c>/internal/otp/approvals</c>: Reach a user about a client's backchannel authentication request (CIBA).</summary>
public sealed record NotifyCommandApprovals(ApprovalNotifyRequestContracts Request) : ICommandCqrs<ApprovalNotifyResultContracts>;
