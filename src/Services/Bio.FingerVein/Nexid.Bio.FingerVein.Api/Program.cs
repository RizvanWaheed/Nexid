using Nexid.Bio.Domain;
using Nexid.Bio.Hosting;

var builder = WebApplication.CreateBuilder(args);
// FingerVein: configurable ONNX embedding engine (model and preprocessing under Nexid:Biometrics:Engine).
builder.AddNexidBiometricModality(BiometricModalityDomain.FingerVein, engine => engine.UseOnnxEmbeddingEngine());

var app = builder.Build();
await app.UseNexidBiometricModalityAsync();
await app.RunAsync();
