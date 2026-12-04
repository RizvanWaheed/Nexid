using Nexid.Common.Cqrs;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Features.Account.AccessRequests;

/// <summary>POST <c>/api/account/access-requests</c>: Request access.</summary>
public sealed record CreateCommandAccessRequests(AccessRequestInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
