using Nexid.Bio.Domain;
using Nexid.Bio.Hosting;

var builder = WebApplication.CreateBuilder(args);
// Iris: configurable ONNX embedding engine (model and preprocessing under Nexid:Biometrics:Engine).
builder.AddNexidBiometricModality(BiometricModalityDomain.Iris, engine => engine.UseOnnxEmbeddingEngine());

var app = builder.Build();
await app.UseNexidBiometricModalityAsync();
await app.RunAsync();
