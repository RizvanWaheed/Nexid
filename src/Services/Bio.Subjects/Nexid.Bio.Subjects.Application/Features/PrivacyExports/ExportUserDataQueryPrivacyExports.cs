using Nexid.Common.Cqrs;

namespace Nexid.Bio.Subjects.Application.Features.PrivacyExports;

public sealed record ExportUserDataQueryPrivacyExports(Guid UserId) : IQueryCqrs<object>;
