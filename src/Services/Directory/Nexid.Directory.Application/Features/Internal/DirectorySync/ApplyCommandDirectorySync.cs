using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.DirectorySync;

/// <summary>POST <c>/internal/directory-sync</c>: Apply an LDAP synchronisation batch.</summary>
public sealed record ApplyCommandDirectorySync(DirectorySyncBatchContracts Batch) : ICommandCqrs<DirectorySyncResultContracts>;
