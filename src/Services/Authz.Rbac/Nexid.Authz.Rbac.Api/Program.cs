using Nexid.Authz;
using Nexid.Authz.Hosting;
using Nexid.Authz.Persistence;
using Nexid.Authz.Rbac.Infrastructure;
using Nexid.Authz.Rbac.Infrastructure.Persistence;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

// RBAC engine: roles, role hierarchy, scoped assignments, separation of duty.
var builder = WebApplication.CreateBuilder(args);
builder.AddAuthzService(ServiceNames.Rbac);
builder.Services.AddRbacInfrastructure(builder.Configuration);

var app = builder.Build();
app.UseAuthzService();
app.MapEndpoints(typeof(Program).Assembly);
await app.Services.InitializeDatabaseAsync<RbacDbContextPersistence>();
app.Run();

public partial class Program;
