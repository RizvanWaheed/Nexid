using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>POST <c>/api/admin/oauth/registration/tokens</c>: Create an initial access token (shown once).</summary>
public sealed record CreateTokenCommandClientRegistration(InitialAccessTokenInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
