using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.Ciba;

/// <summary>PUT <c>/api/admin/oauth/ciba</c>: Update the backchannel authentication (CIBA) rules.</summary>
public sealed record UpdatePolicyCommandCiba(CibaPolicyInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
