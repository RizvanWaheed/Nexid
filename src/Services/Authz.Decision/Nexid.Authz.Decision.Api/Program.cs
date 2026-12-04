using Nexid.Authz;
using Nexid.Authz.Hosting;
using Nexid.Authz.Persistence;
using Nexid.Authz.Decision.Infrastructure;
using Nexid.Authz.Decision.Infrastructure.Persistence;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

// Policy decision point: AuthZEN API, engine bindings and combining, fail-closed decisions, decision cache and log.
var builder = WebApplication.CreateBuilder(args);
builder.AddAuthzService(ServiceNames.Decision);
builder.Services.AddDecisionInfrastructure(builder.Configuration);

var app = builder.Build();
app.UseAuthzService();
app.MapEndpoints(typeof(Program).Assembly);
await app.Services.InitializeDatabaseAsync<DecisionDbContextPersistence>();
app.Run();

public partial class Program;
