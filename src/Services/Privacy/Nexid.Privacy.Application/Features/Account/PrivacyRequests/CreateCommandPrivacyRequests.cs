using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Contracts;

namespace Nexid.Privacy.Application.Features.Account.PrivacyRequests;

/// <summary>POST <c>/api/account/privacy/requests</c>: Submit a privacy request.</summary>
public sealed record CreateCommandPrivacyRequests(DsarInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
