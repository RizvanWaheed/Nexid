using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.DirectorySync;

/// <summary>Handles <see cref="ApplyCommandDirectorySync"/> (POST <c>/internal/directory-sync</c>: Apply an LDAP synchronisation batch).</summary>
public sealed class ApplyCommandHandlerDirectorySync(DirectorySyncService sync) : ICommandHandlerCqrs<ApplyCommandDirectorySync, DirectorySyncResultContracts>
{
    public Task<DirectorySyncResultContracts> HandleAsync(ApplyCommandDirectorySync command, CancellationToken ct)
    {
        var batch = command.Batch;
        return sync.SyncAsync(batch, ct);
    }
}
