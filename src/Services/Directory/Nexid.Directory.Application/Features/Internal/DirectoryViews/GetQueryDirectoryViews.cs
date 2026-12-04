using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.DirectoryViews;

/// <summary>GET <c>/internal/directory-view</c>: Get directory view.</summary>
public sealed record GetQueryDirectoryViews(Guid ApplicationId, bool? AssignedOnly) : IQueryCqrs<DirectoryViewContracts>;
