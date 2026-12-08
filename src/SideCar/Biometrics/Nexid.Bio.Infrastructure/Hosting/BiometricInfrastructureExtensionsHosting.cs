using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Nexid.Auth.Messaging;
using Nexid.Auth.Messaging.Events;
using Nexid.Auth.Persistence;
using Nexid.Bio.Abstractions;
using Nexid.Bio.Caching;
using Nexid.Bio.Domain;
using Nexid.Bio.Engines;
using Nexid.Bio.EventHandlers;
using Nexid.Bio.Imaging;
using Nexid.Bio.Options;
using Nexid.Bio.Persistence;
using Nexid.Bio.Security;
using Nexid.Bio.Services;
using Nexid.Bio.Telemetry;
using Nexid.Bio.Workers;

namespace Nexid.Bio.Hosting;

public static class BiometricInfrastructureExtensionsHosting
{
    /// <summary>
    /// Everything a modality service needs except its engine: database (schema <c>bio_{modality}</c>) and event bus,
    /// pipeline services, imaging, template protection (own keyring per service), gallery cache and subject-event handlers.
    /// </summary>
    public static IServiceCollection AddBiometricModalityInfrastructure(this IServiceCollection services, IConfiguration configuration, ModalityRouteDomain route)
    {
        services.AddSingleton(new CurrentModalityService(route));
        services.AddServiceDatabase<BiometricDbContextPersistence>(configuration, route.Schema);
        services.AddScoped<IBiometricDbContextAbstractions>(sp => sp.GetRequiredService<BiometricDbContextPersistence>());

        services.AddOptions<ModalityPolicyOptions>().Bind(configuration.GetSection(ModalityPolicyOptions.Section))
            .Validate(o => o.MaxTemplatesPerPosition is >= 1 and <= 10 && o.MaxIdentificationCandidates is >= 1 and <= 100, $"{ModalityPolicyOptions.Section} limits are invalid.")
            .ValidateOnStart();
        services.AddSingleton<BiometricMetricsTelemetry>();
        services.AddScoped<OperationLogService>();
        services.AddScoped<CaptureProcessorService>();
        services.AddScoped<SubjectDirectoryService>();
        services.AddScoped<SubjectSynchronizerService>();
        services.AddScoped<SignInPolicyService>();
        services.AddScoped<SignInSupportService>();

        services.AddOptions<ImagingOptionsImaging>().Bind(configuration.GetSection(ImagingOptionsImaging.SectionName))
            .Validate(o => o.MaxDimension is >= 256 and <= 8192 && o.MaxPixels > 0, "Nexid:Biometrics:Imaging limits are invalid.")
            .ValidateOnStart();
        services.AddSingleton<IImageDecoderAbstractions, SkiaImageDecoderImaging>();
        services.AddSingleton<IQualityAssessorAbstractions, ImageQualityAssessorImaging>();

        services.AddOptions<TemplateProtectionOptionsSecurity>().Bind(configuration.GetSection(TemplateProtectionOptionsSecurity.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<TemplateProtectionOptionsSecurity>, TemplateProtectionOptionsValidatorSecurity>();
        services.AddSingleton<ITemplateProtectorAbstractions, AesGcmTemplateProtectorSecurity>();

        services.AddOptions<GalleryCacheOptionsCaching>().Bind(configuration.GetSection(GalleryCacheOptionsCaching.SectionName))
            .Validate(o => o.TimeToLive > TimeSpan.Zero, "Nexid:Biometrics:Gallery:TimeToLive must be positive.");
        services.AddSingleton<IGalleryCacheAbstractions, InMemoryGalleryCacheCaching>();
        services.AddHostedService<EngineWarmupEngines>();
        services.AddHostedService<TemplateRewrapWorker>();

        services.AddEventHandler<BiometricSubjectRegisteredHandlerEventHandlers, BiometricSubjectRegisteredEvents>();
        services.AddEventHandler<BiometricSubjectStatusChangedHandlerEventHandlers, BiometricSubjectStatusChangedEvents>();
        services.AddEventHandler<BiometricSubjectDeletedHandlerEventHandlers, BiometricSubjectDeletedEvents>();
        return services;
    }

    /// <summary>The configurable ONNX embedding engine (section <c>Nexid:Biometrics:Engine</c>) for this service's modality.</summary>
    public static IServiceCollection AddOnnxEmbeddingEngine(this IServiceCollection services, IConfiguration configuration)
    {
        var engineOptions = configuration.GetSection(EngineOptionsEngines.SectionName).Get<EmbeddingEngineOptionsEngines>() ?? new EmbeddingEngineOptionsEngines();
        services.TryAddSingleton<IBiometricEngineAbstractions>(sp => new OnnxEmbeddingEngine(
            sp.GetRequiredService<CurrentModalityService>().Modality,
            engineOptions,
            sp.GetRequiredService<IHostEnvironment>(),
            sp.GetRequiredService<ILogger<OnnxEmbeddingEngine>>()));
        return services;
    }
}
