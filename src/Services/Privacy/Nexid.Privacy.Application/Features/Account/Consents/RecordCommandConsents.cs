using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Account.Consents;

/// <summary>PUT <c>/api/account/privacy/consents</c>: Grant or withdraw consent.</summary>
public sealed record RecordCommandConsents(ConsentChoicesInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
