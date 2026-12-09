using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>PUT <c>/api/admin/oauth/registration</c>: Update the client registration rules.</summary>
public sealed record UpdatePolicyCommandClientRegistration(RegistrationPolicyInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
