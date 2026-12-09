using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ApiResources;

/// <summary>POST <c>/api/admin/api-resources</c>: Add an API resource (RFC 8707).</summary>
public sealed record CreateCommandApiResources(ApiResourceInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
