using Nexid.Common.Cqrs;

namespace Nexid.Auth.Biometric.Application.Features.Internal.PrivacyExports;

public sealed record ExportUserDataQueryPrivacyExports(Guid UserId) : IQueryCqrs<object>;
