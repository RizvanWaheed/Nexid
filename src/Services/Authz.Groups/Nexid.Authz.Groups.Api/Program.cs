using Nexid.Authz;
using Nexid.Authz.Hosting;
using Nexid.Authz.Persistence;
using Nexid.Authz.Groups.Infrastructure;
using Nexid.Authz.Groups.Infrastructure.Persistence;
using Nexid.Common.Hosting;
using Nexid.Common.Persistence;

// Groups engine (GBAC): static, nested and dynamic groups; permit/deny grants per group; group facts for other engines.
var builder = WebApplication.CreateBuilder(args);
builder.AddAuthzService(ServiceNames.Groups);
builder.Services.AddGroupsInfrastructure(builder.Configuration);

var app = builder.Build();
app.UseAuthzService();
app.MapEndpoints(typeof(Program).Assembly);
await app.Services.InitializeDatabaseAsync<GroupsDbContextPersistence>();
app.Run();

public partial class Program;
