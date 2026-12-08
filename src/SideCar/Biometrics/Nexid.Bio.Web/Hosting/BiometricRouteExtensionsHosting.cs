using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Nexid.Bio.Hosting;

public static class BiometricRouteExtensionsHosting
{
    /// <summary>API group (<c>/v1/biometrics/...</c>): bearer tokens only, tenant from the token. Each endpoint adds its scope policy.</summary>
    public static RouteGroupBuilder MapBiometricApiGroup(this IEndpointRouteBuilder app, string prefix) =>
        app.MapGroup(prefix).AddEndpointFilter<TenantFromTokenFilterHosting>().WithTags("Biometrics API");
}
