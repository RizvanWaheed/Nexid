using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>DELETE <c>/api/admin/oauth/registration/tokens/{id:guid}</c>: Revoke an initial access token.</summary>
public sealed record RevokeTokenCommandClientRegistration(Guid Id) : ICommandCqrs<OutcomeCqrs>;
