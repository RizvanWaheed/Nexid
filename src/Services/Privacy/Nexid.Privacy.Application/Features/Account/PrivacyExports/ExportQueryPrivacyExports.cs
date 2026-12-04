using Nexid.Common.Cqrs;

namespace Nexid.Privacy.Application.Features.Account.PrivacyExports;

/// <summary>GET <c>/api/account/privacy/export</c>: Download my data.</summary>
public sealed record ExportQueryPrivacyExports : IQueryCqrs<OutcomeCqrs>;
