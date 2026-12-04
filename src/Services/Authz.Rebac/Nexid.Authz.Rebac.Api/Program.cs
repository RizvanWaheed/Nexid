using Nexid.Authz;
using Nexid.Authz.Hosting;
using Nexid.Authz.Persistence;
using Nexid.Authz.Rebac.Infrastructure;
using Nexid.Authz.Rebac.Infrastructure.Persistence;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

// ReBAC engine (Zanzibar-style): schema of types, relations and permissions; versioned relationships with snapshot
// reads; check, expand, lookup and watch.
var builder = WebApplication.CreateBuilder(args);
builder.AddAuthzService(ServiceNames.Rebac);
builder.Services.AddRebacInfrastructure(builder.Configuration);

var app = builder.Build();
app.UseAuthzService();
app.MapEndpoints(typeof(Program).Assembly);
await app.Services.InitializeDatabaseAsync<RebacDbContextPersistence>();
app.Run();

public partial class Program;
