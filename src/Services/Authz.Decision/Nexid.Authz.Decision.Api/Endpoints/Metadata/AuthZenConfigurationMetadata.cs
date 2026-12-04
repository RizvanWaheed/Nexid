using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Decision.Application.Features.Evaluation;
using Nexid.Authz.Decision.Infrastructure;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Decision.Api.Endpoints.Metadata;

/// <summary>GET <c>/.well-known/authzen-configuration</c>: PDP metadata (anonymous, not tenant-specific).</summary>
public sealed class AuthZenConfigurationMetadata : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("/.well-known/authzen-configuration", (HttpRequest request, IOptions<DecisionOptions> options, IDispatcherCqrs dispatcher, CancellationToken ct) =>
                dispatcher.QueryAsync(new AuthZenConfigurationQueryEvaluation(options.Value.PublicBaseUrl ?? $"{request.Scheme}://{request.Host}{request.PathBase}"), ct))
            .AllowAnonymous()
            .WithTags("AuthZEN")
            .WithName("authzen.configuration")
            .WithSummary("AuthZEN PDP metadata");
}
