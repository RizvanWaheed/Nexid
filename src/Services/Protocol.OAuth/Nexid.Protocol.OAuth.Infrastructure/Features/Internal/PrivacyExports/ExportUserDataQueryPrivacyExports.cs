using Nexid.Common.Cqrs;
using OpenIddict.Abstractions;

namespace Nexid.Protocol.OAuth.Infrastructure.Features.Internal.PrivacyExports;

/// <summary>GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service.</summary>
public sealed record ExportUserDataQueryPrivacyExports(Guid UserId) : IQueryCqrs<object>;
