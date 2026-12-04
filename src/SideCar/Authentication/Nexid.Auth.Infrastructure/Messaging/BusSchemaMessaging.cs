using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging;
using Nexid.Auth.Persistence;
using Nexid.Common.Persistence.Providers;
using Nexid.Common.Persistence;

namespace Nexid.Auth.Messaging;

/// <summary>
/// Creates the shared event-log tables (bus.events, bus.consumer_offsets, bus.dead_letters, bus.leases) with the
/// provider's own DDL when they do not exist. Every service calls this at start-up; concurrent starts are harmless
/// (a losing CREATE fails with "already exists" and the tables are then found).
/// </summary>
public static class BusSchemaMessaging
{
    public static async Task EnsureAsync(DbContext serviceContext, DatabaseOptionsProviders options, string connectionString, ILogger logger, CancellationToken ct)
    {
        if (await ExistsAsync(serviceContext, ct)) return;

        // Same engine and database as the service, with the bus model as owner of the tables.
        var busOptions = new DbContextOptionsBuilder<BusDbContextMessaging>();
        busOptions.UseNexidDatabase(options, connectionString, BusModelMessaging.Schema, "bus");
        await using var bus = new BusDbContextMessaging(busOptions.Options);
        try
        {
            logger.LogInformation("Creating the shared event-bus tables");
            await bus.GetService<IRelationalDatabaseCreator>().CreateTablesAsync(ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // C# does not allow await in an exception filter: check here and rethrow when it is a real failure.
            if (!(await ExistsAsync(serviceContext, ct))) throw;
            logger.LogDebug(ex, "Event-bus tables were created concurrently by another service");
        }
    }

    private static async Task<bool> ExistsAsync(DbContext db, CancellationToken ct) =>
        await db.TableExistsAsync(BusModelMessaging.Schema, "events", ct) && await db.TableExistsAsync(BusModelMessaging.Schema, "leases", ct);
}
