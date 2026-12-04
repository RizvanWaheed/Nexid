using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>GET <c>/internal/applications/{id:guid}</c>: Get application.</summary>
public sealed record GetByIdQueryApplications(Guid Id) : IQueryCqrs<OutcomeCqrs>;
