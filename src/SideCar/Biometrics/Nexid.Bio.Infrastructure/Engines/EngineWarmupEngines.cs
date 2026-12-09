using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Services;

namespace Nexid.Bio.Engines;

/// <summary>Loads models at startup and verifies the engine matches the service's modality.</summary>
internal sealed class EngineWarmupEngines(CurrentModalityService context, IBiometricEngineAbstractions engine, ILogger<EngineWarmupEngines> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (engine.Modality != context.Modality)
        {
            throw new InvalidOperationException($"Engine {engine.GetType().Name} handles {engine.Modality} but this service is configured for {context.Modality}.");
        }

        if (engine.IsAvailable)
        {
            logger.LogInformation("{Modality} engine ready: {Algorithm}", engine.Modality, engine.Algorithm);
        }
        else
        {
            logger.LogWarning("{Modality} engine is NOT available — endpoints will return 503 until models/configuration are provided", engine.Modality);
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
