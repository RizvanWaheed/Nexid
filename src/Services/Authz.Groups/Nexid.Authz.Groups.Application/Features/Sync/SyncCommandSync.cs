using Nexid.Common.Cqrs;
using Nexid.Authz.Groups.Application.Contracts;

namespace Nexid.Authz.Groups.Application.Features.Sync;

/// <summary>POST <c>/v1/groups/sync</c>: Upsert groups and replace their members from an identity source (Nexid).</summary>
public sealed record SyncCommandSync(SyncRequestContracts Request) : ICommandCqrs<SyncResultContracts>;
