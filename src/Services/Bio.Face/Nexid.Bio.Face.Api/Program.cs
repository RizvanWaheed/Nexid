using Nexid.Bio.Domain;
using Nexid.Bio.Face.Infrastructure.Engine;
using Nexid.Bio.Hosting;

var builder = WebApplication.CreateBuilder(args);
// Face: SCRFD detection + ArcFace embedding, with MiniFASNet passive liveness (anti-spoofing).
builder.AddNexidBiometricModality(BiometricModalityDomain.Face, engine => engine
    .BindEngineOptions<FaceEngineOptionsEngine>()
    .AddEngine<OnnxFaceEngine>()
    .AddLivenessDetector<OnnxFaceEngine>());

var app = builder.Build();
await app.UseNexidBiometricModalityAsync();
await app.RunAsync();
