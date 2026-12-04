using Nexid.Auth.Security;
using Yarp.ReverseProxy.Transforms;
using Yarp.ReverseProxy.Transforms.Builder;

namespace Nexid.Gateway.Context;

/// <summary>Attaches the minted context token and authoritative X-Forwarded-* headers to every proxied request.</summary>
public static class ContextTokenTransformContext
{
    public static void Apply(TransformBuilderContext context)
    {
        context.UseDefaultForwarders = false;
        context.AddXForwarded(ForwardedTransformActions.Set);
        context.AddRequestHeaderRemove(NexidHeadersSecurity.Context);
        context.AddRequestTransform(transform =>
        {
            if (transform.HttpContext.Items[GatewayItemsContext.ContextToken] is string token)
                transform.ProxyRequest.Headers.TryAddWithoutValidation(NexidHeadersSecurity.Context, token);
            return ValueTask.CompletedTask;
        });
    }
}
