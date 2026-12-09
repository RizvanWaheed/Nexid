using Nexid.Auth.Otp.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Otp.Application.Features.Internal.PrivacyExports;

/// <summary>GET <c>/internal/privacy/export/{userId:guid}</c>: Export a user's data from this service.</summary>
public sealed record ExportUserDataQueryPrivacyExports(Guid UserId) : IQueryCqrs<object>;
