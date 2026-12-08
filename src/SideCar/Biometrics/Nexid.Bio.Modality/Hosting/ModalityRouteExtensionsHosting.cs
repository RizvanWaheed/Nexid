using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Bio.Services;

namespace Nexid.Bio.Hosting;

public static class ModalityRouteExtensionsHosting
{
    /// <summary>Route prefix of this modality: <c>/v1/biometrics/face</c>, <c>/api/admin/biometrics/face</c>…</summary>
    public static string ModalityPrefix(this IEndpointRouteBuilder app, string root) =>
        $"{root}/{app.ServiceProvider.GetRequiredService<CurrentModalityService>().Route.Slug}";
}
