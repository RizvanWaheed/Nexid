using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ClientRegistration;

/// <summary>GET <c>/api/admin/oauth/registration/clients</c>: List self-registered clients.</summary>
public sealed record ListClientsQueryClientRegistration() : IQueryCqrs<IReadOnlyList<SelfRegisteredClientViewContracts>>;
