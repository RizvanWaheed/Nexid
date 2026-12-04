using Nexid.Common.Cqrs;

namespace Nexid.Governance.Application.Features.Account.AccessRequests;

/// <summary>POST <c>/api/account/access-requests/{id:guid}/cancel</c>: Cancel access request.</summary>
public sealed record CancelCommandAccessRequests(Guid Id) : ICommandCqrs<OutcomeCqrs>;
