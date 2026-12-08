using Nexid.Auth.Biometric.Application.Contracts;
using Nexid.Auth.Biometric.Application.Features.Public.BiometricSignIn;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Internal.LoginOptions;

/// <summary>Handles <see cref="GetQueryLoginOptions"/> (same answer as the public options).</summary>
public sealed class GetQueryHandlerLoginOptions(IDispatcherCqrs dispatcher) : IQueryHandlerCqrs<GetQueryLoginOptions, BiometricLoginOptionsContracts>
{
    public Task<BiometricLoginOptionsContracts> HandleAsync(GetQueryLoginOptions query, CancellationToken ct) =>
        dispatcher.QueryAsync(new OptionsQueryBiometricSignIn(), ct);
}
