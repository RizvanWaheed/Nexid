using Nexid.Authz.Abac.Application.Contracts;
using Nexid.Authz.Abac.Application.Features.Attributes;
using Nexid.Authz.Abac.Application.Features.Check;
using Nexid.Authz.Abac.Application.Features.Policies;
using Nexid.Authz.Abac.Application.Features.Settings;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Abac.Api.Endpoints.Management.Attributes;

/// <summary>PUT <c>/v1/abac/attributes/{key}</c>: Store attributes of a subject or resource</summary>
public sealed class PutAttributes : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Management()
            .MapPut("/attributes/{key}", (string key, AttributeRecordInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.SendAsync(new PutAttributesCommandAttributes(key, input), ct).ToHttpResultAsync())
            .WithName("abac.attributes.put")
            .WithSummary("Store attributes of a subject or resource");
}
