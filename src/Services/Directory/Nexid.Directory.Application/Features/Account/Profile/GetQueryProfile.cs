using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Account.Profile;

/// <summary>GET <c>/api/account/me</c>: Get my profile.</summary>
public sealed record GetQueryProfile : IQueryCqrs<MeResponseContracts>;
