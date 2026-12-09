using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ApiResources;

/// <summary>PUT <c>/api/admin/api-resources/{id:guid}</c>: Update an API resource.</summary>
public sealed record UpdateCommandApiResources(Guid Id, ApiResourceInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
