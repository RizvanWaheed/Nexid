using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Auth.Biometric.Application.Features.Admin.BiometricPolicies;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Auth.Biometric.Api.Endpoints.Admin.BiometricPolicies;

/// <summary>PUT <c>/api/admin/biometrics/policy</c>: change the biometric login policy.</summary>
public sealed class UpdateBiometricPolicies : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/biometrics/policy");
        group.MapPut("/", (BiometricPolicyInputContracts body, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new UpdateCommandBiometricPolicies(body), ct));
    }
}
