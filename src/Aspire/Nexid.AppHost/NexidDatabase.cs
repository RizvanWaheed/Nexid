using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

namespace Nexid.AppHost;

/// <summary>
/// The single Nexid database for the selected engine: the server container (what services wait for) and the
/// connection string handed to every service as <c>ConnectionStrings:Nexid</c>. Containers and volumes are persistent,
/// so data survives AppHost restarts; delete the <c>nexid-*</c> volume to start from scratch.
/// </summary>
internal sealed record NexidDatabase(IResourceBuilder<IResource> Server, IResourceBuilder<IResourceWithConnectionString> ConnectionString)
{
    public static NexidDatabase Add(IDistributedApplicationBuilder builder, DatabaseEngine engine)
    {
        if (engine == DatabaseEngine.PostgreSql)
        {
            var server = builder.AddPostgres("postgres")
                .WithImageTag("17") // the version Nexid is tested on; Aspire 17 defaults to 18.x
                .WithDataVolume("nexid-pgdata")
                .WithLifetime(ContainerLifetime.Persistent);
            return new(server, server.AddDatabase("nexid"));
        }

        if (engine == DatabaseEngine.SqlServer)
        {
            var server = builder.AddSqlServer("sqlserver")
                .WithDataVolume("nexid-mssqldata")
                .WithLifetime(ContainerLifetime.Persistent);
            return new(server, server.AddDatabase("nexid"));
        }

        if (engine == DatabaseEngine.MySql)
        {
            var server = builder.AddMySql("mysql")
                .WithImageTag("8.4")
                // Audit's append-only triggers need log_bin_trust_function_creators with binary logging on.
                .WithArgs("--character-set-server=utf8mb4", "--collation-server=utf8mb4_0900_ai_ci", "--log-bin-trust-function-creators=1")
                .WithDataVolume("nexid-mysqldata")
                .WithLifetime(ContainerLifetime.Persistent);
            return new(server, server.AddDatabase("nexid"));
        }

        // Oracle Database 23ai Free (gvenzl image, as in docker-compose.yml): an application user "nexid" in FREEPDB1,
        // rather than SYSTEM, so Nexid's tables live in their own schema.
        var password = builder.AddParameter("oracle-password", "nexid-local-only", secret: true);
        var oracle = builder.AddContainer("oracle", "gvenzl/oracle-free", "23-slim")
            .WithEnvironment("ORACLE_PASSWORD", password)
            .WithEnvironment("APP_USER", "nexid")
            .WithEnvironment("APP_USER_PASSWORD", password)
            .WithVolume("nexid-oradata", "/opt/oracle/oradata")
            .WithEndpoint(targetPort: 1521, scheme: "tcp", name: "tcp")
            .WithLifetime(ContainerLifetime.Persistent);
        var endpoint = oracle.GetEndpoint("tcp");
        var connection = builder.AddConnectionString("nexid", ReferenceExpression.Create(
            $"User Id=nexid;Password={password.Resource};Data Source={endpoint.Property(EndpointProperty.Host)}:{endpoint.Property(EndpointProperty.Port)}/FREEPDB1"));
        return new(oracle, connection);
    }

    // IResourceBuilder<out T> is covariant, so the concrete builders above convert implicitly.
}
