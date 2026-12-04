using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.Hosting;
using Nexid.Protocol.Scim.Application.Contracts;
using Nexid.Protocol.Scim.Application.Services;
using Nexid.Protocol.Scim.Domain;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Protocol.Scim.Api.Endpoints;

/// <summary>
/// SCIM 2.0 service provider at /scim/v2/{tenant}. Callers authenticate with a per-client bearer token bound to the tenant;
/// responses use application/scim+json and SCIM error bodies.
/// </summary>
internal static class ScimEndpointSupportPublic
{
    internal const string ContentType = "application/scim+json";
    internal const string CallerKey = "nexid.scim.caller";

    internal static async ValueTask<object?> Authenticate(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        try
        {
            var header = http.Request.Headers.Authorization.ToString();
            var token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header[7..].Trim() : null;
            var tenant = http.GetRouteValue("tenant")?.ToString() ?? "";
            var origin = http.RequestServices.GetRequiredService<IOptions<NexidOptions>>().Value.PublicOriginUri;
            var caller = await http.RequestServices.GetRequiredService<ScimClientService>().AuthenticateAsync(token, tenant, origin, http.RequestAborted);
            if (caller is null)
            {
                http.Response.Headers.WWWAuthenticate = "Bearer realm=\"scim\"";
                return Error(new ScimException(401, null, "A valid SCIM bearer token is required."));
            }
            http.Items[CallerKey] = caller;
            return await next(context);
        }
        catch (ScimException ex)
        {
            return Error(ex);
        }
        catch (Exception ex) when (ex is DomainValidationExceptionDomain or JsonException)
        {
            return Error(ScimException.InvalidValue(ex.Message));
        }
        catch (NotFoundExceptionDomain ex)
        {
            return Error(new ScimException(404, null, ex.Message));
        }
        catch (ConflictExceptionDomain ex)
        {
            return Error(ScimException.Uniqueness(ex.Message));
        }
    }

    internal static ScimCallerContracts Caller(HttpContext http) => (ScimCallerContracts)http.Items[CallerKey]!;

    internal static Guid Id(string id, string what) => Guid.TryParse(id, out var g) ? g : throw ScimException.NotFound(what);

    internal static bool Excludes(string? excluded, string attribute) =>
        excluded?.Split(',').Any(a => string.Equals(a.Trim(), attribute, StringComparison.OrdinalIgnoreCase)) == true;

    internal static async Task<JsonObject> BodyAsync(HttpContext http, CancellationToken ct)
    {
        if (http.Request.ContentLength > 1_000_000) throw new ScimException(413, null, "Request too large.");
        var node = await JsonNode.ParseAsync(http.Request.Body, cancellationToken: ct);
        return node as JsonObject ?? throw ScimException.InvalidValue("The request body must be a JSON object.");
    }

    internal static IResult UserResult(HttpContext http, Nexid.Auth.Contracts.ProvisionedUserContracts user, int status = StatusCodes.Status200OK)
    {
        http.Response.Headers.ETag = ScimUserMapperServices.Version(user);
        var resource = ScimUserMapperServices.ToResource(user, Caller(http).BaseUrl);
        if (status == StatusCodes.Status201Created) http.Response.Headers.Location = $"{Caller(http).BaseUrl}/Users/{user.Id}";
        return ScimResult(resource, status);
    }

    internal static IResult ScimResult(JsonObject body, int status = StatusCodes.Status200OK) =>
        Results.Text(body.ToJsonString(), ContentType, statusCode: status);

    internal static IResult Error(ScimException ex) => ScimResult(ScimJsonServices.Error(ex.Status, ex.ScimType, ex.Message), ex.Status);
}
