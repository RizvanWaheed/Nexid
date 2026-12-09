using Nexid.Bio.Domain;
using Nexid.Bio.Fingerprint.Infrastructure.Engine;
using Nexid.Bio.Hosting;

var builder = WebApplication.CreateBuilder(args);
// Fingerprint: SourceAFIS minutiae extraction and matching (no model files required).
builder.AddNexidBiometricModality(BiometricModalityDomain.Fingerprint, engine => engine
    .BindEngineOptions<FingerprintEngineOptionsEngine>()
    .AddEngine<SourceAfisFingerprintEngine>());

var app = builder.Build();
await app.UseNexidBiometricModalityAsync();
await app.RunAsync();
