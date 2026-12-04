using Nexid.Authz;
using Nexid.Authz.Hosting;
using Nexid.Authz.Persistence;
using Nexid.Authz.Abac.Infrastructure;
using Nexid.Authz.Abac.Infrastructure.Persistence;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

// ABAC engine: attribute-based policies (XACML-style targets, rules, combining algorithms, obligations) in NAEL,
// with an attribute store and roles/groups as attributes.
var builder = WebApplication.CreateBuilder(args);
builder.AddAuthzService(ServiceNames.Abac);
builder.Services.AddAbacInfrastructure(builder.Configuration);

var app = builder.Build();
app.UseAuthzService();
app.MapEndpoints(typeof(Program).Assembly);
await app.Services.InitializeDatabaseAsync<AbacDbContextPersistence>();
app.Run();

public partial class Program;
