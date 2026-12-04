using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>GET <c>/internal/applications/reference</c>: Get the tenant reference application.</summary>
public sealed record GetReferenceQueryApplications : IQueryCqrs<OutcomeCqrs>;
