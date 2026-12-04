using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>GET <c>/internal/applications/by-key/{protocol}/{key}</c>: Get by key.</summary>
public sealed record GetByKeyQueryApplications(AppProtocolDomain Protocol, string Key) : IQueryCqrs<OutcomeCqrs>;
