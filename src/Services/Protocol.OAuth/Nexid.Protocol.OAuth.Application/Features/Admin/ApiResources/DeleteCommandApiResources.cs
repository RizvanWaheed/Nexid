using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ApiResources;

/// <summary>DELETE <c>/api/admin/api-resources/{id:guid}</c>: Delete an API resource and remove it from applications.</summary>
public sealed record DeleteCommandApiResources(Guid Id) : ICommandCqrs<OutcomeCqrs>;
