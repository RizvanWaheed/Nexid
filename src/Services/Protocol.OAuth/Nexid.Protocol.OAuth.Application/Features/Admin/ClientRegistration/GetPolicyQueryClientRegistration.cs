using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>GET <c>/api/admin/oauth/registration</c>: Client registration rules of the organisation.</summary>
public sealed record GetPolicyQueryClientRegistration() : IQueryCqrs<RegistrationPolicyViewContracts>;
