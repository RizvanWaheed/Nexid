using Nexid.Common.Cqrs;

namespace Nexid.Bio.Features.PrivacyExports;

/// <summary>A user's biometric data in this modality for a data-subject export: template metadata, never template data.</summary>
public sealed record ExportUserDataQueryPrivacyExports(Guid UserId) : IQueryCqrs<object>;
