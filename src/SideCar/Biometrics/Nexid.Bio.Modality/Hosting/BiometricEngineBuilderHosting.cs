using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Domain;
using Nexid.Bio.Engines;

namespace Nexid.Bio.Hosting;

/// <summary>Chooses the engine (and optional liveness detector) of a modality service.</summary>
public sealed class BiometricEngineBuilderHosting(WebApplicationBuilder host, ModalityRouteDomain route)
{
    public WebApplicationBuilder Host { get; } = host;
    public ModalityRouteDomain Route { get; } = route;

    /// <summary>Binds engine-specific options from <c>Nexid:Biometrics:Engine</c>.</summary>
    public BiometricEngineBuilderHosting BindEngineOptions<TOptions>() where TOptions : class
    {
        Host.Services.AddOptions<TOptions>().BindConfiguration(EngineOptionsEngines.SectionName);
        return this;
    }

    public BiometricEngineBuilderHosting AddEngine<TEngine>() where TEngine : class, IBiometricEngineAbstractions
    {
        Host.Services.TryAddSingleton<TEngine>();
        Host.Services.TryAddSingleton<IBiometricEngineAbstractions>(sp => sp.GetRequiredService<TEngine>());
        return this;
    }

    /// <summary>A presentation-attack detector; when the type is also the engine the same instance is shared.</summary>
    public BiometricEngineBuilderHosting AddLivenessDetector<TDetector>() where TDetector : class, ILivenessDetectorAbstractions
    {
        Host.Services.TryAddSingleton<TDetector>();
        Host.Services.AddSingleton<ILivenessDetectorAbstractions>(sp => sp.GetRequiredService<TDetector>());
        return this;
    }

    /// <summary>The configurable ONNX embedding engine (model path, input size, normalisation from configuration).</summary>
    public BiometricEngineBuilderHosting UseOnnxEmbeddingEngine()
    {
        Host.Services.AddOnnxEmbeddingEngine(Host.Configuration);
        return this;
    }
}
